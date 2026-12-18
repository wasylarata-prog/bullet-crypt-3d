using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Reglas puras de ajustes de UI v7 (Bloque 2): rangos, pasos de
    /// los controles de Ajustes, ancla de autoapuntado y siembra
    /// única de la sacudida desde el PlayerPrefs heredado. El perfil
    /// es la única verdad tras la siembra; quien llama guarda de
    /// inmediato (RunController.UpdateSettings).
    /// </summary>
    public static class UiSettings
    {
        /// <summary>Clave PlayerPrefs heredada de la sacudida.</summary>
        public const string LegacyShakePrefsKey =
            "bulletcrypt.shakeEnabled";

        // Volúmenes sin 0: el saneado v7 lee 0 como campo ausente
        // (default 100), así que el slider nunca ofrece 0.
        public const int VolumeMinPercent = 10;
        public const int VolumeMaxPercent = 100;

        /// <summary>Grados de autoapuntado por nivel: 0 = sin
        /// ayuda, 1 = los 5° actuales (ancla), 2 = fuerte.</summary>
        public static float AimAssistDegrees(int level)
        {
            switch (level)
            {
                case 0: return 0f;
                case 2: return 9f;
                default: return 5f;
            }
        }

        /// <summary>Siembra única: si existe la clave heredada,
        /// manda sobre el default (1 ⇒ 100, 0 ⇒ 0) y el llamante
        /// borra la clave; sin clave no toca el perfil. Devuelve
        /// true si sembró (hay que guardar y borrar la clave).</summary>
        public static bool SeedShakeFromLegacy(ProfileData profile,
            bool hasLegacyKey, int legacyValue)
        {
            if (profile == null || !hasLegacyKey)
                return false;
            profile.screenShakePercent = legacyValue != 0 ? 100 : 0;
            return true;
        }

        /// <summary>Siembra con orden seguro (corrección
        /// Bloque 2): primero se guarda el perfil sembrado y
        /// solo si persistió se borra la clave heredada. Si el
        /// guardado falla, la clave queda para reintentar en el
        /// próximo arranque y no se pierde el ajuste. Devuelve
        /// true si sembró y persistió (clave borrada).</summary>
        public static bool TrySeedShakeFromLegacy(
            ProfileData profile, bool hasLegacyKey,
            int legacyValue, Func<bool> saveProfile,
            Action deleteLegacyKey)
        {
            if (!SeedShakeFromLegacy(profile, hasLegacyKey,
                    legacyValue))
                return false;
            if (saveProfile == null || !saveProfile())
                return false;
            deleteLegacyKey?.Invoke();
            return true;
        }

        /// <summary>Paso de un ajuste porcentual con clamp al rango
        /// del campo; nunca sale del rango aunque el perfil traiga
        /// un valor corrupto.</summary>
        public static int StepPercent(int current, int step,
            int min, int max)
        {
            int value = current + step;
            if (value < min) value = min;
            if (value > max) value = max;
            return value;
        }

        public static int StepVolume(int current, int step) =>
            StepPercent(current, step, VolumeMinPercent,
                VolumeMaxPercent);

        public static int StepButtonScale(int current, int step) =>
            StepPercent(current, step, 80, 150);

        public static int StepHudOpacity(int current, int step) =>
            StepPercent(current, step, 40, 100);

        public static int StepTextScale(int current, int step) =>
            StepPercent(current, step, 100, 150);

        public static int StepShake(int current, int step) =>
            StepPercent(current, step, 0, 100);

        public static int StepAimAssist(int current, int step) =>
            StepPercent(current, step, 0, 2);

        /// <summary>Escala de fuente efectiva (texto grande).</summary>
        public static float TextScale(ProfileData profile) =>
            profile != null
                ? Math.Max(100, Math.Min(150,
                    profile.textScalePercent)) / 100f
                : 1f;

        /// <summary>Opacidad efectiva de botones/HUD (0.4..1).</summary>
        public static float HudOpacity(ProfileData profile) =>
            profile != null
                ? Math.Max(40, Math.Min(100,
                    profile.hudOpacityPercent)) / 100f
                : 1f;

        /// <summary>Escala efectiva de botones táctiles.</summary>
        public static float ButtonScale(ProfileData profile) =>
            profile != null
                ? Math.Max(80, Math.Min(150,
                    profile.buttonScalePercent)) / 100f
                : 1f;
    }

    /// <summary>
    /// Tutorial de 30 s jugando + intro de 3 viñetas (Bloque 2):
    /// solo perfiles nuevos; el veterano (runsPlayed &gt; 0) no
    /// repite ninguna. Repetible desde Ajustes con bandera de
    /// sesión (no resucita el tutorial para siempre).
    /// </summary>
    public static class TutorialFlow
    {
        public const float DurationSeconds = 30f;

        public static bool ShouldShowIntro(ProfileData profile) =>
            profile != null && !profile.introSeen &&
            profile.runsPlayed <= 0;

        public static bool ShouldShowTutorial(ProfileData profile,
            bool replayRequested) =>
            replayRequested ||
            (profile != null && !profile.tutorialSeen &&
             profile.runsPlayed <= 0);

        /// <summary>Clave del prompt según el segundo del tutorial
        /// (spec UI §4): mover, disparar, esquiva, recoger/elegir,
        /// objetivo. Fuera de rango: vacío (terminó).</summary>
        public static string PromptKeyAt(float seconds)
        {
            if (seconds < 0f || seconds >= DurationSeconds)
                return string.Empty;
            if (seconds < 5f) return "ui.tutorial.follow_light";
            if (seconds < 12f) return "ui.tutorial.shoot";
            if (seconds < 18f) return "ui.tutorial.dodge";
            if (seconds < 25f) return "ui.tutorial.collect";
            return "ui.tutorial.objective";
        }

        public static bool IsFinished(float seconds) =>
            seconds >= DurationSeconds;
    }

    /// <summary>Un puesto del campamento-menú: oficio con icono,
    /// nombre solo si el alma volvió (Bloque 3 libera el resto);
    /// la tienda está activa desde el inicio aunque Vera no haya
    /// vuelto (spec de integración §3.2).</summary>
    /// <summary>Servicio que abre tocar un puesto del
    /// campamento (puestos tocables ≥64 dp, corrección
    /// Bloque 2): Vera tienda, Ivo contratos, Mara cuerpo.</summary>
    public enum CampPostService
    {
        None,
        Shop,
        Contracts,
        Body,
        Heal,
        /// <summary>Sabela: secretos/lore (marca el secreto
        /// del piso en el minimapa y lista el lore).</summary>
        Secrets,
        /// <summary>Bruno: memorial de nombres y atajos.</summary>
        Memorial,
    }

    public struct CampPost
    {
        public string Id;
        public string IconName;
        public string NameKey;
        public bool SoulReturned;
        public bool ServiceActive;
        public CampPostService Service;
    }

    public static class CampPosts
    {
        /// <summary>Puestos en orden de pantalla (Bloque 3):
        /// cada alma liberada vuelve a su puesto y activa su
        /// servicio — Mara cuerpo/forja, Sabela secretos/lore,
        /// Odilia curación, Bruno memorial/atajo, Ivo
        /// contratos solo liberado, Vera tienda
        /// (sin nombre hasta el final) y Tollan vigilante
        /// tras romper la campana.</summary>
        public static CampPost[] For(ProfileData profile)
        {
            bool Returned(string id) =>
                profile != null &&
                profile.soulsFreedIds != null &&
                System.Array.IndexOf(
                    profile.soulsFreedIds, id) >= 0;
            bool mara = profile != null && profile.maraFreed;
            bool vera = Returned("vera");
            bool sabela = Returned("sabela");
            bool odilia = Returned("odilia");
            bool bruno = Returned("bruno");
            bool ivo = Returned("ivo");
            bool tollan = profile != null &&
                          profile.bellBroken;
            return new[]
            {
                Post("mara", "icon_ui_post_mara", "ui.post.mara",
                    mara, mara, CampPostService.Body),
                Post("vera", "icon_ui_post_vera", "ui.post.vera",
                    vera, true, CampPostService.Shop),
                Post("sabela", "icon_ui_post_sabela",
                    "ui.post.sabela", sabela, sabela,
                    sabela ? CampPostService.Secrets
                           : CampPostService.None),
                Post("odilia", "icon_ui_post_odilia",
                    "ui.post.odilia", odilia, odilia,
                    odilia ? CampPostService.Heal
                           : CampPostService.None),
                Post("bruno", "icon_ui_post_bruno",
                    "ui.post.bruno", bruno, bruno,
                    bruno ? CampPostService.Memorial
                          : CampPostService.None),
                // Ivo da contratos solo liberado: antes es
                // silueta sin servicio (el tablón lateral del
                // campamento sigue dando acceso al sistema).
                Post("ivo", "icon_ui_post_ivo", "ui.post.ivo",
                    ivo, ivo,
                    ivo ? CampPostService.Contracts
                        : CampPostService.None),
                Post("tollan", "icon_ui_post_tollan",
                    "ui.post.tollan", tollan, tollan,
                    CampPostService.None),
            };
        }

        private static CampPost Post(string id, string icon,
            string nameKey, bool returned, bool active,
            CampPostService service) =>
            new CampPost
            {
                Id = id,
                IconName = icon,
                NameKey = nameKey,
                SoulReturned = returned,
                ServiceActive = active,
                Service = service,
            };

        /// <summary>Toques de abrir a pelear desde el campamento
        /// Archivo v2: placa de acto + BAJAR en el selector = 2
        /// (sin BAJAR en la principal, regla de Alvaro); el
        /// contrato es opcional y nunca bloquea.</summary>
        public const int TapsToFight = 2;
    }

    /// <summary>
    /// Pantalla de título aprobada (delta 2026-12-14: A rata
    /// ante la puerta + C Rat Coin/Última Bala como splash):
    /// splash breve saltable y título antes del campamento
    /// Archivo v2 (Continuar + placa de acto + BAJAR en el
    /// selector = peleando en 3 toques; sin BAJAR en la
    /// principal). Reglas puras para tests.
    /// </summary>
    public static class TitleFlow
    {
        /// <summary>Splash C: ≤1,2 s y saltable tocando.</summary>
        public const float SplashSeconds = 1.2f;

        /// <summary>Primera vez: JUGAR → intro + tutorial. Con
        /// partidas jugadas: CONTINUAR → campamento.</summary>
        public static bool IsFirstTime(ProfileData profile) =>
            profile == null || profile.runsPlayed <= 0;

        /// <summary>Toques de abrir a pelear con título:
        /// CONTINUAR/JUGAR + placa de acto + BAJAR en el
        /// selector.</summary>
        public const int TapsToFight = 3;

        /// <summary>Vespera despierta %: misma cuenta que el
        /// campamento (almas vueltas a los puestos), 0..100.</summary>
        public static int VesperaPercent(ProfileData profile)
        {
            // Derivado de soulsFreedIds (Bloque 3), nunca del
            // contador legado farmeable.
            return StoryState.VesperaPercent(profile);
        }

        /// <summary>Sellos rotos persistentes (cadenas v7);
        /// campana rota implica los tres.</summary>
        public static int SealsBroken(ProfileData profile)
        {
            if (profile == null)
                return 0;
            if (profile.bellBroken)
                return 3;
            int seals = 0;
            if (profile.sealForjaStep >= 3) seals++;
            if (profile.sealArchivoStep >= 3) seals++;
            if (profile.sealJardinStep >= 3) seals++;
            return seals;
        }

        public static string SealGlyphs(int sealsBroken)
        {
            string glyphs = string.Empty;
            for (int i = 0; i < 3; i++)
                glyphs += i < sealsBroken ? "◆" : "◇";
            return glyphs;
        }
    }
}
