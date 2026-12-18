using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>
    /// The six sectors of the Ring (design v0.3). Each sector is a monster
    /// family: its variants are data keyed by <see cref="RingVariant.Id"/>,
    /// never new combat code, except the single B7 behaviour (the Forja
    /// chaser's hot zone).
    /// </summary>
    public enum RingSector
    {
        Forja,
        Catacumbas,
        Archivo,
        JardinDeCeniza,
        Taller,
        CriptaBaja,
        // Expansión v0.6.7, mismo orden que FloorStyle.
        AcueductoAhogado,
        BazarSepultado,
        SalinaDeLagrimas,
        ObservatorioHundido,
        NeveraDeLaCiudad,
        TeatroHundido,
        TermasDeVapor,
        AstilleroSeco,
        ColmenarDeCera,
        MinaDeCarbonVivo,
    }

    /// <summary>What a sector chamber holds. Seal chambers guard the three
    /// seals; the other three host a physical service.</summary>
    public enum RingRole
    {
        Seal,
        Shop,
        Chest,
        Rest,
        /// <summary>Bajada: sala sin servicio (Entrada segura,
        /// Combate, Élite). El rol de sala vive en
        /// RingMap.RoomRoles; esto solo dice que no hay
        /// interactuable de servicio.</summary>
        Safe,
    }

    /// <summary>The three base enemy patterns, mirrored in the Data layer
    /// as EnemyKind. Every ring wave mixes at least two of them.</summary>
    public enum EnemyPattern
    {
        Chaser,
        Shooter,
        Fan,
    }

    /// <summary>Kind of explorable area, for fog and the minimap (B6).</summary>
    public enum RingAreaKind
    {
        Chamber,
        Center,
        Corridor,
        Secret,
    }

    /// <summary>What a secret alcove holds (design v0.3: chest, Rat Coin
    /// or a minor upgrade). Rolled per socket from sub-seed 106 at
    /// generation, so the reward is deterministic Core data, never a
    /// gameplay-time roll.</summary>
    public enum RingSecretReward
    {
        Chest,
        RatCoin,
        MinorUpgrade,
    }

    /// <summary>Kind of opening between two areas.</summary>
    public enum RingDoorKind
    {
        Chamber,
        Center,
        SecretWall,
        CorridorJoin,
    }

    /// <summary>Axis-aligned rectangle in world units. Pure Core type.</summary>
    public readonly struct FloatRect : IEquatable<FloatRect>
    {
        public float MinX { get; }
        public float MinY { get; }
        public float Width { get; }
        public float Height { get; }

        public FloatRect(float minX, float minY, float width, float height)
        {
            MinX = minX;
            MinY = minY;
            Width = width;
            Height = height;
        }

        public float MaxX => MinX + Width;
        public float MaxY => MinY + Height;
        public Float2 Center => new Float2(MinX + Width * 0.5f, MinY + Height * 0.5f);

        /// <summary>Inclusive containment: points on the edge are inside.</summary>
        public bool Contains(Float2 point)
        {
            return point.X >= MinX && point.X <= MaxX &&
                   point.Y >= MinY && point.Y <= MaxY;
        }

        /// <summary>Strict interior overlap: touching edges do not overlap,
        /// so an alcove flush against its chamber wall is fine.</summary>
        public bool Overlaps(FloatRect other)
        {
            return MinX < other.MaxX && other.MinX < MaxX &&
                   MinY < other.MaxY && other.MinY < MaxY;
        }

        public FloatRect Expanded(float amount)
        {
            return new FloatRect(
                MinX - amount, MinY - amount,
                Width + amount * 2f, Height + amount * 2f);
        }

        public bool Equals(FloatRect other)
        {
            return MinX.Equals(other.MinX) && MinY.Equals(other.MinY) &&
                   Width.Equals(other.Width) && Height.Equals(other.Height);
        }

        public override bool Equals(object obj)
        {
            return obj is FloatRect other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = MinX.GetHashCode();
                hash = (hash * 397) ^ MinY.GetHashCode();
                hash = (hash * 397) ^ Width.GetHashCode();
                return (hash * 397) ^ Height.GetHashCode();
            }
        }

        public static bool operator ==(FloatRect a, FloatRect b) => a.Equals(b);
        public static bool operator !=(FloatRect a, FloatRect b) => !a.Equals(b);

        public override string ToString()
        {
            return "(" + MinX + ", " + MinY + ", " + Width + "x" + Height + ")";
        }
    }

    /// <summary>One enemy in a wave: base pattern plus its sector variant.</summary>
    public sealed class RingSpawn
    {
        public EnemyPattern Pattern { get; }
        public string VariantId { get; }
        public bool IsElite { get; }

        public RingSpawn(EnemyPattern pattern, string variantId, bool isElite)
        {
            Pattern = pattern;
            VariantId = variantId;
            IsElite = isElite;
        }
    }

    /// <summary>One arena wave inside a chamber. Always hybrid: at least
    /// two of the three base patterns.</summary>
    public sealed class RingWave
    {
        public IReadOnlyList<RingSpawn> Spawns { get; }

        internal RingWave(List<RingSpawn> spawns)
        {
            Spawns = spawns.AsReadOnly();
        }
    }

    /// <summary>
    /// One of the six 14x9 sector chambers. <see cref="Id"/> is the slot
    /// (clockwise from north-west) and also the index into
    /// <see cref="RingMap.Chambers"/>. Obstacles, spawn candidates and the
    /// interactable point are world-space pure data for the map builder;
    /// templates are validated to never block door, interactable or spawns.
    /// </summary>
    public sealed class RingChamber
    {
        public int Id { get; internal set; }
        public FloatRect Rect { get; internal set; }
        public RingSector Sector { get; internal set; }
        public RingRole Role { get; internal set; }
        public int AreaId { get; internal set; }
        public int DoorId { get; internal set; }
        /// <summary>Bajada: puerta de salida (sur) de la sala,
        /// -1 en el Anillo. La reja de encuentro cierra ambas.</summary>
        public int ExitDoorId { get; internal set; } = -1;
        /// <summary>Corona v0.8.4: todas las puertas de la
        /// sala (2-4). DoorId/ExitDoorId quedan como las dos
        /// primeras por compatibilidad; encuentro, activación
        /// y arte usan esta lista completa.</summary>
        public int[] DoorIds { get; internal set; } =
            System.Array.Empty<int>();

        /// <summary>Socket behind this chamber's exterior wall (chosen or not).</summary>
        public int SecretSocketId { get; internal set; }

        public int ObstacleTemplateIndex { get; internal set; }
        public FloatRect[] Obstacles { get; internal set; }

        /// <summary>Perimeter spawn candidates. The actual spawn points
        /// of a wave come from <see cref="RingSpawnPlanner"/>, which
        /// filters these by player distance and line of sight and falls
        /// back to a grid scan when they are not enough.</summary>
        public Float2[] SpawnPoints { get; internal set; }

        public Float2 InteractablePoint { get; internal set; }

        /// <summary>Base composition per wave, before seal-tier extras.
        /// Gameplay must spawn <see cref="RingMapGenerator.EffectiveWaves"/>
        /// instead, which applies the extras under the simultaneous
        /// ceiling; spawning these directly would ignore scaling.</summary>
        public RingWave[] Waves { get; internal set; }

        /// <summary>Extra companions per base wave (aligned with
        /// <see cref="Waves"/>), two pre-rolled per wave from sub-seed
        /// 107. <see cref="RingMapGenerator.EffectiveWaves"/> applies
        /// the first <c>ExtraCompanionsForSeals(seals)</c> of each wave
        /// and chunks overflow into sequential sub-waves.</summary>
        public RingSpawn[][] ExtraCompanions { get; internal set; }

        /// <summary>Toll hybrid composition for this chamber (sub-seed
        /// 105): the two reward-less hybrids a toll may spawn here, in
        /// spawn order. Gameplay spawns the first 1-2 after
        /// <see cref="RingState.TryRegisterTollSpawn"/> allows it.</summary>
        public RingSpawn[] TollSpawns { get; internal set; }

        public bool IsSeal => Role == RingRole.Seal;

        /// <summary>True when the composition includes an elite (seal
        /// chambers and the chest chamber).</summary>
        public bool HasElite
        {
            get
            {
                foreach (RingWave wave in Waves)
                    foreach (RingSpawn spawn in wave.Spawns)
                        if (spawn.IsElite)
                            return true;
                return false;
            }
        }
    }

    /// <summary>
    /// One of six fixed secret sockets: a 5x4 alcove behind a chamber's
    /// exterior wall, reached through a cracked wall segment. Three sockets
    /// are chosen per seed; unchosen sockets hide nothing this run.
    /// </summary>
    public sealed class RingSecretSocket
    {
        public int Id { get; internal set; }
        public int ChamberId { get; internal set; }
        public FloatRect AlcoveRect { get; internal set; }
        public Float2 WallSegmentA { get; internal set; }
        public Float2 WallSegmentB { get; internal set; }
        public bool IsChosen { get; internal set; }

        /// <summary>Reward rolled for this socket (sub-seed 106). Only
        /// meaningful when chosen; rolled for every socket so the reward
        /// of a socket never depends on which other sockets were chosen.</summary>
        public RingSecretReward Reward { get; internal set; }

        /// <summary>Area id of the alcove, or -1 when not chosen.</summary>
        public int AreaId { get; internal set; }

        /// <summary>Door id of the cracked wall, or -1 when not chosen.</summary>
        public int DoorId { get; internal set; }
    }

    /// <summary>One fog/minimap area: a chamber, the center, a corridor
    /// segment or a secret alcove.</summary>
    public sealed class RingArea
    {
        public int Id { get; internal set; }
        public RingAreaKind Kind { get; internal set; }
        public FloatRect Rect { get; internal set; }

        /// <summary>Chamber id for chamber areas, else -1.</summary>
        public int ChamberId { get; internal set; }

        /// <summary>Socket id for secret areas, else -1.</summary>
        public int SocketId { get; internal set; }
    }

    /// <summary>
    /// An opening between two areas, as a wall segment. Chamber doors,
    /// the center door and cracked secret walls are 2.4 wide; corridor
    /// joins are the full shared edge of two corridor segments. The
    /// center door also carries the passage rect through the inner block
    /// between the center chamber and the south corridor.
    ///
    /// Gate contract (B-1, no softlock): a closing gate's collider sits
    /// exactly on the door segment. The center door segment is the south
    /// wall of the center chamber; the passage south of it is corridor
    /// area, and the boss only activates with the player fully inside
    /// the center and clear of the segment
    /// (<see cref="RingMap.CanActivateBoss"/>), so the gate can never
    /// close with the player trapped in the passage. Chamber gates work
    /// the same way via <see cref="RingMap.CanActivateChamber"/>.
    /// </summary>
    public sealed class RingDoor
    {
        public int Id { get; internal set; }
        public RingDoorKind Kind { get; internal set; }
        public int AreaA { get; internal set; }
        public int AreaB { get; internal set; }
        public Float2 SegmentA { get; internal set; }
        public Float2 SegmentB { get; internal set; }

        /// <summary>Seals required to pass (3 for the center door, else 0).</summary>
        public int RequiresSeals { get; internal set; }

        public bool HasPassageRect { get; internal set; }
        public FloatRect PassageRect { get; internal set; }

        public Float2 Center => (SegmentA + SegmentB) * 0.5f;
        public float Width => Float2.Distance(SegmentA, SegmentB);
    }

    /// <summary>
    /// A sector variant of a base pattern, as pure data. Stats, size,
    /// projectile and tint live in the Data layer (Task 2) keyed by
    /// <see cref="Id"/>; ids are a contract and must never change.
    /// </summary>
    public sealed class RingVariant
    {
        public string Id { get; }
        public RingSector Sector { get; }
        public EnemyPattern Pattern { get; }

        /// <summary>B7: the single new behaviour of the milestone, the
        /// Forja chaser leaving a brief hot zone on death.</summary>
        public bool LeavesHotZone { get; }

        internal RingVariant(string id, RingSector sector, EnemyPattern pattern,
            bool leavesHotZone)
        {
            Id = id;
            Sector = sector;
            Pattern = pattern;
            LeavesHotZone = leavesHotZone;
        }
    }

    /// <summary>The 18 sector variants (6 sectors x 3 base patterns).</summary>
    public static class RingVariants
    {
        private static readonly ReadOnlyCollection<RingVariant> Catalog = Build();

        public static IReadOnlyList<RingVariant> All => Catalog;

        private static ReadOnlyCollection<RingVariant> Build()
        {
            var list = new List<RingVariant>();
            foreach (RingSector sector in Enum.GetValues(typeof(RingSector)))
            {
                foreach (EnemyPattern pattern in Enum.GetValues(typeof(EnemyPattern)))
                {
                    list.Add(new RingVariant(
                        IdFor(sector, pattern), sector, pattern,
                        sector == RingSector.Forja && pattern == EnemyPattern.Chaser));
                }
            }
            return list.AsReadOnly();
        }

        public static string IdFor(RingSector sector, EnemyPattern pattern)
        {
            return SectorSlug(sector) + "-" + PatternSlug(pattern);
        }

        /// <summary>The variant for <paramref name="id"/>, or null if unknown.</summary>
        public static RingVariant Find(string id)
        {
            if (id == null)
                return null;
            foreach (RingVariant variant in Catalog)
                if (variant.Id == id)
                    return variant;
            return null;
        }

        private static string SectorSlug(RingSector sector)
        {
            switch (sector)
            {
                case RingSector.Forja: return "forja";
                case RingSector.Catacumbas: return "catacumbas";
                case RingSector.Archivo: return "archivo";
                case RingSector.JardinDeCeniza: return "jardin";
                case RingSector.Taller: return "taller";
                case RingSector.CriptaBaja: return "cripta-baja";
                case RingSector.AcueductoAhogado:
                    return "acueducto";
                case RingSector.BazarSepultado:
                    return "bazar";
                case RingSector.SalinaDeLagrimas:
                    return "salina";
                case RingSector.ObservatorioHundido:
                    return "observatorio";
                case RingSector.NeveraDeLaCiudad:
                    return "nevera";
                case RingSector.TeatroHundido:
                    return "teatro";
                case RingSector.TermasDeVapor:
                    return "termas";
                case RingSector.AstilleroSeco:
                    return "astillero";
                case RingSector.ColmenarDeCera:
                    return "colmenar";
                case RingSector.MinaDeCarbonVivo:
                    return "mina";
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(sector), "Undefined sector " + (int)sector + ".");
            }
        }

        private static string PatternSlug(EnemyPattern pattern)
        {
            switch (pattern)
            {
                case EnemyPattern.Chaser: return "chaser";
                case EnemyPattern.Shooter: return "shooter";
                case EnemyPattern.Fan: return "fan";
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(pattern), "Undefined pattern " + (int)pattern + ".");
            }
        }
    }

    /// <summary>
    /// A generated Ring: fixed B1 geometry as pure data, sector packages
    /// rotated by seed, three chosen secret sockets and a hybrid
    /// composition per chamber. Deterministic from <see cref="Seed"/>;
    /// <see cref="SeedCode"/> is the shareable v2 form (B9: a v1 code
    /// belongs to the 0.2 card graph and does not reproduce a ring).
    /// </summary>
    public sealed class RingMap
    {
        public ulong Seed { get; internal set; }
        public int GeneratorVersion { get; internal set; }
        public string SeedCode { get; internal set; }

        public RingChamber[] Chambers { get; internal set; }
        public RingArea[] Areas { get; internal set; }
        public RingDoor[] Doors { get; internal set; }
        public RingSecretSocket[] SecretSockets { get; internal set; }

        /// <summary>The three chosen sockets, in socket order.</summary>
        public RingSecretSocket[] Secrets { get; internal set; }

        /// <summary>Bounds of the whole ring (chambers, corridor and
        /// secret alcoves), for camera clamping.</summary>
        public FloatRect WorldBounds { get; internal set; }

        public FloatRect CenterRect { get; internal set; }
        public FloatRect CorridorInnerRect { get; internal set; }
        public FloatRect CorridorOuterRect { get; internal set; }

        /// <summary>Corridor segment rects in area order: south, west,
        /// north, east. Together they are the annular corridor between
        /// the inner and outer rects.</summary>
        public FloatRect[] CorridorRects { get; internal set; }

        public Float2 EntryPoint { get; internal set; }
        public int EntryAreaId { get; internal set; }
        public int CenterAreaId { get; internal set; }
        public int CenterDoorId { get; internal set; }

        // --- La Bajada de Vespera (Bloque 3 v0.6) ---
        // El mapa jugable ya no es el Anillo: es un piso de 6
        // salas en cadena descendente + escalera/Cámara. Se
        // reutiliza este modelo de datos (áreas/puertas/
        // cámaras) porque builder, niebla, activación B4 y
        // encuentros ya lo ejecutan; la generación y las
        // reglas de piso viven en Descent.cs. Un mapa del
        // Anillo (solo tests heredados) deja estos campos a
        // su valor por defecto.
        public bool IsDescentFloor { get; internal set; }
        public FloorStyle FloorStyle { get; internal set; }
        /// <summary>Diseño mezclado en capítulo de historia
        /// (-1 = sin mezcla, bajada libre).</summary>
        public int MixFloorStyle { get; internal set; } = -1;
        /// <summary>Capítulo de historia (0 = bajada libre) y rotación de identidades de sala.</summary>
        public int ChapterNumber { get; internal set; }
        public int IdentityRotation { get; internal set; }
        /// <summary>Corona de dos ramas v0.8.4: capítulo no
        /// lineal (8 salas en anillo + centro + atajo norte).
        /// Sin reordenar entre visitas (opción D excluida).</summary>
        public bool IsCorona { get; internal set; }
        public int FloorIndex { get; internal set; }
        public FloorRoomRole[] RoomRoles { get; internal set; }
            = System.Array.Empty<FloorRoomRole>();
        /// <summary>True solo en el tercer piso: el centro es
        /// la Cámara de la Campana con Tollan. En pisos 1-2 el
        /// centro es la escalera de bajada.</summary>
        public bool IsBellChamber { get; internal set; }
        /// <summary>Sellos de la bajada que exige la puerta del
        /// centro/escalera (piso+1 en la Bajada, 3 en Anillo).</summary>
        public int SealsRequiredForCenterDoor { get; internal set; }
            = RingMapGenerator.SealsRequiredForCenter;
        /// <summary>Salas medias (2-5) con mecanismo de sello.</summary>
        public int[] MechanismChamberIds { get; internal set; }
            = System.Array.Empty<int>();
        /// <summary>Sala Evento con alma menor atrapada.</summary>
        public int MinorSoulChamberId { get; internal set; } = -1;
        /// <summary>Posiciones de mecanismo/alma por sala.</summary>
        public Float2[] MechanismPoints { get; internal set; }
            = System.Array.Empty<Float2>();

        /// <summary>The chamber hosting <paramref name="sector"/> this run.</summary>
        public RingChamber ChamberBySector(RingSector sector)
        {
            foreach (RingChamber chamber in Chambers)
                if (chamber.Sector == sector)
                    return chamber;
            return null;
        }

        /// <summary>
        /// Which area contains a world point, for fog and activation.
        /// Precedence on shared edges: secret alcove, then chamber, then
        /// center, then corridor. The center-door passage through the
        /// inner block counts as the south corridor, never as the
        /// center (B-1: counting it as center could activate the boss
        /// with the player south of the gate and softlock the run).
        /// False outside the map: the solid inner block around the
        /// center, unchosen alcoves and NaN points have no area.
        /// </summary>
        public bool TryGetAreaAt(Float2 point, out int areaId)
        {
            if (float.IsNaN(point.X) || float.IsNaN(point.Y))
            {
                areaId = -1;
                return false;
            }
            foreach (RingSecretSocket socket in Secrets)
            {
                if (socket.AlcoveRect.Contains(point))
                {
                    areaId = socket.AreaId;
                    return true;
                }
            }
            foreach (RingChamber chamber in Chambers)
            {
                if (chamber.Rect.Contains(point))
                {
                    areaId = chamber.AreaId;
                    return true;
                }
            }
            if (CenterRect.Contains(point))
            {
                areaId = CenterAreaId;
                return true;
            }
            RingDoor centerDoor = Doors[CenterDoorId];
            if (centerDoor.HasPassageRect &&
                centerDoor.PassageRect.Contains(point))
            {
                areaId = centerDoor.AreaB;
                return true;
            }
            foreach (RingArea area in Areas)
            {
                if (area.Kind == RingAreaKind.Corridor && area.Rect.Contains(point))
                {
                    areaId = area.Id;
                    return true;
                }
            }
            areaId = -1;
            return false;
        }

        /// <summary>
        /// B4 activation check for a chamber encounter: the player's
        /// whole disc is inside the chamber rect and its center is at
        /// least <see cref="RingActivation.DoorClearance"/> from the
        /// chamber door segment, so the closing gate can neither clip
        /// the player nor seal them outside. Gameplay adds the brief
        /// grace period on top; this is the pure geometry gate.
        /// </summary>
        public bool CanActivateChamber(
            int chamberId, Float2 playerPos,
            float playerRadius = RingActivation.DefaultPlayerRadius)
        {
            if (chamberId < 0 || chamberId >= Chambers.Length)
                throw new ArgumentException(
                    "Chamber " + chamberId + " does not exist in the ring.",
                    nameof(chamberId));
            RingChamber chamber = Chambers[chamberId];
            if (!RingActivation.IsFullyInside(
                    chamber.Rect, playerPos, playerRadius))
                return false;
            // Corona: lejos de TODAS las puertas de la sala,
            // no solo de la principal; si no, una reja lateral
            // cerraría sobre el jugador al entrar por ella.
            int[] doorIds = chamber.DoorIds != null &&
                            chamber.DoorIds.Length > 0
                ? chamber.DoorIds
                : new[] { chamber.DoorId, chamber.ExitDoorId };
            foreach (int doorId in doorIds)
            {
                if (doorId < 0 || doorId >= Doors.Length)
                    continue;
                RingDoor door = Doors[doorId];
                if (RingActivation.DistanceToSegment(
                        playerPos, door.SegmentA,
                        door.SegmentB) <
                    RingActivation.DoorClearance - 0.0001f)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// B4 activation check for the boss: the player's whole disc is
        /// inside <see cref="CenterRect"/> and clear of the center door
        /// segment. Points in the passage or the corridor never
        /// activate the boss, so the center gate closing on its segment
        /// cannot softlock the run (B-1).
        /// </summary>
        public bool CanActivateBoss(
            Float2 playerPos,
            float playerRadius = RingActivation.DefaultPlayerRadius)
        {
            RingDoor door = Doors[CenterDoorId];
            return RingActivation.IsFullyInsideAndClearOfDoor(
                CenterRect, playerPos, playerRadius,
                door.SegmentA, door.SegmentB, RingActivation.DoorClearance);
        }
    }

    /// <summary>
    /// Pure B4 activation geometry: an encounter may only start with the
    /// player completely inside the arena and far enough from the door
    /// segment that the closing gate cannot clip or trap them.
    /// </summary>
    public static class RingActivation
    {
        /// <summary>Player disc radius (PlayerData.radius).</summary>
        public const float DefaultPlayerRadius = 0.35f;

        /// <summary>Minimum distance from the player center to a door
        /// segment for activation. Covers the player radius plus the
        /// gate collider thickness with margin.</summary>
        public const float DoorClearance = 1.6f;

        /// <summary>True when the whole disc of <paramref name="radius"/>
        /// around <paramref name="point"/> lies inside
        /// <paramref name="rect"/> (touching a wall counts as inside).
        /// NaN points and negative/NaN radii are never inside.</summary>
        public static bool IsFullyInside(FloatRect rect, Float2 point, float radius)
        {
            if (float.IsNaN(point.X) || float.IsNaN(point.Y) ||
                float.IsNaN(radius) || radius < 0f)
                return false;
            // Inclusive within float tolerance: a disc exactly touching
            // a wall counts as fully inside.
            const float tol = 0.0001f;
            return point.X - radius >= rect.MinX - tol &&
                   point.X + radius <= rect.MaxX + tol &&
                   point.Y - radius >= rect.MinY - tol &&
                   point.Y + radius <= rect.MaxY + tol;
        }

        /// <summary>Distance from a point to a segment (0 on the segment).</summary>
        public static float DistanceToSegment(Float2 point, Float2 a, Float2 b)
        {
            Float2 ab = b - a;
            float lengthSquared = ab.LengthSquared;
            float t = lengthSquared <= 0f
                ? 0f
                : Float2.Dot(point - a, ab) / lengthSquared;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Float2.Distance(point, a + ab * t);
        }

        /// <summary>
        /// The B4 gate: fully inside <paramref name="rect"/> and at
        /// least <paramref name="doorClearance"/> from the door segment
        /// (exactly the clearance counts as clear).
        /// </summary>
        public static bool IsFullyInsideAndClearOfDoor(
            FloatRect rect, Float2 point, float radius,
            Float2 doorA, Float2 doorB, float doorClearance)
        {
            if (float.IsNaN(doorClearance) || doorClearance < 0f)
                return false;
            return IsFullyInside(rect, point, radius) &&
                   DistanceToSegment(point, doorA, doorB) >=
                       doorClearance - 0.0001f;
        }
    }

    /// <summary>
    /// Deterministic Ring generator (design v0.3, resolutions B1/B3/B9).
    /// Geometry is fixed; the seed rotates the six sector+family+role
    /// packages together around the ring (preserving seal/service
    /// alternation), picks 3 of 6 secret sockets, an obstacle template
    /// per chamber and the hybrid composition of every wave. Randomness
    /// comes from per-purpose sub-seeds, so composition rolls can never
    /// reshuffle layout or secrets. Candidates are checked with
    /// <see cref="Validate"/> and regenerated from a derived seed with a
    /// capped number of attempts, like the 0.2 graph generator.
    /// </summary>
    public static class RingMapGenerator
    {
        public const int CurrentGeneratorVersion = 2;
        public const int ChamberCount = 6;
        public const int SecretCount = 3;
        public const int SealsRequiredForCenter = 3;
        public const float DoorWidth = 2.4f;

        /// <summary>Validated arena ceiling (0.2 RoomController splits
        /// waves above 4): no effective wave ever spawns more than this
        /// many enemies simultaneously, extras included (B-2).</summary>
        public const int MaxSimultaneousPerWave = 4;

        /// <summary>Extra companions pre-rolled per base wave; the seal
        /// tier applies at most this many.</summary>
        public const int MaxExtraCompanionsPerWave = 2;

        // Sub-seed purposes. Fixed forever: changing them reshuffles every
        // shared v2 seed, so new purposes get new numbers. 101+ keeps them
        // clear of the v1 graph purposes (1-5).
        public const int PurposeRingLayout = 101;
        public const int PurposeRingSecrets = 102;
        public const int PurposeRingComposition = 103;
        public const int PurposeRingTemplates = 104;
        public const int PurposeRingTolls = 105;
        public const int PurposeRingSecretRewards = 106;
        public const int PurposeRingExtraCompanions = 107;

        private const int MaxAttempts = 64;
        private const string SeedCodeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        // Fixed B1 geometry. Chamber slots clockwise from north-west.
        private static readonly FloatRect[] ChamberRects =
        {
            new FloatRect(-21f, 10.5f, 14f, 9f),   // 0 NW
            new FloatRect(-7f, 10.5f, 14f, 9f),    // 1 N
            new FloatRect(7f, 10.5f, 14f, 9f),     // 2 NE
            new FloatRect(7f, -19.5f, 14f, 9f),    // 3 SE
            new FloatRect(-7f, -19.5f, 14f, 9f),   // 4 S
            new FloatRect(-21f, -19.5f, 14f, 9f),  // 5 SW
        };

        private static readonly FloatRect CenterRectValue =
            new FloatRect(-8f, -4.5f, 16f, 9f);
        private static readonly FloatRect CorridorInnerValue =
            new FloatRect(-11f, -7.5f, 22f, 15f);
        private static readonly FloatRect CorridorOuterValue =
            new FloatRect(-17f, -10.5f, 34f, 21f);

        // South, west, north, east: the annulus between inner and outer.
        private static readonly FloatRect[] CorridorRectValues =
        {
            new FloatRect(-17f, -10.5f, 34f, 3f),
            new FloatRect(-17f, -7.5f, 6f, 15f),
            new FloatRect(-17f, 7.5f, 34f, 3f),
            new FloatRect(11f, -7.5f, 6f, 15f),
        };

        private static readonly Float2 EntryPointValue = new Float2(0f, -9f);

        // Chambers span x[-21,21]; alcoves reach y[-23.5,23.5].
        private static readonly FloatRect WorldBoundsValue =
            new FloatRect(-21f, -23.5f, 42f, 47f);

        // Area ids: chambers 0-5, center 6, corridor S/W/N/E 7-10,
        // chosen secrets 11-13.
        private const int CenterArea = 6;
        private const int CorridorSouthArea = 7;
        private const int CorridorWestArea = 8;
        private const int CorridorNorthArea = 9;
        private const int CorridorEastArea = 10;

        // Packages in ring order, alternating seal/service so rotation
        // never puts two seal chambers side by side (B3).
        private static readonly RingSector[] PackageSectors =
        {
            RingSector.Forja, RingSector.Taller, RingSector.Catacumbas,
            RingSector.CriptaBaja, RingSector.Archivo, RingSector.JardinDeCeniza,
        };

        private static readonly RingRole[] PackageRoles =
        {
            RingRole.Seal, RingRole.Shop, RingRole.Seal,
            RingRole.Chest, RingRole.Seal, RingRole.Rest,
        };

        // Obstacle templates in chamber-local door-relative coordinates:
        // u across the 14 width, v depth from the door wall (0..9).
        // Validated to keep the door, the interactable at (7, 4.5) and
        // every spawn candidate clear.
        private static readonly float[][][] ObstacleTemplates =
        {
            new[] // two pillars
            {
                new[] { 3f, 3.5f, 1.2f, 1.2f },
                new[] { 9.8f, 3.5f, 1.2f, 1.2f },
            },
            new[] // back benches
            {
                new[] { 2.5f, 6.2f, 2f, 0.8f },
                new[] { 9.5f, 6.2f, 2f, 0.8f },
            },
            new[] // four posts
            {
                new[] { 2f, 2.5f, 1f, 1f },
                new[] { 11f, 2.5f, 1f, 1f },
                new[] { 2f, 5.6f, 1f, 1f },
                new[] { 11f, 5.6f, 1f, 1f },
            },
            new[] // side bars, clear of the mid-depth spawn candidates
            {
                new[] { 0.6f, 5.8f, 2.2f, 0.8f },
                new[] { 11.2f, 5.8f, 2.2f, 0.8f },
            },
        };

        public static int ObstacleTemplateCount => ObstacleTemplates.Length;

        // Spawn candidates in the same local frame, around the whole
        // perimeter (B-2): back row, both sides and front corners, so a
        // full wave fits at distance >= 4 from the player wherever they
        // stand. Every candidate keeps clearance from every obstacle
        // template and at least 2 units from the door segment; the
        // planner still filters by live player distance and line of
        // sight and has a grid fallback behind these.
        private static readonly Float2[] SpawnLocalPoints =
        {
            // Back row.
            new Float2(2.6f, 7.7f), new Float2(4.4f, 7.7f),
            new Float2(6.2f, 7.7f), new Float2(7.8f, 7.7f),
            new Float2(9.6f, 7.7f), new Float2(11.4f, 7.7f),
            // Sides.
            new Float2(1.2f, 2.2f), new Float2(1.2f, 4.2f),
            new Float2(1.2f, 7.9f), new Float2(12.8f, 2.2f),
            new Float2(12.8f, 4.2f), new Float2(12.8f, 7.9f),
            // Front, clear of the door segment.
            new Float2(1.8f, 1.6f), new Float2(4.2f, 1.4f),
            new Float2(9.8f, 1.4f), new Float2(12.2f, 1.6f),
        };

        /// <summary>
        /// Generates the ring for <paramref name="seed"/>. Same seed, same
        /// ring, on every platform. Throws if no valid candidate is found
        /// within the attempt cap (unreachable with the current
        /// construction, which is valid by design).
        /// </summary>
        public static RingMap Generate(ulong seed)
        {
            string lastError = null;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                ulong workSeed = attempt == 0
                    ? seed
                    : RunGraphGenerator.DeriveSubSeed(seed, 2000 + attempt);
                RingMap candidate = Build(seed, workSeed);
                string error;
                if (Validate(candidate, out error))
                    return candidate;
                lastError = error;
            }
            throw new InvalidOperationException(
                "Could not generate a valid ring for seed " + seed +
                " after " + MaxAttempts + " attempts. Last error: " + lastError);
        }

        /// <summary>
        /// Difficulty tier from seals already obtained (B3: scaling by
        /// progress, not by position). 0, 1 or 2; a third seal means the
        /// boss, which has its own balance.
        /// </summary>
        public static int ScalingTier(int sealsObtained)
        {
            if (sealsObtained < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(sealsObtained), "Seals obtained must not be negative.");
            return sealsObtained > 2 ? 2 : sealsObtained;
        }

        /// <summary>Extra companions each base wave gains at this seal
        /// tier (0, 1 or 2). Applied in Core by
        /// <see cref="EffectiveWaves"/>, never ad hoc by gameplay.</summary>
        public static int ExtraCompanionsForSeals(int sealsObtained)
        {
            return ScalingTier(sealsObtained);
        }

        /// <summary>
        /// The waves an encounter actually spawns (B-2): each base wave
        /// plus the first <see cref="ExtraCompanionsForSeals"/> of its
        /// pre-rolled extra companions, chunked so no wave exceeds
        /// <see cref="MaxSimultaneousPerWave"/> simultaneous enemies.
        /// Overflow becomes sequential reinforcement sub-waves (5 splits
        /// 3+2, 6 splits 3+3) that gameplay spawns when the previous
        /// sub-wave is cleared, exactly like the 0.2 wave split. Every
        /// sub-wave stays hybrid and the elite (if any) stays in the
        /// first sub-wave of its base wave: base spawns are ordered
        /// alternating by pattern with the elite first, and the extras
        /// are rolled to keep the trailing sub-wave mixed.
        /// <paramref name="sealsObtained"/> is read once when the
        /// encounter starts; a chamber's own seal is claimed after
        /// clearing, so the tier cannot change mid-encounter.
        /// </summary>
        public static RingWave[] EffectiveWaves(
            RingChamber chamber, int sealsObtained)
        {
            if (chamber == null)
                throw new ArgumentNullException(nameof(chamber));
            if (chamber.Waves == null || chamber.ExtraCompanions == null ||
                chamber.ExtraCompanions.Length != chamber.Waves.Length)
                throw new ArgumentException(
                    "Chamber composition is malformed; validate the map first.",
                    nameof(chamber));
            int extras = ExtraCompanionsForSeals(sealsObtained);
            var result = new List<RingWave>();
            for (int w = 0; w < chamber.Waves.Length; w++)
            {
                // A malformed composition is a caller bug with a clear
                // exception, never a NullReference/IndexOutOfRange
                // crash halfway through building the waves.
                if (chamber.Waves[w] == null ||
                    chamber.Waves[w].Spawns == null ||
                    chamber.ExtraCompanions[w] == null ||
                    chamber.ExtraCompanions[w].Length < extras)
                    throw new ArgumentException(
                        "Chamber composition is malformed; " +
                        "validate the map first.",
                        nameof(chamber));
                var combined = new List<RingSpawn>(chamber.Waves[w].Spawns);
                for (int i = 0; i < extras; i++)
                    combined.Add(chamber.ExtraCompanions[w][i]);
                foreach (RingSpawn spawn in combined)
                    if (spawn == null)
                        throw new ArgumentException(
                            "Chamber composition is malformed; " +
                            "validate the map first.",
                            nameof(chamber));

                int chunks = (combined.Count + MaxSimultaneousPerWave - 1) /
                             MaxSimultaneousPerWave;
                int index = 0;
                for (int chunk = 0; chunk < chunks; chunk++)
                {
                    int remaining = combined.Count - index;
                    int size = (remaining + (chunks - chunk) - 1) /
                               (chunks - chunk);
                    result.Add(new RingWave(
                        combined.GetRange(index, size)));
                    index += size;
                }
            }
            return result.ToArray();
        }

        private static RingMap Build(ulong seed, ulong workSeed)
        {
            var layoutRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingLayout));
            var secretsRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingSecrets));
            var compositionRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingComposition));
            var templatesRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingTemplates));
            var tollsRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingTolls));
            var rewardsRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingSecretRewards));
            var extrasRng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(workSeed, PurposeRingExtraCompanions));

            int rotation = layoutRng.NextInt(ChamberCount);

            // Choose 3 of 6 secret sockets, kept in socket order.
            var socketOrder = new[] { 0, 1, 2, 3, 4, 5 };
            for (int i = socketOrder.Length - 1; i > 0; i--)
            {
                int j = secretsRng.NextInt(i + 1);
                int swap = socketOrder[i];
                socketOrder[i] = socketOrder[j];
                socketOrder[j] = swap;
            }
            var chosenSockets = new HashSet<int>();
            for (int i = 0; i < SecretCount; i++)
                chosenSockets.Add(socketOrder[i]);

            var sockets = new RingSecretSocket[ChamberCount];
            var secrets = new List<RingSecretSocket>();
            int nextSecretArea = CorridorEastArea + 1;
            int nextSecretDoor = ChamberCount + 1 + 4; // after chamber+center+joins
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                FloatRect chamberRect = ChamberRects[slot];
                bool north = chamberRect.MinY > 0f;
                float centerX = chamberRect.Center.X;
                float exteriorY = north ? chamberRect.MaxY : chamberRect.MinY;
                var socket = new RingSecretSocket
                {
                    Id = slot,
                    ChamberId = slot,
                    AlcoveRect = new FloatRect(
                        centerX - 2.5f, north ? exteriorY : exteriorY - 4f, 5f, 4f),
                    WallSegmentA = new Float2(centerX - DoorWidth * 0.5f, exteriorY),
                    WallSegmentB = new Float2(centerX + DoorWidth * 0.5f, exteriorY),
                    IsChosen = chosenSockets.Contains(slot),
                    Reward = (RingSecretReward)rewardsRng.NextInt(3),
                    AreaId = -1,
                    DoorId = -1,
                };
                if (socket.IsChosen)
                {
                    socket.AreaId = nextSecretArea++;
                    socket.DoorId = nextSecretDoor++;
                    secrets.Add(socket);
                }
                sockets[slot] = socket;
            }

            var chambers = new RingChamber[ChamberCount];
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                int package = (slot + rotation) % ChamberCount;
                FloatRect rect = ChamberRects[slot];
                int templateIndex = templatesRng.NextInt(ObstacleTemplates.Length);
                RingWave[] waves = BuildComposition(
                    PackageSectors[package], PackageRoles[package],
                    ref compositionRng);
                chambers[slot] = new RingChamber
                {
                    Id = slot,
                    Rect = rect,
                    Sector = PackageSectors[package],
                    Role = PackageRoles[package],
                    AreaId = slot,
                    DoorId = slot,
                    SecretSocketId = slot,
                    ObstacleTemplateIndex = templateIndex,
                    Obstacles = BuildObstacles(rect, templateIndex),
                    SpawnPoints = BuildSpawnPoints(rect),
                    InteractablePoint = LocalToWorld(rect, new Float2(7f, 4.5f)),
                    Waves = waves,
                    ExtraCompanions = BuildExtraCompanions(
                        PackageSectors[package], waves, ref extrasRng),
                    TollSpawns = BuildTollSpawns(
                        PackageSectors[package], ref tollsRng),
                };
            }

            var areas = new List<RingArea>();
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                areas.Add(new RingArea
                {
                    Id = slot,
                    Kind = RingAreaKind.Chamber,
                    Rect = ChamberRects[slot],
                    ChamberId = slot,
                    SocketId = -1,
                });
            }
            areas.Add(new RingArea
            {
                Id = CenterArea,
                Kind = RingAreaKind.Center,
                Rect = CenterRectValue,
                ChamberId = -1,
                SocketId = -1,
            });
            int[] corridorAreas =
                { CorridorSouthArea, CorridorWestArea, CorridorNorthArea, CorridorEastArea };
            for (int i = 0; i < corridorAreas.Length; i++)
            {
                areas.Add(new RingArea
                {
                    Id = corridorAreas[i],
                    Kind = RingAreaKind.Corridor,
                    Rect = CorridorRectValues[i],
                    ChamberId = -1,
                    SocketId = -1,
                });
            }
            foreach (RingSecretSocket socket in secrets)
            {
                areas.Add(new RingArea
                {
                    Id = socket.AreaId,
                    Kind = RingAreaKind.Secret,
                    Rect = socket.AlcoveRect,
                    ChamberId = -1,
                    SocketId = socket.Id,
                });
            }

            var doors = new List<RingDoor>();
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                FloatRect rect = ChamberRects[slot];
                bool north = rect.MinY > 0f;
                float wallY = north ? rect.MinY : rect.MaxY;
                float centerX = rect.Center.X;
                doors.Add(new RingDoor
                {
                    Id = slot,
                    Kind = RingDoorKind.Chamber,
                    AreaA = slot,
                    AreaB = north ? CorridorNorthArea : CorridorSouthArea,
                    SegmentA = new Float2(centerX - DoorWidth * 0.5f, wallY),
                    SegmentB = new Float2(centerX + DoorWidth * 0.5f, wallY),
                    RequiresSeals = 0,
                });
            }
            int centerDoorId = doors.Count;
            doors.Add(new RingDoor
            {
                Id = centerDoorId,
                Kind = RingDoorKind.Center,
                AreaA = CenterArea,
                AreaB = CorridorSouthArea,
                SegmentA = new Float2(-DoorWidth * 0.5f, CenterRectValue.MinY),
                SegmentB = new Float2(DoorWidth * 0.5f, CenterRectValue.MinY),
                RequiresSeals = SealsRequiredForCenter,
                HasPassageRect = true,
                PassageRect = new FloatRect(
                    -DoorWidth * 0.5f, CorridorInnerValue.MinY,
                    DoorWidth, CenterRectValue.MinY - CorridorInnerValue.MinY),
            });
            // Corridor joins: the shared edge of neighbouring segments.
            AddJoin(doors, CorridorSouthArea, CorridorWestArea,
                new Float2(-17f, -7.5f), new Float2(-11f, -7.5f));
            AddJoin(doors, CorridorWestArea, CorridorNorthArea,
                new Float2(-17f, 7.5f), new Float2(-11f, 7.5f));
            AddJoin(doors, CorridorNorthArea, CorridorEastArea,
                new Float2(11f, 7.5f), new Float2(17f, 7.5f));
            AddJoin(doors, CorridorEastArea, CorridorSouthArea,
                new Float2(11f, -7.5f), new Float2(17f, -7.5f));
            foreach (RingSecretSocket socket in secrets)
            {
                doors.Add(new RingDoor
                {
                    Id = socket.DoorId,
                    Kind = RingDoorKind.SecretWall,
                    AreaA = socket.ChamberId,
                    AreaB = socket.AreaId,
                    SegmentA = socket.WallSegmentA,
                    SegmentB = socket.WallSegmentB,
                    RequiresSeals = 0,
                });
            }

            return new RingMap
            {
                Seed = seed,
                GeneratorVersion = CurrentGeneratorVersion,
                SeedCode = MakeSeedCode(seed),
                Chambers = chambers,
                Areas = areas.ToArray(),
                Doors = doors.ToArray(),
                SecretSockets = sockets,
                Secrets = secrets.ToArray(),
                WorldBounds = WorldBoundsValue,
                CenterRect = CenterRectValue,
                CorridorInnerRect = CorridorInnerValue,
                CorridorOuterRect = CorridorOuterValue,
                CorridorRects = (FloatRect[])CorridorRectValues.Clone(),
                EntryPoint = EntryPointValue,
                EntryAreaId = CorridorSouthArea,
                CenterAreaId = CenterArea,
                CenterDoorId = centerDoorId,
            };
        }

        private static void AddJoin(
            List<RingDoor> doors, int areaA, int areaB, Float2 a, Float2 b)
        {
            doors.Add(new RingDoor
            {
                Id = doors.Count,
                Kind = RingDoorKind.CorridorJoin,
                AreaA = areaA,
                AreaB = areaB,
                SegmentA = a,
                SegmentB = b,
                RequiresSeals = 0,
            });
        }

        private static Float2 LocalToWorld(FloatRect chamberRect, Float2 local)
        {
            bool north = chamberRect.MinY > 0f;
            return new Float2(
                chamberRect.MinX + local.X,
                north ? chamberRect.MinY + local.Y : chamberRect.MaxY - local.Y);
        }

        private static FloatRect[] BuildObstacles(FloatRect chamberRect, int templateIndex)
        {
            float[][] template = ObstacleTemplates[templateIndex];
            bool north = chamberRect.MinY > 0f;
            var obstacles = new FloatRect[template.Length];
            for (int i = 0; i < template.Length; i++)
            {
                float u = template[i][0];
                float v = template[i][1];
                float w = template[i][2];
                float h = template[i][3];
                obstacles[i] = new FloatRect(
                    chamberRect.MinX + u,
                    north ? chamberRect.MinY + v : chamberRect.MaxY - (v + h),
                    w, h);
            }
            return obstacles;
        }

        private static Float2[] BuildSpawnPoints(FloatRect chamberRect)
        {
            var points = new Float2[SpawnLocalPoints.Length];
            for (int i = 0; i < SpawnLocalPoints.Length; i++)
                points[i] = LocalToWorld(chamberRect, SpawnLocalPoints[i]);
            return points;
        }

        // Hybrid composition (B3): seal chambers get 2 waves, the second
        // with 1 elite hybrid plus companions; services get 1-2 waves and
        // the chest chamber's second wave carries its guarding elite.
        // Every wave mixes at least two base patterns and never exceeds
        // the simultaneous ceiling; seal-tier extras chunk on top of
        // these base waves (see EffectiveWaves).
        private static RingWave[] BuildComposition(
            RingSector sector, RingRole role, ref SplitMix64 rng)
        {
            switch (role)
            {
                case RingRole.Seal:
                    return new[]
                    {
                        BuildWave(sector, 3 + rng.NextInt(2), -1, ref rng),
                        BuildWave(sector, 4, 0, ref rng),
                    };
                case RingRole.Chest:
                    return new[]
                    {
                        BuildWave(sector, 3, -1, ref rng),
                        BuildWave(sector, 3, 0, ref rng),
                    };
                default: // Shop, Rest
                {
                    int waveCount = 1 + rng.NextInt(2);
                    var waves = new RingWave[waveCount];
                    for (int i = 0; i < waveCount; i++)
                        waves[i] = BuildWave(sector, 3 + rng.NextInt(2), -1, ref rng);
                    return waves;
                }
            }
        }

        private static RingWave BuildWave(
            RingSector sector, int count, int eliteIndex, ref SplitMix64 rng)
        {
            var patterns = new EnemyPattern[count];
            for (int i = 0; i < count; i++)
                patterns[i] = PickPattern(sector, ref rng);

            bool hybrid = false;
            for (int i = 1; i < count; i++)
                if (patterns[i] != patterns[0])
                    hybrid = true;
            if (!hybrid && count > 1)
            {
                // Force the mix: flip one non-elite spawn to the next pattern.
                int flip = eliteIndex == count - 1 ? count - 2 : count - 1;
                patterns[flip] = (EnemyPattern)(((int)patterns[0] + 1) % 3);
            }

            var spawns = new List<RingSpawn>(count);
            for (int i = 0; i < count; i++)
            {
                spawns.Add(new RingSpawn(
                    patterns[i],
                    RingVariants.IdFor(sector, patterns[i]),
                    i == eliteIndex));
            }
            return new RingWave(OrderSpawns(spawns));
        }

        // Orders a wave elite-first, then alternating patterns as much as
        // possible. EffectiveWaves relies on this: any prefix of 3 is
        // hybrid, and the elite leads its first sub-wave.
        private static List<RingSpawn> OrderSpawns(List<RingSpawn> spawns)
        {
            var remaining = new List<RingSpawn>(spawns);
            var ordered = new List<RingSpawn>(spawns.Count);
            foreach (RingSpawn spawn in spawns)
            {
                if (spawn.IsElite)
                {
                    ordered.Add(spawn);
                    remaining.Remove(spawn);
                    break;
                }
            }
            while (remaining.Count > 0)
            {
                RingSpawn best = null;
                int bestCount = -1;
                foreach (RingSpawn candidate in remaining)
                {
                    if (ordered.Count > 0 &&
                        candidate.Pattern == ordered[ordered.Count - 1].Pattern)
                        continue;
                    int count = 0;
                    foreach (RingSpawn other in remaining)
                        if (other.Pattern == candidate.Pattern)
                            count++;
                    if (count > bestCount)
                    {
                        best = candidate;
                        bestCount = count;
                    }
                }
                if (best == null)
                    best = remaining[0];
                ordered.Add(best);
                remaining.Remove(best);
            }
            return ordered;
        }

        // Extra companions per base wave (sub-seed 107), rolled after the
        // base composition is known so the trailing reinforcement
        // sub-wave stays hybrid: the first extra never repeats the last
        // base spawn's pattern and the two extras never repeat each
        // other. See EffectiveWaves for the chunk shapes this covers.
        private static RingSpawn[][] BuildExtraCompanions(
            RingSector sector, RingWave[] waves, ref SplitMix64 rng)
        {
            var extras = new RingSpawn[waves.Length][];
            for (int w = 0; w < waves.Length; w++)
            {
                RingWave wave = waves[w];
                EnemyPattern lastBase =
                    wave.Spawns[wave.Spawns.Count - 1].Pattern;
                EnemyPattern first = PickPattern(sector, ref rng);
                if (first == lastBase)
                    first = (EnemyPattern)(((int)first + 1) % 3);
                EnemyPattern second = PickPattern(sector, ref rng);
                if (second == first)
                    second = (EnemyPattern)(((int)second + 1) % 3);
                extras[w] = new[]
                {
                    new RingSpawn(first, RingVariants.IdFor(sector, first), false),
                    new RingSpawn(second, RingVariants.IdFor(sector, second), false),
                };
            }
            return extras;
        }

        // Toll hybrids per chamber (sub-seed 105): two reward-less
        // hybrids of the chamber's sector, patterns always mixed, never
        // elite. Rolled in slot order, independent of layout rolls.
        private static RingSpawn[] BuildTollSpawns(
            RingSector sector, ref SplitMix64 rng)
        {
            EnemyPattern first = PickPattern(sector, ref rng);
            EnemyPattern second = PickPattern(sector, ref rng);
            if (second == first)
                second = (EnemyPattern)(((int)second + 1) % 3);
            return new[]
            {
                new RingSpawn(first, RingVariants.IdFor(sector, first), false),
                new RingSpawn(second, RingVariants.IdFor(sector, second), false),
            };
        }

        // Sector flavour as weights over (Chaser, Shooter, Fan): Forja
        // rushes, Catacumbas fans out, Archivo shoots, the garden is soft
        // and balanced. Stats/tints per variant are Data-layer balance.
        private static EnemyPattern PickPattern(RingSector sector, ref SplitMix64 rng)
        {
            int chaser, shooter, fan;
            switch (sector)
            {
                case RingSector.Forja: chaser = 5; shooter = 3; fan = 2; break;
                case RingSector.Catacumbas: chaser = 5; shooter = 2; fan = 3; break;
                case RingSector.Archivo: chaser = 3; shooter = 5; fan = 2; break;
                case RingSector.JardinDeCeniza: chaser = 3; shooter = 3; fan = 3; break;
                case RingSector.Taller: chaser = 4; shooter = 3; fan = 3; break;
                default: chaser = 4; shooter = 2; fan = 4; break; // CriptaBaja
            }
            int roll = rng.NextInt(chaser + shooter + fan);
            if (roll < chaser)
                return EnemyPattern.Chaser;
            return roll < chaser + shooter ? EnemyPattern.Shooter : EnemyPattern.Fan;
        }

        /// <summary>
        /// Encodes a seed as its shareable ring code: "v2-" plus the full
        /// 64-bit seed in 13 base32 characters, the same payload format as
        /// the v1 graph code so codes stay familiar. Different seeds
        /// always produce different codes.
        /// </summary>
        public static string MakeSeedCode(ulong seed)
        {
            var chars = new char[13];
            ulong remaining = seed;
            for (int i = chars.Length - 1; i >= 0; i--)
            {
                chars[i] = SeedCodeAlphabet[(int)(remaining & 31UL)];
                remaining >>= 5;
            }
            return "v" + CurrentGeneratorVersion + "-" + new string(chars);
        }

        /// <summary>
        /// Parses a shareable ring code back to its seed. Accepts
        /// surrounding whitespace and lowercase. Returns false for any
        /// malformed code and for a version this generator does not know
        /// (including v1 card-graph codes); in the version case
        /// <paramref name="version"/> still reports the code's version so
        /// the UI can warn, while <paramref name="seed"/> stays 0.
        /// </summary>
        public static bool TryParseSeedCode(string code, out ulong seed, out int version)
        {
            seed = 0;
            version = 0;
            if (string.IsNullOrWhiteSpace(code))
                return false;
            string trimmed = code.Trim();
            if (trimmed.Length < 2 || (trimmed[0] != 'v' && trimmed[0] != 'V'))
                return false;
            int dash = trimmed.IndexOf('-');
            if (dash < 2)
                return false;
            string versionPart = trimmed.Substring(1, dash - 1);
            if (versionPart.Length > 1 && versionPart[0] == '0')
                return false;
            foreach (char c in versionPart)
                if (c < '0' || c > '9')
                    return false;
            int parsedVersion;
            if (!int.TryParse(versionPart, out parsedVersion))
                return false;
            version = parsedVersion;

            string payload = trimmed.Substring(dash + 1);
            if (payload.Length != 13)
                return false;
            ulong value = 0;
            for (int i = 0; i < payload.Length; i++)
            {
                int digit = SeedCodeAlphabet.IndexOf(char.ToUpperInvariant(payload[i]));
                if (digit < 0)
                    return false;
                if (i == 0 && digit > 15)
                    return false;
                value = (value << 5) | (ulong)(uint)digit;
            }

            if (parsedVersion != CurrentGeneratorVersion)
                return false;
            seed = value;
            return true;
        }

        /// <summary>
        /// Checks every design guarantee of a ring, geometrically, not
        /// just by counts: fixed B1 geometry and world bounds; packages
        /// intact with 3 seals and 3 services; every door segment lying
        /// on the shared edge of the two areas it connects, with the
        /// right adjacency and Doors[i].Id == i (the center segment
        /// exactly on the center's south wall with its exact passage);
        /// secret alcoves flush against their host chamber's exterior
        /// wall, with Secrets holding the very socket objects of
        /// SecretSockets so alcove, reward and chosen state cannot
        /// diverge; obstacles, interactable and spawn candidates exactly
        /// the derived template/perimeter data; hybrid
        /// waves under the simultaneous ceiling at every seal tier with
        /// the B3 elite rules (seal and chest elites in the second wave,
        /// none in shop/rest); toll and extra-companion compositions;
        /// and door-to-door reachability (seals/services without
        /// secrets, center only with 3 seals, secrets optional leaves).
        /// Returns false with a human-readable <paramref name="error"/>
        /// instead of throwing, so it can gate generated candidates and
        /// reject mutated maps.
        /// </summary>
        public static bool Validate(RingMap map, out string error)
        {
            error = null;
            if (map == null)
            {
                error = "Map is null.";
                return false;
            }
            if (map.GeneratorVersion != CurrentGeneratorVersion)
            {
                error = "Unsupported generator version " + map.GeneratorVersion + ".";
                return false;
            }
            if (map.SeedCode != MakeSeedCode(map.Seed))
            {
                error = "Seed code '" + map.SeedCode + "' does not match the seed.";
                return false;
            }
            if (map.Chambers == null || map.Chambers.Length != ChamberCount ||
                map.Areas == null || map.Areas.Length != 14 ||
                map.Doors == null || map.Doors.Length != 14 ||
                map.SecretSockets == null ||
                map.SecretSockets.Length != ChamberCount ||
                map.Secrets == null || map.Secrets.Length != SecretCount ||
                map.CorridorRects == null || map.CorridorRects.Length != 4)
            {
                error = "Map is missing chambers, areas, doors or secrets.";
                return false;
            }
            if (!Near(map.CenterRect, CenterRectValue) ||
                !Near(map.CorridorInnerRect, CorridorInnerValue) ||
                !Near(map.CorridorOuterRect, CorridorOuterValue) ||
                !Near(map.WorldBounds, WorldBoundsValue) ||
                Math.Abs(map.EntryPoint.X - EntryPointValue.X) > 0.001f ||
                Math.Abs(map.EntryPoint.Y - EntryPointValue.Y) > 0.001f ||
                map.CenterAreaId != CenterArea ||
                map.EntryAreaId != CorridorSouthArea ||
                map.CenterDoorId != ChamberCount)
            {
                error = "Fixed B1 geometry does not match.";
                return false;
            }
            for (int i = 0; i < 4; i++)
            {
                if (!Near(map.CorridorRects[i], CorridorRectValues[i]))
                {
                    error = "Corridor segment " + i + " geometry does not match.";
                    return false;
                }
            }

            // Index-based readers everywhere assume Doors[i].Id == i;
            // pin it for every door, secret walls included.
            for (int i = 0; i < map.Doors.Length; i++)
            {
                if (map.Doors[i] == null || map.Doors[i].Id != i)
                {
                    error = "Door " + i + " is malformed.";
                    return false;
                }
            }
            // Secrets must hold the chosen socket objects themselves,
            // not copies: one object, so alcove, reward and chosen
            // state have a single source of truth.
            foreach (RingSecretSocket secret in map.Secrets)
            {
                if (secret == null || secret.Id < 0 ||
                    secret.Id >= ChamberCount ||
                    !object.ReferenceEquals(
                        secret, map.SecretSockets[secret.Id]))
                {
                    error = "Secrets does not hold the socket objects.";
                    return false;
                }
            }

            // Areas: fixed id table (chambers 0-5, center 6, corridor
            // S/W/N/E 7-10, chosen secrets 11-13), rects and back-links.
            for (int id = 0; id < map.Areas.Length; id++)
            {
                RingArea area = map.Areas[id];
                if (area == null || area.Id != id)
                {
                    error = "Area " + id + " is malformed.";
                    return false;
                }
                if (id < ChamberCount)
                {
                    if (area.Kind != RingAreaKind.Chamber ||
                        area.ChamberId != id || area.SocketId != -1 ||
                        !Near(area.Rect, ChamberRects[id]))
                    {
                        error = "Chamber area " + id + " is malformed.";
                        return false;
                    }
                }
                else if (id == CenterArea)
                {
                    if (area.Kind != RingAreaKind.Center ||
                        area.ChamberId != -1 || area.SocketId != -1 ||
                        !Near(area.Rect, CenterRectValue))
                    {
                        error = "Center area is malformed.";
                        return false;
                    }
                }
                else if (id <= CorridorEastArea)
                {
                    if (area.Kind != RingAreaKind.Corridor ||
                        area.ChamberId != -1 || area.SocketId != -1 ||
                        !Near(area.Rect, CorridorRectValues[id - CorridorSouthArea]))
                    {
                        error = "Corridor area " + id + " is malformed.";
                        return false;
                    }
                }
                else
                {
                    RingSecretSocket socket = map.Secrets[id - (CorridorEastArea + 1)];
                    if (socket == null || area.Kind != RingAreaKind.Secret ||
                        area.ChamberId != -1 || area.SocketId != socket.Id ||
                        socket.AreaId != id || !Near(area.Rect, socket.AlcoveRect))
                    {
                        error = "Secret area " + id + " is malformed.";
                        return false;
                    }
                }
            }
            if (!map.Areas[map.EntryAreaId].Rect.Contains(map.EntryPoint))
            {
                error = "Entry point is outside the entry area.";
                return false;
            }

            var sectors = new HashSet<RingSector>();
            int sealCount = 0;
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                RingChamber chamber = map.Chambers[slot];
                if (chamber == null || chamber.Id != slot ||
                    !Near(chamber.Rect, ChamberRects[slot]) ||
                    chamber.AreaId != slot || chamber.DoorId != slot ||
                    chamber.SecretSocketId != slot ||
                    chamber.Waves == null || chamber.Obstacles == null ||
                    chamber.SpawnPoints == null)
                {
                    error = "Chamber " + slot + " is malformed.";
                    return false;
                }
                if (!sectors.Add(chamber.Sector))
                {
                    error = "Sector " + chamber.Sector + " repeats.";
                    return false;
                }
                RingRole expectedRole;
                switch (chamber.Sector)
                {
                    case RingSector.Forja:
                    case RingSector.Catacumbas:
                    case RingSector.Archivo:
                        expectedRole = RingRole.Seal;
                        break;
                    case RingSector.Taller: expectedRole = RingRole.Shop; break;
                    case RingSector.CriptaBaja: expectedRole = RingRole.Chest; break;
                    case RingSector.JardinDeCeniza: expectedRole = RingRole.Rest; break;
                    default:
                        error = "Unknown sector " + (int)chamber.Sector + ".";
                        return false;
                }
                if (chamber.Role != expectedRole)
                {
                    error = "Package split: " + chamber.Sector +
                            " holds " + chamber.Role + ".";
                    return false;
                }
                if (chamber.Role == RingRole.Seal)
                    sealCount++;

                if (!ValidateComposition(chamber, out error))
                    return false;

                if (chamber.ObstacleTemplateIndex < 0 ||
                    chamber.ObstacleTemplateIndex >= ObstacleTemplates.Length ||
                    chamber.Obstacles.Length !=
                        ObstacleTemplates[chamber.ObstacleTemplateIndex].Length)
                {
                    error = "Obstacle template mismatch in chamber " + slot + ".";
                    return false;
                }
                FloatRect[] expectedObstacles = BuildObstacles(
                    ChamberRects[slot], chamber.ObstacleTemplateIndex);
                for (int i = 0; i < expectedObstacles.Length; i++)
                {
                    if (!Near(chamber.Obstacles[i], expectedObstacles[i]))
                    {
                        error = "Obstacle " + i + " is not its template " +
                                "rect in chamber " + slot + ".";
                        return false;
                    }
                }

                RingDoor door = map.Doors[chamber.DoorId];
                bool north = chamber.Rect.MinY > 0f;
                if (door == null || door.Id != chamber.DoorId ||
                    door.Kind != RingDoorKind.Chamber ||
                    door.AreaA != chamber.AreaId ||
                    door.AreaB != (north ? CorridorNorthArea : CorridorSouthArea) ||
                    door.RequiresSeals != 0 || door.HasPassageRect ||
                    Math.Abs(door.Width - DoorWidth) > 0.001f ||
                    Math.Abs(door.Center.X - chamber.Rect.Center.X) > 0.001f ||
                    !SegmentOnRectEdge(door.SegmentA, door.SegmentB, chamber.Rect) ||
                    !SegmentOnRectEdge(door.SegmentA, door.SegmentB,
                        map.Areas[door.AreaB].Rect))
                {
                    error = "Chamber " + slot +
                            " door is not on the shared chamber/corridor edge.";
                    return false;
                }

                if (!NearPoint(chamber.InteractablePoint,
                        LocalToWorld(ChamberRects[slot], new Float2(7f, 4.5f))) ||
                    !RectContainsInset(chamber.Rect, chamber.InteractablePoint, 0.5f))
                {
                    error = "Interactable is not its derived point in " +
                            "chamber " + slot + ".";
                    return false;
                }
                foreach (FloatRect obstacle in chamber.Obstacles)
                {
                    if (!RectInsideRect(obstacle, chamber.Rect) ||
                        DistancePointToRect(door.Center, obstacle) < 1.2f ||
                        DistancePointToRect(chamber.InteractablePoint, obstacle) < 1f)
                    {
                        error = "Obstacle blocks chamber " + slot + ".";
                        return false;
                    }
                }
                for (int i = 0; i < chamber.Obstacles.Length; i++)
                    for (int j = i + 1; j < chamber.Obstacles.Length; j++)
                        if (chamber.Obstacles[i].Overlaps(chamber.Obstacles[j]))
                        {
                            error = "Obstacles overlap in chamber " + slot + ".";
                            return false;
                        }

                Float2[] expectedSpawns = BuildSpawnPoints(ChamberRects[slot]);
                if (chamber.SpawnPoints.Length != expectedSpawns.Length)
                {
                    error = "Spawn candidates are not the perimeter set " +
                            "in chamber " + slot + ".";
                    return false;
                }
                for (int i = 0; i < expectedSpawns.Length; i++)
                {
                    if (!NearPoint(chamber.SpawnPoints[i], expectedSpawns[i]))
                    {
                        error = "Spawn candidate " + i + " is not its " +
                                "derived point in chamber " + slot + ".";
                        return false;
                    }
                }
                foreach (Float2 spawnPoint in chamber.SpawnPoints)
                {
                    if (!RectContainsInset(chamber.Rect, spawnPoint, 0.5f) ||
                        Float2.Distance(spawnPoint, map.EntryPoint) < 4f ||
                        RingActivation.DistanceToSegment(
                            spawnPoint, door.SegmentA, door.SegmentB) <
                            RingSpawnPlanner.MinDistanceFromDoor - 0.001f)
                    {
                        error = "Spawn point unsafe in chamber " + slot + ".";
                        return false;
                    }
                    foreach (FloatRect obstacle in chamber.Obstacles)
                    {
                        if (obstacle.Expanded(0.45f).Contains(spawnPoint))
                        {
                            error = "Spawn point inside obstacle in chamber " +
                                    slot + ".";
                            return false;
                        }
                    }
                }
            }
            if (sealCount != SealsRequiredForCenter)
            {
                error = "Expected 3 seal chambers, found " + sealCount + ".";
                return false;
            }

            // Center door and passage: segment on the center's south
            // edge, passage connecting it to the south corridor. The
            // passage is corridor area; the gate sits on the segment.
            RingDoor centerDoor = map.Doors[map.CenterDoorId];
            if (centerDoor == null || centerDoor.Id != map.CenterDoorId ||
                centerDoor.Kind != RingDoorKind.Center ||
                centerDoor.AreaA != CenterArea ||
                centerDoor.AreaB != CorridorSouthArea ||
                centerDoor.RequiresSeals != SealsRequiredForCenter ||
                // Exactly the south wall of the center, A left and B
                // right: any other edge would put the closing gate on
                // the wrong side of the boss chamber (B-1).
                !NearPoint(centerDoor.SegmentA,
                    new Float2(-DoorWidth * 0.5f, CenterRectValue.MinY)) ||
                !NearPoint(centerDoor.SegmentB,
                    new Float2(DoorWidth * 0.5f, CenterRectValue.MinY)) ||
                !centerDoor.HasPassageRect ||
                !Near(centerDoor.PassageRect, new FloatRect(
                    -DoorWidth * 0.5f, CorridorInnerValue.MinY, DoorWidth,
                    CenterRectValue.MinY - CorridorInnerValue.MinY)))
            {
                error = "Center door or passage is malformed.";
                return false;
            }

            // Corridor joins: the four shared edges of neighbouring
            // segments, each exactly once.
            var joinPairs = new HashSet<string>();
            for (int i = 0; i < 4; i++)
            {
                RingDoor join = map.Doors[ChamberCount + 1 + i];
                if (join == null || join.Id != ChamberCount + 1 + i ||
                    join.Kind != RingDoorKind.CorridorJoin ||
                    join.RequiresSeals != 0 || join.HasPassageRect ||
                    join.AreaA < CorridorSouthArea ||
                    join.AreaA > CorridorEastArea ||
                    join.AreaB < CorridorSouthArea ||
                    join.AreaB > CorridorEastArea ||
                    join.AreaA == join.AreaB ||
                    !SegmentOnRectEdge(join.SegmentA, join.SegmentB,
                        map.Areas[join.AreaA].Rect) ||
                    !SegmentOnRectEdge(join.SegmentA, join.SegmentB,
                        map.Areas[join.AreaB].Rect))
                {
                    error = "Corridor join " + i + " is malformed.";
                    return false;
                }
                int lo = Math.Min(join.AreaA, join.AreaB);
                int hi = Math.Max(join.AreaA, join.AreaB);
                if (!joinPairs.Add(lo + "-" + hi))
                {
                    error = "Corridor join repeats.";
                    return false;
                }
            }
            string[] expectedJoins =
            {
                CorridorSouthArea + "-" + CorridorWestArea,
                CorridorWestArea + "-" + CorridorNorthArea,
                CorridorNorthArea + "-" + CorridorEastArea,
                CorridorSouthArea + "-" + CorridorEastArea,
            };
            foreach (string pair in expectedJoins)
                if (!joinPairs.Contains(pair))
                {
                    error = "Missing corridor join " + pair + ".";
                    return false;
                }

            // Secret sockets: all six geometrically valid behind their
            // host's exterior wall; chosen ones consistent with Secrets,
            // their area and their cracked-wall door.
            var chosenIds = new HashSet<int>();
            foreach (RingSecretSocket socket in map.Secrets)
            {
                if (socket == null || !chosenIds.Add(socket.Id))
                {
                    error = "Chosen secret socket repeats.";
                    return false;
                }
            }
            int previousChosen = -1;
            foreach (RingSecretSocket socket in map.Secrets)
            {
                if (socket.Id <= previousChosen)
                {
                    error = "Chosen secrets are not in socket order.";
                    return false;
                }
                previousChosen = socket.Id;
            }
            for (int slot = 0; slot < ChamberCount; slot++)
            {
                RingSecretSocket socket = map.SecretSockets[slot];
                RingChamber host = map.Chambers[slot];
                bool north = host.Rect.MinY > 0f;
                float exteriorY = north ? host.Rect.MaxY : host.Rect.MinY;
                if (socket == null || socket.Id != slot ||
                    socket.ChamberId != slot ||
                    Math.Abs(socket.AlcoveRect.Width - 5f) > 0.001f ||
                    Math.Abs(socket.AlcoveRect.Height - 4f) > 0.001f ||
                    Math.Abs(socket.AlcoveRect.Center.X -
                             host.Rect.Center.X) > 0.001f ||
                    socket.AlcoveRect.MinX < host.Rect.MinX - 0.001f ||
                    socket.AlcoveRect.MaxX > host.Rect.MaxX + 0.001f ||
                    Math.Abs((north ? socket.AlcoveRect.MinY
                                     : socket.AlcoveRect.MaxY) - exteriorY) > 0.001f ||
                    Math.Abs(Float2.Distance(
                        socket.WallSegmentA, socket.WallSegmentB) - DoorWidth) > 0.001f ||
                    Math.Abs((socket.WallSegmentA.X + socket.WallSegmentB.X) * 0.5f -
                             host.Rect.Center.X) > 0.001f ||
                    Math.Abs(socket.WallSegmentA.Y - exteriorY) > 0.001f ||
                    Math.Abs(socket.WallSegmentB.Y - exteriorY) > 0.001f ||
                    !Enum.IsDefined(typeof(RingSecretReward), socket.Reward) ||
                    socket.IsChosen != chosenIds.Contains(slot))
                {
                    error = "Secret socket " + slot + " is malformed.";
                    return false;
                }
                if (!socket.IsChosen)
                {
                    if (socket.AreaId != -1 || socket.DoorId != -1)
                    {
                        error = "Unchosen socket " + slot + " has an area or door.";
                        return false;
                    }
                    continue;
                }
                RingDoor secretDoor = FindDoor(map, socket.DoorId);
                if (secretDoor == null ||
                    secretDoor.Kind != RingDoorKind.SecretWall ||
                    secretDoor.AreaA != host.AreaId ||
                    secretDoor.AreaB != socket.AreaId ||
                    secretDoor.RequiresSeals != 0 || secretDoor.HasPassageRect ||
                    Math.Abs(secretDoor.SegmentA.X - socket.WallSegmentA.X) > 0.001f ||
                    Math.Abs(secretDoor.SegmentA.Y - socket.WallSegmentA.Y) > 0.001f ||
                    Math.Abs(secretDoor.SegmentB.X - socket.WallSegmentB.X) > 0.001f ||
                    Math.Abs(secretDoor.SegmentB.Y - socket.WallSegmentB.Y) > 0.001f ||
                    !SegmentOnRectEdge(secretDoor.SegmentA, secretDoor.SegmentB,
                        host.Rect) ||
                    !SegmentOnRectEdge(secretDoor.SegmentA, secretDoor.SegmentB,
                        socket.AlcoveRect))
                {
                    error = "Secret door of socket " + slot +
                            " is not on the shared host/alcove edge.";
                    return false;
                }
                foreach (RingChamber chamber in map.Chambers)
                {
                    if (socket.AlcoveRect.Overlaps(chamber.Rect))
                    {
                        error = "Secret alcove overlaps a chamber.";
                        return false;
                    }
                }
                if (socket.AlcoveRect.Overlaps(map.CorridorOuterRect))
                {
                    error = "Secret alcove overlaps the corridor.";
                    return false;
                }
                foreach (RingSecretSocket other in map.Secrets)
                {
                    if (other != null && other.Id != socket.Id &&
                        socket.AlcoveRect.Overlaps(other.AlcoveRect))
                    {
                        error = "Secret alcoves overlap.";
                        return false;
                    }
                }
                int degree = 0;
                foreach (RingDoor door in map.Doors)
                    if (door != null &&
                        (door.AreaA == socket.AreaId || door.AreaB == socket.AreaId))
                        degree++;
                if (degree != 1)
                {
                    error = "Secret alcove is not a leaf area.";
                    return false;
                }
            }

            HashSet<int> locked = Reachable(map, false, false);
            foreach (RingChamber chamber in map.Chambers)
            {
                if (!locked.Contains(chamber.AreaId))
                {
                    error = "Chamber " + chamber.Id +
                            " unreachable without secrets.";
                    return false;
                }
            }
            foreach (RingArea area in map.Areas)
            {
                if (area.Kind == RingAreaKind.Corridor && !locked.Contains(area.Id))
                {
                    error = "Corridor segment " + area.Id + " unreachable.";
                    return false;
                }
                if (area.Kind == RingAreaKind.Secret && locked.Contains(area.Id))
                {
                    error = "Secret reachable without its cracked wall.";
                    return false;
                }
            }
            if (locked.Contains(map.CenterAreaId))
            {
                error = "Center reachable without 3 seals.";
                return false;
            }
            HashSet<int> open = Reachable(map, false, true);
            if (!open.Contains(map.CenterAreaId))
            {
                error = "Center unreachable with 3 seals.";
                return false;
            }
            return true;
        }

        private static bool ValidateComposition(RingChamber chamber, out string error)
        {
            error = null;
            if (chamber.Role == RingRole.Seal || chamber.Role == RingRole.Chest)
            {
                if (chamber.Waves.Length != 2)
                {
                    error = chamber.Role + " chamber " + chamber.Id +
                            " must have 2 waves.";
                    return false;
                }
            }
            else if (chamber.Waves.Length < 1 || chamber.Waves.Length > 2)
            {
                error = "Service chamber " + chamber.Id + " must have 1-2 waves.";
                return false;
            }

            int elites = 0;
            for (int w = 0; w < chamber.Waves.Length; w++)
            {
                RingWave wave = chamber.Waves[w];
                if (wave == null || wave.Spawns.Count == 0)
                {
                    error = "Empty wave in chamber " + chamber.Id + ".";
                    return false;
                }
                int minSize, maxSize;
                WaveSizeRange(chamber.Role, w, out minSize, out maxSize);
                if (wave.Spawns.Count < minSize || wave.Spawns.Count > maxSize ||
                    wave.Spawns.Count > MaxSimultaneousPerWave)
                {
                    error = "Wave size " + wave.Spawns.Count +
                            " out of range in chamber " + chamber.Id + ".";
                    return false;
                }
                var patterns = new HashSet<EnemyPattern>();
                foreach (RingSpawn spawn in wave.Spawns)
                {
                    if (!ValidateSpawn(chamber, spawn, out error))
                        return false;
                    patterns.Add(spawn.Pattern);
                    if (spawn.IsElite)
                    {
                        elites++;
                        if (w != 1)
                        {
                            error = "Elite outside the second wave in chamber " +
                                    chamber.Id + ".";
                            return false;
                        }
                    }
                }
                if (patterns.Count < 2)
                {
                    error = "Wave is not hybrid in chamber " + chamber.Id + ".";
                    return false;
                }
            }
            bool expectsElite = chamber.Role == RingRole.Seal ||
                                chamber.Role == RingRole.Chest;
            if (elites != (expectsElite ? 1 : 0))
            {
                error = chamber.Role + " chamber " + chamber.Id + " has " +
                        elites + " elites.";
                return false;
            }

            // Extra companions: aligned with the base waves, rolled to
            // keep every reinforcement sub-wave hybrid.
            if (chamber.ExtraCompanions == null ||
                chamber.ExtraCompanions.Length != chamber.Waves.Length)
            {
                error = "Extra companions misaligned in chamber " + chamber.Id + ".";
                return false;
            }
            for (int w = 0; w < chamber.Waves.Length; w++)
            {
                RingSpawn[] extras = chamber.ExtraCompanions[w];
                if (extras == null || extras.Length != MaxExtraCompanionsPerWave)
                {
                    error = "Extra companions malformed in chamber " +
                            chamber.Id + ".";
                    return false;
                }
                foreach (RingSpawn extra in extras)
                {
                    if (!ValidateSpawn(chamber, extra, out error))
                        return false;
                    if (extra.IsElite)
                    {
                        error = "Extra companion is elite in chamber " +
                                chamber.Id + ".";
                        return false;
                    }
                }
                RingWave wave = chamber.Waves[w];
                if (extras[0].Pattern ==
                        wave.Spawns[wave.Spawns.Count - 1].Pattern ||
                    extras[0].Pattern == extras[1].Pattern)
                {
                    error = "Extra companions break sub-wave hybridity in " +
                            "chamber " + chamber.Id + ".";
                    return false;
                }
            }

            // Toll hybrids: two, mixed patterns, never elite.
            if (chamber.TollSpawns == null || chamber.TollSpawns.Length != 2)
            {
                error = "Toll composition malformed in chamber " + chamber.Id + ".";
                return false;
            }
            foreach (RingSpawn toll in chamber.TollSpawns)
            {
                if (!ValidateSpawn(chamber, toll, out error))
                    return false;
                if (toll.IsElite)
                {
                    error = "Toll hybrid is elite in chamber " + chamber.Id + ".";
                    return false;
                }
            }
            if (chamber.TollSpawns[0].Pattern == chamber.TollSpawns[1].Pattern)
            {
                error = "Toll hybrids are not mixed in chamber " + chamber.Id + ".";
                return false;
            }

            // Effective waves at every seal tier: ceiling, hybridity and
            // elite preservation after extras are applied and chunked.
            for (int seals = 0; seals <= 2; seals++)
            {
                RingWave[] effective = EffectiveWaves(chamber, seals);
                int effectiveElites = 0;
                foreach (RingWave wave in effective)
                {
                    if (wave.Spawns.Count < 1 ||
                        wave.Spawns.Count > MaxSimultaneousPerWave)
                    {
                        error = "Effective wave breaks the ceiling in chamber " +
                                chamber.Id + ".";
                        return false;
                    }
                    var patterns = new HashSet<EnemyPattern>();
                    for (int i = 0; i < wave.Spawns.Count; i++)
                    {
                        RingSpawn spawn = wave.Spawns[i];
                        patterns.Add(spawn.Pattern);
                        if (spawn.IsElite)
                        {
                            effectiveElites++;
                            if (i != 0)
                            {
                                error = "Elite does not lead its " +
                                        "sub-wave in chamber " +
                                        chamber.Id + ".";
                                return false;
                            }
                        }
                    }
                    if (patterns.Count < 2)
                    {
                        error = "Effective sub-wave is not hybrid in chamber " +
                                chamber.Id + ".";
                        return false;
                    }
                }
                if (effectiveElites != elites)
                {
                    error = "Effective waves change the elite count in chamber " +
                            chamber.Id + ".";
                    return false;
                }
            }
            return true;
        }

        private static void WaveSizeRange(
            RingRole role, int waveIndex, out int minSize, out int maxSize)
        {
            switch (role)
            {
                case RingRole.Seal:
                    minSize = waveIndex == 0 ? 3 : 4;
                    maxSize = 4;
                    break;
                case RingRole.Chest:
                    minSize = 3;
                    maxSize = 3;
                    break;
                default: // Shop, Rest
                    minSize = 3;
                    maxSize = 4;
                    break;
            }
        }

        private static bool ValidateSpawn(
            RingChamber chamber, RingSpawn spawn, out string error)
        {
            error = null;
            if (spawn == null)
            {
                error = "Null spawn in chamber " + chamber.Id + ".";
                return false;
            }
            RingVariant variant = RingVariants.Find(spawn.VariantId);
            if (variant == null || variant.Sector != chamber.Sector ||
                variant.Pattern != spawn.Pattern)
            {
                error = "Variant '" + spawn.VariantId +
                        "' does not match chamber " + chamber.Id + ".";
                return false;
            }
            return true;
        }

        // True when the axis-aligned segment lies within one edge of the
        // rect: a door segment must sit on the shared wall of the two
        // areas it connects, not float inside either of them.
        private static bool SegmentOnRectEdge(Float2 a, Float2 b, FloatRect rect)
        {
            const float tol = 0.001f;
            if (Math.Abs(a.Y - b.Y) <= tol)
            {
                float y = a.Y;
                if (Math.Abs(y - rect.MinY) > tol &&
                    Math.Abs(y - rect.MaxY) > tol)
                    return false;
                return Math.Min(a.X, b.X) >= rect.MinX - tol &&
                       Math.Max(a.X, b.X) <= rect.MaxX + tol &&
                       Math.Abs(a.X - b.X) > tol;
            }
            if (Math.Abs(a.X - b.X) <= tol)
            {
                float x = a.X;
                if (Math.Abs(x - rect.MinX) > tol &&
                    Math.Abs(x - rect.MaxX) > tol)
                    return false;
                return Math.Min(a.Y, b.Y) >= rect.MinY - tol &&
                       Math.Max(a.Y, b.Y) <= rect.MaxY + tol &&
                       Math.Abs(a.Y - b.Y) > tol;
            }
            return false;
        }

        private static bool RectContainsInset(
            FloatRect rect, Float2 point, float inset)
        {
            return point.X >= rect.MinX + inset - 0.001f &&
                   point.X <= rect.MaxX - inset + 0.001f &&
                   point.Y >= rect.MinY + inset - 0.001f &&
                   point.Y <= rect.MaxY - inset + 0.001f;
        }

        private static bool RectInsideRect(FloatRect inner, FloatRect outer)
        {
            return inner.MinX >= outer.MinX - 0.001f &&
                   inner.MaxX <= outer.MaxX + 0.001f &&
                   inner.MinY >= outer.MinY - 0.001f &&
                   inner.MaxY <= outer.MaxY + 0.001f;
        }

        private static HashSet<int> Reachable(
            RingMap map, bool allowSecretWalls, bool allowCenterDoor)
        {
            var adjacency = new Dictionary<int, List<int>>();
            foreach (RingDoor door in map.Doors)
            {
                if (door == null)
                    continue;
                if (door.Kind == RingDoorKind.SecretWall && !allowSecretWalls)
                    continue;
                if (door.Kind == RingDoorKind.Center && !allowCenterDoor)
                    continue;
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
            Dictionary<int, List<int>> adjacency, int from, int to)
        {
            List<int> list;
            if (!adjacency.TryGetValue(from, out list))
            {
                list = new List<int>();
                adjacency[from] = list;
            }
            list.Add(to);
        }

        private static RingDoor FindDoor(RingMap map, int doorId)
        {
            foreach (RingDoor door in map.Doors)
                if (door != null && door.Id == doorId)
                    return door;
            return null;
        }

        private static bool NearPoint(Float2 a, Float2 b)
        {
            return Math.Abs(a.X - b.X) <= 0.001f &&
                   Math.Abs(a.Y - b.Y) <= 0.001f;
        }

        private static bool Near(FloatRect a, FloatRect b)
        {
            return Math.Abs(a.MinX - b.MinX) <= 0.001f &&
                   Math.Abs(a.MinY - b.MinY) <= 0.001f &&
                   Math.Abs(a.Width - b.Width) <= 0.001f &&
                   Math.Abs(a.Height - b.Height) <= 0.001f;
        }

        private static float DistancePointToRect(Float2 point, FloatRect rect)
        {
            float dx = Math.Max(Math.Max(rect.MinX - point.X, 0f), point.X - rect.MaxX);
            float dy = Math.Max(Math.Max(rect.MinY - point.Y, 0f), point.Y - rect.MaxY);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
