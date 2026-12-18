using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Etiquetas de alma (máx. 2 por arma). Orden estable:
    /// es contrato de guardado/UI, no reordenar.</summary>
    [Flags]
    public enum SoulTag
    {
        None = 0,
        Brasa = 1 << 0,
        Hueso = 1 << 1,
        Aguja = 1 << 2,
        Campana = 1 << 3,
        Sombra = 1 << 4,
        Raiz = 1 << 5,
    }

    public enum WeaponMode
    {
        Rapid, Spread, Burst, Charged, Bounce, Melee, Lobbed, Beam,
    }

    /// <summary>Rareza = regla que cambia, no solo +daño.</summary>
    public enum WeaponRarity { Comun, Rara, Epica, Reliquia }

    public enum OfferCategory
    {
        Sinergia, Pivote, Supervivencia, Economia, Maldicion,
    }

    public enum LootSource { CofreNormal, CofreCustodiado, Elite, Tienda }

    /// <summary>Definición pura de arma/reliquia (fichas aprobadas
    /// 2026-12-14). Data la espeja en WeaponData; Gameplay ejecuta
    /// el modo y los efectos raro/épico por id.</summary>
    /// <summary>Datos exóticos v0.6.6: familia, elemento
    /// (estado sin resonancia), patrón y proyectil propio.</summary>
    public sealed class ExoticInfo
    {
        public string Family { get; }
        public ElementKind Element { get; }
        public ExoticPattern Pattern { get; }
        public float SpreadDeg { get; }
        public float ProjectileSpeed { get; }
        public float ProjectileRadius { get; }
        public ExoticInfo(string family, ElementKind element,
            ExoticPattern pattern, float spreadDeg,
            float projectileSpeed, float projectileRadius)
        {
            Family = family; Element = element;
            Pattern = pattern; SpreadDeg = spreadDeg;
            ProjectileSpeed = projectileSpeed;
            ProjectileRadius = projectileRadius;
        }
    }

    public sealed class WeaponDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public WeaponMode Mode { get; }
        public SoulTag Tags { get; }
        public float Damage { get; }
        /// <summary>Segundos entre disparos (Beam: tick).</summary>
        public float Interval { get; }
        public float EnergyCost { get; }
        public int Pellets { get; }
        public float Range { get; }
        public FloorStyle SectorBias { get; }
        public bool IsRelic { get; }
        /// <summary>Mini-boss dueño si es reliquia; si no, null.</summary>
        public string MiniBossId { get; }
        public ExoticInfo Exotic { get; }
        public bool IsExotic => Exotic != null;
        public string RareEffectKey { get; }
        public string EpicEffectKey { get; }

        internal WeaponDef(string id, string name, WeaponMode mode,
            SoulTag tags, float damage, float interval, float energy,
            int pellets, float range, FloorStyle sector,
            bool isRelic = false, string miniBossId = null,
            ExoticInfo exotic = null)
        {
            Exotic = exotic;
            Id = id; DisplayName = name; Mode = mode; Tags = tags;
            Damage = damage; Interval = interval;
            EnergyCost = energy; Pellets = pellets; Range = range;
            SectorBias = sector; IsRelic = isRelic;
            MiniBossId = miniBossId;
            RareEffectKey = "ui.weapon." + id + ".rare";
            EpicEffectKey = "ui.weapon." + id + ".epic";
        }

        public string NameKey => "ui.weapon." + Id + ".name";
        public string DescKey => "ui.weapon." + Id + ".desc";
        /// <summary>Sprite aprobado armas-v2 (sin v1).</summary>
        public string SpriteName => IsExotic
                ? "Armas30/" + Id + "-icono" : "V06/" + Id;
        public int TagCount => WeaponCatalog.TagCount(Tags);
    }

    /// <summary>Instancia en hueco: id + rareza. Dos instancias del
    /// mismo id con distinta rareza son distintas.</summary>
    public struct WeaponInstance : IEquatable<WeaponInstance>
    {
        public string WeaponId;
        public WeaponRarity Rarity;
        /// <summary>Tier de efecto tras repetir efecto en la
        /// forja (40): rara↔épica sin cambiar la rareza.
        /// Comun = efecto de la propia rareza.</summary>
        public WeaponRarity EffectTier;
        public WeaponInstance(string id, WeaponRarity rarity,
            WeaponRarity effectTier = WeaponRarity.Comun)
        {
            WeaponId = id; Rarity = rarity;
            EffectTier = effectTier;
        }
        public bool IsEmpty => string.IsNullOrEmpty(WeaponId);
        public static WeaponInstance Empty =>
            new WeaponInstance(null, WeaponRarity.Comun);
        /// <summary>Rareza que manda en el efecto raro/épico.</summary>
        public WeaponRarity EffectiveRarity =>
            Def != null && Def.IsRelic ? WeaponRarity.Reliquia
            : EffectTier == WeaponRarity.Comun ? Rarity
            : EffectTier;
        public WeaponDef Def => WeaponCatalog.Find(WeaponId);
        public bool Equals(WeaponInstance other) =>
            WeaponId == other.WeaponId && Rarity == other.Rarity &&
            EffectTier == other.EffectTier;
        public override bool Equals(object obj) =>
            obj is WeaponInstance other && Equals(other);
        public override int GetHashCode() =>
            (WeaponId != null ? WeaponId.GetHashCode() : 0) * 31 +
            (int)Rarity;
        public override string ToString() =>
            WeaponId + ":" + Rarity;
    }

    public static class WeaponCatalog
    {
        private static readonly ReadOnlyCollection<WeaponDef> Weapons =
            new List<WeaponDef>
            {
                new WeaponDef("pistola-chispa", "Pistola de chispa",
                    WeaponMode.Rapid, SoulTag.Brasa, 8f, 0.25f, 3f, 1,
                    7f, FloorStyle.Forja),
                new WeaponDef("aguja-sastre", "Aguja de sastre",
                    WeaponMode.Rapid, SoulTag.Aguja | SoulTag.Sombra,
                    5f, 1f / 6f, 2f, 1, 4.2f, FloorStyle.Archivo),
                new WeaponDef("trabuco-metralla", "Trabuco de metralla",
                    WeaponMode.Spread, SoulTag.Hueso, 6f, 1f / 0.9f,
                    12f, 6, 3.4f, FloorStyle.Catacumbas),
                new WeaponDef("bocacha-ceniza", "Bocacha de ceniza",
                    WeaponMode.Spread, SoulTag.Campana, 5f, 1f / 1.3f,
                    10f, 4, 3.8f, FloorStyle.Taller),
                new WeaponDef("carabina-tres-ecos",
                    "Carabina de tres ecos", WeaponMode.Burst,
                    SoulTag.Aguja, 9f, 0.9f, 12f, 3, 9f,
                    FloorStyle.Archivo),
                new WeaponDef("arco-cuerda-negra",
                    "Arco de cuerda negra", WeaponMode.Charged,
                    SoulTag.Sombra, 14f, 0.45f, 4f, 1, 9f,
                    FloorStyle.JardinDeCeniza),
                new WeaponDef("varita-brasas", "Varita de brasas",
                    WeaponMode.Bounce, SoulTag.Brasa, 11f, 1f / 2.2f,
                    8f, 1, 7f, FloorStyle.Forja),
                new WeaponDef("hoja-ceniza", "Hoja de ceniza",
                    WeaponMode.Melee, SoulTag.Sombra, 18f, 0.5f, 0f, 1,
                    1.7f, FloorStyle.CriptaBaja),
                new WeaponDef("pala-sepulturero",
                    "Pala de sepulturero", WeaponMode.Melee,
                    SoulTag.Hueso | SoulTag.Campana, 24f, 1f / 1.1f,
                    0f, 1, 1.9f, FloorStyle.Catacumbas),
                new WeaponDef("mortero-bolsillo",
                    "Mortero de bolsillo", WeaponMode.Lobbed,
                    SoulTag.Brasa, 34f, 1f / 0.6f, 25f, 1, 7f,
                    FloorStyle.Taller),
                new WeaponDef("crisol-portatil", "Crisol portátil",
                    WeaponMode.Lobbed, SoulTag.Brasa | SoulTag.Raiz,
                    18f, 1.25f, 20f, 1, 6f, FloorStyle.Forja),
                new WeaponDef("hilo-tormenta", "Hilo de tormenta",
                    WeaponMode.Beam, SoulTag.Aguja, 5f, 0.125f,
                    18f / 8f, 1, 6.5f, FloorStyle.Archivo),
            }.AsReadOnly();

        private static readonly ReadOnlyCollection<WeaponDef> Relics =
            new List<WeaponDef>
            {
                new WeaponDef("reliquia-fuelle-escoria",
                    "Fuelle de escoria", WeaponMode.Spread,
                    SoulTag.Brasa | SoulTag.Hueso, 5f, 1f / 0.9f, 14f,
                    5, 3.6f, FloorStyle.Forja, true, "bestia-escoria"),
                new WeaponDef("reliquia-pluma-agujas",
                    "Pluma de agujas", WeaponMode.Burst, SoulTag.Aguja,
                    7f, 1f, 10f, 3, 9f, FloorStyle.Archivo, true,
                    "escriba-sin-ojos"),
                new WeaponDef("reliquia-semilla-madre",
                    "Semilla madre", WeaponMode.Beam, SoulTag.Raiz,
                    1.75f, 0.125f, 12f / 8f, 1, 5.5f,
                    FloorStyle.JardinDeCeniza, true, "madre-espinas"),
                new WeaponDef("reliquia-llave-almas",
                    "Llave de almas", WeaponMode.Melee,
                    SoulTag.Sombra | SoulTag.Hueso, 22f, 1f / 1.6f, 0f,
                    1, 1.8f, FloorStyle.CriptaBaja, true,
                    "carcelero-hundido"),
            }.AsReadOnly();

        public static IReadOnlyList<WeaponDef> All => Weapons;
        /// <summary>30 exóticas v0.6.6 (pool aparte: no
        /// diluyen el cofre normal de las 12 v0.6).</summary>
        public static IReadOnlyList<WeaponDef> AllExotic =>
            ExoticWeapons.All;
        public static IReadOnlyList<WeaponDef> AllRelics => Relics;

        public static WeaponDef Find(string id)
        {
            if (id == null) return null;
            id = CanonicalId(id);
            foreach (WeaponDef def in Weapons)
                if (def.Id == id) return def;
            foreach (WeaponDef def in Relics)
                if (def.Id == id) return def;
            return ExoticWeapons.Find(id);
        }

        /// <summary>Alias heredados solo para leer guardados.</summary>
        public static string CanonicalId(string id)
        {
            switch (id)
            {
                case "rapid": return "pistola-chispa";
                case "shotgun": return "trabuco-metralla";
                case "melee": return "hoja-ceniza";
                default: return id;
            }
        }

        public static int TagCount(SoulTag tags)
        {
            int count = 0;
            foreach (SoulTag tag in AllTags)
                if ((tags & tag) != 0) count++;
            return count;
        }

        public static readonly SoulTag[] AllTags =
        {
            SoulTag.Brasa, SoulTag.Hueso, SoulTag.Aguja,
            SoulTag.Campana, SoulTag.Sombra, SoulTag.Raiz,
        };

        public static string TagKey(SoulTag tag) =>
            "ui.tag." + tag.ToString().ToLowerInvariant();

        public static string TagEffectSprite(SoulTag tag) =>
            "V06/efecto-" + tag.ToString().ToLowerInvariant();

        public static string RarityFrameSprite(WeaponRarity rarity)
        {
            switch (rarity)
            {
                case WeaponRarity.Rara: return "V06/marco-rara";
                case WeaponRarity.Epica: return "V06/marco-epica";
                case WeaponRarity.Reliquia:
                    return "V06/marco-reliquia";
                default: return "V06/marco-comun";
            }
        }

        /// <summary>Par inicial por cuerpo (común, sin rareza).</summary>
        public static string[] StartingPair(string bodyId)
        {
            return bodyId == "mara"
                ? new[] { "pistola-chispa", "varita-brasas" }
                : new[] { "aguja-sastre", "hoja-ceniza" };
        }

        /// <summary>Etiqueta de sesgo de botín por piso.</summary>
        public static SoulTag SectorTag(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja: return SoulTag.Brasa;
                case FloorStyle.Catacumbas: return SoulTag.Hueso;
                case FloorStyle.Archivo: return SoulTag.Aguja;
                case FloorStyle.JardinDeCeniza: return SoulTag.Raiz;
                case FloorStyle.Taller: return SoulTag.Campana;
                default: return SoulTag.Sombra;
            }
        }

        // Economía escala B (spec §4).
        public static int PriceFor(WeaponRarity rarity)
        {
            switch (rarity)
            {
                case WeaponRarity.Rara: return 150;
                case WeaponRarity.Epica: return 175;
                case WeaponRarity.Reliquia: return 0; // nunca tienda
                default: return 110;
            }
        }

        public static int ScrapValue(WeaponRarity rarity)
        {
            switch (rarity)
            {
                case WeaponRarity.Rara: return 40;
                case WeaponRarity.Epica: return 60;
                case WeaponRarity.Reliquia: return 60;
                default: return 25;
            }
        }

        public const int ForgeUpgradePrice = 90;
        public const int ForgeRerollPrice = 40;
        public const int RelicCoinAlternative = 75;
        public const int OfferRerollPrice = 40;

        /// <summary>Forja: sube rareza (reliquia no se forja).</summary>
        public static bool TryForge(WeaponInstance instance,
            out WeaponInstance forged)
        {
            forged = instance;
            if (instance.Def == null || instance.Def.IsRelic ||
                instance.Rarity >= WeaponRarity.Epica)
                return false;
            forged = new WeaponInstance(instance.WeaponId,
                instance.Rarity + 1);
            return true;
        }

        /// <summary>Forja repetir efecto (40): alterna el
        /// efecto entre tier raro y épico sin cambiar la
        /// rareza ni el marco. Común/reliquia no tienen
        /// efecto que repetir.</summary>
        public static bool TryForgeReroll(
            WeaponInstance instance,
            out WeaponInstance rerolled)
        {
            rerolled = instance;
            if (instance.Def == null || instance.Def.IsRelic ||
                instance.Rarity < WeaponRarity.Rara)
                return false;
            WeaponRarity next =
                instance.EffectiveRarity >= WeaponRarity.Epica
                    ? WeaponRarity.Rara : WeaponRarity.Epica;
            rerolled = new WeaponInstance(instance.WeaponId,
                instance.Rarity, next);
            return true;
        }
    }

    /// <summary>Resonancia: fuentes por etiqueta = 2 armas
    /// equipadas + mejoras aplicadas. 2 = menor, 3+ = mayor.</summary>
    public static class Resonance
    {
        public static Dictionary<SoulTag, int> Sources(
            IEnumerable<WeaponInstance> equipped,
            IEnumerable<string> upgradeIds)
        {
            var sources = new Dictionary<SoulTag, int>();
            foreach (SoulTag tag in WeaponCatalog.AllTags)
                sources[tag] = 0;
            if (equipped != null)
                foreach (WeaponInstance inst in equipped)
                {
                    WeaponDef def = inst.Def;
                    if (def == null) continue;
                    foreach (SoulTag tag in WeaponCatalog.AllTags)
                        if ((def.Tags & tag) != 0) sources[tag]++;
                }
            if (upgradeIds != null)
                foreach (string id in upgradeIds)
                {
                    UpgradeDef def = UpgradePool.Find(id);
                    if (def == null) continue;
                    foreach (SoulTag tag in WeaponCatalog.AllTags)
                        if ((def.Tags & tag) != 0) sources[tag]++;
                }
            return sources;
        }

        /// <summary>0 sin resonancia, 1 menor, 2 mayor.</summary>
        public static int Level(int sources) =>
            sources >= 3 ? 2 : sources == 2 ? 1 : 0;

        public static int LevelFor(SoulTag tag,
            IEnumerable<WeaponInstance> equipped,
            IEnumerable<string> upgradeIds) =>
            Level(Sources(equipped, upgradeIds)[tag]);

        // Efectos exactos de la tabla de fichas.
        public static float BurnDuration(int level) =>
            level >= 1 ? 3f : 2f;
        public static float FractureBonus(int level) =>
            level >= 1 ? 0.25f : 0.15f;
        public static float MarkDuration(int level) =>
            level >= 1 ? 6f : 4f;
        public static float PushMultiplier(int level) =>
            level >= 1 ? 1.5f : 1f;
        public static float PostDodgeBonus(int level) =>
            level >= 1 ? 0.50f : 0.30f;
        public static float SlowFraction(int level) =>
            level >= 1 ? 0.40f : 0.25f;
    }

    /// <summary>Cambio de oficio: primer disparo tras cambiar con
    /// etiquetas distintas +25%, enfriamiento interno 2 s.</summary>
    public sealed class SwapBonus
    {
        public const float BonusMultiplier = 1.25f;
        public const float InternalCooldown = 2f;
        private float _cooldown;
        private bool _armed;

        public bool Armed => _armed;

        public void OnSwap(SoulTag from, SoulTag to)
        {
            _armed = _cooldown <= 0f && from != to &&
                     (from & to) == 0;
        }

        public float ConsumeMultiplier()
        {
            if (!_armed) return 1f;
            _armed = false;
            _cooldown = InternalCooldown;
            return BonusMultiplier;
        }

        public void Tick(float dt)
        {
            if (_cooldown > 0f) _cooldown -= dt;
        }
    }

    public enum StatusKind
    {
        Quemadura, Fractura, Marca, Ralentizacion, Aturdimiento,
        Enraizado, Toxina, Sobrecarga, Frio, Salitre, Tension,
    }

    /// <summary>Estados puros: refrescan, no apilan magnitud
    /// (ralentización se queda la mayor).</summary>
    public sealed class StatusSet
    {
        private readonly Dictionary<StatusKind, float> _remaining =
            new Dictionary<StatusKind, float>();
        private readonly Dictionary<StatusKind, float> _magnitude =
            new Dictionary<StatusKind, float>();
        private float _slowedFor;
        private readonly Dictionary<StatusKind, int> _stacks =
            new Dictionary<StatusKind, int>();
        private float _pendingBurst;
        public int Stacks(StatusKind kind)
        {
            int v; return _stacks.TryGetValue(kind, out v) ? v : 0;
        }

        public bool IsEliteOrBoss { get; set; }
        /// <summary>Marca de pluma: +50% del otro hueco.</summary>
        public bool PlumaMarked { get; private set; }
        public float PlumaRemaining { get; private set; }
        /// <summary>Hueco que marcó la pluma (-1 sin marca):
        /// el +50% solo entra desde el OTRO hueco real.</summary>
        public int PlumaSourceSlot { get; private set; } = -1;

        public bool Has(StatusKind kind) =>
            Remaining(kind) > 0f;

        public float Remaining(StatusKind kind)
        {
            float value;
            return _remaining.TryGetValue(kind, out value)
                ? value : 0f;
        }

        public float Magnitude(StatusKind kind)
        {
            float value;
            return _magnitude.TryGetValue(kind, out value)
                ? value : 0f;
        }

        public void Apply(StatusKind kind, float duration,
            float magnitude)
        {
            if (duration <= 0f) return;
            // Élites/mini-bosses resisten aturdimiento: mitad.
            if (kind == StatusKind.Aturdimiento && IsEliteOrBoss)
                duration *= 0.5f;
            _remaining[kind] = Math.Max(Remaining(kind), duration);
            _magnitude[kind] = kind == StatusKind.Ralentizacion
                ? Math.Max(Magnitude(kind), magnitude)
                : magnitude;
        }

        public void ApplyTag(SoulTag tag, int resonanceLevel,
            ref SplitMix64 rng) =>
            ApplyTag(tag, _ => resonanceLevel, ref rng);

        /// <summary>Resonancia por etiqueta: cada etiqueta
        /// usa SU nivel (la segunda etiqueta de un arma
        /// cuenta como fuente y como efecto).</summary>
        public void ApplyTag(SoulTag tag,
            Func<SoulTag, int> resonanceLevelFor,
            ref SplitMix64 rng)
        {
            int Level(SoulTag t) => resonanceLevelFor != null
                ? resonanceLevelFor(t) : 0;
            if ((tag & SoulTag.Brasa) != 0)
                Apply(StatusKind.Quemadura,
                    Resonance.BurnDuration(Level(SoulTag.Brasa)),
                    2f);
            if ((tag & SoulTag.Hueso) != 0)
                Apply(StatusKind.Fractura, 3f,
                    Resonance.FractureBonus(Level(SoulTag.Hueso)));
            if ((tag & SoulTag.Aguja) != 0)
                Apply(StatusKind.Marca,
                    Resonance.MarkDuration(Level(SoulTag.Aguja)),
                    0.20f);
            if ((tag & SoulTag.Campana) != 0 &&
                rng.NextFloat01() < 0.20f)
                Apply(StatusKind.Aturdimiento, 0.4f, 1f);
            if ((tag & SoulTag.Raiz) != 0)
                Apply(StatusKind.Ralentizacion, 1.5f,
                    Resonance.SlowFraction(Level(SoulTag.Raiz)) *
                    (IsEliteOrBoss ? 0.5f : 1f));
            // Sombra no es estado sobre el enemigo: es bonus del
            // jugador tras esquivar (Resonance.PostDodgeBonus).
        }

        /// <summary>Reducción de élite/jefe (20%): Hueso mayor
        /// con fractura activa la elimina (ficha).</summary>
        public float DamageReductionMultiplier(
            int huesoResonanceLevel)
        {
            if (!IsEliteOrBoss) return 1f;
            if (huesoResonanceLevel >= 2 &&
                Has(StatusKind.Fractura))
                return 1f;
            return 0.8f;
        }

        /// <summary>Estado elemental exótico según spec
        /// (sin resonancia propia). Devuelve true si este
        /// impacto detonó Sobrecarga/Tensión, para que
        /// Gameplay aplique el área/empuje a vecinos.
        /// Toxina: DoT 2/s 3 s, tope 5 pilas. Frío: 15%/pila
        /// 2 s, a la 3.ª congela 0,8 s (élite 0,3). Sobrecarga:
        /// x3 (3 s) estalla 8 + aturde 0,3 s. Tensión: a 5
        /// salta 12 + empuje (Gameplay). Salitre: +20% solo a
        /// refractados/detonaciones. Eco marca.</summary>
        public bool ApplyElement(ElementKind element)
        {
            switch (element)
            {
                case ElementKind.Toxina:
                    _stacks[StatusKind.Toxina] = Math.Min(5,
                        Stacks(StatusKind.Toxina) + 1);
                    Apply(StatusKind.Toxina, 3f, 2f);
                    break;
                case ElementKind.Frio:
                    int frio = Stacks(StatusKind.Frio) + 1;
                    if (frio >= 3)
                    {
                        _stacks[StatusKind.Frio] = 0;
                        _remaining[StatusKind.Frio] = 0f;
                        Apply(StatusKind.Enraizado,
                            IsEliteOrBoss ? 0.3f : 0.8f, 1f);
                    }
                    else
                    {
                        _stacks[StatusKind.Frio] = frio;
                        Apply(StatusKind.Frio, 2f, 0.15f);
                    }
                    break;
                case ElementKind.Sobrecarga:
                    int sob = Stacks(StatusKind.Sobrecarga) + 1;
                    if (sob >= 3)
                    {
                        DetonateSobrecarga();
                        return true;
                    }
                    _stacks[StatusKind.Sobrecarga] = sob;
                    Apply(StatusKind.Sobrecarga, 3f, 1f);
                    break;
                case ElementKind.Tension:
                    int ten = Stacks(StatusKind.Tension) + 1;
                    if (ten >= 5)
                    {
                        _stacks[StatusKind.Tension] = 0;
                        _remaining[StatusKind.Tension] = 0f;
                        _pendingBurst += 12f;
                        return true;
                    }
                    _stacks[StatusKind.Tension] = ten;
                    Apply(StatusKind.Tension, 3f, 1f);
                    break;
                case ElementKind.Salitre:
                    Apply(StatusKind.Salitre, 3f, 0.20f);
                    break;
                case ElementKind.Eco:
                    Apply(StatusKind.Marca, 4f, 0.20f);
                    break;
            }
            return false;
        }

        /// <summary>Detona la Sobrecarga acumulada (Mano
        /// épica al soltar, Anguila épica): 8 al dueño vía
        /// Tick + aturdimiento 0,3 s. Devuelve pilas
        /// consumidas (0 si no había).</summary>
        public int DetonateSobrecarga()
        {
            int stacks = Stacks(StatusKind.Sobrecarga);
            if (stacks <= 0) return 0;
            _stacks[StatusKind.Sobrecarga] = 0;
            _remaining[StatusKind.Sobrecarga] = 0f;
            _pendingBurst += 8f;
            Apply(StatusKind.Aturdimiento, 0.3f, 1f);
            return stacks;
        }

        /// <summary>Consume las pilas de un estado y
        /// devuelve cuántas había (detonación Toxina
        /// épica de la Serpiente).</summary>
        public int ConsumeStacks(StatusKind kind)
        {
            int stacks = Stacks(kind);
            _stacks[kind] = 0;
            _remaining[kind] = 0f;
            return stacks;
        }

        /// <summary>Salitre: +20% solo si el daño es un
        /// rayo refractado o una detonación de cristal
        /// (spec sal-cristal), nunca a todo el daño.</summary>
        public float SalitreMultiplier(
            bool refractOrDetonation) =>
            refractOrDetonation && Has(StatusKind.Salitre)
                ? 1.20f : 1f;

        public void ApplyPlumaMark(float duration,
            int sourceSlot = -1)
        {
            PlumaMarked = true;
            PlumaSourceSlot = sourceSlot;
            PlumaRemaining = Math.Max(PlumaRemaining, duration);
            Apply(StatusKind.Marca, duration, 0.20f);
        }

        /// <summary>Multiplicador de daño entrante: fractura y
        /// marca de pluma (solo si viene del otro hueco).</summary>
        public float IncomingMultiplier(bool fromOtherSlot)
        {
            float mul = 1f;
            if (Has(StatusKind.Fractura))
                mul *= 1f + Magnitude(StatusKind.Fractura);
            if (PlumaMarked && fromOtherSlot)
                mul *= 1.5f;
            return mul;
        }

        /// <summary>Multiplicador por hueco real de origen:
        /// pluma +50% solo si el golpe viene del otro hueco
        /// (sourceSlot -1 = zona/fuente sin hueco, sin bonus).</summary>
        public float IncomingMultiplierFromSlot(int sourceSlot)
        {
            bool other = PlumaMarked && sourceSlot >= 0 &&
                PlumaSourceSlot >= 0 &&
                sourceSlot != PlumaSourceSlot;
            return IncomingMultiplier(other);
        }

        /// <summary>Crítico: base 5% ×1,5; marca +20% prob.</summary>
        public float CritChance =>
            0.05f + (Has(StatusKind.Marca) ? 0.20f : 0f);

        public bool RollCrit(ref SplitMix64 rng) =>
            rng.NextFloat01() < CritChance;

        public const float CritMultiplier = 1.5f;

        public float SpeedMultiplier =>
            Has(StatusKind.Enraizado) ? 0f
            : (Has(StatusKind.Ralentizacion)
                ? 1f - Magnitude(StatusKind.Ralentizacion)
                : 1f) * (Has(StatusKind.Frio)
                    ? 1f - 0.15f * Math.Max(1,
                        Stacks(StatusKind.Frio))
                    : 1f);

        public bool Stunned => Has(StatusKind.Aturdimiento);

        /// <summary>Avanza estados; devuelve daño de quemadura
        /// del intervalo (2 dmg/s). Raíz mayor: ralentizado 3 s
        /// seguidos → enraizado 1 s.</summary>
        public float Tick(float dt, int raizResonanceLevel)
        {
            float burnDamage = 0f;
            var keys = new List<StatusKind>(_remaining.Keys);
            foreach (StatusKind kind in keys)
            {
                float left = _remaining[kind] - dt;
                if (kind == StatusKind.Quemadura && left > -dt)
                    burnDamage += Magnitude(kind) *
                        Math.Min(dt, _remaining[kind]);
                if (kind == StatusKind.Toxina && left > -dt)
                    burnDamage += Magnitude(kind) *
                        Math.Max(1, Stacks(kind)) *
                        Math.Min(dt, _remaining[kind]);
                if (left <= 0f && _stacks.ContainsKey(kind))
                    _stacks[kind] = 0;
                _remaining[kind] = Math.Max(0f, left);
            }
            if (PlumaRemaining > 0f)
            {
                PlumaRemaining -= dt;
                if (PlumaRemaining <= 0f)
                {
                    PlumaMarked = false;
                    PlumaSourceSlot = -1;
                }
            }
            if (Has(StatusKind.Ralentizacion))
            {
                _slowedFor += dt;
                if (raizResonanceLevel >= 2 && _slowedFor >= 3f)
                {
                    Apply(StatusKind.Enraizado, 1f, 1f);
                    _slowedFor = 0f;
                }
            }
            else _slowedFor = 0f;
            burnDamage += _pendingBurst;
            _pendingBurst = 0f;
            return burnDamage;
        }
    }

    /// <summary>Energía compartida 100, regen 12/s tras 0,7 s.
    /// Esquiva/habilidad no gastan; melee siempre (coste 0).</summary>
    public sealed class SharedEnergy
    {
        public const float DefaultMax = 100f;
        public const float RegenPerSecond = 12f;
        public const float RegenDelay = 0.7f;
        public float Max { get; private set; }
        public float Current { get; private set; }
        private float _sinceSpend = 999f;

        public SharedEnergy(float max = DefaultMax)
        {
            Max = max; Current = max;
        }

        public bool CanAfford(float cost) =>
            cost <= 0f || Current >= cost;

        public bool Spend(float cost)
        {
            if (!CanAfford(cost)) return false;
            if (cost > 0f)
            {
                Current -= cost;
                _sinceSpend = 0f;
            }
            return true;
        }

        public void Refund(float amount)
        {
            Current = Math.Min(Max, Current + Math.Max(0f, amount));
        }

        public void SetMax(float max, bool keepFraction = false)
        {
            float fraction = Max > 0f ? Current / Max : 1f;
            Max = max;
            Current = keepFraction
                ? Math.Min(Max, fraction * Max)
                : Math.Min(Max, Current);
        }

        public void Tick(float dt, float regenMultiplier = 1f)
        {
            _sinceSpend += dt;
            if (_sinceSpend >= RegenDelay)
                Current = Math.Min(Max, Current +
                    RegenPerSecond * regenMultiplier * dt);
        }
    }

    /// <summary>Botín determinista por fuente con sesgo de sector.
    /// Nunca reliquias; nunca duplicar equipada igual/menor rareza
    /// (se convierte en desguace).</summary>
    public static class LootTable
    {
        public static void RarityWeights(LootSource source,
            out int comun, out int rara, out int epica)
        {
            switch (source)
            {
                case LootSource.CofreCustodiado:
                    comun = 35; rara = 45; epica = 20; break;
                case LootSource.Elite:
                    comun = 50; rara = 40; epica = 10; break;
                case LootSource.Tienda:
                    comun = 40; rara = 45; epica = 15; break;
                default:
                    comun = 70; rara = 25; epica = 5; break;
            }
        }

        /// <summary>Prob. % de que el arma sorteada salga
        /// del pool exótico de 30. Cofre normal 0: las 12
        /// v0.6 no se diluyen; custodiado/élite/tienda sí.
        /// Precio/desguace por rareza sin cambios.</summary>
        public static int ExoticChancePercent(LootSource source)
        {
            switch (source)
            {
                case LootSource.CofreCustodiado: return 35;
                case LootSource.Elite: return 25;
                case LootSource.Tienda: return 30;
                default: return 0;
            }
        }

        public static WeaponRarity RollRarity(LootSource source,
            ref SplitMix64 rng)
        {
            RarityWeights(source, out int comun, out int rara,
                out int epica);
            int roll = rng.NextInt(comun + rara + epica);
            if (roll < comun) return WeaponRarity.Comun;
            if (roll < comun + rara) return WeaponRarity.Rara;
            return WeaponRarity.Epica;
        }

        /// <summary>Arma sorteada: prefiere etiquetas del sector
        /// (peso ×3) sin excluir el resto del pool.</summary>
        public static WeaponInstance RollWeapon(LootSource source,
            FloorStyle sector, ref SplitMix64 rng,
            IReadOnlyList<WeaponInstance> equipped = null)
        {
            WeaponRarity rarity = RollRarity(source, ref rng);
            SoulTag bias = WeaponCatalog.SectorTag(sector);
            bool exotic = rng.NextInt(100) <
                ExoticChancePercent(source);
            IReadOnlyList<WeaponDef> pool = exotic
                ? WeaponCatalog.AllExotic : WeaponCatalog.All;
            int totalWeight = 0;
            foreach (WeaponDef def in pool)
                totalWeight += (def.Tags & bias) != 0 ? 3 : 1;
            int pick = rng.NextInt(totalWeight);
            WeaponDef chosen = pool[0];
            foreach (WeaponDef def in pool)
            {
                pick -= (def.Tags & bias) != 0 ? 3 : 1;
                if (pick < 0) { chosen = def; break; }
            }
            var instance = new WeaponInstance(chosen.Id, rarity);
            if (equipped != null)
                foreach (WeaponInstance held in equipped)
                    if (held.WeaponId == chosen.Id &&
                        held.Rarity >= rarity)
                        return new WeaponInstance(
                            "desguace:" + chosen.Id, rarity);
            return instance;
        }

        public static bool IsScrapConversion(WeaponInstance inst) =>
            inst.WeaponId != null &&
            inst.WeaponId.StartsWith("desguace:");

        /// <summary>Élite muerta: 25% de sortear arma en el
        /// flujo real (RunController lo llama al morir la
        /// élite); el arma sale de RollWeapon(Elite), donde
        /// el 25% de esas es exótica. False = solo monedas
        /// como siempre.</summary>
        public static bool TryRollEliteWeapon(
            ref SplitMix64 rng, FloorStyle sector,
            IReadOnlyList<WeaponInstance> equipped,
            out WeaponInstance instance)
        {
            instance = WeaponInstance.Empty;
            if (rng.NextInt(100) >= 25) return false;
            instance = RollWeapon(LootSource.Elite, sector,
                ref rng, equipped);
            return true;
        }
    }

    /// <summary>Oferta 1-de-3: sinergia / pivote /
    /// supervivencia-o-economía. Maldición solo sustituye la
    /// tercera y marcada. Sin ofertas muertas.</summary>
    public static class OfferBuilder
    {
        public static string[] Build(ulong seed, int offerCounter,
            IReadOnlyList<WeaponInstance> equipped,
            IReadOnlyList<string> appliedUpgrades,
            IReadOnlyList<string> discarded = null)
        {
            var buildTags = SoulTag.None;
            if (equipped != null)
                foreach (WeaponInstance inst in equipped)
                    if (inst.Def != null) buildTags |= inst.Def.Tags;
            var stacks = new Dictionary<string, int>();
            if (appliedUpgrades != null)
                foreach (string id in appliedUpgrades)
                {
                    int count;
                    stacks.TryGetValue(id, out count);
                    stacks[id] = count + 1;
                    UpgradeDef def = UpgradePool.Find(id);
                    if (def != null) buildTags |= def.Tags;
                }
            var discardedSet = new HashSet<string>(
                discarded ?? new string[0]);

            bool Eligible(UpgradeDef def)
            {
                int count;
                stacks.TryGetValue(def.Id, out count);
                return count < def.MaxStacks &&
                       !discardedSet.Contains(def.Id) &&
                       !IsDeadForBuild(def, equipped);
            }

            var rng = new SplitMix64(seed ^
                ((ulong)(offerCounter + 1) *
                 0x9E3779B97F4A7C15UL) ^ 0xB10C4UL);
            UpgradeDef Pick(Func<UpgradeDef, bool> filter,
                HashSet<string> taken)
            {
                var pool = new List<UpgradeDef>();
                foreach (UpgradeDef def in UpgradePool.All)
                    if (Eligible(def) && !taken.Contains(def.Id) &&
                        filter(def))
                        pool.Add(def);
                if (pool.Count == 0) return null;
                return pool[rng.NextInt(pool.Count)];
            }

            var taken = new HashSet<string>();
            var result = new List<string>();
            // 1 sinergia: etiqueta presente en la build.
            UpgradeDef synergy = Pick(def =>
                !def.IsCurse && def.Tags != SoulTag.None &&
                (def.Tags & buildTags) != 0, taken);
            if (synergy != null)
            {
                result.Add(synergy.Id); taken.Add(synergy.Id);
            }
            // 1 pivote: etiqueta ausente.
            UpgradeDef pivot = Pick(def =>
                !def.IsCurse && def.Tags != SoulTag.None &&
                (def.Tags & buildTags) == 0, taken);
            if (pivot != null)
            {
                result.Add(pivot.Id); taken.Add(pivot.Id);
            }
            // 1 supervivencia/economía; la maldición puede
            // sustituirla (1 de cada 3 ofertas) marcada.
            UpgradeDef third = null;
            if (rng.NextInt(3) == 0)
                third = Pick(def => def.IsCurse, taken);
            if (third == null)
                third = Pick(def => !def.IsCurse &&
                    (def.Category == OfferCategory.Supervivencia ||
                     def.Category == OfferCategory.Economia), taken);
            if (third != null)
            {
                result.Add(third.Id); taken.Add(third.Id);
            }
            // Relleno si alguna categoría se agotó (pool corto):
            // nunca maldición fuera de la tercera posición.
            while (result.Count < 3)
            {
                UpgradeDef fill = Pick(def => !def.IsCurse, taken);
                if (fill == null) break;
                result.Add(fill.Id); taken.Add(fill.Id);
            }
            return result.ToArray();
        }

        /// <summary>Sin ofertas muertas por modo/fuente (spec
        /// §4): una mejora que exige proyectiles, energía o una
        /// etiqueta que la build no puede aplicar nunca se
        /// ofrece. La maldición tampoco entra por fuente menor
        /// (cofre): solo tercera tarjeta marcada.</summary>
        public static bool IsDeadForBuild(UpgradeDef def,
            IReadOnlyList<WeaponInstance> equipped)
        {
            if (def == null) return true;
            if (equipped == null || equipped.Count == 0)
                return false;
            bool anyProjectile = false, anyEnergy = false;
            bool anyWeapon = false;
            SoulTag tags = SoulTag.None;
            foreach (WeaponInstance inst in equipped)
            {
                WeaponDef weapon = inst.Def;
                if (weapon == null) continue;
                anyWeapon = true;
                tags |= weapon.Tags;
                if (weapon.Mode != WeaponMode.Melee &&
                    weapon.Mode != WeaponMode.Beam)
                    anyProjectile = true;
                if (weapon.EnergyCost > 0f) anyEnergy = true;
            }
            if (!anyWeapon) return false;
            switch (def.Id)
            {
                case "eco-campana":
                    return !anyProjectile;
                case "aliento-largo":
                case "rescoldo":
                    return !anyEnergy;
                case "hilo-aguja":
                    return (tags & SoulTag.Aguja) == 0;
                case "resonancia-brasa":
                    return (tags & SoulTag.Brasa) == 0;
                case "tanido-respuesta":
                    int filled = 0;
                    foreach (WeaponInstance inst in equipped)
                        if (inst.Def != null) filled++;
                    return filled < 2;
                default:
                    return false;
            }
        }

        public static bool IsDeadForMinorSource(
            UpgradeDef def,
            IReadOnlyList<WeaponInstance> equipped) =>
            def == null || def.IsCurse ||
            IsDeadForBuild(def, equipped);
    }

    /// <summary>Huecos de arma puros (corrección Bloque 4):
    /// desguazar deja hueco VACÍO real (sin arma gratis),
    /// máximo 1 reliquia en cualquier hueco y botín/compra
    /// rellena primero el hueco vacío. Gameplay espeja esto
    /// en PlayerController.</summary>
    public sealed class WeaponSlots
    {
        private readonly WeaponInstance[] _slots =
            new WeaponInstance[2];
        public int ActiveSlot { get; private set; }
        public WeaponSlots(WeaponInstance first,
            WeaponInstance second)
        {
            _slots[0] = first; _slots[1] = second;
        }
        public WeaponInstance Active => _slots[ActiveSlot];
        public WeaponInstance Inactive =>
            _slots[1 - ActiveSlot];
        public WeaponInstance this[int slot] => _slots[slot];
        public bool InactiveIsEmpty => Inactive.IsEmpty;
        public int RelicCount
        {
            get
            {
                int count = 0;
                foreach (WeaponInstance inst in _slots)
                    if (inst.Def != null && inst.Def.IsRelic)
                        count++;
                return count;
            }
        }
        public bool TrySwap()
        {
            if (InactiveIsEmpty) return false;
            ActiveSlot = 1 - ActiveSlot;
            return true;
        }
        /// <summary>Desguaza el inactivo: paga su valor y el
        /// hueco queda vacío. Vacío = 0, sin arma gratis.</summary>
        public int ScrapInactive()
        {
            if (InactiveIsEmpty) return 0;
            int value = WeaponCatalog.ScrapValue(
                Inactive.Rarity);
            _slots[1 - ActiveSlot] =
                new WeaponInstance(null, WeaponRarity.Comun);
            return value;
        }
        /// <summary>Entra un arma: rellena el hueco vacío si
        /// lo hay; si es reliquia y ya hay una, sustituye a
        /// la anterior (desguace 60) para no pasar de 1.
        /// Devuelve el desguace de la reliquia sustituida.</summary>
        public int Grant(WeaponInstance instance)
        {
            int scrap = 0;
            bool isRelic = instance.Def != null &&
                instance.Def.IsRelic;
            if (isRelic)
            {
                for (int i = 0; i < 2; i++)
                    if (_slots[i].Def != null &&
                        _slots[i].Def.IsRelic &&
                        _slots[i].WeaponId != instance.WeaponId)
                    {
                        scrap += WeaponCatalog.ScrapValue(
                            WeaponRarity.Reliquia);
                        _slots[i] = new WeaponInstance(null,
                            WeaponRarity.Comun);
                    }
            }
            int target;
            if (_slots[1 - ActiveSlot].IsEmpty)
                target = 1 - ActiveSlot;
            else if (_slots[ActiveSlot].IsEmpty)
                target = ActiveSlot;
            else
                target = 1 - ActiveSlot;
            _slots[target] = instance;
            ActiveSlot = target;
            return scrap;
        }
        public void SetSlot(int slot, WeaponInstance inst) =>
            _slots[slot] = inst;
        public void SetActiveSlot(int slot) =>
            ActiveSlot = slot == 1 ? 1 : 0;
    }

    /// <summary>Desguace una vez por tienda (identidad de
    /// tienda = piso+sala; reabrir la misma no repite).</summary>
    public sealed class ShopScrapGuard
    {
        private readonly HashSet<string> _used =
            new HashSet<string>();
        public bool TryScrap(string shopKey) =>
            shopKey != null && _used.Add(shopKey);
        public bool IsUsed(string shopKey) =>
            shopKey != null && _used.Contains(shopKey);
        public void Reset() => _used.Clear();
    }

    /// <summary>Contexto de un impacto para la condición de
    /// etiqueta de la ficha.</summary>
    public struct TagHitContext
    {
        public int ShotIndex;      // 1-based, por arma
        public int HitStreak;      // impactos seguidos al objetivo
        public int BurstHits;      // impactos de la ráfaga
        public int PelletsHit;     // perdigones al objetivo
        public bool PointBlank;
        public bool Bounced;
        public bool Charged;
        public float ChannelSeconds;
    }

    /// <summary>Etiquetas por condición de ficha, no
    /// genérico: cada arma aplica su etiqueta solo cuando su
    /// ficha lo dice. Sombra nunca es estado enemigo.</summary>
    public static class TagRules
    {
        public static SoulTag TagsToApply(
            WeaponInstance instance, TagHitContext ctx)
        {
            WeaponDef def = instance.Def;
            if (def == null) return SoulTag.None;
            WeaponRarity tier = instance.EffectiveRarity;
            switch (def.Id)
            {
                case "pistola-chispa":
                    return tier >= WeaponRarity.Rara &&
                           ctx.ShotIndex > 0 &&
                           ctx.ShotIndex % 4 == 0
                        ? SoulTag.Brasa : SoulTag.None;
                case "aguja-sastre":
                    return ctx.HitStreak >= 3
                        ? SoulTag.Aguja : SoulTag.None;
                case "trabuco-metralla":
                    if (!ctx.PointBlank) return SoulTag.None;
                    return tier >= WeaponRarity.Rara ||
                           ctx.PelletsHit >= 3
                        ? SoulTag.Hueso : SoulTag.None;
                case "bocacha-ceniza":
                    return SoulTag.Campana;
                case "carabina-tres-ecos":
                    return ctx.BurstHits >= 3
                        ? SoulTag.Aguja : SoulTag.None;
                case "arco-cuerda-negra":
                    return ctx.Charged &&
                           tier >= WeaponRarity.Rara
                        ? SoulTag.Aguja : SoulTag.None;
                case "varita-brasas":
                    return ctx.Bounced
                        ? SoulTag.Brasa : SoulTag.None;
                case "hoja-ceniza":
                    return SoulTag.None; // Sombra: post-esquiva
                case "pala-sepulturero":
                    return SoulTag.Hueso | SoulTag.Campana;
                case "mortero-bolsillo":
                    return tier >= WeaponRarity.Rara
                        ? SoulTag.Brasa : SoulTag.None;
                case "crisol-portatil":
                    return SoulTag.None; // el charco aplica
                case "hilo-tormenta":
                    return ctx.ChannelSeconds >= 1f
                        ? SoulTag.Aguja : SoulTag.None;
                case "reliquia-fuelle-escoria":
                    return ctx.PointBlank
                        ? SoulTag.Hueso : SoulTag.None;
                case "reliquia-pluma-agujas":
                    return ctx.BurstHits >= 2
                        ? SoulTag.Aguja : SoulTag.None;
                case "reliquia-semilla-madre":
                    return SoulTag.Raiz;
                case "reliquia-llave-almas":
                    return SoulTag.Hueso;
                default:
                    return def.Tags & ~SoulTag.Sombra;
            }
        }
    }

    public struct HitOutcome
    {
        public int HitStreak;
        public int BurstHits;
        public bool MarkAguja;
        public bool PlumaMark;
        public bool GuaranteedCrit;
        public bool GhostEco;
    }

    /// <summary>Contadores de impacto por objetivo/ráfaga
    /// (Aguja racha, Carabina 3 ecos, Pluma >=2). Lo usa el
    /// proyectil al impactar, antes de aplicar daño.</summary>
    public sealed class HitTracker
    {
        private object _streakTarget;
        private string _streakWeapon;
        private int _streak;
        private readonly Dictionary<object, int> _burstHits =
            new Dictionary<object, int>();
        private int _burstId = int.MinValue;
        private string _burstWeapon;

        public HitOutcome RegisterHit(object target,
            string weaponId, WeaponRarity effectiveTier,
            int burstId)
        {
            if (target == _streakTarget &&
                weaponId == _streakWeapon)
                _streak++;
            else
            {
                _streakTarget = target;
                _streakWeapon = weaponId;
                _streak = 1;
            }
            if (burstId != _burstId ||
                weaponId != _burstWeapon)
            {
                _burstHits.Clear();
                _burstId = burstId;
                _burstWeapon = weaponId;
            }
            int burstHits;
            _burstHits.TryGetValue(target, out burstHits);
            burstHits++;
            _burstHits[target] = burstHits;
            var outcome = new HitOutcome
            {
                HitStreak = _streak,
                BurstHits = burstHits,
            };
            switch (weaponId)
            {
                case "aguja-sastre":
                    outcome.MarkAguja = _streak >= 3;
                    outcome.GuaranteedCrit =
                        effectiveTier >= WeaponRarity.Rara &&
                        _streak == 5;
                    break;
                case "carabina-tres-ecos":
                    outcome.MarkAguja = burstHits >= 3;
                    outcome.GhostEco =
                        effectiveTier >= WeaponRarity.Epica &&
                        burstHits == 3;
                    break;
                case "reliquia-pluma-agujas":
                    outcome.PlumaMark = burstHits >= 2;
                    outcome.MarkAguja = outcome.PlumaMark;
                    break;
            }
            return outcome;
        }

        public void Reset()
        {
            _streakTarget = null; _streakWeapon = null;
            _streak = 0; _burstHits.Clear();
            _burstId = int.MinValue; _burstWeapon = null;
        }
    }

    /// <summary>Tick único de beam (Hilo/Semilla): acumula
    /// tiempo y devuelve ticks debidos; nadie más decrementa
    /// el temporizador (antes doble tick = doble DPS).</summary>
    public sealed class BeamTicker
    {
        private readonly float _interval;
        private float _accumulator;
        public float ChannelSeconds { get; private set; }
        public BeamTicker(float interval) =>
            _interval = interval > 0f ? interval : 0.125f;
        public int Advance(float dt)
        {
            if (dt <= 0f) return 0;
            ChannelSeconds += dt;
            _accumulator += dt;
            int ticks = 0;
            while (_accumulator >= _interval)
            {
                _accumulator -= _interval;
                ticks++;
            }
            return ticks;
        }
        public void Reset()
        {
            _accumulator = 0f; ChannelSeconds = 0f;
        }
    }

    public static class WeaponRules
    {
        /// <summary>Arco: intervalo 0,45 s entre flechas
        /// (también sin cargar).</summary>
        public const float ChargedShotCooldown = 0.45f;

        /// <summary>Aturdimiento contra pared: Campana mayor
        /// 1 s; Bocacha rara 0,8 s (fichas).</summary>
        public static float WallStunSeconds(
            WeaponInstance instance,
            int campanaResonanceLevel)
        {
            float seconds = campanaResonanceLevel >= 2
                ? 1f : 0f;
            if (instance.WeaponId == "bocacha-ceniza" &&
                instance.EffectiveRarity >= WeaponRarity.Rara)
                seconds = Math.Max(seconds, 0.8f);
            return seconds;
        }

        /// <summary>Sombra mayor arma el siguiente disparo
        /// solo si no es melee (no salta tras melee).</summary>
        public static bool SombraMayorArms(
            WeaponInstance instance) =>
            instance.Def != null &&
            instance.Def.Mode != WeaponMode.Melee &&
            (instance.Def.Tags & SoulTag.Sombra) != 0;
    }

    /// <summary>Elección de reliquia tras mini-boss: reliquia o
    /// 75 Rat Coin + curación media vida. Idempotente por libro
    /// de pagos con namespace reliquia:&lt;miniBoss&gt;:&lt;aceptación&gt;:
    /// repetir la misma aceptación no paga dos veces.</summary>
    public sealed class RelicChoice
    {
        public string MiniBossId { get; }
        public WeaponDef Relic { get; }
        public bool Resolved { get; private set; }
        public bool TookRelic { get; private set; }

        public RelicChoice(string miniBossId)
        {
            MiniBossId = miniBossId;
            foreach (WeaponDef def in WeaponCatalog.AllRelics)
                if (def.MiniBossId == miniBossId) Relic = def;
        }

        public bool HasRelic => Relic != null;

        public static string LedgerKey(string miniBossId,
            string acceptanceId) =>
            "reliquia:" + miniBossId + ":" + acceptanceId;

        /// <summary>Resuelve una vez. Devuelve el pago a aplicar
        /// (monedas a bolsa + fracción de curación) o null si ya
        /// estaba resuelta / la clave ya estaba en el libro.</summary>
        public RelicPayout? Resolve(bool takeRelic,
            string acceptanceId, ISet<string> paymentLedger)
        {
            if (Resolved || paymentLedger == null) return null;
            string key = LedgerKey(MiniBossId, acceptanceId);
            if (!paymentLedger.Add(key))
            {
                Resolved = true;
                return null;
            }
            Resolved = true;
            TookRelic = takeRelic && HasRelic;
            return new RelicPayout
            {
                LedgerKey = key,
                RelicId = TookRelic ? Relic.Id : null,
                RatCoin = TookRelic ? 0
                    : WeaponCatalog.RelicCoinAlternative,
                HealFraction = TookRelic ? 0f : 0.5f,
            };
        }
    }

    public struct RelicPayout
    {
        public string LedgerKey;
        public string RelicId;
        public int RatCoin;
        public float HealFraction;
    }
}
