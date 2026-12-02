using System;
using System.Collections;
using System.Collections.Generic;
using FTGameWorld.Coordinates;
using FTGameWorld.Data;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using UnityEngine;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 大世界流式加载集中编排器（Orchestrator）。
    /// 统一调度区块规划、并发限流异步加载、滞回卸载，并与 FloatingOriginOrchestrator 协同同步世界原点。
    /// </summary>
    public sealed class WorldStreamingOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(WorldStreamingOrchestrator);

        [Header("核心配置")]
        [SerializeField]
        private WorldStreamingSettings streamingSettings;

        [SerializeField]
        private WorldChunkCatalog chunkCatalog;

        [Header("协同编排器与追踪目标")]
        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

        [SerializeField]
        private Transform trackedTransform;

        [Header("初始化行为")]
        [SerializeField]
        private bool autoStartOnEnable = true;

        private readonly Dictionary<WorldChunkCoordinate, LoadedChunkHandle> loadedChunkMap =
            new Dictionary<WorldChunkCoordinate, LoadedChunkHandle>();

        private readonly HashSet<WorldChunkCoordinate> loadingCoordinates =
            new HashSet<WorldChunkCoordinate>();

        private readonly HashSet<WorldChunkCoordinate> unloadingCoordinates =
            new HashSet<WorldChunkCoordinate>();

        private readonly ChunkLoadPlanCalculator loadPlanCalculator = new ChunkLoadPlanCalculator();
        private readonly ChunkLoadPlan reusableLoadPlan = new ChunkLoadPlan();
        private readonly BuildSettingsChunkSceneLoader fallbackSceneLoader = new BuildSettingsChunkSceneLoader();

#if FT_GAME_WORLD_ADDRESSABLES
        private readonly AddressableChunkSceneLoader addressableSceneLoader = new AddressableChunkSceneLoader();
