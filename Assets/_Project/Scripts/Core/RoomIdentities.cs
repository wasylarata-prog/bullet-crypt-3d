using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Identidad visual de sala (proyecto 50
    /// identidades, piloto capítulo 1). Boss = estilo del
    /// boss del capítulo (3 salas, no rota), A/B = diseños
    /// secundarios (2+2, rotan al rejugar), Spawn =
    /// aparición del personaje (1 sala).</summary>
    public enum RoomIdentitySlot { Spawn, Boss, SecondaryA, SecondaryB }

    /// <summary>
    /// Reparto y rotación de identidades por capítulo
    /// (diseño de Alvaro 2026-12-16): capítulo de 8 salas =
    /// 3 estilo boss + 2 diseño A + 2 diseño B + 1 aparición.
    /// Los diseños secundarios rotan al rejugar; el del boss
    /// no. Si el capítulo se juega 3 veces consecutivas, la
    /// combinación se fija hasta completar otro capítulo
    /// 2 veces. Cada sala tendrá mini-boss que no siempre
    /// sale (fase posterior): <see cref="MiniBossChance"/>
    /// deja la regla/hueco sin producirlo aún.
    /// </summary>
    public static class RoomIdentities
    {
        public const int RoomsPerChapter = 8;
        public const int BossRooms = 3;
        public const int SecondaryRoomsEach = 2;
        public const int SpawnRooms = 1;
        /// <summary>Probabilidad de mini-boss de sala (fase
        /// mobs/mini-boss; en piloto solo regla declarada).</summary>
        public const float MiniBossChance = 0.35f;

        // Piloto capítulo 1 (Forja / Bestia de Escoria).
        public const string Cap1BossId = "fragua-primer-pacto";
        public const string Cap1AId = "osario-vela-fria";
        public const string Cap1BId = "archivo-tinta-hundida";
        public const string SpawnId = "aparicion-vespera";
        // Piloto cap04 (tablero 8826, 9/9 Like): solo salas boss.
        public const string Cap4BossId = "invernadero-roto";

        // v0.8.4: identidades cap1-5 ya Like aplicadas a
        // TODAS las salas (reemplazo, no mezcla). Tabla por
        // capítulo: aparición, boss, secundaria A, secundaria B.
        private static readonly string[][] ChapterIds =
        {
            null,
            new[] { SpawnId, Cap1BossId, Cap1AId, Cap1BId },
            new[] { "nicho-que-escucha",
                "nichos-que-respiran", "huerto-de-tumbas",
                "perrera-de-hueso" },
            new[] { "aparicion-cap03", "sala-de-borrado",
                "capilla-de-agujas", "imprenta-de-almas" },
            new[] { "aparicion-cap04", Cap4BossId,
                "foso-de-vainas", "bosque-de-tocones" },
            new[] { "aparicion-cap05",
                "cadena-montaje-muerta",
                "desguace-engranajes",
                "aserradero-hundido" },
        };

        public static bool HasChapterIdentities(int chapter) =>
            chapter >= 1 && chapter < ChapterIds.Length;

        public static string[] IdsForChapter(int chapter) =>
            HasChapterIdentities(chapter)
                ? ChapterIds[chapter]
                : System.Array.Empty<string>();

        /// <summary>Reparto fijo por índice de sala 0..7:
        /// aparición, boss, A, B, boss, A, B, boss(sello).
        /// El boss cierra el capítulo en su estilo.</summary>
        public static RoomIdentitySlot SlotForRoom(int room)
        {
            switch (room)
            {
                case 0: return RoomIdentitySlot.Spawn;
                case 1: case 4: case 7: return RoomIdentitySlot.Boss;
                case 2: case 5: return RoomIdentitySlot.SecondaryA;
                case 3: case 6: return RoomIdentitySlot.SecondaryB;
                default: throw new ArgumentOutOfRangeException(nameof(room));
            }
        }

        public static string IdentityId(int chapter, int room,
            int rotation)
        {
            var slot = SlotForRoom(room);
            if (!HasChapterIdentities(chapter))
                return slot == RoomIdentitySlot.Spawn
                    ? SpawnId
                    : "cap" + chapter + "-" +
                      slot.ToString().ToLowerInvariant();
            string[] ids = ChapterIds[chapter];
            if (slot == RoomIdentitySlot.Spawn) return ids[0];
            if (slot == RoomIdentitySlot.Boss) return ids[1];
            // Rotación: A/B se intercambian en rotaciones
            // impares; el estilo boss nunca rota.
            bool swap = (rotation & 1) == 1;
            if (slot == RoomIdentitySlot.SecondaryA)
                return swap ? ids[3] : ids[2];
            return swap ? ids[2] : ids[3];
        }

        /// <summary>Estado de rotación persistido por perfil
        /// (arrays paralelos en ProfileData).</summary>
        public sealed class RotationState
        {
            public int LastChapter;
            public int ConsecutivePlays;
            public int Rotation;
            public bool Locked;
            public int OtherChapterCompletions;
        }

        /// <summary>Al completar un capítulo: si es el mismo
        /// 3 veces seguidas, la combinación se fija; se
        /// libera al completar otro capítulo 2 veces. Si no
        /// está fijada, cada repetición rota A/B.</summary>
        public static RotationState OnChapterCompleted(
            RotationState s, int chapter)
        {
            s = s ?? new RotationState();
            if (s.Locked)
            {
                if (chapter != s.LastChapter)
                {
                    s.OtherChapterCompletions++;
                    if (s.OtherChapterCompletions >= 2)
                    {
                        s.Locked = false;
                        s.OtherChapterCompletions = 0;
                        s.ConsecutivePlays = 0;
                        s.Rotation++;
                    }
                }
                return s;
            }
            if (chapter == s.LastChapter)
            {
                s.ConsecutivePlays++;
                if (s.ConsecutivePlays >= 3)
                {
                    s.Locked = true;
                    s.OtherChapterCompletions = 0;
                }
                else s.Rotation++;
            }
            else
            {
                s.LastChapter = chapter;
                s.ConsecutivePlays = 1;
                s.Rotation++;
            }
            return s;
        }

        /// <summary>Identidad visual resuelta para pintar la
        /// sala. Desde v0.8.2 la aparición tiene set propio
        /// (aparicion-vespera, derivado de la Fragua B elegida:
        /// obsidiana fría, brasa apagada a ceniza pálida,
        /// huellas de rata); ya no usa la Fragua atenuada del
        /// piloto v0.8.1. El out queda por compatibilidad de
        /// llamada y marca la sala de aparición.</summary>
        public static string ResolvedIdentityId(int chapter,
            int room, int rotation, out bool spawnRoom)
        {
            string id = IdentityId(chapter, room, rotation);
            spawnRoom = SlotForRoom(room) ==
                        RoomIdentitySlot.Spawn;
            return id;
        }

        /// <summary>Cableado perfil: al completar un capítulo
        /// se aplica la regla de rotación/fijado sobre los
        /// campos identity* de ProfileData (RunController lo
        /// llama en FinishRun antes de guardar).</summary>
        public static void ApplyChapterCompleted(
            ProfileData profile, int chapter)
        {
            if (profile == null || chapter <= 0)
                return;
            var state = new RotationState
            {
                LastChapter = profile.identityLastChapter,
                ConsecutivePlays =
                    profile.identityConsecutivePlays,
                Rotation = profile.identityRotation,
                Locked = profile.identityLocked,
                OtherChapterCompletions =
                    profile.identityOtherCompletions,
            };
            OnChapterCompleted(state, chapter);
            profile.identityLastChapter = state.LastChapter;
            profile.identityConsecutivePlays =
                state.ConsecutivePlays;
            profile.identityRotation = state.Rotation;
            profile.identityLocked = state.Locked;
            profile.identityOtherCompletions =
                state.OtherChapterCompletions;
        }

        /// <summary>Rejilla de suelo variado determinista:
        /// variantes 0..2 sin repetición ortogonal visible
        /// (nunca igual a la de la izquierda ni a la de
        /// abajo) y la variante 3 (sello) una sola vez, en la
        /// celda central de la sala. Misma sala = mismo suelo
        /// en cada visita; salas distintas, otra mezcla.</summary>
        public static int[,] FloorGrid(int room, int cols,
            int rows)
        {
            var grid = new int[cols, rows];
            // La variante 2 es la de acento (sello, banda o
            // rejilla según identidad): máximo 3 por sala para
            // que no se repita el motivo fuerte por todo el
            // suelo (visto en capturas cap01).
            int accent = 0;
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
            {
                if (col == cols / 2 && row == rows / 2)
                {
                    grid[col, row] = 3;
                    continue;
                }
                int left = col > 0 ? grid[col - 1, row] : -1;
                int below = row > 0 ? grid[col, row - 1] : -1;
                uint h = (uint)(room * 131071 + col * 8191 +
                                row * 127 + 17);
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                int pick = (int)(h % 3u);
                // Desplaza hasta salir de los vecinos: con 3
                // variantes y 2 vecinos siempre hay salida. La
                // de acento se salta al llegar al tope salvo
                // que sea la única salida.
                int chosen = -1;
                for (int pass = 0; pass < 2 && chosen < 0;
                     pass++)
                for (int k = 0; k < 3; k++)
                {
                    int candidate = (pick + k) % 3;
                    if (candidate == left ||
                        candidate == below)
                        continue;
                    if (pass == 0 && candidate == 2 &&
                        accent >= 3)
                        continue;
                    chosen = candidate;
                    break;
                }
                grid[col, row] = chosen;
                if (chosen == 2) accent++;
            }
            return grid;
        }

        public static Dictionary<RoomIdentitySlot, int> CountSlots()
        {
            var d = new Dictionary<RoomIdentitySlot, int>();
            for (int i = 0; i < RoomsPerChapter; i++)
            {
                var s = SlotForRoom(i);
                d[s] = d.TryGetValue(s, out int n) ? n + 1 : 1;
            }
            return d;
        }
    }
}
