namespace FeiTuGameWorld.Combat.Enemies
{
    /// <summary>
    /// 敌人状态转移输入快照（纯数据结构，无 Unity 场景依赖，便于单元测试）。
    /// </summary>
    public readonly struct EnemyStateEvaluationInput
    {
        public EnemyCombatState CurrentState { get; }
        public float StateElapsedSeconds { get; }
        public bool HasAliveTarget { get; }
        public float DistanceToTargetMeters { get; }
        public bool ReachedPatrolDestination { get; }
        public float DetectionRadiusMeters { get; }
        public float LoseTargetRadiusMeters { get; }
        public float AttackRangeMeters { get; }
        public float PatrolWaitSeconds { get; }
        public float AttackWindupSeconds { get; }
        public float AttackActiveSeconds { get; }
        public float AttackRecoverySeconds { get; }
        public float StaggerDurationSeconds { get; }

        public EnemyStateEvaluationInput(
            EnemyCombatState currentState,
            float stateElapsedSeconds,
            bool hasAliveTarget,
            float distanceToTargetMeters,
            bool reachedPatrolDestination,
            float detectionRadiusMeters,
            float loseTargetRadiusMeters,
            float attackRangeMeters,
            float patrolWaitSeconds,
            float attackWindupSeconds,
            float attackActiveSeconds,
            float attackRecoverySeconds,
            float staggerDurationSeconds)
        {
            CurrentState = currentState;
            StateElapsedSeconds = stateElapsedSeconds;
            HasAliveTarget = hasAliveTarget;
            DistanceToTargetMeters = distanceToTargetMeters;
            ReachedPatrolDestination = reachedPatrolDestination;
            DetectionRadiusMeters = detectionRadiusMeters;
            LoseTargetRadiusMeters = loseTargetRadiusMeters;
            AttackRangeMeters = attackRangeMeters;
            PatrolWaitSeconds = patrolWaitSeconds;
            AttackWindupSeconds = attackWindupSeconds;
            AttackActiveSeconds = attackActiveSeconds;
            AttackRecoverySeconds = attackRecoverySeconds;
            StaggerDurationSeconds = staggerDurationSeconds;
        }
    }

    /// <summary>
    /// 纯逻辑敌人状态决策计算器。
    /// 严格分离状态判定规则与 MonoBehaviour 驱动，确保所有战斗节奏边界可通过 EditMode 单测验证。
    /// </summary>
    public static class EnemyStateDecisionCalculator
    {
        public static EnemyCombatState EvaluateNextState(EnemyStateEvaluationInput input)
        {
            if (input.CurrentState == EnemyCombatState.Dead)
            {
                return EnemyCombatState.Dead;
            }

            switch (input.CurrentState)
            {
                case EnemyCombatState.Idle:
                    if (input.HasAliveTarget && input.DistanceToTargetMeters <= input.DetectionRadiusMeters)
                    {
                        return EnemyCombatState.Chase;
                    }

                    return input.StateElapsedSeconds >= input.PatrolWaitSeconds
                        ? EnemyCombatState.Patrol
                        : EnemyCombatState.Idle;

                case EnemyCombatState.Patrol:
                    if (input.HasAliveTarget && input.DistanceToTargetMeters <= input.DetectionRadiusMeters)
                    {
                        return EnemyCombatState.Chase;
                    }

                    return input.ReachedPatrolDestination
                        ? EnemyCombatState.Idle
                        : EnemyCombatState.Patrol;

                case EnemyCombatState.Chase:
                    if (!input.HasAliveTarget || input.DistanceToTargetMeters > input.LoseTargetRadiusMeters)
                    {
                        return EnemyCombatState.Idle;
                    }

                    return input.DistanceToTargetMeters <= input.AttackRangeMeters
                        ? EnemyCombatState.AttackWindup
                        : EnemyCombatState.Chase;

                case EnemyCombatState.AttackWindup:
                    return input.StateElapsedSeconds >= input.AttackWindupSeconds
                        ? EnemyCombatState.AttackActive
                        : EnemyCombatState.AttackWindup;

                case EnemyCombatState.AttackActive:
                    return input.StateElapsedSeconds >= input.AttackActiveSeconds
                        ? EnemyCombatState.AttackRecovery
                        : EnemyCombatState.AttackActive;

                case EnemyCombatState.AttackRecovery:
                    if (input.StateElapsedSeconds < input.AttackRecoverySeconds)
                    {
                        return EnemyCombatState.AttackRecovery;
                    }

                    if (input.HasAliveTarget && input.DistanceToTargetMeters <= input.LoseTargetRadiusMeters)
                    {
                        return EnemyCombatState.Chase;
                    }

                    return EnemyCombatState.Idle;

                case EnemyCombatState.Staggered:
                    if (input.StateElapsedSeconds < input.StaggerDurationSeconds)
                    {
                        return EnemyCombatState.Staggered;
                    }

                    if (input.HasAliveTarget && input.DistanceToTargetMeters <= input.LoseTargetRadiusMeters)
                    {
                        return EnemyCombatState.Chase;
                    }

                    return EnemyCombatState.Idle;

                default:
                    return EnemyCombatState.Idle;
            }
        }
    }
}
