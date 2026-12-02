using BoxSouls;
using Cinemachine;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEngine;

namespace FeiTuGameWorld.WorldIntegration
{
    /// <summary>
    /// 《废土中的正义》世界组合胶水编排器。
    /// 负责将 BoxSouls 角色控制器与 Cinemachine 相机接入 FTGameWorld 大世界流式和原点漂移系统，
    /// 并在初始区块异步加载完成前稳定角色重力，防止开局掉入虚空。
    /// </summary>
    public sealed class PlayerWorldIntegrationOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(PlayerWorldIntegrationOrchestrator);

        [Header("FTGameWorld 编排器")]
        [SerializeField]
        private WorldStreamingOrchestrator worldStreamingOrchestrator;

        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

        [Header("BoxSouls 玩家与相机")]
        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private CinemachineVirtualCamera playerVirtualCamera;

        [Header("开局防掉落保护")]
        [Tooltip("启用后，在脚下初始区块完成加载前将玩家刚体短暂设为 Kinematic，避免重力导致穿底。")]
        [SerializeField]
        private bool freezePlayerGravityUntilSpawnChunkLoaded = true;

        private bool isWaitingForSpawnChunk;
        private bool originalUseGravity;
        private RigidbodyConstraints originalConstraints;
        private WorldChunkCoordinate spawnChunkCoordinate;

        public bool IsWaitingForSpawnChunk => isWaitingForSpawnChunk;

        private void Awake()
        {
            ResolveMissingSceneReferences();
            BindFloatingOriginAdapters();
        }

        private void OnEnable()
        {
            if (worldStreamingOrchestrator == null || playerControl == null)
            {
                WorldStreamingLogger.LogWarning(
                    ModuleName,
                    "缺少 WorldStreamingOrchestrator 或 PlayerControl 引用，跳过玩家世界绑定。");
                return;
            }

            worldStreamingOrchestrator.ChunkLoaded += HandleChunkLoaded;
            worldStreamingOrchestrator.SetTrackedTransform(playerControl.transform);

            if (freezePlayerGravityUntilSpawnChunkLoaded)
            {
                BeginSpawnStabilityGuardIfNeeded();
            }
        }

        private void OnDisable()
        {
            if (worldStreamingOrchestrator != null)
            {
                worldStreamingOrchestrator.ChunkLoaded -= HandleChunkLoaded;
            }

            RestorePlayerGravityIfFrozen();
        }

        private void ResolveMissingSceneReferences()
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

            if (playerVirtualCamera == null && playerControl != null)
            {
                playerVirtualCamera = playerControl.virtualCamera;
            }
        }

        private void BindFloatingOriginAdapters()
        {
            if (floatingOriginOrchestrator == null)
            {
                return;
            }

            if (playerControl != null)
            {
                RigidbodyFloatingOriginAdapter rigidbodyAdapter =
                    playerControl.GetComponent<RigidbodyFloatingOriginAdapter>();
                if (rigidbodyAdapter == null)
                {
                    rigidbodyAdapter = playerControl.gameObject.AddComponent<RigidbodyFloatingOriginAdapter>();
                }

                rigidbodyAdapter.BindOrchestrator(floatingOriginOrchestrator);
            }

            if (playerVirtualCamera != null)
            {
                CinemachineFloatingOriginAdapter cameraAdapter =
                    playerVirtualCamera.GetComponent<CinemachineFloatingOriginAdapter>();
                if (cameraAdapter == null)
                {
                    cameraAdapter = playerVirtualCamera.gameObject.AddComponent<CinemachineFloatingOriginAdapter>();
                }

                // 相机适配器在 OnEnable 时会自动向场景中的 FloatingOriginOrchestrator 注册。
                if (!cameraAdapter.enabled)
                {
                    cameraAdapter.enabled = true;
                }
            }
        }

        private void BeginSpawnStabilityGuardIfNeeded()
        {
            spawnChunkCoordinate = worldStreamingOrchestrator.CurrentTrackedChunkCoordinate;
            if (worldStreamingOrchestrator.IsChunkLoaded(spawnChunkCoordinate))
            {
                return;
            }

            Rigidbody playerRigidbody = playerControl.rigid != null
                ? playerControl.rigid
                : playerControl.GetComponent<Rigidbody>();

            if (playerRigidbody == null)
            {
                return;
            }

            // 使用关闭重力加冻结位置约束而非 isKinematic，避免与角色控制器写入 Rigidbody.velocity 产生警告。
            originalUseGravity = playerRigidbody.useGravity;
            originalConstraints = playerRigidbody.constraints;
            playerRigidbody.useGravity = false;
            playerRigidbody.constraints = originalConstraints | RigidbodyConstraints.FreezePosition;
            playerRigidbody.velocity = Vector3.zero;
            isWaitingForSpawnChunk = true;

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"等待初始区块 {spawnChunkCoordinate} 加载完成，已临时冻结玩家重力。");
        }

        private void HandleChunkLoaded(WorldChunkCoordinate loadedChunkCoordinate)
        {
            if (!isWaitingForSpawnChunk)
            {
                return;
            }

            if (loadedChunkCoordinate == spawnChunkCoordinate ||
                worldStreamingOrchestrator.IsChunkLoaded(spawnChunkCoordinate))
            {
                RestorePlayerGravityIfFrozen();
                WorldStreamingLogger.LogInfo(
                    ModuleName,
                    $"初始区块 {spawnChunkCoordinate} 就绪，已恢复玩家物理重力。");
            }
        }

        private void RestorePlayerGravityIfFrozen()
        {
            if (!isWaitingForSpawnChunk || playerControl == null)
            {
                isWaitingForSpawnChunk = false;
                return;
            }

            Rigidbody playerRigidbody = playerControl.rigid != null
                ? playerControl.rigid
                : playerControl.GetComponent<Rigidbody>();

            if (playerRigidbody != null)
            {
                playerRigidbody.useGravity = originalUseGravity;
                playerRigidbody.constraints = originalConstraints;
            }

            isWaitingForSpawnChunk = false;
        }
    }
}
