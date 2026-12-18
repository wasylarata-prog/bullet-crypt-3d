using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Forma del telegraph en suelo (justicia: forma que
    /// se rellena + sonido + pausa antes del daño).</summary>
    public enum TelegraphShape
    {
        Cone, Line, Arc, Fan, Circle, Ring, Zone, HookLine, Orbit,
    }

    /// <summary>Mecánica aprobada de un mob (2 por piso). El daño
    /// solo ocurre tras el aviso completo y dentro de la forma.</summary>
    public sealed class MobMechanicDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public FloorStyle Floor { get; }
        public TelegraphShape Shape { get; }
        public float TelegraphSeconds { get; }
        public float Damage { get; }
        public float Range { get; }
        /// <summary>Regla visible extra si es élite (base + 1).</summary>
        public string EliteRuleKey { get; }
        public string CauseKey => "ui.cause." + Id;
        public string NameKey => "ui.mob." + Id + ".name";
        /// <summary>Sprite existente del sector (sin recolorear
        /// arte nuevo: la mecánica manda, el arte de mob nuevo
        /// es deuda de Arte salvo Lápida piloto).</summary>
        public string SpriteFallback { get; }

        internal MobMechanicDef(string id, string name,
            FloorStyle floor, TelegraphShape shape, float telegraph,
            float damage, float range, string spriteFallback)
        {
            Id = id; DisplayName = name; Floor = floor;
            Shape = shape; TelegraphSeconds = telegraph;
            Damage = damage; Range = range;
            EliteRuleKey = "ui.elite." + id;
            SpriteFallback = spriteFallback;
        }
    }

    public sealed class MiniBossMechanicDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public FloorStyle Floor { get; }
        public string[] Phase1Attacks { get; }
        public string[] Phase2Attacks { get; }
        public float Phase2Threshold { get; }
        public int SummonCap { get; }
        public string CauseKey => "ui.cause." + Id;

        internal MiniBossMechanicDef(string id, string name,
            FloorStyle floor, string[] phase1, string[] phase2,
            int summonCap = 0)
        {
            Id = id; DisplayName = name; Floor = floor;
            Phase1Attacks = phase1; Phase2Attacks = phase2;
            Phase2Threshold = 0.55f; SummonCap = summonCap;
        }

        public bool IsPhase2(float healthFraction) =>
            healthFraction <= Phase2Threshold;

        public string AttackAt(bool phase2, int index)
        {
            string[] list = phase2 ? Phase2Attacks : Phase1Attacks;
            int i = ((index % list.Length) + list.Length) %
                    list.Length;
            return list[i];
        }
    }

    /// <summary>Catálogo Bloque 4: 12 mobs (2/piso), 6 mini-bosses
    /// doble fase y Tollan. Justicia común en
    /// <see cref="TelegraphJustice"/>.</summary>
    public static class MonsterMechanics
    {
        private static readonly ReadOnlyCollection<MobMechanicDef>
            MobList = new List<MobMechanicDef>
            {
                // Forja
                new MobMechanicDef("fuelle", "Fuelle",
                    FloorStyle.Forja, TelegraphShape.Cone, 0.7f, 10f,
                    3.6f, "V05/mob-fuelle-andante"),
                new MobMechanicDef("escoria", "Escoria",
                    FloorStyle.Forja, TelegraphShape.Line, 0.65f, 14f,
                    4.2f, "V05/mob-tenaza-escoria"),
                // Catacumbas
                new MobMechanicDef("lapida", "Lápida Andante",
                    FloorStyle.Catacumbas, TelegraphShape.Arc, 0.6f,
                    16f, 2.2f, "V05/mob-lapida-andante"),
                new MobMechanicDef("nicho", "Nicho",
                    FloorStyle.Catacumbas, TelegraphShape.Fan, 0.7f,
                    8f, 6f, "V05/mob-sepulturero-costillas"),
                // Archivo
                new MobMechanicDef("copista", "Copista",
                    FloorStyle.Archivo, TelegraphShape.Line, 0.65f,
                    9f, 7f, "V05/mob-copista-aracnido"),
                new MobMechanicDef("escriba-menor", "Escriba menor",
                    FloorStyle.Archivo, TelegraphShape.Zone, 0.8f,
                    7f, 6f, "V05/mob-coro-agujas"),
                // Jardín
                new MobMechanicDef("raiz", "Raíz",
                    FloorStyle.JardinDeCeniza, TelegraphShape.Circle,
                    0.8f, 6f, 4.5f, "V05/mob-raiz-caminante"),
                new MobMechanicDef("espina", "Espina",
                    FloorStyle.JardinDeCeniza, TelegraphShape.Circle,
                    0.65f, 10f, 3f, "V05/mob-brinca-espinas"),
                // Taller
                new MobMechanicDef("marioneta", "Marioneta",
                    FloorStyle.Taller, TelegraphShape.Arc, 0.6f, 11f,
                    2.6f, "V05/mob-marioneta-engranaje"),
                new MobMechanicDef("engranaje", "Engranaje",
                    FloorStyle.Taller, TelegraphShape.Line, 0.65f,
                    12f, 5f, "V05/mob-banco-andante"),
                // Cripta Baja
                new MobMechanicDef("ahogado", "Ahogado",
                    FloorStyle.CriptaBaja, TelegraphShape.HookLine,
                    0.75f, 9f, 5.5f, "V05/mob-polilla-cripta"),
                new MobMechanicDef("alma-atada", "Alma atada",
                    FloorStyle.CriptaBaja, TelegraphShape.Orbit, 0.65f,
                    12f, 3.4f, "V05/mob-lapida-andante"),
                // Expansión v0.6.7: 2 mobs por piso.
                new MobMechanicDef("anguila-de-cadena", "Anguila de Cadena",
                    FloorStyle.AcueductoAhogado,
                    TelegraphShape.Line, 0.65f, 13f,
                    5.0f, "Expansion/acueducto-mob-a"),
                new MobMechanicDef("buzo-sin-aire", "Buzo sin Aire",
                    FloorStyle.AcueductoAhogado,
                    TelegraphShape.Fan, 0.7f, 9f,
                    6.0f, "Expansion/acueducto-mob-b"),
                new MobMechanicDef("manos-largas", "Manos Largas",
                    FloorStyle.BazarSepultado,
                    TelegraphShape.Arc, 0.6f, 11f,
                    2.6f, "Expansion/bazar-mob-a"),
                new MobMechanicDef("pregonero-hueco", "Pregonero Hueco",
                    FloorStyle.BazarSepultado,
                    TelegraphShape.Cone, 0.7f, 9f,
                    4.2f, "Expansion/bazar-mob-b"),
                new MobMechanicDef("perro-de-salmuera", "Perro de Salmuera",
                    FloorStyle.SalinaDeLagrimas,
                    TelegraphShape.Line, 0.6f, 12f,
                    5.0f, "Expansion/salina-mob-a"),
                new MobMechanicDef("cosechador-de-sal", "Cosechador de Sal",
                    FloorStyle.SalinaDeLagrimas,
                    TelegraphShape.Zone, 0.75f, 10f,
                    5.5f, "Expansion/salina-mob-b"),
                new MobMechanicDef("cometa-encadenado", "Cometa Encadenado",
                    FloorStyle.ObservatorioHundido,
                    TelegraphShape.Line, 0.65f, 13f,
                    6.0f, "Expansion/observatorio-mob-a"),
                new MobMechanicDef("lente-andante", "Lente Andante",
                    FloorStyle.ObservatorioHundido,
                    TelegraphShape.Cone, 0.7f, 10f,
                    4.5f, "Expansion/observatorio-mob-b"),
                new MobMechanicDef("lobo-de-escarcha", "Lobo de Escarcha",
                    FloorStyle.NeveraDeLaCiudad,
                    TelegraphShape.Line, 0.6f, 12f,
                    5.5f, "Expansion/nevera-mob-a"),
                new MobMechanicDef("gancho-de-hielo", "Gancho de Hielo",
                    FloorStyle.NeveraDeLaCiudad,
                    TelegraphShape.HookLine, 0.7f, 10f,
                    5.5f, "Expansion/nevera-mob-b"),
                new MobMechanicDef("mascara-vacia", "Máscara Vacía",
                    FloorStyle.TeatroHundido,
                    TelegraphShape.Arc, 0.6f, 11f,
                    2.6f, "Expansion/teatro-mob-a"),
                new MobMechanicDef("tramoyista", "Tramoyista",
                    FloorStyle.TeatroHundido,
                    TelegraphShape.Zone, 0.75f, 10f,
                    5.5f, "Expansion/teatro-mob-b"),
                new MobMechanicDef("cangrejo-de-caldera", "Cangrejo de Caldera",
                    FloorStyle.TermasDeVapor,
                    TelegraphShape.Arc, 0.7f, 14f,
                    2.8f, "Expansion/termas-mob-a"),
                new MobMechanicDef("sombra-de-vapor", "Sombra de Vapor",
                    FloorStyle.TermasDeVapor,
                    TelegraphShape.Zone, 0.7f, 9f,
                    5.0f, "Expansion/termas-mob-b"),
                new MobMechanicDef("grumete-ahogado", "Grumete Ahogado",
                    FloorStyle.AstilleroSeco,
                    TelegraphShape.Line, 0.65f, 11f,
                    4.5f, "Expansion/astillero-mob-a"),
                new MobMechanicDef("gaviota-de-hueso", "Gaviota de Hueso",
                    FloorStyle.AstilleroSeco,
                    TelegraphShape.Fan, 0.65f, 9f,
                    6.0f, "Expansion/astillero-mob-b"),
                new MobMechanicDef("obrera-sin-alas", "Obrera sin Alas",
                    FloorStyle.ColmenarDeCera,
                    TelegraphShape.Arc, 0.65f, 12f,
                    2.6f, "Expansion/colmenar-mob-a"),
                new MobMechanicDef("zangano-de-humo", "Zángano de Humo",
                    FloorStyle.ColmenarDeCera,
                    TelegraphShape.Zone, 0.75f, 10f,
                    5.5f, "Expansion/colmenar-mob-b"),
                new MobMechanicDef("topo-de-carbon", "Topo de Carbón",
                    FloorStyle.MinaDeCarbonVivo,
                    TelegraphShape.Line, 0.65f, 12f,
                    5.5f, "Expansion/mina-mob-a"),
                new MobMechanicDef("lampara-andante", "Lámpara Andante",
                    FloorStyle.MinaDeCarbonVivo,
                    TelegraphShape.Circle, 0.7f, 10f,
                    4.5f, "Expansion/mina-mob-b"),
            }.AsReadOnly();

        private static readonly ReadOnlyCollection<
            MiniBossMechanicDef> MiniBossList =
            new List<MiniBossMechanicDef>
            {
                new MiniBossMechanicDef("bestia-escoria",
                    "Bestia de Escoria", FloorStyle.Forja,
                    new[] { "carga", "pisoton" },
                    new[] { "brasas", "carga-doble", "pisoton" }),
                new MiniBossMechanicDef("sierpe-nichos",
                    "Sierpe de los Nichos", FloorStyle.Catacumbas,
                    new[] { "cerco-nichos", "mordida-arco" },
                    new[] { "bajo-suelo-rastro", "cerco-nichos" }),
                new MiniBossMechanicDef("escriba-sin-ojos",
                    "Escriba Sin Ojos", FloorStyle.Archivo,
                    new[] { "zonas-tinta", "abanico" },
                    new[] { "marca-posicion-explota", "abanico",
                        "zonas-tinta" }),
                new MiniBossMechanicDef("madre-espinas",
                    "Madre de Espinas", FloorStyle.JardinDeCeniza,
                    new[] { "raices", "invocacion" },
                    new[] { "cerco-espinas", "invocacion", "raices" },
                    summonCap: 3),
                new MiniBossMechanicDef("capataz-cuatro-manos",
                    "Capataz de Cuatro Manos", FloorStyle.Taller,
                    new[] { "combo-herramienta", "sierra" },
                    new[] { "dos-herramientas-seguidas",
                        "combo-herramienta" }),
                new MiniBossMechanicDef("carcelero-hundido",
                    "Carcelero Hundido", FloorStyle.CriptaBaja,
                    new[] { "ganchos", "almas-orbita" },
                    new[] { "cadena-zona", "ganchos", "almas-orbita" },
                    summonCap: 2),
                // Expansión v0.6.7.
                new MiniBossMechanicDef("compuerta-viviente",
                    "Compuerta Viviente", FloorStyle.AcueductoAhogado,
                    new[] { "chorro-presion", "gancho-cadena" },
                    new[] { "golpe-hoja", "inundacion-total" }),
                new MiniBossMechanicDef("tasador",
                    "Tasador", FloorStyle.BazarSepultado,
                    new[] { "contrapeso", "deuda-monedas" },
                    new[] { "embargo", "platillos-giro" }),
                new MiniBossMechanicDef("viuda",
                    "Viuda de Sal", FloorStyle.SalinaDeLagrimas,
                    new[] { "dedo-cristal", "llanto-cruz" },
                    new[] { "corona-orbital", "oleada" }),
                new MiniBossMechanicDef("vigia-de-cristal",
                    "Vigía de Cristal", FloorStyle.ObservatorioHundido,
                    new[] { "anillo-onda", "rayo" },
                    new[] { "anillo-doble", "rayo-cruzado" }),
                new MiniBossMechanicDef("carnicero",
                    "Carnicero de la Nevera", FloorStyle.NeveraDeLaCiudad,
                    new[] { "hachazo", "cadena-arrastre" },
                    new[] { "hachazo-doble", "cruce-x" }),
                new MiniBossMechanicDef("apuntador",
                    "Apuntador Hundido", FloorStyle.TeatroHundido,
                    new[] { "pagina", "pagina-fuego" },
                    new[] { "lluvia-paginas", "gancho-cuerda" }),
                new MiniBossMechanicDef("matrona-de-vapor",
                    "Matrona de Vapor", FloorStyle.TermasDeVapor,
                    new[] { "anillo-presion", "chorro" },
                    new[] { "doble-chorro", "nube" }),
                new MiniBossMechanicDef("capitan",
                    "Capitán del Astillero Seco", FloorStyle.AstilleroSeco,
                    new[] { "anclazo", "arpon" },
                    new[] { "embestida", "astillas" }),
                new MiniBossMechanicDef("reina",
                    "Reina de Cera", FloorStyle.ColmenarDeCera,
                    new[] { "anillo-cera", "pulso-nucleo" },
                    new[] { "lluvia-miel", "pulso-nucleo" }),
                new MiniBossMechanicDef("veta-madre",
                    "Veta Madre", FloorStyle.MinaDeCarbonVivo,
                    new[] { "grieta", "desprendimiento" },
                    new[] { "grieta-doble", "pulso-brasa" }),
            }.AsReadOnly();

        public static IReadOnlyList<MobMechanicDef> Mobs => MobList;
        public static IReadOnlyList<MiniBossMechanicDef> MiniBosses =>
            MiniBossList;

        public static List<MobMechanicDef> MobsForFloor(
            FloorStyle floor)
        {
            var result = new List<MobMechanicDef>(2);
            foreach (MobMechanicDef mob in MobList)
                if (mob.Floor == floor) result.Add(mob);
            return result;
        }

        public static MobMechanicDef MobForSpawn(FloorStyle floor,
            int ordinal)
        {
            List<MobMechanicDef> pool = MobsForFloor(floor);
            int index = ((ordinal % pool.Count) + pool.Count) %
                        pool.Count;
            return pool[index];
        }

        public static MobMechanicDef MobById(string id)
        {
            foreach (MobMechanicDef mob in MobList)
                if (mob.Id == id) return mob;
            return null;
        }

        public static MiniBossMechanicDef MiniBossForFloor(
            FloorStyle floor)
        {
            foreach (MiniBossMechanicDef def in MiniBossList)
                if (def.Floor == floor) return def;
            return null;
        }

        public static MiniBossMechanicDef MiniBossById(string id)
        {
            foreach (MiniBossMechanicDef def in MiniBossList)
                if (def.Id == id) return def;
            return null;
        }
    }

    /// <summary>Justicia de ataque fuerte aprobada: forma en suelo
    /// que se rellena + sonido + pausa; daño solo al impacto y
    /// dentro de la forma. Daño enemigo rojo/brasa; la habilidad
    /// del jugador nunca usa ese color.</summary>
    public static class TelegraphJustice
    {
        public const float MinTelegraphSeconds = 0.6f;
        /// <summary>Pausa de lectura tras rellenar, antes de daño.</summary>
        public const float ReadPauseSeconds = 0.12f;
        // Rojo/brasa enemigo (RGB normalizado).
        public const float EnemyR = 1f;
        public const float EnemyG = 0.18f;
        public const float EnemyB = 0.12f;
        // Habilidad del jugador: cian, nunca rojo/brasa.
        public const float PlayerAbilityR = 0.4f;
        public const float PlayerAbilityG = 0.9f;
        public const float PlayerAbilityB = 1f;

        public static bool IsEnemyDamageColor(float r, float g,
            float b) => r > 0.8f && g < 0.45f && b < 0.3f;

        public static bool PlayerAbilityUsesEnemyColor =>
            IsEnemyDamageColor(PlayerAbilityR, PlayerAbilityG,
                PlayerAbilityB);

        /// <summary>Progreso de relleno 0..1 (clamp).</summary>
        public static float FillProgress(float elapsed,
            float telegraphSeconds)
        {
            if (telegraphSeconds <= 0f) return 1f;
            float value = elapsed / telegraphSeconds;
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        /// <summary>¿Puede dañar ya? Solo tras aviso completo +
        /// pausa de lectura, y dentro de la forma.</summary>
        public static bool CanDamage(float elapsed,
            float telegraphSeconds, bool insideShape)
        {
            return insideShape &&
                   elapsed >= Math.Max(MinTelegraphSeconds,
                       telegraphSeconds) + ReadPauseSeconds;
        }

        /// <summary>Dentro de un arco (Lápida): distancia y ángulo.</summary>
        public static bool InsideArc(float distance, float range,
            float angleDeltaDeg, float halfArcDeg)
        {
            return distance <= range &&
                   Math.Abs(angleDeltaDeg) <= halfArcDeg;
        }

        public static bool InsideCircle(float distance, float radius)
            => distance <= radius;

        /// <summary>Dentro de la línea fijada al avisar
        /// (gancho/carga): avance dentro de alcance y
        /// lateral dentro del semiancho. Salirse esquiva.</summary>
        public static bool InsideLine(float along, float lateral,
            float range, float halfWidth) =>
            along >= 0f && along <= range &&
            Math.Abs(lateral) <= halfWidth;

        public static bool InsideCone(float distance, float range,
            float angleDeltaDeg, float halfConeDeg) =>
            InsideArc(distance, range, angleDeltaDeg, halfConeDeg);
    }

    /// <summary>Élite = base + 1 regla visible (anillo + icono +
    /// texto de regla). Nunca solo más vida en silencio.</summary>
    public static class EliteRules
    {
        public static string RuleKeyFor(string mobId) =>
            "ui.elite." + mobId;

        /// <summary>Regla +1 real de élite (base + 1, no
        /// mini-boss de sector): repite su ataque una vez
        /// tras recuperarse, con anillo/corona/aviso.</summary>
        public static bool RepeatsAttack(bool isElite,
            bool alreadyRepeated) =>
            isElite && !alreadyRepeated;

        public static bool HasVisibleRule(bool isElite,
            bool ringShown, bool ruleTextShown) =>
            !isElite || (ringShown && ruleTextShown);
    }

    /// <summary>Tollan Bloque 4: tañido de aviso ANTES de onda /
    /// invocación / yunque; fase 2 al 55%; sin simultáneos
    /// injustos (un ataque fuerte cada vez); invocación tope 2;
    /// ventana de daño en recuperación.</summary>
    public static class TollanMechanics
    {
        public const float Phase2Threshold = 0.55f;
        public const int SummonCap = 2;
        public const float CueWarningSeconds = 0.8f;
        public const float RecoveryWindowSeconds = 1.6f;
        public const float RecoveryDamageMultiplier = 1.5f;
        /// <summary>HP de ficha (850, oleada 2 balance): el
        /// asset/bootstrap deben espejarlo. Sube desde 650
        /// porque el mini-boss de capítulo ya llega a 576
        /// con vida propia y Tollan debe seguir siendo el
        /// muro final (TTK perfecto ~28 s a DPS 30).</summary>
        public const float FichaHp = 850f;
        // Onda/telegraph rojo-brasa (daño enemigo).
        public const float WaveR = 1f;
        public const float WaveG = 0.22f;
        public const float WaveB = 0.14f;

        /// <summary>F2 sin simultáneos injustos: zonas
        /// calientes nunca con invocados vivos ni con un
        /// ataque fuerte en curso.</summary>
        public static bool CanSpawnHotZones(int aliveSummons,
            bool strongAttackInFlight) =>
            aliveSummons <= 0 && !strongAttackInFlight;

        public static readonly string[] Phase1Attacks =
            { "onda", "invocacion", "yunque" };
        public static readonly string[] Phase2Attacks =
            { "onda", "yunque", "invocacion", "onda-doble" };

        public static bool IsPhase2(float healthFraction) =>
            healthFraction <= Phase2Threshold;

        public static string AttackAt(bool phase2, int index)
        {
            string[] list = phase2 ? Phase2Attacks : Phase1Attacks;
            int i = ((index % list.Length) + list.Length) %
                    list.Length;
            return list[i];
        }

        /// <summary>El tañido suena antes: el ataque no puede
        /// dañar hasta aviso + telegraph.</summary>
        public static bool CanDamage(float sinceCue,
            float telegraphSeconds, bool insideShape) =>
            TelegraphJustice.CanDamage(
                sinceCue - CueWarningSeconds, telegraphSeconds,
                insideShape);

        public static bool CanSummon(int aliveSummons) =>
            aliveSummons < SummonCap;

        /// <summary>Sin simultáneos injustos: si ya hay un ataque
        /// fuerte en curso, el siguiente espera.</summary>
        public static bool CanStartStrongAttack(
            int strongAttacksInFlight) =>
            strongAttacksInFlight <= 0;

        public static float DamageTakenMultiplier(
            bool inRecoveryWindow) =>
            inRecoveryWindow ? RecoveryDamageMultiplier : 1f;
    }

    /// <summary>Piloto de animación: estados y tiempos puros de
    /// Lápida y Tollan (títere por código sobre capas). Brazos en
    /// una sola capa en ambos: se animan juntos.</summary>
    public enum LapidaAnimState
    {
        Idle, Aviso, Golpe, Vulnerable, Recuperacion,
    }

    public enum TollanAnimState
    {
        Idle, TanidoAviso, Ataque, Vulnerable, Recuperacion,
        TransicionF2,
    }

    public static class PilotAnimation
    {
        // Lápida: aviso 0,6 s (arco rojo se rellena), golpe
        // breve, vulnerable inclinada, recuperación.
        public const float LapidaAvisoSeconds = 0.6f;
        public const float LapidaGolpeSeconds = 0.22f;
        public const float LapidaVulnerableSeconds = 1.2f; // spec cb-06/cb-12
        public const float LapidaRecuperacionSeconds = 0.5f;
        public const float LapidaIdleSwayPeriod = 2.4f;
        public const float LapidaArcRange = 2.2f;
        public const float LapidaHalfArcDeg = 55f;

        public static LapidaAnimState LapidaStateAt(
            float secondsSinceAvisoStart)
        {
            if (secondsSinceAvisoStart < 0f)
                return LapidaAnimState.Idle;
            float t = secondsSinceAvisoStart;
            if (t < LapidaAvisoSeconds)
                return LapidaAnimState.Aviso;
            t -= LapidaAvisoSeconds;
            if (t < LapidaGolpeSeconds)
                return LapidaAnimState.Golpe;
            t -= LapidaGolpeSeconds;
            if (t < LapidaVulnerableSeconds)
                return LapidaAnimState.Vulnerable;
            t -= LapidaVulnerableSeconds;
            if (t < LapidaRecuperacionSeconds)
                return LapidaAnimState.Recuperacion;
            return LapidaAnimState.Idle;
        }

        /// <summary>Daño de Lápida solo dentro del arco al
        /// impacto (instante del golpe, no durante el aviso).</summary>
        public static bool LapidaCanDamage(
            float secondsSinceAvisoStart, float distance,
            float angleDeltaDeg)
        {
            return LapidaStateAt(secondsSinceAvisoStart) ==
                       LapidaAnimState.Golpe &&
                   TelegraphJustice.InsideArc(distance,
                       LapidaArcRange, angleDeltaDeg,
                       LapidaHalfArcDeg);
        }

        /// <summary>Pose por estado: inclinación del cuerpo (grados),
        /// brazos arriba 0..1, brillo de ojos/grietas 0..1,
        /// estiramiento vertical. Gameplay lo aplica a las capas.</summary>
        public static void LapidaPose(LapidaAnimState state,
            float stateProgress, float time,
            out float bodyTiltDeg, out float armsUp,
            out float glow, out float stretchY)
        {
            float p = stateProgress < 0f ? 0f
                : stateProgress > 1f ? 1f : stateProgress;
            switch (state)
            {
                case LapidaAnimState.Aviso:
                    bodyTiltDeg = -8f * p; armsUp = p;
                    glow = 0.4f + 0.6f * p; stretchY = 1f + 0.06f * p;
                    break;
                case LapidaAnimState.Golpe:
                    bodyTiltDeg = 10f; armsUp = 0f; glow = 1f;
                    stretchY = 0.88f;
                    break;
                case LapidaAnimState.Vulnerable:
                    bodyTiltDeg = 7f; armsUp = 0.15f;
                    glow = 0.6f + 0.4f *
                        (float)Math.Sin(time * 10f) * 0.5f + 0.2f;
                    stretchY = 0.96f;
                    break;
                case LapidaAnimState.Recuperacion:
                    bodyTiltDeg = 7f * (1f - p);
                    armsUp = 0.15f * (1f - p); glow = 0.3f * (1f - p);
                    stretchY = 0.96f + 0.04f * p;
                    break;
                default: // Idle balanceo
                    bodyTiltDeg = 2.5f *
                        (float)Math.Sin(time * 2f * Math.PI /
                            LapidaIdleSwayPeriod);
                    armsUp = 0.1f; glow = 0.15f; stretchY = 1f;
                    break;
            }
        }

        /// <summary>Escala desde la base, nunca compuesta
        /// frame a frame (títere exponencial corregido).</summary>
        public static float ScaleFromBase(float baseScale,
            float factor) => baseScale * factor;

        // Tollan: badajo oscila, tañido aviso, telegraph de
        // onda/yunque, recuperación = ventana de daño, F2 enojada.
        public const float TollanTanidoSeconds =
            TollanMechanics.CueWarningSeconds;
        public const float TollanBadajoPeriod = 1.8f;

        public static float BadajoAngleDeg(float time, bool tanido)
        {
            float amplitude = tanido ? 28f : 10f;
            return amplitude * (float)Math.Sin(
                time * 2f * Math.PI / TollanBadajoPeriod);
        }

        public static void TollanPose(TollanAnimState state,
            bool phase2, float stateProgress, float time,
            out float bellTiltDeg, out float armsOpen,
            out float badajoDeg, out float eyeGlow)
        {
            float p = stateProgress < 0f ? 0f
                : stateProgress > 1f ? 1f : stateProgress;
            badajoDeg = BadajoAngleDeg(time,
                state == TollanAnimState.TanidoAviso);
            switch (state)
            {
                case TollanAnimState.TanidoAviso:
                    bellTiltDeg = -6f * p; armsOpen = p;
                    eyeGlow = 0.7f + 0.3f * p;
                    break;
                case TollanAnimState.Ataque:
                    bellTiltDeg = 8f; armsOpen = 0.2f; eyeGlow = 1f;
                    break;
                case TollanAnimState.Vulnerable:
                    // Distinta de recuperación: inclinada y
                    // temblando, brazos abiertos, ojo expuesto
                    // pulsante (castigar pegado, sin contacto).
                    bellTiltDeg = 9f + 1.5f *
                        (float)Math.Sin(time * 16f);
                    armsOpen = 0.9f;
                    eyeGlow = 0.75f + 0.25f *
                        (float)Math.Sin(time * 10f);
                    break;
                case TollanAnimState.Recuperacion:
                    bellTiltDeg = 4f * (1f - p); armsOpen = 0.3f;
                    eyeGlow = 0.35f;
                    break;
                case TollanAnimState.TransicionF2:
                    bellTiltDeg = 5f *
                        (float)Math.Sin(time * 18f);
                    armsOpen = 1f; eyeGlow = 1f;
                    break;
                default:
                    bellTiltDeg = 1.5f *
                        (float)Math.Sin(time * 2f * Math.PI / 3.2f);
                    armsOpen = 0.25f;
                    eyeGlow = phase2 ? 0.85f : 0.4f;
                    break;
            }
            if (phase2) eyeGlow = Math.Min(1f, eyeGlow + 0.15f);
        }
    }

    /// <summary>Reglas de movimiento/ataque monstruo:
    /// slow una sola vez, carga respeta slow/enraizado/
    /// aturdimiento, tope de invocación por dueño y forma
    /// de telegraph por ataque de mini-boss (rotación
    /// sincronizada aviso=ejecución).</summary>
    public static class MonsterRules
    {
        public static float SlowedSpeed(float speed,
            float slowMultiplier) => speed * slowMultiplier;

        public static float ChargeSpeed(float chargeSpeed,
            bool rooted, bool stunned, float slowMultiplier) =>
            rooted || stunned ? 0f
            : chargeSpeed * slowMultiplier;

        public static bool CanSummon(int alive, int cap) =>
            cap > 0 && alive < cap;

        public static TelegraphShape TelegraphShapeFor(
            string miniBossAttack)
        {
            switch (miniBossAttack)
            {
                case "carga":
                case "carga-doble":
                case "bajo-suelo-rastro":
                case "combo-herramienta":
                case "sierra":
                    return TelegraphShape.Line;
                case "mordida-arco":
                    return TelegraphShape.Arc;
                case "abanico":
                case "almas-orbita":
                case "dos-herramientas-seguidas":
                    return TelegraphShape.Fan;
                case "ganchos":
                    return TelegraphShape.HookLine;
                case "invocacion":
                    return TelegraphShape.Circle;
                default:
                    return TelegraphShape.Zone;
            }
        }

        /// <summary>Alcance real del ataque (la forma que se
        /// dibuja es la que daña).</summary>
        public static float TelegraphRangeFor(
            string miniBossAttack)
        {
            switch (miniBossAttack)
            {
                case "carga":
                case "carga-doble":
                case "bajo-suelo-rastro":
                case "combo-herramienta":
                case "sierra": return 4.2f;
                case "mordida-arco": return 2.6f;
                case "ganchos": return 5.5f;
                case "abanico":
                case "almas-orbita":
                case "dos-herramientas-seguidas": return 6f;
                default: return 2.2f;
            }
        }
    }

    /// <summary>Contacto justo: aviso visible antes del
    /// daño; salir del contacto lo esquiva y reinicia.</summary>
    public sealed class ContactWarning
    {
        private readonly float _warningSeconds;
        private float _touchingFor;
        public bool WarningShown => _touchingFor > 0f;
        public ContactWarning(float warningSeconds = 0.35f) =>
            _warningSeconds = warningSeconds;
        /// <summary>True solo en el tick en que el daño de
        /// contacto puede entrar (tras el aviso completo).</summary>
        public bool Tick(float dt, bool touching)
        {
            if (!touching)
            {
                _touchingFor = 0f;
                return false;
            }
            _touchingFor += dt;
            if (_touchingFor >= _warningSeconds)
            {
                _touchingFor = 0f;
                return true;
            }
            return false;
        }
        public void Reset() => _touchingFor = 0f;
    }
}
