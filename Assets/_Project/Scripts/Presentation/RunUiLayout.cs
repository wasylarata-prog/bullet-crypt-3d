using System;

namespace BulletCrypt.Presentation
{
    /// <summary>
    /// Rectángulo de UI en unidades de lienzo, con el origen en el
    /// centro del lienzo (como anchoredPosition con ancla central).
    /// Solo geometría: lo usan el layout puro y sus tests.
    /// </summary>
    public struct UiRect
    {
        public float CenterX;
        public float CenterY;
        public float Width;
        public float Height;

        public UiRect(float centerX, float centerY, float width, float height)
        {
            CenterX = centerX;
            CenterY = centerY;
            Width = width;
            Height = height;
        }

        public float Left => CenterX - Width * 0.5f;
        public float Right => CenterX + Width * 0.5f;
        public float Bottom => CenterY - Height * 0.5f;
        public float Top => CenterY + Height * 0.5f;

        /// <summary>True si el rectángulo cabe entero en el lienzo con margen.</summary>
        public bool IsWithin(float canvasWidth, float canvasHeight, float margin)
        {
            return Left >= -canvasWidth * 0.5f + margin - 0.01f &&
                   Right <= canvasWidth * 0.5f - margin + 0.01f &&
                   Bottom >= -canvasHeight * 0.5f + margin - 0.01f &&
                   Top <= canvasHeight * 0.5f - margin + 0.01f;
        }

        /// <summary>True si dos rectángulos se solapan con área (tocarse no cuenta).</summary>
        public bool Overlaps(UiRect other)
        {
            return Left < other.Right - 0.01f && Right > other.Left + 0.01f &&
                   Bottom < other.Top - 0.01f && Top > other.Bottom + 0.01f;
        }
    }

    /// <summary>
    /// Geometría responsive pura de las pantallas del bucle y del HUD
    /// (corrección M1 de la tarea 6), sin UnityEngine para poder
    /// probarla en EditMode con varios aspectos.
    ///
    /// El lienzo usa CanvasScaler ScaleWithScreenSize con referencia
    /// 1920×1080 y match 0.5 en ambos canvas (HUD y pantallas): el
    /// tamaño útil no es 1920×1080 salvo en 16:9. En el Tecno Spark
    /// 10 Pro (2460×1080, aspecto 2,28) el lienzo útil es ~2173×954,
    /// así que los offsets desde el centro pensados para 1080 de alto
    /// sacaban el footer y recortaban el título; en 4:3 el lienzo es
    /// ~1663×1247 y tres tarjetas de 540 no cabían a lo ancho.
    ///
    /// Reglas que aplica este layout:
    /// - Cabecera anclada al borde superior y footer al inferior
    ///   (offsets desde el borde, no desde el centro).
    /// - El contenido de cada pantalla es una pila vertical entre la
    ///   cabecera y el footer; si no cabe a su altura preferida se
    ///   escala entera (nunca se recorta) y si sobra sitio se centra.
    /// - El ancho de tarjeta es responsive al ancho útil del lienzo
    ///   con un máximo: en 4:3 encogen, en panorámico no crecen.
    /// - En el HUD, la línea de info va en su propia fila bajo las
    ///   barras superiores (en 4:3 se solapaba con vida/arma) y la
    ///   barra del jefe se estrecha para no tocar los botones
    ///   táctiles de la derecha ni la zona del joystick a la izquierda.
    /// </summary>
    public static class RunUiLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float MatchWidthOrHeight = 0.5f;

        /// <summary>Margen lateral mínimo de cualquier elemento al borde.</summary>
        public const float SideMargin = 32f;
        public const float CardGap = 44f;

        // Cabecera de pantalla, anclada arriba: título + recursos +
        // última recompensa (esta última reserva su fila aunque esté
        // vacía, para que el contenido no salte al aparecer).
        public const float HeaderTopOffset = 18f;
        public const float HeaderTitleHeight = 86f;
        public const float HeaderLineHeight = 52f;
        public static float HeaderBottom =>
            HeaderTopOffset + HeaderTitleHeight + HeaderLineHeight * 2f;

