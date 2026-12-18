using UnityEngine;

namespace BulletCrypt.Data
{
    public enum WeaponKind
    {
        Rapid,
        Shotgun,
        Melee
    }

    /// <summary>
    /// Balance de un arma. Los campos de proyectil no aplican a Melee y
    /// range/arcDeg solo aplican a Melee; el resto de código decide por kind.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "Bullet Crypt/Weapon Data")]
    public sealed class WeaponData : ScriptableObject
    {
        public string id = string.Empty;
        public string displayName = string.Empty;
        public WeaponKind kind;

        [Header("Común")]
        public float damage;
        public float interval;
        public float energyCost;

        [Header("Proyectil (Rapid / Shotgun)")]
        public float projectileSpeed;
        public float projectileRadius;
        public float projectileLife;
        public float spreadDeg;

        [Header("Cuerpo a cuerpo (Melee)")]
        public float range;
        public float arcDeg;

        public int pellets;

        [Header("Bloque 4 v0.6 (espejo WeaponCatalog Core)")]
        [Tooltip("Modo de disparo: 0 Rapid,1 Spread,2 Burst," +
                 "3 Charged,4 Bounce,5 Melee,6 Lobbed,7 Beam.")]
        public int mode;
        [Tooltip("Etiquetas de alma (flags SoulTag Core).")]
        public int tags;
        public bool isRelic;
        public string miniBossId = string.Empty;
        [Tooltip("Piso de sesgo de botín (FloorStyle Core).")]
        public int sectorBias;
    }
}
