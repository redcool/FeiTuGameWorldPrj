using FeiTuGameWorld.Combat.Audio;
using FeiTuGameWorld.Combat.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace FeiTuGameWorld.EditorTests
{
    /// <summary>
    /// 阶段 5（v0.0.6.0）程序化音频合成与镜头微震核心算法 EditMode 单元测试。
    /// </summary>
    public sealed class Stage5HudAudioFeedbackTests
    {
        [Test]
        public void ProceduralAudioWaveformSynthesizer_GeneratesValidNonSilentBoundedPcmForAllCues()
        {
            ProceduralAudioCueType[] allCues =
            {
                ProceduralAudioCueType.WeaponSwing,
                ProceduralAudioCueType.EnemyHitMetal,
                ProceduralAudioCueType.EnemyKilled,
                ProceduralAudioCueType.PlayerDamaged,
                ProceduralAudioCueType.PlayerRoll,
                ProceduralAudioCueType.ScavengeLoot,
                ProceduralAudioCueType.PlayerDeath,
                ProceduralAudioCueType.PlayerRevive,
                ProceduralAudioCueType.BossEncounterStart
            };

            for (int cueIndex = 0; cueIndex < allCues.Length; cueIndex++)
            {
                ProceduralAudioCueType cue = allCues[cueIndex];
                float[] samples = ProceduralAudioWaveformSynthesizer.SynthesizeSamples(cue);

                Assert.Greater(samples.Length, 1000, $"音效 {cue} 采样点数过短。");

                float maxAbsAmplitude = 0f;
                for (int sampleIndex = 0; sampleIndex < samples.Length; sampleIndex++)
                {
                    float sample = samples[sampleIndex];
                    Assert.IsFalse(float.IsNaN(sample) || float.IsInfinity(sample), $"音效 {cue} 存在非法浮点样本。");
                    Assert.LessOrEqual(Mathf.Abs(sample), 1.0f, $"音效 {cue} 振幅越界导致爆音。");
                    maxAbsAmplitude = Mathf.Max(maxAbsAmplitude, Mathf.Abs(sample));
                }

                Assert.Greater(maxAbsAmplitude, 0.05f, $"音效 {cue} 不应为静音波形。");
                Assert.AreEqual(0f, samples[0], 0.001f, $"音效 {cue} 起始采样应经防爆音淡入归零。");
                Assert.AreEqual(0f, samples[samples.Length - 1], 0.001f, $"音效 {cue} 结束采样应经防爆音淡出归零。");
            }
        }

        [Test]
        public void CameraMicroShakeCalculator_TraumaClampsDecaysAndZeroesCleanly()
        {
            float trauma = CameraMicroShakeCalculator.AddTraumaClamped(0.65f, 0.80f);
            Assert.AreEqual(1.0f, trauma, 0.0001f, "创伤值叠加后必须钳位在 1.0。");

            CameraMicroShakeCalculator.EvaluateMicroShake(
                currentTrauma: trauma,
                elapsedTimeSeconds: 0.13f,
                frequencyHz: 28f,
                maxPositionAmplitudeMeters: 0.24f,
                maxRollAngleDegrees: 1.6f,
                out Vector3 activeOffset,
                out float activeRoll);

            Assert.Greater(activeOffset.magnitude, 0.0001f, "有效创伤值应产生可见微震位移。");
            Assert.LessOrEqual(activeOffset.magnitude, 0.5f, "微震位移应在合理微震范围内。");
            Assert.LessOrEqual(Mathf.Abs(activeRoll), 1.61f, "微震倾角不得超过配置上限。");

            float decayed = CameraMicroShakeCalculator.DecayTrauma(trauma, decayRatePerSecond: 2.5f, deltaTimeSeconds: 0.2f);
            Assert.AreEqual(0.5f, decayed, 0.0001f);

            float fullyDecayed = CameraMicroShakeCalculator.DecayTrauma(decayed, decayRatePerSecond: 2.5f, deltaTimeSeconds: 1.0f);
            Assert.AreEqual(0f, fullyDecayed, 0.0001f);

            CameraMicroShakeCalculator.EvaluateMicroShake(
                currentTrauma: fullyDecayed,
                elapsedTimeSeconds: 1.2f,
                frequencyHz: 28f,
                maxPositionAmplitudeMeters: 0.24f,
                maxRollAngleDegrees: 1.6f,
                out Vector3 zeroOffset,
                out float zeroRoll);

            Assert.AreEqual(Vector3.zero, zeroOffset, "创伤归零后微震位移必须精确归零，防止相机漂移。");
            Assert.AreEqual(0f, zeroRoll, 0.0001f, "创伤归零后微震倾角必须精确归零。");
        }
    }
}
