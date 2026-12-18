using System;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Rectángulo sólido de una sala. x,y es la esquina inferior izquierda en
    /// coordenadas de sala (16x9, origen abajo-izquierda); w,h es el tamaño.
    /// </summary>
    [Serializable]
    public sealed class ObstacleDef
    {
        public float x;
        public float y;
        public float w;
        public float h;

        public ObstacleDef()
        {
        }

        public ObstacleDef(float x, float y, float w, float h)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;
        }
    }
}
