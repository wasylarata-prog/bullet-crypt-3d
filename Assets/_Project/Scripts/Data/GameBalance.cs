using System;
using UnityEngine;

namespace BulletCrypt.Data
{
    /// <summary>
    /// Raíz de balance del juego: referencia al jugador, armas y enemigos, y
    /// parámetros de sala/oleadas. La escena referencia este asset, así que
    /// todo lo que cuelga de él entra en el build.
    /// </summary>
    [CreateAssetMenu(fileName = "GameBalance", menuName = "Bullet Crypt/Game Balance")]
    public sealed class GameBalance : ScriptableObject
    {
        [Header("Assets")]
        public PlayerData player;
        public WeaponData[] weapons = Array.Empty<WeaponData>();
        public EnemyData[] enemies = Array.Empty<EnemyData>();

        [Tooltip("Las 12 mejoras del pool del Core, en el mismo orden.")]
        public UpgradeData[] upgrades = Array.Empty<UpgradeData>();

        public BossData boss;

        [Tooltip("Las 18 variantes de sector del Anillo (6 sectores x " +
                 "3 patrones), en el orden del catálogo del Core " +
                 "(RingVariants.All). Los ids son sector-patrón.")]
        public EnemyData[] ringVariants = Array.Empty<EnemyData>();

        [Header("Sala y oleadas")]
        public float roomWidth = 16f;
        public float roomHeight = 9f;
        public float spawnMinDistance = 4f;
        public float spawnGrace = 1f;
        public float waveDelay = 0.8f;
        public float nextRoomHeal = 20f;
        public float enemyHpScalePerRoom = 0.08f;
        public float enemyHpScaleCap = 1.4f;

        public RoomTemplateDef[] roomTemplates = Array.Empty<RoomTemplateDef>();

        [Header("Partida (v0.2)")]
        [Tooltip("Salas por camino entrada->jefe. Espejo de " +
                 "RunGraphGenerator.MinRoomsPerPath/MaxRoomsPerPath del " +
                 "Core, que es la fuente de verdad; el test de bootstrap " +
                 "exige que coincidan.")]
        public int runRoomMin = 8;
        public int runRoomMax = 12;

        [Header("Élite (patrón potenciado, diseño §7/§8)")]
        public float eliteHpMultiplier = 2.2f;
        public float eliteDamageMultiplier = 1.3f;
        public float eliteScaleMultiplier = 1.35f;

        [Header("Salas especiales")]
        [Tooltip("Fracción de vida máxima que cura la sala de descanso.")]
        public float restHealFraction = 0.35f;

        [Tooltip("Fracción de vida máxima que cura la curación de " +
                 "la tienda de la cripta: media vida (precio en " +
                 "Core: Economy.HealPrice, escala B).")]
        public float shopHealFraction = 0.5f;

        [Header("Experiencia de partida")]
        [Tooltip("Ritmo del diseño §6.1: 2 mejoras 1-de-3 en partida " +
                 "típica (tras ~2 y ~5 salas de combate/élite), con la " +
                 "XP de élite contando doble. El jefe no da XP: tras él " +
                 "la partida termina y no hay mejora que elegir (su " +
                 "recompensa es permanente, diseño §7).")]
        public int xpPerEnemy = 5;
        public int xpPerElite = 10;

        [Header("Anillo: tañido (v0.3)")]
        [Tooltip("Espejo de las constantes de RingState del Core, que " +
                 "es la fuente de verdad (diseño: tañido cada 50 s, " +
                 "aviso 2 s, agitación 12 s a +15% de velocidad, " +
                 "máximo 2 híbridos sin recompensa por cámara). El " +
                 "bootstrap copia del Core y el test de bootstrap " +
                 "exige que coincidan.")]
        public float tollIntervalSeconds = 50f;
        public float tollWarningSeconds = 2f;
        public float tollAgitationSeconds = 12f;
        public float tollSpeedMultiplier = 1.15f;
        public int tollMaxSpawnsPerChamber = 2;

