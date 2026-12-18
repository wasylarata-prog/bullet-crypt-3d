using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Clip frame-by-frame aprobado (104/104): sprite
    /// entero horneado anclado a los pies, pose distinta por
    /// frame, duraciones exactas del manifiesto (ms, sin FPS
    /// uniforme). Nada se desarma en runtime: sustituye al
    /// títere por capas en las criaturas del lote.</summary>
    public sealed class FbfClipDef
    {
        /// <summary>Criatura spec: bestia-f1/f2, fuelle, tenaza,
        /// sierpe-f1/f2, sepulturero, sabueso o fx.</summary>
        public string Creature { get; }
        public string Clip { get; }
        /// <summary>Tira en Resources/Art/Fbf (frame 128 px,
        /// optimizada desde 256 sin perder el gate 48 px).</summary>
        public string Resource { get; }
        public int[] DurationsMs { get; }
        public int Frames => DurationsMs.Length;
        /// <summary>Índice del frame de daño/lanzamiento
        /// (4 en ataques; -1 sin evento). Frame 3 = smear,
        /// nunca daña.</summary>
        public int DamageFrame { get; }
        public bool Loop { get; }
        /// <summary>Frame vulnerable: Forja 6 (5 = follow),
        /// Catacumbas 5 (handoff familia).</summary>
        public int VulnerableFrame { get; }
        public int FrameWidthPx { get; }
        public int FrameHeightPx { get; }
        /// <summary>Frames de aviso del clip (incluido el
        /// smear final): estándar 4, Cripta/Tollan 3 (2 en
        /// tirón/pulso/invocación), clavos 2, giro 1,
        /// distancia Taller 3 con proyectil en el golpe.</summary>
        public int AvisoFrames { get; }
        public float TotalSeconds
        {
            get
            {
                int ms = 0;
                foreach (int d in DurationsMs) ms += d;
                return ms / 1000f;
            }
        }

        internal FbfClipDef(string creature, string clip,
            string resource, int[] durationsMs, int damageFrame,
            bool loop, int vulnerableFrame, int frameWidthPx,
            int frameHeightPx, int avisoFrames = 4)
        {
            Creature = creature; Clip = clip;
            Resource = resource; DurationsMs = durationsMs;
            DamageFrame = damageFrame; Loop = loop;
            VulnerableFrame = vulnerableFrame;
            FrameWidthPx = frameWidthPx;
            FrameHeightPx = frameHeightPx;
            AvisoFrames = avisoFrames;
        }
    }

    /// <summary>Sistema genérico frame-by-frame reutilizable por
    /// las demás familias: catálogo generado desde manifiestos
    /// (FrameByFrameCatalog.cs), reproductor puro por duraciones
    /// exactas y mapeo ataque/estado → clip. Lote 1: Forja
    /// (Bestia F1/F2, Fuelle, Tenaza) + Catacumbas (Sierpe
    /// F1/F2, Sepulturero, Sabueso) + distancia de ambas.</summary>
    public static partial class FrameByFrame
    {
        public static IReadOnlyList<FbfClipDef> All => Catalog;

        public static FbfClipDef Find(string creature,
            string clip)
        {
            foreach (FbfClipDef def in Catalog)
                if (def.Creature == creature &&
                    def.Clip == clip)
                    return def;
            return null;
        }

        /// <summary>Mapeo id código ↔ criatura spec (documentado
        /// en docs/fbf-lote1.md): bestia-escoria→bestia-f1/f2,
        /// escoria (Tenaza)→tenaza, sierpe-nichos→sierpe-f1/f2,
        /// sepulturero/sabueso directos. Lápida y Tollan siguen
        /// con títere (no están en el manifiesto lote 1).</summary>
        public static string SpecCreature(string codeId,
            bool phase2)
        {
            switch (codeId)
            {
                case "bestia-escoria":
                    return phase2 ? "bestia-f2" : "bestia-f1";
                case "fuelle": return "fuelle";
                case "escoria": return "tenaza";
                case "sierpe-nichos":
                    return phase2 ? "sierpe-f2" : "sierpe-f1";
                case "sepulturero": return "sepulturero";
                case "sabueso": return "sabueso";
                // Lote 2: mini-bosses directos F1/F2;
                // mecánica escriba-menor viste al Coro y
                // espina al Brinca (sprite de sector).
                case "escriba-sin-ojos":
                    return phase2 ? "escriba-f2" : "escriba-f1";
                case "madre-espinas":
                    return phase2 ? "madre-f2" : "madre-f1";
                case "copista": return "copista";
                case "coro": return "coro";
                case "raiz": return "raiz-caminante";
                case "brinca": return "brinca-espinas";
                // Lote 3: mini-bosses directos F1/F2;
                // mecánica engranaje viste al Banco,
                // ahogado a la Polilla y alma-atada a la
                // Lápida (sprites de sector); Tollan deja
                // el títere por el sprite entero horneado.
                case "capataz-cuatro-manos":
                    return phase2 ? "capataz-f2" : "capataz-f1";
                case "marioneta": return "marioneta";
                case "banco": return "banco";
                case "carcelero-hundido":
                    return phase2
                        ? "carcelero-f2" : "carcelero-f1";
                case "polilla": return "polilla";
                case "lapida": return "lapida";
                case "tollan":
                    return phase2 ? "tollan-f2" : "tollan-f1";
                // Expansión lote 1 (Acueducto/Bazar/Salina):
                // mobs directos, mini-bosses F1/F2.
                case "anguila-de-cadena":
                case "buzo-sin-aire":
                case "manos-largas":
                case "pregonero-hueco":
                case "perro-de-salmuera":
                case "cosechador-de-sal":
                    return codeId;
                case "compuerta-viviente":
                    return phase2
                        ? "compuerta-viviente-f2"
                        : "compuerta-viviente-f1";
                case "tasador":
                    return phase2 ? "tasador-f2" : "tasador-f1";
                case "viuda":
                    return phase2 ? "viuda-f2" : "viuda-f1";
                // Elenco expansion pisos 4-10 (371/371
                // tablero 8790): mobs directos, mini-bosses
                // F1/F2.
                case "cometa-encadenado":
                case "lente-andante":
                case "lobo-de-escarcha":
                case "gancho-de-hielo":
                case "mascara-vacia":
                case "tramoyista":
                case "cangrejo-de-caldera":
                case "sombra-de-vapor":
                case "grumete-ahogado":
                case "gaviota-de-hueso":
                case "obrera-sin-alas":
                case "zangano-de-humo":
                case "topo-de-carbon":
                case "lampara-andante":
                    return codeId;
                case "vigia-de-cristal":
                    return phase2
                        ? "vigia-de-cristal-f2"
                        : "vigia-de-cristal-f1";
                case "carnicero":
                    return phase2
                        ? "carnicero-f2" : "carnicero-f1";
                case "apuntador":
                    return phase2
                        ? "apuntador-f2" : "apuntador-f1";
                case "matrona-de-vapor":
                    return phase2
                        ? "matrona-de-vapor-f2"
                        : "matrona-de-vapor-f1";
                case "capitan":
                    return phase2 ? "capitan-f2" : "capitan-f1";
                case "reina":
                    return phase2 ? "reina-f2" : "reina-f1";
                case "veta-madre":
                    return phase2
                        ? "veta-madre-f2" : "veta-madre-f1";
                default: return null;
            }
        }

        public static bool HasFrameByFrame(string codeId) =>
            SpecCreature(codeId, false) != null;

        /// <summary>Clip de estado base: idle/mover (loop),
        /// recibir/morir (una vez). Null si la criatura no es
        /// del lote.</summary>
        public static FbfClipDef StateClip(string codeId,
            bool phase2, string state)
        {
            string creature = SpecCreature(codeId, phase2);
            return creature == null
                ? null : Find(creature, state);
        }

        // ---- Mara Mochila-horno (13/13 tablero 8793) ----
        // Manos vacias: el arma equipada se monta en el
        // socket de mano derecha y rota con el apuntado,
        // sin arma horneada. Socket en frame 512:
        // (170.3, 270.2), pivote pies (256, 471).
        public const float MaraSocketX512 = 170.3f;
        public const float MaraSocketY512 = 270.2f;
        public const float MaraFeetX512 = 256f;
        public const float MaraFeetY512 = 471f;

        /// <summary>Direccion cardinal de Mara por vector
        /// (x,y): sur/norte/este/oeste sin espejo ciego.</summary>
        public static string MaraDirection(float x, float y)
        {
            if (Math.Abs(x) > Math.Abs(y))
                return x >= 0f ? "este" : "oeste";
            return y >= 0f ? "norte" : "sur";
        }

        /// <summary>Clip de Mara por estado: idle/caminar en
        /// 4 direcciones; disparar/esquiva/habilidad/herido/
        /// muerte solo sur (producido y aprobado asi).</summary>
        public static FbfClipDef MaraClip(string state,
            float dirX, float dirY)
        {
            if (state == "idle" || state == "caminar")
                return Find("mara", state + "-" +
                    MaraDirection(dirX, dirY));
            return Find("mara", state + "-sur");
        }

        // ---- Bruno Estilo 2 (13/13 tablero 8797) ----
        // Manos vacias: arma equipada en socket mano derecha
        // (153.8,304.8) frame 512, pivote pies (256,471);
        // el arma de ejemplo de disparar NO va horneada.
        public const float BrunoSocketX512 = 153.8f;
        public const float BrunoSocketY512 = 304.8f;
        public const float BrunoFeetX512 = 256f;
        public const float BrunoFeetY512 = 471f;

        public static string BrunoDirection(float x, float y) =>
            MaraDirection(x, y);

        public static FbfClipDef BrunoClip(string state,
            float dirX, float dirY)
        {
            if (state == "idle" || state == "caminar")
                return Find("bruno", state + "-" +
                    BrunoDirection(dirX, dirY));
            return Find("bruno", state + "-sur");
        }

        // ---- Odilia Velo y mascara (13/13, pelo corregido) ----
        // Manos vacias: socket mano derecha (203.4,289.8)
        // frame 512, pivote pies (256,471); arma de ejemplo
        // de disparar NO horneada.
        public const float OdiliaSocketX512 = 203.4f;
        public const float OdiliaSocketY512 = 289.8f;

        /// <summary>Cuerpos jugables FBF con socket.</summary>
        public static bool IsFbfBodyId(string bodyId) =>
            bodyId == "mara" || bodyId == "bruno" ||
            bodyId == "odilia" || bodyId == "vera" || bodyId == "ivo" || bodyId == "sabela";

        /// <summary>Socket mano derecha (frame 512) por
        /// cuerpo FBF; pies siempre (256,471).</summary>
        public static bool BodySocket(string bodyId,
            out float socketX, out float socketY)
        {
            switch (bodyId)
            {
                case "mara":
                    socketX = MaraSocketX512;
                    socketY = MaraSocketY512;
                    return true;
                case "bruno":
                    socketX = BrunoSocketX512;
                    socketY = BrunoSocketY512;
                    return true;
                case "odilia":
                    socketX = OdiliaSocketX512;
                    socketY = OdiliaSocketY512;
                    return true;
                case "sabela":
                    // Sabela Bibliotecaria 13/13 tablero
                    // 8807: socket (192.8,263.5) frame 512.
                    socketX = 192.8f;
                    socketY = 263.5f;
                    return true;
                case "ivo":
                    // Ivo Campanero 13/13: socket mano
                    // derecha (187.4,292.7) frame 512.
                    socketX = 187.4f;
                    socketY = 292.7f;
                    return true;
                case "vera":
                    // Vera Ash Trader 13/13: socket mano
                    // derecha (200.1,292.5) frame 512.
                    socketX = 200.1f;
                    socketY = 292.5f;
                    return true;
                default:
                    socketX = 256f;
                    socketY = 471f;
                    return false;
            }
        }

        /// <summary>Clip FBF de cuerpo jugable por
        /// estado/direccion; null si no es cuerpo FBF.
        /// idle/caminar 4 direcciones, resto sur.</summary>
        public static FbfClipDef BodyClip(string bodyId,
            string state, float dirX, float dirY)
        {
            if (!IsFbfBodyId(bodyId))
                return null;
            if (state == "idle" || state == "caminar")
                return Find(bodyId, state + "-" +
                    MaraDirection(dirX, dirY));
            return Find(bodyId, state + "-sur");
        }

        // Ataque vivo → clip horneado. bestia-cola reusa el
        // barrido (cadena) y transformación el clip propio.
        private static readonly Dictionary<string, string[]>
            AttackClips = new Dictionary<string, string[]>
            {
                { "bestia-carga", new[] { "bestia-f1", "ataque-carga" } },
                { "bestia-mortero", new[] { "bestia-f1", "ataque-mortero" } },
                { "bestia-cola", new[] { "bestia-f1", "ataque-barrido" } },
                { "bestia-transformacion", new[] { "bestia-f1", "transformacion-f2" } },
                { "bestia-triple", new[] { "bestia-f2", "ataque-triple-carga" } },
                { "bestia-anillo", new[] { "bestia-f2", "ataque-anillo" } },
                { "bestia-lluvia", new[] { "bestia-f2", "ataque-lluvia" } },
                { "bestia-brasas-arco", new[] { "bestia-f1", "ataque-brasas-arco" } },
                { "bestia-brasas-cruzado", new[] { "bestia-f2", "ataque-brasas-arco-cruzado" } },
                { "fuelle-cono", new[] { "fuelle", "ataque-cono" } },
                { "fuelle-escupir", new[] { "fuelle", "ataque-escupe" } },
                { "fuelle-chorro", new[] { "fuelle", "ataque-chorro-ceniza" } },
                { "tenaza-carga", new[] { "tenaza", "ataque-carga-cruce" } },
                { "tenaza-pinza", new[] { "tenaza", "ataque-pinza-doble" } },
                { "tenaza-garra", new[] { "tenaza", "ataque-garra-cadena" } },
                { "sierpe-mordida", new[] { "sierpe-f1", "mordida" } },
                { "sierpe-abanico", new[] { "sierpe-f1", "abanico" } },
                { "sierpe-cerco", new[] { "sierpe-f1", "cerco" } },
                { "sierpe-deslizamiento", new[] { "sierpe-f1", "deslizamiento-antikiteo" } },
                { "sierpe-transformacion", new[] { "sierpe-f2", "transformacion" } },
                { "sierpe-mordida-doble", new[] { "sierpe-f2", "mordida-doble" } },
                { "sierpe-abanico-cruzado", new[] { "sierpe-f2", "abanico-cruzado" } },
                { "sierpe-cerco-doble", new[] { "sierpe-f2", "cerco-doble" } },
                { "sepulturero-palada", new[] { "sepulturero", "palada-arco" } },
                { "sepulturero-desenterrar", new[] { "sepulturero", "desenterrar" } },
                { "sepulturero-palada-lanzada", new[] { "sepulturero", "palada-lanzada-antikiteo" } },
                { "sepulturero-explosion", new[] { "sepulturero", "elite-explosion" } },
                { "sabueso-salto", new[] { "sabueso", "salto-linea" } },
                { "sabueso-abanico", new[] { "sabueso", "abanico-costillas" } },
                { "sabueso-salto-largo", new[] { "sabueso", "salto-largo-antikiteo" } },
                                { "sabueso-giro", new[] { "sabueso", "elite-giro" } },
                // Lote 2 Archivo.
                { "escriba-copia", new[] { "escriba-f1", "ataque-copia" } },
                { "escriba-zonas-tinta", new[] { "escriba-f1", "tinta-posicion" } },
                { "escriba-abanico", new[] { "escriba-f2", "ataque-abanico" } },
                { "escriba-copia-doble", new[] { "escriba-f2", "poder-copia-doble" } },
                { "escriba-tinta-abanico", new[] { "escriba-f2", "abanico-tinta-plumas" } },
                { "escriba-salto-atril", new[] { "escriba-f1", "salto-atril" } },
                { "escriba-transformacion", new[] { "escriba-f1", "transformacion" } },
                { "copista-plumas", new[] { "copista", "ataque-plumas" } },
                { "copista-copia-debil", new[] { "copista", "poder-copia-debil" } },
                { "copista-plumas-cuchilla", new[] { "copista", "plumas-cuchilla" } },
                { "copista-trepa-y-cae", new[] { "copista", "trepa-y-cae" } },
                { "coro-lluvia", new[] { "coro", "ataque-lluvia-cosida" } },
                { "coro-hilo-guia", new[] { "coro", "poder-hilo-guia" } },
                { "coro-agujas-cosidas", new[] { "coro", "agujas-cosidas" } },
                { "coro-puntada-escape", new[] { "coro", "puntada-escape" } },
                // Lote 2 Jardín. Salto-atril F2 reusa el clip
                // F1 (hay tira escriba-f2/salto-atril en el
                // catálogo; el mapeo por fase queda deuda).
                { "madre-raices", new[] { "madre-f1", "ataque-raices" } },
                { "madre-invocacion", new[] { "madre-f1", "ataque-invocacion" } },
                { "madre-semillas", new[] { "madre-f1", "semillas-zona" } },
                { "madre-abanico", new[] { "madre-f2", "ataque-abanico" } },
                { "madre-latigos", new[] { "madre-f2", "ataque-latigos" } },
                { "madre-invocacion-f2", new[] { "madre-f2", "ataque-invocacion" } },
                { "madre-esporas", new[] { "madre-f2", "esporas-guiadas" } },
                { "madre-latigo-largo", new[] { "madre-f2", "latigo-largo" } },
                { "madre-transformacion", new[] { "madre-transicion", "transicion-f1-f2" } },
                { "raiz-agarre", new[] { "raiz-caminante", "ataque-agarre" } },
                { "raiz-invocacion", new[] { "raiz-caminante", "ataque-invocacion" } },
                { "raiz-semilla", new[] { "raiz-caminante", "semilla-escupida" } },
                { "brinca-salto", new[] { "brinca-espinas", "ataque-salto" } },
                { "brinca-doble-salto", new[] { "brinca-espinas", "ataque-doble-salto-elite" } },
                { "brinca-puas", new[] { "brinca-espinas", "puas-lanzadas" } },
                // Lote 3 Taller.
                { "capataz-martillo", new[] { "capataz-f1", "martillo" } },
                { "capataz-sierra", new[] { "capataz-f1", "sierra" } },
                { "capataz-tenazas", new[] { "capataz-f1", "tenazas" } },
                { "capataz-barrena", new[] { "capataz-f1", "barrena" } },
                { "capataz-lanzamiento", new[] { "capataz-f1", "lanzamiento" } },
                { "capataz-salto", new[] { "capataz-f1", "salto" } },
                { "capataz-lanza-herramienta", new[] { "capataz-f1", "lanza-herramienta" } },
                { "capataz-combo", new[] { "capataz-f2", "combo" } },
                { "capataz-torbellino", new[] { "capataz-f2", "torbellino" } },
                { "capataz-lanzamiento-salto", new[] { "capataz-f2", "lanzamiento-salto" } },
                { "capataz-lluvia-herramientas", new[] { "capataz-f2", "lluvia-herramientas" } },
                { "capataz-transformacion", new[] { "capataz-f2", "transformacion" } },
                { "marioneta-engranaje", new[] { "marioneta", "engranaje" } },
                { "marioneta-engranaje-elite", new[] { "marioneta", "engranaje" } },
                { "marioneta-tijera", new[] { "marioneta", "tijera" } },
                { "marioneta-tiron", new[] { "marioneta", "tiron" } },
                { "marioneta-engranaje-rebote", new[] { "marioneta", "engranaje-rebote" } },
                { "banco-clavos", new[] { "banco", "clavos" } },
                { "banco-clavos-elite", new[] { "banco", "clavos" } },
                { "banco-mordaza", new[] { "banco", "mordaza" } },
                { "banco-giro", new[] { "banco", "giro" } },
                { "banco-tuercas-clavos", new[] { "banco", "tuercas-clavos" } },
                // Lote 3 Cripta Baja + Lápida + Tollan.
                { "polilla-embestida", new[] { "polilla", "embestida" } },
                { "polilla-embestida-elite", new[] { "polilla", "embestida" } },
                { "polilla-escamas-alma", new[] { "polilla", "escamas-alma" } },
                { "lapida-losa", new[] { "lapida", "golpe-losa" } },
                { "lapida-onda", new[] { "lapida", "golpe-losa" } },
                { "lapida-esquirla-losa", new[] { "lapida", "esquirla-losa" } },
                { "carcelero-gancho", new[] { "carcelero-f1", "gancho" } },
                { "carcelero-espiral", new[] { "carcelero-f1", "espiral" } },
                { "carcelero-tiron", new[] { "carcelero-f1", "tiron" } },
                { "carcelero-almas-jaula", new[] { "carcelero-f1", "almas-jaula" } },
                { "carcelero-cadena-arrastre", new[] { "carcelero-f1", "cadena-arrastre" } },
                { "carcelero-ganchos-cruzados", new[] { "carcelero-f2", "ganchos-cruzados" } },
                { "carcelero-orbitas", new[] { "carcelero-f2", "orbitas" } },
                { "carcelero-pulso", new[] { "carcelero-f2", "pulso" } },
                { "carcelero-almas-orbita-lanzadas", new[] { "carcelero-f2", "almas-orbita-lanzadas" } },
                { "carcelero-transformacion", new[] { "carcelero", "transformacion" } },
                { "tollan-tanido", new[] { "tollan-f1", "tanido" } },
                { "tollan-losas", new[] { "tollan-f1", "aplastamiento" } },
                { "tollan-invocacion", new[] { "tollan-f1", "invocacion" } },
                { "tollan-transformacion", new[] { "tollan", "transformacion" } },
                { "tollan-doble-tanido", new[] { "tollan-f2", "doble-tanido" } },
                { "tollan-lluvia", new[] { "tollan-f2", "lluvia-esquirlas" } },
                { "tollan-barrido", new[] { "tollan-f2", "barrido" } },
                { "tollan-tanido-circulo", new[] { "tollan-f1", "tanido-circulo-jugador" } },
                { "tollan-circulos-pacto", new[] { "tollan-f2", "circulos-pacto" } },
            };

        public static FbfClipDef AttackClip(string attackId,
            bool phase2 = false)
        {
            // Salto de atril: tira propia por fase.
            if (attackId == "escriba-salto-atril" && phase2)
                return Find("escriba-f2", "salto-atril");
            if (attackId == null)
                return null;
            if (AttackClips.TryGetValue(attackId,
                    out string[] pair))
                return Find(pair[0], pair[1]);
            // Expansión lote 1: ataque definido en catálogo
            // sin piso/spawn (no jugable hasta integrar
            // Acueducto/Bazar/Salina en Bajada).
            if (ExpansionAttackClips.TryGetValue(attackId,
                    out string[] exp))
                return Find(exp[0], exp[1]);
            // Elenco expansion pisos 4-10 (91 ataques).
            if (ElencoAttackClips.TryGetValue(attackId,
                    out string[] elenco))
                return Find(elenco[0], elenco[1]);
            return null;
        }

        /// <summary>Ids de ataque de expansión lote 1
        /// definidos en catálogo (sin pisos: no jugables
        /// todavía, ver docs/fbf-expansion-lote1.md).</summary>
        public static IReadOnlyCollection<string>
            ExpansionAttackIds => ExpansionAttackClips.Keys;

        public static bool IsExpansionAttack(string attackId) =>
            attackId != null &&
            ExpansionAttackClips.ContainsKey(attackId);

        /// <summary>Proyectil/impacto/telegraph a distancia por
        /// ataque (tiras fx del manifiesto distancia).</summary>
        public static FbfClipDef FxClip(string attackId,
            string kind)
        {
            // Distancia de expansión: fx compartidos por
            // tipo (chorro/burbuja/geiser/anfora/monedas/
            // eco/cristal/salmuera), importados una vez.
            if (attackId != null &&
                ExpansionFxTipos.TryGetValue(attackId,
                    out string tipo))
                return Find("fx", tipo + "-" + kind);
            // Elenco: fx distancia del piso por criatura
            // (prefijo de tira; el id de ataque empieza por
            // el id de criatura).
            if (attackId != null)
                foreach (var pair in ElencoFxPorCriatura)
                    if (attackId.StartsWith(pair.Key + "-"))
                        return Find("fx",
                            pair.Value + "-" + kind);
            switch (attackId)
            {
                case "bestia-brasas-arco":
                    return Find("fx", "ataque-brasas-arco-" + kind);
                case "bestia-brasas-cruzado":
                    return Find("fx",
                        "ataque-brasas-arco-cruzado-" + kind);
                case "fuelle-chorro":
                    return Find("fx",
                        "ataque-chorro-ceniza-" + kind);
                case "tenaza-garra":
                    return Find("fx",
                        "ataque-garra-cadena-" + kind);
                case "sierpe-abanico":
                case "sierpe-abanico-cruzado":
                case "sabueso-abanico":
                    return Find("fx", kind == "proyectil"
                        ? "proyectil-hueso"
                        : kind == "impacto"
                            ? "impacto-hueso"
                            : "telegraph-abanico");
                case "sepulturero-palada-lanzada":
                case "sepulturero-desenterrar":
                    return Find("fx", kind == "proyectil"
                        ? "proyectil-tierra"
                        : kind == "impacto"
                            ? "impacto-tierra"
                            : "telegraph-circulo");
                case "sierpe-deslizamiento":
                case "sabueso-salto-largo":
                    return Find("fx", kind == "impacto"
                        ? "impacto-salto" : "telegraph-carril");
                case "escriba-zonas-tinta":
                    return Find("fx",
                        "escriba-f1-tinta-posicion-" + kind);
                case "escriba-tinta-abanico":
                    return Find("fx",
                        "escriba-f2-abanico-tinta-plumas-" +
                        kind);
                case "copista-plumas-cuchilla":
                case "copista-plumas":
                    return Find("fx",
                        "copista-plumas-cuchilla-" + kind);
                case "coro-agujas-cosidas":
                case "coro-lluvia":
                    return Find("fx",
                        "coro-agujas-cosidas-" + kind);
                case "madre-semillas":
                    return Find("fx", kind == "proyectil"
                        ? "madre-f1-semillas-zona-proyectil"
                        : "madre-f1-semillas-zona-" +
                          "telegraph-impacto");
                case "madre-esporas":
                    return Find("fx", kind == "proyectil"
                        ? "madre-f2-esporas-guiadas-proyectil"
                        : "madre-f2-esporas-guiadas-" +
                          "telegraph-impacto");
                case "madre-latigo-largo":
                    return Find("fx", kind == "proyectil"
                        ? "madre-f2-latigo-largo-proyectil"
                        : "madre-f2-latigo-largo-" +
                          "telegraph-impacto");
                case "raiz-semilla":
                    return Find("fx", kind == "proyectil"
                        ? "raiz-semilla-escupida-proyectil"
                        : "raiz-semilla-escupida-" +
                          "telegraph-impacto");
                case "brinca-puas":
                    return Find("fx", kind == "proyectil"
                        ? "brinca-puas-lanzadas-proyectil"
                        : "brinca-puas-lanzadas-" +
                          "telegraph-impacto");
                // Lote 3 distancia: fx propios por ataque.
                case "banco-tuercas-clavos":
                    return Find("fx",
                        "banco-tuercas-clavos-" + kind);
                case "marioneta-engranaje-rebote":
                    return Find("fx",
                        "marioneta-engranaje-rebote-" + kind);
                case "capataz-lanza-herramienta":
                    return Find("fx",
                        "capataz-f1-lanza-herramienta-" + kind);
                case "capataz-lluvia-herramientas":
                    return Find("fx",
                        "capataz-f2-lluvia-herramientas-" +
                        kind);
                case "polilla-escamas-alma":
                    return Find("fx",
                        "polilla-escamas-alma-" + kind);
                case "lapida-esquirla-losa":
                    return Find("fx",
                        "lapida-esquirla-losa-" + kind);
                case "carcelero-almas-jaula":
                    return Find("fx",
                        "carcelero-f1-almas-jaula-" + kind);
                case "carcelero-cadena-arrastre":
                    return Find("fx",
                        "carcelero-f1-cadena-arrastre-" +
                        kind);
                case "carcelero-almas-orbita-lanzadas":
                    return Find("fx",
                        "carcelero-f2-almas-orbita-" +
                        "lanzadas-" + kind);
                case "tollan-tanido-circulo":
                    return Find("fx",
                        "tollan-f1-tanido-circulo-jugador-" +
                        kind);
                case "tollan-circulos-pacto":
                    return Find("fx",
                        "tollan-f2-circulos-pacto-" + kind);
                default:
                    return null;
            }
        }

        /// <summary>Frame en t con duraciones exactas (idle/
        /// mover en loop; recibir/morir se quedan en el último).</summary>
        public static int FrameAtExact(FbfClipDef clip,
            float elapsedSeconds)
        {
            if (clip == null) return 0;
            float total = clip.TotalSeconds;
            float t = Math.Max(0f, elapsedSeconds);
            if (clip.Loop && total > 0f)
                t %= total;
            float acc = 0f;
            for (int i = 0; i < clip.Frames; i++)
            {
                acc += clip.DurationsMs[i] / 1000f;
                if (t < acc) return i;
            }
            return clip.Frames - 1;
        }

        /// <summary>Instante exacto del evento de daño dentro
        /// del clip (suma de frames previos al golpe).</summary>
        public static float DamageEventSeconds(FbfClipDef clip)
        {
            if (clip == null || clip.DamageFrame < 0)
                return -1f;
            int ms = 0;
            for (int i = 0; i < clip.DamageFrame; i++)
                ms += clip.DurationsMs[i];
            return ms / 1000f;
        }

        /// <summary>Frame de ataque según fase viva. Aviso:
        /// frames 0-1 exactos, frame intermedio sostenido y
        /// smear final exacto pegado al golpe (AvisoFrames
        /// del manifiesto: estándar 4, Cripta 3, clavos 2,
        /// giro 1). Golpe: del primer frame de golpe al
        /// previo al vulnerable, proporcional a la fase
        /// (proyectil/vuelo incluidos). Vulnerable: frame
        /// vulnerable sostenido (ventana spec &gt; frame).
        /// Recuperación: frames restantes exactos y último
        /// sostenido.</summary>
        public static int AttackFrame(FbfClipDef clip,
            LivePhase phase, float phaseElapsed,
            float phaseDuration)
        {
            if (clip == null)
                return 0;
            float t = Math.Max(0f, phaseElapsed);
            int avisoFrames = Math.Max(1,
                Math.Min(clip.AvisoFrames, clip.Frames));
            float d0 = clip.DurationsMs[0] / 1000f;
            float dSmear = clip.DurationsMs[avisoFrames - 1] /
                1000f;
            switch (phase)
            {
                case LivePhase.Aviso:
                {
                    float avisoClip = 0f;
                    for (int i = 0; i < avisoFrames; i++)
                        avisoClip += clip.DurationsMs[i] /
                            1000f;
                    if (phaseDuration > 0f &&
                        phaseDuration < avisoClip)
                    {
                        // Aviso spec más corto que el clip
                        // (transformación): compresión
                        // proporcional, smear pegado al golpe.
                        float scaled = t / phaseDuration *
                            avisoClip;
                        float acc = 0f;
                        for (int i = 0; i < avisoFrames; i++)
                        {
                            acc += clip.DurationsMs[i] /
                                1000f;
                            if (scaled < acc) return i;
                        }
                        return avisoFrames - 1;
                    }
                    if (avisoFrames == 1)
                        return 0;
                    if (t < d0) return 0;
                    if (t >= Math.Max(d0,
                            phaseDuration - dSmear))
                        return avisoFrames - 1;
                    // Intermedio: frame 1 (y el 2 en el
                    // estándar de 4 tras su duración exacta).
                    if (avisoFrames >= 4)
                    {
                        float d1 = clip.DurationsMs[1] /
                            1000f;
                        return t < d0 + d1 ? 1 : 2;
                    }
                    return 1;
                }
                case LivePhase.Golpe:
                {
                    int first = avisoFrames;
                    int last = Math.Max(first,
                        clip.VulnerableFrame - 1);
                    if (last <= first || phaseDuration <= 0f)
                        return Math.Min(first,
                            clip.Frames - 1);
                    float progress = Math.Min(1f,
                        t / phaseDuration);
                    int frame = first + (int)(progress *
                        (last - first + 1));
                    return Math.Min(last, frame);
                }
                case LivePhase.Vulnerable:
                    return Math.Min(clip.VulnerableFrame,
                        clip.Frames - 1);
                case LivePhase.Recuperacion:
                {
                    float acc = 0f;
                    for (int i = clip.VulnerableFrame + 1;
                         i < clip.Frames; i++)
                    {
                        acc += clip.DurationsMs[i] / 1000f;
                        if (t < acc) return i;
                    }
                    return clip.Frames - 1;
                }
                default:
                    return 0;
            }
        }

        /// <summary>Interrupciones del handoff: morir cancela
        /// cualquier clip; recibir interrumpe el aviso, nunca
        /// el golpe ya lanzado.</summary>
        public static bool HitInterrupts(LivePhase phase) =>
            phase == LivePhase.Aviso;
    }
}
