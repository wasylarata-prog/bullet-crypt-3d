using UnityEngine;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Balance del jefe final: Tollan, el Yunque (v0.5). Fase 1: embestida telegrafiada que aturde al chocar contra
    /// una pared (ventana de daño), abanico incandescente con huecos e
    /// invocación pequeña con techo y sin recompensa. Al cruzar
    /// <see cref="phase2Threshold"/> entra la fase 2: mismos ataques más
    /// rápidos, invocación algo mayor y zonas calientes marcadas en el
    /// suelo. Todo ataque se telegrafía con forma + sonido, nunca solo
    /// color; los tiempos de telegrafiado viven aquí para que Gameplay no
    /// invente números.
    /// </summary>
    [CreateAssetMenu(fileName = "Boss", menuName = "Bullet Crypt/Boss Data")]
    public sealed class BossData : ScriptableObject
    {
        public string id = string.Empty;
        public string displayName = string.Empty;

        [Header("Común")]
        public float maxHp;
        public float radius;
        public float speed;
        public float contactDamage;

        [Tooltip("Segundos entre decisiones de ataque en fase 1.")]
        public float attackInterval;

        [Header("Fase 2")]
        [Tooltip("Fracción de vida (0-1) a la que empieza la fase 2.")]
        public float phase2Threshold = 0.5f;
        public float phase2SpeedMultiplier = 1.25f;

        [Tooltip("Multiplica attackInterval en fase 2 (menor = más rápido).")]
        public float phase2AttackIntervalMultiplier = 0.75f;

        [Header("Embestida telegrafiada")]
        public float chargeTelegraphTime;
        public float chargeSpeed;
        public float chargeTime;
        public float chargeDamage;

        [Tooltip("Aturdimiento si la embestida choca contra una pared.")]
        public float stunDuration;

        [Tooltip("Daño que recibe multiplicado mientras está aturdido.")]
        public float stunDamageTakenMultiplier = 1.5f;

        [Header("Abanico incandescente")]
        public float fanTelegraphTime;
        public int fanPellets;
        public float fanSpreadDeg;
        public float fanProjectileDamage;
        public float fanProjectileSpeed;
        public float fanProjectileRadius;
        public float fanProjectileLife;

        [Header("Invocación (sin recompensa, con techo)")]
        public float summonTelegraphTime;
        public int summonCount;
        public int summonCountPhase2;
        public int summonMaxAlive;
        public string summonEnemyId = "chaser";

        [Header("Zonas calientes (fase 2)")]
        public int hotZoneCount;
        public float hotZoneRadius;
        public float hotZoneDamagePerSec;
        public float hotZoneTelegraphTime;
        public float hotZoneActiveTime;
        public float hotZoneInterval;

        [Header("Recompensa")]
        [Tooltip("Rat Coin que suelta el jefe a la bolsa al ganar " +
                 "(fase 1 v0.4). Espejo de Economy.BossRatCoinDrop " +
                 "del Core, que es la fuente de verdad; el bootstrap " +
                 "copia y el build fail-closed exige que coincida.")]
        public int ratCoinDrop;
    }
}