        // Footer anclado abajo.
        public const float FooterBottomOffset = 14f;
        public const float FooterHeight = 44f;
        public static float FooterZone => FooterBottomOffset + FooterHeight + 14f;

        // Alturas preferidas de los bloques de cada pantalla (a 1080
        // de lienzo). La pila las escala si el lienzo es más bajo
        // (panorámico) en vez de recortarlas.
        public const float StackGap = 16f;
        public const float MapTrailHeight = 160f;
        public const float MapCardHeight = 400f;
        public const float MapCardPreferredWidth = 560f;
        public const float UpgradeSubtitleHeight = 46f;
        public const float UpgradeCardHeight = 470f;
        public const float ShopCardHeight = 400f;
        public const float CardPreferredWidth = 540f;
        public const float ExitButtonHeight = 115f;
        public const float ExitButtonPreferredWidth = 620f;
        public const float ChestShapeHeight = 170f;
        public const float ChestBodyHeight = 110f;
        public const float PrimaryButtonHeight = 125f;
        public const float CampTitleHeight = 150f;
        public const float CampSubtitleHeight = 112f;
        // Panel de estadísticas del campamento (corrección H4
        // fase 3): 5 líneas a 36px (guardado/récord/partidas +
        // un contrato por línea) necesitan ~216 de texto; con
        // 200 el texto desbordaba el panel con 2 contratos
        // largos. Ancho preferido 920 (texto útil 764 tras el
        // icono) para que la línea más larga quepa sin envolver.
        public const float CampPanelHeight = 252f;
        public const float CampPanelPreferredWidth = 920f;
        public const float CampButtonHeight = 140f;
        // Fila de selección de cuerpo (fase 5): dos tarjetas
        // rata/Mara con especialidad y estado.
        public const float CampBodyHeight = 124f;
        public const float CampWarningHeight = 48f;
        public const float SummaryTitleHeight = 120f;
        public const float SummaryPanelHeight = 540f;
        public const float SummaryButtonHeight = 125f;

        // Tienda del campamento (fase 2): rejilla de 2 columnas
        // con filas de artículo (nombre + efecto + precio/estado).
        public const float CampShopRowHeight = 118f;
        public const float CampShopRowGap = 14f;
        public const float CampShopCardPreferredWidth = 820f;

        /// <summary>Lo que la pila reserva arriba en pantallas con cabecera.</summary>
        public static float HeaderStackTop => HeaderBottom + 12f;

        /// <summary>
        /// Tamaño útil del lienzo para una pantalla dada, con la misma
        /// fórmula del CanvasScaler (match 0.5 = media geométrica de
        /// las escalas de ancho y alto).
        /// </summary>
        public static void CanvasSize(float screenWidth, float screenHeight,
            out float canvasWidth, out float canvasHeight)
        {
            float widthScale = screenWidth / ReferenceWidth;
            float heightScale = screenHeight / ReferenceHeight;
            double scale = Math.Pow(widthScale, 1f - MatchWidthOrHeight) *
                           Math.Pow(heightScale, MatchWidthOrHeight);
            canvasWidth = (float)(screenWidth / scale);
            canvasHeight = (float)(screenHeight / scale);
        }

        /// <summary>Lienzo útil para un aspecto ancho/alto (alto de pantalla 1080).</summary>
        public static void CanvasSizeForAspect(float aspect,
            out float canvasWidth, out float canvasHeight)
        {
            CanvasSize(ReferenceHeight * aspect, ReferenceHeight,
                out canvasWidth, out canvasHeight);
        }

        /// <summary>Ancho preferido recortado al ancho útil con márgenes.</summary>
        public static float FitWidth(float canvasWidth, float preferredWidth)
        {
            float usable = Math.Max(200f, canvasWidth - SideMargin * 2f);
            return Math.Min(preferredWidth, usable);
        }

