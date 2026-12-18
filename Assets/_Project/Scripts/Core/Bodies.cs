using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Habilidad de cada cuerpo (fase 5 v0.4).</summary>
    public enum BodyAbilityKind
    {
        /// <summary>Rata: pulso del alma en área (daño, empuje y
        /// aturdimiento), la habilidad de siempre.</summary>
        SoulPulse,
        /// <summary>Mara: sobrecarga de la forja, disparo
        /// potenciado breve.</summary>
        Overcharge,
    }

    /// <summary>
    /// Definición de un cuerpo habitable por el alma (datos puros,
    /// sin Unity). Un alma, varios cuerpos: el equipamiento
    /// persistente y las armas son del alma y funcionan con
    /// cualquiera; lo que cambia es la especialidad.
    /// </summary>
    public sealed class BodyDef
    {
        public BodyDef(string id, string displayName, string shortName,
            string specialty, string description, float maxHp,
            float speed, float radius, BodyAbilityKind abilityKind,
            string abilityName, float abilityCooldown,
            float abilityDuration, float abilityDamageMultiplier,
            bool canCrossCracks, string spriteName)
        {
            Id = id;
            DisplayName = displayName;
            ShortName = shortName;
            Specialty = specialty;
            Description = description;
            MaxHp = maxHp;
            Speed = speed;
            Radius = radius;
            AbilityKind = abilityKind;
            AbilityName = abilityName;
            AbilityCooldown = abilityCooldown;
            AbilityDuration = abilityDuration;
            AbilityDamageMultiplier = abilityDamageMultiplier;
            CanCrossCracks = canCrossCracks;
            SpriteName = spriteName;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        /// <summary>Especialidad en una línea (tarjeta de selección).</summary>
        public string Specialty { get; }
        public string Description { get; }
        public float MaxHp { get; }
        public float Speed { get; }
        public float Radius { get; }
        public BodyAbilityKind AbilityKind { get; }
        public string AbilityName { get; }
        public float AbilityCooldown { get; }
        /// <summary>Solo sobrecarga: segundos de disparo potenciado.</summary>
        public float AbilityDuration { get; }
        /// <summary>Solo sobrecarga: multiplicador de daño (1,6 =
        /// +60%) mientras dura.</summary>
        public float AbilityDamageMultiplier { get; }
        /// <summary>Solo la rata cabe por las grietas de los muros
        /// agrietados: los secretos son su ventaja permanente.</summary>
        public bool CanCrossCracks { get; }
        public string SpriteName { get; }
    }

    /// <summary>
    /// Catálogo de cuerpos (fase 5 v0.4) y misión principal de
    /// liberar a Mara. Balance (a probar en el Tecno):
    ///
    /// - Rata (recipiente temporal): 90 de vida, velocidad 4,75
    ///   (+10% sobre la base), radio 0,30, pulso del alma cada
    ///   6 s y cruza grietas (secretos). Frágil pero escurridiza.
    /// - Mara la Armera (primer cuerpo liberado): números base
    ///   validados, 100 de vida y velocidad 4,3, radio 0,38,
    ///   sobrecarga +60% de daño durante 4 s cada 12 s. No cabe
    ///   por las grietas: bajar con Mara renuncia a los secretos
    ///   de esa bajada, así la rata nunca queda inútil.
    ///
    /// Ivo y Bruno no existen todavía: su «acelerar cuerpos» de la
    /// tienda del campamento sigue «Pronto» y Mara no se compra,
    /// se libera jugando.
    /// </summary>
    public static class BodyCatalog
    {
        public const string RatId = "rata";
        public const string MaraId = "mara";
        public const string IvoId = "ivo";
        public const string BrunoId = "bruno";
        public const string OdiliaId = "odilia";
        public const string VeraId = "vera";
        public const string SabelaId = "sabela";
        public const string VesperanoId = "vesperano";

        /// <summary>Misión principal única: liberar el alma de
        /// Mara. No ocupa hueco de contrato (fase 3) ni sale en la
        /// oferta; paga una sola vez a la bolsa, en la escala B de
        /// contratos (75–200), con la misma regla de riesgo: si
        /// mueres pierdes la mitad de lo pagado, pero Mara queda
        /// liberada para siempre (se guarda al momento).</summary>
        public const string MaraMissionId = "liberar-mara";
        public const string MaraMissionName = "Libera a Mara";
        public const int MaraMissionReward = 150;

        /// <summary>Pista corta de la tarjeta bloqueada
        /// (correcciones fase 5): cabe en la tarjeta sin
        /// encoger; el detalle vive en el objetivo del
        /// campamento y en el HUD de la bajada.</summary>
        public const string MaraLockedHint =
            "Libera su alma tras un sello (USAR).";

        /// <summary>Aviso de liberación para banner y línea de
        /// recompensa (correcciones fase 5): corto, dentro del
        /// presupuesto de avisos; la frase de Mara va al
        /// resumen, no al banner.</summary>
        public static readonly string MaraFreedNoticeText =
            "¡Mara liberada! +" + MaraMissionReward +
            " Rat Coin a la bolsa";

        /// <summary>Aviso al romper un muro hueco con Mara:
        /// los secretos son ventaja exclusiva de la rata, así
        /// que ni se descubre para el contrato ni paga.</summary>
        public const string MaraWallNoticeText =
            "Muro hueco roto: Mara no cabe por la grieta.";

        public const string MaraFreedPhrase =
            "«…¿Una rata? Llevo cien años en la campana y me " +
            "rescata una rata. Vale. La forja es tuya, alma.»";

        public const string MaraCampPhrase =
            "Mara mantiene la forja encendida en el campamento: " +
            "«Baja, rompe sellos y vuelve. Yo guardo el fuego.»";

        public static readonly BodyDef Rat = new BodyDef(
            RatId, "La Rata", "Rata",
            "Rápida y escurridiza: cruza grietas y secretos",
            "Recipiente temporal del alma. Pequeña y veloz, " +
            "frágil: 90 de vida. Su pulso del alma aturde y " +
            "empuja. Solo ella cabe por las grietas.",
            maxHp: 90f, speed: 4.75f, radius: 0.30f,
            BodyAbilityKind.SoulPulse, "Pulso del alma",
            abilityCooldown: 6f, abilityDuration: 0f,
            abilityDamageMultiplier: 1f,
            canCrossCracks: true, spriteName: "player");

        public static readonly BodyDef Mara = new BodyDef(
            MaraId, "Mara la Armera", "Mara",
            "Equilibrada: sobrecarga de daño, no cabe por grietas",
            "Primer cuerpo liberado. 100 de vida y velocidad " +
            "base; su sobrecarga potencia el daño +60% durante " +
            "4 s. No cabe por las grietas de los secretos.",
            maxHp: 100f, speed: 4.3f, radius: 0.38f,
            BodyAbilityKind.Overcharge, "Sobrecarga",
            abilityCooldown: 12f, abilityDuration: 4f,
            abilityDamageMultiplier: 1.6f,
            canCrossCracks: false, spriteName: "mara");

        // Cuerpos del canon (Bloque 3): Ivo tras Archivo,
        // Bruno tras Catacumbas, Vesperano tras romper la
        // campana. Sprite placeholder de Mara hasta el lote
        // de personajes (personajes de último, sin arte
        // nuevo en este bloque): deuda de Arte documentada.
        public static readonly BodyDef Ivo = new BodyDef(
            IvoId, "Ivo el Campanero", "Ivo",
            "Rápido: tañido propio frecuente, frágil",
            "Cuerpo de Ivo, liberado con Sabela en el " +
            "Archivo. 85 de vida, veloz; su pulso-tañido " +
            "aturde cada 5 s. No cabe por grietas.",
            maxHp: 85f, speed: 4.6f, radius: 0.34f,
            // HUECO DECLARADO: habilidad de Ivo pendiente
            // de decision de Alvaro (A tanido que aturde /
            // B ritmo que acelera / C eco que repite
            // disparos). Se deja el pulso existente sin
            // inventar la definitiva.
            BodyAbilityKind.SoulPulse, "Tañido propio",
            abilityCooldown: 5f, abilityDuration: 0f,
            abilityDamageMultiplier: 1f,
            canCrossCracks: false, spriteName: "ivo");

        public static readonly BodyDef Bruno = new BodyDef(
            BrunoId, "Bruno el Sepulturero", "Bruno",
            "Pesado: mucha vida, sobrecarga corta",
            "Cuerpo de Bruno, liberado en las Catacumbas. " +
            "130 de vida y paso lento; sobrecarga +60% " +
            "durante 3 s. No cabe por grietas.",
            maxHp: 130f, speed: 3.9f, radius: 0.42f,
            BodyAbilityKind.Overcharge, "Pala de bronce",
            abilityCooldown: 12f, abilityDuration: 3f,
            abilityDamageMultiplier: 1.6f,
            canCrossCracks: false, spriteName: "mara");

        public static readonly BodyDef Vesperano = new BodyDef(
            VesperanoId, "El Vesperano", "Vesperano",
            "Cuerpo propio: equilibrado y completo",
            "El cuerpo construido por las almas liberadas " +
            "tras romper la campana. 110 de vida, pulso " +
            "del alma cada 6 s. No cabe por grietas: la " +
            "rata sigue siendo la de los secretos.",
            maxHp: 110f, speed: 4.5f, radius: 0.38f,
            BodyAbilityKind.SoulPulse, "Pulso de Vespera",
            abilityCooldown: 6f, abilityDuration: 0f,
            abilityDamageMultiplier: 1f,
            canCrossCracks: false, spriteName: "mara");

        // Odilia Velo y mascara (13/13, pelo corregido):
        // curandera, flores de brasa que curan (habilidad
        // visual aprobada; numeros a balancear jugando).
        public static readonly BodyDef Odilia = new BodyDef(
            OdiliaId, "Odilia la Curandera", "Odilia",
            "Curandera: pulso que alivia, frágil",
            "Velo y máscara de espinas. 90 de vida; su " +
            "habilidad siembra flores de brasa que curan. " +
            "No cabe por grietas.",
            maxHp: 90f, speed: 4.4f, radius: 0.36f,
            BodyAbilityKind.SoulPulse, "Flores de brasa",
            abilityCooldown: 10f, abilityDuration: 0f,
            abilityDamageMultiplier: 1f,
            canCrossCracks: false, spriteName: "odilia");

        // Vera Ash Trader (13/13): vendedora de ceniza,
        // habilidad puesto/trueque (monedas).
        public static readonly BodyDef Vera = new BodyDef(
            VeraId, "Vera la Vendedora", "Vera",
            "Trueque: monedas y puesto, equilibrada",
            "Comercia con ceniza y nombres. 95 de vida; " +
            "su habilidad abre trueque. No cabe por grietas.",
            maxHp: 95f, speed: 4.35f, radius: 0.37f,
            BodyAbilityKind.Overcharge, "Trueque de ceniza",
            abilityCooldown: 12f, abilityDuration: 4f,
            abilityDamageMultiplier: 1.4f,
            canCrossCracks: false, spriteName: "vera");

        // Sabela Bibliotecaria catedral (13/13 tablero
        // 8807): nombres que vuelven/revela secretos.
        public static readonly BodyDef Sabela = new BodyDef(
            SabelaId, "Sabela la Bibliotecaria", "Sabela",
            "Revela secretos: nombres que vuelven",
            "Guarda los nombres de las almas. 92 de vida; " +
            "su habilidad revela secretos. No cabe por " +
            "grietas.",
            maxHp: 92f, speed: 4.4f, radius: 0.36f,
            BodyAbilityKind.SoulPulse, "Nombres que vuelven",
            abilityCooldown: 10f, abilityDuration: 0f,
            abilityDamageMultiplier: 1f,
            canCrossCracks: false, spriteName: "sabela");

        private static readonly ReadOnlyCollection<BodyDef> AllView =
            new ReadOnlyCollection<BodyDef>(
                new[] { Rat, Mara, Ivo, Bruno, Odilia, Vera,
                        Sabela, Vesperano });

        public static IReadOnlyList<BodyDef> All => AllView;

        public static BodyDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (BodyDef def in AllView)
                if (def.Id == id)
                    return def;
            return null;
        }

        /// <summary>La rata siempre está disponible; Mara solo tras
        /// liberarla jugando (nunca se compra).</summary>
        public static bool IsUnlocked(ProfileData profile, string id)
        {
            if (id == RatId)
                return true;
            if (profile == null)
                return false;
            if (id == MaraId)
                return profile.maraFreed;
            return profile.bodiesUnlockedIds != null &&
                   Array.IndexOf(profile.bodiesUnlockedIds,
                       id) >= 0;
        }

        /// <summary>Cuerpo elegido válido del perfil: cualquier
        /// valor corrupto o bloqueado cae a la rata.</summary>
        public static BodyDef SelectedBody(ProfileData profile)
        {
            if (profile != null &&
                IsUnlocked(profile, profile.selectedBodyId))
            {
                BodyDef def = Find(profile.selectedBodyId);
                if (def != null)
                    return def;
            }
            return Rat;
        }

        /// <summary>Elige cuerpo si está desbloqueado. False sin
        /// tocar el perfil si está bloqueado o no existe.</summary>
        public static bool TrySelectBody(ProfileData profile,
            string id)
        {
            if (profile == null || Find(id) == null ||
                !IsUnlocked(profile, id))
                return false;
            profile.selectedBodyId = id;
            return true;
        }

        /// <summary>
        /// Cámara donde Tollan atrapó el alma de Mara en esta
        /// bajada: la primera cámara de sello (por id) del Anillo,
        /// con su élite guardián de segunda oleada. Determinista
        /// por semilla porque el rol de sello rota con ella; el
        /// objetivo del HUD nombra su sector. Null solo si el mapa
        /// no tuviera cámaras de sello (no ocurre en el Anillo).
        /// </summary>
        public static RingChamber MaraSoulChamber(RingMap map)
        {
            if (map == null)
                return null;
            if (map.IsDescentFloor)
                return map.FloorStyle == FloorStyle.Forja
                    ? map.Chambers[map.Chambers.Length - 1] : null;
            RingChamber best = null;
            foreach (RingChamber chamber in map.Chambers)
            {
                if (chamber.Role != RingRole.Seal)
                    continue;
                if (best == null || chamber.Id < best.Id)
                    best = chamber;
            }
            return best;
        }

        /// <summary>
        /// Punto del alma dentro de su cámara: 2,3 unidades más
        /// adentro que el punto del sello (lejos de la puerta), sin
        /// obstáculos en ninguna plantilla y separado del sello más
        /// que el radio de uso, para que USAR no confunda ambos.
        /// </summary>
        public static Float2 MaraSoulPoint(RingChamber chamber)
        {
            if (chamber == null)
                throw new ArgumentNullException(nameof(chamber));
            Float2 seal = chamber.InteractablePoint;
            // Bajada: salas apiladas, el alma va al norte de
            // la sala del Sello (lejos de la escalera).
            if (chamber.Rect.MinY > 0f &&
                chamber.ExitDoorId >= 0)
                return new Float2(seal.X - 3.2f, seal.Y + 2.3f);
            bool north = chamber.Rect.MinY > 0f;
            return new Float2(seal.X,
                seal.Y + (north ? 2.3f : -2.3f));
        }
    }
}
