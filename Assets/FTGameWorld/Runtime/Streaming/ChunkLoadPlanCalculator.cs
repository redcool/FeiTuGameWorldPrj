using System;
using System.Collections.Generic;
using FTGameWorld.Coordinates;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 单次流式规划结果：待加载列表（按由近及远排序）与待卸载列表。
    /// </summary>
    public sealed class ChunkLoadPlan
    {
        public List<WorldChunkCoordinate> ChunksToLoad { get; } = new List<WorldChunkCoordinate>();
        public List<WorldChunkCoordinate> ChunksToUnload { get; } = new List<WorldChunkCoordinate>();

        public void Clear()
        {
            ChunksToLoad.Clear();
            ChunksToUnload.Clear();
        }
    }

    /// <summary>
    /// 纯算法流式加载规划器（无 Unity 场景副作用，便于 EditMode 单元测试）。
    /// 使用滞回区间（loadRadius <= unloadRadius）避免玩家在区块边界来回徘徊时反复加载卸载。
    /// </summary>
    public sealed class ChunkLoadPlanCalculator
    {
        public void CalculatePlan(
            WorldChunkCoordinate centerChunkCoordinate,
            int loadRadiusInChunks,
            int unloadRadiusInChunks,
            Predicate<WorldChunkCoordinate> isChunkRegistered,
            ICollection<WorldChunkCoordinate> loadedCoordinates,
            ICollection<WorldChunkCoordinate> loadingCoordinates,
            ChunkLoadPlan outputPlan)
        {
            if (isChunkRegistered == null)
            {
                throw new ArgumentNullException(nameof(isChunkRegistered));
            }

            if (outputPlan == null)
            {
                throw new ArgumentNullException(nameof(outputPlan));
            }

            outputPlan.Clear();

            int clampedLoadRadius = Math.Max(0, loadRadiusInChunks);
            int clampedUnloadRadius = Math.Max(clampedLoadRadius, unloadRadiusInChunks);

            CollectChunksToLoad(
                centerChunkCoordinate,
                clampedLoadRadius,
                isChunkRegistered,
                loadedCoordinates,
                loadingCoordinates,
                outputPlan.ChunksToLoad);

            CollectChunksToUnload(
                centerChunkCoordinate,
                clampedUnloadRadius,
                loadedCoordinates,
                outputPlan.ChunksToUnload);
        }

        private static void CollectChunksToLoad(
            WorldChunkCoordinate centerChunkCoordinate,
            int loadRadiusInChunks,
            Predicate<WorldChunkCoordinate> isChunkRegistered,
            ICollection<WorldChunkCoordinate> loadedCoordinates,
            ICollection<WorldChunkCoordinate> loadingCoordinates,
            List<WorldChunkCoordinate> chunksToLoad)
        {
            for (int offsetX = -loadRadiusInChunks; offsetX <= loadRadiusInChunks; offsetX++)
            {
                for (int offsetZ = -loadRadiusInChunks; offsetZ <= loadRadiusInChunks; offsetZ++)
                {
                    WorldChunkCoordinate candidateCoordinate = new WorldChunkCoordinate(
                        centerChunkCoordinate.ChunkX + offsetX,
                        centerChunkCoordinate.ChunkZ + offsetZ);

                    if (!isChunkRegistered(candidateCoordinate))
                    {
                        continue;
                    }

                    if (loadedCoordinates.Contains(candidateCoordinate) ||
                        loadingCoordinates.Contains(candidateCoordinate))
                    {
                        continue;
                    }

                    chunksToLoad.Add(candidateCoordinate);
                }
            }

            // 按离玩家由近及远排序，确保脚下地块永远最先加载，防止角色掉入虚空。
            chunksToLoad.Sort((leftCoordinate, rightCoordinate) =>
            {
                int leftDistance = leftCoordinate.SquaredDistanceTo(centerChunkCoordinate);
                int rightDistance = rightCoordinate.SquaredDistanceTo(centerChunkCoordinate);
                return leftDistance.CompareTo(rightDistance);
            });
        }

        private static void CollectChunksToUnload(
            WorldChunkCoordinate centerChunkCoordinate,
            int unloadRadiusInChunks,
            ICollection<WorldChunkCoordinate> loadedCoordinates,
            List<WorldChunkCoordinate> chunksToUnload)
        {
            foreach (WorldChunkCoordinate loadedCoordinate in loadedCoordinates)
            {
                int distanceInChunks = loadedCoordinate.ChebyshevDistanceTo(centerChunkCoordinate);
                if (distanceInChunks > unloadRadiusInChunks)
                {
                    chunksToUnload.Add(loadedCoordinate);
                }
            }
        }
    }
}
