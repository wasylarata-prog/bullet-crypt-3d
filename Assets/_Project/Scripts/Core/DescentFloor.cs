using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Estilo de piso de La Bajada de Vespera: cada uno
    /// con suelo, props, mobs, peligro y música propios (no
    /// recoloreados). Sustituye a los sectores del Anillo.</summary>
    public enum FloorStyle
    {
        Forja,
        Catacumbas,
        Archivo,
        JardinDeCeniza,
        Taller,
        CriptaBaja,
        // Expansión v0.6.7 (append-only: el guardado viejo
        // guarda ints 0..5 y no se reordena nada).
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

    /// <summary>Rol de sala dentro de un piso (6 salas).</summary>
    public enum FloorRoomRole
    {
        Entrada,
        Combate,
        Eleccion,
        Evento,
        Elite,
        Sello,
    }

    public struct FloorRoom
    {
        public int Index;
        public FloorRoomRole Role;
        public bool Cleared;
        public bool Visited;
    }

    /// <summary>
    /// Modelo puro de un piso de La Bajada (Bloque 2 deja la
    /// interfaz; la generación del mapa es bloque propio):
    /// 6 salas, Entrada primera y Sello último, orden de las
    /// salas 2–5 barajado por semilla, elección del siguiente
    /// piso entre 2 estilos y Cámara de la Campana tras 3 sellos.
    /// </summary>
    public sealed class DescentFloorModel
    {
        public const int RoomsPerFloor = 6;
        public const int SealsForBellChamber = 3;

        public FloorStyle Style { get; }
        public int SealsObtained { get; }
        /// <summary>Piso de la bajada 0..2 (2 = Cámara tras
        /// su sello). En campamento, el próximo piso.</summary>
        public int FloorIndex { get; set; }
        public FloorRoom[] Rooms { get; private set; }
        public int CurrentRoomIndex { get; set; }

        public bool IsBellChamber =>
            SealsObtained >= SealsForBellChamber;

        public DescentFloorModel(FloorStyle style, ulong seed,
            int sealsObtained)
        {
            Style = style;
            SealsObtained = Math.Max(0, sealsObtained);
            FloorRoomRole[] roles = RolesForSeed(seed);
            Rooms = new FloorRoom[RoomsPerFloor];
            for (int i = 0; i < RoomsPerFloor; i++)
                Rooms[i] = Room(i, roles[i]);
            CurrentRoomIndex = 0;
        }

        /// <summary>Orden de roles de un piso por semilla:
        /// Entrada y Sello fijos, salas 2-5 permutación
        /// determinista (SplitMix64 propio, sin RNG global).
        /// El generador de mapa usa esta misma función: HUD y
        /// mapa nunca discrepan.</summary>
        public static FloorRoomRole[] RolesForSeed(ulong seed)
        {
            var middle = new[]
            {
                FloorRoomRole.Combate, FloorRoomRole.Eleccion,
                FloorRoomRole.Evento, FloorRoomRole.Elite,
            };
            var rng = new SplitMix64(seed ^ 0xBADA0UL);
            for (int i = middle.Length - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                FloorRoomRole swap = middle[i];
                middle[i] = middle[j];
                middle[j] = swap;
            }
            return new[]
            {
                FloorRoomRole.Entrada, middle[0], middle[1],
                middle[2], middle[3], FloorRoomRole.Sello,
            };
        }

        /// <summary>Modelo desde el mapa real del piso.</summary>
        public static DescentFloorModel FromMap(RingMap map,
            int sealsObtained)
        {
            var model = new DescentFloorModel(map.FloorStyle,
                map.Seed, sealsObtained)
            {
                FloorIndex = map.FloorIndex,
            };
            if (map.RoomRoles != null &&
                map.RoomRoles.Length >= RoomsPerFloor)
            {
                // Capítulo largo v0.7.0: 8 salas.
                model.Rooms =
                    new FloorRoom[map.RoomRoles.Length];
                for (int i = 0; i < map.RoomRoles.Length; i++)
                    model.Rooms[i] = Room(i, map.RoomRoles[i]);
            }
            return model;
        }

        /// <summary>Sincroniza el progreso visible del piso con
        /// las salas limpiadas de la bajada (corrección Bloque 2:
        /// el HUD se quedaba en Sala 1/6 porque el modelo solo se
        /// recreaba al cambiar semilla/sellos). Se llama en cada
        /// acceso a RunController.CurrentFloor: la sala actual es
        /// la siguiente a la última limpiada (tope la del sello),
        /// las anteriores quedan limpiadas+visitadas y la actual
        /// visitada. Sin sellos nuevos también avanza.</summary>
        public void SyncProgress(int roomsCleared,
            int currentRoomIndex = -1)
        {
            int cleared = Math.Max(0, roomsCleared);
            CurrentRoomIndex = currentRoomIndex >= 0
                ? Math.Min(Rooms.Length - 1, currentRoomIndex)
                : Math.Min(Rooms.Length - 1, cleared);
            for (int i = 0; i < Rooms.Length; i++)
            {
                Rooms[i].Cleared = i < cleared;
                Rooms[i].Visited = i <= Math.Max(cleared,
                    CurrentRoomIndex);
            }
        }

        private static FloorRoom Room(int index,
            FloorRoomRole role) =>
            new FloorRoom
            {
                Index = index,
                Role = role,
                Visited = index == 0,
            };

        /// <summary>Dos estilos a elegir para el siguiente piso:
        /// distintos entre sí y del actual, por semilla.</summary>
        public FloorStyle[] NextFloorChoices(ulong seed)
        {
            var all = (FloorStyle[])Enum.GetValues(
                typeof(FloorStyle));
            var pool = new List<FloorStyle>();
            foreach (FloorStyle style in all)
                if (style != Style)
                    pool.Add(style);
            ulong state = seed ^ 0xA0761D6478BD642FUL;
            FloorStyle Pick()
            {
                state ^= state >> 12;
                state ^= state << 25;
                state ^= state >> 27;
                ulong roll = state * 0x2545F4914F6CDD1DUL;
                int index = (int)(roll % (ulong)pool.Count);
                FloorStyle picked = pool[index];
                pool.RemoveAt(index);
                return picked;
            }
            return new[] { Pick(), Pick() };
        }

        /// <summary>Clave de texto del estilo (ui.sector.* ya
        /// aprobadas; el piso reusa el nombre del estilo).</summary>
        public static string StyleKey(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja: return "ui.sector.forge";
                case FloorStyle.Catacumbas:
                    return "ui.sector.catacombs";
                case FloorStyle.Archivo:
                    return "ui.sector.archive";
                case FloorStyle.JardinDeCeniza:
                    return "ui.sector.garden";
                case FloorStyle.Taller:
                    return "ui.sector.workshop";
                case FloorStyle.CriptaBaja:
                    return "ui.sector.lower_crypt";
                case FloorStyle.AcueductoAhogado:
                    return "ui.sector.aqueduct";
                case FloorStyle.BazarSepultado:
                    return "ui.sector.bazaar";
                case FloorStyle.SalinaDeLagrimas:
                    return "ui.sector.saltflat";
                case FloorStyle.ObservatorioHundido:
                    return "ui.sector.observatory";
                case FloorStyle.NeveraDeLaCiudad:
                    return "ui.sector.coldstore";
                case FloorStyle.TeatroHundido:
                    return "ui.sector.theatre";
                case FloorStyle.TermasDeVapor:
                    return "ui.sector.baths";
                case FloorStyle.AstilleroSeco:
                    return "ui.sector.shipyard";
                case FloorStyle.ColmenarDeCera:
                    return "ui.sector.apiary";
                default: return "ui.sector.mine";
            }
        }

        /// <summary>Icono del estilo de piso, solo del set de
        /// 68 aprobado (corrección Bloque 2: Taller/Cripta Baja
        /// apuntaban a iconos inexistentes). Taller reusa el
        /// engranaje de oficio y Cripta Baja el cofre de su
        /// cámara hasta que Arte produzca iconos de sector
        /// propios; no se inventa arte aquí.</summary>
        public static string StyleIcon(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja:
                    return "icon_ui_sector_forge";
                case FloorStyle.Catacumbas:
                    return "icon_ui_sector_catacombs";
                case FloorStyle.Archivo:
                    return "icon_ui_sector_archive";
                case FloorStyle.JardinDeCeniza:
                    return "icon_ui_sector_garden";
                case FloorStyle.Taller:
                    return "icon_ui_nav_gear";
                case FloorStyle.CriptaBaja:
                    return "icon_ui_shop_chest";
                // Expansión: iconos del set aprobado afines
                // hasta que Arte produzca iconos de sector
                // propios (no se inventa arte aquí).
                case FloorStyle.AcueductoAhogado:
                    return "icon_ui_tag_shadow";
                case FloorStyle.BazarSepultado:
                    return "icon_ui_nav_shop";
                case FloorStyle.SalinaDeLagrimas:
                    return "icon_ui_res_health";
                case FloorStyle.ObservatorioHundido:
                    return "icon_ui_state_secret";
                case FloorStyle.NeveraDeLaCiudad:
                    return "icon_ui_res_shield";
                case FloorStyle.TeatroHundido:
                    return "icon_ui_tag_bone";
                case FloorStyle.TermasDeVapor:
                    return "icon_ui_combat_fire";
                case FloorStyle.AstilleroSeco:
                    return "icon_ui_nav_descend";
                case FloorStyle.ColmenarDeCera:
                    return "icon_ui_tag_ember";
                default:
                    return "icon_ui_shop_key";
            }
        }

        /// <summary>Icono aprobado por rol de sala.</summary>
        public static string RoleIcon(FloorRoomRole role)
        {
            switch (role)
            {
                case FloorRoomRole.Entrada:
                    return "icon_ui_nav_descend";
                case FloorRoomRole.Combate:
                    return "icon_ui_combat_fire";
                case FloorRoomRole.Eleccion:
                    return "icon_ui_nav_contract";
                case FloorRoomRole.Evento:
                    return "icon_ui_state_secret";
                case FloorRoomRole.Elite:
                    return "icon_ui_state_danger";
                default: return "icon_ui_seal_locked";
            }
        }
    }
}
