using System;
using System.Collections;
using BoxSouls;
using FeiTuGameWorld.Combat.Player;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Shelter
{
    /// <summary>
    /// 玩家传送、原地复活与大世界掩体重生执行编排器（Orchestrator）。
    /// 当场景挂载了 DeathDecisionOrchestrator 时，由决策编排器接管玩家选项并调用本类执行具体落位与恢复；
    /// 使用双精度逻辑坐标记录掩体位置，确保跨多次原点漂移仍能精准传送。
    /// </summary>
    public sealed class PlayerRespawnOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(PlayerRespawnOrchestrator);

        [Header("核心依赖编排器")]
        [SerializeField]
        private WorldStreamingOrchestrator worldStreamingOrchestrator;

        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

        [Header("玩家引用")]
        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private PlayerCombatResilienceController playerCombatResilience;

        [Header("重生行为")]
        [Tooltip("启用交互式双模式死亡弹窗（DeathDecisionOrchestrator）时应设为 false，由玩家自主选择重来/蛰伏/高熵合金复活/回基地。")]
        [SerializeField]
        private bool autoRespawnOnDeath = false;

        [Min(0.05f)]
        [SerializeField]
        private float respawnDelaySeconds = 1.0f;

        private Coroutine activeRespawnCoroutine;

        public bool HasActiveCheckpoint { get; private set; }
        public string ActiveShelterName { get; private set; } = "03 号掩体安全点";
        public LogicalWorldPosition ActiveCheckpointLogicalPosition { get; private set; } =
            new LogicalWorldPosition(50d, 0.5d, 55.8d);
        public int TotalRespawnCount { get; private set; }

        public event Action<LogicalWorldPosition> PlayerRespawned;

        private void Awake()
        {
            ResolveMissingReferences();
        }

        private void OnEnable()
        {
            ResolveMissingReferences();

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDied -= HandlePlayerDied;
            }
        }

        public void SetAutoRespawnOnDeath(bool enabled)
        {
            autoRespawnOnDeath = enabled;
        }

        public void SetRespawnDelaySeconds(float delaySeconds)
        {
            respawnDelaySeconds = Mathf.Max(0.05f, delaySeconds);
        }

        public void SetActiveShelterCheckpoint(string shelterDisplayName, LogicalWorldPosition logicalPosition)
        {
            ActiveShelterName = shelterDisplayName;
            ActiveCheckpointLogicalPosition = logicalPosition;
            HasActiveCheckpoint = true;

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"已激活重生掩体：{shelterDisplayName}，逻辑坐标={logicalPosition}");
        }

        public void TriggerImmediateRespawnNow()
        {
            RespawnAtActiveShelterNow();
        }

        /// <summary>
        /// 回基地/安全掩体复活（用于“回基地复活”与 Boss 战“蛰伏”选项）。
        /// </summary>
        public void RespawnAtActiveShelterNow()
        {
            RespawnAtLogicalPositionNow(ActiveCheckpointLogicalPosition, ActiveShelterName);
        }

        /// <summary>
        /// 传送至任意双精度逻辑坐标并恢复满状态（用于 Boss 战“重来”回到开战点位）。
        /// </summary>
        public void RespawnAtLogicalPositionNow(LogicalWorldPosition targetLogicalPosition, string destinationLabel)
        {
            CancelPendingAutoRespawn();

            if (playerControl == null)
            {
                return;
            }

            Vector3 targetUnityPosition = ResolveTargetUnityPosition(targetLogicalPosition);

            Rigidbody playerRigidbody = playerControl.rigid != null
                ? playerControl.rigid
                : playerControl.GetComponent<Rigidbody>();

            if (playerRigidbody != null)
            {
                playerRigidbody.velocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
                playerRigidbody.position = targetUnityPosition;
            }

            playerControl.transform.position = targetUnityPosition;
            Physics.SyncTransforms();

            floatingOriginOrchestrator?.EvaluateAndExecuteShiftIfNeeded();
            worldStreamingOrchestrator?.ForceEvaluateStreamingNow();
            playerCombatResilience?.RestoreFullHealthAndEnergy();

            TotalRespawnCount++;
            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"玩家第 {TotalRespawnCount} 次重生完成：落点 {destinationLabel}（逻辑坐标={targetLogicalPosition}）。");

            PlayerRespawned?.Invoke(targetLogicalPosition);
        }

        /// <summary>
        /// 野外驾驶机甲消耗高熵合金原地复活（保持当前逻辑坐标不变，满状态重返战斗）。
        /// </summary>
        public void ReviveOnSpotNow()
        {
            CancelPendingAutoRespawn();

            if (playerControl == null)
            {
                return;
            }

            Rigidbody playerRigidbody = playerControl.rigid != null
                ? playerControl.rigid
                : playerControl.GetComponent<Rigidbody>();

            if (playerRigidbody != null)
            {
                playerRigidbody.velocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }

            playerCombatResilience?.RestoreFullHealthAndEnergy();
            TotalRespawnCount++;

            LogicalWorldPosition currentLogicalPosition = worldStreamingOrchestrator != null
                ? worldStreamingOrchestrator.GetCurrentLogicalPosition()
                : new LogicalWorldPosition(
                    playerControl.transform.position.x,
                    playerControl.transform.position.y,
                    playerControl.transform.position.z);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"玩家第 {TotalRespawnCount} 次复活完成：机甲应急回路原地复活（逻辑坐标={currentLogicalPosition}）。");

            PlayerRespawned?.Invoke(currentLogicalPosition);
        }

        private void HandlePlayerDied()
        {
            if (!autoRespawnOnDeath || activeRespawnCoroutine != null)
            {
                return;
            }

            activeRespawnCoroutine = StartCoroutine(RespawnAfterDelayCoroutine());
        }

        private IEnumerator RespawnAfterDelayCoroutine()
        {
            yield return new WaitForSeconds(respawnDelaySeconds);
            activeRespawnCoroutine = null;
            RespawnAtActiveShelterNow();
        }

        private void CancelPendingAutoRespawn()
        {
            if (activeRespawnCoroutine != null)
            {
                StopCoroutine(activeRespawnCoroutine);
                activeRespawnCoroutine = null;
            }
        }

        private Vector3 ResolveTargetUnityPosition(LogicalWorldPosition targetLogicalPosition)
        {
            if (floatingOriginOrchestrator != null &&
                worldStreamingOrchestrator != null &&
                worldStreamingOrchestrator.StreamingSettings != null)
            {
                return WorldCoordinateConverter.LogicalToUnityPosition(
                    targetLogicalPosition,
                    floatingOriginOrchestrator.OriginChunkCoordinate,
                    worldStreamingOrchestrator.StreamingSettings.ChunkSizeMeters);
            }

            return new Vector3(
                (float)targetLogicalPosition.LogicalX,
                (float)targetLogicalPosition.LogicalY,
                (float)targetLogicalPosition.LogicalZ);
        }

        private void ResolveMissingReferences()
        {
            if (worldStreamingOrchestrator == null)
            {
                worldStreamingOrchestrator = GetComponent<WorldStreamingOrchestrator>();
            }

            if (floatingOriginOrchestrator == null)
            {
                floatingOriginOrchestrator = GetComponent<FloatingOriginOrchestrator>();
            }

            if (playerControl == null)
            {
                playerControl = FindObjectOfType<PlayerControl>();
            }

            if (playerCombatResilience == null && playerControl != null)
            {
                playerCombatResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            }
        }
    }
}
