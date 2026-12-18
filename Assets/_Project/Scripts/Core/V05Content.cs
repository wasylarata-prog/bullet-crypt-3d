using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Lenguaje visual del mundo (A bronce/ceniza, B piedra
    /// funeraria/hueso, C obsidiana/brasa). Aprobado 2026-12-13:
    /// A base comun, B/C completos solo en su sector.</summary>
    public enum SectorVisualFamily { A, B, C }

    /// <summary>Visual de una camara/sector v0.5: sprites esperados
    /// (Resources/Art/V05/*, con fallback a Polish A si el arte
    /// final aun no llego) y oscurecimiento. La geometria y los
    /// colliders no cambian: solo presentacion.</summary>
    public sealed class SectorVisual
    {
        public RingSector Sector { get; }
        public SectorVisualFamily Family { get; }
        public string FloorSprite { get; }
        public string WallSprite { get; }
        public string PropSprite { get; }
        /// <summary>Multiplicador de tinte 0..1 (B oscura, Cripta
        /// Baja C aun mas oscuro; vetas C apagadas en Forja).</summary>
        public float Darkness { get; }
        /// <summary>Piezas del manifiesto por familia (puerta,
        /// cofre, altar, brasero, muro, esquina); A = Polish.</summary>
        // Expansión v0.6.7: sprites propios por piso que
        // sustituyen a la familia A/B/C (null en base).
        public string GateClosedOverride { get; internal set; }
        public string GateOpenOverride { get; internal set; }
        public string ChestOverride { get; internal set; }
        public string ChestOpenOverride { get; internal set; }
        public string AltarOverride { get; internal set; }
        public string BrazierOverride { get; internal set; }
        public string BrazierOffOverride { get; internal set; }
        public string CrackedOverride { get; internal set; }
        public string BrokenOverride { get; internal set; }
        public string PropBOverride { get; internal set; }
        public string MarkerEntrada { get; internal set; }
        public string MarkerEleccion { get; internal set; }
        public string MarkerEvento { get; internal set; }
        public string MarkerElite { get; internal set; }
        public string MarkerSello { get; internal set; }

        public string GateClosedSprite =>
            GateClosedOverride ??
            FamilySprite("puerta", "-cerrada");
        public string GateOpenSprite =>
            GateOpenOverride ??
            FamilySprite("puerta", "-abierta");
        public string ChestSprite =>
            ChestOverride ?? FamilySprite("cofre", "-cerrado");
        /// <summary>Cofre abierto de la familia (B/C v0.5; A =
        /// Polish). Sin pieza «reclamado» B/C: tras 3 s se tiñe
        /// el abierto, no se cambia de familia.</summary>
        public string ChestOpenSprite =>
            ChestOpenOverride ??
            FamilySprite("cofre", "-abierto");
        public string AltarSprite =>
            AltarOverride ?? FamilySprite("altar", "");
        public string BrazierSprite =>
            BrazierOverride ??
            (Family == SectorVisualFamily.A
                ? "Polish/brasero"
                : "V05/brasero-" + FamilySlug + "-encendido");
        public string BrazierOffSprite =>
            BrazierOffOverride ??
            (Family == SectorVisualFamily.A
                ? "Polish/brasero-apagado"
                : "V05/brasero-" + FamilySlug + "-apagado");
        public string CrackedSprite =>
            CrackedOverride ??
            FamilySprite("muro", "-agrietado");
        public string BrokenSprite =>
            BrokenOverride ?? FamilySprite("muro", "-roto");
        /// <summary>Esquina por familia A/B/C v0.5 (legado:
        /// en La Bajada ya no se usa; la sustituye el set por
        /// piso de <see cref="BajadaWallPieces"/> v0.6.4. Se
        /// conserva para el Anillo heredado y sus tests).</summary>
        public string CornerSprite => FamilySprite("esquina", "");

        /// <summary>Prefijo del set de pared de La Bajada de
        /// este sector/piso (forja, catacumbas, archivo,
        /// jardin, taller, cripta).</summary>
        public string BajadaPrefix =>
            BajadaWallPieces.PrefixFor(Sector);

        /// <summary>Pieza de pared exacta por máscara
        /// WallAutotile en el piso de este sector (esquina/
        /// remate/T/cruce dibujadas en su orientación, recta
        /// &lt;p&gt;-pared en 5/10, null en aislado 0). Sin
        /// giro ni espejo: ver BajadaWallPieces.</summary>
        public string WallPieceSprite(int mask) =>
            BajadaWallPieces.SpriteNameFor(Sector, mask);

        /// <summary>Recta del piso (&lt;p&gt;-pared).</summary>
        public string StraightWallSprite =>
            BajadaWallPieces.StraightSpriteName(Sector);

        private string FamilySlug =>
            Family == SectorVisualFamily.B ? "b" : "c";

        private string FamilySprite(string piece, string suffix)
        {
            if (Family == SectorVisualFamily.A)
            {
                switch (piece)
                {
                    case "puerta":
                        return suffix == "-abierta"
                            ? "Polish/puerta-reja-abierta"
                            : "Polish/puerta-reja-a";
                    case "cofre":
                        return suffix == "-abierto"
                            ? "Polish/cofre-abierto"
                            : "Polish/cofre-cerrado";
                    case "altar": return "Polish/altar-sello";
                    case "muro":
                        return suffix == "-roto"
                            ? "Polish/muro-roto"
                            : "Polish/muro-agrietado-a";
                    default: return "Polish/pared-esquina-interior";
                }
            }
            return "V05/" + piece + "-" + FamilySlug + suffix;
        }

        internal SectorVisual(RingSector sector,
            SectorVisualFamily family, string floor, string wall,
            string prop, float darkness)
        {
            Sector = sector;
            Family = family;
            FloorSprite = floor;
            WallSprite = wall;
            PropSprite = prop;
            Darkness = darkness;
        }
    }

    /// <summary>Ataque telegrafiado de un mob v0.5. Cada uno se
    /// anuncia >=0,6 s (anillo + postura + sonido) antes de danar.</summary>
    public enum MobAttackKind
    {
        Charge,        // Tenaza: pinzas abiertas, carga con brasas
        Fan,           // Fuelle: se infla, abanico de 3 brasas
        Summon,        // Sepulturero: pala clavada, desentierra 1
        Leap,          // Sabueso: se agacha, salta en linea
        ZoneRain,      // Coro: circulo en suelo, lluvia de agujas
        SlowFan,       // Copista: abanico de plumas + tinta lenta
        LeapBurst,     // Brinca-Espinas: salta, anillo de esporas
        RootZone,      // Raiz: lineas de raiz que agarran (zona)
        Spin,          // Marioneta: engranaje rapido, giro cortante
        AnchoredBurst, // Banco: se ancla, rafaga de clavos
        Dive,          // Polilla: bate alas, embiste en zigzag
        SlamWave,      // Lapida: golpe al suelo, onda corta
    }

    /// <summary>Comportamiento mezclado del hibrido (capa visual de
    /// otro sector + este efecto). Hibridos: tañido e invocaciones
    /// de Tollan, sin sprite nuevo completo.</summary>
    public enum HybridTrait
    {
        ExtraNeedles,   // +Archivo: agujas al cerrar/atacar
        SporeCloud,     // +Jardin: nube lenta al atacar
        ExplodingRaise, // +Forja: lo revivido/zona explota (hot zone)
        ScissorSpin,    // +Taller: giro tras el ataque
        BoneRaise,      // +Catacumbas: puede levantar un mob debil
        FireInk,        // +Forja: tinta ignea (zona caliente)
        PaperNeedles,   // +Archivo: agujas en el aire
        WeakHound,      // +Catacumbas: brota sabueso debil
        SporeSpin,      // +Jardin: el giro suelta esporas
        NeedleDrawers,  // +Archivo: abanico extra + tinta
        EmberTrail,     // +Forja: estela de brasa al embestir
        MothRelease,    // +Taller: se abre y suelta polillas
    }

    public sealed class MobDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public RingSector Sector { get; }
        public EnemyPattern Pattern { get; }
        public MobAttackKind Attack { get; }
        public RingSector HybridSector { get; }
        public HybridTrait Hybrid { get; }
        public string Sprite { get; }
        public float TelegraphSeconds { get; }
        public float HpMultiplier { get; }
        public float SpeedMultiplier { get; }
        public float RadiusMultiplier { get; }

        internal MobDef(string id, string name, RingSector sector,
            EnemyPattern pattern, MobAttackKind attack,
            RingSector hybridSector, HybridTrait hybrid,
            float telegraph, float hp, float speed, float radius,
            string sprite = null)
        {
            Id = id;
            DisplayName = name;
            Sector = sector;
            Pattern = pattern;
            Attack = attack;
            HybridSector = hybridSector;
            Hybrid = hybrid;
            Sprite = sprite ?? "V05/mob-" + id;
            TelegraphSeconds = telegraph;
            HpMultiplier = hp;
            SpeedMultiplier = speed;
            RadiusMultiplier = radius;
        }
    }

    /// <summary>
    /// Reglas de rol v0.5 (corrección revisión): el mob/mini-boss
    /// manda sobre patrón, movimiento y carga; los datos de la
    /// variante (EnemyData) solo aportan números. Cada sector
    /// tiene 2 mobs y el spawn puede pedir el tercer patrón: el
    /// mob cae a otro del sector y su ataque puede ser melee con
    /// datos shooter/fan (chargeSpeed 0, banda 4,5-7: nunca
    /// llegaba al telegraph ≤3,4 ni se desplazaba al cargar) o
    /// a distancia con datos chaser (sin banda). Estas reglas
    /// puras lo resuelven sin tocar balance ni economía.
    /// </summary>
    public static class MobBehaviorRules
    {
        /// <summary>Suelo de velocidad de carga: un ataque melee
        /// siempre desplaza, aunque la variante traiga 0.</summary>
        public const float MinChargeSpeed = 6f;
        public const float DefaultChargeTime = 0.42f;
        public const float DefaultChargeRange = 3.4f;

        public static bool IsMeleeAttack(MobAttackKind attack)
        {
            switch (attack)
            {
                case MobAttackKind.Charge:
                case MobAttackKind.Leap:
                case MobAttackKind.LeapBurst:
                case MobAttackKind.Dive:
                case MobAttackKind.Spin:
                case MobAttackKind.SlamWave:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Velocidad de carga efectiva: la de los datos
        /// si es sana; si no, suelo ligado a la velocidad de
        /// movimiento (nunca 0 ni NaN).</summary>
        public static float EffectiveChargeSpeed(
            float dataChargeSpeed, float moveSpeed)
        {
            float floor = MinChargeSpeed;
            if (moveSpeed > 0f && !float.IsNaN(moveSpeed))
                floor = Math.Max(floor, moveSpeed * 2.4f);
            if (dataChargeSpeed > 0f &&
                !float.IsNaN(dataChargeSpeed) &&
                !float.IsInfinity(dataChargeSpeed))
                return Math.Max(dataChargeSpeed, floor);
            return floor;
        }

        public static float EffectiveChargeTime(float dataChargeTime)
        {
            return dataChargeTime > 0f &&
                   !float.IsNaN(dataChargeTime)
                ? dataChargeTime
                : DefaultChargeTime;
        }

        public static float EffectiveChargeRange(
            float dataChargeRange, bool isMiniBoss)
        {
            float range = dataChargeRange > 0f &&
                          !float.IsNaN(dataChargeRange)
                ? dataChargeRange
                : DefaultChargeRange;
            return isMiniBoss ? Math.Max(range, 4.2f) : range;
        }

        /// <summary>
        /// Banda de distancia preferida efectiva. Melee: sin
        /// banda (0/0, persigue hasta rango de telegraph). A
        /// distancia: la de los datos si es válida (conserva el
        /// +0,5 de Archivo); si los datos son chaser (0/0), la
        /// canónica del patrón del mob (shooter 4,5-6, fan 5-7).
        /// </summary>
        public static void PreferredBand(bool melee,
            EnemyPattern mobPattern, float dataMin, float dataMax,
            out float min, out float max)
        {
            if (melee)
            {
                min = 0f;
                max = 0f;
                return;
            }
            if (dataMin > 0f && dataMax > dataMin &&
                !float.IsNaN(dataMin) && !float.IsNaN(dataMax))
            {
                min = dataMin;
                max = dataMax;
                return;
            }
            if (mobPattern == EnemyPattern.Fan)
            {
                min = 5f;
                max = 7f;
            }
            else
            {
                min = 4.5f;
                max = 6f;
            }
        }

        /// <summary>
        /// Sentido radial del movimiento: +1 acercarse, -1
        /// alejarse, 0 rodear en banda. Melee siempre +1 fuera
        /// de rango de contacto: llega a atacar aunque la
        /// variante pidiera banda shooter/fan.
        /// </summary>
        public static int RadialMoveSign(bool melee, float distance,
            float bandMin, float bandMax)
        {
            if (melee)
                return distance > 0.6f ? 1 : 0;
            if (distance < bandMin)
                return -1;
            if (distance > bandMax)
                return 1;
            return 0;
        }
    }

    public sealed class MiniBossDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public RingSector Sector { get; }
        public bool IsNew { get; }
        public string SpritePhase1 { get; }
        public string SpritePhase2 { get; }
        public float Phase2Threshold { get; }
        public string[] AttacksPhase1 { get; }
        public string[] AttacksPhase2 { get; }
        /// <summary>Alma de sector liberada al caer (progreso de
        /// Vespera). Los 3 nuevos; los existentes guardan su
        /// camara como hasta ahora.</summary>
        public bool GrantsSoul { get; }
        public bool GrantsShortcutOrChest { get; }
        /// <summary>Solo Bestia/Escriba (camaras de sello). Los
        /// nuevos NO dan sello: los 3 sellos siguen en misiones.</summary>
        public bool GuardsSeal { get; }
        public int RewardRatCoin { get; }
        public float VisualFactor { get; }
        /// <summary>Vida propia de mini-boss (oleada 2
        /// balance): antes heredaba variante élite x2,2
        /// (44–106 HP, TTK 1,5–3,5 s y la F2/eco ni se
        /// veían). Tabla por capítulo 380→576: TTK perfecto
        /// 12,7–19,2 s a DPS mediano 30, real ~20–35 s
        /// esquivando. En libre se aplica
        /// MiniBossBalance.FreeHpFactor.</summary>
        public float BaseHp { get; }

        internal MiniBossDef(string id, string name,
            RingSector sector, bool isNew, string sprite1,
            string sprite2, string[] attacks1, string[] attacks2,
            bool soul, bool shortcut, bool guardsSeal, int reward,
            float visualFactor, float baseHp)
        {
            Id = id;
            DisplayName = name;
            Sector = sector;
            IsNew = isNew;
            SpritePhase1 = sprite1;
            SpritePhase2 = sprite2;
            Phase2Threshold = 0.55f; // Bloque 4: doble fase al 55%
            AttacksPhase1 = attacks1;
            AttacksPhase2 = attacks2;
            GrantsSoul = soul;
            GrantsShortcutOrChest = shortcut;
            GuardsSeal = guardsSeal;
            RewardRatCoin = reward;
            VisualFactor = visualFactor;
            BaseHp = baseHp;
        }
    }

    /// <summary>
    /// Vida final de mini-boss (oleada 2 balance). En
    /// capítulo manda la tabla BaseHp (ya crece por
    /// capítulo: aplicar además la escala de capítulo
    /// contaría doble) más el bono de sellos. En bajada
    /// libre, factor 0,75 (pelea más corta, farmeable)
    /// por la escala de profundidad/sellos.
    /// </summary>
    public static class MiniBossBalance
    {
        public const float FreeHpFactor = 0.75f;
        /// <summary>DPS mediano real de las 46 armas.</summary>
        public const float ReferenceDps = 30f;

        public static float HpFor(MiniBossDef def,
            int chapterNumber, int floorIndex,
            int seals, float sealHpPerSeal)
        {
            if (def == null)
                return 0f;
            if (chapterNumber > 0)
            {
                float sealBonus = sealHpPerSeal > 0f
                    ? sealHpPerSeal * RingMapGenerator
                        .ScalingTier(seals)
                    : 0f;
                return def.BaseHp * (1f + sealBonus);
            }
            return def.BaseHp * FreeHpFactor *
                DifficultyScale.HpScale(0, floorIndex,
                    seals, sealHpPerSeal);
        }

        public static float TtkSeconds(float hp, float dps) =>
            dps > 0f ? hp / dps : 0f;
    }

    /// <summary>Tañido = telegraph universal de Tollan.</summary>
    public enum TollanCue { Grave, Agudo, Doble, Continuo }

    public enum TollanAttack
    {
        GraveWave,       // onda anular
        AgudoFan,        // abanico con huecos
        DobleCharge,     // embestida (f2: doble, corrige una vez)
        ContinuoSummon,  // invocacion, tope 2 vivos
    }

    public static class TollanDef
    {
        public const string Id = "tollan-yunque";
        public const string DisplayName = "Tollan, el Yunque";
        public const float Phase2Threshold = 0.55f;
        public const int SummonCap = 2;
        /// <summary>Diametro del collider como fraccion del ancho
        /// visual: cachos/brazos extra son dibujo sin dano.</summary>
        public const float ColliderVisualRatio = 0.60f;
        /// <summary>Ancho visual objetivo (unidades). El collider
        /// (BossData.radius) debe ser VisualWidth*0,60/2.</summary>
        public const float VisualWidth = 2.8f;
        public const float ColliderRadius =
            VisualWidth * ColliderVisualRatio * 0.5f;
        /// <summary>Bolsa grande al romper la campana, ademas del
        /// drop de jefe existente: entra a la bolsa y se guarda
        /// entera al ganar (persistente).</summary>
        public const int BellBreakRatCoin = 150;

        public static TollanAttack AttackForCue(TollanCue cue)
        {
            switch (cue)
            {
                case TollanCue.Grave: return TollanAttack.GraveWave;
                case TollanCue.Agudo: return TollanAttack.AgudoFan;
                case TollanCue.Doble: return TollanAttack.DobleCharge;
                default: return TollanAttack.ContinuoSummon;
            }
        }

        public static TollanCue CueForAttack(TollanAttack attack)
        {
            switch (attack)
            {
                case TollanAttack.GraveWave: return TollanCue.Grave;
                case TollanAttack.AgudoFan: return TollanCue.Agudo;
                case TollanAttack.DobleCharge: return TollanCue.Doble;
                default: return TollanCue.Continuo;
            }
        }

        public static float TelegraphSeconds(TollanCue cue)
        {
            switch (cue)
            {
                case TollanCue.Grave: return 0.8f;
                case TollanCue.Agudo: return 0.65f;
                case TollanCue.Doble: return 0.75f;
                default: return 0.9f;
            }
        }

        // Rotacion legible: onda -> abanico -> embestida ->
        // invocacion (si hay hueco) -> abanico. En f2 la misma
        // rotacion mas rapida y la embestida es doble.
        private static readonly TollanAttack[] Rotation =
        {
            TollanAttack.GraveWave, TollanAttack.AgudoFan,
            TollanAttack.DobleCharge, TollanAttack.ContinuoSummon,
            TollanAttack.AgudoFan,
        };

        public static TollanAttack NextAttack(int phase,
            int decisionIndex, int aliveSummons)
        {
            int index = ((decisionIndex % Rotation.Length) +
                         Rotation.Length) % Rotation.Length;
            TollanAttack attack = Rotation[index];
            if (attack == TollanAttack.ContinuoSummon &&
                aliveSummons >= SummonCap)
                return TollanAttack.AgudoFan;
            return attack;
        }
    }

    /// <summary>Catalogo v0.5 puro (sin UnityEngine): visual por
    /// sector, 12 mobs, 6 mini-bosses. El arte final llega a
    /// produccion-v0.5/{sectores,enemigos}/ (o finales/) y se
    /// integra como Resources/Art/V05/* con estos nombres; si
    /// falta un PNG, gameplay cae al placeholder nombrado.</summary>
    public static class V05Content
    {
        private static readonly ReadOnlyCollection<MobDef> MobList =
            BuildMobs();
        private static readonly ReadOnlyCollection<MiniBossDef>
            MiniBossList = BuildMiniBosses();

        public static IReadOnlyList<MobDef> Mobs => MobList;
        public static IReadOnlyList<MiniBossDef> MiniBosses =>
            MiniBossList;

        public static SectorVisual VisualFor(RingSector sector)
        {
            if ((int)sector >=
                (int)RingSector.AcueductoAhogado)
                return ExpansionVisual(sector);
            switch (sector)
            {
                case RingSector.Forja: // C completo, vetas apagadas
                    return new SectorVisual(sector,
                        SectorVisualFamily.C, "V05/suelo-c",
                        "V05/pared-c", "V05/prop-crisol-c", 0.9f);
                case RingSector.Catacumbas: // B oscura
                    return new SectorVisual(sector,
                        SectorVisualFamily.B, "V05/suelo-b",
                        "V05/pared-b", "V05/nicho-b", 0.72f);
                case RingSector.Archivo: // A + suelo epitafio B
                    return new SectorVisual(sector,
                        SectorVisualFamily.A, "V05/suelo-epitafio-b",
                        "Polish/pared-a", "V05/nicho-b",
                        0.95f);
                case RingSector.JardinDeCeniza: // A
                    return new SectorVisual(sector,
                        SectorVisualFamily.A, "Polish/suelo-a",
                        "Polish/pared-a", "Polish/brasero", 0.92f);
                case RingSector.Taller: // A + props C
                    return new SectorVisual(sector,
                        SectorVisualFamily.A, "Polish/suelo-a",
                        "Polish/pared-a", "V05/prop-yunque-c", 0.95f);
                default: // CriptaBaja: C oscuro + nichos B
                    return new SectorVisual(sector,
                        SectorVisualFamily.C, "V05/suelo-c",
                        "V05/pared-c", "V05/nicho-b", 0.55f);
            }
        }

        private static readonly string[] ExpansionSlugs =
        {
            "acueducto", "bazar", "salina", "observatorio",
            "nevera", "teatro", "termas", "astillero",
            "colmenar", "mina",
        };

        private static readonly float[] ExpansionDarkness =
        {
            0.92f, 0.95f, 0.98f, 0.88f, 0.96f,
            0.9f, 0.94f, 0.95f, 0.96f, 0.9f,
        };

        /// <summary>Visual de piso de expansión: arte propio
        /// por tile (Expansion/&lt;slug&gt;-*), sin familia
        /// A/B/C ni recoloreado de otro piso.</summary>
        private static SectorVisual ExpansionVisual(
            RingSector sector)
        {
            int i = (int)sector -
                    (int)RingSector.AcueductoAhogado;
            string slug = ExpansionSlugs[i];
            string P(string piece) =>
                "Expansion/" + slug + "-" + piece;
            return new SectorVisual(sector,
                SectorVisualFamily.A, P("suelo"), P("pared"),
                P("prop-a"), ExpansionDarkness[i])
            {
                GateClosedOverride = P("puerta-cerrada"),
                GateOpenOverride = P("puerta-abierta"),
                ChestOverride = P("cofre-cerrado"),
                ChestOpenOverride = P("cofre-abierto"),
                AltarOverride = P("mecanismo"),
                BrazierOverride = P("luz-encendida"),
                BrazierOffOverride = P("luz-apagada"),
                CrackedOverride = P("muro-agrietado"),
                BrokenOverride = P("muro-roto"),
                PropBOverride = P("prop-b"),
                MarkerEntrada = P("marcador-entrada"),
                MarkerEleccion = P("marcador-eleccion"),
                MarkerEvento = P("marcador-evento"),
                MarkerElite = P("marcador-elite"),
                MarkerSello = P("marcador-sello"),
            };
        }

        public static List<MobDef> MobsForSector(RingSector sector)
        {
            var result = new List<MobDef>(2);
            foreach (MobDef mob in MobList)
                if (mob.Sector == sector)
                    result.Add(mob);
            return result;
        }

        /// <summary>Mob que spawnea para un patron del Core en una
        /// camara: prefiere el mob del sector con ese patron y
        /// alterna por ordinal para que los 2 del sector aparezcan
        /// (Cripta Baja tiene 2 perseguidores: alterna).</summary>
        public static MobDef MobForSpawn(RingSector sector,
            EnemyPattern pattern, int ordinal)
        {
            List<MobDef> sectorMobs = MobsForSector(sector);
            var matching = new List<MobDef>(2);
            foreach (MobDef mob in sectorMobs)
                if (mob.Pattern == pattern)
                    matching.Add(mob);
            List<MobDef> pool = matching.Count > 0
                ? matching : sectorMobs;
            int index = ((ordinal % pool.Count) + pool.Count) %
                        pool.Count;
            return pool[index];
        }

        public static MiniBossDef MiniBossForSector(
            RingSector sector)
        {
            foreach (MiniBossDef def in MiniBossList)
                if (def.Sector == sector)
                    return def;
            return null;
        }

        /// <summary>Rotación de ataques del mini-boss por fase
        /// (f2 cambia ataques). Mezcla melee y distancia en los
        /// 6: el movimiento/carga se resuelven con
        /// MobBehaviorRules, no con la variante que lo vistió.</summary>
        public static MobAttackKind[] MiniBossRotation(
            string id, bool phase2)
        {
            switch (id)
            {
                case "sierpe-nichos":
                    return phase2
                        ? new[] { MobAttackKind.Leap,
                            MobAttackKind.ZoneRain,
                            MobAttackKind.Fan,
                            MobAttackKind.LeapBurst }
                        : new[] { MobAttackKind.Leap,
                            MobAttackKind.ZoneRain,
                            MobAttackKind.Fan };
                case "capataz-cuatro-manos":
                    return phase2
                        ? new[] { MobAttackKind.SlamWave,
                            MobAttackKind.Spin,
                            MobAttackKind.AnchoredBurst,
                            MobAttackKind.Charge }
                        : new[] { MobAttackKind.SlamWave,
                            MobAttackKind.Spin,
                            MobAttackKind.Charge };
                case "carcelero-hundido":
                    return phase2
                        ? new[] { MobAttackKind.Fan,
                            MobAttackKind.Charge,
                            MobAttackKind.RootZone,
                            MobAttackKind.Fan }
                        : new[] { MobAttackKind.Charge,
                            MobAttackKind.Fan,
                            MobAttackKind.RootZone };
                case "escriba-sin-ojos":
                    return phase2
                        ? new[] { MobAttackKind.Fan,
                            MobAttackKind.ZoneRain,
                            MobAttackKind.SlowFan }
                        : new[] { MobAttackKind.Fan,
                            MobAttackKind.ZoneRain };
                case "madre-espinas":
                    return phase2
                        ? new[] { MobAttackKind.RootZone,
                            MobAttackKind.Summon,
                            MobAttackKind.LeapBurst }
                        : new[] { MobAttackKind.RootZone,
                            MobAttackKind.Summon };
                case "bestia-escoria":
                    return phase2
                        ? new[] { MobAttackKind.Charge,
                            MobAttackKind.Fan,
                            MobAttackKind.Charge }
                        : new[] { MobAttackKind.Charge,
                            MobAttackKind.Fan };
                default: // Expansión: mezcla melee/distancia
                    return phase2
                        ? new[] { MobAttackKind.Charge,
                            MobAttackKind.Fan,
                            MobAttackKind.ZoneRain,
                            MobAttackKind.Charge }
                        : new[] { MobAttackKind.Charge,
                            MobAttackKind.Fan,
                            MobAttackKind.ZoneRain };
            }
        }

        public static MiniBossDef MiniBossById(string id)
        {
            if (id == null)
                return null;
            foreach (MiniBossDef def in MiniBossList)
                if (def.Id == id)
                    return def;
            return null;
        }

        private static ReadOnlyCollection<MobDef> BuildMobs()
        {
            var list = new List<MobDef>
            {
                new MobDef("tenaza-escoria", "Tenaza de Escoria",
                    RingSector.Forja, EnemyPattern.Chaser,
                    MobAttackKind.Charge, RingSector.Archivo,
                    HybridTrait.ExtraNeedles, 0.65f, 1.35f, 0.9f,
                    1.15f),
                new MobDef("fuelle-andante", "Fuelle Andante",
                    RingSector.Forja, EnemyPattern.Fan,
                    MobAttackKind.Fan, RingSector.JardinDeCeniza,
                    HybridTrait.SporeCloud, 0.7f, 0.8f, 1f, 1f),
                new MobDef("sepulturero-costillas",
                    "Sepulturero de Costillas",
                    RingSector.Catacumbas, EnemyPattern.Shooter,
                    MobAttackKind.Summon, RingSector.Forja,
                    HybridTrait.ExplodingRaise, 0.8f, 1.1f, 0.85f,
                    1.1f),
                new MobDef("sabueso-costillas",
                    "Sabueso de Costillas",
                    RingSector.Catacumbas, EnemyPattern.Chaser,
                    MobAttackKind.Leap, RingSector.Taller,
                    HybridTrait.ScissorSpin, 0.6f, 0.85f, 1.25f,
                    0.95f),
                new MobDef("coro-agujas", "Coro de Agujas",
                    RingSector.Archivo, EnemyPattern.Shooter,
                    MobAttackKind.ZoneRain, RingSector.Catacumbas,
                    HybridTrait.BoneRaise, 0.7f, 0.9f, 0.9f, 1f),
                new MobDef("copista-aracnido", "Copista Aracnido",
                    RingSector.Archivo, EnemyPattern.Fan,
                    MobAttackKind.SlowFan, RingSector.Forja,
                    HybridTrait.FireInk, 0.65f, 1f, 0.95f, 1.05f),
                new MobDef("brinca-espinas", "Brinca-Espinas",
                    RingSector.JardinDeCeniza, EnemyPattern.Chaser,
                    MobAttackKind.LeapBurst, RingSector.Archivo,
                    HybridTrait.PaperNeedles, 0.65f, 0.9f, 1.1f,
                    1f),
                new MobDef("raiz-caminante", "Raiz Caminante",
                    RingSector.JardinDeCeniza, EnemyPattern.Fan,
                    MobAttackKind.RootZone, RingSector.Catacumbas,
                    HybridTrait.WeakHound, 0.8f, 1.3f, 0.7f, 1.15f),
                new MobDef("marioneta-engranaje",
                    "Marioneta de Engranaje",
                    RingSector.Taller, EnemyPattern.Chaser,
                    MobAttackKind.Spin, RingSector.JardinDeCeniza,
                    HybridTrait.SporeSpin, 0.6f, 1f, 1.05f, 1f),
                new MobDef("banco-andante", "Banco Andante",
                    RingSector.Taller, EnemyPattern.Shooter,
                    MobAttackKind.AnchoredBurst, RingSector.Archivo,
                    HybridTrait.NeedleDrawers, 0.7f, 1.4f, 0.75f,
                    1.15f),
                new MobDef("polilla-cripta", "Polilla de Cripta",
                    RingSector.CriptaBaja, EnemyPattern.Chaser,
                    MobAttackKind.Dive, RingSector.Forja,
                    HybridTrait.EmberTrail, 0.6f, 0.7f, 1.3f, 0.9f),
                new MobDef("lapida-andante", "Lapida Andante",
                    RingSector.CriptaBaja, EnemyPattern.Chaser,
                    MobAttackKind.SlamWave, RingSector.Taller,
                    HybridTrait.MothRelease, 0.75f, 1.6f, 0.65f,
                    1.2f),
                // Expansión v0.6.7: 2 mobs propios por piso.
                new MobDef("anguila-de-cadena", "Anguila de Cadena",
                    RingSector.AcueductoAhogado,
                    EnemyPattern.Chaser,
                    MobAttackKind.Charge,
                    RingSector.Archivo,
                    HybridTrait.ExtraNeedles, 0.65f, 0.9f,
                    1.2f, 0.95f,
                    "Expansion/acueducto-mob-a"),
                new MobDef("buzo-sin-aire", "Buzo sin Aire",
                    RingSector.AcueductoAhogado,
                    EnemyPattern.Shooter,
                    MobAttackKind.Fan,
                    RingSector.JardinDeCeniza,
                    HybridTrait.SporeCloud, 0.7f, 1.1f,
                    0.85f, 1.05f,
                    "Expansion/acueducto-mob-b"),
                new MobDef("manos-largas", "Manos Largas",
                    RingSector.BazarSepultado,
                    EnemyPattern.Chaser,
                    MobAttackKind.Leap,
                    RingSector.Taller,
                    HybridTrait.ScissorSpin, 0.6f, 0.85f,
                    1.25f, 0.95f,
                    "Expansion/bazar-mob-a"),
                new MobDef("pregonero-hueco", "Pregonero Hueco",
                    RingSector.BazarSepultado,
                    EnemyPattern.Fan,
                    MobAttackKind.Fan,
                    RingSector.Archivo,
                    HybridTrait.PaperNeedles, 0.7f, 0.9f,
                    1.0f, 1.0f,
                    "Expansion/bazar-mob-b"),
                new MobDef("perro-de-salmuera", "Perro de Salmuera",
                    RingSector.SalinaDeLagrimas,
                    EnemyPattern.Chaser,
                    MobAttackKind.Charge,
                    RingSector.Forja,
                    HybridTrait.EmberTrail, 0.6f, 0.85f,
                    1.3f, 0.9f,
                    "Expansion/salina-mob-a"),
                new MobDef("cosechador-de-sal", "Cosechador de Sal",
                    RingSector.SalinaDeLagrimas,
                    EnemyPattern.Shooter,
                    MobAttackKind.ZoneRain,
                    RingSector.Catacumbas,
                    HybridTrait.BoneRaise, 0.75f, 1.0f,
                    0.9f, 1.05f,
                    "Expansion/salina-mob-b"),
                new MobDef("cometa-encadenado", "Cometa Encadenado",
                    RingSector.ObservatorioHundido,
                    EnemyPattern.Chaser,
                    MobAttackKind.Charge,
                    RingSector.Archivo,
                    HybridTrait.ExtraNeedles, 0.65f, 0.9f,
                    1.2f, 0.95f,
                    "Expansion/observatorio-mob-a"),
                new MobDef("lente-andante", "Lente Andante",
                    RingSector.ObservatorioHundido,
                    EnemyPattern.Shooter,
                    MobAttackKind.SlowFan,
                    RingSector.Forja,
                    HybridTrait.FireInk, 0.7f, 1.0f,
                    0.85f, 1.05f,
                    "Expansion/observatorio-mob-b"),
                new MobDef("lobo-de-escarcha", "Lobo de Escarcha",
                    RingSector.NeveraDeLaCiudad,
                    EnemyPattern.Chaser,
                    MobAttackKind.Leap,
                    RingSector.Taller,
                    HybridTrait.ScissorSpin, 0.6f, 0.9f,
                    1.25f, 0.95f,
                    "Expansion/nevera-mob-a"),
                new MobDef("gancho-de-hielo", "Gancho de Hielo",
                    RingSector.NeveraDeLaCiudad,
                    EnemyPattern.Shooter,
                    MobAttackKind.Fan,
                    RingSector.Catacumbas,
                    HybridTrait.BoneRaise, 0.7f, 1.05f,
                    0.85f, 1.05f,
                    "Expansion/nevera-mob-b"),
                new MobDef("mascara-vacia", "Máscara Vacía",
                    RingSector.TeatroHundido,
                    EnemyPattern.Chaser,
                    MobAttackKind.Spin,
                    RingSector.JardinDeCeniza,
                    HybridTrait.SporeSpin, 0.6f, 0.9f,
                    1.15f, 0.95f,
                    "Expansion/teatro-mob-a"),
                new MobDef("tramoyista", "Tramoyista",
                    RingSector.TeatroHundido,
                    EnemyPattern.Fan,
                    MobAttackKind.ZoneRain,
                    RingSector.Archivo,
                    HybridTrait.NeedleDrawers, 0.75f, 1.0f,
                    0.9f, 1.05f,
                    "Expansion/teatro-mob-b"),
                new MobDef("cangrejo-de-caldera", "Cangrejo de Caldera",
                    RingSector.TermasDeVapor,
                    EnemyPattern.Chaser,
                    MobAttackKind.SlamWave,
                    RingSector.Forja,
                    HybridTrait.ExplodingRaise, 0.7f, 1.3f,
                    0.75f, 1.15f,
                    "Expansion/termas-mob-a"),
                new MobDef("sombra-de-vapor", "Sombra de Vapor",
                    RingSector.TermasDeVapor,
                    EnemyPattern.Fan,
                    MobAttackKind.SlowFan,
                    RingSector.JardinDeCeniza,
                    HybridTrait.SporeCloud, 0.7f, 0.85f,
                    1.1f, 0.95f,
                    "Expansion/termas-mob-b"),
                new MobDef("grumete-ahogado", "Grumete Ahogado",
                    RingSector.AstilleroSeco,
                    EnemyPattern.Chaser,
                    MobAttackKind.Charge,
                    RingSector.Catacumbas,
                    HybridTrait.WeakHound, 0.65f, 0.95f,
                    1.1f, 0.95f,
                    "Expansion/astillero-mob-a"),
                new MobDef("gaviota-de-hueso", "Gaviota de Hueso",
                    RingSector.AstilleroSeco,
                    EnemyPattern.Fan,
                    MobAttackKind.Fan,
                    RingSector.Archivo,
                    HybridTrait.PaperNeedles, 0.65f, 0.8f,
                    1.25f, 0.9f,
                    "Expansion/astillero-mob-b"),
                new MobDef("obrera-sin-alas", "Obrera sin Alas",
                    RingSector.ColmenarDeCera,
                    EnemyPattern.Chaser,
                    MobAttackKind.SlamWave,
                    RingSector.JardinDeCeniza,
                    HybridTrait.SporeSpin, 0.65f, 1.0f,
                    1.0f, 1.0f,
                    "Expansion/colmenar-mob-a"),
                new MobDef("zangano-de-humo", "Zángano de Humo",
                    RingSector.ColmenarDeCera,
                    EnemyPattern.Shooter,
                    MobAttackKind.ZoneRain,
                    RingSector.Forja,
                    HybridTrait.FireInk, 0.75f, 0.9f,
                    1.05f, 0.95f,
                    "Expansion/colmenar-mob-b"),
                new MobDef("topo-de-carbon", "Topo de Carbón",
                    RingSector.MinaDeCarbonVivo,
                    EnemyPattern.Chaser,
                    MobAttackKind.Charge,
                    RingSector.Taller,
                    HybridTrait.ScissorSpin, 0.65f, 1.0f,
                    1.15f, 0.95f,
                    "Expansion/mina-mob-a"),
                new MobDef("lampara-andante", "Lámpara Andante",
                    RingSector.MinaDeCarbonVivo,
                    EnemyPattern.Shooter,
                    MobAttackKind.Fan,
                    RingSector.Forja,
                    HybridTrait.EmberTrail, 0.7f, 0.95f,
                    0.9f, 1.0f,
                    "Expansion/mina-mob-b"),
            };
            return list.AsReadOnly();
        }

        private static ReadOnlyCollection<MiniBossDef>
            BuildMiniBosses()
        {
            var list = new List<MiniBossDef>
            {
                // Existentes (se quedan tal cual).
                new MiniBossDef("bestia-escoria",
                    "Bestia de Escoria", RingSector.Forja, false,
                    "Polish/bestia-escoria",
                    "Polish/bestia-escoria-fase2",
                    new[] { "carga", "brasas" },
                    new[] { "carga-doble", "brasas", "zona-caliente" },
                    false, false, true, 0, 1.35f, 380f),
                new MiniBossDef("escriba-sin-ojos",
                    "Escriba Sin Ojos", RingSector.Archivo, false,
                    "Polish/escriba-sin-ojos",
                    "Polish/escriba-sin-ojos-fase2",
                    new[] { "abanico", "zonas" },
                    new[] { "abanico-cruzado", "zonas", "lluvia" },
                    false, false, true, 0, 1.45f, 408f),
                new MiniBossDef("madre-espinas",
                    "Madre de Espinas", RingSector.JardinDeCeniza,
                    false, "Polish/madre-espinas",
                    "Polish/madre-espinas-fase2",
                    new[] { "latigos", "invocacion" },
                    new[] { "latigos", "invocacion", "esporas" },
                    false, false, false, 0, 1.45f, 422f),
                // Nuevos v0.5: alma + atajo/cofre, sin sello.
                new MiniBossDef("sierpe-nichos",
                    "Sierpe de los Nichos", RingSector.Catacumbas,
                    true, "V05/miniboss-sierpe-f1",
                    "V05/miniboss-sierpe-f2",
                    new[] { "mordida-arco", "cerco",
                            "escupitajo-huesos" },
                    new[] { "mordida-doble", "cerco-doble",
                            "rastro-fuego-verde" },
                    true, true, false, 40, 1.45f, 394f),
                new MiniBossDef("capataz-cuatro-manos",
                    "Capataz de Cuatro Manos", RingSector.Taller,
                    true, "V05/miniboss-capataz-f1",
                    "V05/miniboss-capataz-f2",
                    new[] { "martillo", "sierra", "tenazas",
                            "barrena" },
                    new[] { "combo-herramientas", "torbellino",
                            "abanico-clavos" },
                    true, true, false, 40, 1.45f, 436f),
                new MiniBossDef("carcelero-hundido",
                    "Carcelero Hundido", RingSector.CriptaBaja,
                    true, "V05/miniboss-carcelero-f1",
                    "V05/miniboss-carcelero-f2",
                    new[] { "gancho", "espiral-almas",
                            "tiron-jaula" },
                    new[] { "orbitas-dobles", "ganchos-cruzados",
                            "pulso-atrae-empuja" },
                    true, true, false, 50, 1.4f, 560f),
                // Expansión v0.6.7: mini-boss doble fase por
                // piso, en la sala Sello; sin alma de oficio
                // nueva (rotan almas menores) ni sello de
                // historia: dan atajo/cofre y 40 Rat Coin.
                new MiniBossDef("compuerta-viviente",
                    "Compuerta Viviente", RingSector.AcueductoAhogado, true,
                    "Expansion/acueducto-boss-f1",
                    "Expansion/acueducto-boss-f2",
                    new[] { "chorro-presion", "gancho-cadena", "inundacion" },
                    new[] { "golpe-hoja", "inundacion-total", "torrente-doble" },
                    false, true, false, 40, 1.5f, 450f),
                new MiniBossDef("tasador",
                    "Tasador", RingSector.BazarSepultado, true,
                    "Expansion/bazar-boss-f1",
                    "Expansion/bazar-boss-f2",
                    new[] { "contrapeso", "deuda-monedas", "pesada" },
                    new[] { "embargo", "lluvia-cambio", "platillos-giro" },
                    false, true, false, 40, 1.45f, 464f),
                new MiniBossDef("viuda",
                    "Viuda de Sal", RingSector.SalinaDeLagrimas, true,
                    "Expansion/salina-boss-f1",
                    "Expansion/salina-boss-f2",
                    new[] { "dedo-cristal", "espejos", "llanto-cruz" },
                    new[] { "corona-orbital", "llanto-doble", "oleada" },
                    false, true, false, 40, 1.45f, 478f),
                new MiniBossDef("vigia-de-cristal",
                    "Vigía de Cristal", RingSector.ObservatorioHundido, true,
                    "Expansion/observatorio-boss-f1",
                    "Expansion/observatorio-boss-f2",
                    new[] { "anillo-onda", "constelacion", "rayo" },
                    new[] { "anillo-doble", "constelacion", "rayo-cruzado" },
                    false, true, false, 40, 1.5f, 492f),
                new MiniBossDef("carnicero",
                    "Carnicero de la Nevera", RingSector.NeveraDeLaCiudad, true,
                    "Expansion/nevera-boss-f1",
                    "Expansion/nevera-boss-f2",
                    new[] { "hachazo", "cadena-arrastre", "carambanos" },
                    new[] { "hachazo-doble", "cruce-x", "carambanos" },
                    false, true, false, 40, 1.45f, 506f),
                new MiniBossDef("apuntador",
                    "Apuntador Hundido", RingSector.TeatroHundido, true,
                    "Expansion/teatro-boss-f1",
                    "Expansion/teatro-boss-f2",
                    new[] { "pagina", "pagina-fuego", "abanico" },
                    new[] { "lluvia-paginas", "pagina-fuego", "gancho-cuerda" },
                    false, true, false, 40, 1.45f, 520f),
                new MiniBossDef("matrona-de-vapor",
                    "Matrona de Vapor", RingSector.TermasDeVapor, true,
                    "Expansion/termas-boss-f1",
                    "Expansion/termas-boss-f2",
                    new[] { "anillo-presion", "chorro", "charco" },
                    new[] { "doble-chorro", "anillo-presion", "nube" },
                    false, true, false, 40, 1.5f, 534f),
                new MiniBossDef("capitan",
                    "Capitán del Astillero Seco", RingSector.AstilleroSeco, true,
                    "Expansion/astillero-boss-f1",
                    "Expansion/astillero-boss-f2",
                    new[] { "anclazo", "arpon", "red" },
                    new[] { "embestida", "anclazo", "astillas" },
                    false, true, false, 40, 1.45f, 548f),
                new MiniBossDef("reina",
                    "Reina de Cera", RingSector.ColmenarDeCera, true,
                    "Expansion/colmenar-boss-f1",
                    "Expansion/colmenar-boss-f2",
                    new[] { "anillo-cera", "pulso-nucleo", "picado" },
                    new[] { "lluvia-miel", "pulso-nucleo", "anillo-cera" },
                    false, true, false, 40, 1.5f, 562f),
                new MiniBossDef("veta-madre",
                    "Veta Madre", RingSector.MinaDeCarbonVivo, true,
                    "Expansion/mina-boss-f1",
                    "Expansion/mina-boss-f2",
                    new[] { "grieta", "desprendimiento", "charco-grisu" },
                    new[] { "grieta-doble", "desprendimiento", "pulso-brasa" },
                    false, true, false, 40, 1.55f, 576f),
            };
            return list.AsReadOnly();
        }
    }
}
