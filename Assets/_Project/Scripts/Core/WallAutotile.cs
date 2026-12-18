using System;

namespace BulletCrypt.Core
{
    /// <summary>Pieza de autotile de pared según los muros que
    /// salen de un nodo (v0.6.1, «arreglarlas todas»): borde
    /// recto, esquina, remate junto a apertura, T y cruce.
    /// La esquina interior/exterior la decide el dueño del nodo
    /// en el builder (sala/centro/alcoba); la forma es la
    /// misma pieza transformada.</summary>
    public enum WallPieceKind
    {
        Isolated,
        EndCap,
        Straight,
        Corner,
        Tee,
        Cross,
    }

    /// <summary>
    /// Clasificador puro de autotile por bitmask de vecinos:
    /// bits N=1, E=2, S=4, W=8 según haya muro saliendo del
    /// nodo en esa dirección. Devuelve la pieza y los cuartos
    /// de vuelta en sentido horario desde la orientación
    /// canónica de cada pieza:
    /// remate canónico E (muro hacia el este, apertura al
    /// oeste), recto canónico E+W, esquina canónica E+S
    /// (rincón NO), T canónica E+S+W (sin brazo norte).
    /// Girar la máscara canónica esos cuartos reproduce la
    /// máscara de entrada (probado en los 16 casos).
    /// Sin arte nuevo: el builder transforma (giro/espejo) el
    /// tile de esquina/muro aprobado de cada familia; las
    /// piezas dedicadas T/cruce/remate por familia quedan
    /// pedidas a Arte/Producción 2D en el README v0.6.1.
    /// </summary>
    public static class WallAutotile
    {
        public const int North = 1;
        public const int East = 2;
        public const int South = 4;
        public const int West = 8;

        public static WallPieceKind Classify(int mask,
            out int quarterTurnsClockwise)
        {
            mask &= 0xF;
            int count = 0;
            for (int i = 0; i < 4; i++)
                if ((mask & (1 << i)) != 0)
                    count++;
            switch (count)
            {
                case 0:
                    quarterTurnsClockwise = 0;
                    return WallPieceKind.Isolated;
                case 1:
                    quarterTurnsClockwise =
                        TurnsFromTo(East, mask);
                    return WallPieceKind.EndCap;
                case 2:
                    if (mask == (East | West) ||
                        mask == (North | South))
                    {
                        quarterTurnsClockwise =
                            mask == (East | West) ? 0 : 1;
                        return WallPieceKind.Straight;
                    }
                    quarterTurnsClockwise =
                        TurnsFromTo(East | South, mask);
                    return WallPieceKind.Corner;
                case 3:
                    quarterTurnsClockwise =
                        TurnsFromTo(East | South | West, mask);
                    return WallPieceKind.Tee;
                default:
                    quarterTurnsClockwise = 0;
                    return WallPieceKind.Cross;
            }
        }

        /// <summary>Gira una máscara cuartos de vuelta en
        /// sentido horario (N→E→S→W).</summary>
        public static int RotateMask(int mask, int quarterTurns)
        {
            int turns = ((quarterTurns % 4) + 4) % 4;
            int result = mask & 0xF;
            for (int i = 0; i < turns; i++)
                result = ((result << 1) & 0xF) |
                         ((result >> 3) & 1);
            return result;
        }

        private static int TurnsFromTo(int canonical, int mask)
        {
            for (int turns = 0; turns < 4; turns++)
                if (RotateMask(canonical, turns) == mask)
                    return turns;
            throw new ArgumentException(
                "Máscara sin orientación canónica: " + mask);
        }
    }
}
