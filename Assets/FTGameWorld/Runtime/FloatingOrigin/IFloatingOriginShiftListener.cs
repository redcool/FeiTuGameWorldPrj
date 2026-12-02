using FTGameWorld.Coordinates;
using UnityEngine;

namespace FTGameWorld.FloatingOrigin
{
    /// <summary>
    /// 原点漂移执行阶段优先级。
    /// 保证先平移静态场景地形，再平移刚体并同步物理，最后通知相机与粒子，彻底消除镜头闪烁与物理穿透。
    /// </summary>
    public enum FloatingOriginShiftPhase
    {
        SceneGeometry = 0,
        PhysicsBody = 10,
        Camera = 20,
        EffectsAndUi = 30
    }

    /// <summary>
    /// 原点漂移监听器契约。
    /// 任何位于常驻场景中、或带有世界空间状态的系统只需实现本接口并向编排器注册即可。
    /// </summary>
    public interface IFloatingOriginShiftListener
    {
        FloatingOriginShiftPhase ShiftPhase { get; }

        void OnFloatingOriginShift(Vector3 worldShiftDelta, WorldChunkCoordinate newOriginChunkCoordinate);
    }
}
