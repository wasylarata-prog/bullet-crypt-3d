using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Plain-data definition of one in-run upgrade (lost on death).
    /// The Data layer mirrors these as ScriptableObjects; the ids are the
    /// contract between layers and must never change once shipped.
    /// </summary>
    public sealed class UpgradeDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public int MaxStacks { get; }
        /// <summary>Etiquetas de alma (Bloque 4): cuentan como
        /// fuente de resonancia.</summary>
        public SoulTag Tags { get; }
        public OfferCategory Category { get; }
        /// <summary>Maldición opcional: solo tercera opción
        /// marcada, nunca obligatoria.</summary>
        public bool IsCurse { get; }
        public string NameKey => "ui.upgrade." + Id + ".name";
        public string DescKey => "ui.upgrade." + Id + ".desc";

        public UpgradeDef(string id, string displayName, string description, int maxStacks,
            SoulTag tags = SoulTag.None,
            OfferCategory category = OfferCategory.Supervivencia,
            bool isCurse = false)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Upgrade id must not be null or empty.", nameof(id));
            if (string.IsNullOrEmpty(displayName))
                throw new ArgumentException(
                    "Display name must not be null or empty.", nameof(displayName));
            if (string.IsNullOrEmpty(description))
                throw new ArgumentException(
                    "Description must not be null or empty.", nameof(description));
            if (maxStacks < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(maxStacks), "MaxStacks must be at least 1.");
            Id = id;
            DisplayName = displayName;
            Description = description;
            MaxStacks = maxStacks;
            Tags = tags;
            Category = category;
            IsCurse = isCurse;
        }
    }

    /// <summary>
    /// Pool de 18 mejoras (12 reetiquetadas + 6 nuevas Bloque 4). Effect numbers live in
    /// <see cref="RunModifiers"/>; descriptions must stay in sync with them.
    /// </summary>
    public static class UpgradePool
    {
        private static readonly ReadOnlyCollection<UpgradeDef> Pool =
            new List<UpgradeDef>
            {
                new UpgradeDef("dano-brasa", "Filo de Ceniza",
                    "+10% de daño.", 5, SoulTag.Brasa, OfferCategory.Sinergia),
                new UpgradeDef("paso-ceniza", "Paso de Ceniza",
                    "+6% de velocidad de movimiento.", 3, SoulTag.Sombra, OfferCategory.Supervivencia),
                new UpgradeDef("corazon-forja", "Corazón de Forja",
                    "+15 de vida máxima.", 3, SoulTag.Brasa, OfferCategory.Supervivencia),
                new UpgradeDef("aliento-largo", "Aliento Largo",
                    "+20 de energía máxima.", 3, SoulTag.Campana, OfferCategory.Supervivencia),
                new UpgradeDef("velo-corto", "Velo Corto",
                    "La esquiva se recarga un 12% antes.", 3, SoulTag.Sombra, OfferCategory.Supervivencia),
                new UpgradeDef("ojo-botin", "Ojo de Botín",
                    "+10% de suerte de botín.", 3, SoulTag.Aguja, OfferCategory.Economia),
                new UpgradeDef("eco-campana", "Eco de Campana",
                    "Tus proyectiles rebotan una vez más.", 2, SoulTag.Campana, OfferCategory.Sinergia),
                new UpgradeDef("capa-hollin", "Capa de Hollín",
                    "+8 de escudo al limpiar una sala.", 3, SoulTag.Sombra, OfferCategory.Supervivencia),
                new UpgradeDef("filo-velo", "Filo del Velo",
                    "+15% de daño justo después de esquivar.", 3, SoulTag.Sombra, OfferCategory.Sinergia),
                new UpgradeDef("martillo-ligero", "Martillo Ligero",
                    "+8% de cadencia de disparo.", 4, SoulTag.Hueso, OfferCategory.Sinergia),
                new UpgradeDef("rescoldo", "Rescoldo",
                    "+15% de regeneración de energía.", 3, SoulTag.Brasa, OfferCategory.Supervivencia),
                new UpgradeDef("unguento-ceniza", "Ungüento de Ceniza",
                    "+25% de curación recibida.", 2, SoulTag.Raiz, OfferCategory.Supervivencia),
                new UpgradeDef("resonancia-brasa", "Resonancia de brasa",
                    "Los enemigos quemados explotan al morir (10 en área pequeña).", 1,
                    SoulTag.Brasa, OfferCategory.Sinergia),
                new UpgradeDef("hilo-aguja", "Hilo y aguja",
                    "Golpear a un marcado devuelve 4 de energía.", 1,
                    SoulTag.Aguja, OfferCategory.Sinergia),
                new UpgradeDef("tanido-respuesta", "Tañido de respuesta",
                    "Al cambiar de arma, una onda empuja a los enemigos cercanos.", 1,
                    SoulTag.Campana, OfferCategory.Sinergia),
                new UpgradeDef("piel-rata", "Piel de rata",
                    "Tras esquivar, el siguiente disparo es crítico seguro.", 1,
                    SoulTag.Sombra, OfferCategory.Sinergia),
                new UpgradeDef("deuda-cobrada", "Deuda cobrada",
                    "Matar élites da +15 Rat Coin y escudo 10.", 1,
                    SoulTag.Hueso, OfferCategory.Economia),
                new UpgradeDef("pacto-menor", "Pacto menor",
                    "Maldición: +30% de daño, -20 de vida máxima.", 1,
                    SoulTag.Sombra, OfferCategory.Maldicion, true),
            }.AsReadOnly();

        public static IReadOnlyList<UpgradeDef> All => Pool;

        /// <summary>The definition for <paramref name="id"/>, or null if unknown.</summary>
        public static UpgradeDef Find(string id)
        {
            if (id == null)
                return null;
            foreach (UpgradeDef def in Pool)
                if (def.Id == id)
                    return def;
            return null;
        }

        public static bool Contains(string id)
        {
            return Find(id) != null;
        }
    }

    /// <summary>
    /// Aggregated pure modifiers from the upgrades applied in a run.
    /// Gameplay applies these numbers without owning any upgrade logic.
    /// Stacks beyond each upgrade's <see cref="UpgradeDef.MaxStacks"/> are
    /// ignored, so power is capped even if a caller passes extra ids.
    /// </summary>
    public sealed class RunModifiers
    {
        public float DamageMultiplier { get; private set; }
        public float MoveSpeedMultiplier { get; private set; }
        public float MaxHealthBonus { get; private set; }
        public float MaxEnergyBonus { get; private set; }
        public float DodgeCooldownMultiplier { get; private set; }

        /// <summary>Added loot luck as a fraction (0.10 = +10%).</summary>
        public float LootLuckBonus { get; private set; }

        public int ProjectileBounces { get; private set; }
        public float RoomClearShieldBonus { get; private set; }
        public float PostDodgeDamageMultiplier { get; private set; }
        public float FireRateMultiplier { get; private set; }
        public float EnergyRegenMultiplier { get; private set; }
        public float HealingMultiplier { get; private set; }
        public bool BurnExplodes { get; private set; }
        public bool MarkedHitRefundsEnergy { get; private set; }
        public bool SwapPushWave { get; private set; }
        public bool PostDodgeGuaranteedCrit { get; private set; }
        public bool EliteDebt { get; private set; }
        public bool HasCurse { get; private set; }

        private RunModifiers()
        {
        }

        /// <summary>
        /// Builds modifiers from applied upgrade ids (repeats are stacks).
        /// Unknown ids throw: silently ignoring one would hide a broken
        /// save or a typo'd id in the Data layer.
        /// </summary>
        public static RunModifiers FromUpgrades(IReadOnlyList<string> upgradeIds)
        {
            if (upgradeIds == null)
                throw new ArgumentNullException(nameof(upgradeIds));

            var stacks = new Dictionary<string, int>();
            foreach (string id in upgradeIds)
            {
                UpgradeDef def = UpgradePool.Find(id);
                if (def == null)
                    throw new ArgumentException("Unknown upgrade id: " + (id ?? "<null>"),
                        nameof(upgradeIds));
                int count;
                stacks.TryGetValue(id, out count);
                if (count < def.MaxStacks)
                    stacks[id] = count + 1;
            }

            return new RunModifiers
            {
                DamageMultiplier = (1f + 0.10f * Stacks(stacks, "dano-brasa")) * (Stacks(stacks, "pacto-menor") > 0 ? 1.30f : 1f),
                MoveSpeedMultiplier = 1f + 0.06f * Stacks(stacks, "paso-ceniza"),
                MaxHealthBonus = 15f * Stacks(stacks, "corazon-forja") - (Stacks(stacks, "pacto-menor") > 0 ? 20f : 0f),
                MaxEnergyBonus = 20f * Stacks(stacks, "aliento-largo"),
                DodgeCooldownMultiplier = 1f - 0.12f * Stacks(stacks, "velo-corto"),
                LootLuckBonus = 0.10f * Stacks(stacks, "ojo-botin"),
                ProjectileBounces = Stacks(stacks, "eco-campana"),
                RoomClearShieldBonus = 8f * Stacks(stacks, "capa-hollin"),
                PostDodgeDamageMultiplier = 1f + 0.15f * Stacks(stacks, "filo-velo"),
                FireRateMultiplier = 1f + 0.08f * Stacks(stacks, "martillo-ligero"),
                EnergyRegenMultiplier = 1f + 0.15f * Stacks(stacks, "rescoldo"),
                HealingMultiplier = 1f + 0.25f * Stacks(stacks, "unguento-ceniza"),
                BurnExplodes = Stacks(stacks, "resonancia-brasa") > 0,
                MarkedHitRefundsEnergy = Stacks(stacks, "hilo-aguja") > 0,
                SwapPushWave = Stacks(stacks, "tanido-respuesta") > 0,
                PostDodgeGuaranteedCrit = Stacks(stacks, "piel-rata") > 0,
                EliteDebt = Stacks(stacks, "deuda-cobrada") > 0,
                HasCurse = Stacks(stacks, "pacto-menor") > 0,
            };
        }

        /// <summary>
        /// Copia con el equipo persistente del campamento aplicado
        /// encima (fase 2 v0.4): multiplicadores se multiplican y
        /// bonos se suman. Acotado dentro de la propia función
        /// (corrección fase 2, menor): como máximo 3 ids únicos
        /// aplicados —duplicados no apilan y del cuarto único en
        /// adelante se ignora— aunque el perfil ya valide los 3
        /// huecos. Id desconocido lanza: es un guardado roto o un
        /// typo, no algo que ignorar en silencio. El original no
        /// se muta.
        /// </summary>
        public RunModifiers WithCampEquipment(
            IReadOnlyList<string> equipmentIds)
        {
            if (equipmentIds == null)
                throw new ArgumentNullException(nameof(equipmentIds));
            var result = new RunModifiers
            {
                DamageMultiplier = DamageMultiplier,
                MoveSpeedMultiplier = MoveSpeedMultiplier,
                MaxHealthBonus = MaxHealthBonus,
                MaxEnergyBonus = MaxEnergyBonus,
                DodgeCooldownMultiplier = DodgeCooldownMultiplier,
                LootLuckBonus = LootLuckBonus,
                ProjectileBounces = ProjectileBounces,
                RoomClearShieldBonus = RoomClearShieldBonus,
                PostDodgeDamageMultiplier = PostDodgeDamageMultiplier,
                FireRateMultiplier = FireRateMultiplier,
                EnergyRegenMultiplier = EnergyRegenMultiplier,
                HealingMultiplier = HealingMultiplier,
                BurnExplodes = BurnExplodes,
                MarkedHitRefundsEnergy = MarkedHitRefundsEnergy,
                SwapPushWave = SwapPushWave,
                PostDodgeGuaranteedCrit = PostDodgeGuaranteedCrit,
                EliteDebt = EliteDebt,
                HasCurse = HasCurse,
            };
            var applied = new HashSet<string>();
            foreach (string id in equipmentIds)
            {
                CampEquipmentDef def = CampShop.FindEquipment(id);
                if (def == null)
                    throw new ArgumentException(
                        "Unknown camp equipment id: " +
                        (id ?? "<null>"), nameof(equipmentIds));
                if (!applied.Add(id) || applied.Count > 3)
                    continue; // Duplicado o fuera de los 3 huecos.
                result.DamageMultiplier *= def.DamageMultiplier;
                result.MoveSpeedMultiplier *= def.MoveSpeedMultiplier;
                result.MaxHealthBonus += def.MaxHealthBonus;
                result.LootLuckBonus += def.LootLuckBonus;
            }
            return result;
        }

        /// <summary>Copia con las reliquias de capítulo del
        /// modo historia aplicadas (permanentes, acotadas:
        /// techo +7,5% daño, +20 vida, +5% velocidad con
        /// las 15). Ids desconocidos se ignoran aquí porque
        /// el perfil ya los sanea contra el catálogo.</summary>
        public RunModifiers WithStoryRelics(ProfileData profile)
        {
            if (profile == null)
                return this;
            StoryChapters.PowerBonuses(profile,
                out float damage, out float health,
                out float speed);
            if (damage == 1f && health == 0f && speed == 1f)
                return this;
            var result = new RunModifiers
            {
                DamageMultiplier = DamageMultiplier * damage,
                MoveSpeedMultiplier =
                    MoveSpeedMultiplier * speed,
                MaxHealthBonus = MaxHealthBonus + health,
                MaxEnergyBonus = MaxEnergyBonus,
                DodgeCooldownMultiplier =
                    DodgeCooldownMultiplier,
                LootLuckBonus = LootLuckBonus,
                ProjectileBounces = ProjectileBounces,
                RoomClearShieldBonus = RoomClearShieldBonus,
                PostDodgeDamageMultiplier =
                    PostDodgeDamageMultiplier,
                FireRateMultiplier = FireRateMultiplier,
                EnergyRegenMultiplier = EnergyRegenMultiplier,
                HealingMultiplier = HealingMultiplier,
                BurnExplodes = BurnExplodes,
                MarkedHitRefundsEnergy =
                    MarkedHitRefundsEnergy,
                SwapPushWave = SwapPushWave,
                PostDodgeGuaranteedCrit =
                    PostDodgeGuaranteedCrit,
                EliteDebt = EliteDebt,
                HasCurse = HasCurse,
            };
            return result;
        }

        private static int Stacks(Dictionary<string, int> stacks, string id)
        {
            int count;
            return stacks.TryGetValue(id, out count) ? count : 0;
        }
    }
}
