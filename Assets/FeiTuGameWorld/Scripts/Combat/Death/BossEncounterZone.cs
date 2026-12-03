using System;
using BoxSouls;
using FeiTuGameWorld.Combat.Enemies;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Death
{
    /// <summary>
    /// Boss 挑战区域控制器（例如：白河断桥重型巡逻机试炼场）。
    /// 负责判定玩家是否处于 Boss 战上下文，并在玩家选择“重来”时重置 Boss 状态与开战点位，
    /// 选择“蛰伏”时平和解除 Boss 仇恨并结束遭遇战。
    /// </summary>
    public sealed class BossEncounterZone : MonoBehaviour
    {
        private const string ModuleName = nameof(BossEncounterZone);

        [SerializeField]
        private string bossEncounterDisplayName = "白河断桥重型巡逻机";

        [SerializeField]
        private EnemyCombatOrchestrator bossEnemy;

        [Min(4f)]
        [SerializeField]
        private float encounterRadiusMeters = 24f;

        [SerializeField]
        private Vector3 retryEntryLocalOffset = new Vector3(0f, 0.5f, -14f);

        private PlayerControl cachedPlayerControl;
        private Vector3 bossInitialLocalPosition;
        private Quaternion bossInitialLocalRotation;

        public string BossEncounterDisplayName => bossEncounterDisplayName;
        public bool IsEncounterActive { get; private set; }
        public EnemyCombatOrchestrator BossEnemy => bossEnemy;

        public static event Action<BossEncounterZone> AnyBossEncounterStarted;

        private void Awake()
        {
            if (bossEnemy != null)
            {
                bossInitialLocalPosition = bossEnemy.transform.localPosition;
                bossInitialLocalRotation = bossEnemy.transform.localRotation;
            }
        }

        private void Update()
        {
            if (bossEnemy == null || bossEnemy.IsDead)
            {
                IsEncounterActive = false;
                return;
            }

            if (cachedPlayerControl == null)
            {
                cachedPlayerControl = FindObjectOfType<PlayerControl>();
                if (cachedPlayerControl == null)
                {
                    return;
                }
            }

            float horizontalDistance = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(cachedPlayerControl.transform.position.x, 0f, cachedPlayerControl.transform.position.z));

            if (!IsEncounterActive && horizontalDistance <= encounterRadiusMeters)
            {
                IsEncounterActive = true;
                WorldStreamingLogger.LogInfo(ModuleName, $"进入 Boss 挑战区：{bossEncounterDisplayName}");
                AnyBossEncounterStarted?.Invoke(this);
            }
            else if (IsEncounterActive && horizontalDistance > encounterRadiusMeters + 6f)
            {
                IsEncounterActive = false;
            }
        }

        public void ForceEnterEncounterForTesting()
        {
            if (bossEnemy != null && !bossEnemy.IsDead)
            {
                IsEncounterActive = true;
            }
        }

        public LogicalWorldPosition CalculateRetryEntryLogicalPosition()
        {
            Vector3 entryWorldPosition = transform.TransformPoint(retryEntryLocalOffset);
            FloatingOriginOrchestrator floatingOriginOrchestrator = FindObjectOfType<FloatingOriginOrchestrator>();
            WorldStreamingOrchestrator streamingOrchestrator = FindObjectOfType<WorldStreamingOrchestrator>();

            if (floatingOriginOrchestrator != null &&
                streamingOrchestrator != null &&
                streamingOrchestrator.StreamingSettings != null)
            {
                return WorldCoordinateConverter.UnityToLogicalPosition(
                    entryWorldPosition,
                    floatingOriginOrchestrator.OriginChunkCoordinate,
                    streamingOrchestrator.StreamingSettings.ChunkSizeMeters);
            }

            return new LogicalWorldPosition(entryWorldPosition.x, entryWorldPosition.y, entryWorldPosition.z);
        }

        public void ResetBossForRetry()
        {
            if (bossEnemy == null)
            {
                return;
            }

            bossEnemy.gameObject.SetActive(true);
            bossEnemy.transform.localPosition = bossInitialLocalPosition;
            bossEnemy.transform.localRotation = bossInitialLocalRotation;
            bossEnemy.ResetForEncounterRetry();
            IsEncounterActive = true;

            WorldStreamingLogger.LogInfo(ModuleName, $"Boss 战「{bossEncounterDisplayName}」已重置，玩家立即重来。");
        }

        public void AbortEncounterForRetreat()
        {
            if (bossEnemy != null && !bossEnemy.IsDead)
            {
                bossEnemy.transform.localPosition = bossInitialLocalPosition;
                bossEnemy.transform.localRotation = bossInitialLocalRotation;
                bossEnemy.ResetForEncounterRetry();
            }

            IsEncounterActive = false;
            WorldStreamingLogger.LogInfo(ModuleName, $"玩家选择蛰伏，已退出 Boss 战「{bossEncounterDisplayName}」。");
        }
    }
}