#endif

        private ChunkRootPositionSynchronizer rootPositionSynchronizer;
        private bool hasEvaluatedOnce;
        private bool isShuttingDown;

        public WorldStreamingSettings StreamingSettings => streamingSettings;
        public WorldChunkCatalog ChunkCatalog => chunkCatalog;
        public FloatingOriginOrchestrator FloatingOriginOrchestrator => floatingOriginOrchestrator;
        public Transform TrackedTransform => trackedTransform;
        public WorldChunkCoordinate CurrentTrackedChunkCoordinate { get; private set; } = WorldChunkCoordinate.Zero;
        public int LoadedChunkCount => loadedChunkMap.Count;
        public int LoadingChunkCount => loadingCoordinates.Count;
        public int UnloadingChunkCount => unloadingCoordinates.Count;

        public event Action<WorldChunkCoordinate> ChunkLoaded;
        public event Action<WorldChunkCoordinate> ChunkUnloaded;
        public event Action<WorldChunkCoordinate, WorldChunkCoordinate> TrackedChunkChanged;

        private void Awake()
        {
            rootPositionSynchronizer = new ChunkRootPositionSynchronizer(loadedChunkMap);

            if (floatingOriginOrchestrator == null)
            {
                floatingOriginOrchestrator = GetComponent<FloatingOriginOrchestrator>();
            }
        }

        private void OnEnable()
        {
            isShuttingDown = false;

            if (streamingSettings != null)
            {
                WorldStreamingLogger.IsVerboseEnabled = streamingSettings.EnableVerboseLogging;
            }

            if (chunkCatalog != null)
            {
                chunkCatalog.RebuildLookup();
            }

            if (floatingOriginOrchestrator != null)
            {
                floatingOriginOrchestrator.Configure(streamingSettings, trackedTransform);
                floatingOriginOrchestrator.RegisterListener(rootPositionSynchronizer);
            }

            if (autoStartOnEnable)
            {
                ForceEvaluateStreamingNow();
            }
        }

        private void OnDisable()
        {
            isShuttingDown = true;

            if (floatingOriginOrchestrator != null && rootPositionSynchronizer != null)
            {
                floatingOriginOrchestrator.UnregisterListener(rootPositionSynchronizer);
            }
        }

        private void Update()
        {
            if (!ValidateRuntimeDependencies())
            {
                return;
            }

            WorldChunkCoordinate nextTrackedChunk = CalculateCurrentTrackedChunkCoordinate();
            bool chunkChanged = !hasEvaluatedOnce || nextTrackedChunk != CurrentTrackedChunkCoordinate;

            // 当玩家跨块或仍有未满并发槽位的区块待补齐时，重新驱动规划。
            if (chunkChanged || loadingCoordinates.Count < streamingSettings.MaxConcurrentLoads)
            {
                EvaluateStreamingForCenter(nextTrackedChunk, chunkChanged);
            }
        }

        public void SetTrackedTransform(Transform targetTransform)
        {
            trackedTransform = targetTransform;
            floatingOriginOrchestrator?.SetTrackedTransform(targetTransform);
            ForceEvaluateStreamingNow();
        }

        public void ForceEvaluateStreamingNow()
        {
            if (!ValidateRuntimeDependencies())
            {
                return;
            }

            WorldChunkCoordinate centerChunk = CalculateCurrentTrackedChunkCoordinate();
            EvaluateStreamingForCenter(centerChunk, notifyChunkChanged: true);
        }

        public bool IsChunkLoaded(WorldChunkCoordinate coordinate)
        {
            return loadedChunkMap.ContainsKey(coordinate);
        }

        public LogicalWorldPosition GetCurrentLogicalPosition()
        {
            if (trackedTransform == null || streamingSettings == null)
            {
                return new LogicalWorldPosition(0d, 0d, 0d);
            }

            WorldChunkCoordinate originChunk = GetCurrentOriginChunkCoordinate();
            return WorldCoordinateConverter.UnityToLogicalPosition(
                trackedTransform.position,
                originChunk,
                streamingSettings.ChunkSizeMeters);
        }

        private void EvaluateStreamingForCenter(WorldChunkCoordinate centerChunkCoordinate, bool notifyChunkChanged)
        {
            WorldChunkCoordinate previousChunkCoordinate = CurrentTrackedChunkCoordinate;
            CurrentTrackedChunkCoordinate = centerChunkCoordinate;
            hasEvaluatedOnce = true;

            if (notifyChunkChanged && previousChunkCoordinate != centerChunkCoordinate)
            {
                TrackedChunkChanged?.Invoke(previousChunkCoordinate, centerChunkCoordinate);
                WorldStreamingLogger.LogInfo(
                    ModuleName,
                    $"追踪目标跨越区块：{previousChunkCoordinate} -> {centerChunkCoordinate}");
            }

            loadPlanCalculator.CalculatePlan(
                centerChunkCoordinate,
                streamingSettings.LoadRadiusInChunks,
                streamingSettings.UnloadRadiusInChunks,
                chunkCatalog.ContainsChunk,
                loadedChunkMap.Keys,
                loadingCoordinates,
                reusableLoadPlan);

            DispatchPendingUnloads(reusableLoadPlan.ChunksToUnload);
            DispatchPendingLoads(reusableLoadPlan.ChunksToLoad);
        }

        private void DispatchPendingUnloads(List<WorldChunkCoordinate> chunksToUnload)
        {
            for (int index = 0; index < chunksToUnload.Count; index++)
            {
                WorldChunkCoordinate coordinate = chunksToUnload[index];
                if (unloadingCoordinates.Contains(coordinate))
                {
                    continue;
                }

                if (loadedChunkMap.TryGetValue(coordinate, out LoadedChunkHandle handle))
                {
                    StartCoroutine(UnloadChunkCoroutine(handle));
                }
            }
        }

        private void DispatchPendingLoads(List<WorldChunkCoordinate> chunksToLoad)
        {
            for (int index = 0; index < chunksToLoad.Count; index++)
            {
                if (loadingCoordinates.Count >= streamingSettings.MaxConcurrentLoads)
                {
                    break;
                }

                WorldChunkCoordinate coordinate = chunksToLoad[index];
                if (unloadingCoordinates.Contains(coordinate))
                {
                    continue;
                }

                if (!chunkCatalog.TryGetEntry(coordinate, out WorldChunkEntry chunkEntry))
                {
                    continue;
                }

                StartCoroutine(LoadChunkCoroutine(chunkEntry));
            }
        }

        private IEnumerator LoadChunkCoroutine(WorldChunkEntry chunkEntry)
        {
            WorldChunkCoordinate coordinate = chunkEntry.Coordinate;
            loadingCoordinates.Add(coordinate);

            IWorldChunkSceneLoader selectedLoader = SelectSceneLoaderForEntry(chunkEntry);
            LoadedChunkHandle loadedHandle = null;
            string failureReason = null;

            yield return selectedLoader.LoadChunkSceneAsync(
                chunkEntry,
                handle => loadedHandle = handle,
                error => failureReason = error);

            loadingCoordinates.Remove(coordinate);

            if (loadedHandle == null)
            {
                WorldStreamingLogger.LogError(
                    ModuleName,
                    $"区块 {coordinate} 加载失败：{failureReason}");
                yield break;
            }

            // 若在异步加载期间组件已停用，或玩家已经高速跑出卸载半径，则立即卸载避免场景泄漏。
            bool exceededUnloadRadiusDuringLoad =
                coordinate.ChebyshevDistanceTo(CurrentTrackedChunkCoordinate) > streamingSettings.UnloadRadiusInChunks;

            if (isShuttingDown || exceededUnloadRadiusDuringLoad)
            {
                WorldStreamingLogger.LogInfo(
                    ModuleName,
                    $"区块 {coordinate} 加载完成时已超出活跃范围，立即回收卸载。");
                yield return selectedLoader.UnloadChunkSceneAsync(loadedHandle, null, null);
                yield break;
            }

            rootPositionSynchronizer.PositionNewlyLoadedChunk(
                loadedHandle,
                GetCurrentOriginChunkCoordinate(),
                streamingSettings.ChunkSizeMeters);

            loadedChunkMap[coordinate] = loadedHandle;
            Physics.SyncTransforms();

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"区块 {coordinate}（{chunkEntry.RegionDisplayName}）加载完成，当前已加载数量={loadedChunkMap.Count}");

            ChunkLoaded?.Invoke(coordinate);
        }

        private IEnumerator UnloadChunkCoroutine(LoadedChunkHandle chunkHandle)
        {
            WorldChunkCoordinate coordinate = chunkHandle.Coordinate;
            unloadingCoordinates.Add(coordinate);
            loadedChunkMap.Remove(coordinate);

            IWorldChunkSceneLoader selectedLoader = SelectSceneLoaderForHandle(chunkHandle);
            string failureReason = null;

            yield return selectedLoader.UnloadChunkSceneAsync(
                chunkHandle,
                onUnloadCompleted: null,
                onUnloadFailed: error => failureReason = error);

            unloadingCoordinates.Remove(coordinate);

            if (!string.IsNullOrEmpty(failureReason))
            {
                WorldStreamingLogger.LogError(
                    ModuleName,
                    $"区块 {coordinate} 卸载失败：{failureReason}");
                yield break;
            }

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"区块 {coordinate} 已卸载，当前已加载数量={loadedChunkMap.Count}");

            ChunkUnloaded?.Invoke(coordinate);
        }

        private IWorldChunkSceneLoader SelectSceneLoaderForEntry(WorldChunkEntry chunkEntry)
        {
#if FT_GAME_WORLD_ADDRESSABLES
            if (chunkEntry.HasValidAddressableReference)
            {
                return addressableSceneLoader;
            }

            WorldStreamingLogger.LogWarning(
                ModuleName,
                $"区块 {chunkEntry.Coordinate} 未绑定 Addressables 引用，自动回退至 SceneManager 加载。");
#endif
            return fallbackSceneLoader;
        }

        private IWorldChunkSceneLoader SelectSceneLoaderForHandle(LoadedChunkHandle chunkHandle)
        {
#if FT_GAME_WORLD_ADDRESSABLES
            if (chunkHandle.LoadedViaAddressables)
            {
                return addressableSceneLoader;
            }
#endif
            return fallbackSceneLoader;
        }

        private WorldChunkCoordinate CalculateCurrentTrackedChunkCoordinate()
        {
            return WorldCoordinateConverter.UnityPositionToChunkCoordinate(
                trackedTransform.position,
                GetCurrentOriginChunkCoordinate(),
                streamingSettings.ChunkSizeMeters);
        }

        private WorldChunkCoordinate GetCurrentOriginChunkCoordinate()
        {
            return floatingOriginOrchestrator != null
                ? floatingOriginOrchestrator.OriginChunkCoordinate
                : WorldChunkCoordinate.Zero;
        }

        private bool ValidateRuntimeDependencies()
        {
            return streamingSettings != null && chunkCatalog != null && trackedTransform != null;
        }
    }
}
