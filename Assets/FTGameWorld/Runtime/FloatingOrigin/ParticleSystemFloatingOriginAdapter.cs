using FTGameWorld.Coordinates;
using UnityEngine;

namespace FTGameWorld.FloatingOrigin
{
    /// <summary>
    /// 世界空间粒子系统原点漂移适配器。
    /// 仅平移 SimulationSpace 为 World 的在场粒子，防止火花、烟尘在原点漂移时瞬间飞离角色。
    /// </summary>
    public sealed class ParticleSystemFloatingOriginAdapter : MonoBehaviour, IFloatingOriginShiftListener
    {
        [SerializeField]
        private FloatingOriginOrchestrator floatingOriginOrchestrator;

        [SerializeField]
        private ParticleSystem targetParticleSystem;

        private ParticleSystem.Particle[] particleBuffer;

        public FloatingOriginShiftPhase ShiftPhase => FloatingOriginShiftPhase.EffectsAndUi;

        private void Awake()
        {
            if (targetParticleSystem == null)
            {
                targetParticleSystem = GetComponent<ParticleSystem>();
            }
        }

        private void OnEnable()
        {
            if (floatingOriginOrchestrator == null)
            {
                floatingOriginOrchestrator = FindObjectOfType<FloatingOriginOrchestrator>();
            }

            floatingOriginOrchestrator?.RegisterListener(this);
        }

        private void OnDisable()
        {
            floatingOriginOrchestrator?.UnregisterListener(this);
        }

        public void OnFloatingOriginShift(Vector3 worldShiftDelta, WorldChunkCoordinate newOriginChunkCoordinate)
        {
            if (targetParticleSystem == null)
            {
                return;
            }

            ParticleSystem.MainModule mainModule = targetParticleSystem.main;
            if (mainModule.simulationSpace != ParticleSystemSimulationSpace.World)
            {
                return;
            }

            int maxParticles = mainModule.maxParticles;
            if (particleBuffer == null || particleBuffer.Length < maxParticles)
            {
                particleBuffer = new ParticleSystem.Particle[maxParticles];
            }

            int activeParticleCount = targetParticleSystem.GetParticles(particleBuffer);
            for (int particleIndex = 0; particleIndex < activeParticleCount; particleIndex++)
            {
                particleBuffer[particleIndex].position += worldShiftDelta;
            }

            targetParticleSystem.SetParticles(particleBuffer, activeParticleCount);
        }
    }
}
