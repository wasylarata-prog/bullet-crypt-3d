using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Resultado de una compra del campamento.</summary>
    public enum CampBuyResult
    {
        Bought,
        NotEnoughFunds,
        AlreadyOwned,
        UnknownItem,
    }

    /// <summary>
    /// Equipo persistente del campamento: mejora pequeña permanente
    /// con datos (los números viven aquí y
    /// <see cref="RunModifiers.WithCampEquipment"/> los aplica).
    /// Se compra con Rat Coin guardado y se equipa en uno de los
    /// 3 huecos; comprar sin hueco libre lo deja en propiedad sin
    /// equipar, y equipar/desequipar es gratis entre partidas.
    /// </summary>
    public sealed class CampEquipmentDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public int Price { get; }
        public float DamageMultiplier { get; }
        public float MoveSpeedMultiplier { get; }
        public float MaxHealthBonus { get; }
        public float LootLuckBonus { get; }

        /// <summary>Empieza cada bajada con escudo de un golpe.</summary>
        public bool StartsWithOneHitShield { get; }

        public CampEquipmentDef(string id, string displayName,
            string description, int price,
            float damageMultiplier = 1f, float moveSpeedMultiplier = 1f,
            float maxHealthBonus = 0f, float lootLuckBonus = 0f,
            bool startsWithOneHitShield = false)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException(
                    "Id de equipo vacío.", nameof(id));
            Id = id;
            DisplayName = displayName;
            Description = description;
            Price = price;
            DamageMultiplier = damageMultiplier;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            MaxHealthBonus = maxHealthBonus;
            LootLuckBonus = lootLuckBonus;
            StartsWithOneHitShield = startsWithOneHitShield;
        }
    }

    /// <summary>Cosmético del campamento: color de la rata, sin
    /// ventaja de poder. El tinte lo aplica gameplay.</summary>
    public sealed class CampCosmeticDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public int Price { get; }

        public CampCosmeticDef(string id, string displayName,
            string description, int price)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException(
                    "Id de cosmético vacío.", nameof(id));
            Id = id;
            DisplayName = displayName;
            Description = description;
            Price = price;
        }
    }

    /// <summary>
    /// Tienda del campamento (fase 2 v0.4): gasta Rat Coin
    /// GUARDADO entre partidas en progreso acotado — equipo
    /// persistente (3 huecos), mejora de campamento (tienda de la
    /// cripta más barata) y cosméticos sin poder. Acelerar cuerpos
    /// no existe todavía (fase 5): la UI lo muestra bloqueado sin
    /// cobrar. Toda compra valida fondos antes de tocar el perfil:
    /// sin saldo no se cobra nada y el guardado nunca queda
    /// negativo. Los ids son el contrato del guardado v3.
    /// </summary>
    public static class CampShop
    {
        public const int MaxEquipmentSlots = 3;
        public const int MaxCampLevel = 2;

        private static readonly ReadOnlyCollection<CampEquipmentDef>
            EquipmentCatalog = new List<CampEquipmentDef>
            {
                new CampEquipmentDef("pata-ligera", "Pata Ligera",
                    "+3% de velocidad, siempre.", 250,
                    moveSpeedMultiplier: 1.03f),
                new CampEquipmentDef("diente-lima", "Diente Lima",
                    "+4% de daño, siempre.", 300,
                    damageMultiplier: 1.04f),
                new CampEquipmentDef("corazon-pequeno", "Corazón Pequeño",
                    "+10 de vida máxima, siempre.", 375,
                    maxHealthBonus: 10f),
                new CampEquipmentDef("bolsillo-roto", "Bolsillo Roto",
                    "+5% de suerte de botín, siempre.", 450,
                    lootLuckBonus: 0.05f),
                new CampEquipmentDef("hueso-escudo", "Hueso Escudo",
                    "Empiezas cada bajada con escudo de un golpe.",
                    750, startsWithOneHitShield: true),
            }.AsReadOnly();

        private static readonly ReadOnlyCollection<CampCosmeticDef>
            CosmeticCatalog = new List<CampCosmeticDef>
            {
                new CampCosmeticDef("rata-ceniza", "Rata de Ceniza",
                    "Pelaje gris ceniza. Solo aspecto.", 125),
                new CampCosmeticDef("rata-brasa", "Rata de Brasa",
                    "Pelaje naranja brasa. Solo aspecto.", 250),
                new CampCosmeticDef("rata-velo", "Rata del Velo",
                    "Pelaje violeta oscuro. Solo aspecto.", 375),
                new CampCosmeticDef("rata-archivo",
                    "Rata del Archivo",
                    "Pelaje hueso y bronce. Solo aspecto.", 300),
                new CampCosmeticDef("rata-campana",
                    "Rata de la Campana",
                    "Pelaje dorado de tañido. Solo aspecto.",
                    375),
            }.AsReadOnly();

        public static IReadOnlyList<CampEquipmentDef> Equipment =>
            EquipmentCatalog;
        public static IReadOnlyList<CampCosmeticDef> Cosmetics =>
            CosmeticCatalog;

        public static CampEquipmentDef FindEquipment(string id)
        {
            if (id == null)
                return null;
            foreach (CampEquipmentDef def in EquipmentCatalog)
                if (def.Id == id)
                    return def;
            return null;
        }

        public static CampCosmeticDef FindCosmetic(string id)
        {
            if (id == null)
                return null;
            foreach (CampCosmeticDef def in CosmeticCatalog)
                if (def.Id == id)
                    return def;
            return null;
        }

        /// <summary>Precio de subir AL nivel dado (1 o 2).</summary>
        public static int CampLevelPrice(int level)
        {
            switch (level)
            {
                case 1: return 200;
                case 2: return 500;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(level), "Nivel de campamento 1..2.");
            }
        }

        /// <summary>Precio del siguiente nivel, o -1 al máximo.</summary>
        public static int NextCampLevelPrice(ProfileData profile)
        {
            RequireProfile(profile);
            return profile.campLevel >= MaxCampLevel
                ? -1 : CampLevelPrice(profile.campLevel + 1);
        }

        public static string CampLevelDescription(int level)
        {
            switch (level)
            {
                case 0: return "Campamento básico.";
                case 1: return "Tienda de la cripta un 10% más barata.";
                case 2: return "Tienda de la cripta un 20% más barata.";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Compra equipo con guardado y lo equipa si hay hueco.
        /// Ya comprado no recobra; sin fondos no toca el perfil.
        /// </summary>
        public static CampBuyResult TryBuyEquipment(
            ProfileData profile, string equipmentId)
        {
            RequireProfile(profile);
            CampEquipmentDef def = FindEquipment(equipmentId);
            if (def == null)
                return CampBuyResult.UnknownItem;
            profile.Sanitize();
            if (Contains(profile.campEquipmentOwned, def.Id))
                return CampBuyResult.AlreadyOwned;
            if (!profile.TrySpendRatCoin(def.Price))
                return CampBuyResult.NotEnoughFunds;
            profile.campEquipmentOwned = Append(
                profile.campEquipmentOwned, def.Id);
            if (profile.campEquipmentEquipped.Length <
                MaxEquipmentSlots)
            {
                profile.campEquipmentEquipped = Append(
                    profile.campEquipmentEquipped, def.Id);
            }
            return CampBuyResult.Bought;
        }

        /// <summary>
        /// Equipa o desequipa equipo ya comprado (gratis, entre
        /// partidas). False si no es tuyo o si los 3 huecos están
        /// llenos y se intenta equipar un cuarto.
        /// </summary>
        public static bool TryToggleEquipment(
            ProfileData profile, string equipmentId)
        {
            RequireProfile(profile);
            if (FindEquipment(equipmentId) == null)
                return false;
            profile.Sanitize();
            if (!Contains(profile.campEquipmentOwned, equipmentId))
                return false;
            if (Contains(profile.campEquipmentEquipped, equipmentId))
            {
                profile.campEquipmentEquipped = Remove(
                    profile.campEquipmentEquipped, equipmentId);
                return true;
            }
            if (profile.campEquipmentEquipped.Length >=
                MaxEquipmentSlots)
                return false;
            profile.campEquipmentEquipped = Append(
                profile.campEquipmentEquipped, equipmentId);
            return true;
        }

        /// <summary>
        /// Deja el equipo en el estado destino (equipado o no),
        /// sin toggle: repetir la misma orden tras recargar es
        /// no-op y nunca desequipa por accidente ante un doble
        /// cierre (Bloque 1 v0.6). False si no es tuyo o si
        /// equipar excede los 3 huecos. El llamante guarda
        /// inmediatamente después.
        /// </summary>
        public static bool TrySetEquipmentEquipped(
            ProfileData profile, string equipmentId, bool equipped)
        {
            RequireProfile(profile);
            if (FindEquipment(equipmentId) == null)
                return false;
            profile.Sanitize();
            if (!Contains(profile.campEquipmentOwned, equipmentId))
                return false;
            bool isEquipped = Contains(
                profile.campEquipmentEquipped, equipmentId);
            if (isEquipped == equipped)
                return true;
            if (!equipped)
            {
                profile.campEquipmentEquipped = Remove(
                    profile.campEquipmentEquipped, equipmentId);
                return true;
            }
            if (profile.campEquipmentEquipped.Length >=
                MaxEquipmentSlots)
                return false;
            profile.campEquipmentEquipped = Append(
                profile.campEquipmentEquipped, equipmentId);
            return true;
        }

        /// <summary>Sube el campamento un nivel con guardado.</summary>
        public static CampBuyResult TryBuyCampLevel(ProfileData profile)
        {
            RequireProfile(profile);
            profile.Sanitize();
            int price = NextCampLevelPrice(profile);
            if (price < 0)
                return CampBuyResult.AlreadyOwned;
            if (!profile.TrySpendRatCoin(price))
                return CampBuyResult.NotEnoughFunds;
            profile.campLevel++;
            return CampBuyResult.Bought;
        }

        /// <summary>
        /// Deja el campamento en el nivel destino cobrando de
        /// una vez la suma de los niveles que faltan, sin
        /// compra parcial si no alcanza para el total.
        /// Idempotente por estado destino (corrección revisión
        /// Bloque 1): si ya está en ese nivel o por encima,
        /// AlreadyOwned sin recobrar, así repetir la orden
        /// tras recargar (doble cierre) no cobra dos veces.
        /// El llamante guarda inmediatamente después.
        /// </summary>
        public static CampBuyResult TryBuyCampLevelTo(
            ProfileData profile, int targetLevel)
        {
            RequireProfile(profile);
            if (targetLevel < 1 || targetLevel > MaxCampLevel)
                throw new ArgumentOutOfRangeException(
                    nameof(targetLevel),
                    "Nivel destino de campamento 1.." +
                    MaxCampLevel + ".");
            profile.Sanitize();
            if (profile.campLevel >= targetLevel)
                return CampBuyResult.AlreadyOwned;
            int total = 0;
            for (int level = profile.campLevel + 1;
                 level <= targetLevel; level++)
                total += CampLevelPrice(level);
            if (!profile.TrySpendRatCoin(total))
                return CampBuyResult.NotEnoughFunds;
            profile.campLevel = targetLevel;
            return CampBuyResult.Bought;
        }

        /// <summary>Compra un cosmético con guardado y lo equipa.</summary>
        public static CampBuyResult TryBuyCosmetic(
            ProfileData profile, string cosmeticId)
        {
            RequireProfile(profile);
            CampCosmeticDef def = FindCosmetic(cosmeticId);
            if (def == null)
                return CampBuyResult.UnknownItem;
            profile.Sanitize();
            if (Contains(profile.cosmeticsOwned, def.Id))
                return CampBuyResult.AlreadyOwned;
            if (!profile.TrySpendRatCoin(def.Price))
                return CampBuyResult.NotEnoughFunds;
            profile.cosmeticsOwned = Append(
                profile.cosmeticsOwned, def.Id);
            profile.cosmeticEquipped = def.Id;
            return CampBuyResult.Bought;
        }

        /// <summary>Equipa un cosmético comprado, o lo quita con
        /// null/vacío. False si no es tuyo.</summary>
        public static bool TryEquipCosmetic(
            ProfileData profile, string cosmeticId)
        {
            RequireProfile(profile);
            profile.Sanitize();
            if (string.IsNullOrEmpty(cosmeticId))
            {
                profile.cosmeticEquipped = string.Empty;
                return true;
            }
            if (!Contains(profile.cosmeticsOwned, cosmeticId))
                return false;
            profile.cosmeticEquipped = cosmeticId;
            return true;
        }

        /// <summary>True si el equipo equipado da escudo de un
        /// golpe al empezar la bajada.</summary>
        public static bool StartsWithOneHitShield(ProfileData profile)
        {
            RequireProfile(profile);
            if (profile.campEquipmentEquipped == null)
                return false;
            foreach (string id in profile.campEquipmentEquipped)
            {
                CampEquipmentDef def = FindEquipment(id);
                if (def != null && def.StartsWithOneHitShield)
                    return true;
            }
            return false;
        }

        private static void RequireProfile(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
        }

        private static bool Contains(string[] list, string id)
        {
            if (list == null)
                return false;
            foreach (string entry in list)
                if (entry == id)
                    return true;
            return false;
        }

        private static string[] Append(string[] list, string id)
        {
            var result = new string[(list?.Length ?? 0) + 1];
            if (list != null)
                Array.Copy(list, result, list.Length);
            result[result.Length - 1] = id;
            return result;
        }

        private static string[] Remove(string[] list, string id)
        {
            var kept = new List<string>();
            foreach (string entry in list)
                if (entry != id)
                    kept.Add(entry);
            return kept.ToArray();
        }
    }
}
