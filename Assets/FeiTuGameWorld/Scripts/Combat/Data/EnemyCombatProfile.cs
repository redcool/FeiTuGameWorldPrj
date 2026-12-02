using UnityEngine;

namespace FeiTuGameWorld.Combat.Data
{
    /// <summary>
    /// 轻魂类敌人数值与节奏配置资产。
    /// 将探测、前摇、硬直、巡逻等参数集中配置，便于后续快速派生钢牙猎犬、抹杀者 MK 系列等不同敌人。
    /// </summary>
    [CreateAssetMenu(
        fileName = "EnemyCombatProfile",
        menuName = "FeiTuGameWorld/Combat/Enemy Combat Profile")]
    public sealed class EnemyCombatProfile : ScriptableObject
    {
        [Header("基础身份与属性")]
        [SerializeField]
        private string enemyDisplayName = "天启初级抹杀者";

        [Min(1)]
        [SerializeField]
        private int maxHealth = 60;

        [Min(1)]
        [SerializeField]
        private int attackPower = 18;

        [Min(0)]
        [SerializeField]
        private int defencePower = 2;

        [Header("感知与距离（米）")]
        [Min(1f)]
        [SerializeField]
        private float detectionRadiusMeters = 14f;

        [Min(2f)]
        [SerializeField]
        private float loseTargetRadiusMeters = 22f;

        [Min(0.5f)]
        [SerializeField]
        private float attackRangeMeters = 2.4f;

        [Min(0.5f)]
        [SerializeField]
        private float attackHitRadiusMeters = 2.8f;

        [Header("移动与巡逻")]
        [Min(0f)]
        [SerializeField]
        private float patrolRadiusMeters = 6f;

        [Min(0.1f)]
        [SerializeField]
        private float patrolSpeedMetersPerSecond = 2.2f;

        [Min(0.1f)]
        [SerializeField]
        private float chaseSpeedMetersPerSecond = 4.2f;

        [Min(0.1f)]
        [SerializeField]
        private float patrolWaitSeconds = 1.6f;

        [Header("轻魂类攻击节奏（秒）")]
        [Tooltip("较明显的前摇时长，配合红光提示让玩家容易读招翻滚。")]
        [Min(0.1f)]
        [SerializeField]
        private float attackWindupSeconds = 0.65f;

        [Min(0.05f)]
        [SerializeField]
        private float attackActiveSeconds = 0.20f;

        [Tooltip("出招后摇惩罚窗口，鼓励玩家抓空档反击。")]
        [Min(0.1f)]
        [SerializeField]
        private float attackRecoverySeconds = 0.85f;

        [Min(0.05f)]
        [SerializeField]
        private float staggerDurationSeconds = 0.45f;

        [Min(0.2f)]
        [SerializeField]
        private float corpseDespawnSeconds = 3.0f;

        public string EnemyDisplayName => enemyDisplayName;
        public int MaxHealth => maxHealth;
        public int AttackPower => attackPower;
        public int DefencePower => defencePower;
        public float DetectionRadiusMeters => detectionRadiusMeters;
        public float LoseTargetRadiusMeters => Mathf.Max(detectionRadiusMeters, loseTargetRadiusMeters);
        public float AttackRangeMeters => attackRangeMeters;
        public float AttackHitRadiusMeters => Mathf.Max(attackRangeMeters, attackHitRadiusMeters);
        public float PatrolRadiusMeters => patrolRadiusMeters;
        public float PatrolSpeedMetersPerSecond => patrolSpeedMetersPerSecond;
        public float ChaseSpeedMetersPerSecond => chaseSpeedMetersPerSecond;
        public float PatrolWaitSeconds => patrolWaitSeconds;
        public float AttackWindupSeconds => attackWindupSeconds;
        public float AttackActiveSeconds => attackActiveSeconds;
        public float AttackRecoverySeconds => attackRecoverySeconds;
        public float StaggerDurationSeconds => staggerDurationSeconds;
        public float CorpseDespawnSeconds => corpseDespawnSeconds;

        private void OnValidate()
        {
            if (loseTargetRadiusMeters < detectionRadiusMeters)
            {
                loseTargetRadiusMeters = detectionRadiusMeters + 4f;
            }
        }
    }
}
