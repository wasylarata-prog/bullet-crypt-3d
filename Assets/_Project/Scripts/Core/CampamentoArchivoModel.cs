using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Rectángulo en píxeles de diseño del campamento
    /// Archivo v2, origen arriba-izquierda del lienzo visible
    /// (1920×840 en el Tecno; más ancho/alto en otros aspectos,
    /// nunca menos: la escala encaja el diseño y sobra lienzo).</summary>
    public struct CampRect
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;

        public CampRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Right => X + Width;
        public float Bottom => Y + Height;
        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;

        public bool Overlaps(CampRect other) =>
            X < other.Right - 0.01f && Right > other.X + 0.01f &&
            Y < other.Bottom - 0.01f && Bottom > other.Y + 0.01f;
    }

    /// <summary>Qué hace la placa de acto del campamento:
    /// abre el selector de capítulos Archivo y ahí se baja.
    /// Regla de Alvaro (2026-12-16): SIN botón BAJAR en la
    /// pantalla principal del campamento.</summary>
    public enum CampActPlateAction
    {
        OpenChapterSelector,
    }

    /// <summary>
    /// Campamento Archivo v2 (aprobado 6/6 Like tablero 8810):
    /// geometría pura en espacio de diseño 1920×840 (proporción
    /// real Tecno, prueba recompuesta y mirada) con paneles
    /// anclados a bordes y fondo cover-crop centrado en
    /// rata+hoguera, sin estirar ni barras negras. El mock
    /// 1920×1080 es solo referencia de layout. Datos vivos:
    /// puestos según almas liberadas, acto/capítulo/reliquias
    /// del perfil; textos por Unity ES/EN, nada quemado salvo
    /// el logo.
    /// </summary>
    public static class CampamentoArchivoModel
    {
        public const float DesignWidth = 1920f;
        public const float DesignHeight = 840f;

        // Fondo 2048×1152: el recorte cover del Tecno conserva
        // luna parcial, ciudad, rata y hoguera (crop y 90..930
        // del fondo escalado a 1920×1080 en la prueba mirada).
        public const float BackgroundAspect = 2048f / 1152f;
        public const float BackgroundFocalY = 510f / 1080f;

        public const CampActPlateAction ActPlateAction =
            CampActPlateAction.OpenChapterSelector;

        /// <summary>Escala diseño→lienzo: encaja 1920×840 entero
        /// y el lienzo visible en unidades de diseño crece en el
        /// eje que sobre (anclajes a bordes, fondo cover).</summary>
        public static void VisibleSize(float canvasWidth,
            float canvasHeight, out float scale,
            out float visibleWidth, out float visibleHeight)
        {
            scale = Math.Min(canvasWidth / DesignWidth,
                canvasHeight / DesignHeight);
            if (scale <= 0f)
                scale = 1f;
            visibleWidth = canvasWidth / scale;
            visibleHeight = canvasHeight / scale;
        }

        /// <summary>Tamaño del fondo en cover-crop: cubre todo el
        /// lienzo visible sin estirar (misma proporción 16:9) y
        /// su centro Y queda desplazado para que el foco
        /// rata+hoguera caiga donde la prueba 1920×840 mirada.</summary>
        public static CampRect BackgroundRect(float visibleWidth,
            float visibleHeight)
        {
            float width = Math.Max(visibleWidth,
                visibleHeight * BackgroundAspect);
            float height = width / BackgroundAspect;
            float y = visibleHeight * 0.5f -
                      BackgroundFocalY * height;
            // Nunca dejar hueco arriba/abajo si el foco empujara
            // el fondo fuera del lienzo en aspectos extremos.
            y = Math.Min(0f, Math.Max(visibleHeight - height, y));
            return new CampRect((visibleWidth - width) * 0.5f, y,
                width, height);
        }

        // ---------- Columna izquierda: logo + puestos ----------

        public static CampRect LogoRect() =>
            new CampRect(36f, 8f, 300f, 150f);

        public const float PostsX = 24f;
        public const float PostsWidth = 330f;
        public const float PostsTop = 210f;

        /// <summary>Puestos comprimidos: 6 filas de 68 con paso
        /// 74 (prueba Tecno); con Tollan vigilante (7) se
        /// comprimen a 60/paso 64 sin invadir la fila inferior.</summary>
        public static CampRect PostRect(int index, int count)
        {
            float height = count > 6 ? 60f : 68f;
            float step = count > 6 ? 64f : 74f;
            float top = count > 6 ? 202f : PostsTop;
            return new CampRect(PostsX, top + index * step,
                PostsWidth, height);
        }

        /// <summary>Puestos visibles: los 6 oficios siempre;
        /// Tollan solo cuando su alma volvió (campana rota).</summary>
        public static CampPost[] VisiblePosts(ProfileData profile)
        {
            var visible = new List<CampPost>();
            foreach (CampPost post in CampPosts.For(profile))
                if (post.Id != "tollan" || post.SoulReturned)
                    visible.Add(post);
            return visible.ToArray();
        }

        /// <summary>Icono pintado 512 alpha de cada puesto.</summary>
        public static string PostIcon(string postId)
        {
            switch (postId)
            {
                case "mara": return "iconos/puesto-mara-forja";
                case "vera": return "iconos/puesto-vera-balanza";
                case "sabela": return "iconos/puesto-sabela-libro";
                case "odilia": return "iconos/puesto-odilia-flor";
                case "bruno": return "iconos/puesto-bruno-pala";
                case "ivo": return "iconos/puesto-ivo-campanillas";
                default: return "iconos/puesto-vacio-silueta";
            }
        }

        /// <summary>Nombre corto del puesto (solo si el alma
        /// volvió; si no, «Puesto vacío.» por clave).</summary>
        public static string PostShortName(string postId)
        {
            switch (postId)
            {
                case "mara": return "MARA";
                case "vera": return "VERA";
                case "sabela": return "SABELA";
                case "odilia": return "ODILIA";
                case "bruno": return "BRUNO";
                case "ivo": return "IVO";
                case "tollan": return "TOLLAN";
                default: return string.Empty;
            }
        }

        /// <summary>Oficio del puesto en una línea (clave ES/EN).</summary>
        public static string PostSubtitleKey(string postId) =>
            "ui.camp.post." + postId + ".sub";

        // ---------- Derecha: guardado, ajustes, panel acto ----------

        public static CampRect BankedRect(float visibleWidth) =>
            new CampRect(visibleWidth - 420f, 16f, 300f, 50f);

        public static CampRect SettingsRect(float visibleWidth) =>
            new CampRect(visibleWidth - 102f, 16f, 58f, 50f);

        /// <summary>Panel derecho de acto/capítulo anclado a la
        /// derecha: 462×644 en x1428 y80 en el diseño Tecno.</summary>
        public static CampRect ActPanelRect(float visibleWidth) =>
            new CampRect(visibleWidth - 492f, 80f, 462f, 644f);

        /// <summary>Placa de acto dentro del panel: abre el
        /// selector de capítulos (ahí está BAJAR).</summary>
        public static CampRect ActPlateRect(float visibleWidth)
        {
            CampRect panel = ActPanelRect(visibleWidth);
            return new CampRect(panel.X + 32f, panel.Y + 526f,
                398f, 96f);
        }

        // ---------- Fila inferior ----------

        public const float BottomRowHeight = 92f;

        /// <summary>Fila inferior anclada abajo: cuerpo elegido
        /// (330) + contratos/tienda/personaje repartiendo el
        /// ancho visible (498 cada una en 1920).</summary>
        public static CampRect[] BottomRowRects(
            float visibleWidth, float visibleHeight)
        {
            float y = visibleHeight - 104f;
            float cardWidth =
                (visibleWidth - 48f - 330f - 48f) / 3f;
            var rects = new CampRect[4];
            rects[0] = new CampRect(24f, y, 330f,
                BottomRowHeight);
            float x = 370f;
            for (int i = 1; i < 4; i++)
            {
                rects[i] = new CampRect(x, y, cardWidth,
                    BottomRowHeight);
                x += cardWidth + 16f;
            }
            return rects;
        }
    }
}