        /// <summary>
        /// Ancho de cada tarjeta de una fila de <paramref name="count"/>:
        /// el preferido como máximo, encogido para que la fila entera
        /// quepa con márgenes laterales y huecos entre tarjetas.
        /// </summary>
        public static float CardWidth(float canvasWidth, int count,
            float preferredWidth)
        {
            if (count <= 1)
                return FitWidth(canvasWidth, preferredWidth);
            float usable = canvasWidth - SideMargin * 2f -
                           CardGap * (count - 1);
            return Math.Max(200f, Math.Min(preferredWidth, usable / count));
        }

        /// <summary>Rectángulos de una fila de tarjetas centrada.</summary>
        public static UiRect[] CardRow(float canvasWidth, int count,
            float preferredWidth, float height, float centerY)
        {
            float width = CardWidth(canvasWidth, count, preferredWidth);
            var rects = new UiRect[Math.Max(0, count)];
            for (int i = 0; i < rects.Length; i++)
            {
                float x = (i - (count - 1) * 0.5f) * (width + CardGap);
                rects[i] = new UiRect(x, centerY, width, height);
            }
            return rects;
        }

        /// <summary>
        /// Rejilla centrada de artículos (tienda del campamento):
        /// filas de <paramref name="columns"/> tarjetas bajo
        /// <paramref name="topY"/>, encogiendo el ancho de tarjeta
        /// para caber con márgenes en cualquier aspecto.
        /// </summary>
        public static UiRect[] GridRects(float canvasWidth, int count,
            int columns, float preferredWidth, float rowHeight,
            float rowGap, float topY)
        {
            if (columns < 1)
                columns = 1;
            float width = CardWidth(canvasWidth, columns, preferredWidth);
            var rects = new UiRect[Math.Max(0, count)];
            for (int i = 0; i < rects.Length; i++)
            {
                int row = i / columns;
                int col = i % columns;
                int inRow = Math.Min(columns, count - row * columns);
                float x = (col - (inRow - 1) * 0.5f) * (width + CardGap);
                float y = topY - row * (rowHeight + rowGap) -
                          rowHeight * 0.5f;
                rects[i] = new UiRect(x, y, width, rowHeight);
            }
            return rects;
        }

