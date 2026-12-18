using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Categorías de la tienda Archivo (spec
    /// ui-tienda-archivo-spec, tablero 15/15).</summary>
    public enum ArchiveCategory
    {
        Populares,
        Paquetes,
        Aspectos,
        Cuerpos,
        Habilidades,
        TiempoLimitado,
        RatCoin,
    }

    public enum ArchiveFilter
    {
        Todos,
        Novedades,
        Ofertas,
        Poseidos,
    }

    public enum ArchiveItemKind
    {
        Equipment,
        Cosmetic,
        Body,
        CampLevel,
        Pack,
        UsdShowcase,
        RewardedShowcase,
    }

    public enum ArchiveBuyResult
    {
        Bought,
        NotEnoughFunds,
        AlreadyOwned,
        Locked,
        Expired,
        UsdShowcase,
        UnknownItem,
    }

    /// <summary>Objeto del catálogo Archivo: datos vivos, un
    /// solo precio (Rat Coin o USD, nunca ambos). Nombre y
    /// descripción viven en UiStrings
    /// (ui.shop.item.&lt;id&gt;.name/.desc, ES/EN).</summary>
    public sealed class ArchiveItemDef
    {
        public string Id { get; }
        public ArchiveCategory Category { get; }
        public ArchiveCategory[] AlsoIn { get; }
        public ArchiveItemKind Kind { get; }
        /// <summary>Id del def real (equipo/cosmético/cuerpo).</summary>
        public string RefId { get; }
        public int PriceRatCoin { get; }
        public int PriceUsdCents { get; }
        /// <summary>Precio anterior real (suma del paquete);
        /// 0 = sin oferta. Solo se tacha si es real.</summary>
        public int CompareAtRatCoin { get; }
        public bool IsNew { get; }
        public bool IsPopular { get; }
        /// <summary>Fin real UTC (ticks) o 0: tiempo limitado
        /// solo con fecha real, sin cuentas falsas.</summary>
        public long EndsUtcTicks { get; }
        /// <summary>0 común ○, 1 raro ◆, 2 épico ⬡.</summary>
        public int Rarity { get; }
        public string Icon { get; }
        public string[] GrantEquipment { get; }
        public string[] GrantCosmetics { get; }

        internal ArchiveItemDef(string id,
            ArchiveCategory category, ArchiveItemKind kind,
            string refId, int priceRatCoin, int priceUsdCents,
            int compareAt, bool isNew, bool isPopular,
            long endsUtcTicks, int rarity, string icon,
            string[] grantEquipment, string[] grantCosmetics,
            ArchiveCategory[] alsoIn)
        {
            Id = id;
            Category = category;
            Kind = kind;
            RefId = refId;
            PriceRatCoin = priceRatCoin;
            PriceUsdCents = priceUsdCents;
            CompareAtRatCoin = compareAt;
            IsNew = isNew;
            IsPopular = isPopular;
            EndsUtcTicks = endsUtcTicks;
            Rarity = rarity;
            Icon = icon;
            GrantEquipment = grantEquipment ??
                Array.Empty<string>();
            GrantCosmetics = grantCosmetics ??
                Array.Empty<string>();
            AlsoIn = alsoIn ?? Array.Empty<ArchiveCategory>();
        }

        public string RarityGlyph =>
            Rarity >= 2 ? "⬡" : Rarity == 1 ? "◆" : "○";

        public bool InCategory(ArchiveCategory category)
        {
            if (category == ArchiveCategory.Populares)
                return IsPopular;
            if (Category == category)
                return true;
            return Array.IndexOf(AlsoIn, category) >= 0;
        }
    }

    /// <summary>
    /// Tienda «Archivo minimalista» v0.7.1: catálogo por datos
    /// sobre los sistemas vivos (CampShop equipo/cosméticos,
    /// cuerpos, nivel de campamento). Una moneda Rat Coin
    /// guardada + premium USD directo en vitrina (sin
    /// pasarela en este bloque: USD no cobra ni concede).
    /// Cuerpos: no se venden, se liberan jugando (canon);
    /// Rat Coin acelera equipo/nivel y paga cosméticos, sin
    /// gacha de poder ni poder exclusivo por USD. Compra
    /// atómica: sin saldo/expirado/bloqueado no toca el
    /// perfil; el llamante guarda tras Bought y avisa si el
    /// guardado falla (patrón BuyCampItem).
    /// </summary>
    public static class ArchiveShop
    {
        /// <summary>Confirmación en Rat Coin ≥300 y en USD.</summary>
        public const int ConfirmThresholdRatCoin = 300;

        private static long Ends(int year, int month, int day) =>
            new DateTime(year, month, day, 23, 59, 59,
                DateTimeKind.Utc).Ticks;

        private static ArchiveItemDef Item(string id,
            ArchiveCategory category, ArchiveItemKind kind,
            string refId, int price, string icon,
            int rarity = 0, bool popular = false,
            bool isNew = false, int compareAt = 0,
            int usdCents = 0, long ends = 0,
            string[] grantEq = null, string[] grantCos = null,
            ArchiveCategory[] alsoIn = null) =>
            new ArchiveItemDef(id, category, kind, refId,
                price, usdCents, compareAt, isNew, popular,
                ends, rarity, icon, grantEq, grantCos, alsoIn);

        private static readonly ReadOnlyCollection<ArchiveItemDef>
            Catalog = new List<ArchiveItemDef>
            {
                // Aspectos (cosméticos sin poder).
                Item("rata-ceniza", ArchiveCategory.Aspectos,
                    ArchiveItemKind.Cosmetic, "rata-ceniza",
                    125, "icon_ui_shop_cosmetic"),
                Item("rata-brasa", ArchiveCategory.Aspectos,
                    ArchiveItemKind.Cosmetic, "rata-brasa",
                    250, "icon_ui_shop_cosmetic",
                    rarity: 1, popular: true),
                Item("rata-velo", ArchiveCategory.Aspectos,
                    ArchiveItemKind.Cosmetic, "rata-velo",
                    375, "icon_ui_shop_cosmetic", rarity: 1),
                Item("rata-archivo", ArchiveCategory.Aspectos,
                    ArchiveItemKind.Cosmetic, "rata-archivo",
                    300, "icon_ui_shop_cosmetic",
                    rarity: 1, isNew: true),
                // Habilidades (equipo permanente acotado).
                Item("pata-ligera", ArchiveCategory.Habilidades,
                    ArchiveItemKind.Equipment, "pata-ligera",
                    250, "icon_ui_shop_upgrade"),
                Item("diente-lima", ArchiveCategory.Habilidades,
                    ArchiveItemKind.Equipment, "diente-lima",
                    300, "icon_ui_shop_upgrade",
                    rarity: 1, popular: true),
                Item("corazon-pequeno",
                    ArchiveCategory.Habilidades,
                    ArchiveItemKind.Equipment, "corazon-pequeno",
                    375, "icon_ui_shop_heal", rarity: 1),
                Item("bolsillo-roto",
                    ArchiveCategory.Habilidades,
                    ArchiveItemKind.Equipment, "bolsillo-roto",
                    450, "icon_ui_shop_chest", rarity: 1),
                Item("hueso-escudo",
                    ArchiveCategory.Habilidades,
                    ArchiveItemKind.Equipment, "hueso-escudo",
                    750, "icon_ui_shop_relic",
                    rarity: 2, popular: true),
                Item("camp-level", ArchiveCategory.Habilidades,
                    ArchiveItemKind.CampLevel, "camp-level",
                    0, "icon_ui_shop_reroll", rarity: 1),
                // Cuerpos: jugando, sin precio.
                Item("cuerpo-rata", ArchiveCategory.Cuerpos,
                    ArchiveItemKind.Body, BodyCatalog.RatId,
                    0, "icon_ui_shop_cosmetic"),
                Item("cuerpo-mara", ArchiveCategory.Cuerpos,
                    ArchiveItemKind.Body, BodyCatalog.MaraId,
                    0, "icon_ui_shop_cosmetic",
                    rarity: 1, popular: true),
                Item("cuerpo-ivo", ArchiveCategory.Cuerpos,
                    ArchiveItemKind.Body, BodyCatalog.IvoId,
                    0, "icon_ui_shop_cosmetic", rarity: 1),
                Item("cuerpo-bruno", ArchiveCategory.Cuerpos,
                    ArchiveItemKind.Body, BodyCatalog.BrunoId,
                    0, "icon_ui_shop_cosmetic", rarity: 1),
                Item("cuerpo-vesperano",
                    ArchiveCategory.Cuerpos,
                    ArchiveItemKind.Body,
                    BodyCatalog.VesperanoId,
                    0, "icon_ui_shop_relic", rarity: 2),
                // Paquetes (oferta = suma real tachada).
                Item("pack-aspectos", ArchiveCategory.Paquetes,
                    ArchiveItemKind.Pack, "pack-aspectos",
                    550, "icon_ui_shop_chest",
                    rarity: 1, popular: true, compareAt: 750,
                    grantCos: new[]
                    {
                        "rata-ceniza", "rata-brasa",
                        "rata-velo",
                    }),
                Item("pack-equipo", ArchiveCategory.Paquetes,
                    ArchiveItemKind.Pack, "pack-equipo",
                    750, "icon_ui_shop_chest",
                    rarity: 2, compareAt: 925,
                    grantEq: new[]
                    {
                        "pata-ligera", "diente-lima",
                        "corazon-pequeno",
                    }),
                Item("pack-inicio", ArchiveCategory.Paquetes,
                    ArchiveItemKind.UsdShowcase, "pack-inicio",
                    0, "icon_ui_shop_chest",
                    rarity: 1, isNew: true, usdCents: 499),
                Item("sin-anuncios", ArchiveCategory.Paquetes,
                    ArchiveItemKind.UsdShowcase, "sin-anuncios",
                    0, "icon_ui_shop_key",
                    rarity: 1, popular: true, usdCents: 299),
                // Tiempo limitado con fecha real de fin.
                Item("rata-campana",
                    ArchiveCategory.TiempoLimitado,
                    ArchiveItemKind.Cosmetic, "rata-campana",
                    375, "icon_ui_shop_cosmetic",
                    rarity: 2, isNew: true,
                    ends: Ends(2026, 12, 31),
                    alsoIn: new[] { ArchiveCategory.Aspectos }),
                Item("pack-temporada",
                    ArchiveCategory.TiempoLimitado,
                    ArchiveItemKind.Pack, "pack-temporada",
                    600, "icon_ui_shop_chest",
                    rarity: 2, isNew: true, compareAt: 750,
                    ends: Ends(2027, 1, 15),
                    grantEq: new[] { "bolsillo-roto" },
                    grantCos: new[] { "rata-archivo" },
                    alsoIn: new[] { ArchiveCategory.Paquetes }),
                // Rat Coin: USD directo vitrina + recompensado.
                Item("monedas-500", ArchiveCategory.RatCoin,
                    ArchiveItemKind.UsdShowcase, "monedas-500",
                    0, "icon_ui_res_coin_banked", usdCents: 99),
                Item("monedas-1500", ArchiveCategory.RatCoin,
                    ArchiveItemKind.UsdShowcase, "monedas-1500",
                    0, "icon_ui_res_coin_banked",
                    rarity: 1, usdCents: 249),
                Item("monedas-4000", ArchiveCategory.RatCoin,
                    ArchiveItemKind.UsdShowcase, "monedas-4000",
                    0, "icon_ui_res_coin_banked",
                    rarity: 2, usdCents: 599),
                Item("recompensado", ArchiveCategory.RatCoin,
                    ArchiveItemKind.RewardedShowcase,
                    "recompensado", 0, "icon_ui_shop_heal",
                    isNew: true),
            }.AsReadOnly();

        public static IReadOnlyList<ArchiveItemDef> All => Catalog;

        public static ArchiveItemDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (ArchiveItemDef item in Catalog)
                if (item.Id == id)
                    return item;
            return null;
        }

        /// <summary>Precio Rat Coin vivo (nivel de campamento
        /// según perfil; 0 si USD/sin precio/máximo).</summary>
        public static int PriceFor(ProfileData profile,
            ArchiveItemDef item)
        {
            if (item == null)
                return 0;
            if (item.Kind == ArchiveItemKind.CampLevel)
            {
                int next = profile != null
                    ? CampShop.NextCampLevelPrice(profile) : -1;
                return next < 0 ? 0 : next;
            }
            return item.PriceRatCoin;
        }

        public static bool IsExpired(ArchiveItemDef item,
            DateTime nowUtc) =>
            item != null && item.EndsUtcTicks > 0 &&
            nowUtc.Ticks > item.EndsUtcTicks;

        public static bool IsOwned(ProfileData profile,
            ArchiveItemDef item)
        {
            if (profile == null || item == null)
                return false;
            switch (item.Kind)
            {
                case ArchiveItemKind.Equipment:
                    return Contains(
                        profile.campEquipmentOwned, item.RefId);
                case ArchiveItemKind.Cosmetic:
                    return Contains(
                        profile.cosmeticsOwned, item.RefId);
                case ArchiveItemKind.Body:
                    return BodyCatalog.IsUnlocked(
                        profile, item.RefId);
                case ArchiveItemKind.CampLevel:
                    return CampShop.NextCampLevelPrice(
                        profile) < 0;
                case ArchiveItemKind.Pack:
                    foreach (string id in item.GrantEquipment)
                        if (!Contains(
                                profile.campEquipmentOwned, id))
                            return false;
                    foreach (string id in item.GrantCosmetics)
                        if (!Contains(
                                profile.cosmeticsOwned, id))
                            return false;
                    return item.GrantEquipment.Length +
                           item.GrantCosmetics.Length > 0;
                default:
                    return false; // USD/recompensado vitrina
            }
        }

        public static bool IsEquipped(ProfileData profile,
            ArchiveItemDef item)
        {
            if (profile == null || item == null)
                return false;
            switch (item.Kind)
            {
                case ArchiveItemKind.Equipment:
                    return Contains(
                        profile.campEquipmentEquipped,
                        item.RefId);
                case ArchiveItemKind.Cosmetic:
                    return profile.cosmeticEquipped ==
                           item.RefId;
                case ArchiveItemKind.Body:
                    return BodyCatalog.SelectedBody(profile)
                               .Id == item.RefId;
                default:
                    return false;
            }
        }

        public static bool NeedsConfirmation(
            ProfileData profile, ArchiveItemDef item)
        {
            if (item == null)
                return false;
            return item.PriceUsdCents > 0 ||
                   PriceFor(profile, item) >=
                   ConfirmThresholdRatCoin;
        }

        /// <summary>Catálogo visible: categoría + filtro +
        /// buscador (nombre ES/EN e id, sin acentos simples).</summary>
        public static List<ArchiveItemDef> ItemsFor(
            ArchiveCategory category, ArchiveFilter filter,
            ProfileData profile, string search,
            DateTime nowUtc)
        {
            var result = new List<ArchiveItemDef>();
            string needle = Normalize(search);
            foreach (ArchiveItemDef item in Catalog)
            {
                if (!item.InCategory(category))
                    continue;
                if (filter == ArchiveFilter.Novedades &&
                    !item.IsNew)
                    continue;
                if (filter == ArchiveFilter.Ofertas &&
                    !(item.CompareAtRatCoin >
                      item.PriceRatCoin &&
                      item.PriceRatCoin > 0))
                    continue;
                if (filter == ArchiveFilter.Poseidos &&
                    !IsOwned(profile, item))
                    continue;
                if (needle.Length > 0 &&
                    !MatchesSearch(item, needle))
                    continue;
                result.Add(item);
            }
            return result;
        }

        private static bool MatchesSearch(
            ArchiveItemDef item, string needle)
        {
            string nameEs = UiStrings.Get(
                "ui.shop.item." + item.Id + ".name", "es");
            string nameEn = UiStrings.Get(
                "ui.shop.item." + item.Id + ".name", "en");
            return Normalize(item.Id).Contains(needle) ||
                   Normalize(nameEs).Contains(needle) ||
                   Normalize(nameEn).Contains(needle);
        }

        private static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            string lower = text.Trim().ToLowerInvariant();
            return lower
                .Replace("á", "a").Replace("é", "e")
                .Replace("í", "i").Replace("ó", "o")
                .Replace("ú", "u").Replace("ñ", "n");
        }

        /// <summary>
        /// Compra con Rat Coin guardado. Atómica: valida
        /// todo antes de cobrar; paquete otorga todo o nada
        /// (lo ya poseído dentro del paquete no se recobra:
        /// el precio del paquete es el del conjunto).
        /// USD/recompensado: vitrina, nunca cobra ni concede
        /// sin pasarela. Cuerpos: Locked (jugando).
        /// </summary>
        public static ArchiveBuyResult TryBuy(
            ProfileData profile, string itemId,
            DateTime nowUtc)
        {
            if (profile == null)
                throw new ArgumentNullException(
                    nameof(profile));
            ArchiveItemDef item = Find(itemId);
            if (item == null)
                return ArchiveBuyResult.UnknownItem;
            profile.Sanitize();
            if (item.Kind == ArchiveItemKind.Body)
                return IsOwned(profile, item)
                    ? ArchiveBuyResult.AlreadyOwned
                    : ArchiveBuyResult.Locked;
            if (item.Kind == ArchiveItemKind.UsdShowcase ||
                item.Kind ==
                ArchiveItemKind.RewardedShowcase)
                return ArchiveBuyResult.UsdShowcase;
            if (IsOwned(profile, item))
                return ArchiveBuyResult.AlreadyOwned;
            if (IsExpired(item, nowUtc))
                return ArchiveBuyResult.Expired;
            int price = PriceFor(profile, item);
            if (price <= 0)
                return ArchiveBuyResult.Locked;
            if (!profile.TrySpendRatCoin(price))
                return ArchiveBuyResult.NotEnoughFunds;
            switch (item.Kind)
            {
                case ArchiveItemKind.Equipment:
                    profile.campEquipmentOwned = AppendUnique(
                        profile.campEquipmentOwned, item.RefId);
                    if (profile.campEquipmentEquipped.Length <
                        CampShop.MaxEquipmentSlots)
                        profile.campEquipmentEquipped =
                            AppendUnique(
                                profile
                                    .campEquipmentEquipped,
                                item.RefId);
                    break;
                case ArchiveItemKind.Cosmetic:
                    profile.cosmeticsOwned = AppendUnique(
                        profile.cosmeticsOwned, item.RefId);
                    profile.cosmeticEquipped = item.RefId;
                    break;
                case ArchiveItemKind.CampLevel:
                    profile.campLevel++;
                    break;
                case ArchiveItemKind.Pack:
                    foreach (string id in item.GrantEquipment)
                    {
                        profile.campEquipmentOwned =
                            AppendUnique(
                                profile.campEquipmentOwned, id);
                        if (profile.campEquipmentEquipped
                                .Length <
                            CampShop.MaxEquipmentSlots)
                            profile.campEquipmentEquipped =
                                AppendUnique(
                                    profile
                                        .campEquipmentEquipped,
                                    id);
                    }
                    foreach (string id in item.GrantCosmetics)
                        profile.cosmeticsOwned = AppendUnique(
                            profile.cosmeticsOwned, id);
                    break;
            }
            profile.Sanitize();
            return ArchiveBuyResult.Bought;
        }

        private static bool Contains(string[] list, string id) =>
            list != null && Array.IndexOf(list, id) >= 0;

        private static string[] AppendUnique(string[] list,
            string id)
        {
            if (Contains(list, id))
                return list ?? Array.Empty<string>();
            var result = new string[(list?.Length ?? 0) + 1];
            if (list != null)
                Array.Copy(list, result, list.Length);
            result[result.Length - 1] = id;
            return result;
        }
    }
}
