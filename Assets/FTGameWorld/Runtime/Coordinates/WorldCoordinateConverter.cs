using System;
using UnityEngine;

namespace FTGameWorld.Coordinates
{
    /// <summary>
    /// 双坐标模型纯数学换算工具。
    /// 规定每个区块占据 [chunkX * chunkSize, (chunkX + 1) * chunkSize) 区间，
    /// 且原点平移始终为区块尺寸的整数倍，以彻底消除长期漂移累积误差。
    /// </summary>
    public static class WorldCoordinateConverter
    {
        /// <summary>
        /// 将当前 Unity 场景坐标转换为不受原点漂移影响的双精度逻辑坐标。
        /// </summary>
        public static LogicalWorldPosition UnityToLogicalPosition(
            Vector3 unityPosition,
            WorldChunkCoordinate originChunkCoordinate,
            float chunkSizeMeters)
        {
            ValidateChunkSize(chunkSizeMeters);

            double originOffsetX = originChunkCoordinate.ChunkX * (double)chunkSizeMeters;
            double originOffsetZ = originChunkCoordinate.ChunkZ * (double)chunkSizeMeters;

            return new LogicalWorldPosition(
                originOffsetX + unityPosition.x,
                unityPosition.y,
                originOffsetZ + unityPosition.z);
        }

        /// <summary>
        /// 将双精度逻辑坐标转换回当前原点坐标系下的 Unity 场景坐标。
        /// </summary>
        public static Vector3 LogicalToUnityPosition(
            LogicalWorldPosition logicalPosition,
            WorldChunkCoordinate originChunkCoordinate,
            float chunkSizeMeters)
        {
            ValidateChunkSize(chunkSizeMeters);

            double originOffsetX = originChunkCoordinate.ChunkX * (double)chunkSizeMeters;
            double originOffsetZ = originChunkCoordinate.ChunkZ * (double)chunkSizeMeters;

            return new Vector3(
                (float)(logicalPosition.LogicalX - originOffsetX),
                (float)logicalPosition.LogicalY,
                (float)(logicalPosition.LogicalZ - originOffsetZ));
        }

        /// <summary>
        /// 根据双精度逻辑坐标计算其所属的区块整数坐标。
        /// 使用 Math.Floor 而非截断取整，确保负坐标区域（例如 -10m 属于区块 -1）与正坐标无缝衔接。
        /// </summary>
        public static WorldChunkCoordinate LogicalPositionToChunkCoordinate(
            LogicalWorldPosition logicalPosition,
            float chunkSizeMeters)
        {
            ValidateChunkSize(chunkSizeMeters);

            int chunkX = (int)Math.Floor(logicalPosition.LogicalX / chunkSizeMeters);
            int chunkZ = (int)Math.Floor(logicalPosition.LogicalZ / chunkSizeMeters);
            return new WorldChunkCoordinate(chunkX, chunkZ);
        }

        /// <summary>
        /// 直接由当前 Unity 场景坐标和当前原点区块算出所属逻辑区块。
        /// </summary>
        public static WorldChunkCoordinate UnityPositionToChunkCoordinate(
            Vector3 unityPosition,
            WorldChunkCoordinate originChunkCoordinate,
            float chunkSizeMeters)
        {
            LogicalWorldPosition logicalPosition = UnityToLogicalPosition(
                unityPosition,
                originChunkCoordinate,
                chunkSizeMeters);

            return LogicalPositionToChunkCoordinate(logicalPosition, chunkSizeMeters);
        }

        /// <summary>
        /// 计算某个逻辑区块的根物体在当前 Unity 坐标系下应当摆放的位置。
        /// </summary>
        public static Vector3 CalculateChunkRootUnityPosition(
            WorldChunkCoordinate targetChunkCoordinate,
            WorldChunkCoordinate originChunkCoordinate,
            float chunkSizeMeters)
        {
            ValidateChunkSize(chunkSizeMeters);

            WorldChunkCoordinate relativeChunkCoordinate = targetChunkCoordinate - originChunkCoordinate;
            return new Vector3(
                relativeChunkCoordinate.ChunkX * chunkSizeMeters,
                0f,
                relativeChunkCoordinate.ChunkZ * chunkSizeMeters);
        }

        /// <summary>
        /// 计算是否需要触发整格原点漂移，以及需要推进的整数区块步数。
        /// 结合“整块阈值 + 滞回缓冲距离”和 RoundToInt 整格步长，
        /// 既保证平移量严格为 chunkSizeMeters 整数倍，又彻底避免在区块边界反复来回平移。
        /// </summary>
        public static bool TryCalculateOriginShiftInChunks(
            Vector3 trackedUnityPosition,
            float chunkSizeMeters,
            int thresholdChunks,
            float hysteresisMeters,
            out WorldChunkCoordinate originDeltaChunks)
        {
            ValidateChunkSize(chunkSizeMeters);

            int clampedThresholdChunks = Mathf.Max(1, thresholdChunks);
            float clampedHysteresisMeters = Mathf.Max(0f, hysteresisMeters);
            float triggerDistanceMeters = (clampedThresholdChunks * chunkSizeMeters) + clampedHysteresisMeters;

            bool exceedsX = Mathf.Abs(trackedUnityPosition.x) >= triggerDistanceMeters;
            bool exceedsZ = Mathf.Abs(trackedUnityPosition.z) >= triggerDistanceMeters;

            if (!exceedsX && !exceedsZ)
            {
                originDeltaChunks = WorldChunkCoordinate.Zero;
                return false;
            }

            int shiftChunksX = exceedsX ? Mathf.RoundToInt(trackedUnityPosition.x / chunkSizeMeters) : 0;
            int shiftChunksZ = exceedsZ ? Mathf.RoundToInt(trackedUnityPosition.z / chunkSizeMeters) : 0;

            if (shiftChunksX == 0 && shiftChunksZ == 0)
            {
                originDeltaChunks = WorldChunkCoordinate.Zero;
                return false;
            }

            originDeltaChunks = new WorldChunkCoordinate(shiftChunksX, shiftChunksZ);
            return true;
        }

        /// <summary>
        /// 根据原点推进的整数区块步数，换算出施加在场景物体上的精确平移向量（反向拉回原点）。
        /// </summary>
        public static Vector3 CalculateWorldShiftDelta(
            WorldChunkCoordinate originDeltaChunks,
            float chunkSizeMeters)
        {
            ValidateChunkSize(chunkSizeMeters);

            return new Vector3(
                -originDeltaChunks.ChunkX * chunkSizeMeters,
                0f,
                -originDeltaChunks.ChunkZ * chunkSizeMeters);
        }

        private static void ValidateChunkSize(float chunkSizeMeters)
        {
            if (chunkSizeMeters <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(chunkSizeMeters),
                    chunkSizeMeters,
                    "区块尺寸必须大于 0 米。");
            }
        }
    }
}
