using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>
    /// La Bajada de Vespera (Bloque 3 v0.6, delta aprobado
    /// 2026-12-14): sustituye al Anillo como mapa jugable.
    /// Una bajada = 3 pisos de 6 salas en cadena descendente
    /// (Entrada / Combate / Elección / Evento / Élite /
    /// Sello, orden 2–5 por semilla) con pasillos cortos,
    /// elección del siguiente piso entre 2 estilos no
    /// visitados y Cámara de la Campana tras el tercer
    /// sello. Morir reordena: nueva semilla, nueva ruta.
    ///
    /// Geometría: salas 14×9 apiladas hacia abajo (bajar se
    /// lee bajando), pasillo de 3 entre salas, escalera o
    /// Cámara bajo el Sello, alcoba secreta al oeste de la
    /// sala Evento (grieta de rata). Se expresa en el modelo
    /// de datos reutilizable (RingMap: áreas/puertas/cámaras)
    /// porque builder, niebla, activación B4, encuentros y
    /// economía ya lo ejecutan; RingMapGenerator (Anillo)
    /// deja de ser el mapa jugable y queda solo para tests
    /// heredados de esas piezas.
    ///
    /// Determinismo: RNG propio por sistema (SplitMix64 con
    /// sub-semillas por propósito: roles, composición,
    /// plantillas, secreto, servicios), nunca RNG global.
    /// Misma semilla = mismos pisos ofrecidos, mismo orden
    /// de salas y mismas opciones.
    ///
    /// Música por piso: no existen cues de música en el
    /// proyecto (solo SFX sintetizados; el piloto de audio
    /// v0.6 no se integra sin veredicto de Alvaro). Hueco
    /// documentado en docs/plan-unity-v0.6.md, no se inventa
    /// música aquí.
    /// </summary>
    public static class DescentPlan
    {
        public const int FloorsPerDescent = 3;
        public const int StyleCount = 16;

        /// <summary>Primer piso ofrecido: la primera bajada de
        /// historia entra por la Forja (liberar a Mara); tras
        /// eso, elección real entre 2 estilos por semilla.</summary>
        public static FloorStyle[] OfferedFirstFloors(
            ulong seed, bool maraFreed)
        {
            return OfferedFirstFloors(seed, maraFreed, null);
        }

        /// <summary>Con capítulo de historia pendiente
        /// (v0.7.0): su piso se garantiza entre las opciones
        /// (la otra sigue libre para farmear).</summary>
        public static FloorStyle[] OfferedFirstFloors(
            ulong seed, bool maraFreed,
            FloorStyle? chapterFloor)
        {
            if (!maraFreed)
                return new[] { FloorStyle.Forja };
            return PickTwo(seed, new List<FloorStyle>(),
                chapterFloor);
        }

        /// <summary>Dos estilos para el siguiente piso:
        /// distintos y nunca visitados en esta bajada. Si hay
        /// un contrato de piso aceptado cuyo estilo aún no se
        /// visitó, se garantiza entre las opciones (nunca un
        /// contrato imposible en la ruta).</summary>
        public static FloorStyle[] NextFloorChoices(
            ulong seed, IReadOnlyList<FloorStyle> visited,
            FloorStyle? guaranteed = null)
        {
            return PickTwo(seed,
                visited != null
                    ? new List<FloorStyle>(visited)
                    : new List<FloorStyle>(),
                guaranteed);
        }

        private static FloorStyle[] PickTwo(ulong seed,
            List<FloorStyle> visited, FloorStyle? guaranteed)
        {
            var pool = new List<FloorStyle>();
            foreach (FloorStyle style in
                     Enum.GetValues(typeof(FloorStyle)))
                if (!visited.Contains(style))
                    pool.Add(style);
            if (pool.Count < 2)
                throw new InvalidOperationException(
                    "Sin estilos suficientes para elegir piso.");
            var rng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed, 301) ^
                ((ulong)visited.Count * 0x9E3779B97F4A7C15UL));
            // Baraja determinista del pool completo.
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                FloorStyle swap = pool[i];
                pool[i] = pool[j];
                pool[j] = swap;
            }
            var choices = new[] { pool[0], pool[1] };
            if (guaranteed.HasValue &&
                pool.Contains(guaranteed.Value) &&
                choices[0] != guaranteed.Value &&
                choices[1] != guaranteed.Value)
                choices[1] = guaranteed.Value;
            return choices;
        }

        /// <summary>Semilla de un piso concreto de la bajada:
        /// derivada de la semilla de bajada + índice, para que
        /// la elección del jugador no reshuffle los pisos ya
        /// jugados ni el orden dependa del camino.</summary>
        public static ulong FloorSeed(ulong descentSeed,
            int floorIndex, FloorStyle style)
        {
            return RunGraphGenerator.DeriveSubSeed(descentSeed,
                       310 + floorIndex) ^
                   ((ulong)(int)style * 0xA24BAED4963EE407UL);
        }
    }

    /// <summary>
    /// Curva de dificultad (oleada 2 balance P0): antes solo
    /// escalaban los sellos y el jugador crecía permanente,
    /// así que cada capítulo era relativamente más fácil
    /// (curva invertida). Ahora: capítulo +6 % vida / +3 %
    /// daño por capítulo tras el 1 (cap. 1 = x1 exacto,
    /// cap. 15 = x1,84/x1,42); bajada libre por profundidad
    /// de piso (+10 %/+5 % por piso, techo en el tercero);
    /// sellos suman su bono (tier 0..2, valores del asset
    /// GameBalance) sin multiplicar: suma con techo
    /// conjunto declarado. El daño entrante queda justo:
    /// golpe normal de variante (11) en cap. 15 con sellos
    /// no pasa del 25 % de la vida base (100).
    /// </summary>
    public static class DifficultyScale
    {
        public const float ChapterHpPerChapter = 0.06f;
        public const float ChapterDamagePerChapter = 0.03f;
        public const float DepthHpPerFloor = 0.10f;
        public const float DepthDamagePerFloor = 0.05f;
        public const float MaxHpScale = 2.0f;
        public const float MaxDamageScale = 1.55f;

        public static float HpScale(int chapterNumber,
            int floorIndex, int seals,
            float sealHpPerSeal)
        {
            float bonus = ProgressBonus(chapterNumber,
                floorIndex, ChapterHpPerChapter,
                DepthHpPerFloor) +
                SealBonus(seals, sealHpPerSeal);
            return ClampScale(1f + bonus, MaxHpScale);
        }

        public static float DamageScale(int chapterNumber,
            int floorIndex, int seals,
            float sealDamagePerSeal)
        {
            float bonus = ProgressBonus(chapterNumber,
                floorIndex, ChapterDamagePerChapter,
                DepthDamagePerFloor) +
                SealBonus(seals, sealDamagePerSeal);
            return ClampScale(1f + bonus, MaxDamageScale);
        }

        private static float ProgressBonus(int chapterNumber,
            int floorIndex, float perChapter, float perFloor)
        {
            if (chapterNumber > 0)
            {
                int cap = Math.Min(chapterNumber,
                    StoryChapters.TotalChapters);
                return perChapter * Math.Max(0, cap - 1);
            }
            int depth = Math.Min(Math.Max(floorIndex, 0),
                DescentPlan.FloorsPerDescent - 1);
            return perFloor * depth;
        }

        private static float SealBonus(int seals,
            float perSeal)
        {
            if (perSeal <= 0f)
                return 0f;
            return perSeal *
                RingMapGenerator.ScalingTier(seals);
        }

        private static float ClampScale(float scale, float max)
        {
            if (scale < 0.1f)
                return 0.1f;
            return scale > max ? max : scale;
        }
    }

    /// <summary>Generador puro de un piso de la Bajada.</summary>
    public static class DescentGenerator
    {
        public const int RoomsPerFloor = 6;
        public const float RoomWidth = 14f;
        public const float RoomHeight = 9f;
        public const float CorridorHeight = 3f;
        public const float CorridorWidth = 3f;
        public const float DoorWidth = 2.4f;

        // Sub-semillas por propósito (fijas: cambiarlas
        // reshufflea semillas compartidas).
        private const int PurposeRoles = 321;
        private const int PurposeComposition = 322;
        private const int PurposeTemplates = 323;
        private const int PurposeSecret = 324;
        private const int PurposeServices = 325;
        private const int PurposeTolls = 326;
        private const int PurposeExtras = 327;

        public static RingSector SectorFor(FloorStyle style)
        {
            // Mismo orden en ambos enums (Forja, Catacumbas,
            // Archivo, Jardín, Taller, Cripta Baja): el piso
            // hereda suelo/props/mobs/peligro de su sector v0.5.
            return (RingSector)(int)style;
        }

        public static FloorStyle StyleFor(RingSector sector)
        {
            return (FloorStyle)(int)sector;
        }

        /// <summary>
        /// Genera el piso <paramref name="floorIndex"/> (0..2)
        /// de estilo <paramref name="style"/> desde la semilla
        /// de bajada. <paramref name="sealsBefore"/> = sellos
        /// ya rotos en esta bajada (escalado de dificultad).
        /// </summary>
        public static RingMap GenerateFloor(ulong descentSeed,
            FloorStyle style, int floorIndex, int sealsBefore)
        {
            return GenerateFloor(descentSeed, style, floorIndex,
                sealsBefore, RoomsPerFloor, null);
        }

        /// <summary>Capítulo de historia v0.7.0: capítulo
        /// largo de 8 salas sobre un diseño principal con
        /// mezcla de mobs de un segundo diseño en salas
        /// medias. La bajada libre sigue a 6 salas/piso.</summary>
        public static RingMap GenerateChapterFloor(
            ulong seed, FloorStyle design, FloorStyle mixDesign,
            int chapterNumber = 0, int identityRotation = 0)
        {
            RingMap map = GenerateFloor(seed, design, 0, 0,
                StoryChapters.RoomsPerChapter, mixDesign);
            map.ChapterNumber = chapterNumber;
            map.IdentityRotation = identityRotation;
            return map;
        }

        public static RingMap GenerateFloor(ulong descentSeed,
            FloorStyle style, int floorIndex, int sealsBefore,
            int roomCount, FloorStyle? mixStyle)
        {
            if (floorIndex < 0 ||
                floorIndex >= DescentPlan.FloorsPerDescent)
                throw new ArgumentOutOfRangeException(
                    nameof(floorIndex));
            int rooms = roomCount;
            ulong seed = DescentPlan.FloorSeed(descentSeed,
                floorIndex, style);
            RingSector sector = SectorFor(style);
            FloorRoomRole[] roles = rooms == RoomsPerFloor
                ? DescentFloorModel.RolesForSeed(
                    RunGraphGenerator.DeriveSubSeed(seed,
                        PurposeRoles))
                : ChapterRoles(seed, rooms);

            var compositionRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeComposition));
            var templatesRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeTemplates));
            var secretRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeSecret));
            var servicesRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeServices));
            var tollsRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeTolls));
            var extrasRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeExtras));

            // Servicios de Elección/Evento (spec: tienda,
            // cofre o descanso como Elección/Evento): uno es
            // tienda de Vera y el otro cofre o descanso, por
            // semilla. Nunca dos tiendas ni servicio en el
            // Sello/Entrada.
            bool eleccionIsShop = servicesRng.NextInt(2) == 0;
            RingRole eleccionService = eleccionIsShop
                ? RingRole.Shop
                : (servicesRng.NextInt(2) == 0
                    ? RingRole.Chest : RingRole.Rest);
            RingRole eventoService = eleccionIsShop
                ? (servicesRng.NextInt(2) == 0
                    ? RingRole.Chest : RingRole.Rest)
                : RingRole.Shop;

            // Capítulo (8 salas): Corona no lineal v0.8.4.
            if (rooms == StoryChapters.RoomsPerChapter)
                return GenerateCoronaFloor(descentSeed, style,
                    mixStyle, sector, eleccionService,
                    eventoService, ref compositionRng,
                    ref templatesRng, ref secretRng,
                    ref tollsRng, ref extrasRng);

            // Geometría: Entrada arriba, Sello abajo, centro
            // (escalera/Cámara) bajo el Sello. Todo y > 0.
            float step = RoomHeight + CorridorHeight;
            float topY = step * rooms + 12f;
            var roomRects = new FloatRect[rooms];
            for (int i = 0; i < rooms; i++)
            {
                float maxY = topY - i * step;
                roomRects[i] = new FloatRect(
                    -RoomWidth * 0.5f, maxY - RoomHeight,
                    RoomWidth, RoomHeight);
            }
            float sealMinY = roomRects[rooms - 1].MinY;
            bool bell = rooms == RoomsPerFloor &&
                        floorIndex ==
                        DescentPlan.FloorsPerDescent - 1;
            var centerRect = bell
                ? new FloatRect(-8f,
                    sealMinY - CorridorHeight - 9f, 16f, 9f)
                : new FloatRect(-4f,
                    sealMinY - CorridorHeight - 6f, 8f, 6f);

            // Áreas: salas 0-5, centro 6, pasillos 7-12
            // (entrada→sala1 ... sello→centro), secreto 13.
            // El pasillo 7 es el tramo de entrada sobre la
            // Entrada: ahí nace el jugador.
            int centerArea = rooms;
            var areas = new List<RingArea>();
            for (int i = 0; i < rooms; i++)
                areas.Add(new RingArea
                {
                    Id = i,
                    Kind = RingAreaKind.Chamber,
                    Rect = roomRects[i],
                    ChamberId = i,
                    SocketId = -1,
                });
            areas.Add(new RingArea
            {
                Id = centerArea,
                Kind = RingAreaKind.Center,
                Rect = centerRect,
                ChamberId = -1,
                SocketId = -1,
            });
            var corridorRects = new List<FloatRect>();
            // Pasillo de entrada (sobre la Entrada).
            corridorRects.Add(new FloatRect(
                -CorridorWidth * 0.5f, topY,
                CorridorWidth, CorridorHeight));
            for (int i = 0; i < rooms - 1; i++)
                corridorRects.Add(new FloatRect(
                    -CorridorWidth * 0.5f,
                    roomRects[i + 1].MaxY,
                    CorridorWidth, CorridorHeight));
            corridorRects.Add(new FloatRect(
                -CorridorWidth * 0.5f, centerRect.MaxY,
                CorridorWidth, CorridorHeight));
            for (int i = 0; i < corridorRects.Count; i++)
                areas.Add(new RingArea
                {
                    Id = rooms + 1 + i,
                    Kind = RingAreaKind.Corridor,
                    Rect = corridorRects[i],
                    ChamberId = -1,
                    SocketId = -1,
                });

            // Secreto: alcoba al oeste de la sala Evento,
            // muro agrietado vertical (grieta de rata).
            int eventoId = Array.IndexOf(roles,
                FloorRoomRole.Evento);
            FloatRect eventoRect = roomRects[eventoId];
            var alcove = new FloatRect(
                eventoRect.MinX - 5f,
                eventoRect.Center.Y - 2f, 5f, 4f);
            int secretArea = rooms + 1 + corridorRects.Count;
            areas.Add(new RingArea
            {
                Id = secretArea,
                Kind = RingAreaKind.Secret,
                Rect = alcove,
                ChamberId = -1,
                SocketId = eventoId,
            });
            var sockets = new RingSecretSocket[rooms];
            for (int i = 0; i < rooms; i++)
            {
                bool chosen = i == eventoId;
                sockets[i] = new RingSecretSocket
                {
                    Id = i,
                    ChamberId = i,
                    AlcoveRect = chosen
                        ? alcove
                        : new FloatRect(
                            roomRects[i].MinX - 5f,
                            roomRects[i].Center.Y - 2f, 5f, 4f),
                    WallSegmentA = new Float2(
                        roomRects[i].MinX,
                        roomRects[i].Center.Y - DoorWidth * 0.5f),
                    WallSegmentB = new Float2(
                        roomRects[i].MinX,
                        roomRects[i].Center.Y + DoorWidth * 0.5f),
                    IsChosen = chosen,
                    Reward = (RingSecretReward)secretRng
                        .NextInt(3),
                    AreaId = chosen ? secretArea : -1,
                    DoorId = -1,
                };
            }

            // Puertas: entrada (norte) y salida (sur) de cada
            // sala, puerta del centro y muro del secreto.
            var doors = new List<RingDoor>();
            var entryDoorIds = new int[rooms];
            var exitDoorIds = new int[rooms];
            for (int i = 0; i < rooms; i++)
            {
                FloatRect rect = roomRects[i];
                entryDoorIds[i] = doors.Count;
                doors.Add(new RingDoor
                {
                    Id = doors.Count,
                    Kind = RingDoorKind.Chamber,
                    AreaA = i,
                    AreaB = rooms + 1 + i,
                    SegmentA = new Float2(
                        -DoorWidth * 0.5f, rect.MaxY),
                    SegmentB = new Float2(
                        DoorWidth * 0.5f, rect.MaxY),
                    RequiresSeals = 0,
                });
                exitDoorIds[i] = doors.Count;
                doors.Add(new RingDoor
                {
                    Id = doors.Count,
                    Kind = RingDoorKind.Chamber,
                    AreaA = i,
                    AreaB = rooms + 2 + i,
                    SegmentA = new Float2(
                        -DoorWidth * 0.5f, rect.MinY),
                    SegmentB = new Float2(
                        DoorWidth * 0.5f, rect.MinY),
                    RequiresSeals = 0,
                });
            }
            int centerDoorId = doors.Count;
            doors.Add(new RingDoor
            {
                Id = centerDoorId,
                Kind = RingDoorKind.Center,
                AreaA = centerArea,
                AreaB = rooms + 1 + rooms,
                SegmentA = new Float2(
                    -DoorWidth * 0.5f, centerRect.MaxY),
                SegmentB = new Float2(
                    DoorWidth * 0.5f, centerRect.MaxY),
                RequiresSeals = floorIndex + 1,
            });
            sockets[eventoId].DoorId = doors.Count;
            doors.Add(new RingDoor
            {
                Id = doors.Count,
                Kind = RingDoorKind.SecretWall,
                AreaA = eventoId,
                AreaB = secretArea,
                SegmentA = sockets[eventoId].WallSegmentA,
                SegmentB = sockets[eventoId].WallSegmentB,
                RequiresSeals = 0,
            });

            // Salas con composición por rol.
            var chambers = new RingChamber[rooms];
            var mechanismIds = new List<int>();
            var mechanismPoints = new Float2[rooms];
            for (int i = 0; i < rooms; i++)
            {
                RingRole service;
                switch (roles[i])
                {
                    case FloorRoomRole.Sello:
                        service = RingRole.Seal; break;
                    case FloorRoomRole.Eleccion:
                        service = eleccionService; break;
                    case FloorRoomRole.Evento:
                        service = eventoService; break;
                    default:
                        service = RingRole.Safe; break;
                }
                RingSector waveSector = mixStyle.HasValue &&
                    (i == 2 || i == 5)
                    ? SectorFor(mixStyle.Value) : sector;
                RingWave[] waves = BuildWaves(waveSector,
                    roles[i], floorIndex,
                    ref compositionRng);
                int template = templatesRng.NextInt(4);
                chambers[i] = new RingChamber
                {
                    Id = i,
                    Rect = roomRects[i],
                    Sector = sector,
                    Role = service,
                    AreaId = i,
                    DoorId = entryDoorIds[i],
                    ExitDoorId = exitDoorIds[i],
                    SecretSocketId = i,
                    ObstacleTemplateIndex = template,
                    Obstacles = BuildObstacles(
                        roomRects[i], template),
                    SpawnPoints = BuildSpawnPoints(roomRects[i]),
                    InteractablePoint = roomRects[i].Center,
                    Waves = waves,
                    ExtraCompanions = BuildExtras(sector,
                        waves, ref extrasRng),
                    TollSpawns = BuildTollSpawns(sector,
                        ref tollsRng),
                };
                // Mecanismo de sello en cada sala media, en
                // esquina noreste lejos de puertas/servicio.
                mechanismPoints[i] = new Float2(
                    roomRects[i].MaxX - 1.8f,
                    roomRects[i].MaxY - 1.8f);
                if (i >= 1 && i <= rooms - 2)
                    mechanismIds.Add(i);
            }

            var bounds = new FloatRect(
                alcove.MinX, centerRect.MinY,
                RoomWidth + 5f + 2f,
                topY + CorridorHeight - centerRect.MinY);
            return new RingMap
            {
                Seed = descentSeed,
                GeneratorVersion = 3,
                SeedCode = SeedCodeFor(descentSeed),
                Chambers = chambers,
                Areas = areas.ToArray(),
                Doors = doors.ToArray(),
                SecretSockets = sockets,
                Secrets = new[] { sockets[eventoId] },
                WorldBounds = bounds,
                CenterRect = centerRect,
                CorridorInnerRect = corridorRects[0],
                CorridorOuterRect = corridorRects[0],
                CorridorRects = corridorRects.ToArray(),
                EntryPoint = new Float2(0f,
                    topY + CorridorHeight * 0.5f),
                EntryAreaId = rooms + 1,
                CenterAreaId = centerArea,
                CenterDoorId = centerDoorId,
                IsDescentFloor = true,
                FloorStyle = style,
                MixFloorStyle = mixStyle.HasValue
                    ? (int)mixStyle.Value : -1,
                FloorIndex = floorIndex,
                RoomRoles = roles,
                IsBellChamber = bell,
                SealsRequiredForCenterDoor = floorIndex + 1,
                MechanismChamberIds = mechanismIds.ToArray(),
                MinorSoulChamberId = eventoId,
                MechanismPoints = mechanismPoints,
            };
        }

        /// <summary>
        /// Corona de dos ramas v0.8.4 (mapa elegido A+B+C,
        /// sin D: topología fija entre visitas). 8 salas en
        /// anillo alrededor del centro-salida: aparición al
        /// sur con dos ramas (oeste 1-2-3, este 6-5-4) que
        /// se juntan en el Sello norte (7); atajo norte 3-4
        /// por encima del Sello; secreto al oeste del Evento
        /// 2. Roles e identidades alineados por nodo:
        /// 0 Entrada/aparición, 1 Combate/boss, 2 Evento/A,
        /// 3 Elección/B, 4 Élite/boss, 5 Evento/A,
        /// 6 Combate/B, 7 Sello/boss (3+2+2+1).
        /// </summary>
        private static RingMap GenerateCoronaFloor(
            ulong descentSeed, FloorStyle style,
            FloorStyle? mixStyle, RingSector sector,
            RingRole eleccionService, RingRole eventoService,
            ref SplitMix64 compositionRng,
            ref SplitMix64 templatesRng,
            ref SplitMix64 secretRng,
            ref SplitMix64 tollsRng,
            ref SplitMix64 extrasRng)
        {
            const int rooms = 8;
            var roles = new[]
            {
                FloorRoomRole.Entrada, FloorRoomRole.Combate,
                FloorRoomRole.Evento, FloorRoomRole.Eleccion,
                FloorRoomRole.Elite, FloorRoomRole.Evento,
                FloorRoomRole.Combate, FloorRoomRole.Sello,
            };
            // Centros: columnas x -17/0/17, filas y -18/-6/6.
            var centers = new[]
            {
                new Float2(0f, -18f), new Float2(-17f, -18f),
                new Float2(-17f, -6f), new Float2(-17f, 6f),
                new Float2(17f, 6f), new Float2(17f, -6f),
                new Float2(17f, -18f), new Float2(0f, 6f),
            };
            var roomRects = new FloatRect[rooms];
            for (int i = 0; i < rooms; i++)
                roomRects[i] = new FloatRect(
                    centers[i].X - RoomWidth * 0.5f,
                    centers[i].Y - RoomHeight * 0.5f,
                    RoomWidth, RoomHeight);
            var centerRect = new FloatRect(-7f, -10.5f, 14f, 9f);
            int centerArea = rooms;

            // Pasillos: 0 entrada, 1..8 anillo, 9 sello-centro,
            // 10/11/12 atajo norte (subida oeste, tramo, bajada).
            var corridorRects = new List<FloatRect>
            {
                new FloatRect(-1.5f, -25.5f, 3f, 3f),
                new FloatRect(-10f, -19.5f, 3f, 3f),   // 0-1
                new FloatRect(7f, -19.5f, 3f, 3f),     // 0-6
                new FloatRect(-18.5f, -13.5f, 3f, 3f), // 1-2
                new FloatRect(15.5f, -13.5f, 3f, 3f),  // 6-5
                new FloatRect(-18.5f, -1.5f, 3f, 3f),  // 2-3
                new FloatRect(15.5f, -1.5f, 3f, 3f),   // 5-4
                new FloatRect(-10f, 4.5f, 3f, 3f),     // 3-7
                new FloatRect(7f, 4.5f, 3f, 3f),       // 4-7
                new FloatRect(-1.5f, -1.5f, 3f, 3f),   // 7-centro
                new FloatRect(-18.5f, 10.5f, 3f, 4.5f),
                new FloatRect(-18.5f, 12f, 37f, 3f),
                new FloatRect(15.5f, 10.5f, 3f, 4.5f),
            };
            int CorridorArea(int index) => rooms + 1 + index;

            var areas = new List<RingArea>();
            for (int i = 0; i < rooms; i++)
                areas.Add(new RingArea
                {
                    Id = i, Kind = RingAreaKind.Chamber,
                    Rect = roomRects[i], ChamberId = i,
                    SocketId = -1,
                });
            areas.Add(new RingArea
            {
                Id = centerArea, Kind = RingAreaKind.Center,
                Rect = centerRect, ChamberId = -1, SocketId = -1,
            });
            for (int i = 0; i < corridorRects.Count; i++)
                areas.Add(new RingArea
                {
                    Id = CorridorArea(i),
                    Kind = RingAreaKind.Corridor,
                    Rect = corridorRects[i], ChamberId = -1,
                    SocketId = -1,
                });

            // Secreto: alcoba al oeste del Evento 2.
            int eventoId = 2;
            var alcove = new FloatRect(
                roomRects[eventoId].MinX - 5f,
                centers[eventoId].Y - 2f, 5f, 4f);
            int secretArea = rooms + 1 + corridorRects.Count;
            areas.Add(new RingArea
            {
                Id = secretArea, Kind = RingAreaKind.Secret,
                Rect = alcove, ChamberId = -1,
                SocketId = eventoId,
            });
            var sockets = new RingSecretSocket[rooms];
            for (int i = 0; i < rooms; i++)
            {
                bool chosen = i == eventoId;
                sockets[i] = new RingSecretSocket
                {
                    Id = i, ChamberId = i,
                    AlcoveRect = chosen ? alcove
                        : new FloatRect(
                            roomRects[i].MinX - 5f,
                            centers[i].Y - 2f, 5f, 4f),
                    WallSegmentA = new Float2(
                        roomRects[i].MinX,
                        centers[i].Y - DoorWidth * 0.5f),
                    WallSegmentB = new Float2(
                        roomRects[i].MinX,
                        centers[i].Y + DoorWidth * 0.5f),
                    IsChosen = chosen,
                    Reward = (RingSecretReward)secretRng
                        .NextInt(3),
                    AreaId = chosen ? secretArea : -1,
                    DoorId = -1,
                };
            }

            var doors = new List<RingDoor>();
            var doorIdsByRoom = new List<int>[rooms];
            for (int i = 0; i < rooms; i++)
                doorIdsByRoom[i] = new List<int>();

            int AddDoor(RingDoorKind kind, int areaA, int areaB,
                Float2 a, Float2 b, int roomA = -1,
                int roomB = -1)
            {
                int id = doors.Count;
                doors.Add(new RingDoor
                {
                    Id = id, Kind = kind, AreaA = areaA,
                    AreaB = areaB, SegmentA = a, SegmentB = b,
                    RequiresSeals = 0,
                });
                if (roomA >= 0) doorIdsByRoom[roomA].Add(id);
                if (roomB >= 0) doorIdsByRoom[roomB].Add(id);
                return id;
            }

            float d = DoorWidth * 0.5f;
            // Entrada sur de la aparición.
            AddDoor(RingDoorKind.Chamber, 0, CorridorArea(0),
                new Float2(-d, roomRects[0].MinY),
                new Float2(d, roomRects[0].MinY), roomA: 0);
            // Anillo: cada arista con puerta en cada sala.
            // (salaA, salaB, pasillo, segmentoA, segmentoB)
            void Edge(int roomA, int roomB, int corridor,
                Float2 a1, Float2 a2, Float2 b1, Float2 b2)
            {
                AddDoor(RingDoorKind.Chamber, roomA,
                    CorridorArea(corridor), a1, a2, roomA: roomA);
                AddDoor(RingDoorKind.Chamber, roomB,
                    CorridorArea(corridor), b1, b2, roomB: roomB);
            }
            Edge(0, 1, 1,
                new Float2(-7f, -18f - d), new Float2(-7f, -18f + d),
                new Float2(-10f, -18f - d), new Float2(-10f, -18f + d));
            Edge(0, 6, 2,
                new Float2(7f, -18f - d), new Float2(7f, -18f + d),
                new Float2(10f, -18f - d), new Float2(10f, -18f + d));
            Edge(1, 2, 3,
                new Float2(-17f - d, -13.5f), new Float2(-17f + d, -13.5f),
                new Float2(-17f - d, -10.5f), new Float2(-17f + d, -10.5f));
            Edge(6, 5, 4,
                new Float2(17f - d, -13.5f), new Float2(17f + d, -13.5f),
                new Float2(17f - d, -10.5f), new Float2(17f + d, -10.5f));
            Edge(2, 3, 5,
                new Float2(-17f - d, -1.5f), new Float2(-17f + d, -1.5f),
                new Float2(-17f - d, 1.5f), new Float2(-17f + d, 1.5f));
            Edge(5, 4, 6,
                new Float2(17f - d, -1.5f), new Float2(17f + d, -1.5f),
                new Float2(17f - d, 1.5f), new Float2(17f + d, 1.5f));
            Edge(3, 7, 7,
                new Float2(-10f, 6f - d), new Float2(-10f, 6f + d),
                new Float2(-7f, 6f - d), new Float2(-7f, 6f + d));
            Edge(4, 7, 8,
                new Float2(10f, 6f - d), new Float2(10f, 6f + d),
                new Float2(7f, 6f - d), new Float2(7f, 6f + d));
            // Atajo norte 3-4 (puertas norte de 3 y 4).
            AddDoor(RingDoorKind.Chamber, 3, CorridorArea(10),
                new Float2(-17f - d, 10.5f),
                new Float2(-17f + d, 10.5f), roomA: 3);
            AddDoor(RingDoorKind.Chamber, 4, CorridorArea(12),
                new Float2(17f - d, 10.5f),
                new Float2(17f + d, 10.5f), roomA: 4);
            // Juntas del atajo: aperturas internas sin reja.
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(10), CorridorArea(11),
                new Float2(-18.5f, 12f), new Float2(-15.5f, 12f));
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(12), CorridorArea(11),
                new Float2(15.5f, 12f), new Float2(18.5f, 12f));
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(10), CorridorArea(11),
                new Float2(-18.5f, 12f), new Float2(-18.5f, 15f));
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(10), CorridorArea(11),
                new Float2(-15.5f, 12f), new Float2(-15.5f, 15f));
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(12), CorridorArea(11),
                new Float2(18.5f, 12f), new Float2(18.5f, 15f));
            AddDoor(RingDoorKind.CorridorJoin,
                CorridorArea(12), CorridorArea(11),
                new Float2(15.5f, 12f), new Float2(15.5f, 15f));
            // Sello -> pasillo -> centro (salida).
            AddDoor(RingDoorKind.Chamber, 7, CorridorArea(9),
                new Float2(-d, roomRects[7].MinY),
                new Float2(d, roomRects[7].MinY), roomA: 7);
            int centerDoorId = AddDoor(RingDoorKind.Center,
                centerArea, CorridorArea(9),
                new Float2(-d, centerRect.MaxY),
                new Float2(d, centerRect.MaxY));
            doors[centerDoorId].RequiresSeals = 1;
            sockets[eventoId].DoorId = AddDoor(
                RingDoorKind.SecretWall, eventoId, secretArea,
                sockets[eventoId].WallSegmentA,
                sockets[eventoId].WallSegmentB);

            // Segundo Evento (5): servicio distinto sin
            // segunda tienda.
            RingRole evento2Service =
                eventoService == RingRole.Shop
                    ? (eleccionService == RingRole.Chest
                        ? RingRole.Rest : RingRole.Chest)
                    : (eventoService == RingRole.Chest
                        ? RingRole.Rest : RingRole.Chest);

            var chambers = new RingChamber[rooms];
            var mechanismIds = new List<int>();
            var mechanismPoints = new Float2[rooms];
            for (int i = 0; i < rooms; i++)
            {
                RingRole service;
                switch (roles[i])
                {
                    case FloorRoomRole.Sello:
                        service = RingRole.Seal; break;
                    case FloorRoomRole.Eleccion:
                        service = eleccionService; break;
                    case FloorRoomRole.Evento:
                        service = i == eventoId
                            ? eventoService : evento2Service;
                        break;
                    default:
                        service = RingRole.Safe; break;
                }
                RingSector waveSector = mixStyle.HasValue &&
                    (i == 2 || i == 5)
                    ? SectorFor(mixStyle.Value) : sector;
                RingWave[] waves = BuildWaves(waveSector,
                    roles[i], 0, ref compositionRng);
                int template = templatesRng.NextInt(4);
                int[] doorIds = doorIdsByRoom[i].ToArray();
                chambers[i] = new RingChamber
                {
                    Id = i, Rect = roomRects[i],
                    Sector = sector, Role = service,
                    AreaId = i,
                    DoorId = doorIds.Length > 0
                        ? doorIds[0] : -1,
                    ExitDoorId = doorIds.Length > 1
                        ? doorIds[1] : -1,
                    DoorIds = doorIds,
                    SecretSocketId = i,
                    ObstacleTemplateIndex = template,
                    Obstacles = BuildObstacles(
                        roomRects[i], template),
                    SpawnPoints = BuildSpawnPoints(roomRects[i]),
                    InteractablePoint = roomRects[i].Center,
                    Waves = waves,
                    ExtraCompanions = BuildExtras(sector,
                        waves, ref extrasRng),
                    TollSpawns = BuildTollSpawns(sector,
                        ref tollsRng),
                };
                mechanismPoints[i] = new Float2(
                    roomRects[i].MaxX - 1.8f,
                    roomRects[i].MaxY - 1.8f);
                if (i >= 1 && i <= rooms - 2)
                    mechanismIds.Add(i);
            }

            return new RingMap
            {
                Seed = descentSeed,
                GeneratorVersion = 4,
                SeedCode = SeedCodeFor(descentSeed),
                Chambers = chambers,
                Areas = areas.ToArray(),
                Doors = doors.ToArray(),
                SecretSockets = sockets,
                Secrets = new[] { sockets[eventoId] },
                WorldBounds = new FloatRect(
                    alcove.MinX, -25.5f,
                    24f - alcove.MinX, 15f + 25.5f),
                CenterRect = centerRect,
                CorridorInnerRect = corridorRects[0],
                CorridorOuterRect = corridorRects[0],
                CorridorRects = corridorRects.ToArray(),
                EntryPoint = new Float2(0f, -24f),
                EntryAreaId = CorridorArea(0),
                CenterAreaId = centerArea,
                CenterDoorId = centerDoorId,
                IsDescentFloor = true,
                IsCorona = true,
                FloorStyle = style,
                MixFloorStyle = mixStyle.HasValue
                    ? (int)mixStyle.Value : -1,
                FloorIndex = 0,
                RoomRoles = roles,
                IsBellChamber = false,
                SealsRequiredForCenterDoor = 1,
                MechanismChamberIds = mechanismIds.ToArray(),
                MinorSoulChamberId = eventoId,
                MechanismPoints = mechanismPoints,
            };
        }

        /// <summary>Roles de capítulo largo (8 salas):
        /// Entrada y Sello fijos, medias barajadas por
        /// semilla con dos Combate y dos Evento.</summary>
        private static FloorRoomRole[] ChapterRoles(
            ulong seed, int rooms)
        {
            var middle = new List<FloorRoomRole>
            {
                FloorRoomRole.Combate,
                FloorRoomRole.Eleccion,
                FloorRoomRole.Evento,
                FloorRoomRole.Elite,
                FloorRoomRole.Combate,
                FloorRoomRole.Evento,
            };
            var rng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(seed,
                    PurposeRoles));
            for (int i = middle.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                FloorRoomRole swap = middle[i];
                middle[i] = middle[j];
                middle[j] = swap;
            }
            var roles = new FloorRoomRole[rooms];
            roles[0] = FloorRoomRole.Entrada;
            for (int i = 0; i < middle.Count && i + 1 < rooms - 1; i++)
                roles[i + 1] = middle[i];
            roles[rooms - 1] = FloorRoomRole.Sello;
            return roles;
        }

        /// <summary>Validación de aceptación del piso: roles,
        /// alcanzabilidad por puertas y composición sana.</summary>
        public static bool ValidateFloor(RingMap map,
            out string error)
        {
            error = null;
            if (map == null || !map.IsDescentFloor)
            {
                error = "No es un piso de la Bajada.";
                return false;
            }
            int rooms = map.Chambers.Length;
            if ((rooms != RoomsPerFloor &&
                 rooms != StoryChapters.RoomsPerChapter) ||
                map.RoomRoles.Length != rooms)
            {
                error = "El piso no tiene 6 salas (u 8 de " +
                        "capítulo).";
                return false;
            }
            if (map.RoomRoles[0] != FloorRoomRole.Entrada ||
                map.RoomRoles[rooms - 1] !=
                    FloorRoomRole.Sello)
            {
                error = "Entrada/Sello no fijos.";
                return false;
            }
            var middle = new HashSet<FloorRoomRole>();
            for (int i = 1; i < rooms - 1; i++)
                middle.Add(map.RoomRoles[i]);
            if (middle.Count != 4)
            {
                error = "Salas medias sin los 4 roles.";
                return false;
            }
            HashSet<int> reached = ReachableAreas(map);
            foreach (RingChamber chamber in map.Chambers)
                if (!reached.Contains(chamber.AreaId))
                {
                    error = "Sala inalcanzable " + chamber.Id;
                    return false;
                }
            if (!reached.Contains(map.CenterAreaId))
            {
                error = "Centro inalcanzable.";
                return false;
            }
            if (map.Chambers[0].Waves.Length != 0)
            {
                error = "La Entrada no es segura.";
                return false;
            }
            foreach (RingChamber chamber in map.Chambers)
            {
                foreach (RingWave wave in chamber.Waves)
                {
                    if (wave.Spawns.Count < 1 ||
                        wave.Spawns.Count >
                        RingMapGenerator
                            .MaxSimultaneousPerWave)
                    {
                        error = "Oleada fuera de techo.";
                        return false;
                    }
                    foreach (RingSpawn spawn in wave.Spawns)
                    {
                        RingVariant variant =
                            RingVariants.Find(spawn.VariantId);
                        bool mixOk = map.MixFloorStyle >= 0 &&
                            variant != null &&
                            variant.Sector == SectorFor(
                                (FloorStyle)map.MixFloorStyle);
                        if (variant == null ||
                            (variant.Sector != chamber.Sector &&
                             !mixOk))
                        {
                            error = "Mob de otro piso.";
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        /// <summary>Áreas alcanzables desde la entrada por el
        /// grafo de puertas (incluye secreto y centro: las
        /// rejas se abren al limpiar, no bloquean el grafo).</summary>
        public static HashSet<int> ReachableAreas(RingMap map)
        {
            var adjacency =
                new Dictionary<int, List<int>>();
            foreach (RingDoor door in map.Doors)
            {
                AddEdge(adjacency, door.AreaA, door.AreaB);
                AddEdge(adjacency, door.AreaB, door.AreaA);
            }
            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            visited.Add(map.EntryAreaId);
            queue.Enqueue(map.EntryAreaId);
            while (queue.Count > 0)
            {
                int area = queue.Dequeue();
                List<int> next;
                if (!adjacency.TryGetValue(area, out next))
                    continue;
                foreach (int other in next)
                    if (visited.Add(other))
                        queue.Enqueue(other);
            }
            return visited;
        }

        private static void AddEdge(
            Dictionary<int, List<int>> adjacency,
            int from, int to)
        {
            List<int> list;
            if (!adjacency.TryGetValue(from, out list))
            {
                list = new List<int>();
                adjacency[from] = list;
            }
            list.Add(to);
        }

        // --- Composición por rol (mobs del piso) ---

        private static RingWave[] BuildWaves(RingSector sector,
            FloorRoomRole role, int floorIndex,
            ref SplitMix64 rng)
        {
            switch (role)
            {
                case FloorRoomRole.Entrada:
                    return Array.Empty<RingWave>();
                case FloorRoomRole.Sello:
                    // Mini-boss de doble fase (élite) con
                    // acompañantes del piso; segunda oleada
                    // corta si es piso profundo.
                    return floorIndex >= 1
                        ? new[]
                        {
                            BuildWave(sector, 3, 0, ref rng),
                            BuildWave(sector, 3, -1, ref rng),
                        }
                        : new[]
                        {
                            BuildWave(sector, 3, 0, ref rng),
                        };
                case FloorRoomRole.Elite:
                    return new[]
                    {
                        BuildWave(sector, 3, -1, ref rng),
                        BuildWave(sector, 3, 0, ref rng),
                    };
                case FloorRoomRole.Combate:
                    return new[]
                    {
                        BuildWave(sector, 3 + rng.NextInt(2),
                            -1, ref rng),
                        BuildWave(sector, 3, -1, ref rng),
                    };
                default: // Elección / Evento: guardia ligera
                    return new[]
                    {
                        BuildWave(sector, 3, -1, ref rng),
                    };
            }
        }

        private static RingWave BuildWave(RingSector sector,
            int count, int eliteIndex, ref SplitMix64 rng)
        {
            var spawns = new List<RingSpawn>(count);
            for (int i = 0; i < count; i++)
            {
                EnemyPattern pattern =
                    (EnemyPattern)rng.NextInt(3);
                spawns.Add(new RingSpawn(pattern,
                    RingVariants.IdFor(sector, pattern),
                    i == eliteIndex));
            }
            // Híbrida siempre: al menos dos patrones.
            bool hybrid = false;
            for (int i = 1; i < count; i++)
                if (spawns[i].Pattern != spawns[0].Pattern)
                    hybrid = true;
            if (!hybrid && count > 1)
            {
                int flip = eliteIndex == count - 1
                    ? count - 2 : count - 1;
                EnemyPattern pattern = (EnemyPattern)
                    (((int)spawns[0].Pattern + 1) % 3);
                spawns[flip] = new RingSpawn(pattern,
                    RingVariants.IdFor(sector, pattern),
                    flip == eliteIndex);
            }
            // Élite primero (EffectiveWaves lo exige).
            if (eliteIndex > 0)
            {
                RingSpawn elite = spawns[eliteIndex];
                spawns.RemoveAt(eliteIndex);
                spawns.Insert(0, elite);
            }
            return new RingWave(spawns);
        }

        private static RingSpawn[][] BuildExtras(
            RingSector sector, RingWave[] waves,
            ref SplitMix64 rng)
        {
            var extras = new RingSpawn[waves.Length][];
            for (int w = 0; w < waves.Length; w++)
            {
                extras[w] = new RingSpawn[
                    RingMapGenerator.MaxExtraCompanionsPerWave];
                for (int i = 0; i < extras[w].Length; i++)
                {
                    EnemyPattern pattern =
                        (EnemyPattern)rng.NextInt(3);
                    extras[w][i] = new RingSpawn(pattern,
                        RingVariants.IdFor(sector, pattern),
                        false);
                }
            }
            return extras;
        }

        private static RingSpawn[] BuildTollSpawns(
            RingSector sector, ref SplitMix64 rng)
        {
            var spawns = new RingSpawn[2];
            for (int i = 0; i < spawns.Length; i++)
            {
                EnemyPattern pattern =
                    (EnemyPattern)rng.NextInt(3);
                spawns[i] = new RingSpawn(pattern,
                    RingVariants.IdFor(sector, pattern),
                    false);
            }
            return spawns;
        }

        // Obstáculos validados (mismas plantillas que el
        // Anillo, en coordenadas de sala con puerta norte):
        // nunca tapan puertas, centro ni mecanismo.
        private static readonly float[][][] Templates =
        {
            new[]
            {
                new[] { 3f, 3.5f, 1.2f, 1.2f },
                new[] { 9.8f, 3.5f, 1.2f, 1.2f },
            },
            new[]
            {
                new[] { 2.5f, 6.2f, 2f, 0.8f },
                new[] { 9.5f, 6.2f, 2f, 0.8f },
            },
            new[]
            {
                new[] { 2f, 2.5f, 1f, 1f },
                new[] { 11f, 2.5f, 1f, 1f },
                new[] { 2f, 5.6f, 1f, 1f },
                new[] { 11f, 5.6f, 1f, 1f },
            },
            new[]
            {
                new[] { 0.6f, 5.8f, 2.2f, 0.8f },
                new[] { 11.2f, 5.8f, 2.2f, 0.8f },
            },
        };

        private static FloatRect[] BuildObstacles(
            FloatRect rect, int templateIndex)
        {
            float[][] template =
                Templates[templateIndex % Templates.Length];
            var obstacles = new FloatRect[template.Length];
            for (int i = 0; i < template.Length; i++)
                obstacles[i] = new FloatRect(
                    rect.MinX + template[i][0],
                    rect.MinY + template[i][1],
                    template[i][2], template[i][3]);
            return obstacles;
        }

        private static Float2[] BuildSpawnPoints(FloatRect rect)
        {
            // Perímetro lejos de la puerta norte (entrada).
            var local = new[]
            {
                new Float2(2.6f, 1.3f), new Float2(4.4f, 1.3f),
                new Float2(6.2f, 1.3f), new Float2(7.8f, 1.3f),
                new Float2(9.6f, 1.3f), new Float2(11.4f, 1.3f),
                new Float2(1.2f, 2.2f), new Float2(1.2f, 4.5f),
                new Float2(1.2f, 6.8f), new Float2(12.8f, 2.2f),
                new Float2(12.8f, 4.5f), new Float2(12.8f, 6.8f),
                new Float2(1.8f, 7.4f), new Float2(12.2f, 7.4f),
            };
            var points = new Float2[local.Length];
            for (int i = 0; i < local.Length; i++)
                points[i] = new Float2(
                    rect.MinX + local[i].X,
                    rect.MinY + local[i].Y);
            return points;
        }

        private static string SeedCodeFor(ulong seed)
        {
            const string alphabet =
                "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
            var chars = new char[8];
            ulong value = seed;
            for (int i = chars.Length - 1; i >= 0; i--)
            {
                chars[i] = alphabet[(int)(value % 32UL)];
                value /= 32UL;
            }
            return "B3-" + new string(chars);
        }
    }
}
