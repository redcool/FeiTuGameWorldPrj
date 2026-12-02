using FTGameWorld.Coordinates;
using UnityEngine;
#if FT_GAME_WORLD_CINEMACHINE
using Cinemachine;
#endif

namespace FTGameWorld.FloatingOrigin
{
    /// <summary>
    /// Cinemachine 虚拟相机原点漂移适配器。
    /// 在玩家刚体完成瞬移后调用 OnTargetObjectWarped，通知相机阻尼器同步偏移，
    /// 防止镜头在触发原点漂移时出现整屏飞跃或闪烁。
    /// </summary>
    public sealed class CinemachineFloatingOriginAdapter : MonoBehaviour, IFloatingOriginShiftListener
    {
        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

#if FT_GAME_WORLD_CINEMACHINE
        [SerializeField]
        private CinemachineVirtualCameraBase virtualCamera;
#endif

        [Tooltip("可选覆盖的跟随目标；留空时自动读取虚拟相机的 Follow 目标。")]
        [SerializeField]
        private Transform overrideFollowTarget;

        public FloatingOriginShiftPhase ShiftPhase => FloatingOriginShiftPhase.Camera;

        private void Awake()
        {
#if FT_GAME_WORLD_CINEMACHINE
            if (virtualCamera == null)
            {
                virtualCamera = GetComponent<CinemachineVirtualCameraBase>();
            }
#endif
        }

        private void OnEnable()
        {
            ResolveOrchestratorIfNeeded();
            floatingOriginOrchestrator?.RegisterListener(this);
        }

        private void OnDisable()
        {
            floatingOriginOrchestrator?.UnregisterListener(this);
        }

        public void OnFloatingOriginShift(Vector3 worldShiftDelta, WorldChunkCoordinate newOriginChunkCoordinate)
        {
#if FT_GAME_WORLD_CINEMACHINE
            if (virtualCamera == null)
            {
                return;
            }

            Transform followTarget = overrideFollowTarget != null ? overrideFollowTarget : virtualCamera.Follow;
            if (followTarget != null)
            {
                virtualCamera.OnTargetObjectWarped(followTarget, worldShiftDelta);
            }
#endif
        }

        private void ResolveOrchestratorIfNeeded()
        {
            if (floatingOriginOrchestrator == null)
            {
                floatingOriginOrchestrator = FindObjectOfType<FloatingOriginOrchestrator>();
            }
        }
    }
}
