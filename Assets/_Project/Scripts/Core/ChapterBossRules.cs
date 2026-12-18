using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Regla extra visible del boss de capítulo
    /// (ajuste de mini-bosses tras historia v0.7.0): el
    /// mini-boss de la sala de sello de un capítulo guarda
    /// un pedazo del pacto de Tollan y eso se ve y se
    /// juega distinto del mini-boss normal de bajada
    /// libre, sin romper justicia.</summary>
    public sealed class ChapterBossRuleDef
    {
        public int Chapter { get; }
        public string BossId { get; }
        /// <summary>Ataque firma F1 del eco (existente, con
        /// su aviso/telegraph/causa de siempre).</summary>
        public string SignatureF1 { get; }
        /// <summary>Ataque firma F2 del eco.</summary>
        public string SignatureF2 { get; }
        public string RuleNameEs { get; }
        public string RuleNameEn { get; }
        public string RuleDescEs { get; }
        public string RuleDescEn { get; }

        internal ChapterBossRuleDef(int chapter, string bossId,
            string signatureF1, string signatureF2,
            string descEs, string descEn)
        {
            Chapter = chapter;
            BossId = bossId;
            SignatureF1 = signatureF1;
            SignatureF2 = signatureF2;
            RuleNameEs = "Eco del pacto";
            RuleNameEn = "Echo of the Pact";
            RuleDescEs = descEs;
            RuleDescEn = descEn;
        }

        public string SignatureFor(bool phase2) =>
            phase2 ? SignatureF2 : SignatureF1;
    }

    /// <summary>
    /// Eco del pacto: en la sala de sello del capítulo, el
    /// boss lleva un anillo de sello de bronce con 3
    /// marcas (pips) sobre la corona. Cada ataque enciende
    /// una marca; el tercer ataque es siempre su ataque
    /// firma (eco), anunciado por las 3 marcas encendidas
    /// y el aviso en pantalla. Justicia intacta: el eco
    /// usa el ataque firma tal cual (aviso ≥ 0,6 s con
    /// telegraph rojo oficial, gate de máx. 2 telegraphs
    /// fuertes, daño solo en el golpe, ventana vulnerable
    /// ×1,5 y causa de muerte ES/EN del propio ataque).
    /// Predecible = justo: se puede contar y preparar la
    /// esquiva. El mini-boss normal de bajada libre no
    /// lleva anillo, marcas ni eco.
    /// </summary>
    public static class ChapterBossRules
    {
        /// <summary>Cada cuántos ataques llega el eco.</summary>
        public const int EcoEveryAttacks = 3;
        /// <summary>Aviso mínimo justo (orden de Alvaro).</summary>
        public const float MinAvisoSeconds = 0.6f;

        private static readonly ReadOnlyCollection<
            ChapterBossRuleDef> AllView =
            new ReadOnlyCollection<ChapterBossRuleDef>(
                new List<ChapterBossRuleDef>
                {
                    R(1, "bestia-escoria", "bestia-mortero",
                        "bestia-anillo",
                        "Cada 3 ataques, mortero de brasas; " +
                        "en fase 2, anillo de fuego.",
                        "Every 3 attacks, ember mortar; " +
                        "in phase 2, fire ring."),
                    R(2, "sierpe-nichos", "sierpe-cerco",
                        "sierpe-cerco-doble",
                        "Cada 3 ataques, cerco de nichos " +
                        "(doble en fase 2).",
                        "Every 3 attacks, niche ring " +
                        "(double in phase 2)."),
                    R(3, "escriba-sin-ojos",
                        "escriba-zonas-tinta",
                        "escriba-abanico",
                        "Cada 3 ataques, zonas de tinta; " +
                        "en fase 2, abanico de plumas.",
                        "Every 3 attacks, ink zones; " +
                        "in phase 2, feather fan."),
                    R(4, "madre-espinas", "madre-semillas",
                        "madre-esporas",
                        "Cada 3 ataques, semillas que " +
                        "estallan; en fase 2, esporas.",
                        "Every 3 attacks, bursting seeds; " +
                        "in phase 2, spores."),
                    R(5, "capataz-cuatro-manos",
                        "capataz-lanza-herramienta",
                        "capataz-torbellino",
                        "Cada 3 ataques, herramienta " +
                        "lanzada; en fase 2, torbellino.",
                        "Every 3 attacks, thrown tool; " +
                        "in phase 2, whirlwind."),
                    R(6, "compuerta-viviente",
                        "compuerta-viviente-f1-" +
                        "inundacion-parcial",
                        "compuerta-viviente-f2-" +
                        "inundacion-total-drenaje",
                        "Cada 3 ataques, inundación " +
                        "(total en fase 2).",
                        "Every 3 attacks, flood " +
                        "(total in phase 2)."),
                    R(7, "tasador",
                        "tasador-f1-lluvia-monedas-marcada",
                        "tasador-f2-lluvia-cambio",
                        "Cada 3 ataques, lluvia de " +
                        "monedas marcada.",
                        "Every 3 attacks, marked coin " +
                        "rain."),
                    R(8, "viuda",
                        "viuda-f1-lagrima-cristal-estalla",
                        "viuda-f2-oleada-lagrimas",
                        "Cada 3 ataques, lágrima que " +
                        "estalla; en fase 2, oleada.",
                        "Every 3 attacks, bursting tear; " +
                        "in phase 2, wave."),
                    R(9, "vigia-de-cristal",
                        "vigia-de-cristal-anillo-onda",
                        "vigia-de-cristal-anillo-doble",
                        "Cada 3 ataques, anillo de onda " +
                        "(doble en fase 2).",
                        "Every 3 attacks, wave ring " +
                        "(double in phase 2)."),
                    R(10, "carnicero", "carnicero-carambanos",
                        "carnicero-cruce-x",
                        "Cada 3 ataques, carámbanos; en " +
                        "fase 2, cruce en X.",
                        "Every 3 attacks, icicles; in " +
                        "phase 2, X cross."),
                    R(11, "apuntador", "apuntador-pagina",
                        "apuntador-lluvia-paginas",
                        "Cada 3 ataques, página marcada; " +
                        "en fase 2, lluvia de páginas.",
                        "Every 3 attacks, marked page; " +
                        "in phase 2, page rain."),
                    R(12, "matrona-de-vapor",
                        "matrona-de-vapor-anillo-presion",
                        "matrona-de-vapor-nube",
                        "Cada 3 ataques, anillo de " +
                        "presión; en fase 2, nube.",
                        "Every 3 attacks, pressure ring; " +
                        "in phase 2, cloud."),
                    R(13, "capitan", "capitan-red",
                        "capitan-anclazo-doble",
                        "Cada 3 ataques, red marcada; en " +
                        "fase 2, anclazo doble.",
                        "Every 3 attacks, marked net; in " +
                        "phase 2, double anchor."),
                    R(14, "reina", "reina-anillo-cera",
                        "reina-pulso-doble",
                        "Cada 3 ataques, anillo de cera; " +
                        "en fase 2, pulso doble.",
                        "Every 3 attacks, wax ring; in " +
                        "phase 2, double pulse."),
                    R(15, "veta-madre",
                        "veta-madre-desprendimiento",
                        "veta-madre-pulso-brasa",
                        "Cada 3 ataques, desprendimiento " +
                        "marcado; en fase 2, pulso de brasa.",
                        "Every 3 attacks, marked rockfall; " +
                        "in phase 2, ember pulse."),
                });

        private static ChapterBossRuleDef R(int chapter,
            string bossId, string f1, string f2,
            string descEs, string descEn) =>
            new ChapterBossRuleDef(chapter, bossId, f1, f2,
                descEs, descEn);

        public static IReadOnlyList<ChapterBossRuleDef> All =>
            AllView;

        public static ChapterBossRuleDef ForChapter(
            int chapter)
        {
            foreach (ChapterBossRuleDef def in AllView)
                if (def.Chapter == chapter)
                    return def;
            return null;
        }

        public static ChapterBossRuleDef ForBoss(
            string bossId)
        {
            foreach (ChapterBossRuleDef def in AllView)
                if (def.BossId == bossId)
                    return def;
            return null;
        }

        /// <summary>¿El ataque número
        /// <paramref name="attackOrdinal"/> (0-based, solo
        /// ataques vivos del boss) es el eco? El 3.º, 6.º,
        /// 9.º… siempre firma, contable por las marcas.</summary>
        public static bool IsEcoAttack(int attackOrdinal) =>
            attackOrdinal >= 0 &&
            (attackOrdinal + 1) % EcoEveryAttacks == 0;

        /// <summary>Marcas encendidas tras
        /// <paramref name="attacksDone"/> ataques (0..2 entre
        /// ataques; durante el eco en curso las 3 encendidas,
        /// para que el aviso del eco se lea también en las
        /// marcas y no parezca que el conteo se reinició).</summary>
        public static int PipsLit(int attacksDone,
            bool ecoInCourse = false)
        {
            if (ecoInCourse)
                return EcoEveryAttacks;
            if (attacksDone <= 0)
                return 0;
            return attacksDone % EcoEveryAttacks;
        }

        /// <summary>Ataque que toca: firma si es eco, null
        /// si manda la rotación normal del mini-boss.</summary>
        public static LiveAttackDef EcoAttackFor(
            ChapterBossRuleDef rule, bool phase2,
            int attackOrdinal)
        {
            if (rule == null || !IsEcoAttack(attackOrdinal))
                return null;
            return LiveAttacks.Find(
                rule.SignatureFor(phase2));
        }
    }
}
