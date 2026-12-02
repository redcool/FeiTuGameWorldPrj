using FTGameWorld.Coordinates;
using UnityEngine;

namespace FTGameWorld.FloatingOrigin
{
    /// <summary>
    /// 刚体/常驻角色原点漂移适配器。
    /// 挂在玩家或常驻动态物体上，确保原点平移时同时更新 Rigidbody 物理坐标与 Transform 坐标，
    /// 避免物理引擎在下一帧把角色拉回旧位置。
    /// </summary>
    public sealed class RigidbodyFloatingOriginAdapter : MonoBehaviour, IFloatingOriginShiftListener
    {
        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

        [SerializeField]
        private Rigidbody targetRigidbody;

        public FloatingOriginShiftPhase ShiftPhase => FloatingOriginShiftPhase.PhysicsBody;

        private void Awake()
        {
            if (targetRigidbody == null)
            {
                targetRigidbody = GetComponent<Rigidbody>();
            }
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

        public void BindOrchestrator(FloatingOriginOrchestrator orchestrator)
        {
            if (floatingOriginOrchestrator != null)
            {
                floatingOriginOrchestrator.UnregisterListener(this);
            }

            floatingOriginOrchestrator = orchestrator;

            if (isActiveAndEnabled && floatingOriginOrchestrator != null)
            {
                floatingOriginOrchestrator.RegisterListener(this);
            }
        }

        public void OnFloatingOriginShift(Vector3 worldShiftDelta, WorldChunkCoordinate newOriginChunkCoordinate)
        {
            if (targetRigidbody != null)
            {
                Vector3 shiftedPosition = targetRigidbody.position + worldShiftDelta;
                targetRigidbody.position = shiftedPosition;
                transform.position = shiftedPosition;
            }
            else
            {
                transform.position += worldShiftDelta;
            }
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
