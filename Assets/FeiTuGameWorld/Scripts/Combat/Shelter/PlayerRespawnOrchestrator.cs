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
    /// 玩家死亡与大世界掩体重生集中编排器（Orchestrator）。
    /// 使用双精度逻辑坐标记录激活的掩体位置，确保玩家在任意远端区块死亡并经历多次原点漂移后，
    /// 仍能精准传送回安全掩体、触发目标区块流式刷新并恢复满状态。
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

        [Header("重生配置")]
        [Min(0.05f)]
        [SerializeField]
        private float respawnDelaySeconds = 1.0f;

        private Coroutine activeRespawnCoroutine;

        public bool HasActiveCheckpoint { get; private set; }
        public string ActiveShelterName { get; private set; } = "默认出生点";
        public LogicalWorldPosition ActiveCheckpointLogicalPosition { get; private set; } =
            new LogicalWorldPosition(50d, 0.5d, 50d);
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
            if (activeRespawnCoroutine != null)
            {
                StopCoroutine(activeRespawnCoroutine);
                activeRespawnCoroutine = null;
            }

            ExecuteRespawnToActiveShelter();
        }

        private void HandlePlayerDied()
        {
            if (activeRespawnCoroutine != null)
            {
                return;
            }

            activeRespawnCoroutine = StartCoroutine(RespawnAfterDelayCoroutine());
        }

        private IEnumerator RespawnAfterDelayCoroutine()
        {
            yield return new WaitForSeconds(respawnDelaySeconds);
            activeRespawnCoroutine = null;
            ExecuteRespawnToActiveShelter();
        }

        private void ExecuteRespawnToActiveShelter()
        {
            if (playerControl == null)
            {
                return;
            }

            Vector3 targetUnityPosition = ResolveTargetUnityRespawnPosition();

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
                $"玩家第 {TotalRespawnCount} 次重生完成：回到 {ActiveShelterName}（逻辑坐标={ActiveCheckpointLogicalPosition}）。");

            PlayerRespawned?.Invoke(ActiveCheckpointLogicalPosition);
        }

        private Vector3 ResolveTargetUnityRespawnPosition()
        {
            if (floatingOriginOrchestrator != null &&
                worldStreamingOrchestrator != null &&
                worldStreamingOrchestrator.StreamingSettings != null)
            {
                return WorldCoordinateConverter.LogicalToUnityPosition(
                    ActiveCheckpointLogicalPosition,
                    floatingOriginOrchestrator.OriginChunkCoordinate,
                    worldStreamingOrchestrator.StreamingSettings.ChunkSizeMeters);
            }

            return new Vector3(
                (float)ActiveCheckpointLogicalPosition.LogicalX,
                (float)ActiveCheckpointLogicalPosition.LogicalY,
                (float)ActiveCheckpointLogicalPosition.LogicalZ);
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