        /// <summary>
        /// Pila vertical de bloques entre lo reservado arriba
        /// (cabecera) y abajo (footer). Si la pila no cabe a su altura
        /// preferida se escala entera con <paramref name="scale"/>
        /// &lt; 1 (alturas y huecos); si sobra sitio queda centrada en
        /// la banda libre. Los anchos los decide el llamante (ya
        /// responsive) y no se escalan.
        /// </summary>
        public static UiRect[] Stack(float canvasHeight, float topReserved,
            float bottomReserved, float[] widths, float[] heights, float gap,
            out float scale)
        {
            int count = heights != null ? heights.Length : 0;
            var rects = new UiRect[count];
            scale = 1f;
            if (count == 0)
                return rects;

            float total = gap * (count - 1);
            for (int i = 0; i < count; i++)
                total += heights[i];
            float available = canvasHeight - topReserved - bottomReserved;
            if (total > available && total > 0f)
                scale = Math.Max(0.5f, available / total);

            float scaledTotal = total * scale;
            float cursorTop = canvasHeight * 0.5f - topReserved -
                              Math.Max(0f, available - scaledTotal) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float height = heights[i] * scale;
                float width = widths != null && i < widths.Length
                    ? widths[i] : 0f;
                rects[i] = new UiRect(0f, cursorTop - height * 0.5f,
                    width, height);
                cursorTop -= height + gap * scale;
            }
            return rects;
        }

        /// <summary>Rectángulo del título de cabecera (anclado arriba).</summary>
        public static UiRect HeaderTitleRect(float canvasWidth, float canvasHeight)
        {
            return new UiRect(0f,
                canvasHeight * 0.5f - HeaderTopOffset - HeaderTitleHeight * 0.5f,
                FitWidth(canvasWidth, 1500f), HeaderTitleHeight);
        }

        /// <summary>Rectángulo de recursos de cabecera, bajo el título.</summary>
        public static UiRect HeaderResourcesRect(float canvasWidth, float canvasHeight)
        {
            float top = HeaderTopOffset + HeaderTitleHeight;
            return new UiRect(0f,
                canvasHeight * 0.5f - top - HeaderLineHeight * 0.5f,
                FitWidth(canvasWidth, 1200f), HeaderLineHeight);
        }

        /// <summary>Rectángulo de última recompensa, bajo los recursos.</summary>
        public static UiRect HeaderRewardRect(float canvasWidth, float canvasHeight)
        {
            float top = HeaderTopOffset + HeaderTitleHeight + HeaderLineHeight;
            return new UiRect(0f,
                canvasHeight * 0.5f - top - HeaderLineHeight * 0.5f,
                FitWidth(canvasWidth, 1400f), HeaderLineHeight);
        }

        /// <summary>Rectángulo del footer (anclado abajo).</summary>
        public static UiRect FooterRect(float canvasWidth, float canvasHeight)
        {
            return new UiRect(0f,
                -canvasHeight * 0.5f + FooterBottomOffset + FooterHeight * 0.5f,
                FitWidth(canvasWidth, 1600f), FooterHeight);
        }

        /// <summary>
        /// Separación entre nodos del recorrido visitado en el mapa:
        /// la preferida, encogida si hay muchas salas para que el
        /// recorrido entero quepa a lo ancho.
        /// </summary>
        public static float TrailSpacing(float canvasWidth, int visitedCount)
        {
            const float preferred = 118f;
            if (visitedCount <= 1)
                return preferred;
            float usable = canvasWidth - SideMargin * 2f - 116f;
            return Math.Max(64f, Math.Min(preferred, usable / (visitedCount - 1)));
        }

        // ---------- HUD de combate ----------
        // Posiciones ancladas a esquinas/bordes; los rectángulos se
        // expresan en coordenadas de centro de lienzo para los tests.

        public const float HudBarLeft = 24f;
        public const float HudBarWidth = 520f;
        public const float HudCooldownWidth = 300f;
        public const float HudRightMargin = 24f;

        /// <summary>Barra de vida (arriba a la izquierda).</summary>
        public static UiRect HpBarRect(float canvasWidth, float canvasHeight)
        {
            return TopLeftRect(canvasWidth, canvasHeight,
                HudBarLeft, 18f, HudBarWidth, 46f);
        }

        /// <summary>Barra de energía, bajo la de vida.</summary>
        public static UiRect EnergyBarRect(float canvasWidth, float canvasHeight)
        {
            return TopLeftRect(canvasWidth, canvasHeight,
                HudBarLeft, 72f, HudBarWidth, 36f);
        }

        /// <summary>Barra de escudo, bajo la de energía.</summary>
        public static UiRect ShieldBarRect(float canvasWidth, float canvasHeight)
        {
            return TopLeftRect(canvasWidth, canvasHeight,
                HudBarLeft, 114f, HudBarWidth, 30f);
        }

        /// <summary>Texto de arma (arriba a la derecha, alineado a la derecha).</summary>
        public static UiRect WeaponTextRect(float canvasWidth, float canvasHeight)
        {
            return TopRightRect(canvasWidth, canvasHeight,
                HudRightMargin, 18f, FitWidth(canvasWidth, 480f), 42f);
        }

        /// <summary>Cooldown de esquiva (arriba a la derecha).</summary>
        public static UiRect DodgeCooldownRect(float canvasWidth, float canvasHeight)
        {
            return TopRightRect(canvasWidth, canvasHeight,
                HudRightMargin, 72f, HudCooldownWidth, 30f);
        }

        /// <summary>Cooldown de habilidad, bajo el de esquiva.</summary>
        public static UiRect AbilityCooldownRect(float canvasWidth, float canvasHeight)
        {
            return TopRightRect(canvasWidth, canvasHeight,
                HudRightMargin, 114f, HudCooldownWidth, 30f);
        }

        /// <summary>Botón táctil de pausa, bajo los cooldowns.</summary>
        public static UiRect PauseButtonRect(float canvasWidth, float canvasHeight)
        {
            return TopRightRect(canvasWidth, canvasHeight,
                HudRightMargin, 152f, 110f, 64f);
        }

        /// <summary>
        /// Línea de info de partida (sala/bolsa Rat Coin/nivel/enemigos) en su
        /// propia fila centrada bajo las barras superiores: en 4:3 la
        /// fila superior no tiene hueco entre vida y arma/cooldowns y
        /// el texto se solapaba con ambos.
        /// </summary>
        public const float HudInfoTopOffset = 226f;
        public const float HudInfoHeight = 46f;

        public static UiRect HudInfoRect(float canvasWidth, float canvasHeight)
        {
            return new UiRect(0f,
                canvasHeight * 0.5f - HudInfoTopOffset - HudInfoHeight * 0.5f,
                FitWidth(canvasWidth, 980f), HudInfoHeight);
        }

        /// <summary>
        /// Icono Rat Coin de la bolsa (fase 1 v0.4): a la izquierda
        /// de la fila de info, sobre el minimapa (que empieza a
        /// MinimapTop=188) sin pisarlo ni tocar el texto centrado
        /// en los aspectos soportados.
        /// </summary>
        public const float RatCoinIconSize = 48f;
        public const float RatCoinIconLeft = 24f;
        public const float RatCoinIconTop = 154f;

        public static UiRect RatCoinIconRect(
            float canvasWidth, float canvasHeight)
        {
            return TopLeftRect(canvasWidth, canvasHeight,
                RatCoinIconLeft, RatCoinIconTop,
                RatCoinIconSize, RatCoinIconSize);
        }

        /// <summary>
        /// Barra del jefe abajo en el centro. Su ancho se estrecha en
        /// lienzos estrechos para dejar libres a ambos lados las zonas
        /// de pulgar: botones táctiles a la derecha (el más a la
        /// izquierda, ESQUIVA, empieza a 502 del borde) y el joystick
        /// flotante a la izquierda (base de 240: con el pulgar a 410
        /// del borde no toca la barra).
        /// </summary>
        public const float BossBarPreferredWidth = 840f;
        public const float BossBarHeight = 42f;
        public const float BossBarBottomOffset = 119f;
        public const float BossBarSideReserve = 470f;

        public static float BossBarWidth(float canvasWidth)
        {
            float usable = canvasWidth - BossBarSideReserve * 2f;
            return Math.Max(420f, Math.Min(BossBarPreferredWidth, usable));
        }

        public static UiRect BossBarRect(float canvasWidth, float canvasHeight)
        {
            return new UiRect(0f,
                -canvasHeight * 0.5f + BossBarBottomOffset + BossBarHeight * 0.5f,
                BossBarWidth(canvasWidth), BossBarHeight);
        }

        // Botones táctiles anclados abajo a la derecha (centro y tamaño).
        public static UiRect FireButtonRect(float canvasWidth, float canvasHeight) =>
            BottomRightCircle(canvasWidth, canvasHeight, 180f, 170f, 176f);

        public static UiRect DodgeButtonRect(float canvasWidth, float canvasHeight) =>
            BottomRightCircle(canvasWidth, canvasHeight, 400f, 120f, 132f);

        public static UiRect AbilityButtonRect(float canvasWidth, float canvasHeight) =>
            BottomRightCircle(canvasWidth, canvasHeight, 335f, 315f, 132f);

        public static UiRect SwapButtonRect(float canvasWidth, float canvasHeight) =>
            BottomRightCircle(canvasWidth, canvasHeight, 135f, 385f, 118f);

        // ---------- HUD del Anillo (Task 5) ----------
        // Minimapa arriba a la izquierda bajo la fila de info
        // (190 desde arriba): no pisa barras, info ni la reserva
        // del joystick flotante (abajo a la izquierda, 560x460) en
        // el Tecno (lienzo ~2173x954: el minimapa acaba a 481 de
        // arriba, 473 del borde inferior) ni en 4:3/PC. Sus
        // imágenes no capturan raycast: el joystick sigue naciendo
        // debajo si el pulgar toca ahí.
        public const float MinimapWidth = 280f;
        public const float MinimapHeight = 185f; // Corona 3x3
        public const float MinimapLeft = 20f;
        public const float MinimapTop = 205f;

        public static UiRect MinimapRect(float canvasWidth, float canvasHeight)
        {
            return TopLeftRect(canvasWidth, canvasHeight,
                MinimapLeft, MinimapTop, MinimapWidth, MinimapHeight);
        }

        /// <summary>Zona que el joystick flotante necesita libre
        /// abajo a la izquierda (base de 240 + pulgar).</summary>
        public static UiRect JoystickReserveRect(
            float canvasWidth, float canvasHeight)
        {
            return new UiRect(
                -canvasWidth * 0.5f + 250f,
                -canvasHeight * 0.5f + 210f, 500f, 420f);
        }

        /// <summary>Botón USAR táctil con etiqueta de dos líneas,
        /// en el racimo derecho sin pisar a los demás botones ni
        /// al prompt PC centrado.</summary>
        public static UiRect UseButtonRect(float canvasWidth, float canvasHeight) =>
            BottomRightCircle(canvasWidth, canvasHeight, 565f, 330f, 150f);

        /// <summary>Prompt "[F] Usar: …" abajo en el centro, sobre
        /// la barra del jefe y lejos de los botones táctiles.</summary>
        public static UiRect InteractPromptRect(
            float canvasWidth, float canvasHeight)
        {
            float x = canvasWidth < 1700f ? -140f : 0f;
            return new UiRect(x,
                -canvasHeight * 0.5f + 215f + 32f, 520f, 64f);
        }

        public const float ObjectiveLineHeight = 84f;

        /// <summary>Píldora compacta de objetivo arriba en el
        /// centro, entre barras y arma (playtest v0.5: fuera el
        /// objetivo central permanente grande; esto es una línea
        /// y el detalle llega por banner temporal).</summary>
        public static UiRect ObjectiveLineRect(
            float canvasWidth, float canvasHeight)
        {
            float width = Math.Max(320f,
                Math.Min(1020f, canvasWidth - 1120f));
            return new UiRect(0f,
                canvasHeight * 0.5f - 18f -
                ObjectiveLineHeight * 0.5f,
                width, ObjectiveLineHeight);
        }

        /// <summary>Banner temporal (tañido/sello/cofre) en la
        /// fila de recursos, bajo barras y objetivo: nunca se
        /// solapa con píldora, minimapa ni icono de bolsa.</summary>
        public static UiRect NoticeBannerRect(
            float canvasWidth, float canvasHeight)
        {
            float width = Math.Min(900f, canvasWidth - 640f);
            return new UiRect(0f,
                canvasHeight * 0.5f - 280f - 30f,
                Math.Max(560f, width), 60f);
        }

        /// <summary>Última recompensa, temporal bajo el banner.</summary>
        public static UiRect RewardLineRect(
            float canvasWidth, float canvasHeight)
        {
            return new UiRect(0f,
                canvasHeight * 0.5f - 356f - 18f, 760f, 36f);
        }

        /// <summary>Espejo horizontal para modo zurdo.</summary>
        public static UiRect Mirror(UiRect rect) =>
            new UiRect(-rect.CenterX, rect.CenterY,
                rect.Width, rect.Height);

        public static UiRect FireButtonRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(FireButtonRect(w, h))
                       : FireButtonRect(w, h);
        public static UiRect DodgeButtonRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(DodgeButtonRect(w, h))
                       : DodgeButtonRect(w, h);
        public static UiRect AbilityButtonRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(AbilityButtonRect(w, h))
                       : AbilityButtonRect(w, h);
        public static UiRect SwapButtonRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(SwapButtonRect(w, h))
                       : SwapButtonRect(w, h);
        public static UiRect UseButtonRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(UseButtonRect(w, h))
                       : UseButtonRect(w, h);
        public static UiRect JoystickReserveRect(float w, float h,
            bool leftHanded) =>
            leftHanded ? Mirror(JoystickReserveRect(w, h))
                       : JoystickReserveRect(w, h);

        /// <summary>Barra inferior del campamento-menú: BAJAR es
        /// el botón mayor (último hueco, brasa llena).</summary>
        /// <summary>BAJAR: tercio derecho inferior, alto
        /// ≥72 dp (170 en referencia); zurdo espeja.</summary>
        public static UiRect CampDescendRect(float w, float h,
            bool leftHanded)
        {
            float width = w / 3f - 36f;
            float x = w * 0.5f - width * 0.5f - 24f;
            if (leftHanded)
                x = -x;
            return new UiRect(x, -h * 0.5f + 109f, width, 170f);
        }

        /// <summary>Puerta de la Bajada sobre BAJAR.</summary>
        public static UiRect CampDoorRect(float w, float h,
            bool leftHanded)
        {
            UiRect descend = CampDescendRect(w, h, leftHanded);
            return new UiRect(descend.CenterX,
                descend.CenterY + 85f + 150f,
                descend.Width, 280f);
        }

        /// <summary>Contrato/tienda/cuerpo: barra opcional en
        /// el lado contrario a BAJAR.</summary>
        public static UiRect[] CampSideBarRects(float w, float h,
            bool leftHanded)
        {
            float total = w * 2f / 3f - 72f;
            float width = total / 3f - 16f;
            float startX = leftHanded
                ? -w * 0.5f + w / 3f + 36f
                : -w * 0.5f + 24f;
            var rects = new UiRect[3];
            for (int i = 0; i < 3; i++)
                rects[i] = new UiRect(
                    startX + width * (i + 0.5f) + 16f * i,
                    -h * 0.5f + 89f, width, 130f);
            return rects;
        }

        /// <summary>Ajustes en esquina superior (≥48 dp);
        /// zurdo espeja la esquina (corrección Bloque 2:
        /// espejo entero, no solo BAJAR/puerta).</summary>
        public static UiRect CampSettingsCornerRect(float w,
            float h, bool leftHanded = false)
        {
            var rect = new UiRect(w * 0.5f - 70f,
                h * 0.5f - 58f, 110f, 96f);
            return leftHanded ? Mirror(rect) : rect;
        }

        /// <summary>Título BULLET CRYPT del campamento;
        /// zurdo lo espeja con el resto de la composición.</summary>
        public static UiRect CampTitleRect(float w, float h,
            bool leftHanded)
        {
            var rect = new UiRect(-w * 0.5f + 300f,
                h * 0.5f - 58f, 540f, 72f);
            return leftHanded ? Mirror(rect) : rect;
        }

        /// <summary>Placa de Rat Coin guardado (candado);
        /// zurdo espeja su esquina.</summary>
        public static UiRect CampBankedPlateRect(float w,
            float h, bool leftHanded)
        {
            var rect = new UiRect(w * 0.5f - 430f,
                h * 0.5f - 58f, 420f, 88f);
            return leftHanded ? Mirror(rect) : rect;
        }

        /// <summary>Puestos del campamento tocables (≥64 dp
        /// ≈152 u de referencia en Tecno/16:9; corrección
        /// Bloque 2): fila frente a la puerta, zurdo espeja
        /// el centro de la fila.</summary>
        public static UiRect[] CampPostRects(float w, float h,
            int count, bool leftHanded)
        {
            float postWidth = Math.Min(215f,
                w * 0.62f / Math.Max(1, count));
            float total = postWidth * count;
            float centerX = leftHanded ? w * 0.20f : -w * 0.20f;
            float y = h * 0.5f - 330f;
            var rects = new UiRect[count];
            for (int i = 0; i < count; i++)
                rects[i] = new UiRect(
                    centerX - total * 0.5f +
                        postWidth * (i + 0.5f),
                    y, postWidth - 14f, 230f);
            return rects;
        }

        // ---------- Pantalla de título (delta aprobada) ----------

        /// <summary>Logo dominante, tercio superior.</summary>
        public static UiRect TitleLogoRect(float w, float h) =>
            new UiRect(0f, h * 0.5f - 190f,
                Math.Min(1400f, w - 320f), 170f);

        /// <summary>CONTINUAR/JUGAR en brasa, centro inferior,
        /// ≥72 dp de alto (170 u, como BAJAR).</summary>
        public static UiRect TitleContinueRect(float w,
            float h) =>
            new UiRect(0f, -h * 0.5f + 240f,
                Math.Min(760f, w * 0.5f), 170f);

        /// <summary>Ajustes esquina superior izquierda ≥48 dp.</summary>
        public static UiRect TitleSettingsRect(float w,
            float h) =>
            new UiRect(-w * 0.5f + 95f, h * 0.5f - 75f,
                150f, 120f);

        /// <summary>Idioma esquina superior derecha ≥48 dp.</summary>
        public static UiRect TitleLanguageRect(float w,
            float h) =>
            new UiRect(w * 0.5f - 110f, h * 0.5f - 75f,
                190f, 120f);

        /// <summary>Accesibilidad abajo a la izquierda ≥48 dp.</summary>
        public static UiRect TitleAccessibilityRect(float w,
            float h) =>
            new UiRect(-w * 0.5f + 235f, -h * 0.5f + 80f,
                430f, 120f);

        /// <summary>Versión pequeña abajo a la derecha.</summary>
        public static UiRect TitleVersionRect(float w,
            float h) =>
            new UiRect(w * 0.5f - 130f, -h * 0.5f + 52f,
                220f, 56f);

        public static UiRect[] CampBottomBarRects(
            float canvasWidth, float canvasHeight)
        {
            float y = -canvasHeight * 0.5f + 92f;
            float[] widths = { 300f, 300f, 300f, 300f, 460f };
            float total = 0f;
            foreach (float width in widths) total += width;
            total += CardGap * (widths.Length - 1);
            float scale = Math.Min(1f,
                (canvasWidth - SideMargin * 2f) / total);
            var rects = new UiRect[widths.Length];
            float x = -total * scale * 0.5f;
            for (int i = 0; i < widths.Length; i++)
            {
                float width = widths[i] * scale;
                rects[i] = new UiRect(x + width * 0.5f, y,
                    width, 132f);
                x += width + CardGap * scale;
            }
            return rects;
        }

        private static UiRect TopLeftRect(float canvasWidth, float canvasHeight,
            float leftOffset, float topOffset, float width, float height)
        {
            return new UiRect(
                -canvasWidth * 0.5f + leftOffset + width * 0.5f,
                canvasHeight * 0.5f - topOffset - height * 0.5f,
                width, height);
        }

        private static UiRect TopRightRect(float canvasWidth, float canvasHeight,
            float rightOffset, float topOffset, float width, float height)
        {
            return new UiRect(
                canvasWidth * 0.5f - rightOffset - width * 0.5f,
                canvasHeight * 0.5f - topOffset - height * 0.5f,
                width, height);
        }

        private static UiRect BottomRightCircle(float canvasWidth,
            float canvasHeight, float centerFromRight, float centerFromBottom,
            float size)
        {
            return new UiRect(
                canvasWidth * 0.5f - centerFromRight,
                -canvasHeight * 0.5f + centerFromBottom,
                size, size);
        }
    }

    /// <summary>
    /// Periodo de gracia de entrada tras cada cambio de pantalla
    /// (corrección M2 de la tarea 6): durante 250 ms desde que una
    /// pantalla aparece se ignoran clics/toques en sus botones y las
    /// teclas del bucle (1/2/3, Enter, flechas), para que el segundo
    /// toque de un doble toque —pensado para la pantalla anterior— no
    /// entre en una sala, compre, elija mejora o arranque partida sin
    /// haber visto la pantalla nueva. Pasada la gracia, la primera
    /// interacción legítima entra normal. El reloj es el no escalado
    /// (la elección 1-de-3 congela el tiempo de juego).
    /// </summary>
    public static class RunUiInputGate
    {
        public const float GraceSeconds = 0.25f;

        /// <summary>True si ya pasó la gracia desde que se mostró la pantalla.</summary>
        public static bool Accepts(float shownAtSeconds, float nowSeconds)
        {
            return nowSeconds - shownAtSeconds >= GraceSeconds;
        }
    }
}
