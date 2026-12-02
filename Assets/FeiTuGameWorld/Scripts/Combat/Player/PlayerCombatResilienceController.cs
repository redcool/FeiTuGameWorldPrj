using System;
using BoxSouls;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Player
{
    /// <summary>
    /// 轻魂类玩家受击保护与状态桥接组件。
    /// 零侵入挂接在 BoxSouls PlayerControl 上，提供翻滚无敌帧（i-frames）与受击后短暂无敌保护，
    /// 避免玩家在轻魂体验中被连续多段伤害瞬间秒杀，并统一对外发出受击与死亡事件。
    /// </summary>
    public sealed class PlayerCombatResilienceController : MonoBehaviour
    {
        private const string ModuleName = nameof(PlayerCombatResilienceController);

        [SerializeField]
        private PlayerControl playerControl;

        [Tooltip("受击后的短暂无敌保护时长（秒），防止同帧或连招瞬杀。")]
        [Min(0f)]
        [SerializeField]
        private float postHitInvulnerabilitySeconds = 0.55f;

        private float invulnerabilityRemainingSeconds;
        private bool isDeathDispatched;

        public bool IsAlive =>
            playerControl != null &&
            playerControl.characterStats != null &&
            playerControl.characterStats.hp > 0;

        public bool IsInvulnerable => invulnerabilityRemainingSeconds > 0f || IsCurrentlyRollingOrEvading();

        public event Action<int, int> PlayerDamaged;
        public event Action PlayerDied;
        public event Action PlayerRestored;

        private void Awake()
        {
            if (playerControl == null)
            {
                playerControl = GetComponent<PlayerControl>();
            }
        }

        private void Update()
        {
            if (invulnerabilityRemainingSeconds > 0f)
            {
                invulnerabilityRemainingSeconds = Mathf.Max(0f, invulnerabilityRemainingSeconds - Time.deltaTime);
            }
        }

        /// <summary>
        /// 统一处理来自敌人的攻击伤害，遵守翻滚无敌帧与受击保护规则。
        /// </summary>
        public bool TryApplyEnemyDamage(CharacterStats attackerStats)
        {
            if (playerControl == null || playerControl.characterStats == null || attackerStats == null)
            {
                return false;
            }

            if (!IsAlive || IsInvulnerable)
            {
                return false;
            }

            int damageAmount = CombatDamageCalculator.CalculateDamage(attackerStats, playerControl.characterStats);
            playerControl.characterStats.hp = Mathf.Max(0, playerControl.characterStats.hp - damageAmount);
            int remainingHealth = playerControl.characterStats.hp;

            invulnerabilityRemainingSeconds = postHitInvulnerabilitySeconds;
            PlayerDamaged?.Invoke(damageAmount, remainingHealth);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"玩家受击 -{damageAmount}，剩余生命={remainingHealth}/{playerControl.characterStats.maxHp}");

            if (remainingHealth <= 0 && !isDeathDispatched)
            {
                isDeathDispatched = true;
                playerControl.OnDie();
                WorldStreamingLogger.LogInfo(ModuleName, "玩家生命归零，触发死亡与掩体重生流程。");
                PlayerDied?.Invoke();
            }

            return true;
        }

        /// <summary>
        /// 在掩体休整或重生后将生命与精力恢复至满值，并重置死亡状态锁。
        /// </summary>
        public void RestoreFullHealthAndEnergy()
        {
            if (playerControl == null || playerControl.characterStats == null)
            {
                return;
            }

            playerControl.characterStats.hp = playerControl.characterStats.maxHp;
            playerControl.characterStats.energy = playerControl.characterStats.maxEnergy;
            invulnerabilityRemainingSeconds = postHitInvulnerabilitySeconds;
            isDeathDispatched = false;

            PlayerRestored?.Invoke();
            WorldStreamingLogger.LogInfo(ModuleName, "玩家已在掩体恢复满生命与满精力。");
        }

        private bool IsCurrentlyRollingOrEvading()
        {
            if (playerControl == null || playerControl.anim == null)
            {
                return false;
            }

            AnimatorStateInfo overrideState = playerControl.anim.GetCurrentAnimatorStateInfo(1);
            return overrideState.IsName(Consts.AnimatorStateNames.ROLLING) ||
                   overrideState.IsName(Consts.AnimatorStateNames.STEP_BACK);
        }
    }
}
