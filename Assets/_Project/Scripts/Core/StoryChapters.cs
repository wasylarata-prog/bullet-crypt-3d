using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Poder permanente acotado de una reliquia de
    /// capítulo (spec docs/spec-historia-capitulos-v0.7.0.md).</summary>
    public enum StoryRelicPower
    {
        Damage,
        Health,
        Speed,
    }

    /// <summary>Capítulo de historia: piso + boss (mini-boss
    /// doble fase ya existente del piso, sin rediseño en este
    /// bloque) + reliquia que suelta al caer.</summary>
    public sealed class StoryChapterDef
    {
        public int Number { get; }
        public FloorStyle Floor { get; }
        public string BossId { get; }
        public string BossNameEs { get; }
        public string BossNameEn { get; }
        public string RelicId { get; }
        public string RelicNameEs { get; }
        public string RelicNameEn { get; }
        public StoryRelicPower Power { get; }
        /// <summary>Acto 1..3 (5 capítulos por acto).</summary>
        public int Act => (Number - 1) / 5 + 1;
        /// <summary>Diseño principal del capítulo (antes
        /// «piso»): suelo/props/boss de ese diseño.</summary>
        public FloorStyle Design => Floor;
        /// <summary>Diseño mezclado en salas medias: sus
        /// mobs aparecen mezclados con los del principal.</summary>
        public FloorStyle MixDesign { get; set; }

        internal StoryChapterDef(int number, FloorStyle floor,
            string bossId, string bossEs, string bossEn,
            string relicId, string relicEs, string relicEn,
            StoryRelicPower power)
        {
            Number = number;
            Floor = floor;
            BossId = bossId;
            BossNameEs = bossEs;
            BossNameEn = bossEn;
            RelicId = relicId;
            RelicNameEs = relicEs;
            RelicNameEn = relicEn;
            Power = power;
        }

        public string PowerTextEs => Power == StoryRelicPower.Damage
            ? "+1,5% daño"
            : Power == StoryRelicPower.Health
                ? "+4 vida máx."
                : "+1% velocidad";

        public string PowerTextEn => Power == StoryRelicPower.Damage
            ? "+1.5% damage"
            : Power == StoryRelicPower.Health
                ? "+4 max health"
                : "+1% speed";
    }

    /// <summary>
    /// Modo historia por capítulos v0.7.0 (decisiones de
    /// Alvaro 2026-12-15): se selecciona el acto (3 actos ×
    /// 5 capítulos), primer capítulo desbloqueado y al
    /// terminarlo se desbloquea el siguiente en secuencia.
    /// Ya no se basa en pisos: cada «piso» es un diseño con
    /// sus mobs que se aprovecha o mezcla por capítulo (y se
    /// crean más diseños si un capítulo lo pide). Capítulo
    /// largo de 8 salas. Un boss por capítulo, cada boss
    /// suelta una reliquia con poder permanente acotado y
    /// hacen falta las 15 para pelear con Tollan. La bajada
    /// libre sigue existiendo para farmear. Estado derivado
    /// de ProfileData.storyRelicIds, sin contadores
    /// paralelos. Techo total: +7,7% daño, +20 vida, +5,1%
    /// velocidad.
    /// </summary>
    public static class StoryChapters
    {
        public const int TotalChapters = 15;
        public const int Acts = 3;
        public const int ChaptersPerAct = 5;
        public const int RoomsPerChapter = 8;
        public const float DamagePerRelic = 1.015f;
        public const float HealthPerRelic = 4f;
        public const float SpeedPerRelic = 1.01f;

        private static readonly ReadOnlyCollection<StoryChapterDef>
            AllView = new ReadOnlyCollection<StoryChapterDef>(
                new List<StoryChapterDef>
                {
                    Ch(1, FloorStyle.Forja, "bestia-escoria",
                        "Bestia de Escoria", "Slag Beast",
                        "reliquia-brasa-primer-pacto",
                        "Brasa del Primer Pacto",
                        "Ember of the First Pact",
                        StoryRelicPower.Damage),
                    Ch(2, FloorStyle.Catacumbas, "sierpe-nichos",
                        "Sierpe de los Nichos", "Niche Serpent",
                        "reliquia-hueso-primera-vela",
                        "Hueso de la Primera Vela",
                        "Bone of the First Candle",
                        StoryRelicPower.Health),
                    Ch(3, FloorStyle.Archivo, "escriba-sin-ojos",
                        "Escriba Sin Ojos", "Eyeless Scribe",
                        "reliquia-pagina-sin-nombre",
                        "Página sin Nombre", "Nameless Page",
                        StoryRelicPower.Speed),
                    Ch(4, FloorStyle.JardinDeCeniza,
                        "madre-espinas", "Madre de Espinas",
                        "Mother of Thorns",
                        "reliquia-flor-no-se-apaga",
                        "Flor que no se Apaga",
                        "Flower That Never Goes Out",
                        StoryRelicPower.Health),
                    Ch(5, FloorStyle.Taller,
                        "capataz-cuatro-manos",
                        "Capataz de Cuatro Manos",
                        "Four-Handed Foreman",
                        "reliquia-llave-cuatro-manos",
                        "Llave de Cuatro Manos",
                        "Four-Handed Key",
                        StoryRelicPower.Damage),
                    Ch(6, FloorStyle.AcueductoAhogado,
                        "compuerta-viviente", "Compuerta Viviente",
                        "Living Floodgate",
                        "reliquia-valvula-ahogado",
                        "Válvula del Ahogado", "Drowned Valve",
                        StoryRelicPower.Speed),
                    Ch(7, FloorStyle.BazarSepultado, "tasador",
                        "Tasador", "Appraiser",
                        "reliquia-moneda-sin-precio",
                        "Moneda sin Precio", "Priceless Coin",
                        StoryRelicPower.Damage),
                    Ch(8, FloorStyle.SalinaDeLagrimas, "viuda",
                        "Viuda de Sal", "Salt Widow",
                        "reliquia-lagrima-cristal",
                        "Lágrima de Cristal", "Crystal Tear",
                        StoryRelicPower.Health),
                    Ch(9, FloorStyle.ObservatorioHundido,
                        "vigia-de-cristal", "Vigía de Cristal",
                        "Crystal Watcher",
                        "reliquia-lente-vigia",
                        "Lente del Vigía", "Watcher's Lens",
                        StoryRelicPower.Speed),
                    Ch(10, FloorStyle.NeveraDeLaCiudad,
                        "carnicero", "Carnicero de la Nevera",
                        "Fridge Butcher",
                        "reliquia-gancho-frio", "Gancho Frío",
                        "Cold Hook", StoryRelicPower.Damage),
                    Ch(11, FloorStyle.TeatroHundido, "apuntador",
                        "Apuntador Hundido", "Sunken Prompter",
                        "reliquia-pagina-apuntador",
                        "Página del Apuntador", "Prompter's Page",
                        StoryRelicPower.Health),
                    Ch(12, FloorStyle.TermasDeVapor,
                        "matrona-de-vapor", "Matrona de Vapor",
                        "Steam Matron",
                        "reliquia-valvula-vapor",
                        "Válvula de Vapor", "Steam Valve",
                        StoryRelicPower.Speed),
                    Ch(13, FloorStyle.AstilleroSeco, "capitan",
                        "Capitán del Astillero Seco",
                        "Captain of the Dry Dock",
                        "reliquia-ancla-seca", "Ancla Seca",
                        "Dry Anchor", StoryRelicPower.Damage),
                    Ch(14, FloorStyle.ColmenarDeCera, "reina",
                        "Reina de Cera", "Wax Queen",
                        "reliquia-cera-reina", "Cera de la Reina",
                        "Queen's Wax", StoryRelicPower.Health),
                    Ch(15, FloorStyle.MinaDeCarbonVivo,
                        "veta-madre", "Veta Madre", "Mother Vein",
                        "reliquia-carbon-vivo", "Carbón Vivo",
                        "Living Coal", StoryRelicPower.Speed),
                });

        static StoryChapters()
        {
            // Mezcla de diseños por capítulo: salas medias
            // con mobs del diseño siguiente del acto; el
            // cierre de acto mezcla con el acto siguiente
            // (y el 15 con la Cripta Baja, umbral final).
            for (int i = 0; i < AllView.Count; i++)
                AllView[i].MixDesign = i + 1 < AllView.Count
                    ? AllView[i + 1].Design
                    : FloorStyle.CriptaBaja;
        }

        public static string ActNameEs(int act) => act == 1
            ? "Acto I — Las almas"
            : act == 2 ? "Acto II — La ciudad hundida"
            : "Acto III — El pacto";

        public static string ActNameEn(int act) => act == 1
            ? "Act I — The Souls"
            : act == 2 ? "Act II — The Sunken City"
            : "Act III — The Pact";

        /// <summary>Desbloqueo en secuencia: el primero
        /// siempre; cada uno al terminar el anterior.</summary>
        public static bool IsUnlocked(ProfileData profile,
            StoryChapterDef chapter)
        {
            if (chapter == null)
                return false;
            if (chapter.Number == 1)
                return true;
            return HasRelic(profile,
                AllView[chapter.Number - 2]);
        }

        /// <summary>Capítulo seleccionado en campamento
        /// (acto/capítulo): el guardado si sigue desbloqueado,
        /// si no el pendiente.</summary>
        public static StoryChapterDef SelectedChapter(
            ProfileData profile)
        {
            if (profile != null &&
                profile.storySelectedChapter >= 1 &&
                profile.storySelectedChapter <= TotalChapters)
            {
                StoryChapterDef selected =
                    AllView[profile.storySelectedChapter - 1];
                if (IsUnlocked(profile, selected))
                    return selected;
            }
            return NextChapter(profile) ?? AllView[TotalChapters - 1];
        }

        /// <summary>Selecciona acto/capítulo si está
        /// desbloqueado; false si aún no (secuencia).</summary>
        public static bool SelectChapter(ProfileData profile,
            int number)
        {
            if (profile == null || number < 1 ||
                number > TotalChapters)
                return false;
            StoryChapterDef chapter = AllView[number - 1];
            if (!IsUnlocked(profile, chapter))
                return false;
            profile.storySelectedChapter = number;
            profile.Sanitize();
            return true;
        }

        private static StoryChapterDef Ch(int number,
            FloorStyle floor, string bossId, string bossEs,
            string bossEn, string relicId, string relicEs,
            string relicEn, StoryRelicPower power) =>
            new StoryChapterDef(number, floor, bossId, bossEs,
                bossEn, relicId, relicEs, relicEn, power);

        public static IReadOnlyList<StoryChapterDef> All => AllView;

        public static StoryChapterDef ForFloor(FloorStyle floor)
        {
            foreach (StoryChapterDef chapter in AllView)
                if (chapter.Floor == floor)
                    return chapter;
            return null; // Cripta Baja: antesala, sin capítulo.
        }

        public static StoryChapterDef ForRelic(string relicId)
        {
            if (string.IsNullOrEmpty(relicId))
                return null;
            foreach (StoryChapterDef chapter in AllView)
                if (chapter.RelicId == relicId)
                    return chapter;
            return null;
        }

        public static bool HasRelic(ProfileData profile,
            StoryChapterDef chapter) =>
            profile != null && chapter != null &&
            profile.storyRelicIds != null &&
            Array.IndexOf(profile.storyRelicIds,
                chapter.RelicId) >= 0;

        /// <summary>Reliquias de capítulo ganadas (0..15),
        /// derivadas de los ids conocidos del perfil.</summary>
        public static int RelicsOwned(ProfileData profile)
        {
            int count = 0;
            foreach (StoryChapterDef chapter in AllView)
                if (HasRelic(profile, chapter))
                    count++;
            return count;
        }

        /// <summary>Capítulo pendiente actual (el primero sin
        /// reliquia en el orden de historia) o null si están
        /// las 15.</summary>
        public static StoryChapterDef NextChapter(
            ProfileData profile)
        {
            foreach (StoryChapterDef chapter in AllView)
                if (!HasRelic(profile, chapter))
                    return chapter;
            return null;
        }

        /// <summary>Puerta de la Cámara: hacen falta las 15
        /// reliquias para pelear con Tollan. Perfil legado con
        /// la campana ya rota: post-final, nunca se recierra.</summary>
        public static bool CanFaceTollan(ProfileData profile) =>
            profile != null &&
            (profile.bellBroken ||
             RelicsOwned(profile) >= TotalChapters);

        public static int RelicsMissing(ProfileData profile) =>
            TotalChapters - RelicsOwned(profile);

        /// <summary>
        /// PUERTA DECLARADA (propuesta oleada 2 balance P0,
        /// sin sí explícito de Alvaro todavía): reliquia de
        /// capítulo solo dentro de su capítulo, no en bajada
        /// libre. Apagada por defecto = comportamiento
        /// vigente v0.8.2 intacto. Con el sí de Alvaro se
        /// pone a true y la lógica ya está testeada; sin su
        /// sí no se activa.
        /// </summary>
        public const bool RelicOnlyInChapterGate = false;

        /// <summary>
        /// Boss de piso derrotado: si es el capítulo pendiente,
        /// suelta su reliquia (permanente, idempotente) y la
        /// devuelve; en cualquier otro caso (capítulo futuro en
        /// bajada libre, repetido o Cripta Baja) devuelve null
        /// y no concede nada: la historia manda el orden.
        /// Con <paramref name="relicOnlyInChapter"/> activo
        /// además exige estar dentro de ese capítulo
        /// (<paramref name="chapterInProgress"/> = su número);
        /// en libre u otro capítulo no cae ni avanza.
        /// </summary>
        public static StoryChapterDef ApplyBossDefeated(
            ProfileData profile, FloorStyle floor,
            int chapterInProgress = 0,
            bool relicOnlyInChapter = RelicOnlyInChapterGate)
        {
            if (profile == null)
                return null;
            StoryChapterDef next = NextChapter(profile);
            if (next == null || next.Floor != floor)
                return null;
            if (relicOnlyInChapter &&
                chapterInProgress != next.Number)
                return null;
            profile.storyRelicIds = ProfileData.AppendId(
                profile.storyRelicIds ?? Array.Empty<string>(),
                next.RelicId);
            profile.Sanitize();
            return next;
        }

        /// <summary>Capítulo cuya reliquia la puerta bloquea
        /// en este boss (para avisar «se gana en el capítulo
        /// N»), o null si no bloquea nada.</summary>
        public static StoryChapterDef RelicGateBlockedChapter(
            ProfileData profile, FloorStyle floor,
            int chapterInProgress,
            bool relicOnlyInChapter = RelicOnlyInChapterGate)
        {
            if (profile == null || !relicOnlyInChapter)
                return null;
            StoryChapterDef next = NextChapter(profile);
            if (next == null || next.Floor != floor ||
                chapterInProgress == next.Number)
                return null;
            return next;
        }

        /// <summary>Bonos permanentes acotados de las
        /// reliquias poseídas (techo con las 15: daño ×1,075,
        /// vida +20, velocidad ×1,05).</summary>
        public static void PowerBonuses(ProfileData profile,
            out float damageMultiplier, out float healthBonus,
            out float speedMultiplier)
        {
            damageMultiplier = 1f;
            healthBonus = 0f;
            speedMultiplier = 1f;
            foreach (StoryChapterDef chapter in AllView)
            {
                if (!HasRelic(profile, chapter))
                    continue;
                switch (chapter.Power)
                {
                    case StoryRelicPower.Damage:
                        damageMultiplier *= DamagePerRelic;
                        break;
                    case StoryRelicPower.Health:
                        healthBonus += HealthPerRelic;
                        break;
                    case StoryRelicPower.Speed:
                        speedMultiplier *= SpeedPerRelic;
                        break;
                }
            }
        }

        /// <summary>Línea de objetivo de historia ES/EN para
        /// campamento/HUD: capítulo pendiente o Cámara.</summary>
        public static string ObjectiveText(ProfileData profile,
            bool english)
        {
            int owned = RelicsOwned(profile);
            StoryChapterDef next = NextChapter(profile);
            if (next == null)
                return english
                    ? "15/15 relics: the Bell Chamber is open. " +
                      "Face Tollan."
                    : "15/15 reliquias: la Cámara de la " +
                      "Campana está abierta. Enfrenta a Tollan.";
            return english
                ? ActNameEn(next.Act) + " · Chapter " +
                  next.Number + "/15 (8 rooms): defeat " +
                  next.BossNameEn + " (" + owned +
                  "/15 relics)"
                : ActNameEs(next.Act) + " · Capítulo " +
                  next.Number + "/15 (8 salas): derrota a " +
                  next.BossNameEs + " (" + owned +
                  "/15 reliquias)";
        }

        /// <summary>Glifos de reliquias para campamento:
        /// ● ganada, ○ faltante, en orden de capítulo.</summary>
        public static string RelicGlyphs(ProfileData profile)
        {
            var chars = new char[AllView.Count];
            for (int i = 0; i < AllView.Count; i++)
                chars[i] = HasRelic(profile, AllView[i])
                    ? '●' : '○';
            return new string(chars);
        }
    }
}
