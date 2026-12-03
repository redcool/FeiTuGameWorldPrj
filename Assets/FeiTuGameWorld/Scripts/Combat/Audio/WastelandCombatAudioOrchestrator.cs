using System;
using System.Collections.Generic;
using BoxSouls;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Shelter;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Audio
{
    /// <summary>
    /// 《废土中的正义》程序化战斗与探索音效集中编排器（Orchestrator）。
    /// 统一监听玩家挥刀/翻滚/受击/死亡/重生、敌人命中/击毁、搜刮物资箱与 Boss 遭遇战事件，
    /// 播放由 ProceduralAudioWaveformSynthesizer 实时合成的 AudioClip，零外部音频文件依赖。
    /// </summary>
    public sealed class WastelandCombatAudioOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(WastelandCombatAudioOrchestrator);

        [Header("核心事件源引用")]
        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private PlayerCombatResilienceController playerCombatResilience;

        [SerializeField]
        private PlayerRespawnOrchestrator playerRespawnOrchestrator;

        [Header("全局音量控制")]
        [Range(0f, 1f)]
        [SerializeField]
        private float masterVolume = 0.72f;

        private readonly Dictionary<ProceduralAudioCueType, AudioClip> cachedClips =
            new Dictionary<ProceduralAudioCueType, AudioClip>();

        private AudioSource oneShotAudioSource;
        private int lastOverrideStateHash;
        private float swingAudioCooldownSeconds;
        private float rollAudioCooldownSeconds;

        public int TotalPlayedSoundCount { get; private set; }
        public ProceduralAudioCueType LastPlayedCue { get; private set; } = ProceduralAudioCueType.None;
        public int SynthesizedClipCount => cachedClips.Count;

        private void Awake()
        {
            ResolveMissingReferences();
            EnsureAudioSource();
            PrewarmProceduralClips();
        }

        private void OnEnable()
        {
            ResolveMissingReferences();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            foreach (KeyValuePair<ProceduralAudioCueType, AudioClip> entry in cachedClips)
            {
                if (entry.Value != null)
                {
                    Destroy(entry.Value);
                }
            }

            cachedClips.Clear();
        }

        private void Update()
        {
            if (swingAudioCooldownSeconds > 0f)
            {
                swingAudioCooldownSeconds = Mathf.Max(0f, swingAudioCooldownSeconds - Time.deltaTime);
            }

            if (rollAudioCooldownSeconds > 0f)
            {
                rollAudioCooldownSeconds = Mathf.Max(0f, rollAudioCooldownSeconds - Time.deltaTime);
            }

            PollPlayerActionStateAudio();
        }

        public void PlayCue(ProceduralAudioCueType cueType, float volumeScale = 1f)
        {
            if (cueType == ProceduralAudioCueType.None)
            {
                return;
            }

            EnsureAudioSource();
            if (!cachedClips.TryGetValue(cueType, out AudioClip clip) || clip == null)
            {
                clip = ProceduralAudioWaveformSynthesizer.CreateAudioClip(cueType);
                if (clip != null)
                {
                    cachedClips[cueType] = clip;
                }
            }

            LastPlayedCue = cueType;
            TotalPlayedSoundCount++;

            if (clip != null && oneShotAudioSource != null)
            {
                oneShotAudioSource.PlayOneShot(clip, Mathf.Clamp01(masterVolume * volumeScale));
            }
        }

        private void PrewarmProceduralClips()
        {
            ProceduralAudioCueType[] allCues =
            {
                ProceduralAudioCueType.WeaponSwing,
                ProceduralAudioCueType.EnemyHitMetal,
                ProceduralAudioCueType.EnemyKilled,
                ProceduralAudioCueType.PlayerDamaged,
                ProceduralAudioCueType.PlayerRoll,
                ProceduralAudioCueType.ScavengeLoot,
                ProceduralAudioCueType.PlayerDeath,
                ProceduralAudioCueType.PlayerRevive,
                ProceduralAudioCueType.BossEncounterStart
            };

            for (int index = 0; index < allCues.Length; index++)
            {
                ProceduralAudioCueType cue = allCues[index];
                if (!cachedClips.ContainsKey(cue))
                {
                    AudioClip synthesizedClip = ProceduralAudioWaveformSynthesizer.CreateAudioClip(cue);
                    if (synthesizedClip != null)
                    {
                        cachedClips[cue] = synthesizedClip;
                    }
                }
            }

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"程序化音效编排器已就绪，预合成 {cachedClips.Count} 条废土战斗/搜刮 AudioClip。");
        }

        private void SubscribeEvents()
        {
            EnemyCombatOrchestrator.AnyEnemyDamaged += HandleAnyEnemyDamaged;
            EnemyCombatOrchestrator.AnyEnemyDied += HandleAnyEnemyDied;
            WastelandScavengeNode.AnyNodeScavenged += HandleAnyNodeScavenged;
            BossEncounterZone.AnyBossEncounterStarted += HandleAnyBossEncounterStarted;

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged += HandlePlayerDamaged;
                playerCombatResilience.PlayerDied += HandlePlayerDied;
            }

            if (playerRespawnOrchestrator != null)
            {
                playerRespawnOrchestrator.PlayerRespawned += HandlePlayerRespawned;
            }
        }

        private void UnsubscribeEvents()
        {
            EnemyCombatOrchestrator.AnyEnemyDamaged -= HandleAnyEnemyDamaged;
            EnemyCombatOrchestrator.AnyEnemyDied -= HandleAnyEnemyDied;
            WastelandScavengeNode.AnyNodeScavenged -= HandleAnyNodeScavenged;
            BossEncounterZone.AnyBossEncounterStarted -= HandleAnyBossEncounterStarted;

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged -= HandlePlayerDamaged;
                playerCombatResilience.PlayerDied -= HandlePlayerDied;
            }

            if (playerRespawnOrchestrator != null)
            {
                playerRespawnOrchestrator.PlayerRespawned -= HandlePlayerRespawned;
            }
        }

        private void HandleAnyEnemyDamaged(EnemyCombatOrchestrator enemy, int damageAmount)
        {
            PlayCue(ProceduralAudioCueType.EnemyHitMetal, volumeScale: 1.0f);
        }

        private void HandleAnyEnemyDied(EnemyCombatOrchestrator enemy)
        {
            PlayCue(ProceduralAudioCueType.EnemyKilled, volumeScale: 1.05f);
        }

        private void HandleAnyNodeScavenged(WastelandScavengeNode node, int alloyReward)
        {
            PlayCue(ProceduralAudioCueType.ScavengeLoot, volumeScale: 1.0f);
        }

        private void HandleAnyBossEncounterStarted(BossEncounterZone bossZone)
        {
            PlayCue(ProceduralAudioCueType.BossEncounterStart, volumeScale: 0.95f);
        }

        private void HandlePlayerDamaged(int damageAmount, int remainingHealth)
        {
            PlayCue(ProceduralAudioCueType.PlayerDamaged, volumeScale: 1.0f);
        }

        private void HandlePlayerDied()
        {
            PlayCue(ProceduralAudioCueType.PlayerDeath, volumeScale: 0.95f);
        }

        private void HandlePlayerRespawned(LogicalWorldPosition respawnLogicalPosition)
        {
            PlayCue(ProceduralAudioCueType.PlayerRevive, volumeScale: 0.9f);
        }

        private void PollPlayerActionStateAudio()
        {
            if (playerControl == null || playerControl.anim == null || playerControl.anim.layerCount <= 1)
            {
                return;
            }

            AnimatorStateInfo overrideState = playerControl.anim.GetCurrentAnimatorStateInfo(1);
            int currentStateHash = overrideState.shortNameHash;
            if (currentStateHash == lastOverrideStateHash)
            {
                return;
            }

            lastOverrideStateHash = currentStateHash;

            if ((overrideState.IsName(Consts.AnimatorStateNames.ROLLING) ||
                 overrideState.IsName(Consts.AnimatorStateNames.STEP_BACK)) &&
                rollAudioCooldownSeconds <= 0f)
            {
                rollAudioCooldownSeconds = 0.25f;
                PlayCue(ProceduralAudioCueType.PlayerRoll, volumeScale: 0.78f);
                return;
            }

            if (IsWeaponAttackAnimatorState(overrideState) && swingAudioCooldownSeconds <= 0f)
            {
                swingAudioCooldownSeconds = 0.22f;
                PlayCue(ProceduralAudioCueType.WeaponSwing, volumeScale: 0.85f);
            }
        }

        private static bool IsWeaponAttackAnimatorState(AnimatorStateInfo overrideState)
        {
            return overrideState.IsName(Consts.AnimatorStateNames.OH_ATTACK1) ||
                   overrideState.IsName(Consts.AnimatorStateNames.OH_ATTACK2) ||
                   overrideState.IsName(Consts.AnimatorStateNames.OH_ATTACK3) ||
                   overrideState.IsName(Consts.AnimatorStateNames.TH_ATTACK1) ||
                   overrideState.IsName(Consts.AnimatorStateNames.TH_ATTACK2) ||
                   overrideState.IsName(Consts.AnimatorStateNameComposition.GetAttackName(false, true, 1)) ||
                   overrideState.IsName(Consts.AnimatorStateNameComposition.GetAttackName(false, true, 2)) ||
                   overrideState.IsName(Consts.AnimatorStateNameComposition.GetAttackName(false, true, 3));
        }

        private void EnsureAudioSource()
        {
            if (oneShotAudioSource != null)
            {
                return;
            }

            oneShotAudioSource = GetComponent<AudioSource>();
            if (oneShotAudioSource == null)
            {
                oneShotAudioSource = gameObject.AddComponent<AudioSource>();
            }

            oneShotAudioSource.playOnAwake = false;
            oneShotAudioSource.loop = false;
            oneShotAudioSource.spatialBlend = 0f;
        }

        private void ResolveMissingReferences()
        {
            if (playerControl == null)
            {
                playerControl = FindObjectOfType<PlayerControl>();
            }

            if (playerCombatResilience == null && playerControl != null)
            {
                playerCombatResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            }

            if (playerRespawnOrchestrator == null)
            {
                playerRespawnOrchestrator = GetComponent<PlayerRespawnOrchestrator>();
            }
        }
    }
}
