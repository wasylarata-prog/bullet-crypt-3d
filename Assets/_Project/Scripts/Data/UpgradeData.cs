using UnityEngine;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Espejo en ScriptableObject de una mejora de partida del pool del
    /// Core (<c>BulletCrypt.Core.UpgradePool</c>): id, textos y tope de
    /// stacks idénticos. La capa Data no referencia Core, así que el
    /// bootstrap copia los valores desde el pool y el test de bootstrap
    /// exige que sigan coincidiendo; la lógica de efectos vive en Core
    /// (<c>RunModifiers</c>) y Gameplay solo lee ids.
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade", menuName = "Bullet Crypt/Upgrade Data")]
    public sealed class UpgradeData : ScriptableObject
    {
        public string id = string.Empty;
        public string displayName = string.Empty;
        public string description = string.Empty;
        public int maxStacks = 1;
        [Tooltip("Etiquetas de alma (flags SoulTag Core).")]
        public int tags;
        [Tooltip("Categoría de oferta (OfferCategory Core).")]
        public int category;
        public bool isCurse;
    }
}
