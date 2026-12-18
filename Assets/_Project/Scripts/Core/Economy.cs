using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Liquidación de la bolsa de Rat Coin al cerrar una partida
    /// (fase 1 v0.4): cuánto llevaba la bolsa, cuánto se pierde y
    /// cuánto pasa al Rat Coin guardado del campamento.
    /// </summary>
    public struct RatCoinSettlement
    {
        public int Bag;
        public int Lost;
        public int Banked;
    }

    /// <summary>
    /// Economía Rat Coin (moneda única visible, fase 1 v0.4):
    /// la bolsa se recoge y se gasta durante la bajada y está en
    /// riesgo; el Rat Coin guardado vive en el perfil/campamento y
    /// la muerte nunca lo toca. Al morir se pierde la mitad de la
    /// bolsa que queda al morir (tras gastar en tienda) y la otra
    /// mitad pasa a guardado; al ganar/salir vivo pasa la bolsa
    /// entera. Ya no hay pago por progreso al terminar: lo que se
    /// guarda es lo recogido (enemigos, cámaras, cofres, secretos
    /// y jefe; las misiones serán la fuente principal en fase 3).
    /// Los rolls toman el RNG con semilla del llamante (sub-semilla
    /// de botín) para que la partida sea reproducible.
    /// </summary>
    public static class Economy
    {
        // Precios de la tienda de la cripta (bolsa, fase 2 v0.4,
        // escala económica B decidida por Alvaro: ingreso alto de
        // la fase 1 intacto y precios ~2,5x la propuesta inicial):
        // supervivencia y decisiones de la bajada, nada
        // permanente. La mejora menor de la tienda vieja (40)
        // desaparece: las mejoras llegan por nivel/cofre/secreto
        // y el reroll da control sobre ellas. Balance a probar
        // en el Tecno.
        public const int HealPrice = 50;
        public const int RerollPrice = 40;
        public const int KeyPrice = 60;
        public const int OneHitShieldPrice = 75;

        /// <summary>Techo de llaves de secreto en la bolsa: atajo
        /// pagado, nunca acopio para abrir todos los secretos.</summary>
        public const int MaxKeys = 3;

        /// <summary>
        /// Precio del arma de la bajada según el arma ofrecida
        /// (rango escala B 110-175): la rápida es la barata, la
        /// escopeta la cara por daño en área y el cuerpo a cuerpo
        /// queda en medio por riesgo. Id desconocido lanza: es un
        /// error del llamante, no un precio por defecto.
        /// </summary>
        public static int WeaponPriceFor(string weaponId)
        {
            switch (weaponId)
            {
                case "rapid": return 110;
                case "melee": return 140;
                case "shotgun": return 150;
                default:
                    // Bloque 4: precio por rareza (común 110);
                    // reliquias nunca en tienda.
                    WeaponDef def = WeaponCatalog.Find(weaponId);
                    if (def != null && !def.IsRelic)
                        return WeaponCatalog.PriceFor(
                            WeaponRarity.Comun);
                    throw new ArgumentException(
                        "Arma sin precio de tienda: " +
                        (weaponId ?? "<null>"), nameof(weaponId));
            }
        }

        /// <summary>Precio por rareza escala B: común 110,
        /// rara 150, épica 175. Reliquia: lanza (nunca tienda).</summary>
        public static int WeaponPriceFor(string weaponId,
            WeaponRarity rarity)
        {
            WeaponDef def = WeaponCatalog.Find(weaponId);
            if (def == null || def.IsRelic ||
                rarity == WeaponRarity.Reliquia)
                throw new ArgumentException(
                    "Arma sin precio de tienda: " +
                    (weaponId ?? "<null>"), nameof(weaponId));
            return WeaponCatalog.PriceFor(rarity);
        }

        public static int ScrapValueFor(WeaponRarity rarity) =>
            WeaponCatalog.ScrapValue(rarity);

        /// <summary>
        /// Precio final en la cripta con la mejora de campamento:
        /// nivel 1 = -10%, nivel 2 = -20% (redondeo hacia abajo,
        /// mínimo 1). Niveles fuera de rango se acotan.
        /// </summary>
        public static int CryptPrice(int basePrice, int campLevel)
        {
            if (basePrice < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(basePrice), "Precio negativo.");
            int level = campLevel < 0 ? 0
                : campLevel > CampShop.MaxCampLevel
                    ? CampShop.MaxCampLevel : campLevel;
            int price = basePrice * (100 - 10 * level) / 100;
            return price < 1 && basePrice > 0 ? 1 : price;
        }

        // Drops enemigos a la bolsa (fase 1: poco; las misiones de
        // la fase 3 serán la fuente principal). Sin botín físico
        // todavía: suma a la bolsa al morir el enemigo.
        public const int NormalEnemyDropMin = 1;
        public const int NormalEnemyDropMax = 3;
        public const int EliteEnemyDropMin = 15;
        public const int EliteEnemyDropMax = 25;
        public const int BossRatCoinDrop = 50;

        /// <summary>
        /// Liquida la bolsa al cerrar la partida. Victoria/salir
        /// vivo: se guarda entera, sin pérdida. Muerte: se pierde
        /// la mitad redondeando a favor del jugador — se pierde
        /// floor(bolsa/2) y se guarda el resto, así con bolsa impar
        /// la moneda suelta se queda con el jugador (5 → pierde 2,
        /// guarda 3; 1 → pierde 0, guarda 1). Lo ya guardado en el
        /// perfil no entra aquí y queda intacto.
        /// </summary>
        public static RatCoinSettlement SettleBag(int bag, bool won)
        {
            if (bag < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(bag), "Rat Coin bag must not be negative.");
            int lost = won ? 0 : bag / 2;
            return new RatCoinSettlement
            {
                Bag = bag,
                Lost = lost,
                Banked = bag - lost,
            };
        }

        /// <summary>
        /// Rango inclusivo de Rat Coin que suelta un enemigo al
        /// morir. Sin recompensa (invocados del jefe, híbridos de
        /// tañido) suelta 0: sin farmeo.
        /// </summary>
        public static void EnemyDropRange(
            bool isElite, bool grantsReward, out int min, out int max)
        {
            if (!grantsReward)
            {
                min = 0;
                max = 0;
            }
            else if (isElite)
            {
                min = EliteEnemyDropMin;
                max = EliteEnemyDropMax;
            }
            else
            {
                min = NormalEnemyDropMin;
                max = NormalEnemyDropMax;
            }
        }

        /// <summary>Roll del drop de un enemigo; rango cero no
        /// consume el RNG.</summary>
        public static int RollEnemyDrop(
            bool isElite, bool grantsReward, ref SplitMix64 rng)
        {
            EnemyDropRange(isElite, grantsReward, out int min, out int max);
            return RollInRange(min, max, ref rng);
        }

        /// <summary>
        /// Rango inclusivo de Rat Coin a la bolsa por limpiar una
        /// sala del flujo de tarjetas 0.2 (el Anillo usa los rangos
        /// de GameBalance por rol de cámara).
        /// </summary>
        public static void BagRewardRange(RoomKind kind, out int min, out int max)
        {
            switch (kind)
            {
                case RoomKind.Combat:
                    min = 8; max = 14;
                    break;
                case RoomKind.Chest:
                    min = 15; max = 25;
                    break;
                case RoomKind.Elite:
                    min = 20; max = 30;
                    break;
                case RoomKind.Entry:
                case RoomKind.Shop:
                case RoomKind.Rest:
                case RoomKind.Boss:
                    // El jefe suelta BossRatCoinDrop al ganar, no
                    // recompensa de sala.
                    min = 0; max = 0;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(kind), "Undefined room kind " + (int)kind + ".");
            }
        }

        /// <summary>
        /// Roll de recompensa de sala a la bolsa. Los tipos con
        /// rango cero devuelven 0 sin consumir el RNG.
        /// </summary>
        public static int RollBagReward(RoomKind kind, ref SplitMix64 rng)
        {
            BagRewardRange(kind, out int min, out int max);
            return RollInRange(min, max, ref rng);
        }

        private static int RollInRange(int min, int max, ref SplitMix64 rng)
        {
            if (max <= min)
                return min;
            return min + rng.NextInt(max - min + 1);
        }
    }
}
