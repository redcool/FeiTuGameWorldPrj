using System.Collections.Generic;
using FTGameWorld.Coordinates;
using FTGameWorld.FloatingOrigin;
using UnityEngine;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 区块场景根物体坐标同步器。
    /// 约定每个区块场景在编辑时均位于本地原点 [0, chunkSize)，
    /// 运行时由本类统一根据当前原点区块摆放新加载的场景，并在原点漂移时第一优先级同步平移所有已加载区块。
    /// </summary>
    public sealed class ChunkRootPositionSynchronizer : IFloatingOriginShiftListener
    {
        private readonly Dictionary<WorldChunkCoordinate, LoadedChunkHandle> loadedChunkMap;
        private readonly List<GameObject> rootObjectBuffer = new List<GameObject>(16);

        public FloatingOriginShiftPhase ShiftPhase => FloatingOriginShiftPhase.SceneGeometry;

        public ChunkRootPositionSynchronizer(Dictionary<WorldChunkCoordinate, LoadedChunkHandle> loadedChunkMap)
        {
            this.loadedChunkMap = loadedChunkMap;
        }

        /// <summary>
        /// 将刚加载完成的区块场景根物体移动到相对于当前世界原点的正确位置。
        /// 即使在异步加载期间发生了原点漂移，这里读取最新 originChunkCoordinate 仍可确保零错位。
        /// </summary>
        public void PositionNewlyLoadedChunk(
            LoadedChunkHandle chunkHandle,
            WorldChunkCoordinate currentOriginChunkCoordinate,
            float chunkSizeMeters)
        {
            if (chunkHandle == null || !chunkHandle.LoadedScene.IsValid() || !chunkHandle.LoadedScene.isLoaded)
            {
                return;
            }

            Vector3 targetOffset = WorldCoordinateConverter.CalculateChunkRootUnityPosition(
                chunkHandle.Coordinate,
                currentOriginChunkCoordinate,
                chunkSizeMeters);

            PlaceAndActivateNewlyLoadedSceneRoots(chunkHandle, targetOffset);
        }

        private void PlaceAndActivateNewlyLoadedSceneRoots(LoadedChunkHandle chunkHandle, Vector3 targetWorldPosition)
        {
            if (chunkHandle == null || !chunkHandle.LoadedScene.IsValid() || !chunkHandle.LoadedScene.isLoaded)
            {
                return;
            }

            rootObjectBuffer.Clear();
            chunkHandle.LoadedScene.GetRootGameObjects(rootObjectBuffer);

            for (int rootIndex = 0; rootIndex < rootObjectBuffer.Count; rootIndex++)
            {
                GameObject rootObject = rootObjectBuffer[rootIndex];
                if (rootObject != null)
                {
                    rootObject.transform.position = targetWorldPosition;
                    if (!rootObject.activeSelf)
                    {
                        rootObject.SetActive(true);
                    }
                }
            }
        }

        public void OnFloatingOriginShift(Vector3 worldShiftDelta, WorldChunkCoordinate newOriginChunkCoordinate)
        {
            foreach (KeyValuePair<WorldChunkCoordinate, LoadedChunkHandle> pair in loadedChunkMap)
            {
                ShiftSceneRoots(pair.Value, worldShiftDelta);
            }
        }

        private void ShiftSceneRoots(LoadedChunkHandle chunkHandle, Vector3 deltaPosition)
        {
            if (deltaPosition == Vector3.zero)
            {
                return;
            }

            if (chunkHandle == null || !chunkHandle.LoadedScene.IsValid() || !chunkHandle.LoadedScene.isLoaded)
            {
                return;
            }

            rootObjectBuffer.Clear();
            chunkHandle.LoadedScene.GetRootGameObjects(rootObjectBuffer);

            for (int rootIndex = 0; rootIndex < rootObjectBuffer.Count; rootIndex++)
            {
                GameObject rootObject = rootObjectBuffer[rootIndex];
                if (rootObject != null)
                {
                    rootObject.transform.position += deltaPosition;
                }
            }
        }
    }
}