        [Header("Anillo: escalado por sellos (B3)")]
        [Tooltip("La dificultad escala por sellos obtenidos (0/1/2), " +
                 "no por posición. El Core ya añade acompañantes " +
                 "extra por tier (EffectiveWaves); esto escala las " +
                 "estadísticas: vida +12% y daño +6% por sello. Al " +
                 "tier 2 la vida es x1,24, bajo el techo x1,4 de la " +
                 "0.2 (enemyHpScaleCap, que queda para el flujo de " +
                 "tarjetas hasta que la Task 4 lo sustituya).")]
        public float sealHpScalePerSeal = 0.12f;
        public float sealDamageScalePerSeal = 0.06f;

        [Header("Anillo: encuentro e interacción (B4/B5)")]
        [Tooltip("Gracia breve con el jugador ya dentro de la cámara " +
                 "antes de sellar las rejas y activar el encuentro.")]
        public float ringEncounterGraceSeconds = 0.6f;

        [Tooltip("Radio del prompt USAR (cofre/descanso/sello/tienda).")]
        public float interactRadius = 1.6f;

        [Tooltip("La puerta central se abre al acercarse con los 3 " +
                 "sellos, sin botón (B5): radio de apertura, mayor " +
                 "que el de interacción.")]
        public float centerDoorOpenRadius = 2.2f;

        [Header("Anillo: muro agrietado (secretos)")]
        [Tooltip("Vida del muro agrietado rompible a disparos. La " +
                 "rápida hace 8/disparo: 30 = 4 disparos, sin tedio.")]
        public float crackedWallHp = 30f;

        [Tooltip("Pista sutil (diseño): sonido hueco al pasar cerca " +
                 "del muro, con radio y cooldown para no spamear.")]
        public float crackedWallHintRadius = 3.5f;
        public float crackedWallHintCooldownSeconds = 4f;

        [Header("Anillo: recompensas Rat Coin a la bolsa (B3)")]
        [Tooltip("Rat Coin a la bolsa en riesgo por limpiar/reclamar " +
                 "(fase 1 v0.4; valores B3 sin cambiar). Cámara de " +
                 "sello = élite: 18-26. Cámara de servicio = combate " +
                 "normal: 10-16. Cofre (Cripta Baja y secreto de " +
                 "cofre): 15-25. Secreto de Rat Coin: 12-20. Los " +
                 "drops de enemigo/jefe viven en Core.Economy y las " +
                 "misiones (fase 3) serán la fuente principal.")]
        public int sealRatCoinMin = 18;
        public int sealRatCoinMax = 26;
        public int serviceRatCoinMin = 10;
        public int serviceRatCoinMax = 16;
        public int chestRatCoinMin = 15;
        public int chestRatCoinMax = 25;
        public int secretRatCoinMin = 12;
        public int secretRatCoinMax = 20;

        [Header("Anillo: cámara (B1/B8)")]
        [Tooltip("OrthographicSize de la cámara seguidora: la escala " +
                 "validada en el Tecno (diseño B1).")]
        public float ringCameraOrthographicSize = 3.9f;

        public WeaponData WeaponById(string id)
        {
            if (weapons == null || string.IsNullOrEmpty(id))
                return null;

            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null && weapons[i].id == id)
                    return weapons[i];
            }

            return null;
        }

        /// <summary>
        /// Resuelve un id de enemigo base ("chaser") o de variante del
        /// Anillo ("forja-chaser"). Los base se buscan primero: el
        /// summonEnemyId del jefe debe seguir dando el patrón desnudo.
        /// </summary>
        public EnemyData EnemyById(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            EnemyData found = FindEnemy(enemies, id);
            return found != null ? found : FindEnemy(ringVariants, id);
        }

        private static EnemyData FindEnemy(EnemyData[] list, string id)
        {
            if (list == null)
                return null;

            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].id == id)
                    return list[i];
            }

            return null;
        }

        public UpgradeData UpgradeById(string id)
        {
            if (upgrades == null || string.IsNullOrEmpty(id))
                return null;

            for (int i = 0; i < upgrades.Length; i++)
            {
                if (upgrades[i] != null && upgrades[i].id == id)
                    return upgrades[i];
            }

            return null;
        }
    }
}
