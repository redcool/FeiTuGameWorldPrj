using System;
using BoxSouls;
using FeiTuGameWorld.Combat.Data;
using FeiTuGameWorld.Combat.DataTables;
using FeiTuGameWorld.Combat.Player;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Enemies
{
    /// <summary>
    /// 轻魂类敌人战斗与 AI 集中编排器（继承 BoxSouls.CharacterControl）。
    /// 支持从 CsvBinaryTable 生成的 EnemyCombatTable.bytes 二进制表读取核心数值，
    /// 通过继承基类并挂接 CanHit 标签复用 BoxSouls 武器判定与锁定，且巡逻锚点天然免疫原点漂移。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class EnemyCombatOrchestrator : CharacterControl
    {
        private const string ModuleName = nameof(EnemyCombatOrchestrator);

        private static EnemyCombatTableRepository sharedTableRepository;
        private static TextAsset cachedBinaryTableAsset;

        [Header("二进制数值表绑定（优先覆盖默认 Profile）")]
        [SerializeField]
        private TextAsset enemyCombatBinaryTableAsset;

        [SerializeField]
        private int enemyTableId = 1001;

        [Header("战斗配置与反馈")]
        [SerializeField]
        private EnemyCombatProfile combatProfile;

        [SerializeField]
        private EnemyVisualTelegraphFeedback visualFeedback;

        [Header("可选运行期组件")]
        [SerializeField]
        private Animator enemyAnimator;

        [SerializeField]
        private Collider hurtboxCollider;

        private Transform targetPlayerTransform;
        private PlayerControl targetPlayerControl;
        private PlayerCombatResilienceController targetPlayerResilience;
        private PlayerEconomyAndMechState targetPlayerEconomy;

        // 巡逻锚点保存为相对父节点（ChunkRoot）的本地坐标，原点漂移平移区块根物体时自动保持同步。
        private Vector3 patrolAnchorLocalPosition;
        private Vector3 currentPatrolDestinationLocalPosition;
        private float stateElapsedSeconds;
        private float deathElapsedSeconds;
        private bool hasDealtDamageInCurrentSwing;
        private float targetSearchCooldownSeconds;
        private float effectiveDetectionRadiusMeters;
        private float effectiveAttackWindupSeconds;

        public EnemyCombatState CurrentState { get; private set; } = EnemyCombatState.Idle;
        public EnemyCombatProfile CombatProfile => combatProfile;
        public int EnemyTableId => enemyTableId;
        public bool IsBossUnit { get; private set; }
        public int DropHighEntropyAlloy { get; private set; }
        public bool IsDead => CurrentState == EnemyCombatState.Dead;

        public event Action<EnemyCombatOrchestrator, int> EnemyDamaged;
        public event Action<EnemyCombatOrchestrator> EnemyDied;

        // 供集中音效与特效编排器跨流式区块监听任意敌人的受击与击杀事件，避免逐区块手动连线。
        public static event Action<EnemyCombatOrchestrator, int> AnyEnemyDamaged;
        public static event Action<EnemyCombatOrchestrator> AnyEnemyDied;

        private void Awake()
        {
            if (hurtboxCollider == null)
            {
                hurtboxCollider = GetComponent<Collider>();
            }

            if (enemyAnimator == null)
            {
                enemyAnimator = GetComponentInChildren<Animator>();
            }

            if (visualFeedback == null)
            {
                visualFeedback = GetComponent<EnemyVisualTelegraphFeedback>();
            }

            ApplyProfileToCharacterStats();
            patrolAnchorLocalPosition = transform.localPosition;
            currentPatrolDestinationLocalPosition = patrolAnchorLocalPosition;
        }

        private void OnEnable()
        {
            if (!IsDead)
            {
                TransitionToState(EnemyCombatState.Idle);
            }
        }

        private void Update()
        {
            if (combatProfile == null)
            {
                return;
            }

            if (IsDead)
            {
                UpdateDeadDespawnTimer(Time.deltaTime);
                return;
            }

            ResolvePlayerReferencePeriodically(Time.deltaTime);
            stateElapsedSeconds += Time.deltaTime;

            bool hasAliveTarget = IsPlayerTargetAlive();
            float distanceToTarget = hasAliveTarget
                ? CalculateHorizontalDistance(transform.position, targetPlayerTransform.position)
                : float.PositiveInfinity;

            bool reachedPatrolDestination = CalculateHorizontalDistance(
                transform.localPosition,
                currentPatrolDestinationLocalPosition) <= 0.4f;

            EnemyStateEvaluationInput evaluationInput = new EnemyStateEvaluationInput(
                currentState: CurrentState,
                stateElapsedSeconds: stateElapsedSeconds,
                hasAliveTarget: hasAliveTarget,
                distanceToTargetMeters: distanceToTarget,
                reachedPatrolDestination: reachedPatrolDestination,
                detectionRadiusMeters: effectiveDetectionRadiusMeters,
                loseTargetRadiusMeters: Mathf.Max(effectiveDetectionRadiusMeters + 6f, combatProfile.LoseTargetRadiusMeters),
                attackRangeMeters: combatProfile.AttackRangeMeters,
                patrolWaitSeconds: combatProfile.PatrolWaitSeconds,
                attackWindupSeconds: effectiveAttackWindupSeconds,
                attackActiveSeconds: combatProfile.AttackActiveSeconds,
                attackRecoverySeconds: combatProfile.AttackRecoverySeconds,
                staggerDurationSeconds: combatProfile.StaggerDurationSeconds);

            EnemyCombatState nextState = EnemyStateDecisionCalculator.EvaluateNextState(evaluationInput);
            if (nextState != CurrentState)
            {
                TransitionToState(nextState);
            }

            ExecuteCurrentStateBehaviour(Time.deltaTime, hasAliveTarget, distanceToTarget);
        }

        public void ConfigureProfile(EnemyCombatProfile profile)
        {
            combatProfile = profile;
            ApplyProfileToCharacterStats();
        }

        public void SetPlayerTarget(PlayerControl playerControl)
        {
            targetPlayerControl = playerControl;
            targetPlayerTransform = playerControl != null ? playerControl.transform : null;
            targetPlayerResilience = playerControl != null
                ? playerControl.GetComponent<PlayerCombatResilienceController>()
                : null;
            targetPlayerEconomy = playerControl != null
                ? playerControl.GetComponent<PlayerEconomyAndMechState>()
                : null;
        }

        /// <summary>
        /// 供 BossEncounterZone 在玩家选择“重来”或“蛰伏”时重置满血与活跃状态。
        /// </summary>
        public void ResetForEncounterRetry()
        {
            ApplyProfileToCharacterStats();
            deathElapsedSeconds = 0f;
            hasDealtDamageInCurrentSwing = false;

            if (hurtboxCollider != null)
            {
                hurtboxCollider.enabled = true;
            }

            TransitionToState(EnemyCombatState.Idle);
        }

        /// <summary>
        /// 覆写 BoxSouls.CharacterControl 受击回调：使用统一伤害公式扣血、触发轻魂受击硬直并在归零时死亡。
        /// </summary>
        public override void OnDamage(CharacterStats attacker)
        {
            if (IsDead || attacker == null)
            {
                return;
            }

            int damageAmount = CombatDamageCalculator.CalculateDamage(attacker, characterStats);
            characterStats.hp = Mathf.Max(0, characterStats.hp - damageAmount);

            EnemyDamaged?.Invoke(this, damageAmount);
            AnyEnemyDamaged?.Invoke(this, damageAmount);
            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"{name} 受到 {damageAmount} 点伤害，剩余生命={characterStats.hp}/{characterStats.maxHp}");

            if (characterStats.hp <= 0)
            {
                OnDie();
                return;
            }

            TransitionToState(EnemyCombatState.Staggered);
            PlayDamageAnimationIfAvailable();
        }

        public override void OnDie()
        {
            if (IsDead)
            {
                return;
            }

            deathElapsedSeconds = 0f;
            TransitionToState(EnemyCombatState.Dead);

            if (hurtboxCollider != null)
            {
                hurtboxCollider.enabled = false;
            }

            GrantAlloyRewardIfApplicable();
            WorldStreamingLogger.LogInfo(ModuleName, $"{name} 已被击败（掉落高熵合金={DropHighEntropyAlloy}）。");
            EnemyDied?.Invoke(this);
            AnyEnemyDied?.Invoke(this);
        }

        private void GrantAlloyRewardIfApplicable()
        {
            if (DropHighEntropyAlloy <= 0)
            {
                return;
            }

            if (targetPlayerEconomy == null)
            {
                targetPlayerEconomy = FindObjectOfType<PlayerEconomyAndMechState>();
            }

            targetPlayerEconomy?.AddHighEntropyAlloy(DropHighEntropyAlloy);
        }

        private void ApplyProfileToCharacterStats()
        {
            if (combatProfile != null)
            {
                characterStats.maxHp = combatProfile.MaxHealth;
                characterStats.hp = combatProfile.MaxHealth;
                characterStats.attack = combatProfile.AttackPower;
                characterStats.defence = combatProfile.DefencePower;
                effectiveDetectionRadiusMeters = combatProfile.DetectionRadiusMeters;
                effectiveAttackWindupSeconds = combatProfile.AttackWindupSeconds;
                IsBossUnit = false;
                DropHighEntropyAlloy = 15;
            }

            TryApplyBinaryTableRowOverride();
        }

        private void TryApplyBinaryTableRowOverride()
        {
            if (enemyCombatBinaryTableAsset == null || enemyTableId <= 0)
            {
                return;
            }

            try
            {
                if (sharedTableRepository == null || cachedBinaryTableAsset != enemyCombatBinaryTableAsset)
                {
                    sharedTableRepository = new EnemyCombatTableRepository();
                    sharedTableRepository.LoadFromTextAsset(enemyCombatBinaryTableAsset);
                    cachedBinaryTableAsset = enemyCombatBinaryTableAsset;
                }

                if (sharedTableRepository.TryGetEnemyRow(enemyTableId, out EnemyCombatTableRow tableRow))
                {
                    characterStats.maxHp = tableRow.MaxHealth;
                    characterStats.hp = tableRow.MaxHealth;
                    characterStats.attack = tableRow.AttackPower;
                    characterStats.defence = tableRow.DefencePower;
                    effectiveDetectionRadiusMeters = tableRow.DetectionRadiusMeters;
                    effectiveAttackWindupSeconds = tableRow.AttackWindupSeconds;
                    IsBossUnit = tableRow.IsBoss;
                    DropHighEntropyAlloy = tableRow.DropHighEntropyAlloy;
                }
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogWarning(
                    ModuleName,
                    $"读取 EnemyCombatTable 二进制表失败，自动沿用默认 Profile：{exception.Message}");
            }
        }

        private void TransitionToState(EnemyCombatState nextState)
        {
            CurrentState = nextState;
            stateElapsedSeconds = 0f;

            if (nextState == EnemyCombatState.Patrol)
            {
                PickNextPatrolDestination();
            }
            else if (nextState == EnemyCombatState.AttackWindup)
            {
                hasDealtDamageInCurrentSwing = false;
            }

            visualFeedback?.ApplyVisualForState(nextState);
        }

        private void ExecuteCurrentStateBehaviour(
            float deltaTime,
            bool hasAliveTarget,
            float distanceToTarget)
        {
            switch (CurrentState)
            {
                case EnemyCombatState.Patrol:
                    MoveLocallyToward(
                        currentPatrolDestinationLocalPosition,
                        combatProfile.PatrolSpeedMetersPerSecond,
                        deltaTime);
                    break;

                case EnemyCombatState.Chase:
                    if (hasAliveTarget)
                    {
                        MoveWorldToward(
                            targetPlayerTransform.position,
                            combatProfile.ChaseSpeedMetersPerSecond,
                            deltaTime);
                    }
                    break;

                case EnemyCombatState.AttackWindup:
                    if (hasAliveTarget)
                    {
                        FaceWorldTarget(targetPlayerTransform.position, deltaTime);
                    }
                    break;

                case EnemyCombatState.AttackActive:
                    TryDeliverSingleSwingHit(hasAliveTarget, distanceToTarget);
                    break;
            }
        }

        private void TryDeliverSingleSwingHit(bool hasAliveTarget, float distanceToTarget)
        {
            if (hasDealtDamageInCurrentSwing || !hasAliveTarget)
            {
                return;
            }

            if (distanceToTarget > combatProfile.AttackHitRadiusMeters)
            {
                return;
            }

            hasDealtDamageInCurrentSwing = true;

            if (targetPlayerResilience != null)
            {
                targetPlayerResilience.TryApplyEnemyDamage(characterStats);
            }
            else if (targetPlayerControl != null)
            {
                targetPlayerControl.OnDamage(characterStats);
            }
        }

        private void PickNextPatrolDestination()
        {
            float radius = combatProfile.PatrolRadiusMeters;
            if (radius <= 0.1f)
            {
                currentPatrolDestinationLocalPosition = patrolAnchorLocalPosition;
                return;
            }

            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * radius;
            currentPatrolDestinationLocalPosition = patrolAnchorLocalPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        private void MoveLocallyToward(Vector3 localTargetPosition, float speedMetersPerSecond, float deltaTime)
        {
            Vector3 horizontalOffset = localTargetPosition - transform.localPosition;
            horizontalOffset.y = 0f;

            if (horizontalOffset.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Vector3 step = Vector3.ClampMagnitude(
                horizontalOffset.normalized * (speedMetersPerSecond * deltaTime),
                horizontalOffset.magnitude);
            transform.localPosition += step;

            Quaternion targetLocalRotation = Quaternion.LookRotation(horizontalOffset.normalized, Vector3.up);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetLocalRotation, deltaTime * 8f);
        }

        private void MoveWorldToward(Vector3 worldTargetPosition, float speedMetersPerSecond, float deltaTime)
        {
            Vector3 horizontalOffset = worldTargetPosition - transform.position;
            horizontalOffset.y = 0f;

            if (horizontalOffset.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Vector3 step = horizontalOffset.normalized * (speedMetersPerSecond * deltaTime);
            transform.position += step;
            FaceWorldTarget(worldTargetPosition, deltaTime);
        }

        private void FaceWorldTarget(Vector3 worldTargetPosition, float deltaTime)
        {
            Vector3 horizontalOffset = worldTargetPosition - transform.position;
            horizontalOffset.y = 0f;

            if (horizontalOffset.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(horizontalOffset.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, deltaTime * 10f);
        }

        private void ResolvePlayerReferencePeriodically(float deltaTime)
        {
            if (targetPlayerControl != null)
            {
                return;
            }

            targetSearchCooldownSeconds -= deltaTime;
            if (targetSearchCooldownSeconds > 0f)
            {
                return;
            }

            targetSearchCooldownSeconds = 0.5f;
            PlayerControl foundPlayer = FindObjectOfType<PlayerControl>();
            if (foundPlayer != null)
            {
                SetPlayerTarget(foundPlayer);
            }
        }

        private bool IsPlayerTargetAlive()
        {
            return targetPlayerControl != null &&
                   targetPlayerTransform != null &&
                   targetPlayerControl.characterStats != null &&
                   targetPlayerControl.characterStats.hp > 0;
        }

        private void UpdateDeadDespawnTimer(float deltaTime)
        {
            deathElapsedSeconds += deltaTime;
            if (deathElapsedSeconds >= combatProfile.CorpseDespawnSeconds)
            {
                gameObject.SetActive(false);
            }
        }

        private void PlayDamageAnimationIfAvailable()
        {
            if (enemyAnimator == null || enemyAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            enemyAnimator.CrossFade(Consts.AnimatorStateNames.DAMAGE, 0.1f);
        }

        private static float CalculateHorizontalDistance(Vector3 firstPosition, Vector3 secondPosition)
        {
            float deltaX = firstPosition.x - secondPosition.x;
            float deltaZ = firstPosition.z - secondPosition.z;
            return Mathf.Sqrt((deltaX * deltaX) + (deltaZ * deltaZ));
        }
    }
}
