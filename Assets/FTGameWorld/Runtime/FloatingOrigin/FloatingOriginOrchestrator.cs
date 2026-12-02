using System;
using System.Collections.Generic;
using FTGameWorld.Coordinates;
using FTGameWorld.Data;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FTGameWorld.FloatingOrigin
{
    /// <summary>
    /// 原点漂移集中编排器（Orchestrator）。
    /// 负责监测追踪目标的相对偏移，在越过整块阈值时按固定阶段顺序原子平移整个世界，
    /// 严禁各业务脚本私自互相调用平移逻辑。
    /// </summary>
    public sealed class FloatingOriginOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(FloatingOriginOrchestrator);

        [Header("配置与追踪目标")]
        [SerializeField]
        private WorldStreamingSettings streamingSettings;

        [SerializeField]
        private Transform trackedTransform;

        private readonly List<IFloatingOriginShiftListener> registeredListeners = new List<IFloatingOriginShiftListener>();
        private readonly List<IFloatingOriginShiftListener> executionBuffer = new List<IFloatingOriginShiftListener>();

        private bool isListenerOrderDirty;

        public WorldChunkCoordinate OriginChunkCoordinate { get; private set; } = WorldChunkCoordinate.Zero;
        public int TotalShiftCount { get; private set; }
        public Vector3 LastWorldShiftDelta { get; private set; } = Vector3.zero;
        public Transform TrackedTransform => trackedTransform;

        public event Action<Vector3, WorldChunkCoordinate> OriginShifted;

        public void Configure(WorldStreamingSettings settings, Transform targetTransform)
        {
            streamingSettings = settings;
            trackedTransform = targetTransform;
        }

        public void SetTrackedTransform(Transform targetTransform)
        {
            trackedTransform = targetTransform;
        }

        public void RegisterListener(IFloatingOriginShiftListener listener)
        {
            if (listener == null || registeredListeners.Contains(listener))
            {
                return;
            }

            registeredListeners.Add(listener);
            isListenerOrderDirty = true;
        }

        public void UnregisterListener(IFloatingOriginShiftListener listener)
        {
            if (listener == null)
            {
                return;
            }

            registeredListeners.Remove(listener);
        }

        /// <summary>
        /// 获取当前追踪目标的双精度逻辑坐标（不受原点平移影响）。
        /// </summary>
        public LogicalWorldPosition GetTrackedLogicalPosition()
        {
            if (trackedTransform == null || streamingSettings == null)
            {
                return new LogicalWorldPosition(0d, 0d, 0d);
            }

            return WorldCoordinateConverter.UnityToLogicalPosition(
                trackedTransform.position,
                OriginChunkCoordinate,
                streamingSettings.ChunkSizeMeters);
        }

        /// <summary>
        /// 在物理帧末尾检查并执行原点漂移，保证刚体与物理碰撞体在渲染前处于一致坐标系。
        /// </summary>
        private void FixedUpdate()
        {
            EvaluateAndExecuteShiftIfNeeded();
        }

        public bool EvaluateAndExecuteShiftIfNeeded()
        {
            if (streamingSettings == null || !streamingSettings.EnableFloatingOrigin || trackedTransform == null)
            {
                return false;
            }

            bool shouldShift = WorldCoordinateConverter.TryCalculateOriginShiftInChunks(
                trackedTransform.position,
                streamingSettings.ChunkSizeMeters,
                streamingSettings.FloatingOriginThresholdChunks,
                streamingSettings.FloatingOriginHysteresisMeters,
                out WorldChunkCoordinate originDeltaChunks);

            if (!shouldShift)
            {
                return false;
            }

            ExecuteShift(originDeltaChunks);
            return true;
        }

        private void ExecuteShift(WorldChunkCoordinate originDeltaChunks)
        {
            Vector3 worldShiftDelta = WorldCoordinateConverter.CalculateWorldShiftDelta(
                originDeltaChunks,
                streamingSettings.ChunkSizeMeters);

            WorldChunkCoordinate nextOriginChunkCoordinate = OriginChunkCoordinate + originDeltaChunks;
            OriginChunkCoordinate = nextOriginChunkCoordinate;
            LastWorldShiftDelta = worldShiftDelta;
            TotalShiftCount++;

            SortListenersIfDirty();
            CopyListenersToExecutionBuffer();

            bool hasSyncedPhysicsAfterBodies = false;

            for (int listenerIndex = 0; listenerIndex < executionBuffer.Count; listenerIndex++)
            {
                IFloatingOriginShiftListener listener = executionBuffer[listenerIndex];
                if (listener == null)
                {
                    continue;
                }

                // 在进入相机与特效阶段前同步一次物理变换，确保射线检测与角色贴地状态立刻生效。
                if (!hasSyncedPhysicsAfterBodies && listener.ShiftPhase > FloatingOriginShiftPhase.PhysicsBody)
                {
                    Physics.SyncTransforms();
                    hasSyncedPhysicsAfterBodies = true;
                }

                try
                {
                    listener.OnFloatingOriginShift(worldShiftDelta, nextOriginChunkCoordinate);
                }
                catch (Exception exception)
                {
                    WorldStreamingLogger.LogError(
                        ModuleName,
                        $"监听器 {listener.GetType().Name} 执行原点平移失败：{exception.Message}");
                }
            }

            if (!hasSyncedPhysicsAfterBodies)
            {
                Physics.SyncTransforms();
            }

            OriginShifted?.Invoke(worldShiftDelta, nextOriginChunkCoordinate);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"触发第 {TotalShiftCount} 次原点平移：delta={worldShiftDelta}，新原点区块={nextOriginChunkCoordinate}");
        }

        private void SortListenersIfDirty()
        {
            if (!isListenerOrderDirty)
            {
                return;
            }

            registeredListeners.Sort(CompareListenerPhase);
            isListenerOrderDirty = false;
        }

        private void CopyListenersToExecutionBuffer()
        {
            executionBuffer.Clear();
            for (int listenerIndex = 0; listenerIndex < registeredListeners.Count; listenerIndex++)
            {
                executionBuffer.Add(registeredListeners[listenerIndex]);
            }
        }

        private static int CompareListenerPhase(
            IFloatingOriginShiftListener leftListener,
            IFloatingOriginShiftListener rightListener)
        {
            return leftListener.ShiftPhase.CompareTo(rightListener.ShiftPhase);
        }
    }
}
