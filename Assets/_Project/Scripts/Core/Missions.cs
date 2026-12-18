using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Qué mide un contrato. Cada tipo se alimenta de
    /// un evento real de la Bajada (mecanismo roto, alma menor,
    /// élite, secreto, sala limpia, sello, piso completo,
    /// cierre): ningún sistema nuevo grande, solo contar lo
    /// que ya pasa.</summary>
    public enum MissionKind
    {
        KillEnemies,
        KillElites,
        DiscoverSecrets,
        ClaimSeals,
        ClearChambers,
        ClearChambersNoHeal,
        BagAtRunEnd,
        WinRun,
        /// <summary>Mecanismos de sello rotos en el piso
        /// (cadenas/braseros/páginas/raíces/flores/velas).</summary>
        Mechanism,
        /// <summary>Alma menor liberada en Evento.</summary>
        MinorSoul,
        /// <summary>Salas limpias sin usar habilidad.</summary>
        ClearChambersNoAbility,
        /// <summary>Piso entero limpio (6 salas) en una bajada.</summary>
        ClearFloorRooms,
        /// <summary>Élite del piso solo con arma secundaria.</summary>
        EliteSecondary,
        /// <summary>Defender el brote del Jardín.</summary>
        BroteDefense,
        /// <summary>Invocador primero en salas con invocador.</summary>
        InvokerFirst,
        /// <summary>Sello del Archivo sin daño de proyectiles.</summary>
        SealNoProjectiles,
        /// <summary>Completar el piso sin revivir en él.</summary>
        FloorNoRevive,
        /// <summary>Eco de mini-boss post-final.</summary>
        EcoMiniBoss,
    }

    public enum MissionScope
    {
        Persistent,
        SingleRun,
    }

    /// <summary>Tarjeta de la oferta 1-de-3: accesible, de un
    /// piso ofrecido y de riesgo (spec contratos).</summary>
    public enum ContractTier
    {
        Accessible,
        Floor,
        Risk,
    }

    /// <summary>Definición de contrato (datos puros).</summary>
    public sealed class MissionDef
    {
        public MissionDef(string id, string displayName,
            string shortName, string description, MissionKind kind,
            int target, int reward, MissionScope scope,
            bool repeatable)
            : this(id, displayName, shortName, description, kind,
                target, reward, scope, repeatable,
                ContractTier.Accessible, null, false, false, false)
        {
        }

        public MissionDef(string id, string displayName,
            string shortName, string description, MissionKind kind,
            int target, int reward, MissionScope scope,
            bool repeatable, ContractTier tier, FloorStyle? floor,
            bool postFinalOnly, bool bonusSoul, bool bonusLore)
        {
            Id = id;
            DisplayName = displayName;
            ShortName = shortName;
            Description = description;
            Kind = kind;
            Target = target;
            Reward = reward;
            Scope = scope;
            Repeatable = repeatable;
            Tier = tier;
            Floor = floor;
            PostFinalOnly = postFinalOnly;
            BonusSoul = bonusSoul;
            BonusLore = bonusLore;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        public string Description { get; }
        public MissionKind Kind { get; }
        public int Target { get; }
        /// <summary>Rat Coin guardado al instante al completar
        /// (fuera de la bolsa en riesgo, spec Bloque 3).</summary>
        public int Reward { get; }
        public MissionScope Scope { get; }
        public bool Repeatable { get; }
        public ContractTier Tier { get; }
        /// <summary>Piso del contrato, o null si es general /
        /// de Cámara. Nunca se oferta si su piso no está entre
        /// los ofrecidos de la bajada.</summary>
        public FloorStyle? Floor { get; }
        public bool PostFinalOnly { get; }
        /// <summary>Paga menos + alma menor (ya viene en la
        /// recompensa; el alma la libera el Evento).</summary>
        public bool BonusSoul { get; }
        public bool BonusLore { get; }

        public string NoticeText =>
            "Contrato: " + DisplayName + " +" + Reward +
            " guardado";
    }

    public sealed class MissionProgress
    {
        internal MissionProgress(MissionDef def, int progress)
        {
            Def = def;
            Progress = progress;
        }

        public MissionDef Def { get; }
        public int Progress { get; internal set; }
        public bool VoidedThisRun { get; internal set; }
    }

    /// <summary>Pago de un contrato completado. PaymentId es
    /// único por aceptación (contrato + generación de oferta +
    /// total completadas al completar): el pago guardado vía
    /// ProfileProgress.TryCompleteContractPayment es
    /// idempotente ante replay/cierre, y otra aceptación del
    /// mismo contrato paga de nuevo con otro id.</summary>
    public struct MissionPayout
    {
        public MissionDef Def;
        public string PaymentId;
        public int Reward => Def != null ? Def.Reward : 0;
    }

    /// <summary>
    /// Catálogo de contratos aprobado (24, escala B 75–200):
    /// 4 por piso de oficio (Forja/Archivo/Jardín/Catacumbas),
    /// 4 generales y 4 de Cámara/post-final. Taller y Cripta
    /// Baja no tienen contratos propios en el catálogo
    /// aprobado: su tarjeta de piso cae a general. Retirados
    /// de la oferta: caza/exterminio (farmeo) y los de
    /// historia (almas/sellos/campana son objetivo, no
    /// contrato); sus ids heredados se sanean con MapLegacyId.
    ///
    /// Simplificaciones honestas de medición (documentadas en
    /// el plan): los mecanismos de sala miden
    /// cadenas/braseros/páginas/raíces/flores/velas según
    /// piso; el orden de braseros y «llevar de una en una»
    /// se leen como romperlos en salas distintas (golpe =
    /// cae una página/flor); el brote se defiende limpiando
    /// el Evento del Jardín con el contrato activo; el
    /// invocador primero cuenta élites del Jardín (Élite +
    /// mini-boss) hasta que exista invocador identificable.
    /// </summary>
    public static class MissionCatalog
    {
        public const int OfferSize = 3;

        /// <summary>1 objetivo de historia + 1 contrato por
        /// bajada (Bloque 3; antes 2).</summary>
        public const int MaxActive = 1;

        private static MissionDef C(string id, string name,
            string shortName, string description,
            MissionKind kind, int target, int reward,
            MissionScope scope, ContractTier tier,
            FloorStyle? floor, bool post = false,
            bool soul = false, bool lore = false) =>
            new MissionDef(id, name, shortName, description,
                kind, target, reward, scope, repeatable: true,
                tier, floor, post, soul, lore);

        private static readonly MissionDef[] Catalog =
        {
            // Forja
            C("forja.cadenas", "Cadenas frías", "Cadenas",
                "Rompe las 3 cadenas de la Forja sin curarte " +
                "entre la primera y la tercera.",
                MissionKind.Mechanism, 3, 125,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.Forja),
            C("forja.braseros", "La forja respira", "Braseros",
                "Enciende los 3 braseros de la Forja.",
                MissionKind.Mechanism, 3, 100,
                MissionScope.SingleRun, ContractTier.Accessible,
                FloorStyle.Forja),
            C("forja.alma_herrero", "El aprendiz", "Aprendiz",
                "Libera el alma menor atrapada en la Forja.",
                MissionKind.MinorSoul, 1, 100,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.Forja, soul: true),
            C("forja.elite_secundaria", "Mano libre",
                "Mano libre",
                "Derrota a la élite de la Forja usando solo " +
                "el arma secundaria.",
                MissionKind.EliteSecondary, 1, 150,
                MissionScope.SingleRun, ContractTier.Risk,
                FloorStyle.Forja),
            // Archivo
            C("archivo.paginas", "Nombres robados", "Páginas",
                "Devuelve las 3 páginas a sus atriles. Si te " +
                "golpean, se te cae una.",
                MissionKind.Mechanism, 3, 125,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.Archivo),
            C("archivo.silencio", "Silencio en la sala",
                "Silencio",
                "Limpia 2 salas del Archivo sin usar tu " +
                "habilidad.",
                MissionKind.ClearChambersNoAbility, 2, 125,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.Archivo),
            C("archivo.secreto", "Entre líneas", "Entre líneas",
                "Encuentra 1 secreto del Archivo. Acumulable " +
                "entre bajadas.",
                MissionKind.DiscoverSecrets, 1, 100,
                MissionScope.Persistent,
                ContractTier.Accessible, FloorStyle.Archivo,
                lore: true),
            C("archivo.escriba", "Tinta y agujas", "Escriba",
                "Rompe el sello del Archivo sin recibir daño " +
                "de proyectiles.",
                MissionKind.SealNoProjectiles, 1, 175,
                MissionScope.SingleRun, ContractTier.Risk,
                FloorStyle.Archivo),
            // Jardín de Ceniza
            C("jardin.raices", "Poda profunda", "Raíces",
                "Quema las 3 raíces del Jardín de Ceniza.",
                MissionKind.Mechanism, 3, 100,
                MissionScope.SingleRun, ContractTier.Accessible,
                FloorStyle.JardinDeCeniza),
            C("jardin.brote", "Que crezca", "Brote",
                "Defiende el brote del Jardín: limpia su " +
                "sala de Evento sin que caiga.",
                MissionKind.BroteDefense, 1, 150,
                MissionScope.SingleRun, ContractTier.Risk,
                FloorStyle.JardinDeCeniza),
            C("jardin.flores", "Flores para la Curandera",
                "Flores",
                "Recoge las 3 flores del Jardín. Si te " +
                "golpean, se te cae una.",
                MissionKind.Mechanism, 3, 125,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.JardinDeCeniza),
            C("jardin.invocador", "Corta la raíz madre",
                "Raíz madre",
                "Derrota primero a la raíz madre: élite y " +
                "mini-boss del Jardín en esta bajada.",
                MissionKind.InvokerFirst, 2, 125,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.JardinDeCeniza),
            // Catacumbas
            C("catacumbas.velas", "Luz para los nichos",
                "Velas",
                "Enciende las 4 velas de las Catacumbas.",
                MissionKind.Mechanism, 4, 100,
                MissionScope.SingleRun, ContractTier.Accessible,
                FloorStyle.Catacumbas),
            C("catacumbas.muros", "Muros huecos", "Muros",
                "Descubre 2 secretos tras muros agrietados " +
                "de las Catacumbas. Acumulable entre bajadas.",
                MissionKind.DiscoverSecrets, 2, 100,
                MissionScope.Persistent, ContractTier.Floor,
                FloorStyle.Catacumbas),
            C("catacumbas.alma_nicho", "Esperaba",
                "Esperaba",
                "Libera el alma menor del nicho en las " +
                "Catacumbas.",
                MissionKind.MinorSoul, 1, 100,
                MissionScope.SingleRun, ContractTier.Floor,
                FloorStyle.Catacumbas, soul: true),
            C("catacumbas.sin_revivir",
                "Sin segunda oportunidad", "Sin revivir",
                "Completa las Catacumbas y baja sin revivir.",
                MissionKind.FloorNoRevive, 1, 175,
                MissionScope.SingleRun, ContractTier.Risk,
                FloorStyle.Catacumbas),
            // Generales
            C("general.elites", "Caza de élites", "Élites",
                "Derrota 2 élites. Acumulable entre bajadas.",
                MissionKind.KillElites, 2, 150,
                MissionScope.Persistent, ContractTier.Floor,
                null),
            C("general.sin_curarte", "Sin curarte",
                "Sin curarte",
                "Limpia 2 salas sin recuperar vida: ni " +
                "tienda, ni descanso, ni revivir; las " +
                "mejoras que suben vida anulan (el escudo " +
                "no cuenta como curación).",
                MissionKind.ClearChambersNoHeal, 2, 125,
                MissionScope.SingleRun,
                ContractTier.Accessible, null),
            C("general.bajada_limpia", "Bajada limpia",
                "Bajada limpia",
                "Limpia un piso entero: sus 6 salas en una " +
                "bajada.",
                MissionKind.ClearFloorRooms, 6, 175,
                MissionScope.SingleRun, ContractTier.Floor,
                null),
            C("general.bolsa_llena", "Bolsa llena", "Bolsa",
                "Termina una bajada con 150 o más Rat Coin " +
                "en la bolsa.",
                MissionKind.BagAtRunEnd, 150, 150,
                MissionScope.SingleRun, ContractTier.Risk,
                null),
            // Cámara / post-final
            C("camara.tres_sellos", "Los tres sellos", "Sellos",
                "Rompe los 3 sellos en una misma bajada.",
                MissionKind.ClaimSeals, 3, 200,
                MissionScope.SingleRun, ContractTier.Risk,
                null),
            C("camara.tollan_sin_revivir",
                "Sin campana de repuesto", "Sin repuesto",
                "Vence a Tollan o a su eco sin revivir en " +
                "la bajada.",
                MissionKind.WinRun, 1, 200,
                MissionScope.SingleRun, ContractTier.Risk,
                null),
            C("post.eco_miniboss", "Eco con dientes", "Eco",
                "Derrota el eco de un mini-boss tras el " +
                "final.",
                MissionKind.EcoMiniBoss, 1, 175,
                MissionScope.SingleRun, ContractTier.Risk,
                null, post: true),
            C("post.vespera_despierta", "Vespera despierta",
                "Vespera",
                "Libera 3 almas menores en una bajada: 3 " +
                "ventanas más en Vespera.",
                MissionKind.MinorSoul, 3, 150,
                MissionScope.SingleRun, ContractTier.Risk,
                null, post: true, soul: true),
        };

        private static readonly ReadOnlyCollection<MissionDef>
            AllView = new ReadOnlyCollection<MissionDef>(Catalog);

        public static IReadOnlyList<MissionDef> All => AllView;

        public static MissionDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (MissionDef def in Catalog)
                if (def.Id == id)
                    return def;
            return null;
        }

        /// <summary>Id heredado (v0.4/v0.5) → contrato nuevo
        /// equivalente, o el mismo id si ya es nuevo, o null
        /// si no tiene equivalente (se sanea fuera sin romper
        /// el perfil).</summary>
        public static string MapLegacyId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (Find(id) != null)
                return id;
            switch (id)
            {
                case "muros-huecos": return "catacumbas.muros";
                case "sin-curarte":
                    return "general.sin_curarte";
                case "anillo-limpio":
                    return "general.bajada_limpia";
                case "general.anillo_limpio":
                    return "general.bajada_limpia";
                case "bolsa-llena": return "general.bolsa_llena";
                case "caza-elites":
                case "caza-cripta":
                case "exterminio": return "general.elites";
                case "almas-sector":
                case "tres-sellos":
                case "centro.tres_sellos":
                    return "camara.tres_sellos";
                case "campana-calla":
                case "centro.tollan_sin_revivir":
                    return "camara.tollan_sin_revivir";
                default: return null;
            }
        }

        /// <summary>Ids elegibles de un grupo (tier) con el
        /// contexto dado: piso ofrecido, post-final y almas
        /// menores disponibles para «Vespera despierta».</summary>
        public static List<string> EligibleIds(
            ContractTier tier,
            IReadOnlyCollection<string> excludedIds,
            IReadOnlyList<FloorStyle> offeredFloors,
            bool bellBroken, int minorSoulStylesAvailable,
            IReadOnlyCollection<FloorStyle>
                minorSoulFloors = null)
        {
            var excluded = excludedIds != null
                ? new HashSet<string>(excludedIds)
                : new HashSet<string>();
            var floors = offeredFloors != null
                ? new HashSet<FloorStyle>(offeredFloors)
                : new HashSet<FloorStyle>(
                    (FloorStyle[])Enum.GetValues(
                        typeof(FloorStyle)));
            var ids = new List<string>();
            foreach (MissionDef def in Catalog)
            {
                if (def.Tier != tier ||
                    excluded.Contains(def.Id))
                    continue;
                if (def.PostFinalOnly && !bellBroken)
                    continue;
                // Sin 3 pisos con alma menor disponible,
                // «Vespera despierta» es imposible: no se oferta.
                if (def.Id == "post.vespera_despierta" &&
                    minorSoulStylesAvailable < 3)
                    continue;
                if (def.Floor.HasValue &&
                    !floors.Contains(def.Floor.Value))
                    continue;
                // Contrato de alma menor de un piso sin almas
                // menores restantes: imposible, no se oferta.
                if (def.Kind == MissionKind.MinorSoul &&
                    def.Floor.HasValue &&
                    minorSoulFloors != null &&
                    !new HashSet<FloorStyle>(minorSoulFloors)
                        .Contains(def.Floor.Value))
                    continue;
                ids.Add(def.Id);
            }
            return ids;
        }

        /// <summary>
        /// Oferta 1-de-3 determinista por generación:
        /// [accesible, piso ofrecido, riesgo]. Nunca un
        /// contrato de piso imposible en la ruta (su piso debe
        /// estar entre los ofrecidos), nunca post-final antes
        /// de romper la campana, sin reloj: la rotación la
        /// mueve la generación. Sin repetir hasta agotar el
        /// grupo: el historial excluye lo ya ofrecido y solo
        /// cuando el grupo se agota vuelve a entrar. La
        /// accesible evita el piso de la tarjeta de piso
        /// cuando hay alternativa (accesible ≠ piso).
        /// </summary>
        public static string[] OfferFor(int generation,
            IReadOnlyCollection<string> excludedIds,
            IReadOnlyList<FloorStyle> offeredFloors,
            bool bellBroken,
            IReadOnlyCollection<string> historyIds = null,
            int minorSoulStylesAvailable = 99,
            IReadOnlyCollection<FloorStyle>
                minorSoulFloors = null)
        {
            if (generation < 0)
                generation = 0;
            var history = historyIds != null
                ? new HashSet<string>(historyIds)
                : new HashSet<string>();
            var chosen = new string[3];
            // Primero la de piso: la accesible se elige
            // evitando su piso si puede.
            foreach (ContractTier tier in new[]
                     {
                         ContractTier.Floor,
                         ContractTier.Accessible,
                         ContractTier.Risk,
                     })
            {
                var excluded = new List<string>();
                if (excludedIds != null)
                    excluded.AddRange(excludedIds);
                foreach (string id in chosen)
                    if (id != null)
                        excluded.Add(id);
                List<string> eligible = EligibleIds(tier,
                    excluded, offeredFloors, bellBroken,
                    minorSoulStylesAvailable, minorSoulFloors);
                if (eligible.Count == 0)
                    continue;
                // Accesible ≠ piso manda sobre el historial:
                // primero se filtra por piso distinto (si hay
                // alternativa) y dentro, lo no ofrecido.
                if (tier == ContractTier.Accessible &&
                    chosen[1] != null)
                {
                    FloorStyle? floorPick =
                        Find(chosen[1]).Floor;
                    var differentIds = eligible.FindAll(id =>
                    {
                        MissionDef def = Find(id);
                        return !def.Floor.HasValue ||
                            def.Floor != floorPick;
                    });
                    if (differentIds.Count > 0)
                        eligible = differentIds;
                }
                var fresh = eligible.FindAll(
                    id => !history.Contains(id));
                // Grupo agotado: nuevo ciclo con todo el grupo.
                List<string> poolIds = fresh.Count > 0
                    ? fresh : eligible;
                var pool = new List<MissionDef>();
                foreach (string id in poolIds)
                    pool.Add(Find(id));
                var rng = new SplitMix64(
                    0x4D495353494F4E53UL ^
                    ((ulong)(uint)generation *
                     0x9E3779B97F4A7C15UL) ^
                    ((ulong)(int)tier *
                     0xA24BAED4963EE407UL));
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = rng.NextInt(i + 1);
                    MissionDef swap = pool[i];
                    pool[i] = pool[j];
                    pool[j] = swap;
                }
                chosen[(int)tier] = pool[0].Id;
            }
            var result = new List<string>();
            foreach (string id in chosen)
                if (id != null)
                    result.Add(id);
            return result.ToArray();
        }

        /// <summary>Oferta sin contexto de pisos (compatibilidad:
        /// todos los estilos posibles).</summary>
        public static string[] OfferFor(int generation,
            IReadOnlyCollection<string> excludedIds)
        {
            return OfferFor(generation, excludedIds, null, false);
        }
    }

    /// <summary>
    /// Estado de contratos: oferta de 3 tarjetas ligada a los
    /// pisos ofrecidos, 1 activo, aparcado heredado que vuelve
    /// al quedar hueco, progreso y pago guardado al instante
    /// (gameplay acredita con TryCompleteContractPayment y
    /// guarda antes de anunciar; aquí solo se emite el payout
    /// con paymentId único por aceptación).
    /// </summary>
    public sealed class MissionTracker
    {
        private readonly List<MissionProgress> _active =
            new List<MissionProgress>();
        private readonly List<MissionProgress> _parked =
            new List<MissionProgress>();
        private readonly List<MissionDef> _offered =
            new List<MissionDef>();
        private readonly HashSet<string> _completedUnique =
            new HashSet<string>();
        private FloorStyle[] _offeredFloors;
        private bool _bellBroken;
        private int _roomsThisFloor;
        private FloorStyle? _currentFloor;
        private readonly HashSet<string> _offerHistory =
            new HashSet<string>();
        private int _minorSoulStylesAvailable = 99;
        private FloorStyle[] _minorSoulFloors;
        private string _activeAcceptanceId = string.Empty;
        private int _acceptanceCounter;

        /// <summary>Sube con cada cambio de progreso/estado:
        /// gameplay persiste en hitos sin guardar por frame.</summary>
        public int StateVersion { get; private set; }

        public MissionTracker(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            profile.Sanitize();
            for (int i = 0;
                 i < profile.missionActiveIds.Length; i++)
            {
                MissionDef def = MissionCatalog.Find(
                    profile.missionActiveIds[i]);
                if (def != null)
                    _active.Add(new MissionProgress(def,
                        profile.missionActiveProgress[i]));
            }
            for (int i = 0;
                 i < profile.missionParkedIds.Length; i++)
            {
                MissionDef def = MissionCatalog.Find(
                    profile.missionParkedIds[i]);
                if (def != null)
                    _parked.Add(new MissionProgress(def,
                        i < profile.missionParkedProgress.Length
                            ? profile.missionParkedProgress[i]
                            : 0));
            }
            foreach (string id in
                     profile.missionOfferHistoryIds ??
                     Array.Empty<string>())
                _offerHistory.Add(id);
            _acceptanceCounter =
                profile.missionAcceptanceCounter;
            _activeAcceptanceId =
                profile.missionActiveAcceptanceId ??
                string.Empty;
            // Hueco libre: el aparcado heredado vuelve a
            // activo con su progreso.
            PromoteParked();
            if (_active.Count > 0 &&
                string.IsNullOrEmpty(_activeAcceptanceId))
            {
                _activeAcceptanceId = NextAcceptanceId();
                // Persistido en el propio perfil: otra
                // aceptación futura nunca reutiliza el id.
                profile.missionActiveAcceptanceId =
                    _activeAcceptanceId;
                profile.missionAcceptanceCounter =
                    _acceptanceCounter;
            }
            foreach (string id in profile.missionOfferIds)
            {
                MissionDef def = MissionCatalog.Find(id);
                if (def != null)
                    _offered.Add(def);
            }
            foreach (string id in
                     profile.missionsCompletedUnique)
                _completedUnique.Add(id);
            OfferGeneration = profile.missionOfferGeneration;
            CompletedTotal = profile.missionsCompletedTotal;
            _bellBroken = profile.bellBroken;
        }

        public IReadOnlyList<MissionProgress> Active => _active;
        public IReadOnlyList<MissionProgress> Parked => _parked;
        public IReadOnlyList<MissionDef> Offered => _offered;
        public int OfferGeneration { get; private set; }
        public int CompletedTotal { get; private set; }
        public IReadOnlyCollection<string> OfferHistory =>
            _offerHistory;
        public string ActiveAcceptanceId =>
            _activeAcceptanceId;

        public bool IsUniqueCompleted(string id) =>
            id != null && _completedUnique.Contains(id);

        public bool IsActive(string id) =>
            FindActive(id) != null;

        /// <summary>Contexto de la próxima oferta: pisos
        /// ofrecidos de la bajada pendiente y post-final. Si
        /// la oferta guardada ya no encaja (piso imposible),
        /// se regenera.</summary>
        public void SetOfferContext(
            IReadOnlyList<FloorStyle> offeredFloors,
            bool bellBroken,
            IReadOnlyList<FloorStyle> minorSoulFloors = null)
        {
            _offeredFloors = offeredFloors != null
                ? new List<FloorStyle>(offeredFloors).ToArray()
                : null;
            _bellBroken = bellBroken;
            _minorSoulFloors = minorSoulFloors != null
                ? new List<FloorStyle>(minorSoulFloors)
                    .ToArray()
                : null;
            _minorSoulStylesAvailable =
                minorSoulFloors != null
                    ? minorSoulFloors.Count : 99;
            if (_active.Count > 0)
            {
                _offered.Clear();
                return;
            }
            foreach (MissionDef def in _offered)
            {
                if ((def.PostFinalOnly && !bellBroken) ||
                    (def.Id == "post.vespera_despierta" &&
                     _minorSoulStylesAvailable < 3) ||
                    (def.Kind == MissionKind.MinorSoul &&
                     def.Floor.HasValue &&
                     _minorSoulFloors != null &&
                     Array.IndexOf(_minorSoulFloors,
                         def.Floor.Value) < 0) ||
                    (def.Floor.HasValue &&
                     _offeredFloors != null &&
                     Array.IndexOf(_offeredFloors,
                         def.Floor.Value) < 0))
                {
                    RegenerateOffer();
                    return;
                }
            }
            if (_offered.Count != MissionCatalog.OfferSize)
                RegenerateOffer();
        }

        public void EnsureOffer()
        {
            if (_active.Count > 0)
            {
                _offered.Clear();
                return;
            }
            if (_offered.Count == MissionCatalog.OfferSize)
                return;
            RegenerateOffer();
        }

        /// <summary>Acepta 1 de las 3 tarjetas: las otras dos
        /// se retiran (1 contrato por bajada).</summary>
        public bool TryAccept(string id)
        {
            if (_active.Count >= MissionCatalog.MaxActive ||
                FindActive(id) != null ||
                IsUniqueCompleted(id))
                return false;
            for (int i = 0; i < _offered.Count; i++)
            {
                if (_offered[i].Id != id)
                    continue;
                MissionDef def = _offered[i];
                _offered.Clear();
                _active.Add(new MissionProgress(def, 0));
                _activeAcceptanceId = NextAcceptanceId();
                StateVersion++;
                return true;
            }
            return false;
        }

        /// <summary>Abandona el activo perdiendo su progreso
        /// (la UI confirma). El aparcado vuelve al recargar.</summary>
        public bool TryAbandon(string id)
        {
            MissionProgress progress = FindActive(id);
            if (progress == null)
                return false;
            _active.Remove(progress);
            _activeAcceptanceId = string.Empty;
            StateVersion++;
            // Hueco libre en la misma sesión: el aparcado
            // promueve ya, sin esperar a recargar.
            PromoteParked();
            return true;
        }

        private string NextAcceptanceId()
        {
            _acceptanceCounter =
                _acceptanceCounter == int.MaxValue
                    ? 1 : _acceptanceCounter + 1;
            return "a" + _acceptanceCounter;
        }

        private void PromoteParked()
        {
            while (_active.Count <
                       MissionCatalog.MaxActive &&
                   _parked.Count > 0)
            {
                _active.Add(_parked[0]);
                _parked.RemoveAt(0);
                _activeAcceptanceId = NextAcceptanceId();
                StateVersion++;
            }
        }

        public void OnRunStarted()
        {
            foreach (MissionProgress progress in _active)
            {
                if (progress.Def.Scope ==
                    MissionScope.SingleRun)
                    progress.Progress = 0;
                progress.VoidedThisRun = false;
            }
            _roomsThisFloor = 0;
            _currentFloor = null;
        }

        public void CloseRunAndRotateOffer()
        {
            foreach (MissionProgress progress in _active)
            {
                if (progress.Def.Scope ==
                    MissionScope.SingleRun)
                    progress.Progress = 0;
                progress.VoidedThisRun = false;
            }
            _roomsThisFloor = 0;
            _currentFloor = null;
            OfferGeneration = OfferGeneration == int.MaxValue
                ? 0 : OfferGeneration + 1;
            if (_active.Count == 0)
                RegenerateOffer();
            else
                _offered.Clear();
        }

        // ---------- Eventos de la Bajada ----------

        public List<MissionPayout> OnEnemyKilled(bool isElite) =>
            OnEnemyKilled(isElite, null, false);

        public List<MissionPayout> OnEnemyKilled(bool isElite,
            FloorStyle style) =>
            OnEnemyKilled(isElite, (FloorStyle?)style, false);

        public List<MissionPayout> OnEnemyKilled(bool isElite,
            FloorStyle? style, bool secondaryWeapon)
        {
            var payouts = Advance(MissionKind.KillEnemies, 1,
                style);
            if (isElite)
            {
                payouts.AddRange(Advance(
                    MissionKind.KillElites, 1, style));
                if (secondaryWeapon)
                    payouts.AddRange(Advance(
                        MissionKind.EliteSecondary, 1, style));
                if (style == FloorStyle.JardinDeCeniza)
                    payouts.AddRange(Advance(
                        MissionKind.InvokerFirst, 1, style));
            }
            return payouts;
        }

        public List<MissionPayout> OnChamberCleared() =>
            OnChamberCleared(null, null);

        public List<MissionPayout> OnChamberCleared(
            FloorStyle? style, FloorRoomRole? role)
        {
            var payouts = Advance(MissionKind.ClearChambers,
                1, style);
            payouts.AddRange(Advance(
                MissionKind.ClearChambersNoHeal, 1, style));
            payouts.AddRange(Advance(
                MissionKind.ClearChambersNoAbility, 1, style));
            if (style.HasValue)
            {
                if (_currentFloor != style)
                {
                    _currentFloor = style;
                    _roomsThisFloor = 1; // Entrada limpia
                }
                _roomsThisFloor++;
                foreach (MissionProgress progress in
                         new List<MissionProgress>(_active))
                {
                    if (progress.Def.Kind !=
                        MissionKind.ClearFloorRooms ||
                        progress.VoidedThisRun)
                        continue;
                    progress.Progress = Math.Min(
                        progress.Def.Target, _roomsThisFloor);
                    if (progress.Progress >=
                        progress.Def.Target)
                        payouts.Add(Complete(progress));
                }
                if (style == FloorStyle.JardinDeCeniza &&
                    role == FloorRoomRole.Evento)
                    payouts.AddRange(Advance(
                        MissionKind.BroteDefense, 1, style));
            }
            return payouts;
        }

        /// <summary>Entrar en un piso nuevo reinicia el conteo
        /// de «piso entero»: la Entrada segura nace limpia y
        /// CUENTA (1/6); las otras 5 salas se limpian en
        /// combate. Sin esto «Bajada limpia» (6) era imposible:
        /// solo hay 5 encuentros por piso.</summary>
        public void OnFloorEntered(FloorStyle style)
        {
            _currentFloor = style;
            _roomsThisFloor = 1;
            foreach (MissionProgress progress in _active)
                if (progress.Def.Kind ==
                        MissionKind.ClearFloorRooms &&
                    !progress.VoidedThisRun &&
                    progress.Progress < 1)
                {
                    progress.Progress = 1;
                    StateVersion++;
                }
        }

        /// <summary>Salas limpias contadas en el piso actual
        /// (Entrada incluida), para HUD/tests de flujo.</summary>
        public int RoomsThisFloor => _roomsThisFloor;

        public List<MissionPayout> OnSealClaimed() =>
            OnSealClaimed(null, false, false);

        public List<MissionPayout> OnSealClaimed(
            FloorStyle? style, bool projectileDamageTaken,
            bool revivedThisFloor)
        {
            var payouts = Advance(MissionKind.ClaimSeals, 1,
                null);
            if (!projectileDamageTaken)
                payouts.AddRange(Advance(
                    MissionKind.SealNoProjectiles, 1, style));
            if (!revivedThisFloor)
                payouts.AddRange(Advance(
                    MissionKind.FloorNoRevive, 1, style));
            return payouts;
        }

        public List<MissionPayout> OnSecretDiscovered() =>
            OnSecretDiscovered(null);

        public List<MissionPayout> OnSecretDiscovered(
            FloorStyle? style) =>
            Advance(MissionKind.DiscoverSecrets, 1, style);

        public List<MissionPayout> OnMechanismBroken(
            FloorStyle style) =>
            Advance(MissionKind.Mechanism, 1, style);

        public List<MissionPayout> OnMinorSoulFreed(
            FloorStyle style) =>
            Advance(MissionKind.MinorSoul, 1, style,
                anyFloorWhenNoFloor: true);

        public List<MissionPayout> OnMiniBossDefeated(
            FloorStyle style, bool isEco)
        {
            var payouts = new List<MissionPayout>();
            if (isEco)
                payouts.AddRange(Advance(
                    MissionKind.EcoMiniBoss, 1, null));
            return payouts;
        }

        /// <summary>Curarse anula «sin curarte» y reinicia las
        /// cadenas si ya rompiste alguna.</summary>
        public void OnHealUsed()
        {
            foreach (MissionProgress progress in _active)
            {
                if (progress.Def.Kind ==
                    MissionKind.ClearChambersNoHeal)
                {
                    progress.Progress = 0;
                    progress.VoidedThisRun = true;
                    StateVersion++;
                }
                if (progress.Def.Id == "forja.cadenas" &&
                    progress.Progress != 0)
                {
                    progress.Progress = 0;
                    StateVersion++;
                }
            }
        }

        /// <summary>Usar la habilidad anula «silencio».</summary>
        public void OnAbilityUsed()
        {
            foreach (MissionProgress progress in _active)
                if (progress.Def.Kind ==
                        MissionKind.ClearChambersNoAbility &&
                    !progress.VoidedThisRun)
                {
                    progress.Progress = 0;
                    progress.VoidedThisRun = true;
                    StateVersion++;
                }
        }

        /// <summary>Golpe recibido: cae una página/flor.</summary>
        public void OnPlayerHit()
        {
            foreach (MissionProgress progress in _active)
                if ((progress.Def.Id == "archivo.paginas" ||
                     progress.Def.Id == "jardin.flores") &&
                    progress.Progress > 0)
                {
                    progress.Progress--;
                    StateVersion++;
                }
        }

        public List<MissionPayout> OnRunEnded(int bagAtEnd,
            bool won) => OnRunEnded(bagAtEnd, won, false);

        public List<MissionPayout> OnRunEnded(int bagAtEnd,
            bool won, bool revivedThisRun)
        {
            if (bagAtEnd < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(bagAtEnd), "Bolsa negativa.");
            var payouts = new List<MissionPayout>();
            foreach (MissionProgress progress in
                     new List<MissionProgress>(_active))
            {
                bool complete = false;
                if (progress.Def.Kind ==
                    MissionKind.BagAtRunEnd)
                {
                    progress.Progress = Math.Min(bagAtEnd,
                        progress.Def.Target);
                    complete = bagAtEnd >= progress.Def.Target;
                }
                else if (progress.Def.Kind ==
                         MissionKind.WinRun && won &&
                         !revivedThisRun)
                {
                    progress.Progress = progress.Def.Target;
                    complete = true;
                }
                if (complete)
                    payouts.Add(Complete(progress));
            }
            return payouts;
        }

        public void NoteExternalCompletion()
        {
            if (CompletedTotal < int.MaxValue)
                CompletedTotal++;
        }

        public void ApplyToProfile(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(
                    nameof(profile));
            WriteParallel(_active,
                out profile.missionActiveIds,
                out profile.missionActiveProgress);
            WriteParallel(_parked,
                out profile.missionParkedIds,
                out profile.missionParkedProgress);
            var offer = new string[_offered.Count];
            for (int i = 0; i < _offered.Count; i++)
                offer[i] = _offered[i].Id;
            profile.missionOfferIds = offer;
            var unique = new List<string>(_completedUnique);
            unique.Sort(StringComparer.Ordinal);
            profile.missionsCompletedUnique = unique.ToArray();
            profile.missionOfferGeneration = OfferGeneration;
            profile.missionsCompletedTotal = CompletedTotal;
            var history = new List<string>(_offerHistory);
            history.Sort(StringComparer.Ordinal);
            profile.missionOfferHistoryIds = history.ToArray();
            profile.missionActiveAcceptanceId =
                _active.Count > 0
                    ? _activeAcceptanceId : string.Empty;
            profile.missionAcceptanceCounter =
                _acceptanceCounter;
        }

        private static void WriteParallel(
            List<MissionProgress> source, out string[] ids,
            out int[] progress)
        {
            ids = new string[source.Count];
            progress = new int[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                ids[i] = source[i].Def.Id;
                progress[i] = source[i].Progress;
            }
        }

        private void RegenerateOffer()
        {
            var excluded = new List<string>(_completedUnique);
            foreach (MissionProgress progress in _active)
                excluded.Add(progress.Def.Id);
            foreach (MissionProgress progress in _parked)
                excluded.Add(progress.Def.Id);
            // Grupo agotado en el historial: se limpia ese
            // grupo para que el nuevo ciclo no repita la
            // misma terna por generación.
            foreach (ContractTier tier in
                     Enum.GetValues(typeof(ContractTier)))
            {
                List<string> eligible =
                    MissionCatalog.EligibleIds(tier, excluded,
                        _offeredFloors, _bellBroken,
                        _minorSoulStylesAvailable,
                        _minorSoulFloors);
                if (eligible.Count > 0 &&
                    eligible.TrueForAll(
                        id => _offerHistory.Contains(id)))
                    foreach (string id in eligible)
                        _offerHistory.Remove(id);
            }
            _offered.Clear();
            foreach (string id in MissionCatalog.OfferFor(
                         OfferGeneration, excluded,
                         _offeredFloors, _bellBroken,
                         _offerHistory,
                         _minorSoulStylesAvailable,
                         _minorSoulFloors))
            {
                MissionDef def = MissionCatalog.Find(id);
                if (def != null)
                {
                    _offered.Add(def);
                    _offerHistory.Add(id);
                }
            }
            StateVersion++;
        }

        private MissionProgress FindActive(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (MissionProgress progress in _active)
                if (progress.Def.Id == id)
                    return progress;
            return null;
        }

        private List<MissionPayout> Advance(MissionKind kind,
            int amount, FloorStyle? style,
            bool anyFloorWhenNoFloor = false)
        {
            var payouts = new List<MissionPayout>();
            foreach (MissionProgress progress in
                     new List<MissionProgress>(_active))
            {
                if (progress.Def.Kind != kind ||
                    progress.VoidedThisRun)
                    continue;
                if (progress.Def.Floor.HasValue &&
                    style.HasValue &&
                    progress.Def.Floor.Value != style.Value)
                    continue;
                if (progress.Def.Floor.HasValue &&
                    !style.HasValue &&
                    !anyFloorWhenNoFloor)
                    continue;
                progress.Progress = Math.Min(
                    progress.Def.Target,
                    progress.Progress + amount);
                StateVersion++;
                if (progress.Progress >= progress.Def.Target)
                    payouts.Add(Complete(progress));
            }
            return payouts;
        }

        private MissionPayout Complete(MissionProgress progress)
        {
            _active.Remove(progress);
            // paymentId único por ACEPTACIÓN (contador
            // persistente asignado al aceptar/promover):
            // abandonar y reaceptar el mismo contrato paga
            // con otro id; repetir el mismo cierre no repaga.
            string acceptance =
                string.IsNullOrEmpty(_activeAcceptanceId)
                    ? NextAcceptanceId()
                    : _activeAcceptanceId;
            string paymentId = progress.Def.Id + "#" +
                acceptance;
            _activeAcceptanceId = string.Empty;
            if (CompletedTotal < int.MaxValue)
                CompletedTotal++;
            if (!progress.Def.Repeatable)
                _completedUnique.Add(progress.Def.Id);
            StateVersion++;
            // Hueco libre en la misma sesión: promueve el
            // aparcado ya (con su progreso y aceptación nueva).
            PromoteParked();
            return new MissionPayout
            {
                Def = progress.Def,
                PaymentId = paymentId,
            };
        }
    }
}
