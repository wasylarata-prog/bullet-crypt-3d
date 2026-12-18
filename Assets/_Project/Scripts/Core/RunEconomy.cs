using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Shared in-run economy, extracted from <see cref="RunState"/> for
    /// the v0.3 ring (correction round, important 2): Rat Coin bag,
    /// XP/levels
    /// and deterministic 1-of-3 upgrade offers, with no phase machine and
    /// no graph. <see cref="RunState"/> (0.2 card flow) and
    /// <see cref="RingState"/> (0.3 ring) each own one instance and gate
    /// it with their own phase rules (camp/death/victory), so the ring
    /// never generates a v1 graph and there is no second economy to keep
    /// in sync. On death half the bag is lost and half is banked
    /// (Economy.SettleBag); persistent progress (saved Rat Coin,
    /// unlocks) lives in the profile and death never touches it.
    ///
    /// Every mutator (and the constructor) is internal: outside Core
    /// the economy is read-only, and gameplay mutates it exclusively
    /// through the gated wrappers of the owning state
    /// (<see cref="RunState"/>/<see cref="RingState"/>). EditMode tests
    /// reach the mutators via InternalsVisibleTo.
    ///
    /// This component does not decide when gains are legal: callers must
    /// gate death first. The ordering contract for gameplay is to process
    /// player death before any same-frame enemy death, reward or claim;
    /// once the owning state is dead its wrappers make every gain a
    /// no-op, but a reward already paid before death was processed
    /// cannot be retroactively undone.
    /// </summary>
    public sealed class RunEconomy
    {
        private readonly List<string> _upgradeIds = new List<string>();
        private readonly ReadOnlyCollection<string> _upgradeView;
        private readonly List<string[]> _recentOffers = new List<string[]>();

        private string[] _currentOffer;
        private int _offerCounter;
        // Bloque 4: contexto de build para oferta
        // sinergia/pivote/supervivencia y descarte gratuito.
        private WeaponInstance[] _buildWeapons =
            new WeaponInstance[0];
        private readonly HashSet<string> _discarded =
            new HashSet<string>();
        private bool _discardUsed;

        public void SetBuildContext(
            IReadOnlyList<WeaponInstance> equipped)
        {
            _buildWeapons = equipped == null
                ? new WeaponInstance[0]
                : new List<WeaponInstance>(equipped).ToArray();
        }

        public bool DiscardUsed => _discardUsed;

        public string DiscardedUpgradeId
        {
            get
            {
                foreach (string id in _discarded)
                    return id;
                return null;
            }
        }

        /// <summary>Restaura descarte persistido al reanudar:
        /// usado sigue usado y la descartada no reaparece.</summary>
        public void RestoreDiscard(bool used, string upgradeId)
        {
            _discardUsed = used;
            _discarded.Clear();
            if (!string.IsNullOrEmpty(upgradeId))
                _discarded.Add(upgradeId);
        }

        /// <summary>Descarte gratuito una vez por bajada:
        /// retira esa mejora del pool y regenera la oferta.</summary>
        public bool DiscardUpgrade(string upgradeId)
        {
            if (_discardUsed || _currentOffer == null ||
                upgradeId == null ||
                Array.IndexOf(_currentOffer, upgradeId) < 0)
                return false;
            _discardUsed = true;
            _discarded.Add(upgradeId);
            _offerCounter++;
            _currentOffer = GenerateOffer(_offerCounter,
                _recentOffers);
            return _currentOffer != null;
        }

        internal RunEconomy(ulong seed)
        {
            _upgradeView = _upgradeIds.AsReadOnly();
            Reset(seed);
        }

        /// <summary>Run seed the upgrade offers are derived from.</summary>
        public ulong Seed { get; private set; }

        /// <summary>Rat Coin in the at-risk bag right now (after
        /// spending). This is what death halves.</summary>
        public int RatCoinBag { get; private set; }

        /// <summary>Total Rat Coin collected this run (gross gains,
        /// before spending), for the run summary.</summary>
        public int RatCoinCollected { get; private set; }

        /// <summary>Total Rat Coin spent from the bag this run
        /// (shop), for the run summary. Collected - spent = bag,
        /// barring saturation at int.MaxValue.</summary>
        public int RatCoinSpent { get; private set; }

        /// <summary>Llaves de secreto en la bolsa (fase 2 v0.4):
        /// abren un muro agrietado sin disparar; se pierden al
        /// terminar la partida como todo lo de la bajada.</summary>
        public int Keys { get; private set; }

        public int Level { get; private set; }
        public int Xp { get; private set; }
        public int PendingLevels { get; private set; }

        /// <summary>Upgrade ids applied this run, in application order
        /// (repeats are stacks).</summary>
        public IReadOnlyList<string> UpgradeIds => _upgradeView;

        /// <summary>Aggregated modifiers from the upgrades applied.</summary>
        public RunModifiers Modifiers => RunModifiers.FromUpgrades(_upgradeIds);

        /// <summary>True while a 1-of-3 offer is open awaiting a choice.</summary>
        public bool HasOpenOffer => _currentOffer != null;

        public int OfferCounter => _offerCounter;

        /// <summary>Restaura la economía de un snapshot de
        /// reanudación (misma semilla: ofertas deterministas
        /// continúan donde iban, sin reroll).</summary>
        internal void RestoreSnapshot(int bag, int collected,
            int spent, int keys, int level, int xp,
            int pendingLevels, int offerCounter,
            string[] upgradeIds)
        {
            RatCoinBag = Math.Max(0, bag);
            RatCoinCollected = Math.Max(0, collected);
            RatCoinSpent = Math.Max(0, spent);
            Keys = Math.Max(0, keys);
            Level = Math.Max(1, level);
            Xp = Math.Max(0, xp);
            PendingLevels = Math.Max(0, pendingLevels);
            _offerCounter = Math.Max(0, offerCounter);
            _currentOffer = null;
            _upgradeIds.Clear();
            if (upgradeIds != null)
                foreach (string id in upgradeIds)
                    if (!string.IsNullOrEmpty(id) &&
                        UpgradePool.Find(id) != null)
                        _upgradeIds.Add(id);
        }

        /// <summary>Clears all run economy and reseeds the offers.</summary>
        internal void Reset(ulong seed)
        {
            Seed = seed;
            _upgradeIds.Clear();
            _recentOffers.Clear();
            _discarded.Clear();
            _discardUsed = false;
            _currentOffer = null;
            _offerCounter = 0;
            RatCoinBag = 0;
            RatCoinCollected = 0;
            RatCoinSpent = 0;
            Keys = 0;
            Level = 1;
            Xp = 0;
            PendingLevels = 0;
        }

        /// <summary>
        /// XP needed to go from <paramref name="level"/> to the next.
        /// Saturates at <see cref="int.MaxValue"/> instead of wrapping
        /// negative at absurd levels.
        /// </summary>
        public static int XpToNextLevel(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(level), "Level must be at least 1.");
            long need = 30L + (level - 1L) * 20L;
            return need > int.MaxValue ? int.MaxValue : (int)need;
        }

        /// <summary>
        /// Adds XP and returns the total pending level-up choices. Levels
        /// accumulate; the choice itself happens through
        /// <see cref="OfferUpgrades"/>/<see cref="ApplyUpgrade"/> so the
        /// game can pause safely. Saturates instead of overflowing: XP,
        /// level and pending choices can never wrap negative, however
        /// large the grant. The caller gates camp/death/victory.
        /// </summary>
        internal int GainXp(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "XP gain must not be negative.");
            long total = (long)Xp + amount;
            while (Level < int.MaxValue && total >= XpToNextLevel(Level))
            {
                total -= XpToNextLevel(Level);
                Level++;
                if (PendingLevels < int.MaxValue)
                    PendingLevels++;
            }
            Xp = total > int.MaxValue ? int.MaxValue : (int)total;
            return PendingLevels;
        }

        /// <summary>
        /// The current 1-of-3 upgrade offer for a pending level: three
        /// distinct ids, deterministic from the run seed and offer number,
        /// never a maxed-out upgrade, and avoiding ids offered in the two
        /// previous offers when alternatives exist. Asking again returns
        /// the same offer (no reroll). Empty when no level is pending; if
        /// the whole pool is maxed, pending levels are consumed instead
        /// of getting stuck. Opening/closing the choice UI and pausing
        /// the world is the caller's job.
        /// </summary>
        internal string[] OfferUpgrades()
        {
            if (PendingLevels <= 0)
                return new string[0];
            if (_currentOffer != null)
                return (string[])_currentOffer.Clone();

            string[] offer = GenerateOffer(_offerCounter, _recentOffers);
            if (offer == null)
            {
                // Pool agotado sin oferta abierta: se consumen los
                // niveles en vez de dejar la elección colgada.
                PendingLevels = 0;
                return new string[0];
            }
            _currentOffer = offer;
            return (string[])_currentOffer.Clone();
        }

        /// <summary>
        /// Genera una terna candidata SIN mutar estado (corrección
        /// fase 2: reroll atómico): null si el pool está agotado
        /// (todo al máximo). El llamante decide si la candidata se
        /// confirma (oferta nueva / reroll cobrado) o se descarta
        /// sin dejar rastro en oferta, contador ni recientes.
        /// </summary>
        private string[] GenerateOffer(int offerCounter,
            List<string[]> recentOffers)
        {
            var eligible = new List<UpgradeDef>();
            foreach (UpgradeDef def in UpgradePool.All)
                if (CountStacks(def.Id) < def.MaxStacks &&
                    !_discarded.Contains(def.Id))
                    eligible.Add(def);

            if (eligible.Count == 0)
                return null;
            // Bloque 4: sinergia/pivote/supervivencia (maldición
            // solo tercera). Sin contexto de build, terna
            // clásica determinista de abajo.
            if (_buildWeapons.Length > 0)
            {
                var excluded = new List<string>(_discarded);
                foreach (string[] past in recentOffers)
                    foreach (string id in past)
                        if (!excluded.Contains(id) &&
                            eligible.Count > 6)
                            excluded.Add(id);
                string[] built = OfferBuilder.Build(
                    RunGraphGenerator.DeriveSubSeed(Seed,
                        RunGraphGenerator.PurposeUpgrades),
                    offerCounter, _buildWeapons, _upgradeIds,
                    excluded);
                if (built.Length > 0)
                    return built;
            }

            var recent = new HashSet<string>();
            foreach (string[] past in recentOffers)
                foreach (string id in past)
                    recent.Add(id);
            var fresh = new List<UpgradeDef>();
            foreach (UpgradeDef def in eligible)
                if (!recent.Contains(def.Id))
                    fresh.Add(def);
            List<UpgradeDef> candidates = fresh.Count >= 3 ? fresh : eligible;

            var rng = new SplitMix64(
                RunGraphGenerator.DeriveSubSeed(Seed, RunGraphGenerator.PurposeUpgrades) ^
                ((ulong)offerCounter * 0x9E3779B97F4A7C15UL));
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                UpgradeDef swap = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = swap;
            }

            int take = Math.Min(3, candidates.Count);
            var offer = new string[take];
            for (int i = 0; i < take; i++)
                offer[i] = candidates[i].Id;
            return offer;
        }

        /// <summary>
        /// Applies one id from the open offer, consuming a pending level.
        /// Returns false when no offer is open, so a repeated tap applies
        /// an upgrade only once; an id outside the open offer throws,
        /// because that is a caller bug, not a race. The caller gates
        /// death/victory before calling.
        /// </summary>
        internal bool ApplyUpgrade(string upgradeId)
        {
            if (_currentOffer == null)
                return false;
            if (upgradeId == null || Array.IndexOf(_currentOffer, upgradeId) < 0)
                throw new ArgumentException(
                    "Upgrade '" + (upgradeId ?? "<null>") + "' is not in the current offer.",
                    nameof(upgradeId));

            _upgradeIds.Add(upgradeId);
            PendingLevels--;
            _recentOffers.Add(_currentOffer);
            if (_recentOffers.Count > 2)
                _recentOffers.RemoveAt(0);
            _offerCounter++;
            _currentOffer = null;
            return true;
        }

        /// <summary>
        /// Applies a minor upgrade granted directly by a chest, a secret
        /// or bought in a shop, outside the level-up 1-of-3 offer: it
        /// neither consumes a pending level nor opens a choice. Returns
        /// false when the upgrade is already at its stack cap, so a
        /// double tap or a maxed reward never applies twice. An unknown
        /// id throws: that is a caller bug, not a race. The caller gates
        /// death/victory before calling.
        /// </summary>
        internal bool ApplyMinorUpgrade(string upgradeId)
        {
            UpgradeDef def = UpgradePool.Find(upgradeId);
            if (def == null)
                throw new ArgumentException(
                    "Unknown upgrade id: " + (upgradeId ?? "<null>"),
                    nameof(upgradeId));
            if (CountStacks(upgradeId) >= def.MaxStacks)
                return false;
            _upgradeIds.Add(upgradeId);
            return true;
        }

        /// <summary>
        /// Adds Rat Coin to the bag (and to the collected total),
        /// saturating at <see cref="int.MaxValue"/> instead of
        /// wrapping negative. The caller gates camp/death/victory.
        /// </summary>
        internal void GainRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin gain must not be negative.");
            RatCoinBag = SaturatingAdd(RatCoinBag, amount);
            RatCoinCollected = SaturatingAdd(RatCoinCollected, amount);
        }

        private static int SaturatingAdd(int value, int amount)
        {
            long total = (long)value + amount;
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        /// <summary>
        /// Spends Rat Coin from the bag if funds allow, counting it
        /// in the spent total. Returns false without changing
        /// anything when funds are insufficient; the bag can never
        /// go negative. The caller gates camp/death/victory.
        /// </summary>
        internal bool SpendRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin spend must not be negative.");
            if (amount > RatCoinBag)
                return false;
            RatCoinBag -= amount;
            RatCoinSpent = SaturatingAdd(RatCoinSpent, amount);
            return true;
        }

        /// <summary>
        /// Discards the open offer without consuming pending levels
        /// (the death path: the choice dies with the player).
        /// </summary>
        internal void DiscardOpenOffer()
        {
            _currentOffer = null;
        }

        /// <summary>
        /// Añade una llave si no se alcanzó el techo
        /// (<see cref="Economy.MaxKeys"/>). False en el techo, para
        /// que la tienda no cobre por una llave que no cabe.
        /// </summary>
        internal bool AddKey()
        {
            if (Keys >= Economy.MaxKeys)
                return false;
            Keys++;
            return true;
        }

        /// <summary>Consume una llave; false si no hay ninguna.</summary>
        internal bool SpendKey()
        {
            if (Keys <= 0)
                return false;
            Keys--;
            return true;
        }

        /// <summary>
        /// Reroll de la oferta 1-de-3 abierta (fase 2 v0.4):
        /// descarta la terna actual y genera otra distinta sin
        /// consumir el nivel pendiente. Atómico (corrección fase
        /// 2): la candidata se genera sin mutar y solo se confirma
        /// si es una terna distinta; si el pool no da otra (pool
        /// ≤5 con la misma terna, o pool agotado) devuelve false
        /// con oferta, contador, recientes y niveles intactos —
        /// sin reroll gratis repetible, sin consumir niveles y
        /// con la elección actual sigue abierta y elegible. El
        /// llamante cobra solo si esto devuelve true, así sin
        /// elección pendiente nunca se cobra. Al confirmarse, la
        /// terna descartada entra en las recientes para no
        /// reofrecerla de inmediato.
        /// </summary>
        internal bool RerollOffer()
        {
            if (_currentOffer == null || PendingLevels <= 0)
                return false;
            string[] discarded = _currentOffer;
            var candidateRecent = new List<string[]>(_recentOffers)
            {
                discarded,
            };
            if (candidateRecent.Count > 2)
                candidateRecent.RemoveAt(0);
            string[] next = GenerateOffer(
                _offerCounter + 1, candidateRecent);
            if (next == null)
                return false; // Pool agotado: nada mutado.
            bool same = next.Length == discarded.Length;
            if (same)
            {
                foreach (string id in next)
                    if (Array.IndexOf(discarded, id) < 0)
                        same = false;
            }
            if (same)
                return false; // Misma terna: nada mutado ni cobrado.
            _recentOffers.Clear();
            _recentOffers.AddRange(candidateRecent);
            _offerCounter++;
            _currentOffer = next;
            return true;
        }

        /// <summary>
        /// Discards the open offer and all pending levels (the victory
        /// path: no level-up choice is left hanging over the summary).
        /// </summary>
        internal void ClearPendingLevels()
        {
            _currentOffer = null;
            PendingLevels = 0;
        }

        private int CountStacks(string upgradeId)
        {
            int count = 0;
            foreach (string id in _upgradeIds)
                if (id == upgradeId)
                    count++;
            return count;
        }
    }
}
