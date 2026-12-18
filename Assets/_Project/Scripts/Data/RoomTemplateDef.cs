using System;
using UnityEngine;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Plantilla de sala: obstáculos y puntos candidatos de spawn, en
    /// coordenadas de sala (16x9, origen abajo-izquierda).
    /// </summary>
    [Serializable]
    public sealed class RoomTemplateDef
    {
        public string id = string.Empty;
        public ObstacleDef[] obstacles = Array.Empty<ObstacleDef>();
        public Vector2[] spawnPoints = Array.Empty<Vector2>();
    }
}
