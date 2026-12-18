using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Capas VFX apagables por separado (flujo
    /// oficial): la comparación OFF/ON apaga el detalle,
    /// nunca el telegraph de justicia en partida.</summary>
    [Flags]
    public enum VfxLayers
    {
        None = 0,
        Telegraph = 1,
        Flipbook = 2,
        Particles = 4,
        Light = 8,
        Sound = 16,
        HitStop = 32,
        All = Telegraph | Flipbook | Particles | Light |
              Sound | HitStop,
        /// <summary>OFF de captura: solo telegraph estándar
        /// (justicia intacta), sin detalle.</summary>
        TelegraphOnly = Telegraph,
    }

    /// <summary>
    /// Estándar telegraph oficial (ESTANDAR-TELEGRAPH.md,
    /// tablero 8783): rojo claro translúcido con pulso ~2 Hz,
    /// triple borde sandwich, hatch y marcas. Prohibido el
    /// rojo oscuro anterior. Rojo solo daño enemigo; ámbar
    /// vulnerable; destino sin daño violeta declarado.
    /// </summary>
    public static class TelegraphStandard
    {
        // Relleno rgba(255,45,28,0.28-0.44)
        public const float FillR = 1f;
        public const float FillG = 45f / 255f;
        public const float FillB = 28f / 255f;
        public const float FillAlphaMin = 0.28f;
        public const float FillAlphaMax = 0.44f;
        // Zona cargada rgba(255,90,40,0.45)
        public const float ChargedR = 1f;
        public const float ChargedG = 90f / 255f;
        public const float ChargedB = 40f / 255f;
        public const float ChargedAlpha = 0.45f;
        // Triple borde: #2B0505 a0.78 -> #FFF6C8 -> #FFC400
        public const float OuterR = 0x2B / 255f;
        public const float OuterG = 0x05 / 255f;
        public const float OuterB = 0x05 / 255f;
        public const float OuterAlpha = 0.78f;
        public const float BrightR = 1f;
        public const float BrightG = 0xF6 / 255f;
        public const float BrightB = 0xC8 / 255f;
        public const float InnerR = 1f;
        public const float InnerG = 0xC4 / 255f;
        public const float InnerB = 0f;
        // Hatch rgba(255,180,120,0.27), marcas #FFF0AA
        public const float HatchR = 1f;
        public const float HatchG = 180f / 255f;
        public const float HatchB = 120f / 255f;
        public const float HatchAlpha = 0.27f;
        public const float MarkR = 1f;
        public const float MarkG = 0xF0 / 255f;
        public const float MarkB = 0xAA / 255f;
        // Ámbar vulnerable (nunca rojo)
        public const float VulnerableR = 1f;
        public const float VulnerableG = 0.82f;
        public const float VulnerableB = 0.25f;

        public const float PulseHz = 2f;
        public const float FlashSeconds = 0.08f;
        /// <summary>Últimos 200 ms el pulso acelera.</summary>
        public const float PulseAccelWindowSeconds = 0.2f;
        /// <summary>Buckets de relleno cargado (sprite por
        /// bucket, sin shader caro).</summary>
        public const int ProgressBuckets = 8;
        /// <summary>Techo de telegraphs dibujados a la vez
        /// (pool; el gate de fuertes sigue en 2).</summary>
        public const int MaxTelegraphViews = 12;
        public const int MaxFlipbookPool = 8;
        public const int MaxParticleBurst = 24;
        public const float MaxHitStopSeconds = 0.045f;

        /// <summary>Alpha del relleno con pulso ~2 Hz entre
        /// 0,28 y 0,44; acelera en los últimos 200 ms.</summary>
        public static float PulseAlpha(float timeSeconds,
            float remainingSeconds)
        {
            float hz = remainingSeconds >= 0f &&
                       remainingSeconds <
                       PulseAccelWindowSeconds
                ? PulseHz * 2f : PulseHz;
            float wave = 0.5f + 0.5f * (float)Math.Sin(
                timeSeconds * hz * 2.0 * Math.PI);
            return FillAlphaMin +
                   (FillAlphaMax - FillAlphaMin) * wave;
        }

        public static int ProgressBucket(float progress)
        {
            if (!(progress > 0f)) return 0;
            if (progress >= 1f) return ProgressBuckets;
            return (int)(progress * ProgressBuckets);
        }

        /// <summary>Rojo oscuro/marrón prohibido como relleno
        /// o borde único (#5A0A0A y familia).</summary>
        public static bool IsForbiddenDarkRed(float r, float g,
            float b)
        {
            return r > 0.15f && r < 0.55f && g < 0.12f &&
                   b < 0.12f;
        }

        /// <summary>Hit-stop del manifiesto acotado: solo
        /// golpes con spec, techo 45 ms, nunca por disparo.</summary>
        public static float HitStopSeconds(int manifestMs)
        {
            if (manifestMs <= 0) return 0f;
            return Math.Min(manifestMs / 1000f,
                MaxHitStopSeconds);
        }
    }

    /// <summary>Pieza VFX detallada importada (tira flipbook
    /// por familia/piso) cableada a un LiveAttack por id.
    /// LiveId null = capa sin ataque propio (élite,
    /// partículas, transformación, estándar).</summary>
    public sealed class VfxDef
    {
        public string Family { get; }
        public string Piece { get; }
        public string LiveId { get; }
        public int Frames { get; }
        public int FrameWidthPx { get; }
        public int FrameHeightPx { get; }
        public int PoolMax { get; }
        public int HitStopMs { get; }
        public string Resource =>
            "Vfx/" + Family + "/" + Piece;
        /// <summary>Spec sonido aviso/golpe (ids sfx.vfx.* del
        /// manifiesto; el cue audible lo pone el ataque).</summary>
        public string SoundSpec =>
            "sfx.vfx." + Family + "." + Piece + ".aviso/golpe";
        public float HitStopSeconds =>
            TelegraphStandard.HitStopSeconds(HitStopMs);
        /// <summary>Partículas del golpe acotadas al pool del
        /// manifiesto y al techo global.</summary>
        public int ParticleCount =>
            Math.Min(PoolMax, TelegraphStandard.MaxParticleBurst);

        internal VfxDef(string family, string piece,
            string liveId, int frames, int frameWidthPx,
            int frameHeightPx, int poolMax, int hitStopMs)
        {
            Family = family; Piece = piece; LiveId = liveId;
            Frames = Math.Max(1, frames);
            FrameWidthPx = Math.Max(1, frameWidthPx);
            FrameHeightPx = Math.Max(1, frameHeightPx);
            PoolMax = Math.Max(1, poolMax);
            HitStopMs = Math.Max(0, hitStopMs);
        }

        /// <summary>Frame de golpe: se reproduce la cola de
        /// impacto de la tira (desde el 55 %), no el aviso
        /// horneado (el telegraph real es el procedural).</summary>
        public int ImpactStartFrame =>
            Math.Min(Frames - 1,
                (int)Math.Ceiling(Frames * 0.55f));

        public int ImpactFrameAt(float elapsedSeconds,
            float durationSeconds)
        {
            int start = ImpactStartFrame;
            int count = Frames - start;
            if (count <= 1 || durationSeconds <= 0f)
                return Frames - 1;
            float t = elapsedSeconds / durationSeconds;
            if (t < 0f) t = 0f;
            if (t >= 1f) return Frames - 1;
            return start + (int)(t * count);
        }
    }

    /// <summary>Catálogo VFX detallado: 146 piezas v0.6.8
    /// + 168 del elenco expansión pisos 4-10 (91 VFX de
    /// ataque + 56 partículas + 21 fx, 371/371 tablero
    /// 8790) = 314, fail-closed por familia, mapeadas a
    /// LiveAttacks por id.</summary>
    public static class VfxCatalog
    {
        public static IReadOnlyList<VfxDef> All =>
            VfxCatalogData.All;

        private static readonly Dictionary<string, VfxDef>
            ByLiveId = BuildByLiveId();
        private static readonly Dictionary<string, VfxDef>
            ByResource = BuildByResource();

        private static Dictionary<string, VfxDef> BuildByLiveId()
        {
            var map = new Dictionary<string, VfxDef>();
            foreach (VfxDef def in VfxCatalogData.All)
            {
                if (def.LiveId == null) continue;
                // Variantes (saco lleno/vacío) comparten id:
                // gana la primera (base) para el golpe.
                if (!map.ContainsKey(def.LiveId))
                    map[def.LiveId] = def;
            }
            return map;
        }

        private static Dictionary<string, VfxDef>
            BuildByResource()
        {
            var map = new Dictionary<string, VfxDef>();
            foreach (VfxDef def in VfxCatalogData.All)
                map[def.Resource] = def;
            return map;
        }

        public static VfxDef ForLive(string liveId)
        {
            if (string.IsNullOrEmpty(liveId)) return null;
            return ByLiveId.TryGetValue(liveId, out VfxDef def)
                ? def : null;
        }

        public static VfxDef ForResource(string resource)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            return ByResource.TryGetValue(resource,
                out VfxDef def) ? def : null;
        }

        public static int MappedLiveCount => ByLiveId.Count;

        public static string[] ExpectedResources
        {
            get
            {
                var names = new string[VfxCatalogData.All.Length];
                for (int i = 0; i < names.Length; i++)
                    names[i] = VfxCatalogData.All[i].Resource;
                return names;
            }
        }

        public static string[] Families
        {
            get
            {
                var seen = new List<string>();
                foreach (VfxDef def in VfxCatalogData.All)
                    if (!seen.Contains(def.Family))
                        seen.Add(def.Family);
                return seen.ToArray();
            }
        }

        /// <summary>Prefijos del elenco estático pisos 4-10:
        /// vacío desde la integración 371/371 (las 21
        /// criaturas ya tienen VFX propio mapeado).</summary>
        public static readonly string[] StaticCastPrefixes =
            new string[0];

        public static bool IsStaticCastId(string liveId)
        {
            if (string.IsNullOrEmpty(liveId)) return false;
            foreach (string prefix in StaticCastPrefixes)
                if (liveId.StartsWith(prefix,
                        StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
