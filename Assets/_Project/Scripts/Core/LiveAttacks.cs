using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Fase de un ataque vivo: aviso (telegraph que se
    /// rellena) → golpe (daño solo dentro de la forma) →
    /// vulnerable (recompensa por esquivar) → recuperación.</summary>
    public enum LivePhase
    {
        Idle, Aviso, Golpe, Vulnerable, Recuperacion,
    }

    /// <summary>Papel anti-kiteo aprobado (Like 127/127): melee
    /// castiga de cerca; zona cae en tu posición; acercamiento
    /// cruza la sala; invocación persigue con tope.</summary>
    public enum AntiKiteoRole
    {
        Melee, Zone, Approach, Summon, Transform,
    }

    /// <summary>Ataque del piloto con los tiempos exactos de la
    /// spec consolidada (handoff ataques vivos). Donde la spec
    /// no da número se hereda el piloto v0.6 y se declara.</summary>
    public sealed class LiveAttackDef
    {
        public string Id { get; }
        /// <summary>Id de criatura: bestia-escoria (mini-boss),
        /// fuelle / escoria (Tenaza) / lapida (mecánicas v0.6)
        /// y tollan (boss).</summary>
        public string CreatureId { get; }
        /// <summary>1, 2 o 0 = ambas fases / sin fases.</summary>
        public int Phase { get; }
        public float Aviso { get; }
        public float Golpe { get; }
        public float Vulnerable { get; }
        /// <summary>Vulnerable corto si la carga no choca
        /// (0 = usar Vulnerable siempre).</summary>
        public float VulnerableAlt { get; }
        public float Recuperacion { get; }
        public TelegraphShape Shape { get; }
        public AntiKiteoRole Role { get; }
        /// <summary>Alcance real de la forma que daña.</summary>
        public float Range { get; }
        /// <summary>Semiancho (línea) o semiángulo (arco/cono).</summary>
        public float HalfWidth { get; }
        /// <summary>Instante del aviso en que la dirección se
        /// fija (0 = fijada desde el inicio del aviso).</summary>
        public float LockAtSeconds { get; }
        public float CooldownSeconds { get; }
        public string CauseKey => "ui.cause.ataque." + Id;
        public string SoundCue { get; }

        internal LiveAttackDef(string id, string creatureId,
            int phase, float aviso, float golpe, float vulnerable,
            float recuperacion, TelegraphShape shape,
            AntiKiteoRole role, float range, float halfWidth,
            string soundCue, float vulnerableAlt = 0f,
            float lockAtSeconds = 0f, float cooldownSeconds = 0f)
        {
            Id = id; CreatureId = creatureId; Phase = phase;
            Aviso = aviso; Golpe = golpe;
            Vulnerable = vulnerable; VulnerableAlt = vulnerableAlt;
            Recuperacion = recuperacion; Shape = shape;
            Role = role; Range = range; HalfWidth = halfWidth;
            SoundCue = soundCue;
            LockAtSeconds = lockAtSeconds;
            CooldownSeconds = cooldownSeconds;
        }

        public float VulnerableFor(bool crashed) =>
            crashed || VulnerableAlt <= 0f
                ? Vulnerable : VulnerableAlt;

        public float TotalSeconds(bool crashed = true) =>
            Aviso + Golpe + VulnerableFor(crashed) + Recuperacion;
    }

    /// <summary>Catálogo del piloto de ataques vivos v0.6.2:
    /// Lápida + Tollan + Forja (Bestia/Fuelle/Tenaza). Tiempos
    /// de SPEC-CONSOLIDADA.md del handoff (Like 127/127); el
    /// resto de familias sigue con las mecánicas v0.6 hasta su
    /// lote de capas. F2 al 55 % (la discrepancia del Carcelero
    /// al 50 % queda anotada sin resolver, decisión de Alvaro).</summary>
    public static class LiveAttacks
    {
        public const float Phase2Threshold = 0.55f;
        /// <summary>Daño recibido en vulnerable (ventana que
        /// premia esquivar bien, como la recuperación de
        /// Tollan v0.6).</summary>
        public const float VulnerableDamageMultiplier = 1.5f;
        // Distancias de disparador (la spec declara el tiempo
        // lejos; la distancia de lectura es del piloto).
        public const float FarDistance = 4.5f;
        public const float BestiaFarSeconds = 2f;
        public const float FuelleFarSeconds = 1.5f;
        public const float TollanFarSeconds = 3f;
        public const int TollanSummonCap = 2;
        /// <summary>Velocidad del frente de la onda del tañido
        /// (tol-12: hasta las paredes). El frente que daña y
        /// el anillo que se ve son el mismo radio: sin techo
        /// visual que lo oculte (revisión v0.6.2).</summary>
        public const float TollanWaveSpeed = 7f;
        /// <summary>Pinza doble Tenaza: hueco central seguro
        /// (spec/hoja). Dos arcos [20°, 75°] a cada lado del
        /// eje; el centro entre pinzas nunca daña y el
        /// telegraph dibuja esos dos arcos, no un sector.</summary>
        public const float PinzaSafeHalfAngleDeg = 20f;
        public const float PinzaArcHalfAngleDeg = 27.5f;
        public const float PinzaArcCenterOffsetDeg = 47.5f;
        /// <summary>Gate de simultaneidad (corrección
        /// revisión v0.6.2): máximo de telegraphs fuertes
        /// (aviso) simultáneos entre criaturas del piloto en
        /// una sala, Tollan incluido. El tercero espera en
        /// combate; la repetición de élite también.</summary>
        public const int MaxStrongTelegraphs = 2;
        /// <summary>B1 doble tañido: primer aviso 0,70 y
        /// segundo aviso propio 0,60 antes de la segunda
        /// onda (spec); no un aviso único de 1,30.</summary>
        public const float DoubleTanidoFirstAvisoSeconds =
            0.70f;
        public const float DoubleTanidoSecondAvisoSeconds =
            0.60f;

        public static bool CanStartStrongTelegraph(
            int activeStrongTelegraphs) =>
            activeStrongTelegraphs < MaxStrongTelegraphs;

        /// <summary>Repetición de élite: 0,35 s si el gate
        /// lo permite; con el gate lleno espera hueco
        /// (infinito = no arrancar hasta que se libere).</summary>
        public static float EliteRepeatDelaySeconds(
            int activeStrongTelegraphs) =>
            CanStartStrongTelegraph(activeStrongTelegraphs)
                ? 0.35f : float.PositiveInfinity;

        /// <summary>Salva/lluvia: daño solo en el instante
        /// del impacto. Esquivar a través salva (i-frames
        /// al impacto) y un tick compartido debido nunca se
        /// difiere a después de los i-frames: solapada con
        /// otra salva que ya dañó, queda absorbida.</summary>
        public static bool SalvoImpactHits(bool inside,
            bool dodgeIFrames, bool sharedCooldownActive) =>
            inside && !dodgeIFrames &&
            !sharedCooldownActive;

        /// <summary>Aturdir en aviso/golpe (telegraph/carga)
        /// cancela el ataque entero: forma, causa y fase se
        /// limpian, sin forma roja fantasma. Vulnerable y
        /// recuperación no se roban.</summary>
        public static bool StunCancelsLiveAttack(
            LivePhase phase) =>
            phase == LivePhase.Aviso ||
            phase == LivePhase.Golpe;

        public static LivePhase PhaseAfterStun(
            LivePhase phase) =>
            StunCancelsLiveAttack(phase)
                ? LivePhase.Idle : phase;

        /// <summary>En vulnerable no hay daño por contacto:
        /// castigar pegado es la recompensa por esquivar.</summary>
        public static bool ContactDamageAllowed(
            LivePhase phase) =>
            phase != LivePhase.Vulnerable;

        /// <summary>Marcador dorado de vulnerable: solo en
        /// vulnerable, nunca en recuperación.</summary>
        public static bool VulnerableMarkerVisible(
            LivePhase phase) =>
            phase == LivePhase.Vulnerable;

        public static float WaveFrontRadius(float startRadius,
            float elapsedSeconds, float maxRadius) =>
            System.Math.Min(maxRadius,
                startRadius + TollanWaveSpeed *
                    System.Math.Max(0f, elapsedSeconds));

        /// <summary>Diámetro del anillo que marca el frente:
        /// el doble del radio que daña, sin capar.</summary>
        public static float WaveVisualDiameter(float frontRadius) =>
            frontRadius * 2f;

        /// <summary>Diámetro final del anillo de aviso: el
        /// alcance real del ataque, sin techo.</summary>
        public static float AvisoRingDiameter(LiveAttackDef def) =>
            def.Range * 2f;

        /// <summary>¿El telegraph circular se centra en la
        /// posición marcada del jugador (salir esquiva) o en
        /// la criatura? Solo el círculo de zona/acercamiento
        /// va a la marca: el anillo (Ring) daña centrado en
        /// la criatura —onda, cerco, tirón, pulso,
        /// torbellino, espiral— y dibujarlo en la marca
        /// mentía la forma (revisión v0.6.5).</summary>
        public static bool TelegraphCenterIsMarked(
            TelegraphShape shape, AntiKiteoRole role) =>
            shape == TelegraphShape.Zone ||
            (shape == TelegraphShape.Circle &&
             (role == AntiKiteoRole.Zone ||
              role == AntiKiteoRole.Approach));

        /// <summary>Radio que daña el golpe de anillo/
        /// aterrizaje: el mismo que dibuja el telegraph
        /// (Range), sin sumar el radio del cuerpo —dañar
        /// fuera del círculo dibujado mentía la forma
        /// (revisión v0.6.5).</summary>
        public static float RingDamageRadius(
            LiveAttackDef def) => def.Range;

        /// <summary>Cerco de nichos: las zonas del anillo
        /// quedan DENTRO del radio telegrafiado (borde
        /// exterior = Range), con hueco seguro hacia el
        /// jugador y centro junto a la Sierpe seguro.</summary>
        public const float CercoZoneRadius = 0.9f;
        public static float CercoZoneCenterDistance(
            LiveAttackDef def) =>
            System.Math.Max(0f, def.Range - CercoZoneRadius);

        private static readonly ReadOnlyCollection<LiveAttackDef>
            Catalog = new List<LiveAttackDef>
            {
                // ---- Bestia de Escoria (mini-boss Forja) ----
                new LiveAttackDef("bestia-carga", "bestia-escoria",
                    1, 0.80f, 0.45f, 1.60f, 0.70f,
                    TelegraphShape.Line, AntiKiteoRole.Approach,
                    7f, 0.9f, "bestiaCargaAviso",
                    vulnerableAlt: 0.50f, lockAtSeconds: 0.55f),
                new LiveAttackDef("bestia-mortero",
                    "bestia-escoria", 1, 0.90f, 1.20f, 1.10f,
                    0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "bestiaMorteroAviso"),
                new LiveAttackDef("bestia-cola", "bestia-escoria",
                    1, 0.65f, 0.35f, 0.60f, 0.80f,
                    TelegraphShape.Arc, AntiKiteoRole.Melee,
                    2.8f, 70f, "bestiaColaAviso"),
                // Ajuste mini-bosses: aviso de
                // transformación 0,50 -> 0,65 (justicia
                // >= 0,6 s también al cambiar de fase).
                new LiveAttackDef("bestia-transformacion",
                    "bestia-escoria", 0, 0.65f, 1.40f, 0.80f,
                    0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.6f, 0f,
                    "bestiaTransformacion"),
                new LiveAttackDef("bestia-triple", "bestia-escoria",
                    2, 0.60f, 0.35f, 1.80f, 0.70f,
                    TelegraphShape.Line, AntiKiteoRole.Approach,
                    7f, 0.9f, "bestiaCargaAviso"),
                new LiveAttackDef("bestia-anillo", "bestia-escoria",
                    2, 0.85f, 1.60f, 1.40f, 0.60f,
                    TelegraphShape.Ring, AntiKiteoRole.Zone,
                    4.2f, 0f, "bestiaAnilloAviso"),
                new LiveAttackDef("bestia-lluvia", "bestia-escoria",
                    2, 0.80f, 1.60f, 0.90f, 0.80f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.5f, 0f, "bestiaMorteroAviso"),
                // ---- Fuelle Andante (mob Forja) ----
                new LiveAttackDef("fuelle-cono", "fuelle", 0,
                    0.70f, 0.60f, 1.00f, 0.70f,
                    TelegraphShape.Cone, AntiKiteoRole.Melee,
                    3.6f, 32f, "fuelleConoAviso",
                    lockAtSeconds: 0.45f),
                new LiveAttackDef("fuelle-escupir", "fuelle", 0,
                    0.75f, 0.90f, 0.80f, 0.60f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.3f, 0f, "fuelleBombeoAviso"),
                // ---- Tenaza de Escoria (mob Forja) ----
                new LiveAttackDef("tenaza-carga", "escoria", 0,
                    0.70f, 0.50f, 1.20f, 0.60f,
                    TelegraphShape.Line, AntiKiteoRole.Approach,
                    8f, 0.7f, "tenazaCargaAviso",
                    vulnerableAlt: 0.60f, lockAtSeconds: 0.45f),
                new LiveAttackDef("tenaza-pinza", "escoria", 0,
                    0.65f, 0.30f, 0.90f, 0.70f,
                    TelegraphShape.Arc, AntiKiteoRole.Melee,
                    2.4f, 75f, "tenazaPinzaAviso"),
                // ---- Lápida Andante (mob, piloto v0.6) ----
                // Golpe 0,22 / recuperación 0,50 heredados del
                // piloto v0.6: la spec solo fija aviso 0,60 y
                // vulnerable 1,20.
                new LiveAttackDef("lapida-losa", "lapida", 0,
                    0.60f, 0.22f, 1.20f, 0.50f,
                    TelegraphShape.Arc, AntiKiteoRole.Melee,
                    1.6f, 55f, "lapidaCreak"),
                new LiveAttackDef("lapida-onda", "lapida", 0,
                    0.60f, 0.22f, 1.20f, 0.50f,
                    TelegraphShape.Line, AntiKiteoRole.Zone,
                    6f, 0.4f, "lapidaCreak"),
                // ---- Tollan, el Yunque (boss) ----
                new LiveAttackDef("tollan-tanido", "tollan", 1,
                    0.90f, 0.25f, 1.20f, 0.80f,
                    TelegraphShape.Ring, AntiKiteoRole.Zone,
                    7.5f, 0f, "tollanGrave"),
                // Arco frontal 120° (descripción tol-03);
                // la espalda es segura.
                new LiveAttackDef("tollan-losas", "tollan", 1,
                    0.70f, 0.18f, 1.00f, 0.90f,
                    TelegraphShape.Arc, AntiKiteoRole.Melee,
                    2.8f, 60f, "tollanDoble"),
                // Golpe de invocación instantáneo al terminar el
                // aviso (la spec no da golpe); enfriamiento 12 s.
                new LiveAttackDef("tollan-invocacion", "tollan", 1,
                    1.10f, 0f, 1.40f, 1.00f,
                    TelegraphShape.Circle, AntiKiteoRole.Summon,
                    1.2f, 0f, "tollanContinuo",
                    cooldownSeconds: 12f),
                // Transformación 2,00 + vulnerable 1,50 de la
                // spec; aviso/recuperación heredados (tañido).
                new LiveAttackDef("tollan-transformacion",
                    "tollan", 0, 0.50f, 2.00f, 1.50f, 0.60f,
                    TelegraphShape.Ring, AntiKiteoRole.Transform,
                    3f, 0f, "bossPhase2"),
                // B1: aviso 0,70 + 0,60 (dos tañidos); golpe
                // heredado del anillo A1.
                new LiveAttackDef("tollan-doble-tanido", "tollan",
                    2, 1.30f, 0.25f, 1.20f, 0.80f,
                    TelegraphShape.Ring, AntiKiteoRole.Zone,
                    7.5f, 0f, "tollanDoble"),
                new LiveAttackDef("tollan-lluvia", "tollan", 2,
                    0.80f, 0.40f, 1.30f, 0.90f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.5f, 0f, "tollanAgudo"),
                // Arco 270° con cuarto seguro detrás (tol-09).
                new LiveAttackDef("tollan-barrido", "tollan", 2,
                    0.80f, 0.25f, 1.10f, 1.00f,
                    TelegraphShape.Arc, AntiKiteoRole.Melee,
                    3.2f, 135f, "tollanDoble"),
                // ---- Distancia Forja (manifiesto distancia) ----
                new LiveAttackDef("bestia-brasas-arco",
                    "bestia-escoria", 1, 0.80f, 1.20f, 1.10f,
                    0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "bestiaMorteroAviso", cooldownSeconds: 4.5f),
                new LiveAttackDef("bestia-brasas-cruzado",
                    "bestia-escoria", 2, 0.80f, 1.20f, 0.90f,
                    0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "bestiaMorteroAviso", cooldownSeconds: 3.8f),
                new LiveAttackDef("fuelle-chorro", "fuelle", 0,
                    0.75f, 0.90f, 0.80f, 0.60f,
                    TelegraphShape.Cone, AntiKiteoRole.Zone,
                    8f, 18f, "fuelleChorroAviso",
                    lockAtSeconds: 0.45f, cooldownSeconds: 3.6f),
                new LiveAttackDef("tenaza-garra", "escoria", 0,
                    0.70f, 0.30f, 0.90f, 0.60f,
                    TelegraphShape.HookLine, AntiKiteoRole.Approach,
                    7.5f, 0.45f, "tenazaGarraAviso",
                    cooldownSeconds: 5.0f),
                // ---- Sierpe de los Nichos (spec Catacumbas) ----
                new LiveAttackDef("sierpe-mordida",
                    "sierpe-nichos", 1, 0.70f, 0.25f, 0.90f,
                    0.60f, TelegraphShape.Line, AntiKiteoRole.Melee,
                    3.2f, 0.45f, "sierpeMordidaAviso",
                    lockAtSeconds: 0.45f),
                new LiveAttackDef("sierpe-abanico",
                    "sierpe-nichos", 1, 0.60f, 0.20f, 0.70f,
                    0.50f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    4f, 35f, "sierpeAbanicoAviso"),
                new LiveAttackDef("sierpe-cerco",
                    "sierpe-nichos", 1, 0.80f, 0.30f, 0.70f,
                    0.70f, TelegraphShape.Ring, AntiKiteoRole.Zone,
                    2.6f, 0f, "sierpeCercoAviso"),
                new LiveAttackDef("sierpe-deslizamiento",
                    "sierpe-nichos", 1, 0.70f, 0.45f, 0.90f,
                    0.60f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 5.5f, 0.55f,
                    "sierpeDeslizamientoAviso",
                    lockAtSeconds: 0.45f, cooldownSeconds: 8f),
                new LiveAttackDef("sierpe-transformacion",
                    "sierpe-nichos", 0, 0.65f, 1.60f, 0.80f,
                    0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.2f, 0f,
                    "sierpeTransformacion"),
                new LiveAttackDef("sierpe-mordida-doble",
                    "sierpe-nichos", 2, 0.60f, 0.30f, 0.80f,
                    0.55f, TelegraphShape.Line, AntiKiteoRole.Melee,
                    3.2f, 0.45f, "sierpeMordidaAviso",
                    lockAtSeconds: 0.40f),
                new LiveAttackDef("sierpe-abanico-cruzado",
                    "sierpe-nichos", 2, 0.65f, 0.40f, 0.70f,
                    0.50f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    4f, 45f, "sierpeAbanicoAviso"),
                new LiveAttackDef("sierpe-cerco-doble",
                    "sierpe-nichos", 2, 0.80f, 0.30f, 0.70f,
                    0.70f, TelegraphShape.Ring, AntiKiteoRole.Zone,
                    3.0f, 0f, "sierpeCercoAviso"),
                // ---- Sepulturero / Sabueso (mobs Catacumbas) ----
                new LiveAttackDef("sepulturero-palada",
                    "sepulturero", 0, 0.55f, 0.20f, 0.65f,
                    0.50f, TelegraphShape.Arc, AntiKiteoRole.Melee,
                    2.2f, 55f, "sepultureroPaladaAviso"),
                new LiveAttackDef("sepulturero-desenterrar",
                    "sepulturero", 0, 0.80f, 0.30f, 1.00f,
                    0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Summon, 0.8f, 0f,
                    "sepultureroDesenterrarAviso",
                    cooldownSeconds: 7f),
                new LiveAttackDef("sepulturero-palada-lanzada",
                    "sepulturero", 0, 0.65f, 0.65f, 0.70f,
                    0.55f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.1f, 0f,
                    "sepultureroLanzadaAviso",
                    cooldownSeconds: 5f),
                new LiveAttackDef("sepulturero-explosion",
                    "sepulturero", 0, 0.60f, 0.20f, 0.60f,
                    0.50f, TelegraphShape.Circle,
                    AntiKiteoRole.Melee, 1.2f, 0f,
                    "sepultureroExplosionAviso"),
                new LiveAttackDef("sabueso-salto", "sabueso", 0,
                    0.50f, 0.35f, 0.70f, 0.45f,
                    TelegraphShape.Line, AntiKiteoRole.Approach,
                    3.0f, 0.35f, "sabuesoSaltoAviso",
                    vulnerableAlt: 1.20f),
                new LiveAttackDef("sabueso-abanico", "sabueso", 0,
                    0.55f, 0.20f, 0.60f, 0.45f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    3f, 30f, "sabuesoAbanicoAviso"),
                new LiveAttackDef("sabueso-salto-largo",
                    "sabueso", 0, 0.60f, 0.45f, 0.90f, 0.50f,
                    TelegraphShape.Line, AntiKiteoRole.Approach,
                    4.8f, 0.35f, "sabuesoSaltoAviso",
                    vulnerableAlt: 1.30f, lockAtSeconds: 0.40f),
                new LiveAttackDef("sabueso-giro", "sabueso", 0,
                    0.40f, 0.25f, 0.60f, 0.45f,
                    TelegraphShape.Ring, AntiKiteoRole.Melee,
                    1.1f, 0f, "sabuesoGiroAviso"),

                // ---- Escriba Sin Ojos (mini-boss Archivo) ----
                new LiveAttackDef("escriba-copia",
                    "escriba-sin-ojos", 1, 0.70f, 0.25f, 1.20f,
                    0.90f, TelegraphShape.Line, AntiKiteoRole.Zone,
                    7f, 0.55f, "escribaCopiaAviso",
                    lockAtSeconds: 0.45f),
                // Poder/zonas de tinta (distancia): gotas en tu
                // posición + charco 2,5 s. Tiempos heredados
                // de arc-01 (la spec no fija el poder).
                new LiveAttackDef("escriba-zonas-tinta",
                    "escriba-sin-ojos", 1, 0.80f, 0.45f, 1.00f,
                    0.80f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4.5f),
                new LiveAttackDef("escriba-abanico",
                    "escriba-sin-ojos", 2, 0.85f, 0.35f, 1.40f,
                    1.00f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    6f, 40f, "escribaAbanicoAviso"),
                new LiveAttackDef("escriba-copia-doble",
                    "escriba-sin-ojos", 2, 0.85f, 0.35f, 1.20f,
                    0.90f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    6f, 30f, "escribaCopiaAviso",
                    cooldownSeconds: 5f),
                // Distancia F2: abanico tinta-plumas.
                new LiveAttackDef("escriba-tinta-abanico",
                    "escriba-sin-ojos", 2, 0.80f, 0.35f, 1.10f,
                    0.85f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    6.5f, 35f, "escribaTintaAviso",
                    cooldownSeconds: 4.5f),
                // Salto de atril anti-kiteo: destino crema/
                // violeta sin daño, llega vulnerable breve.
                new LiveAttackDef("escriba-salto-atril",
                    "escriba-sin-ojos", 0, 0.60f, 0.35f, 0.70f,
                    0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.1f, 0f,
                    "escribaSaltoAviso", cooldownSeconds: 6f),
                // Transformación: empuje 0,40 + despliegue
                // 0,80 sin daño + vulnerable breve 0,40.
                new LiveAttackDef("escriba-transformacion",
                    "escriba-sin-ojos", 0, 0.65f, 0.80f, 0.80f,
                    0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.6f, 0f,
                    "escribaTransformacion"),
                // ---- Copista / Coro (mobs Archivo) ----
                new LiveAttackDef("copista-plumas", "copista", 0,
                    0.55f, 0.30f, 0.90f, 0.70f,
                    TelegraphShape.Line, AntiKiteoRole.Zone,
                    6f, 0.7f, "copistaPlumasAviso",
                    lockAtSeconds: 0.35f),
                new LiveAttackDef("copista-copia-debil",
                    "copista", 0, 0.65f, 0.30f, 0.80f, 0.70f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.3f, 0f, "copistaCopiaAviso",
                    cooldownSeconds: 5f),
                new LiveAttackDef("copista-plumas-cuchilla",
                    "copista", 0, 0.60f, 0.30f, 0.80f, 0.70f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    6.5f, 25f, "copistaPlumasAviso",
                    cooldownSeconds: 4f),
                // Trepa y cae: trepa 0,45 sin daño + caída
                // 0,25 en el círculo fijado.
                new LiveAttackDef("copista-trepa-y-cae",
                    "copista", 0, 0.55f, 0.70f, 0.90f, 0.70f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.3f, 0f,
                    "copistaTrepaAviso", cooldownSeconds: 5f),
                new LiveAttackDef("coro-lluvia", "coro", 0,
                    0.65f, 0.45f, 1.00f, 0.80f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.4f, 0f, "coroLluviaAviso"),
                new LiveAttackDef("coro-hilo-guia", "coro", 0,
                    0.70f, 0.30f, 0.90f, 0.80f,
                    TelegraphShape.Line, AntiKiteoRole.Zone,
                    6.5f, 0.4f, "coroHiloAviso",
                    cooldownSeconds: 5f),
                new LiveAttackDef("coro-agujas-cosidas", "coro",
                    0, 0.70f, 0.45f, 0.90f, 0.80f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.4f, 0f, "coroAgujasAviso",
                    cooldownSeconds: 4.5f),
                // Puntada de escape anti-camp: anillo, se cose
                // al otro lado y agujas radiales con hueco.
                new LiveAttackDef("coro-puntada-escape", "coro",
                    0, 0.55f, 0.65f, 0.80f, 0.80f,
                    TelegraphShape.Ring, AntiKiteoRole.Melee,
                    2.6f, 0f, "coroPuntadaAviso",
                    cooldownSeconds: 5.5f),
                // ---- Madre de Espinas (mini-boss Jardín) ----
                new LiveAttackDef("madre-raices", "madre-espinas",
                    1, 0.80f, 0.18f, 1.20f, 0.90f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.2f, 0f, "madreRaicesAviso"),
                new LiveAttackDef("madre-invocacion",
                    "madre-espinas", 1, 0.70f, 0.30f, 1.00f,
                    0.80f, TelegraphShape.Circle,
                    AntiKiteoRole.Summon, 1.0f, 0f,
                    "madreInvocacionAviso",
                    cooldownSeconds: 10f),
                new LiveAttackDef("madre-semillas",
                    "madre-espinas", 1, 0.80f, 0.45f, 1.00f,
                    0.80f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.2f, 0f,
                    "madreSemillasAviso", cooldownSeconds: 4.5f),
                new LiveAttackDef("madre-abanico",
                    "madre-espinas", 2, 0.65f, 0.20f, 1.00f,
                    0.75f, TelegraphShape.Fan, AntiKiteoRole.Melee,
                    5f, 60f, "madreAbanicoAviso"),
                new LiveAttackDef("madre-latigos",
                    "madre-espinas", 2, 0.65f, 0.30f, 1.00f,
                    0.75f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.2f, 0f,
                    "madreLatigosAviso"),
                new LiveAttackDef("madre-invocacion-f2",
                    "madre-espinas", 2, 0.65f, 0.30f, 1.00f,
                    0.75f, TelegraphShape.Circle,
                    AntiKiteoRole.Summon, 1.0f, 0f,
                    "madreInvocacionAviso",
                    cooldownSeconds: 10f),
                new LiveAttackDef("madre-esporas",
                    "madre-espinas", 2, 0.75f, 0.40f, 0.90f,
                    0.75f, TelegraphShape.Fan, AntiKiteoRole.Zone,
                    6f, 30f, "madreEsporasAviso",
                    cooldownSeconds: 5f),
                new LiveAttackDef("madre-latigo-largo",
                    "madre-espinas", 2, 0.65f, 0.30f, 0.90f,
                    0.75f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 8f, 0.5f,
                    "madreLatigosAviso", cooldownSeconds: 4.5f),
                // Transición F1→F2 1,20 s sin atacar.
                new LiveAttackDef("madre-transformacion",
                    "madre-espinas", 0, 0.65f, 0.80f, 0.80f,
                    0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.6f, 0f,
                    "madreTransformacion"),
                // ---- Raíz / Brinca (mobs Jardín) ----
                new LiveAttackDef("raiz-agarre", "raiz", 0,
                    0.75f, 0.15f, 1.10f, 1.00f,
                    TelegraphShape.Line, AntiKiteoRole.Zone,
                    7f, 0.45f, "raizAgarreAviso",
                    lockAtSeconds: 0.50f),
                new LiveAttackDef("raiz-invocacion", "raiz", 0,
                    0.70f, 0.30f, 0.90f, 0.80f,
                    TelegraphShape.Circle, AntiKiteoRole.Summon,
                    1.0f, 0f, "raizInvocacionAviso",
                    cooldownSeconds: 7f),
                new LiveAttackDef("raiz-semilla", "raiz", 0,
                    0.70f, 0.45f, 0.85f, 0.75f,
                    TelegraphShape.Circle, AntiKiteoRole.Zone,
                    1.3f, 0f, "raizSemillaAviso",
                    cooldownSeconds: 4.5f),
                new LiveAttackDef("brinca-salto", "brinca", 0,
                    0.55f, 0.38f, 0.90f, 0.70f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.4f, 0f,
                    "brincaSaltoAviso"),
                // Élite: doble salto, segundo aviso 0,45.
                new LiveAttackDef("brinca-doble-salto", "brinca",
                    0, 0.55f, 0.38f, 1.10f, 0.70f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.4f, 0f,
                    "brincaSaltoAviso"),
                new LiveAttackDef("brinca-puas", "brinca", 0,
                    0.60f, 0.30f, 0.80f, 0.65f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    5.5f, 35f, "brincaPuasAviso",
                    cooldownSeconds: 4f),
                // ---- Capataz de Cuatro Manos (Taller) ----
                new LiveAttackDef("capataz-martillo",
                    "capataz-cuatro-manos", 1, 0.70f, 0.12f,
                    1.10f, 0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("capataz-sierra",
                    "capataz-cuatro-manos", 1, 0.60f, 0.35f,
                    0.80f, 0.60f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 60f,
                    "capatazSierraAviso"),
                // Tenazas: cierre que sujeta 0,8 s (slow).
                new LiveAttackDef("capataz-tenazas",
                    "capataz-cuatro-manos", 1, 0.65f, 0.20f,
                    1.00f, 0.60f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 2.2f, 35f,
                    "capatazTenazasAviso"),
                new LiveAttackDef("capataz-barrena",
                    "capataz-cuatro-manos", 1, 0.75f, 0.45f,
                    1.20f, 0.70f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6f, 0.5f,
                    "capatazBarrenaAviso",
                    lockAtSeconds: 0.50f),
                // Distancia spec tal-13: 3 círculos en tu
                // posición, vuelo 0,55, brazo vacío 0,90.
                new LiveAttackDef("capataz-lanzamiento",
                    "capataz-cuatro-manos", 1, 0.65f, 0.55f,
                    0.90f, 0.70f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "capatazLanzarAviso"),
                // Acercamiento tal-14: salto al círculo.
                new LiveAttackDef("capataz-salto",
                    "capataz-cuatro-manos", 1, 0.75f, 0.45f,
                    1.10f, 0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.7f, 0f,
                    "capatazSaltoAviso"),
                // Distancia nueva: llave recta por carril,
                // aviso del handoff 0,94 y vulnerable 0,70.
                new LiveAttackDef("capataz-lanza-herramienta",
                    "capataz-cuatro-manos", 1, 0.94f, 0.55f,
                    0.70f, 0.35f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 8f, 0.45f,
                    "capatazLanzarAviso",
                    lockAtSeconds: 0.60f,
                    cooldownSeconds: 4f),
                // F2 tal-05: combo encadenado y torbellino
                // que persigue lento; vulnerable núcleo 1,40.
                new LiveAttackDef("capataz-combo",
                    "capataz-cuatro-manos", 2, 0.60f, 0.50f,
                    1.40f, 0.70f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 70f,
                    "capatazComboAviso"),
                new LiveAttackDef("capataz-torbellino",
                    "capataz-cuatro-manos", 2, 0.80f, 1.20f,
                    1.40f, 0.70f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 2.6f, 0f,
                    "capatazTorbellinoAviso"),
                // F2: lanzamiento 5 círculos + salto si te
                // alejas (tal-05).
                new LiveAttackDef("capataz-lanzamiento-salto",
                    "capataz-cuatro-manos", 2, 0.75f, 0.55f,
                    1.10f, 0.60f, TelegraphShape.Circle,
                    AntiKiteoRole.Approach, 1.5f, 0f,
                    "capatazLanzarAviso"),
                new LiveAttackDef(
                    "capataz-lluvia-herramientas",
                    "capataz-cuatro-manos", 2, 0.80f, 0.55f,
                    0.70f, 0.35f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "capatazLluviaAviso",
                    cooldownSeconds: 4.5f),
                new LiveAttackDef("capataz-transformacion",
                    "capataz-cuatro-manos", 0, 0.65f, 1.40f,
                    0.80f, 0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.6f, 0f,
                    "capatazTransformacion"),
                // ---- Marioneta / Banco (mobs Taller) ----
                new LiveAttackDef("marioneta-engranaje",
                    "marioneta", 0, 0.60f, 0.50f, 1.20f,
                    0.60f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6f, 0.4f,
                    "marionetaReboteAviso",
                    lockAtSeconds: 0.40f),
                // Élite: doble engranaje, 3 rebotes.
                new LiveAttackDef("marioneta-engranaje-elite",
                    "marioneta", 0, 0.60f, 0.65f, 1.20f,
                    0.60f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6f, 0.4f,
                    "marionetaReboteAviso",
                    lockAtSeconds: 0.40f),
                new LiveAttackDef("marioneta-tijera",
                    "marioneta", 0, 0.45f, 0.15f, 0.60f,
                    0.50f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.0f, 55f,
                    "marionetaTijeraAviso"),
                // Tirón de hilos tal-15: salto errático sin
                // daño hacia ti; la tijera avisa aparte.
                new LiveAttackDef("marioneta-tiron",
                    "marioneta", 0, 0.40f, 0.35f, 0.60f,
                    0.40f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 4f, 0.4f,
                    "marionetaTironAviso"),
                // Distancia: engranaje rebota en 3 puntos.
                new LiveAttackDef("marioneta-engranaje-rebote",
                    "marioneta", 0, 0.94f, 0.60f, 0.70f,
                    0.35f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.3f, 0f,
                    "marionetaReboteAviso",
                    cooldownSeconds: 4f),
                // Banco: se ancla, ráfaga de 4 clavos,
                // recarga vulnerable espalda ×1,5.
                new LiveAttackDef("banco-clavos", "banco", 0,
                    0.65f, 0.80f, 1.30f, 0.60f,
                    TelegraphShape.Line, AntiKiteoRole.Zone,
                    7f, 0.5f, "bancoClavoAviso",
                    lockAtSeconds: 0.45f),
                // Élite: abanico 3 líneas + placa, recarga
                // 1,60 de compensación.
                new LiveAttackDef("banco-clavos-elite",
                    "banco", 0, 0.65f, 0.80f, 1.60f, 0.60f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    7f, 28f, "bancoClavoAviso",
                    lockAtSeconds: 0.45f),
                new LiveAttackDef("banco-mordaza", "banco", 0,
                    0.50f, 0.15f, 0.70f, 0.50f,
                    TelegraphShape.Cone, AntiKiteoRole.Melee,
                    1.8f, 40f, "bancoMordazaAviso"),
                // Giro tal-16: crujido (spec 0,30, sube al
                // mínimo 0,50 del sistema) + giro 0,60
                // vulnerable para encararte; sin daño.
                new LiveAttackDef("banco-giro", "banco", 0,
                    0.50f, 0.60f, 0.60f, 0.40f,
                    TelegraphShape.Ring, AntiKiteoRole.Melee,
                    2.2f, 0f, "bancoGiroAviso"),
                // Distancia: abanico tuercas + clavos ±28°.
                new LiveAttackDef("banco-tuercas-clavos",
                    "banco", 0, 0.94f, 0.50f, 0.70f, 0.35f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    7f, 28f, "bancoTuercasAviso",
                    lockAtSeconds: 0.60f,
                    cooldownSeconds: 4f),
                // ---- Polilla / Lápida (Cripta Baja) ----
                // Embestida: vulnerable 0,90 si choca, 0,60
                // si frena (cb-04/cb-11).
                new LiveAttackDef("polilla-embestida",
                    "polilla", 0, 0.55f, 0.35f, 0.90f, 0.60f,
                    TelegraphShape.Line,
                    AntiKiteoRole.Approach, 4.5f, 0.45f,
                    "polillaEmbestidaAviso",
                    vulnerableAlt: 0.60f,
                    lockAtSeconds: 0.35f),
                // Élite alas de brasa: estela ardiente 1,5 s.
                new LiveAttackDef("polilla-embestida-elite",
                    "polilla", 0, 0.55f, 0.35f, 0.90f, 0.60f,
                    TelegraphShape.Line,
                    AntiKiteoRole.Approach, 4.5f, 0.45f,
                    "polillaEmbestidaAviso",
                    vulnerableAlt: 0.60f,
                    lockAtSeconds: 0.35f),
                // Distancia: 3 escamas-alma lentas con giro
                // suave (manifiesto: 3,2 m/s, cd 3,5).
                new LiveAttackDef("polilla-escamas-alma",
                    "polilla", 0, 0.65f, 0.30f, 0.80f, 0.55f,
                    TelegraphShape.Fan, AntiKiteoRole.Zone,
                    8f, 30f, "polillaEscamasAviso",
                    cooldownSeconds: 3.5f),
                // Distancia Lápida: esquirla en arco a tu
                // posición (zona 1,2, cd 4 manifiesto).
                new LiveAttackDef("lapida-esquirla-losa",
                    "lapida", 0, 0.70f, 0.45f, 1.20f, 0.50f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.2f, 0f,
                    "lapidaCreak", cooldownSeconds: 4f),
                // ---- Carcelero Hundido (Cripta Baja) ----
                // F2 al 55% del código; la spec dice 50%:
                // discrepancia pendiente de Alvaro, no se
                // unifica sin su decisión.
                new LiveAttackDef("carcelero-gancho",
                    "carcelero-hundido", 1, 0.75f, 0.30f,
                    1.20f, 0.50f, TelegraphShape.HookLine,
                    AntiKiteoRole.Approach, 6f, 0.45f,
                    "carceleroGanchoAviso",
                    lockAtSeconds: 0.50f),
                // Espiral de 8 almas con huecos (cb-02).
                new LiveAttackDef("carcelero-espiral",
                    "carcelero-hundido", 1, 0.70f, 0.40f,
                    0.90f, 0.60f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 5f, 0f,
                    "carceleroEspiralAviso"),
                // Tirón de jaula: atracción 1,6 s
                // contrarrestable corriendo (cb-02).
                new LiveAttackDef("carcelero-tiron",
                    "carcelero-hundido", 1, 0.65f, 1.60f,
                    0.80f, 0.60f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 6f, 0f,
                    "carceleroTironAviso"),
                // Distancia F1: 2 almas en arco (cd 4,5).
                new LiveAttackDef("carcelero-almas-jaula",
                    "carcelero-hundido", 1, 0.70f, 0.45f,
                    0.90f, 0.60f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 9f, 20f,
                    "carceleroAlmasAviso",
                    cooldownSeconds: 4.5f),
                // Distancia F1: cadena que arrastra 3 m.
                new LiveAttackDef("carcelero-cadena-arrastre",
                    "carcelero-hundido", 1, 0.74f, 0.30f,
                    1.20f, 0.55f, TelegraphShape.HookLine,
                    AntiKiteoRole.Approach, 8f, 0.4f,
                    "carceleroGanchoAviso",
                    lockAtSeconds: 0.50f,
                    cooldownSeconds: 5f),
                // F2: ganchos cruzados en X (±35°).
                new LiveAttackDef("carcelero-ganchos-cruzados",
                    "carcelero-hundido", 2, 0.80f, 0.30f,
                    1.20f, 0.55f, TelegraphShape.Line,
                    AntiKiteoRole.Melee, 6f, 0.45f,
                    "carceleroGanchoAviso",
                    lockAtSeconds: 0.55f),
                // F2: órbitas que disparan con hueco.
                new LiveAttackDef("carcelero-orbitas",
                    "carcelero-hundido", 2, 0.60f, 0.40f,
                    0.90f, 0.60f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 7f, 40f,
                    "carceleroOrbitasAviso"),
                // F2: pulso atraer/empujar del núcleo.
                new LiveAttackDef("carcelero-pulso",
                    "carcelero-hundido", 2, 0.70f, 0.60f,
                    1.00f, 0.60f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.5f, 0f,
                    "carceleroPulsoAviso"),
                // Distancia F2: 3 almas en abanico (cd 4).
                new LiveAttackDef(
                    "carcelero-almas-orbita-lanzadas",
                    "carcelero-hundido", 2, 0.60f, 0.40f,
                    0.90f, 0.60f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 10f, 35f,
                    "carceleroOrbitasAviso",
                    cooldownSeconds: 4f),
                new LiveAttackDef("carcelero-transformacion",
                    "carcelero-hundido", 0, 0.50f, 1.60f,
                    0.60f, 0.40f, TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.2f, 0f,
                    "carceleroTransformacion"),
                // ---- Distancia Tollan (Cámara) ----
                // F1: círculo del pacto bajo el jugador,
                // relleno 0,85 (manifiesto), cd 5.
                new LiveAttackDef("tollan-tanido-circulo",
                    "tollan", 1, 0.85f, 0.25f, 1.20f, 0.80f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "tollanGrave", cooldownSeconds: 5f),
                // F2: 3 círculos en secuencia que te
                // siguen (relleno 0,70, cd 6 manifiesto).
                new LiveAttackDef("tollan-circulos-pacto",
                    "tollan", 2, 0.70f, 0.70f, 1.30f, 0.90f,
                    TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "tollanDoble", cooldownSeconds: 6f),
                // ---- Expansión v0.6.7 (10 pisos) ----
                // Lote A ids = clips FBF de expansión;
                // lote B/C forma según telegraph del
                // manifiesto, patrón heredado declarado.
                new LiveAttackDef("anguila-de-cadena-mordisco-cercano",
                    "anguila-de-cadena", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.4f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("anguila-de-cadena-embestida-s",
                    "anguila-de-cadena", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("anguila-de-cadena-eslabones-escupidos",
                    "anguila-de-cadena", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 30f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("buzo-sin-aire-arponazo",
                    "buzo-sin-aire", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6.5f, 0.5f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("buzo-sin-aire-burbuja-empuje",
                    "buzo-sin-aire", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("buzo-sin-aire-embestida-coraza",
                    "buzo-sin-aire", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.9f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("buzo-sin-aire-mina-burbuja",
                    "buzo-sin-aire", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("compuerta-viviente-f1-chorro-presion",
                    "compuerta-viviente", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("compuerta-viviente-f1-gancho-cadena",
                    "compuerta-viviente", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("compuerta-viviente-f1-inundacion-parcial",
                    "compuerta-viviente", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.2f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("compuerta-viviente-f1-geiser-bajo-jugador",
                    "compuerta-viviente", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("compuerta-viviente-f2-golpe-hoja",
                    "compuerta-viviente", 2, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.0f, 70f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("compuerta-viviente-f2-inundacion-total-drenaje",
                    "compuerta-viviente", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 5.0f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("compuerta-viviente-f2-torrente-doble",
                    "compuerta-viviente", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("compuerta-viviente-f2-doble-geiser-cruzado",
                    "compuerta-viviente", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef(
                    "compuerta-viviente-transformacion",
                    "compuerta-viviente", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("manos-largas-garra-larga",
                    "manos-largas", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 55f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("manos-largas-embestida-agazapada",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("manos-largas-anfora-lanzada",
                    "manos-largas", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.3f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                // Variantes de saco/huida del lote 1: mismo
                // patrón justo, clip propio por variante.
                new LiveAttackDef("manos-largas-robar-huir",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "manos-largas-saco-lleno-embestida-agazapada",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "manos-largas-saco-lleno-garra-larga",
                    "manos-largas", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 55f,
                    "capatazMartilloAviso"),
                new LiveAttackDef(
                    "manos-largas-saco-lleno-robar-huir",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "manos-largas-saco-vacio-embestida-agazapada",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "manos-largas-saco-vacio-garra-larga",
                    "manos-largas", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 55f,
                    "capatazMartilloAviso"),
                new LiveAttackDef(
                    "manos-largas-saco-vacio-robar-huir",
                    "manos-largas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "manos-largas-saco-lleno-saco-monedas-lanzado",
                    "manos-largas", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.3f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef(
                    "manos-largas-saco-vacio-anfora-lanzada",
                    "manos-largas", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.3f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef(
                    "pregonero-hueco-huida-grito-corto",
                    "pregonero-hueco", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 3.6f, 35f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "cosechador-de-sal-huida-saco",
                    "cosechador-de-sal", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "compuerta-viviente-f2-corriente-arrastre",
                    "compuerta-viviente", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.9f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("tasador-f1-platillo-tiron",
                    "tasador", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("tasador-f2-embargo-tiron",
                    "tasador", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6.5f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef(
                    "viuda-f1-deslizamiento-espejo",
                    "viuda", 1, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("viuda-f2-oleada-avance",
                    "viuda", 2, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("pregonero-hueco-grito-cono",
                    "pregonero-hueco", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 4.2f, 35f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("pregonero-hueco-anuncia-oferta",
                    "pregonero-hueco", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("pregonero-hueco-eco-que-rebota",
                    "pregonero-hueco", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 30f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("pregonero-hueco-avance-megafono",
                    "pregonero-hueco", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6f, 0.9f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("tasador-f1-pesada-platillo",
                    "tasador", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("tasador-f1-contrapeso-pesas",
                    "tasador", 1, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.0f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("tasador-f1-deuda-monedas",
                    "tasador", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 32f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("tasador-f1-lluvia-monedas-marcada",
                    "tasador", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("tasador-f2-platillos-giro",
                    "tasador", 2, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Melee, 3.4f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("tasador-f2-embargo",
                    "tasador", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("tasador-f2-lluvia-cambio",
                    "tasador", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.7f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("tasador-f2-monedas-orbitales",
                    "tasador", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Orbit,
                    AntiKiteoRole.Zone, 5f, 0f,
                    "carceleroOrbitasAviso"),
                new LiveAttackDef(
                    "tasador-transformacion",
                    "tasador", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("perro-de-salmuera-mordisco-salmuera",
                    "perro-de-salmuera", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.3f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("perro-de-salmuera-carga",
                    "perro-de-salmuera", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("perro-de-salmuera-escupitajo-salmuera",
                    "perro-de-salmuera", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 5.5f, 28f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("cosechador-de-sal-rastrillada",
                    "cosechador-de-sal", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("cosechador-de-sal-terron-sal",
                    "cosechador-de-sal", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("cosechador-de-sal-abanico-cristales",
                    "cosechador-de-sal", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 32f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("cosechador-de-sal-zancada-rastrillo",
                    "cosechador-de-sal", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.9f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("viuda-f1-dedo-cristal",
                    "viuda", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6.5f, 0.5f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("viuda-f1-llanto-cruz",
                    "viuda", 1, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.2f, 75f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("viuda-f1-espejos-salmuera",
                    "viuda", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("viuda-f1-lagrima-cristal-estalla",
                    "viuda", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("viuda-f2-corona-orbital",
                    "viuda", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Orbit,
                    AntiKiteoRole.Zone, 5f, 0f,
                    "carceleroOrbitasAviso"),
                new LiveAttackDef("viuda-f2-llanto-cruz-doble",
                    "viuda", 2, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.4f, 80f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("viuda-f2-oleada-lagrimas",
                    "viuda", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("viuda-f2-corona-cristales-lanzada",
                    "viuda", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef(
                    "viuda-transformacion",
                    "viuda", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("cometa-encadenado-embestida",
                    "cometa-encadenado", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 8f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("cometa-encadenado-coleada",
                    "cometa-encadenado", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.6f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("cometa-encadenado-constelacion",
                    "cometa-encadenado", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("lente-andante-mirada",
                    "lente-andante", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 4.5f, 32f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("lente-andante-rayo",
                    "lente-andante", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.5f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("lente-andante-esquirla",
                    "lente-andante", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("vigia-de-cristal-anillo-onda",
                    "vigia-de-cristal", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.4f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("vigia-de-cristal-rayo",
                    "vigia-de-cristal", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.6f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("vigia-de-cristal-constelacion",
                    "vigia-de-cristal", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("vigia-de-cristal-anillo-doble",
                    "vigia-de-cristal", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 5.0f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("vigia-de-cristal-rayo-cruzado",
                    "vigia-de-cristal", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("vigia-de-cristal-embestida",
                    "vigia-de-cristal", 2, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "vigia-de-cristal-transformacion",
                    "vigia-de-cristal", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("lobo-de-escarcha-carga",
                    "lobo-de-escarcha", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("lobo-de-escarcha-mordisco",
                    "lobo-de-escarcha", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.3f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("lobo-de-escarcha-estela",
                    "lobo-de-escarcha", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("gancho-de-hielo-gancho",
                    "gancho-de-hielo", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("gancho-de-hielo-cruce-x",
                    "gancho-de-hielo", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 5.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("gancho-de-hielo-hachazo",
                    "gancho-de-hielo", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.6f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("carnicero-hachazo",
                    "carnicero", 1, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.2f, 70f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("carnicero-cadena-arrastre",
                    "carnicero", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.7f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("carnicero-carambanos",
                    "carnicero", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("carnicero-hachazo-doble",
                    "carnicero", 2, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 3.4f, 80f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("carnicero-cruce-x",
                    "carnicero", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 40f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("carnicero-embestida",
                    "carnicero", 2, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "carnicero-transformacion",
                    "carnicero", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("mascara-vacia-giro",
                    "mascara-vacia", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Melee, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("mascara-vacia-embestida",
                    "mascara-vacia", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("mascara-vacia-grito",
                    "mascara-vacia", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Zone, 4.2f, 35f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("tramoyista-saco",
                    "tramoyista", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("tramoyista-gancho-cuerda",
                    "tramoyista", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 5.5f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("tramoyista-astillas",
                    "tramoyista", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 32f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("apuntador-pagina",
                    "apuntador", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("apuntador-pagina-fuego",
                    "apuntador", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6.5f, 0.6f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("apuntador-abanico",
                    "apuntador", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("apuntador-lluvia-paginas",
                    "apuntador", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.7f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("apuntador-gancho-cuerda",
                    "apuntador", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.HookLine,
                    AntiKiteoRole.Zone, 6f, 0.6f,
                    "carceleroGanchoAviso"),
                new LiveAttackDef("apuntador-grito",
                    "apuntador", 2, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 4.5f, 40f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "apuntador-transformacion",
                    "apuntador", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("cangrejo-de-caldera-pinza",
                    "cangrejo-de-caldera", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.8f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("cangrejo-de-caldera-charco",
                    "cangrejo-de-caldera", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("cangrejo-de-caldera-embestida",
                    "cangrejo-de-caldera", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("sombra-de-vapor-nube",
                    "sombra-de-vapor", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("sombra-de-vapor-chorro",
                    "sombra-de-vapor", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 6.5f, 0.7f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("sombra-de-vapor-abrazo",
                    "sombra-de-vapor", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.6f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("matrona-de-vapor-anillo-presion",
                    "matrona-de-vapor", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.4f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("matrona-de-vapor-chorro",
                    "matrona-de-vapor", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("matrona-de-vapor-charco",
                    "matrona-de-vapor", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("matrona-de-vapor-doble-chorro",
                    "matrona-de-vapor", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("matrona-de-vapor-nube",
                    "matrona-de-vapor", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.8f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("matrona-de-vapor-embestida",
                    "matrona-de-vapor", 2, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 1.1f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef(
                    "matrona-de-vapor-transformacion",
                    "matrona-de-vapor", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("grumete-ahogado-arpon-corto",
                    "grumete-ahogado", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 5.5f, 0.5f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("grumete-ahogado-embestida",
                    "grumete-ahogado", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("grumete-ahogado-mordisco",
                    "grumete-ahogado", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.3f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("gaviota-de-hueso-picado",
                    "gaviota-de-hueso", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7.5f, 0.7f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("gaviota-de-hueso-astillas",
                    "gaviota-de-hueso", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 32f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("gaviota-de-hueso-grito",
                    "gaviota-de-hueso", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 4.0f, 35f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("capitan-anclazo",
                    "capitan", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.7f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("capitan-arpon",
                    "capitan", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.6f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("capitan-red",
                    "capitan", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.8f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("capitan-embestida",
                    "capitan", 2, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("capitan-astillas",
                    "capitan", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("capitan-anclazo-doble",
                    "capitan", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.8f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef(
                    "capitan-transformacion",
                    "capitan", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("obrera-sin-alas-palada",
                    "obrera-sin-alas", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.6f, 65f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("obrera-sin-alas-embestida",
                    "obrera-sin-alas", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 6f, 0.9f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("obrera-sin-alas-miel",
                    "obrera-sin-alas", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.4f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("zangano-de-humo-escupitajo",
                    "zangano-de-humo", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 30f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("zangano-de-humo-lluvia-miel",
                    "zangano-de-humo", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("zangano-de-humo-picado",
                    "zangano-de-humo", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 0.7f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("reina-anillo-cera",
                    "reina", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.4f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("reina-pulso-nucleo",
                    "reina", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("reina-picado",
                    "reina", 1, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7f, 1.0f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("reina-lluvia-miel",
                    "reina", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.8f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("reina-pulso-doble",
                    "reina", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 5.0f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("reina-escupitajo",
                    "reina", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef(
                    "reina-transformacion",
                    "reina", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("topo-de-carbon-linea-topo",
                    "topo-de-carbon", 0, 0.7f, 0.45f,
                    1.2f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Approach, 7.5f, 0.8f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("topo-de-carbon-grieta",
                    "topo-de-carbon", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 5.5f, 0.6f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("topo-de-carbon-mordisco",
                    "topo-de-carbon", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Arc,
                    AntiKiteoRole.Melee, 2.3f, 60f,
                    "capatazMartilloAviso"),
                new LiveAttackDef("lampara-andante-charco-grisu",
                    "lampara-andante", 0, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.5f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("lampara-andante-llamarada",
                    "lampara-andante", 0, 0.65f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Cone,
                    AntiKiteoRole.Melee, 4.2f, 35f,
                    "fuelleConoAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("lampara-andante-destello",
                    "lampara-andante", 0, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6f, 30f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("veta-madre-grieta",
                    "veta-madre", 1, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Line,
                    AntiKiteoRole.Zone, 7f, 0.7f,
                    "bestiaCargaAviso", lockAtSeconds: 0.45f),
                new LiveAttackDef("veta-madre-desprendimiento",
                    "veta-madre", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.7f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("veta-madre-charco-grisu",
                    "veta-madre", 1, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.6f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef("veta-madre-grieta-doble",
                    "veta-madre", 2, 0.7f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Fan,
                    AntiKiteoRole.Zone, 6.5f, 35f,
                    "sierpeAbanicoAviso"),
                new LiveAttackDef("veta-madre-pulso-brasa",
                    "veta-madre", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Ring,
                    AntiKiteoRole.Zone, 4.8f, 0f,
                    "bestiaAnilloAviso"),
                new LiveAttackDef("veta-madre-desprendimiento-mayor",
                    "veta-madre", 2, 0.75f, 0.3f,
                    0.9f, 0.7f, TelegraphShape.Circle,
                    AntiKiteoRole.Zone, 1.9f, 0f,
                    "escribaTintaAviso", cooldownSeconds: 4f),
                new LiveAttackDef(
                    "veta-madre-transformacion",
                    "veta-madre", 0, 0.65f, 0.4f, 1.0f, 0.6f,
                    TelegraphShape.Ring,
                    AntiKiteoRole.Transform, 2.8f, 0f,
                    "bestiaAnilloAviso"),
            }.AsReadOnly();

        public static IReadOnlyList<LiveAttackDef> All => Catalog;

        public static LiveAttackDef Find(string id)
        {
            foreach (LiveAttackDef def in Catalog)
                if (def.Id == id) return def;
            return null;
        }

        /// <summary>Ataques de una criatura por fase
        /// (0 = ambas; transformación excluida).</summary>
        public static List<LiveAttackDef> AttacksFor(
            string creatureId, bool phase2)
        {
            var result = new List<LiveAttackDef>();
            foreach (LiveAttackDef def in Catalog)
                if (def.CreatureId == creatureId &&
                    def.Role != AntiKiteoRole.Transform &&
                    (def.Phase == 0 ||
                     def.Phase == (phase2 ? 2 : 1)))
                    result.Add(def);
            return result;
        }

        public static LiveAttackDef TransformFor(
            string creatureId)
        {
            foreach (LiveAttackDef def in Catalog)
                if (def.CreatureId == creatureId &&
                    def.Role == AntiKiteoRole.Transform)
                    return def;
            return null;
        }

        public static bool IsPilotCreature(string creatureId) =>
            AttacksFor(creatureId, false).Count > 0 ||
            AttacksFor(creatureId, true).Count > 0 ||
            creatureId == "bestia-escoria" ||
            creatureId == "fuelle" || creatureId == "escoria" ||
            creatureId == "lapida" || creatureId == "tollan" ||
            creatureId == "sierpe-nichos" ||
            creatureId == "sepulturero" ||
            creatureId == "sabueso" ||
            creatureId == "escriba-sin-ojos" ||
            creatureId == "madre-espinas" ||
            creatureId == "copista" ||
            creatureId == "coro" ||
            creatureId == "raiz" ||
            creatureId == "brinca" ||
            creatureId == "capataz-cuatro-manos" ||
            creatureId == "marioneta" ||
            creatureId == "banco" ||
            creatureId == "carcelero-hundido" ||
            creatureId == "polilla";

        public static bool IsPhase2(float healthFraction) =>
            healthFraction <= Phase2Threshold;

        /// <summary>Fase en el instante t desde el inicio del
        /// aviso. crashed = la carga chocó (vulnerable largo).</summary>
        public static LivePhase PhaseAt(LiveAttackDef def,
            float secondsSinceAvisoStart, bool crashed = true)
        {
            if (def == null || secondsSinceAvisoStart < 0f)
                return LivePhase.Idle;
            float t = secondsSinceAvisoStart;
            if (t < def.Aviso) return LivePhase.Aviso;
            t -= def.Aviso;
            if (t < def.Golpe) return LivePhase.Golpe;
            t -= def.Golpe;
            if (t < def.VulnerableFor(crashed))
                return LivePhase.Vulnerable;
            t -= def.VulnerableFor(crashed);
            if (t < def.Recuperacion)
                return LivePhase.Recuperacion;
            return LivePhase.Idle;
        }

        public static float PhaseDuration(LiveAttackDef def,
            LivePhase phase, bool crashed = true)
        {
            switch (phase)
            {
                case LivePhase.Aviso: return def.Aviso;
                case LivePhase.Golpe: return def.Golpe;
                case LivePhase.Vulnerable:
                    return def.VulnerableFor(crashed);
                case LivePhase.Recuperacion:
                    return def.Recuperacion;
                default: return 0f;
            }
        }

        /// <summary>Daño solo en el golpe y dentro de la forma
        /// telegrafiada: durante el aviso nunca, fuera nunca.</summary>
        public static bool CanDamageAt(LiveAttackDef def,
            float secondsSinceAvisoStart, bool insideShape,
            bool crashed = true) =>
            insideShape &&
            PhaseAt(def, secondsSinceAvisoStart, crashed) ==
                LivePhase.Golpe;

        /// <summary>Dentro de la forma fijada al avisar. Línea:
        /// avance/lateral; arco/cono: distancia/ángulo; círculo
        /// y anillo: distancia al centro/frente.</summary>
        public static bool InsideShape(LiveAttackDef def,
            float along, float lateral, float distance,
            float angleDeltaDeg)
        {
            if (def.Id == "tenaza-pinza")
            {
                float angle = System.Math.Abs(angleDeltaDeg);
                return distance <= def.Range &&
                    angle >= PinzaSafeHalfAngleDeg &&
                    angle <= def.HalfWidth;
            }
            switch (def.Shape)
            {
                case TelegraphShape.Line:
                case TelegraphShape.HookLine:
                    return TelegraphJustice.InsideLine(along,
                        lateral, def.Range, def.HalfWidth);
                case TelegraphShape.Arc:
                case TelegraphShape.Cone:
                case TelegraphShape.Fan:
                    return TelegraphJustice.InsideArc(distance,
                        def.Range, angleDeltaDeg, def.HalfWidth);
                default:
                    return TelegraphJustice.InsideCircle(
                        distance, def.Range);
            }
        }

        /// <summary>Disparador por distancia anti-kiteo (gate de
        /// la esquina): lejos recibe zona/acercamiento, cerca
        /// recibe el castigo melee. Null = aún no toca atacar
        /// (Fuelle esperando su 1,5 s fuera del cono, Lápida
        /// fuera del alcance de su onda: se acerca).</summary>
        public static LiveAttackDef Choose(string creatureId,
            bool phase2, float distance, float farSeconds,
            int attackIndex, int summonsAlive,
            bool elite = false)
        {
            switch (creatureId)
            {
                case "bestia-escoria":
                    if (!phase2)
                    {
                        if (distance < 2.4f)
                            return Find("bestia-cola");
                        if (distance >= FarDistance)
                            return farSeconds >=
                                BestiaFarSeconds
                                ? Find(((attackIndex % 2) + 2) % 2 == 0
                                    ? "bestia-mortero"
                                    : "bestia-brasas-arco") : null;
                        return Find("bestia-carga");
                    }
                    if (distance < 2.6f)
                        return Find("bestia-anillo");
                    if (distance >= FarDistance)
                        return farSeconds >= BestiaFarSeconds
                            ? Find(((attackIndex % 2) + 2) % 2 == 0
                                ? "bestia-lluvia"
                                : "bestia-brasas-cruzado") : null;
                    return Find("bestia-triple");
                case "fuelle":
                    if (distance <= 3.6f)
                        return Find("fuelle-cono");
                    return farSeconds >= FuelleFarSeconds
                        ? Find(((attackIndex % 2) + 2) % 2 == 0
                            ? "fuelle-escupir"
                            : "fuelle-chorro") : null;
                case "escoria":
                    if (distance <= 2.4f)
                        return Find("tenaza-pinza");
                    // Lejos alterna carga de cruce y garra
                    // cadena que tira de ti (distancia Forja).
                    return distance >= FarDistance &&
                           ((attackIndex % 2) + 2) % 2 == 1
                        ? Find("tenaza-garra")
                        : Find("tenaza-carga");
                case "lapida":
                    if (distance <= 1.6f)
                        return Find("lapida-losa");
                    // Lejos: onda de grieta y esquirla en
                    // arco a tu posición (distancia).
                    if (distance > 6f)
                        return Find("lapida-esquirla-losa");
                    return distance >= FarDistance &&
                           ((attackIndex % 2) + 2) % 2 == 1
                        ? Find("lapida-esquirla-losa")
                        : Find("lapida-onda");
                case "tollan":
                    if (!phase2)
                    {
                        if (distance <= 2.6f)
                            return Find("tollan-losas");
                        // Lejos: onda, invocación que
                        // persigue (tope 2) y círculo del
                        // pacto en tu posición, rotando.
                        int slot = ((attackIndex % 3) + 3) % 3;
                        if (slot == 1 &&
                            summonsAlive < TollanSummonCap)
                            return Find("tollan-invocacion");
                        return slot == 2
                            ? Find("tollan-tanido-circulo")
                            : Find("tollan-tanido");
                    }
                    if (distance <= 2.6f)
                        return Find("tollan-barrido");
                    int slot2 = ((attackIndex % 3) + 3) % 3;
                    return slot2 == 0
                        ? Find("tollan-doble-tanido")
                        : slot2 == 1
                            ? Find("tollan-lluvia")
                            : Find("tollan-circulos-pacto");
                case "sierpe-nichos":
                    if (!phase2)
                    {
                        if (distance < 2.2f)
                            return Find("sierpe-mordida");
                        if (distance >= FarDistance)
                            return farSeconds >= 2f
                                ? Find("sierpe-deslizamiento")
                                : Find("sierpe-abanico");
                        return ((attackIndex % 2) + 2) % 2 == 0
                            ? Find("sierpe-abanico")
                            : Find("sierpe-cerco");
                    }
                    if (distance < 2.2f)
                        return Find("sierpe-mordida-doble");
                    if (distance >= FarDistance &&
                        farSeconds >= 2f)
                        return Find("sierpe-deslizamiento");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("sierpe-abanico-cruzado")
                        : Find("sierpe-cerco-doble");
                case "sepulturero":
                    if (distance > 3f)
                        return Find(
                            "sepulturero-palada-lanzada");
                    if (distance <= 1.8f)
                        return elite &&
                               ((attackIndex % 3) + 3) % 3 == 2
                            ? Find("sepulturero-explosion")
                            : Find("sepulturero-palada");
                    return summonsAlive < 2 &&
                           ((attackIndex % 2) + 2) % 2 == 1
                        ? Find("sepulturero-desenterrar")
                        : Find("sepulturero-palada-lanzada");
                case "sabueso":
                    if (distance >= 3.5f)
                        return Find("sabueso-salto-largo");
                    if (distance <= 1.6f)
                        return elite &&
                               ((attackIndex % 2) + 2) % 2 == 1
                            ? Find("sabueso-giro")
                            : Find("sabueso-salto");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("sabueso-salto")
                        : Find("sabueso-abanico");
                case "escriba-sin-ojos":
                    if (!phase2)
                    {
                        if (distance >= FarDistance &&
                            farSeconds >= 1.5f)
                            return Find(
                                ((attackIndex % 2) + 2) % 2 == 0
                                    ? "escriba-zonas-tinta"
                                    : "escriba-salto-atril");
                        return ((attackIndex % 3) + 3) % 3 == 2
                            ? Find("escriba-zonas-tinta")
                            : Find("escriba-copia");
                    }
                    if (distance >= FarDistance &&
                        farSeconds >= 1.5f)
                        return Find(
                            ((attackIndex % 3) + 3) % 3 == 0
                                ? "escriba-tinta-abanico"
                                : ((attackIndex % 3) + 3) % 3 == 1
                                    ? "escriba-salto-atril"
                                    : "escriba-copia-doble");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("escriba-abanico")
                        : Find("escriba-copia-doble");
                case "copista":
                    // Lejos alterna trepa-y-cae (acercamiento)
                    // y plumas-cuchilla (distancia).
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "copista-trepa-y-cae"
                                : "copista-plumas-cuchilla");
                    if (distance <= 3f)
                        return Find("copista-plumas");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("copista-plumas")
                        : Find("copista-copia-debil");
                case "coro":
                    // Pegado: puntada de escape. Lejos:
                    // agujas cosidas en tu zona / lluvia.
                    if (distance <= 2.6f)
                        return Find("coro-puntada-escape");
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "coro-agujas-cosidas"
                                : "coro-lluvia");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("coro-lluvia")
                        : Find("coro-hilo-guia");
                case "madre-espinas":
                    if (!phase2)
                    {
                        // F1 lejos: semillas/raíces en tu
                        // posición y vainas cerca de ti.
                        if (distance >= FarDistance &&
                            farSeconds >= 1.5f)
                            return Find(
                                ((attackIndex % 3) + 3) % 3 == 0
                                    ? "madre-semillas"
                                    : ((attackIndex % 3) + 3) % 3 == 1
                                        ? "madre-raices"
                                        : summonsAlive < 2
                                            ? "madre-invocacion"
                                            : "madre-semillas");
                        return summonsAlive < 2 &&
                               ((attackIndex % 3) + 3) % 3 == 2
                            ? Find("madre-invocacion")
                            : Find("madre-raices");
                    }
                    if (distance <= 3.2f)
                        return Find("madre-abanico");
                    // F2 lejos: látigos en tu posición,
                    // esporas guiadas y látigo largo.
                    if (distance >= FarDistance &&
                        farSeconds >= 1.5f)
                        return Find(
                            ((attackIndex % 3) + 3) % 3 == 0
                                ? "madre-latigos"
                                : ((attackIndex % 3) + 3) % 3 == 1
                                    ? "madre-esporas"
                                    : "madre-latigo-largo");
                    return summonsAlive < 2 &&
                           ((attackIndex % 3) + 3) % 3 == 2
                        ? Find("madre-invocacion-f2")
                        : Find("madre-latigos");
                case "raiz":
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 3) + 3) % 3 == 0
                                ? "raiz-semilla"
                                : ((attackIndex % 3) + 3) % 3 == 1
                                    ? "raiz-agarre"
                                    : summonsAlive < 2
                                        ? "raiz-invocacion"
                                        : "raiz-semilla");
                    return summonsAlive < 2 &&
                           ((attackIndex % 3) + 3) % 3 == 2
                        ? Find("raiz-invocacion")
                        : Find("raiz-agarre");
                case "brinca":
                    // El salto alcanza cualquier esquina;
                    // lejos alterna con púas lanzadas.
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "brinca-salto"
                                : "brinca-puas");
                    if (elite &&
                        ((attackIndex % 2) + 2) % 2 == 1)
                        return Find("brinca-doble-salto");
                    return ((attackIndex % 3) + 3) % 3 == 2
                        ? Find("brinca-puas")
                        : Find("brinca-salto");
                case "capataz-cuatro-manos":
                    if (!phase2)
                    {
                        if (distance >= FarDistance &&
                            farSeconds >= 1.5f)
                        {
                            int slot =
                                ((attackIndex % 3) + 3) % 3;
                            return Find(slot == 0
                                ? "capataz-lanzamiento"
                                : slot == 1
                                    ? "capataz-lanza-herramienta"
                                    : "capataz-salto");
                        }
                        if (distance < 2.2f)
                        {
                            int slot =
                                ((attackIndex % 3) + 3) % 3;
                            return Find(slot == 0
                                ? "capataz-martillo"
                                : slot == 1
                                    ? "capataz-sierra"
                                    : "capataz-tenazas");
                        }
                        return ((attackIndex % 2) + 2) % 2 == 0
                            ? Find("capataz-barrena")
                            : Find("capataz-martillo");
                    }
                    if (distance >= FarDistance &&
                        farSeconds >= 1.5f)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "capataz-lluvia-herramientas"
                                : "capataz-lanzamiento-salto");
                    if (distance < 2.6f)
                        return Find("capataz-combo");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("capataz-torbellino")
                        : Find("capataz-combo");
                case "marioneta":
                    // Lejos: rebote en 3 puntos y tirón de
                    // hilos que se te pega sin dañar.
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "marioneta-engranaje-rebote"
                                : "marioneta-tiron");
                    if (distance <= 2.0f)
                        return Find("marioneta-tijera");
                    return elite &&
                           ((attackIndex % 2) + 2) % 2 == 1
                        ? Find("marioneta-engranaje-elite")
                        : Find("marioneta-engranaje");
                case "banco":
                    if (distance <= 1.8f)
                        return Find("banco-mordaza");
                    // Lejos: tuercas-clavos y ráfaga (élite
                    // en abanico de 3 líneas).
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "banco-tuercas-clavos"
                                : elite
                                    ? "banco-clavos-elite"
                                    : "banco-clavos");
                    return ((attackIndex % 3) + 3) % 3 == 2
                        ? Find("banco-giro")
                        : Find(elite
                            ? "banco-clavos-elite"
                            : "banco-clavos");
                case "polilla":
                    // Lejos: escamas-alma que persiguen y
                    // embestida larga; cerca embiste.
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "polilla-escamas-alma"
                                : elite
                                    ? "polilla-embestida-elite"
                                    : "polilla-embestida");
                    return elite &&
                           ((attackIndex % 2) + 2) % 2 == 1
                        ? Find("polilla-embestida-elite")
                        : Find("polilla-embestida");
                case "carcelero-hundido":
                    if (!phase2)
                    {
                        // Lejos nunca solo melee: cadena que
                        // arrastra, almas en arco, espiral.
                        if (distance >= FarDistance)
                        {
                            int slot =
                                ((attackIndex % 3) + 3) % 3;
                            return Find(slot == 0
                                ? "carcelero-cadena-arrastre"
                                : slot == 1
                                    ? "carcelero-almas-jaula"
                                    : "carcelero-espiral");
                        }
                        if (distance <= 2.6f)
                            return Find("carcelero-gancho");
                        int mid = ((attackIndex % 3) + 3) % 3;
                        return Find(mid == 0
                            ? "carcelero-tiron"
                            : mid == 1
                                ? "carcelero-espiral"
                                : "carcelero-gancho");
                    }
                    if (distance >= FarDistance)
                        return Find(
                            ((attackIndex % 2) + 2) % 2 == 0
                                ? "carcelero-almas-orbita-lanzadas"
                                : "carcelero-orbitas");
                    if (distance <= 3.0f)
                        return Find(
                            "carcelero-ganchos-cruzados");
                    return ((attackIndex % 2) + 2) % 2 == 0
                        ? Find("carcelero-pulso")
                        : Find("carcelero-orbitas");
                default:
                    return ChooseExpansion(creatureId, phase2,
                        distance, attackIndex);
            }
        }

        /// <summary>Elección genérica expansión por
        /// distancia: cerca castigo melee, lejos anti-kiteo
        /// (acercamiento/zona), media rotación completa.
        /// Null si la criatura no tiene ataques.</summary>
        private static LiveAttackDef ChooseExpansion(
            string creatureId, bool phase2, float distance,
            int attackIndex)
        {
            List<LiveAttackDef> all =
                AttacksFor(creatureId, phase2);
            if (all.Count == 0)
                return null;
            var pool = new List<LiveAttackDef>();
            foreach (LiveAttackDef def in all)
            {
                bool near = distance <= 2.8f;
                bool far = distance >= FarDistance;
                if (near && def.Role == AntiKiteoRole.Melee)
                    pool.Add(def);
                else if (far &&
                         def.Role != AntiKiteoRole.Melee)
                    pool.Add(def);
                else if (!near && !far)
                    pool.Add(def);
            }
            if (pool.Count == 0)
                pool = all;
            int index = ((attackIndex % pool.Count) +
                         pool.Count) % pool.Count;
            return pool[index];
        }

        /// <summary>Segundos lejos que exige el disparador de
        /// cada criatura (0 = sin espera, la distancia manda).</summary>
        public static float FarSecondsRequired(string creatureId)
        {
            switch (creatureId)
            {
                case "bestia-escoria": return BestiaFarSeconds;
                case "fuelle": return FuelleFarSeconds;
                case "tollan": return TollanFarSeconds;
                case "sierpe-nichos": return 2f;
                case "escriba-sin-ojos": return 1.5f;
                case "madre-espinas": return 1.5f;
                case "capataz-cuatro-manos": return 1.5f;
                default: return 0f;
            }
        }

        /// <summary>¿Cuenta como «lejos» para el disparador?</summary>
        public static bool IsFar(string creatureId, float distance)
        {
            switch (creatureId)
            {
                case "fuelle": return distance > 3.6f;
                case "lapida": return distance > 1.6f;
                case "escoria": return distance > 2.4f;
                case "sepulturero": return distance > 3f;
                case "sabueso": return distance >= 3.5f;
                case "marioneta": return distance > 2.6f;
                case "banco": return distance > 3f;
                default: return distance >= FarDistance;
            }
        }
    }
}
