using UnityEngine;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Balance del jugador. Solo datos editables: ningún estado runtime vive aquí,
    /// porque el asset se comparte entre todos los consumidores.
    /// </summary>
    [CreateAssetMenu(fileName = "Player", menuName = "Bullet Crypt/Player Data")]
    public sealed class PlayerData : ScriptableObject
    {
        [Header("Movimiento")]
        public float radius = 0.35f;
        public float speed = 4.3f;
        public float acceleration = 40f;
        public float deceleration = 50f;

        [Header("Vida y energía")]
        public float maxHp = 100f;
        public float maxEnergy = 100f;
        public float energyRegenPerSec = 12f;
        public float energyRegenDelay = 0.7f;
        public float contactInvuln = 0.8f;

        [Header("Armas y puntería")]
        public float swapCooldown = 0.35f;
        public float aimAssistDeg = 5f;

        [Header("Esquiva")]
        public float dodgeDistance = 2f;
        public float dodgeDuration = 0.22f;
        public float dodgeInvuln = 0.25f;
        public float dodgeCooldown = 0.9f;

        [Header("Habilidad")]
        public float abilityCooldown = 6f;
        public float abilityRadius = 2.3f;
        public float abilityDamage = 10f;
        public float abilityStun = 1f;
        public float abilityPush = 1.2f;
    }
}
