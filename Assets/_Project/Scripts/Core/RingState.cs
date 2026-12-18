using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Phase of a ring run.</summary>
    public enum RingPhase
    {
        Exploring,
        Encounter,
        BossEncounter,
        Dead,
        Won,
    }

    /// <summary>Events raised by the toll clock in one update. Flags, so a
    /// long frame can report warning and toll together.</summary>
    [Flags]
    public enum RingTollEvent
    {
        None = 0,
        WarningStarted = 1,
        Tolled = 2,
        AgitationEnded = 4,
    }

    /// <summary>
    /// Pure exploration state of one ring run (B2): seals, cleared and
    /// visited chambers, discovered secrets, fog, tolls and the active
    /// encounter. Rat Coin bag/XP/upgrades live in the shared
    /// <see cref="RunEconomy"/> component (<see cref="Economy"/>), the
    /// same one <see cref="RunState"/> uses for the 0.2 card flow: the
    /// ring never generates a v1 graph and there is no second phase
    /// machine. This state decides what may be claimed, exactly once,
    /// and gates every economy gain behind being alive.
    ///
    /// Race rules, same as the 0.2 state: death always wins. Once dead,
    /// completing an encounter, claiming a seal/service/secret, opening
    /// the center door, gaining currency/XP or winning are harmless
    /// no-ops. Double taps return false everywhere; only ids that do
    /// not exist at all are caller bugs and throw.
    ///
    /// Ordering contract (important 5): gameplay processes player death
    /// BEFORE same-frame enemy deaths, encounter completion, claims and
    /// rewards. <see cref="Die"/> is what makes those later calls
    /// no-ops; a reward processed before death in the same frame
    /// legitimately pays and cannot be retroactively undone, so the
    /// frame order is part of the contract, not an implementation
    /// detail. The same applies to victory: death processed first
    /// prevents <see cref="Win"/>.
    /// </summary>
    public sealed class RingState
    {
        // Toll rules (design v0.3): every 50s, 2s warning, 12s of
        // agitation at +15% speed, at most 2 reward-less hybrids and at
        // most one toll spawn per chamber, so farming is impossible.
        public const float TollIntervalSeconds = 50f;
        public const float TollWarningSeconds = 2f;
        public const float TollAgitationSeconds = 12f;
        public const float TollSpeedMultiplier = 1.15f;
        public const int MaxTollSpawnsPerChamber = 2;

        private readonly HashSet<int> _discoveredAreas = new HashSet<int>();
        private readonly HashSet<int> _visitedChambers = new HashSet<int>();
        private readonly HashSet<int> _clearedChambers = new HashSet<int>();
        private readonly HashSet<int> _claimedSeals = new HashSet<int>();
        private readonly HashSet<int> _claimedServices = new HashSet<int>();
        private readonly HashSet<int> _discoveredSecrets = new HashSet<int>();
        private readonly HashSet<int> _claimedSecretRewards = new HashSet<int>();
        private readonly HashSet<int> _tollSpawnedChambers = new HashSet<int>();

        private readonly ReviveOffer _revive = new ReviveOffer();
        private float _secondsUntilToll = TollIntervalSeconds;
        private float _agitationRemaining;
        private bool _tollWarned;
        private bool _bossRewardClaimed;
        private bool _maraSoulClaimed;
        private readonly HashSet<int> _miniBossRewards =
            new HashSet<int>();
        private readonly HashSet<int> _shortcuts =
            new HashSet<int>();

        public RingState(RingMap map, bool maraSoulPending = false)
            : this(map, maraSoulPending, null, 0, false)
        {
        }

        /// <summary>Bajada: estado de un piso heredando bolsa/
        /// XP/mejoras, sellos de la bajada y revivir ya usado
        /// del piso anterior (la bajada es una partida, el
        /// piso solo cambia el mapa).</summary>
        public RingState(RingMap map, bool maraSoulPending,
            RunEconomy economy, int sealsObtained,
            bool reviveUsed)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            MaraSoulPending = maraSoulPending;
            Economy = economy ?? new RunEconomy(map.Seed);
            SealsObtained = Math.Max(0, sealsObtained);
            if (reviveUsed)
                _revive.MarkUsed();
            Phase = RingPhase.Exploring;
            ActiveEncounterChamberId = -1;
            _discoveredAreas.Add(map.CenterAreaId);
            _discoveredAreas.Add(map.EntryAreaId);
            if (map.IsDescentFloor)
            {
                // Entrada segura: nace limpia y visitada, su
                // salida abierta; el resto tras rejas.
                _clearedChambers.Add(0);
                _visitedChambers.Add(0);
                _discoveredAreas.Add(map.Chambers[0].AreaId);
            }
        }

        /// <summary>Starts a fresh ring run from a seed.</summary>
        public static RingState NewRun(ulong seed,
            bool maraSoulPending = false)
        {
            return new RingState(RingMapGenerator.Generate(seed),
                maraSoulPending);
        }

        public RingMap Map { get; }

        /// <summary>Shared Rat Coin bag/XP/upgrade component of this run,
        /// seeded from the ring seed so offers are deterministic.
        /// Read-only from outside Core: its mutators are internal, so
        /// gameplay mutates only through this state's gated wrappers.</summary>
        public RunEconomy Economy { get; }

        public RingPhase Phase { get; private set; }
        public int SealsObtained { get; private set; }
        public int ChambersCleared => _clearedChambers.Count;
        public int ElitesKilled { get; private set; }
        public int SecretsFound => _discoveredSecrets.Count;
        public int TollCount { get; private set; }

        /// <summary>Chamber of the active encounter, or -1.</summary>
        public int ActiveEncounterChamberId { get; private set; }

        public bool CenterDoorOpened { get; private set; }

        /// <summary>Misión principal (fase 5): el alma de Mara
        /// sigue atrapada en esta bajada porque el perfil aún no
        /// la ha liberado. Al liberarla, el perfil la guarda al
        /// momento y las siguientes bajadas nacen sin alma.</summary>
        public bool MaraSoulPending { get; }

        /// <summary>Alma de Mara ya liberada en esta bajada:
        /// reclamable una sola vez, el pago no se repite.</summary>
        public bool MaraSoulClaimedThisRun => _maraSoulClaimed;

        /// <summary>Cámara de sello que guarda el alma de Mara
        /// (BodyCatalog.MaraSoulChamber), o -1 sin mapa válido.</summary>
        public int MaraSoulChamberId
        {
            get
            {
                RingChamber chamber =
                    BodyCatalog.MaraSoulChamber(Map);
                return chamber != null ? chamber.Id : -1;
            }
        }

        /// <summary>
        /// Libera el alma de Mara con USAR tras limpiar su cámara
        /// de sello (élite guardián incluido), exactamente una
        /// vez. Sin misión pendiente, antes de limpiar, en otra
        /// cámara, a doble toque o tras morir devuelve false y
        /// no paga nada: la muerte del mismo frame gana, como
        /// con el sello. El pago y la persistencia los hace
        /// gameplay al ver el true.
        /// </summary>
        public bool TryClaimMaraSoul(int chamberId)
        {
            RequireChamber(chamberId);
            if (IsRunOver || !MaraSoulPending || _maraSoulClaimed)
                return false;
            if (chamberId != MaraSoulChamberId)
                return false;
            if (!_clearedChambers.Contains(chamberId))
                return false;
            // Un solo permanente: el alma de Mara se libera
            // rompiendo el sello (cadena completa); el reclamo
            // suelto solo vale tras el sello y una vez.
            if (Map.IsDescentFloor &&
                !_claimedSeals.Contains(chamberId))
                return false;
            _maraSoulClaimed = true;
            return true;
        }

        /// <summary>Marca el alma de Mara como ya liberada por
        /// el sello: el interactuable suelto desaparece y no
        /// hay segundo pago/anuncio.</summary>
        public void MarkMaraSoulClaimed()
        {
            _maraSoulClaimed = true;
        }
        /// <summary>Almas de sector liberadas en esta bajada
        /// (mini-bosses nuevos v0.5).</summary>
        public int SoulsFreedThisRun { get; private set; }

        /// <summary>Atajo desbloqueado en una camara (portal al
        /// pasillo de entrada tras caer su mini-boss nuevo).</summary>
        public bool HasShortcut(int chamberId)
        {
            RequireChamber(chamberId);
            return _shortcuts.Contains(chamberId);
        }

        /// <summary>Recompensa del mini-boss nuevo de la camara
        /// (Carcelero/Capataz/Sierpe): libera el alma del sector,
        /// abre el atajo y paga el cofre de Rat Coin a la bolsa,
        /// exactamente una vez y solo con la camara limpia. No da
        /// sello: los 3 sellos siguen en sus misiones. Muerte del
        /// mismo frame gana, como todo reclamo.</summary>
        public bool TryClaimMiniBossReward(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (IsRunOver ||
                !_clearedChambers.Contains(chamberId))
                return false;
            MiniBossDef def =
                V05Content.MiniBossForSector(chamber.Sector);
            if (def == null)
                return false;
            // Bajada: la recompensa de mini-boss vive solo en
            // la sala del Sello (antes caía en cualquier
            // cámara). El alma con nombre es una-vez (perfil);
            // aquí solo se paga el cofre de la bajada.
            if (Map.IsDescentFloor &&
                Map.RoomRoles[chamberId] != FloorRoomRole.Sello)
                return false;
            if (!Map.IsDescentFloor &&
                (!def.IsNew || !def.GrantsSoul))
                return false;
            if (!_miniBossRewards.Add(chamberId))
                return false;
            if (!Map.IsDescentFloor)
            {
                SoulsFreedThisRun++;
                if (def.GrantsShortcutOrChest)
                    _shortcuts.Add(chamberId);
            }
            int reward = def.RewardRatCoin > 0
                ? def.RewardRatCoin : 40;
            Economy.GainRatCoin(reward);
            return true;
        }

        public bool IsDead => Phase == RingPhase.Dead;
        public bool IsWon => Phase == RingPhase.Won;
        public bool IsRunOver => IsDead || IsWon;

        public bool CanOpenCenterDoor =>
            !IsRunOver && !CenterDoorOpened &&
            SealsObtained >= Map.SealsRequiredForCenterDoor;

        /// <summary>Solo tests/QA: fija sellos de la bajada.</summary>
        public void DebugSetSealsObtained(int seals)
        {
            SealsObtained = Math.Max(0, seals);
        }

        public float SecondsUntilToll => _secondsUntilToll;
        public float AgitationSecondsRemaining => _agitationRemaining;
        public bool IsAgitated => _agitationRemaining > 0f;
        public bool IsTollWarning =>
            !IsRunOver && _secondsUntilToll <= TollWarningSeconds;

        // --- Fog and visiting -------------------------------------------------

        /// <summary>Marks an area discovered (fog lifted). Idempotent:
        /// returns true only the first time. Visiting a chamber or secret
        /// area also marks the chamber visited / secret discovered.
        /// Secrets are the rat's exclusive advantage (phase 5
        /// corrections): a body that cannot cross cracks lifts the
        /// alcove fog if it somehow gets in, but never discovers the
        /// secret for the contract, the count or the reward.</summary>
        public bool VisitArea(int areaId,
            bool canCrossCracks = true)
        {
            RingArea area = RequireArea(areaId);
            if (IsRunOver)
                return false;
            bool first = _discoveredAreas.Add(areaId);
            if (area.Kind == RingAreaKind.Chamber)
                first |= _visitedChambers.Add(area.ChamberId);
            else if (area.Kind == RingAreaKind.Secret &&
                     canCrossCracks)
                first |= _discoveredSecrets.Add(area.SocketId);
            return first;
        }

        /// <summary>Marks a chamber visited and its area discovered.</summary>
        public bool VisitChamber(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (IsRunOver)
                return false;
            bool first = _visitedChambers.Add(chamberId);
            first |= _discoveredAreas.Add(chamber.AreaId);
            return first;
        }

        public bool IsAreaDiscovered(int areaId)
        {
            RequireArea(areaId);
            return _discoveredAreas.Contains(areaId);
        }

        public bool IsChamberVisited(int chamberId)
        {
            RequireChamber(chamberId);
            return _visitedChambers.Contains(chamberId);
        }

        /// <summary>Sector discovered for minimap marks (B6): seal/service
        /// icons appear only once the chamber has been entered.</summary>
        public bool IsChamberDiscovered(int chamberId)
        {
            return IsChamberVisited(chamberId);
        }

        public bool IsChamberCleared(int chamberId)
        {
            RequireChamber(chamberId);
            return _clearedChambers.Contains(chamberId);
        }

        // --- Encounters --------------------------------------------------------

        /// <summary>
        /// Starts the arena encounter of an uncleared chamber (B4 decides
        /// when the player is fully inside; this only guards state).
        /// Returns false when another encounter is active, the chamber is
        /// already cleared (revisits never respawn) or the run is over.
        /// </summary>
        public bool TryBeginEncounter(int chamberId)
        {
            RequireChamber(chamberId);
            if (Phase != RingPhase.Exploring || Economy.HasOpenOffer)
                return false;
            if (_clearedChambers.Contains(chamberId))
                return false;
            VisitChamber(chamberId);
            ActiveEncounterChamberId = chamberId;
            Phase = RingPhase.Encounter;
            return true;
        }

        /// <summary>
        /// Clears the active encounter exactly once, counting its elite
        /// for the summary. Death in the same frame wins: after
        /// <see cref="Die"/> this is a no-op and nothing is counted.
        /// </summary>
        public bool CompleteEncounter(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (Phase != RingPhase.Encounter ||
                ActiveEncounterChamberId != chamberId)
                return false;
            ActiveEncounterChamberId = -1;
            Phase = RingPhase.Exploring;
            _bonusEncounter = false;
            if (_clearedChambers.Add(chamberId) && chamber.HasElite)
                ElitesKilled++;
            return true;
        }

        // --- Seals, center door, boss -----------------------------------------

        public bool IsSealClaimed(int chamberId)
        {
            RequireChamber(chamberId);
            return _claimedSeals.Contains(chamberId);
        }

        /// <summary>
        /// Claims the seal of a cleared seal chamber (the USAR button),
        /// exactly once. Before clearing, in a service chamber, on a
        /// double tap or after death it returns false and pays nothing.
        /// </summary>
        /// <summary>Cadena de sello completa en este piso:
        /// alma guía encontrada (paso 1) y 3 mecanismos rotos
        /// (paso 2). Sin cadena no hay sello: no se salta.</summary>
        public bool SealChainReady =>
            !Map.IsDescentFloor ||
            (_guideMet && _mechanismsBroken.Count >= 3);

        public string SealChainBlockedReason
        {
            get
            {
                if (SealChainReady)
                    return string.Empty;
                if (!_guideMet)
                    return "Falta el alma guía de la Entrada.";
                return "Mecanismos del sello: " +
                       _mechanismsBroken.Count +
                       "/3. Vuelve a las salas limpias.";
            }
        }

        public bool TryClaimSeal(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (IsRunOver || chamber.Role != RingRole.Seal)
                return false;
            if (!_clearedChambers.Contains(chamberId))
                return false;
            if (!SealChainReady)
                return false;
            if (!_claimedSeals.Add(chamberId))
                return false;
            SealsObtained++;
            return true;
        }

        /// <summary>Opens the center door with 3 seals, exactly once.</summary>
        public bool TryOpenCenterDoor()
        {
            if (!CanOpenCenterDoor)
                return false;
            CenterDoorOpened = true;
            return true;
        }

        /// <summary>Enters the boss encounter through the open center
        /// door. The boss stays sealed in until victory or death.</summary>
        public bool TryBeginBossEncounter()
        {
            if (Phase != RingPhase.Exploring || !CenterDoorOpened ||
                Economy.HasOpenOffer)
                return false;
            _discoveredAreas.Add(Map.CenterAreaId);
            Phase = RingPhase.BossEncounter;
            return true;
        }

        /// <summary>Wins the run from the boss encounter. Death first
        /// means this never succeeds.</summary>
        public bool Win()
        {
            if (Phase != RingPhase.BossEncounter)
                return false;
            ActiveEncounterChamberId = -1;
            Economy.ClearPendingLevels();
            _revive.Cancel();
            Phase = RingPhase.Won;
            return true;
        }

        /// <summary>
        /// Claims the boss Rat Coin drop
        /// (<see cref="global::BulletCrypt.Core.Economy.BossRatCoinDrop"/>)
        /// into the bag exactly once, after victory: during the boss
        /// fight death can still win the race, so the drop only
        /// exists once the run is won. The bag then banks whole.
        /// </summary>
        public bool TryClaimBossReward()
        {
            if (Phase != RingPhase.Won || _bossRewardClaimed)
                return false;
            _bossRewardClaimed = true;
            Economy.GainRatCoin(
                global::BulletCrypt.Core.Economy.BossRatCoinDrop +
                TollanDef.BellBreakRatCoin);
            return true;
        }

        /// <summary>
        /// Ends the run in death from any active phase. No-op after
        /// victory or when already dead. Everything claimable stays
        /// unclaimed: death wins every same-frame race.
        /// </summary>
        public void Die()
        {
            if (IsRunOver)
                return;
            ActiveEncounterChamberId = -1;
            _bonusEncounter = false;
            Economy.DiscardOpenOffer();
            _revive.Cancel();
            Phase = RingPhase.Dead;
        }

        // --- Bajada: guía, mecanismos, alma menor, final ---

        private readonly HashSet<int> _mechanismsBroken =
            new HashSet<int>();
        private bool _guideMet;
        private bool _minorSoulClaimed;
        private bool _bossDefeated;
        private bool _lastBulletPicked;
        private bool _bellShot;
        private bool _choiceResolved;
        private bool _choiceRisk;
        private bool _bonusEncounter;

        /// <summary>Solo QA (DebugStartFloor): cadena del
        /// sello dada por hecha para llegar al jefe/sello sin
        /// jugar el piso. Nunca en bajada real.</summary>
        public void DebugCompleteSealChain()
        {
            _guideMet = true;
            foreach (int chamberId in
                     Map.MechanismChamberIds)
                _mechanismsBroken.Add(chamberId);
        }

        public int MechanismsBroken => _mechanismsBroken.Count;
        public bool GuideMet => _guideMet;
        public bool MinorSoulClaimed => _minorSoulClaimed;
        public bool BossDefeated => _bossDefeated;
        public bool LastBulletPicked => _lastBulletPicked;
        public bool BellShot => _bellShot;
        /// <summary>Sala Elección resuelta (una de las dos
        /// puertas) y si fue la de riesgo.</summary>
        public bool ChoiceResolved => _choiceResolved;
        public bool ChoiceRisk => _choiceRisk;
        public bool BonusEncounterActive => _bonusEncounter;

        public int ChoiceChamberId
        {
            get
            {
                if (!Map.IsDescentFloor)
                    return -1;
                for (int i = 0; i < Map.RoomRoles.Length; i++)
                    if (Map.RoomRoles[i] ==
                        FloorRoomRole.Eleccion)
                        return i;
                return -1;
            }
        }

        /// <summary>Elige puerta en la sala Elección ya limpia:
        /// segura (servicio generado) o riesgo (élite-lite con
        /// mejor botín). Una sola vez; la otra puerta se cierra.</summary>
        public bool TryResolveChoice(bool risk)
        {
            int chamberId = ChoiceChamberId;
            if (IsRunOver || _choiceResolved ||
                chamberId < 0 ||
                !_clearedChambers.Contains(chamberId) ||
                Phase != RingPhase.Exploring)
                return false;
            _choiceResolved = true;
            _choiceRisk = risk;
            return true;
        }

        /// <summary>Encuentro bonus de la puerta de riesgo en
        /// una sala ya limpia: no recuenta la sala ni repaga
        /// su limpieza (gameplay lo distingue).</summary>
        public bool TryBeginBonusEncounter(int chamberId)
        {
            RequireChamber(chamberId);
            if (Phase != RingPhase.Exploring ||
                Economy.HasOpenOffer ||
                !_clearedChambers.Contains(chamberId))
                return false;
            ActiveEncounterChamberId = chamberId;
            _bonusEncounter = true;
            Phase = RingPhase.Encounter;
            return true;
        }

        public bool IsMechanismBroken(int chamberId)
        {
            RequireChamber(chamberId);
            return _mechanismsBroken.Contains(chamberId);
        }

        /// <summary>Encuentra al alma guía (o su rastro) en la
        /// Entrada: paso 1 de la cadena de sello, una vez.</summary>
        public bool TryMeetGuide()
        {
            if (IsRunOver || _guideMet || !Map.IsDescentFloor)
                return false;
            _guideMet = true;
            return true;
        }

        /// <summary>Rompe el mecanismo de una sala media ya
        /// limpia (cadena/atril/raíz según piso), una vez por
        /// sala. Tres rotos = paso 2 de la cadena.</summary>
        public bool TryBreakMechanism(int chamberId)
        {
            RequireChamber(chamberId);
            if (IsRunOver || !Map.IsDescentFloor ||
                Array.IndexOf(Map.MechanismChamberIds,
                    chamberId) < 0 ||
                !_clearedChambers.Contains(chamberId))
                return false;
            return _mechanismsBroken.Add(chamberId);
        }

        /// <summary>Libera el alma menor atrapada en Evento
        /// tras limpiar la sala, una vez por piso. El nombre
        /// y la persistencia los pone gameplay/perfil.</summary>
        public bool TryClaimMinorSoul()
        {
            if (IsRunOver || _minorSoulClaimed ||
                !Map.IsDescentFloor ||
                Map.MinorSoulChamberId < 0 ||
                !_clearedChambers.Contains(
                    Map.MinorSoulChamberId))
                return false;
            _minorSoulClaimed = true;
            SoulsFreedThisRun++;
            return true;
        }

        /// <summary>Tollan cayó pero la campana sigue en pie:
        /// la Última Bala cae y hay que recogerla y dispararla
        /// (sin bala no se rompe la campana). Solo en la
        /// Cámara; en post-final gameplay gana directo.</summary>
        public bool TryBeginLastBullet()
        {
            if (Phase != RingPhase.BossEncounter ||
                _bossDefeated || !Map.IsBellChamber)
                return false;
            _bossDefeated = true;
            ActiveEncounterChamberId = -1;
            Phase = RingPhase.Exploring;
            return true;
        }

        public bool TryPickLastBullet()
        {
            if (IsRunOver || !_bossDefeated ||
                _lastBulletPicked)
                return false;
            _lastBulletPicked = true;
            return true;
        }

        /// <summary>El disparo final lo hace el jugador: con
        /// la bala recogida, disparar a la campana gana la
        /// bajada. Sin bala, false.</summary>
        public bool TryShootBell()
        {
            if (IsRunOver || !_lastBulletPicked || _bellShot)
                return false;
            _bellShot = true;
            Economy.ClearPendingLevels();
            _revive.Cancel();
            Phase = RingPhase.Won;
            return true;
        }

        // --- Services and secrets ----------------------------------------------

        /// <summary>
        /// Whether a service can be used now: its chamber cleared, the
        /// run alive, and (chest/rest) not already claimed. The shop
        /// stays usable for the whole run once cleared.
        /// </summary>
        public bool CanUseService(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (IsRunOver || chamber.Role == RingRole.Seal)
                return false;
            if (!_clearedChambers.Contains(chamberId))
                return false;
            return chamber.Role == RingRole.Shop ||
                   !_claimedServices.Contains(chamberId);
        }

        /// <summary>
        /// Claims a one-shot service (chest or rest) exactly once. The
        /// shop is never claimed this way; it is gated by
        /// <see cref="CanUseService"/> and its own stock.
        /// </summary>
        public bool TryClaimService(int chamberId)
        {
            RingChamber chamber = RequireChamber(chamberId);
            if (chamber.Role == RingRole.Shop || !CanUseService(chamberId))
                return false;
            return _claimedServices.Add(chamberId);
        }

        public bool IsServiceClaimed(int chamberId)
        {
            RequireChamber(chamberId);
            return _claimedServices.Contains(chamberId);
        }

        /// <summary>
        /// Discovers a chosen secret (its cracked wall broken). Unchosen
        /// sockets hide nothing and return false; repeats are no-ops.
        /// Discovering does NOT lift the alcove fog: only entering it
        /// (<see cref="VisitArea"/>) does, so the minimap can mark the
        /// found secret while its interior stays covered until visited.
        /// Breaking the wall with a body that cannot cross cracks
        /// (Mara) discovers nothing: secrets are the rat's exclusive
        /// advantage, so «Muros huecos» neither advances nor pays.
        /// </summary>
        public bool DiscoverSecret(int socketId,
            bool canCrossCracks = true)
        {
            RingSecretSocket socket = RequireSocket(socketId);
            if (IsRunOver || !socket.IsChosen || !canCrossCracks)
                return false;
            return _discoveredSecrets.Add(socketId);
        }

        public bool IsSecretDiscovered(int socketId)
        {
            RequireSocket(socketId);
            return _discoveredSecrets.Contains(socketId);
        }

        /// <summary>True once the secret's reward has been claimed
        /// (the USAR prompt disappears; revisits pay nothing).</summary>
        public bool IsSecretRewardClaimed(int socketId)
        {
            RequireSocket(socketId);
            return _claimedSecretRewards.Contains(socketId);
        }

        /// <summary>
        /// Claims a secret's reward exactly once. Breaking the cracked
        /// wall (<see cref="DiscoverSecret"/>) is not enough: the player
        /// must have entered the alcove (<see cref="VisitArea"/> on its
        /// area), so the reward can never be claimed from outside.
        /// </summary>
        public bool TryClaimSecretReward(int socketId)
        {
            RingSecretSocket socket = RequireSocket(socketId);
            if (IsRunOver || !_discoveredSecrets.Contains(socketId) ||
                !_discoveredAreas.Contains(socket.AreaId))
                return false;
            return _claimedSecretRewards.Add(socketId);
        }

        // --- Economy (shared RunEconomy, gated by death) ------------------------

        /// <summary>Adds XP, returning pending level-up choices. No-op
        /// after death/victory: death processed first in the frame wins
        /// over same-frame XP rewards.</summary>
        public int GainXp(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "XP gain must not be negative.");
            if (IsRunOver)
                return Economy.PendingLevels;
            return Economy.GainXp(amount);
        }

        /// <summary>The open 1-of-3 upgrade offer for a pending level
        /// (see <see cref="RunEconomy.OfferUpgrades"/>). Empty after
        /// death/victory or with no level pending. Gameplay pauses
        /// exploration and the toll clock while an offer is open; an
        /// encounter cannot begin until it is applied.</summary>
        public string[] OfferUpgrades()
        {
            if (IsRunOver)
                return new string[0];
            return Economy.OfferUpgrades();
        }

        /// <summary>Applies one id from the open offer. False after
        /// death/victory (death during the choice wins) or with no offer
        /// open; an id outside the open offer throws.</summary>
        public bool ApplyUpgrade(string upgradeId)
        {
            if (IsRunOver)
                return false;
            return Economy.ApplyUpgrade(upgradeId);
        }

        /// <summary>Applies a minor upgrade from a chest, secret or shop.
        /// False after death/victory or at the stack cap; an unknown id
        /// throws.</summary>
        public bool ApplyMinorUpgrade(string upgradeId)
        {
            if (UpgradePool.Find(upgradeId) == null)
                throw new ArgumentException(
                    "Unknown upgrade id: " + (upgradeId ?? "<null>"),
                    nameof(upgradeId));
            if (IsRunOver)
                return false;
            return Economy.ApplyMinorUpgrade(upgradeId);
        }

        /// <summary>Adds Rat Coin to the bag. No-op after death/victory.</summary>
        public void GainRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin gain must not be negative.");
            if (IsRunOver)
                return;
            Economy.GainRatCoin(amount);
        }

        /// <summary>
        /// Acredita el pago de un contrato completado (fase 3
        /// v0.4) a la bolsa y al total recogido. A diferencia de
        /// <see cref="GainRatCoin"/> también vale con la partida
        /// ya muerta/ganada: las misiones de cierre (bolsa al
        /// terminar, victoria) se evalúan en el cierre y su pago
        /// debe entrar en la bolsa antes de liquidarla, con la
        /// misma regla que todo lo recogido (al morir se pierde
        /// la mitad). El llamante (RunController) solo lo invoca
        /// con pagos confirmados por MissionTracker, una vez por
        /// aceptación; los eventos de la bajada llegan ya con la
        /// compuerta de muerte aplicada en sus handlers, así que
        /// esto no resucita recompensas del mismo frame de la
        /// muerte.
        /// </summary>
        public void CreditMissionReward(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Mission reward must not be negative.");
            Economy.GainRatCoin(amount);
        }

        /// <summary>
        /// Acredita Rat Coin físico ya ganado y recogido del suelo
        /// (fase 4 v0.4). Como CreditMissionReward, vale también
        /// con la partida muerta/ganada: la auto-recogida del
        /// cierre entra en la bolsa antes de liquidarla (al morir
        /// pierde la mitad como todo lo recogido). El llamante
        /// solo lo invoca con monedas que el pool ya desactivó,
        /// así que no hay doble conteo ni resurrección de drops
        /// del frame de la muerte (esos nunca llegaron al suelo:
        /// OnEnemyDied sigue con su compuerta).
        /// </summary>
        public void CreditCollectedCoins(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Collected coin credit must not be negative.");
            Economy.GainRatCoin(amount);
        }

        /// <summary>Spends Rat Coin from the bag if funds allow. False after
        /// death/victory or with insufficient funds.</summary>
        public bool SpendRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount), "Rat Coin spend must not be negative.");
            if (IsRunOver)
                return false;
            return Economy.SpendRatCoin(amount);
        }

        // --- Tienda de la cripta (fase 2 v0.4, bolsa) ---

        /// <summary>
        /// Reroll pagado de la oferta 1-de-3 abierta: cobra de la
        /// bolsa solo si hay oferta pendiente, fondos y una terna
        /// distinta que ofrecer. Sin elección pendiente no cobra
        /// (regla de la fase 2); repetible mientras haya fondos.
        /// </summary>
        public bool TryRerollUpgrades(int price)
        {
            if (price < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(price), "Reroll price must not be negative.");
            if (IsRunOver || !Economy.HasOpenOffer ||
                Economy.RatCoinBag < price)
                return false;
            if (!Economy.RerollOffer())
                return false;
            // Fondos ya comprobados: el cobro no puede fallar.
            Economy.SpendRatCoin(price);
            return true;
        }

        /// <summary>
        /// Compra una llave de secreto con la bolsa: cobra solo si
        /// hay fondos y hueco bajo el techo de llaves.
        /// </summary>
        public bool TryBuyKey(int price)
        {
            if (price < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(price), "Key price must not be negative.");
            if (IsRunOver || Economy.RatCoinBag < price ||
                Economy.Keys >= global::BulletCrypt.Core.Economy.MaxKeys)
                return false;
            if (!Economy.AddKey())
                return false;
            Economy.SpendRatCoin(price);
            return true;
        }

        /// <summary>
        /// Gasta una llave en el muro agrietado de un secreto
        /// elegido aún sin descubrir. No consume si el secreto no
        /// existe como tal (no elegido), ya se descubrió a tiros o
        /// no quedan llaves. Descubrir el secreto sigue siendo del
        /// muro al romperse (DiscoverSecret); esto solo valida y
        /// consume la llave, gameplay rompe el muro.
        /// </summary>
        public bool TryUseKeyOnSecret(int socketId)
        {
            RingSecretSocket socket = RequireSocket(socketId);
            if (IsRunOver || !socket.IsChosen ||
                _discoveredSecrets.Contains(socketId))
                return false;
            return Economy.SpendKey();
        }

        /// <summary>
        /// Reembolsa una llave consumida cuyo muro no se pudo
        /// romper (corrección fase 2: muro ausente/ya roto en el
        /// mundo, desincronizado del Core). Respeta el techo de
        /// llaves; gameplay valida el muro antes de consumir y
        /// esto es la red de seguridad, no una fuente de llaves.
        /// </summary>
        public bool RefundKey()
        {
            if (IsRunOver)
                return false;
            return Economy.AddKey();
        }

        // --- Revive (simulated ad, once per run) -------------------------------

        /// <summary>True while the simulated-ad revive offer waits
        /// for a decision. The run is still alive in the Core while
        /// pending; gameplay pauses the world and only calls
        /// <see cref="Die"/> if the offer is declined or expires.</summary>
        public bool ReviveOfferPending => _revive.Pending;

        /// <summary>True if the player already revived this run.</summary>
        public bool ReviveUsed => _revive.Revived;

        /// <summary>Seconds left to decide on the revive offer.</summary>
        public float ReviveSecondsRemaining => _revive.SecondsRemaining;

        /// <summary>
        /// Opens the revive offer on death, once per run. False when
        /// the run is already over (death closed or won) or the
        /// offer was already made this run: then death is final.
        /// </summary>
        public bool TryBeginReviveOffer()
        {
            if (IsRunOver)
                return false;
            return _revive.TryBegin();
        }

        /// <summary>Accepts the simulated ad: the player revives in
        /// place keeping the whole bag. False with no offer pending.</summary>
        public bool AcceptReviveOffer()
        {
            return _revive.Accept();
        }

        /// <summary>Declines the offer; the caller then closes the
        /// death. False with no offer pending.</summary>
        public bool DeclineReviveOffer()
        {
            return _revive.Decline();
        }

        /// <summary>Advances the offer countdown; true only on the
        /// tick it expires (the caller then closes the death).</summary>
        public bool TickReviveOffer(float deltaSeconds)
        {
            return _revive.Tick(deltaSeconds);
        }

        // --- Toll ---------------------------------------------------------------

        /// <summary>
        /// Advances the toll clock. <paramref name="blocked"/> freezes it
        /// (shop, upgrade choice, pause, boss: the caller decides), as
        /// does death/victory. Agitation counts down in parallel with the
        /// next toll. Returns the events that fired this update.
        /// </summary>
        public RingTollEvent UpdateToll(float deltaSeconds, bool blocked)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) ||
                deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(
                    nameof(deltaSeconds),
                    "Delta must be a finite, non-negative frame time.");
            if (blocked || IsRunOver || deltaSeconds <= 0f)
                return RingTollEvent.None;

            RingTollEvent events = RingTollEvent.None;
            float remaining = deltaSeconds;
            while (remaining > 0f)
            {
                float nextEvent = _secondsUntilToll;
                if (_agitationRemaining > 0f)
                    nextEvent = Math.Min(nextEvent, _agitationRemaining);

                if (remaining < nextEvent)
                {
                    AdvanceTollTimers(remaining);
                    remaining = 0f;
                }
                else
                {
                    bool wasAgitated = _agitationRemaining > 0f;
                    AdvanceTollTimers(nextEvent);
                    remaining -= nextEvent;
                    if (wasAgitated && _agitationRemaining <= 0f)
                        events |= RingTollEvent.AgitationEnded;
                    if (_secondsUntilToll <= 0f)
                    {
                        if (!_tollWarned)
                            events |= RingTollEvent.WarningStarted;
                        TollCount++;
                        _secondsUntilToll += TollIntervalSeconds;
                        _agitationRemaining = TollAgitationSeconds;
                        _tollWarned = false;
                        events |= RingTollEvent.Tolled;
                    }
                }

                if (!_tollWarned && _secondsUntilToll <= TollWarningSeconds)
                {
                    _tollWarned = true;
                    events |= RingTollEvent.WarningStarted;
                }
            }
            return events;
        }

        private void AdvanceTollTimers(float step)
        {
            _secondsUntilToll -= step;
            if (_agitationRemaining > 0f)
                _agitationRemaining = Math.Max(0f, _agitationRemaining - step);
        }

        public bool HasTollSpawnedIn(int chamberId)
        {
            RequireChamber(chamberId);
            return _tollSpawnedChambers.Contains(chamberId);
        }

        /// <summary>
        /// Registers a toll spawn of reward-less hybrids in a visited
        /// chamber: at most <see cref="MaxTollSpawnsPerChamber"/> at
        /// once and at most one toll spawn per chamber per run, never
        /// while any encounter is active (its own chamber or another:
        /// they neither count for clearing nor seal the player in, B4)
        /// and never while an upgrade offer is open. A refused attempt
        /// does not consume the chamber's one spawn. Proximity to the
        /// player is a gameplay concern; this guards the state rules.
        /// </summary>
        public bool TryRegisterTollSpawn(int chamberId, int count)
        {
            RequireChamber(chamberId);
            if (count < 1 || count > MaxTollSpawnsPerChamber)
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    "Toll spawn count must be 1.." + MaxTollSpawnsPerChamber + ".");
            if (Phase != RingPhase.Exploring || Economy.HasOpenOffer)
                return false;
            if (!_visitedChambers.Contains(chamberId))
                return false;
            return _tollSpawnedChambers.Add(chamberId);
        }

        // --- Snapshot de reanudación (inicio de sala) ---

        public int[] ClearedChamberIds => Sorted(_clearedChambers);
        public int[] VisitedChamberIds => Sorted(_visitedChambers);
        public int[] DiscoveredAreaIds => Sorted(_discoveredAreas);
        public int[] ClaimedSealIds => Sorted(_claimedSeals);
        public int[] ClaimedServiceIds => Sorted(_claimedServices);
        public int[] DiscoveredSecretIds =>
            Sorted(_discoveredSecrets);
        public int[] ClaimedSecretRewardIds =>
            Sorted(_claimedSecretRewards);
        public int[] MiniBossRewardIds =>
            Sorted(_miniBossRewards);
        public int[] MechanismBrokenIds =>
            Sorted(_mechanismsBroken);
        public bool ReviveUsedSnapshot => _revive.Revived;

        private static int[] Sorted(HashSet<int> set)
        {
            var list = new List<int>(set);
            list.Sort();
            return list.ToArray();
        }

        /// <summary>Restaura el estado de salas de un snapshot
        /// del mismo piso (reanudación al inicio de sala).
        /// Ids fuera de rango se ignoran (perfil corrupto no
        /// rompe la bajada).</summary>
        public void RestoreSnapshot(
            int[] cleared, int[] visited, int[] areas,
            int[] seals, int[] services, int[] secrets,
            int[] secretRewards, int[] miniBossRewards,
            int[] mechanisms, bool guideMet,
            bool minorSoulClaimed, bool maraSoulClaimed,
            bool centerDoorOpened, bool bossDefeated,
            bool lastBulletPicked, bool choiceResolved,
            bool choiceRisk, int sealsObtained,
            int elitesKilled, int soulsFreedThisRun)
        {
            RestoreSet(_clearedChambers, cleared,
                Map.Chambers.Length);
            RestoreSet(_visitedChambers, visited,
                Map.Chambers.Length);
            RestoreSet(_discoveredAreas, areas, 64);
            RestoreSet(_claimedSeals, seals,
                Map.Chambers.Length);
            RestoreSet(_claimedServices, services,
                Map.Chambers.Length);
            RestoreSet(_discoveredSecrets, secrets,
                Map.SecretSockets.Length);
            RestoreSet(_claimedSecretRewards, secretRewards,
                Map.SecretSockets.Length);
            RestoreSet(_miniBossRewards, miniBossRewards,
                Map.Chambers.Length);
            RestoreSet(_mechanismsBroken, mechanisms,
                Map.Chambers.Length);
            _guideMet = guideMet;
            _minorSoulClaimed = minorSoulClaimed;
            _maraSoulClaimed = maraSoulClaimed;
            CenterDoorOpened = centerDoorOpened;
            _bossDefeated = bossDefeated;
            _lastBulletPicked = lastBulletPicked;
            _choiceResolved = choiceResolved;
            _choiceRisk = choiceRisk;
            SealsObtained = Math.Max(0, sealsObtained);
            ElitesKilled = Math.Max(0, elitesKilled);
            SoulsFreedThisRun =
                Math.Max(0, soulsFreedThisRun);
            Phase = RingPhase.Exploring;
            ActiveEncounterChamberId = -1;
            _bonusEncounter = false;
        }

        public void RestoreEconomySnapshot(int bag,
            int collected, int spent, int keys, int level,
            int xp, int pendingLevels, int offerCounter,
            string[] upgradeIds)
        {
            Economy.RestoreSnapshot(bag, collected, spent,
                keys, level, xp, pendingLevels, offerCounter,
                upgradeIds);
        }

        private static void RestoreSet(HashSet<int> set,
            int[] values, int maxExclusive)
        {
            set.Clear();
            if (values == null)
                return;
            foreach (int value in values)
                if (value >= 0 && value < maxExclusive)
                    set.Add(value);
        }

        // --- Id guards ------------------------------------------------------------

        private RingChamber RequireChamber(int chamberId)
        {
            if (chamberId < 0 || chamberId >= Map.Chambers.Length)
                throw new ArgumentException(
                    "Chamber " + chamberId + " does not exist in the ring.",
                    nameof(chamberId));
            return Map.Chambers[chamberId];
        }

        private RingArea RequireArea(int areaId)
        {
            foreach (RingArea area in Map.Areas)
                if (area.Id == areaId)
                    return area;
            throw new ArgumentException(
                "Area " + areaId + " does not exist in the ring.",
                nameof(areaId));
        }

        private RingSecretSocket RequireSocket(int socketId)
        {
            if (socketId < 0 || socketId >= Map.SecretSockets.Length)
                throw new ArgumentException(
                    "Secret socket " + socketId + " does not exist in the ring.",
                    nameof(socketId));
            return Map.SecretSockets[socketId];
        }
    }
}
