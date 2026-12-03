using UnityEngine;

namespace FeiTuGameWorld.Combat.Feedback
{
    /// <summary>
    /// 镜头微震创伤值（Trauma）衰减与偏移计算器（纯函数，无场景依赖，便于 EditMode 单元测试）。
    /// 使用二次曲线（trauma^2）映射实际振幅，实现“瞬间有力、回弹丝滑”的轻魂类打击震感。
    /// </summary>
    public static class CameraMicroShakeCalculator
    {
        public static float AddTraumaClamped(float currentTrauma, float addedTrauma)
        {
            if (addedTrauma <= 0f)
            {
                return Mathf.Clamp01(currentTrauma);
            }

            return Mathf.Clamp01(Mathf.Max(0f, currentTrauma) + addedTrauma);
        }

        public static float DecayTrauma(float currentTrauma, float decayRatePerSecond, float deltaTimeSeconds)
        {
            if (currentTrauma <= 0f || deltaTimeSeconds <= 0f)
            {
                return Mathf.Clamp01(currentTrauma);
            }

            float safeDecayRate = Mathf.Max(0.1f, decayRatePerSecond);
            return Mathf.Max(0f, currentTrauma - (safeDecayRate * deltaTimeSeconds));
        }

        public static void EvaluateMicroShake(
            float currentTrauma,
            float elapsedTimeSeconds,
            float frequencyHz,
            float maxPositionAmplitudeMeters,
            float maxRollAngleDegrees,
            out Vector3 positionOffsetMeters,
            out float rollAngleDegrees)
        {
            float clampedTrauma = Mathf.Clamp01(currentTrauma);
            if (clampedTrauma <= 0.0001f)
            {
                positionOffsetMeters = Vector3.zero;
                rollAngleDegrees = 0f;
                return;
            }

            float squaredIntensity = clampedTrauma * clampedTrauma;
            float sampleCoordinate = elapsedTimeSeconds * Mathf.Max(1f, frequencyHz);

            float noiseX = (Mathf.PerlinNoise(sampleCoordinate, 1.37f) * 2f) - 1f;
            float noiseY = (Mathf.PerlinNoise(sampleCoordinate, 5.91f) * 2f) - 1f;
            float noiseZ = (Mathf.PerlinNoise(sampleCoordinate, 11.43f) * 2f) - 1f;
            float noiseRoll = (Mathf.PerlinNoise(sampleCoordinate, 19.27f) * 2f) - 1f;

            positionOffsetMeters = new Vector3(
                noiseX * maxPositionAmplitudeMeters * squaredIntensity,
                noiseY * maxPositionAmplitudeMeters * squaredIntensity,
                noiseZ * maxPositionAmplitudeMeters * 0.45f * squaredIntensity);

            rollAngleDegrees = noiseRoll * maxRollAngleDegrees * squaredIntensity;
        }
    }
}
