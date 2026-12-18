using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Alma con nombre del canon (oficio o menor).</summary>
    public sealed class SoulDef
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Trade { get; }
        /// <summary>Piso donde vive (menores: 3 por piso de
        /// oficio; Vera/Tollan sin piso de oficio).</summary>
        public FloorStyle? Floor { get; }
        public bool IsMinor { get; }
        /// <summary>Recuerdo en el memorial (menores) o frase
        /// de llegada (oficio), del documento aprobado.</summary>
        public string MemorialLine { get; }

        internal SoulDef(string id, string name, string trade,
            FloorStyle? floor, bool isMinor, string line)
        {
            Id = id;
            DisplayName = name;
            Trade = trade;
            Floor = floor;
            IsMinor = isMinor;
            MemorialLine = line;
        }
    }

    /// <summary>
    /// Catálogo de almas aprobado: Mara, Sabela, Ivo, Odilia,
    /// Bruno, Vera + 12 menores. Tollan y el Vesperano no
    /// cuentan como almas liberables de Vespera % (Tollan
    /// queda de campanero vigilante; el Vesperano es el
    /// protagonista con cuerpo propio).
    /// </summary>
    public static class SoulCatalog
    {
        private static readonly ReadOnlyCollection<SoulDef>
            AllView = new ReadOnlyCollection<SoulDef>(
                new List<SoulDef>
                {
                    new SoulDef("mara", "Mara", "la Armera",
                        FloorStyle.Forja, false,
                        "¿Una rata con mi arma? …Está bien. " +
                        "Dispara mejor que Tollan."),
                    new SoulDef("sabela", "Sabela",
                        "la Bibliotecaria",
                        FloorStyle.Archivo, false,
                        "Tu nombre no está. Lo busqué cien " +
                        "años. Perdón."),
                    new SoulDef("ivo", "Ivo", "el Campanero",
                        FloorStyle.Archivo, false,
                        "Escucha: grave, agudo, doble. " +
                        "Tollan siempre avisa. Yo ya no."),
                    new SoulDef("odilia", "Odilia",
                        "la Curandera",
                        FloorStyle.JardinDeCeniza, false,
                        "Ven, rata valiente. Hasta las almas " +
                        "necesitan venda."),
                    new SoulDef("bruno", "Bruno",
                        "el Sepulturero",
                        FloorStyle.Catacumbas, false,
                        "Cien años contando muertos y llegas " +
                        "tú, que no cuentas."),
                    new SoulDef("vera", "Vera", "la Vendedora",
                        null, false,
                        "Rat Coin, querido. Los muertos no " +
                        "dan crédito."),
                    // 12 menores: una ventana por alma.
                    Minor("tomas-aprendiz", "Tomás",
                        "el aprendiz", FloorStyle.Forja,
                        "Quemó su primer guante y se rió " +
                        "una semana."),
                    Minor("rua-fuellera", "Rúa", "la fuellera",
                        FloorStyle.Forja,
                        "El fuelle sonaba como la ciudad " +
                        "respirando."),
                    Minor("elias-herrero", "Elías",
                        "el herrero ciego", FloorStyle.Forja,
                        "Reconocía cada arma por el sonido."),
                    Minor("ines-copista", "Inés", "la copista",
                        FloorStyle.Archivo,
                        "Copiaba nombres para que nadie se " +
                        "perdiera."),
                    Minor("pablo-cartero", "Pablo",
                        "el cartero", FloorStyle.Archivo,
                        "Sabía cada calle. Como tú, mensajero."),
                    Minor("lia-indice", "Lía",
                        "la niña del índice",
                        FloorStyle.Archivo,
                        "Se escondía entre atriles a leer " +
                        "finales."),
                    Minor("rosa-florista", "Rosa",
                        "la florista",
                        FloorStyle.JardinDeCeniza,
                        "Vendía flores de brasa los días de " +
                        "lluvia."),
                    Minor("simon-jardinero", "Simón",
                        "el jardinero",
                        FloorStyle.JardinDeCeniza,
                        "Podaba espinas cantando bajito."),
                    Minor("alba-partera", "Alba",
                        "la partera",
                        FloorStyle.JardinDeCeniza,
                        "Recibió a media Vespera en este mundo."),
                    Minor("hugo-velero", "Hugo", "el velero",
                        FloorStyle.Catacumbas,
                        "Encendía velas para los que volvían " +
                        "tarde."),
                    Minor("marta-panadera", "Marta",
                        "la panadera", FloorStyle.Catacumbas,
                        "Su pan llegaba antes que la campana."),
                    Minor("leon-vigilante", "León",
                        "el vigilante", FloorStyle.Catacumbas,
                        "Dormía de día. La ciudad dormía " +
                        "tranquila."),
                });

        private static SoulDef Minor(string id, string name,
            string trade, FloorStyle floor, string line) =>
            new SoulDef(id, name, trade, floor, true, line);

        public static IReadOnlyList<SoulDef> All => AllView;

        /// <summary>Total del canon para Vespera %.</summary>
        public static int TotalSouls => AllView.Count;

        public static SoulDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (SoulDef soul in AllView)
                if (soul.Id == id)
                    return soul;
            return null;
        }

        /// <summary>Alma guía/de oficio de un piso, o null en
        /// Taller/Cripta Baja (sin alma de oficio nueva: dan
        /// reliquia/atajo y almas menores del piso vecino…
        /// en la práctica, alma menor de oficio rotando).</summary>
        public static SoulDef GuideFor(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja: return Find("mara");
                case FloorStyle.Archivo: return Find("sabela");
                case FloorStyle.JardinDeCeniza:
                    return Find("odilia");
                case FloorStyle.Catacumbas:
                    return Find("bruno");
                default: return null;
            }
        }
    }

    /// <summary>
    /// Estado de historia derivado del perfil (una sola
    /// fuente de verdad: soulsFreedIds + pasos de sello +
    /// bellBroken; nunca contadores paralelos).
    /// </summary>
    public static class StoryState
    {
        /// <summary>Vespera despierta %: almas con nombre
        /// liberadas sobre el total del canon. Nunca del
        /// soulsFreedTotal legado farmeable.</summary>
        public static int VesperaPercent(ProfileData profile)
        {
            if (profile == null)
                return 0;
            return SoulsFreedCount(profile) * 100 /
                   SoulCatalog.TotalSouls;
        }

        public static int SoulsFreedCount(ProfileData profile)
        {
            if (profile == null)
                return 0;
            int freed = 0;
            foreach (SoulDef soul in SoulCatalog.All)
                if ((profile.soulsFreedIds != null &&
                     Array.IndexOf(profile.soulsFreedIds,
                         soul.Id) >= 0) ||
                    // Legado sin sanear: maraFreed vale como
                    // alma de Mara liberada.
                    (soul.Id == "mara" && profile.maraFreed))
                    freed++;
            return freed;
        }

        /// <summary>
        /// Derivación fina de acto (registrada en Bloque 1):
        /// 0 rata/Mara atrapada; Mara liberada ⇒ 1; sello de
        /// Forja roto ⇒ 2 (Archivo/Jardín en cualquier orden
        /// mantienen 2 hasta completar ambos); tres cadenas
        /// de historia ⇒ 3 (Cámara); campana rota ⇒ 4. Si el
        /// acto guardado es mayor, manda el mayor (nunca baja).
        /// </summary>
        public static int DerivedAct(ProfileData profile)
        {
            if (profile == null)
                return 0;
            int act = 0;
            if (profile.maraFreed)
                act = 1;
            if (profile.sealForjaStep >= 3)
                act = 2;
            if (profile.sealForjaStep >= 3 &&
                profile.sealArchivoStep >= 3 &&
                profile.sealJardinStep >= 3)
                act = 3;
            if (profile.bellBroken)
                act = 4;
            return Math.Max(act,
                Math.Min(4, Math.Max(0, profile.storyAct)));
        }

        /// <summary>Id de cadena de sello con paso persistente,
        /// o null (Catacumbas/Taller/Cripta Baja no tienen
        /// campo de paso v7: su sello roto se deriva del alma
        /// liberada o del marcador de lore).</summary>
        public static string SealChainId(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja: return "forja";
                case FloorStyle.Archivo: return "archivo";
                case FloorStyle.JardinDeCeniza:
                    return "jardin";
                default: return null;
            }
        }

        public static int SealStep(ProfileData profile,
            FloorStyle style)
        {
            if (profile == null)
                return 0;
            switch (style)
            {
                case FloorStyle.Forja:
                    return profile.sealForjaStep;
                case FloorStyle.Archivo:
                    return profile.sealArchivoStep;
                case FloorStyle.JardinDeCeniza:
                    return profile.sealJardinStep;
                default:
                    return IsSealBroken(profile, style)
                        ? 3 : 0;
            }
        }

        /// <summary>Sello de historia de un piso ya roto para
        /// siempre (repetirlo da eco/contrato/almas menores,
        /// no repite la liberación).</summary>
        public static bool IsSealBroken(ProfileData profile,
            FloorStyle style)
        {
            if (profile == null)
                return false;
            if (profile.bellBroken)
                return true;
            string chain = SealChainId(style);
            if (chain != null)
                return SealStep(profile, style) >= 3;
            if (profile.sealBrokenFloorIds != null &&
                Array.IndexOf(profile.sealBrokenFloorIds,
                    SealMarkerId(style)) >= 0)
                return true;
            SoulDef guide = SoulCatalog.GuideFor(style);
            if (guide != null)
                return profile.soulsFreedIds != null &&
                       Array.IndexOf(profile.soulsFreedIds,
                           guide.Id) >= 0;
            // Legado sin sanear: el marcador vivía en lore.
            return profile.loreFoundIds != null &&
                   Array.IndexOf(profile.loreFoundIds,
                       SealMarkerId(style)) >= 0;
        }

        public static string SealMarkerId(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Taller:
                    return "sello-taller";
                case FloorStyle.CriptaBaja:
                    return "sello-cripta-baja";
                case FloorStyle.Catacumbas:
                    return "sello-catacumbas";
                default:
                    return "sello-" + style.ToString()
                        .ToLowerInvariant();
            }
        }

        /// <summary>
        /// Romper el sello de un piso (evento compuesto sobre
        /// el perfil; el llamante guarda una vez y anuncia
        /// después): paso 3, alma guía liberada y cuerpo que
        /// desbloquea (Mara/Ivo/Bruno). Idempotente.
        /// Devuelve el alma liberada por primera vez, o null.
        /// </summary>
        public static SoulDef ApplySealBroken(
            ProfileData profile, FloorStyle style)
        {
            if (profile == null)
                throw new ArgumentNullException(
                    nameof(profile));
            string chain = SealChainId(style);
            if (chain != null)
                ProfileProgress.TryAdvanceSealStep(
                    profile, chain, 3);
            // Marcador de sello en su campo propio para todo
            // piso (loreFoundIds es solo lore de secretos).
            if (profile.sealBrokenFloorIds == null ||
                Array.IndexOf(profile.sealBrokenFloorIds,
                    SealMarkerId(style)) < 0)
            {
                profile.sealBrokenFloorIds =
                    ProfileData.AppendId(
                        profile.sealBrokenFloorIds ??
                        Array.Empty<string>(),
                        SealMarkerId(style));
            }
            SoulDef freed = null;
            SoulDef guide = SoulCatalog.GuideFor(style);
            if (guide != null &&
                ProfileProgress.TryFreeSoul(profile, guide.Id))
                freed = guide;
            // Cuerpos: Mara (Forja), Ivo (Archivo, su nombre
            // vuelve con Sabela), Bruno (Catacumbas).
            switch (style)
            {
                case FloorStyle.Forja:
                    ProfileProgress.TryUnlockBody(
                        profile, BodyCatalog.MaraId);
                    break;
                case FloorStyle.Archivo:
                    if (ProfileProgress.TryFreeSoul(
                            profile, "ivo") && freed == null)
                        freed = SoulCatalog.Find("ivo");
                    ProfileProgress.TryUnlockBody(
                        profile, "ivo");
                    break;
                case FloorStyle.Catacumbas:
                    ProfileProgress.TryUnlockBody(
                        profile, "bruno");
                    break;
            }
            profile.storyAct = DerivedAct(profile);
            profile.Sanitize();
            return freed;
        }

        /// <summary>
        /// Final: la campana se rompe con la Última Bala
        /// disparada por el jugador. Vera se muda al
        /// campamento, Tollan queda de campanero vigilante y
        /// las almas construyen el cuerpo del Vesperano.
        /// Idempotente; perfiles con bellBroken previo ya
        /// están en post-final sin repetir la pelea.
        /// </summary>
        public static void ApplyBellBroken(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(
                    nameof(profile));
            profile.bellBroken = true;
            ProfileProgress.TryFreeSoul(profile, "vera");
            ProfileProgress.TryUnlockBody(
                profile, "vesperano");
            profile.storyAct = 4;
            profile.Sanitize();
        }

        /// <summary>Siguiente alma menor sin liberar de un
        /// piso (Evento). Taller/Cripta Baja rotan las de
        /// oficio aún atrapadas para no inflar el elenco.
        /// Null si ya no quedan.</summary>
        public static SoulDef NextMinorSoul(
            ProfileData profile, FloorStyle style)
        {
            foreach (SoulDef soul in SoulCatalog.All)
            {
                if (!soul.IsMinor)
                    continue;
                if (soul.Floor.HasValue &&
                    soul.Floor.Value != style &&
                    SoulCatalog.GuideFor(style) != null)
                    continue;
                if (profile == null ||
                    profile.soulsFreedIds == null ||
                    Array.IndexOf(profile.soulsFreedIds,
                        soul.Id) < 0)
                    return soul;
            }
            return null;
        }

        /// <summary>Estilos de piso donde aún se puede liberar
        /// un alma menor (Evento): base honesta para ofertar
        /// «Vespera despierta» (3 almas en una bajada exige 3
        /// pisos con alma disponible en la ruta).</summary>
        public static int MinorSoulStylesAvailable(
            ProfileData profile)
        {
            int count = 0;
            foreach (FloorStyle style in
                     Enum.GetValues(typeof(FloorStyle)))
                if (NextMinorSoul(profile, style) != null)
                    count++;
            return count;
        }

        public static List<FloorStyle>
            MinorSoulFloorStyles(ProfileData profile)
        {
            var styles = new List<FloorStyle>();
            foreach (FloorStyle style in
                     Enum.GetValues(typeof(FloorStyle)))
                if (NextMinorSoul(profile, style) != null)
                    styles.Add(style);
            return styles;
        }

        public static int MinorSoulsRemaining(
            ProfileData profile)
        {
            int count = 0;
            foreach (SoulDef soul in SoulCatalog.All)
            {
                if (!soul.IsMinor)
                    continue;
                if (profile == null ||
                    profile.soulsFreedIds == null ||
                    Array.IndexOf(profile.soulsFreedIds,
                        soul.Id) < 0)
                    count++;
            }
            return count;
        }

        /// <summary>Objeto de lore de secreto por piso (canon
        /// almas): id estable para loreFoundIds, solo lore.</summary>
        public static string LoreIdFor(FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja:
                    return "lore-molde-ultima-bala";
                case FloorStyle.Archivo:
                    return "lore-nombre-mensajero";
                case FloorStyle.JardinDeCeniza:
                    return "lore-flor-que-no-se-apaga";
                case FloorStyle.Catacumbas:
                    return "lore-pala-de-bruno";
                case FloorStyle.Taller:
                    return "lore-partitura-tanidos";
                default:
                    return "lore-libro-de-vera";
            }
        }

        /// <summary>Concede el lore del piso una sola vez
        /// (secreto). True si es nuevo.</summary>
        public static bool TryGrantLore(ProfileData profile,
            FloorStyle style)
        {
            if (profile == null)
                return false;
            string id = LoreIdFor(style);
            if (profile.loreFoundIds != null &&
                Array.IndexOf(profile.loreFoundIds, id) >= 0)
                return false;
            profile.loreFoundIds = ProfileData.AppendId(
                profile.loreFoundIds ?? Array.Empty<string>(),
                id);
            profile.Sanitize();
            return true;
        }

        /// <summary>Clave de frase del objetivo de historia
        /// visible (campamento/HUD), sin diario. Coherente con
        /// los pisos ofrecidos: si un piso ofrecido aún tiene
        /// su sello de historia por romper, ese es el objetivo;
        /// si no, el primer sello pendiente del canon. El
        /// llamante sustituye {porcentaje} en objective.vespera.</summary>
        public static string ObjectivePhraseKey(
            ProfileData profile)
        {
            return ObjectivePhraseKey(profile, null);
        }

        public static string ObjectivePhraseKey(
            ProfileData profile,
            IReadOnlyList<FloorStyle> offeredFloors)
        {
            if (profile == null || !profile.maraFreed)
                return "objective.mara";
            if (profile.bellBroken)
                return "objective.vespera";
            if (offeredFloors != null)
                foreach (FloorStyle style in offeredFloors)
                    if (!IsSealBroken(profile, style))
                        return SealObjectiveKey(style);
            if (profile.sealForjaStep < 3)
                return "objective.seal.forja";
            if (profile.sealArchivoStep < 3)
                return "objective.seal.archivo";
            if (profile.sealJardinStep < 3)
                return "objective.seal.jardin";
            if (!IsSealBroken(profile,
                    FloorStyle.Catacumbas))
                return "objective.seal.catacumbas";
            return "objective.camara";
        }

        /// <summary>Sellos de historia rotos (0..6): campamento
        /// y título pintan glifos reales, no ◇◇◇ fijo.</summary>
        public static int SealsBrokenCount(
            ProfileData profile)
        {
            int count = 0;
            foreach (FloorStyle style in
                     Enum.GetValues(typeof(FloorStyle)))
                if (IsSealBroken(profile, style))
                    count++;
            return count;
        }

        public static string SealObjectiveKey(
            FloorStyle style)
        {
            switch (style)
            {
                case FloorStyle.Forja:
                    return "objective.seal.forja";
                case FloorStyle.Archivo:
                    return "objective.seal.archivo";
                case FloorStyle.JardinDeCeniza:
                    return "objective.seal.jardin";
                case FloorStyle.Catacumbas:
                    return "objective.seal.catacumbas";
                case FloorStyle.Taller:
                    return "objective.seal.taller";
                case FloorStyle.CriptaBaja:
                    return "objective.seal.cripta_baja";
                case FloorStyle.AcueductoAhogado:
                    return "objective.seal.acueducto";
                case FloorStyle.BazarSepultado:
                    return "objective.seal.bazar";
                case FloorStyle.SalinaDeLagrimas:
                    return "objective.seal.salina";
                case FloorStyle.ObservatorioHundido:
                    return "objective.seal.observatorio";
                case FloorStyle.NeveraDeLaCiudad:
                    return "objective.seal.nevera";
                case FloorStyle.TeatroHundido:
                    return "objective.seal.teatro";
                case FloorStyle.TermasDeVapor:
                    return "objective.seal.termas";
                case FloorStyle.AstilleroSeco:
                    return "objective.seal.astillero";
                case FloorStyle.ColmenarDeCera:
                    return "objective.seal.colmenar";
                default:
                    return "objective.seal.mina";
            }
        }
    }
}
