using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Phase of a run (or camp between runs).</summary>
    public enum RunPhase
    {
        Camp,
        ChoosingRoom,
        InRoom,
        ChoosingUpgrade,
        Shopping,
        Dead,
        Won,

        /// <summary>Simulated-ad revive offer pending (phase 1
        /// v0.4): the player is down, the world is paused and the
        /// run is not over yet. Derived by RunController; the 0.2
        /// card flow never enters it.</summary>
        Reviving,

        /// <summary>Elección de piso de la Bajada en tarjetas
        /// (Bloque 3): mundo pausado, sin partida o entre
        /// pisos.</summary>
        ChoosingFloor,
    }

    /// <summary>
    /// Pure state machine for one run: graph position, phase transitions,
    /// Rat Coin bag, XP/levels with deterministic 1-of-3 upgrade offers, and
    /// idempotent per-room rewards. Everything here is lost on death;
    /// persistent progress (saved Rat Coin, unlocks) lives in the profile.
    ///
    /// Race rules (review focus): death always wins. Once dead, completing
    /// the room, applying an upgrade, claiming a reward or gaining currency
    /// are harmless no-ops, so a same-frame death + room-clear cannot pay
    /// out or resurrect the run. Double taps are no-ops returning false
    /// everywhere (starting again mid-run, entering a lost branch,
    /// applying an upgrade with no offer open); only ids that do not
    /// exist at all are caller bugs and throw. Ordering contract:
    /// gameplay processes player death before same-frame rewards, so
    /// Die() is what makes those rewards no-ops.
    ///
    /// Rat Coin bag/XP/upgrades live in the shared <see cref="RunEconomy"/>
    /// component (also used by the v0.3 ring state); this class only
    /// adds the card-graph position, the phase machine and the gating.
    /// </summary>
    public sealed class RunState
    {
        private readonly List<int> _visitedNodeIds = new List<int>();
        private readonly ReadOnlyCollection<int> _visitedView;
        private readonly HashSet<int> _claimedRoomRewards = new HashSet<int>();
        private readonly RunEconomy _economy = new RunEconomy(0UL);

        private RunPhase _phaseBeforeUpgrade;

        public RunState()
        {
            _visitedView = _visitedNodeIds.AsReadOnly();
            Phase = RunPhase.Camp;
            CurrentNodeId = -1;
        }

        /// <summary>The shared economy component of this run.
        /// Read-only from outside Core (internal mutators); mutate
        /// through this state's gated wrappers.</summary>
        public RunEconomy Economy => _economy;

        public ulong Seed { get; private set; }
        public RunGraph Graph { get; private set; }
        public int CurrentNodeId { get; private set; }
        public RunPhase Phase { get; private set; }
        public int RatCoinBag => _economy.RatCoinBag;
        public int Level => _economy.Level;
        public int Xp => _economy.Xp;
        public int PendingLevels => _economy.PendingLevels;
        public int RoomsCleared { get; private set; }
        public int ElitesKilled { get; private set; }

        /// <summary>Highest boss phase reached this run (0 = never, 1 or 2).</summary>
        public int BossPhaseReached { get; private set; }

        public IReadOnlyList<int> VisitedNodeIds => _visitedView;
        public IReadOnlyList<string> UpgradeIds => _economy.UpgradeIds;

        /// <summary>The room the player is in (or choosing from), null in camp.</summary>
        public RunNode CurrentNode =>
            Graph == null || CurrentNodeId < 0 ? null : Graph.Nodes[CurrentNodeId];

        /// <summary>Aggregated modifiers from the upgrades applied this run.</summary>
        public RunModifiers Modifiers => _economy.Modifiers;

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
        /// Starts a fresh run from camp (or straight after death/victory,
        /// which is the same clean slate: upgrades, Rat Coin bag and progress of
        /// the previous run are gone). Returns false without touching the
        /// active run when one is already in progress, so a double tap on
        /// "play" can never restart or crash a run. The player starts at
        /// the entry room choosing the first branch.
        /// </summary>
        public bool StartRun(ulong seed)
        {
            if (Phase != RunPhase.Camp && Phase != RunPhase.Dead && Phase != RunPhase.Won)
                return false;
            ResetRunData();
            Seed = seed;
            _economy.Reset(seed);
            Graph = RunGraphGenerator.Generate(seed);
            CurrentNodeId = Graph.EntryId;
            _visitedNodeIds.Add(Graph.EntryId);
            Phase = RunPhase.ChoosingRoom;
            return true;
        }

        /// <summary>
        /// Returns to camp after death or victory, clearing run data.
        /// Callers must read the run summary (seed, rooms, outcome) before
        /// calling this. Returns false while a run is still active.
        /// </summary>
        public bool ReturnToCamp()
        {
            if (Phase == RunPhase.Camp)
                return true;
            if (Phase != RunPhase.Dead && Phase != RunPhase.Won)
                return false;
            ResetRunData();
            Graph = null;
            CurrentNodeId = -1;
            Phase = RunPhase.Camp;
            return true;
        }

        private void ResetRunData()
        {
            _visitedNodeIds.Clear();
            _claimedRoomRewards.Clear();
            _economy.Reset(0UL);
            RoomsCleared = 0;
            ElitesKilled = 0;
            BossPhaseReached = 0;
        }

        /// <summary>Room ids the player may enter now; empty unless choosing.</summary>
        public int[] AvailableNext()
        {
            if (Phase != RunPhase.ChoosingRoom || CurrentNode == null)
                return new int[0];
            return (int[])CurrentNode.Next.Clone();
        }

        /// <summary>
        /// Enters one of the available next rooms. Shops go to the Shopping
        /// phase, everything else to InRoom. Anything else is a harmless
        /// no-op returning false: re-entering the current room, tapping a
        /// lost branch or a room that is not on offer yet, or entering
        /// after death/victory. Only an id that does not exist in the
        /// graph at all throws, because that is a caller bug, not a race.
        /// </summary>
        public bool EnterRoom(int nodeId)
        {
            if (Graph == null)
                return false;
            if (nodeId < 0 || nodeId >= Graph.Nodes.Length)
                throw new ArgumentException(
                    "Room " + nodeId + " does not exist in the run graph.",
                    nameof(nodeId));
            if (Phase != RunPhase.ChoosingRoom)
                return false;
            if (Array.IndexOf(CurrentNode.Next, nodeId) < 0)
                return false;

            CurrentNodeId = nodeId;
            _visitedNodeIds.Add(nodeId);
            Phase = CurrentNode.Kind == RoomKind.Shop ? RunPhase.Shopping : RunPhase.InRoom;
            return true;
        }

        /// <summary>
        /// Marks the current room cleared and moves on: to the upgrade
        /// choice if levels are pending, otherwise to choosing the next
        /// room; clearing the boss wins the run. Returns false when there
        /// is nothing to complete (already completed, dead, in camp), so
        /// death in the same frame as a room clear never double-counts.
        /// </summary>
        public bool CompleteRoom()
        {
            if (Phase != RunPhase.InRoom && Phase != RunPhase.Shopping)
                return false;
            RunNode node = CurrentNode;
            if (node.Kind != RoomKind.Entry)
                RoomsCleared++;
            if (node.Kind == RoomKind.Elite)
                ElitesKilled++;
            if (node.Kind == RoomKind.Boss)
            {
                _economy.ClearPendingLevels();
                Phase = RunPhase.Won;
                return true;
            }
            if (PendingLevels > 0)
            {
                _phaseBeforeUpgrade = RunPhase.ChoosingRoom;
                Phase = RunPhase.ChoosingUpgrade;
            }
            else
            {
                Phase = RunPhase.ChoosingRoom;
            }
            return true;
        }

        /// <summary>
        /// Adds XP and returns the total pending level-up choices. Levels
        /// accumulate; the choice itself happens through
        /// <see cref="OfferUpgrades"/>/<see cref="ApplyUpgrade"/> so the
        /// game can pause safely. No-op in camp or after death/victory.
        /// Saturates instead of overflowing: XP, level and pending
        /// choices can never wrap negative, however large the grant.
        /// </summary>
        public int GainXp(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "XP gain must not be negative.");
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return PendingLevels;
            return _economy.GainXp(amount);
        }

        /// <summary>
        /// The current 1-of-3 upgrade offer for a pending level: three
        /// distinct ids, deterministic from the run seed and offer number,
        /// never a maxed-out upgrade, and avoiding ids offered in the two
        /// previous offers when alternatives exist. Asking again returns
        /// the same offer (no reroll). Entering the choice pauses the run
        /// in ChoosingUpgrade and <see cref="ApplyUpgrade"/> returns to
        /// the previous phase. Empty when no level is pending; if the
        /// whole pool is maxed, pending levels are consumed and the run
        /// resumes instead of getting stuck.
        /// </summary>
        public string[] OfferUpgrades()
        {
            if (PendingLevels <= 0 || Phase == RunPhase.Camp ||
                Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return new string[0];
            string[] offer = _economy.OfferUpgrades();
            if (offer.Length == 0)
            {
                // Whole pool maxed: pending levels were consumed by the
                // economy; resume whatever the choice interrupted.
                if (Phase == RunPhase.ChoosingUpgrade)
                    Phase = _phaseBeforeUpgrade;
                return offer;
            }
            if (Phase != RunPhase.ChoosingUpgrade)
            {
                _phaseBeforeUpgrade = Phase;
                Phase = RunPhase.ChoosingUpgrade;
            }
            return offer;
        }

        /// <summary>
        /// Applies one id from the current offer, consuming a pending
        /// level. Stays in ChoosingUpgrade while more levels are pending,
        /// otherwise returns to the phase the choice interrupted. Returns
        /// false after death/victory (death during the choice wins) and
        /// when no offer is open, so a repeated tap applies an upgrade
        /// only once; an id outside the open offer still throws.
        /// </summary>
        public bool ApplyUpgrade(string upgradeId)
        {
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return false;
            if (!_economy.ApplyUpgrade(upgradeId))
                return false;
            if (PendingLevels <= 0)
                Phase = _phaseBeforeUpgrade;
            return true;
        }

        /// <summary>
        /// Applies a minor upgrade granted directly by a chest or bought
        /// in a shop (design section 8/9), outside the level-up 1-of-3
        /// offer: it neither consumes a pending level nor opens a choice.
        /// Returns false in camp, after death/victory (death wins) and
        /// when the upgrade is already at its stack cap, so a double tap
        /// or a maxed reward never applies twice. An unknown id throws:
        /// that is a caller bug, not a race.
        /// </summary>
        public bool ApplyMinorUpgrade(string upgradeId)
        {
            if (UpgradePool.Find(upgradeId) == null)
                throw new ArgumentException(
                    "Unknown upgrade id: " + (upgradeId ?? "<null>"),
                    nameof(upgradeId));
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead ||
                Phase == RunPhase.Won)
                return false;
            return _economy.ApplyMinorUpgrade(upgradeId);
        }

        /// <summary>
        /// Adds Rat Coin to the bag, saturating at <see cref="int.MaxValue"/> instead
        /// of wrapping negative. No-op in camp or after death/victory.
        /// </summary>
        public void GainRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin gain must not be negative.");
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return;
            _economy.GainRatCoin(amount);
        }

        /// <summary>
        /// Spends Rat Coin from the bag if funds allow. Returns false without changing
        /// anything when funds are insufficient or the run is over;
        /// the balance can never go negative.
        /// </summary>
        public bool SpendRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin spend must not be negative.");
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return false;
            return _economy.SpendRatCoin(amount);
        }

        /// <summary>
        /// Claims the current room's reward exactly once (chest, elite
        /// loot, boss reward after victory). Re-claiming, claiming another
        /// room's reward, or claiming after death returns false, so
        /// double taps and re-entry can never pay twice.
        /// </summary>
        public bool TryClaimRoomReward(int nodeId)
        {
            if (Phase == RunPhase.Won)
                return nodeId == Graph.BossId && _claimedRoomRewards.Add(nodeId);
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead)
                return false;
            if (nodeId != CurrentNodeId || CurrentNode.Kind == RoomKind.Entry)
                return false;
            return _claimedRoomRewards.Add(nodeId);
        }

        /// <summary>
        /// Records the boss phase reached (1 or 2) for the summary.
        /// Monotonic: reporting an earlier phase never lowers it.
        /// Returns false outside the boss room.
        /// </summary>
        public bool RecordBossPhaseReached(int phase)
        {
            if (phase < 1 || phase > 2)
                throw new ArgumentOutOfRangeException(
                    nameof(phase), "Boss phase must be 1 or 2.");
            if (CurrentNode == null || CurrentNode.Kind != RoomKind.Boss)
                return false;
            if (phase > BossPhaseReached)
                BossPhaseReached = phase;
            return true;
        }

        /// <summary>
        /// Ends the run in death from any active phase, including mid
        /// upgrade choice or shopping. No-op in camp, after victory, or
        /// when already dead.
        /// </summary>
        public void Die()
        {
            if (Phase == RunPhase.Camp || Phase == RunPhase.Dead || Phase == RunPhase.Won)
                return;
            _economy.DiscardOpenOffer();
            Phase = RunPhase.Dead;
        }

        /// <summary>
        /// Wins the run from inside the boss room (including while a
        /// level-up choice is open there). Leaves exactly the same
        /// outcome as clearing the boss room with
        /// <see cref="CompleteRoom"/>: the boss room counts as cleared
        /// once and no pending level is left hanging. Returns false
        /// anywhere else, including when already won.
        /// </summary>
        public bool Win()
        {
            if (CurrentNode == null || CurrentNode.Kind != RoomKind.Boss)
                return false;
            if (Phase != RunPhase.InRoom && Phase != RunPhase.ChoosingUpgrade)
                return false;
            RoomsCleared++;
            _economy.ClearPendingLevels();
            Phase = RunPhase.Won;
            return true;
        }
    }
}
