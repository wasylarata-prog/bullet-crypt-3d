using UnityEngine;

namespace BulletCrypt.Data
{
    public enum EnemyKind
    {
        Chaser,
        Shooter,
        Fan
    }

    /// <summary>
    /// Balance de un enemigo. Los campos de carga solo aplican a Chaser y los
    /// de proyectil/distancia preferida solo a Shooter y Fan.
    ///
    /// En v0.3 cada patrón tiene además 6 variantes de sector del Anillo
    /// (diseño B7): mismos patrones, estadísticas/tamaño/proyectil por datos
    /// y un tinte persistente de familia (anillo bajo el enemigo con el
    /// color del sector; el sprite de patrón va sin teñir, I-1). El id
    /// de variante es
    /// "sector-patrón" (p. ej. "forja-chaser") y espeja el catálogo del Core
    /// (<c>RingVariants.All</c>); Data no referencia Core, el bootstrap copia
    /// y los tests vigilan que no se desincronicen. Los 3 enemigos base
    /// llevan <see cref="sectorId"/> vacío y tinte blanco.
    /// </summary>
    [CreateAssetMenu(fileName = "Enemy", menuName = "Bullet Crypt/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        public string id = string.Empty;
        public string displayName = string.Empty;
        public EnemyKind kind;

        [Tooltip("Slug del sector del Anillo ('forja', 'catacumbas', " +
                 "'archivo', 'jardin', 'taller', 'cripta-baja'); vacío " +
                 "en los 3 enemigos base.")]
        public string sectorId = string.Empty;

        [Header("Común")]
        public float hp;
        public float radius;
        public float speed;
        public float contactDamage;
        public float telegraphTime;
        public float attackInterval;

        [Header("Carga (Chaser)")]
        public float chargeSpeed;
        public float chargeTime;
        public float chargeRange;
        public float recoverTime;

        [Header("Proyectil (Shooter / Fan)")]
        public float projectileDamage;
        public float projectileSpeed;
        public float projectileRadius;
        public float projectileLife;
        public float spreadDeg;

        [Header("Distancia preferida (Shooter / Fan)")]
        public float preferredMinDistance;
        public float preferredMaxDistance;

        public int pellets;

        [Header("Variante de sector (Anillo v0.3)")]
        [Tooltip("Tinte persistente de la familia de sector: color del " +
                 "anillo permanente bajo el enemigo. El sprite de " +
                 "patrón va sin teñir. Blanco en los enemigos base.")]
        public Color tint = Color.white;

        [Tooltip("B7, único comportamiento nuevo del hito: al morir deja " +
                 "una zona caliente breve. Solo forja-chaser; espeja " +
                 "RingVariant.LeavesHotZone del Core. El comportamiento " +
                 "llega en la Task 4; aquí solo vive el dato.")]
        public bool leavesHotZone;

        [Tooltip("Parámetros de la zona caliente; 0 si leavesHotZone " +
                 "es false.")]
        public float hotZoneRadius;
        public float hotZoneDamagePerSec;
        public float hotZoneTelegraphTime;
        public float hotZoneActiveTime;
    }
}
