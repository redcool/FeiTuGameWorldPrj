using Cinemachine;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Feedback
{
    /// <summary>
    /// 零侵入 Cinemachine 第三人称相机微震扩展。
    /// 通过 PostPipelineStageCallback 在 Body 阶段后叠加瞬时偏移与微倾角，
    /// 震动结束后精确归零，不污染 Cinemachine3rdPersonFollow.ShoulderOffset 也不与原点漂移冲突。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinemachineCameraMicroShakeExtension : CinemachineExtension
    {
        [Header("镜头微震参数")]
        [Min(0.1f)]
        [SerializeField]
        private float traumaDecayPerSecond = 2.6f;

        [Min(1f)]
        [SerializeField]
        private float shakeFrequencyHz = 28f;

        [Min(0f)]
        [SerializeField]
        private float maxPositionAmplitudeMeters = 0.24f;

        [Min(0f)]
        [SerializeField]
        private float maxRollAngleDegrees = 1.6f;

        private float currentTrauma;
        private float shakeClockSeconds;

        public float CurrentTrauma => currentTrauma;
        public Vector3 CurrentPositionOffset { get; private set; }
        public float CurrentRollAngleDegrees { get; private set; }
        public int TotalShakeTriggerCount { get; private set; }

        public void AddTrauma(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            currentTrauma = CameraMicroShakeCalculator.AddTraumaClamped(currentTrauma, amount);
            TotalShakeTriggerCount++;
        }

        public void ResetShakeImmediately()
        {
            currentTrauma = 0f;
            CurrentPositionOffset = Vector3.zero;
            CurrentRollAngleDegrees = 0f;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase virtualCamera,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body)
            {
                return;
            }

            float safeDeltaTime = deltaTime > 0f ? deltaTime : Time.unscaledDeltaTime;
            if (currentTrauma <= 0.0001f)
            {
                CurrentPositionOffset = Vector3.zero;
                CurrentRollAngleDegrees = 0f;
                return;
            }

            shakeClockSeconds += safeDeltaTime;
            CameraMicroShakeCalculator.EvaluateMicroShake(
                currentTrauma,
                shakeClockSeconds,
                shakeFrequencyHz,
                maxPositionAmplitudeMeters,
                maxRollAngleDegrees,
                out Vector3 localPositionOffset,
                out float rollAngleDegrees);

            CurrentPositionOffset = state.RawOrientation * localPositionOffset;
            CurrentRollAngleDegrees = rollAngleDegrees;

            state.PositionCorrection += CurrentPositionOffset;
            state.OrientationCorrection *= Quaternion.Euler(0f, 0f, rollAngleDegrees);

            currentTrauma = CameraMicroShakeCalculator.DecayTrauma(
                currentTrauma,
                traumaDecayPerSecond,
                safeDeltaTime);
        }
    }
}
