namespace BulletCrypt.Core
{
    /// <summary>Transformación que el builder debe aplicar a
    /// una pieza de pared de La Bajada. Para todo el set
    /// aprobado es la identidad: cada pieza está dibujada en
    /// su orientación con luz NO propia y girarla/espejarla
    /// rompería esa luz (orden de Alvaro 2026-12-14).</summary>
    public readonly struct WallPieceTransform
    {
        public float RotationDegrees { get; }
        public bool FlipX { get; }
        public bool FlipY { get; }
        public bool IsIdentity =>
            RotationDegrees == 0f && !FlipX && !FlipY;

        public WallPieceTransform(float rotationDegrees,
            bool flipX, bool flipY)
        {
            RotationDegrees = rotationDegrees;
            FlipX = flipX;
            FlipY = flipY;
        }

        public static WallPieceTransform Identity =>
            new WallPieceTransform(0f, false, false);
    }

    /// <summary>
    /// Set completo de piezas de pared de La Bajada aprobado
    /// por Alvaro (2026-12-14, «Aprobadas las 78, pásalas a
    /// Juego»): 13 piezas por piso × 6 pisos, elección por
    /// máscara <see cref="WallAutotile"/> (N=1,E=2,S=4,W=8)
    /// según el manifiesto de Arte
    /// (bajada-pisos/esquinas/MANIFIESTO-INTEGRACION-JUEGO.md).
    /// Esquinas no=6, ne=12, se=9, so=3; remate E=2, -n=1,
    /// -s=4, -o=8; T E|S|W=14, -nes=7, -neo=11, -nso=13;
    /// cruce=15. Rectas 5/10 siguen con &lt;p&gt;-pared e
    /// aislado 0 no tiene pieza (el builder lo salta).
    /// Geometría: banda de 320 px centrada (96..416) + poste
    /// central en lienzo 512; nodo de 0,6×0,6 m.
    /// </summary>
    public static class BajadaWallPieces
    {
        /// <summary>Carpeta Resources/Art del set.</summary>
        public const string Folder = "Bajada";

        /// <summary>Lado del lienzo de cada pieza (px).</summary>
        public const int CanvasPixels = 512;

        /// <summary>Ancho de la banda opaca centrada (px).</summary>
        public const int BandPixels = 320;

        /// <summary>Margen transparente a cada lado (px).</summary>
        public const int BandMarginPixels =
            (CanvasPixels - BandPixels) / 2; // 96

        private static readonly string[] Prefixes =
        {
            "forja",       // Forja (piloto-forja)
            "catacumbas",  // Catacumbas
            "archivo",     // Archivo
            "jardin",      // JardinDeCeniza
            "taller",      // Taller
            "cripta",      // CriptaBaja (cripta-baja)
        };

        /// <summary>Sufijo por máscara 0..15 (null = sin
        /// pieza). Los nombres sin sufijo (remate/te) son la
        /// orientación canónica original del manifiesto.</summary>
        private static readonly string[] SuffixByMask =
        {
            null,          // 0 aislado
            "remate-n",    // 1 N
            "remate",      // 2 E
            "esquina-so",  // 3 N|E
            "remate-s",    // 4 S
            "pared",       // 5 N|S recta
            "esquina-no",  // 6 E|S
            "te-nes",      // 7 N|E|S
            "remate-o",    // 8 W
            "esquina-se",  // 9 N|W
            "pared",       // 10 E|W recta
            "te-neo",      // 11 N|E|W
            "esquina-ne",  // 12 S|W
            "te-nso",      // 13 N|S|W
            "te",          // 14 E|S|W
            "cruce",       // 15 N|E|S|W
        };

        /// <summary>Las 13 junciones por piso, en orden de
        /// manifiesto (sin la recta).</summary>
        public static readonly string[] JunctionSuffixes =
        {
            "esquina-no", "esquina-ne", "esquina-se",
            "esquina-so",
            "remate", "remate-n", "remate-s", "remate-o",
            "te", "te-nes", "te-neo", "te-nso",
            "cruce",
        };

        public static string PrefixFor(RingSector sector) =>
            (int)sector < Prefixes.Length
                ? Prefixes[(int)sector] : null;

        public static string PrefixFor(FloorStyle style) =>
            Prefixes[(int)style];

        /// <summary>True si la máscara es esquina, remate, T
        /// o cruce (pieza del set de 78).</summary>
        public static bool IsJunctionMask(int mask)
        {
            mask &= 0xF;
            return mask != 0 && mask != 5 && mask != 10;
        }

        public static string SuffixForMask(int mask) =>
            SuffixByMask[mask & 0xF];

        /// <summary>Nombre Resources/Art de la pieza exacta
        /// para sector+máscara, o null en aislado (0).</summary>
        public static string SpriteNameFor(RingSector sector,
            int mask)
        {
            string suffix = SuffixForMask(mask);
            string prefix = PrefixFor(sector);
            return suffix == null || prefix == null
                ? null
                : Folder + "/" + prefix + "-" + suffix;
        }

        public static string SpriteNameFor(FloorStyle style,
            int mask) =>
            SpriteNameFor((RingSector)(int)style, mask);

        /// <summary>Recta del piso (&lt;p&gt;-pared), tile
        /// completo 512 del que la banda 320 es el recorte
        /// central.</summary>
        public static string StraightSpriteName(
            RingSector sector)
        {
            string prefix = PrefixFor(sector);
            return prefix == null
                ? null : Folder + "/" + prefix + "-pared";
        }

        /// <summary>Nunca girar ni espejar: identidad para
        /// las 16 máscaras (la recta vertical la orienta el
        /// teselado de banda, no esta pieza).</summary>
        public static WallPieceTransform TransformFor(int mask) =>
            WallPieceTransform.Identity;
    }
}
