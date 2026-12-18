using UnityEngine;

namespace BulletCrypt.Presentation
{
    /// <summary>
    /// Tokens bronce/ceniza (dirección A aprobada): carbón, ceniza,
    /// bronce, bronce claro, hueso y brasa solo para lo importante.
    /// Guardado vs en riesgo se distingue por icono (candado vs
    /// bolsa) y color de placa, nunca solo por texto.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Carbon =
            new Color(0.078f, 0.063f, 0.047f, 0.92f);   // #14100C
        public static readonly Color Ash =
            new Color(0.165f, 0.129f, 0.094f, 0.96f);   // #2A2118
        public static readonly Color Bronze =
            new Color(0.604f, 0.443f, 0.220f, 1f);      // #9A7138
        public static readonly Color BronzeLight =
            new Color(0.847f, 0.725f, 0.475f, 1f);      // #D8B978
        public static readonly Color Bone =
            new Color(0.945f, 0.894f, 0.784f, 1f);      // #F1E4C8
        public static readonly Color Ember =
            new Color(1f, 0.702f, 0.278f, 1f);          // #FFB347
        public static readonly Color Muted =
            new Color(0.78f, 0.72f, 0.62f, 1f);
        public static readonly Color Danger =
            new Color(0.92f, 0.30f, 0.22f, 1f);
        public static readonly Color BankedPlate =
            new Color(0.20f, 0.16f, 0.09f, 0.97f);
        public static readonly Color RiskPlate =
            new Color(0.28f, 0.14f, 0.07f, 0.97f);

        public const string BankedIcon = "icon_ui_res_coin_banked";
        public const string RiskIcon = "icon_ui_res_coin_risk";
        public const string LostIcon = "icon_ui_res_coin_lost";

        /// <summary>Color con la opacidad de HUD aplicada sin
        /// tocar el alfa de diseño de paneles de menú.</summary>
        public static Color WithHudOpacity(Color color,
            float hudOpacity)
        {
            color.a *= Mathf.Clamp(hudOpacity, 0.4f, 1f);
            return color;
        }
    }
}
