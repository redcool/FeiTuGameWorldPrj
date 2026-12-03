using System;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Audio
{
    /// <summary>
    /// 零外部音频文件依赖的废土程序化 PCM 波形合成器（借鉴《废土要塞》程序化音频思路的纯 C# Unity 版本）。
    /// 所有波形均为确定性算法生成且严格钳位在 [-1, 1]，确保无爆音且可在 EditMode 下直接单元测试。
    /// </summary>
    public static class ProceduralAudioWaveformSynthesizer
    {
        public const int DefaultSampleRateHz = 22050;

        public static float[] SynthesizeSamples(ProceduralAudioCueType cueType, int sampleRateHz = DefaultSampleRateHz)
        {
            if (sampleRateHz < 8000)
            {
                sampleRateHz = DefaultSampleRateHz;
            }

            switch (cueType)
            {
                case ProceduralAudioCueType.WeaponSwing:
                    return SynthesizeWeaponSwing(sampleRateHz);

                case ProceduralAudioCueType.EnemyHitMetal:
                    return SynthesizeEnemyHitMetal(sampleRateHz);

                case ProceduralAudioCueType.EnemyKilled:
                    return SynthesizeEnemyKilled(sampleRateHz);

                case ProceduralAudioCueType.PlayerDamaged:
                    return SynthesizePlayerDamaged(sampleRateHz);

                case ProceduralAudioCueType.PlayerRoll:
                    return SynthesizePlayerRoll(sampleRateHz);

                case ProceduralAudioCueType.ScavengeLoot:
                    return SynthesizeScavengeLoot(sampleRateHz);

                case ProceduralAudioCueType.PlayerDeath:
                    return SynthesizePlayerDeath(sampleRateHz);

                case ProceduralAudioCueType.PlayerRevive:
                    return SynthesizePlayerRevive(sampleRateHz);

                case ProceduralAudioCueType.BossEncounterStart:
                    return SynthesizeBossEncounterStart(sampleRateHz);

                default:
                    return Array.Empty<float>();
            }
        }

        public static AudioClip CreateAudioClip(ProceduralAudioCueType cueType, int sampleRateHz = DefaultSampleRateHz)
        {
            float[] samples = SynthesizeSamples(cueType, sampleRateHz);
            if (samples.Length == 0)
            {
                return null;
            }

            AudioClip clip = AudioClip.Create(
                $"ProceduralSfx_{cueType}",
                samples.Length,
                channels: 1,
                frequency: sampleRateHz,
                stream: false);
            clip.SetData(samples, offsetSamples: 0);
            return clip;
        }

        private static float[] SynthesizeWeaponSwing(int sampleRateHz)
        {
            // 砍刀/管钳挥空：带通感风声噪声叠加 420Hz -> 130Hz 下扫音，突出近战破空感。
            const float durationSeconds = 0.16f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0x13579BDFu;
            float phase = 0f;
            float smoothedNoise = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float progress = (float)index / sampleCount;
                float frequencyHz = Mathf.Lerp(420f, 130f, progress);
                phase += (2f * Mathf.PI * frequencyHz) / sampleRateHz;

                float whiteNoise = NextDeterministicNoise(ref noiseState);
                smoothedNoise = Mathf.Lerp(smoothedNoise, whiteNoise, 0.22f);

                float envelope = Mathf.Sin(Mathf.PI * progress) * (1f - (0.35f * progress));
                float sample = ((smoothedNoise * 0.72f) + (Mathf.Sin(phase) * 0.28f)) * envelope * 0.65f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizeEnemyHitMetal(int sampleRateHz)
        {
            // 命中机械敌人：瞬态冲击噪声 + 非谐波金属泛音（760Hz / 1185Hz / 1940Hz），凸显砍中装甲的清脆打击感。
            const float durationSeconds = 0.20f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0x2468ACE1u;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float impactTransient = NextDeterministicNoise(ref noiseState) * Mathf.Exp(-timeSeconds * 48f);
                float bodyThump = Mathf.Sin(2f * Mathf.PI * 165f * timeSeconds) * Mathf.Exp(-timeSeconds * 26f);
                float metallicClang =
                    (Mathf.Sin(2f * Mathf.PI * 760f * timeSeconds) * 0.45f +
                     Mathf.Sin(2f * Mathf.PI * 1185f * timeSeconds) * 0.35f +
                     Mathf.Sin(2f * Mathf.PI * 1940f * timeSeconds) * 0.20f) *
                    Mathf.Exp(-timeSeconds * 19f);

                float sample = ((impactTransient * 0.55f) + (bodyThump * 0.42f) + (metallicClang * 0.48f)) * 0.78f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizeEnemyKilled(int sampleRateHz)
        {
            // 敌人击毁：金属重击 + 机械动力核心断电下扫（520Hz -> 75Hz）。
            const float durationSeconds = 0.38f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0x5A5A3C3Cu;
            float sweepPhase = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float progress = (float)index / sampleCount;
                float sweepFrequencyHz = Mathf.Lerp(520f, 75f, progress * progress);
                sweepPhase += (2f * Mathf.PI * sweepFrequencyHz) / sampleRateHz;

                float crunch = NextDeterministicNoise(ref noiseState) * Mathf.Exp(-timeSeconds * 20f);
                float powerDown = Mathf.Sin(sweepPhase) * Mathf.Exp(-timeSeconds * 5.2f);
                float metallicOverdrive = Mathf.Sin(2f * Mathf.PI * 980f * timeSeconds) * Mathf.Exp(-timeSeconds * 14f);

                float sample = ((crunch * 0.40f) + (powerDown * 0.56f) + (metallicOverdrive * 0.26f)) * 0.78f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizePlayerDamaged(int sampleRateHz)
        {
            // 玩家受击：低频重闷撞击（135Hz -> 55Hz）+ 沙砾摩擦噪声，让受击痛感立刻与击中敌人区分开。
            const float durationSeconds = 0.24f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0x7F4A7C15u;
            float bassPhase = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float progress = (float)index / sampleCount;
                float bassFrequencyHz = Mathf.Lerp(135f, 52f, progress);
                bassPhase += (2f * Mathf.PI * bassFrequencyHz) / sampleRateHz;

                float subThump = Mathf.Sin(bassPhase) * Mathf.Exp(-timeSeconds * 14f);
                float gritNoise = NextDeterministicNoise(ref noiseState) * Mathf.Exp(-timeSeconds * 32f);
                float sample = ((subThump * 0.72f) + (gritNoise * 0.36f)) * 0.82f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizePlayerRoll(int sampleRateHz)
        {
            // 翻滚/闪避：柔和低通沙尘摩擦声，提示无敌帧启动且不刺耳。
            const float durationSeconds = 0.18f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0x9E3779B9u;
            float lowPassNoise = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float progress = (float)index / sampleCount;
                float whiteNoise = NextDeterministicNoise(ref noiseState);
                lowPassNoise = Mathf.Lerp(lowPassNoise, whiteNoise, 0.14f);

                float envelope = Mathf.Sin(Mathf.PI * progress);
                float sample = lowPassNoise * envelope * 0.52f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizeScavengeLoot(int sampleRateHz)
        {
            // 搜刮物资箱：先响机械锁扣咔哒声，随后两段上行高熵合金清脆提示音（587Hz -> 880Hz）。
            const float durationSeconds = 0.34f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            uint noiseState = 0xCAFEBABEu;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float latchClick = timeSeconds < 0.045f
                    ? NextDeterministicNoise(ref noiseState) * Mathf.Exp(-timeSeconds * 90f) * 0.45f
                    : 0f;

                float firstChime = timeSeconds >= 0.04f
                    ? Mathf.Sin(2f * Mathf.PI * 587.33f * (timeSeconds - 0.04f)) *
                      Mathf.Exp(-(timeSeconds - 0.04f) * 14f) * 0.42f
                    : 0f;

                float secondChime = timeSeconds >= 0.14f
                    ? (Mathf.Sin(2f * Mathf.PI * 880.0f * (timeSeconds - 0.14f)) * 0.48f +
                       Mathf.Sin(2f * Mathf.PI * 1318.5f * (timeSeconds - 0.14f)) * 0.22f) *
                      Mathf.Exp(-(timeSeconds - 0.14f) * 11f)
                    : 0f;

                buffer[index] = ClampAudioSample((latchClick + firstChime + secondChime) * 0.85f);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizePlayerDeath(int sampleRateHz)
        {
            // 玩家昏迷/阵亡：低沉废土下行双音和弦（196Hz -> 98Hz）。
            const float durationSeconds = 0.60f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            float primaryPhase = 0f;
            float fifthPhase = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float progress = (float)index / sampleCount;
                float rootFrequencyHz = Mathf.Lerp(196f, 92f, progress);
                primaryPhase += (2f * Mathf.PI * rootFrequencyHz) / sampleRateHz;
                fifthPhase += (2f * Mathf.PI * (rootFrequencyHz * 1.498f)) / sampleRateHz;

                float envelope = Mathf.Sin(Mathf.Min(1f, progress * 6f) * Mathf.PI * 0.5f) *
                                 Mathf.Exp(-timeSeconds * 3.2f);
                float sample = ((Mathf.Sin(primaryPhase) * 0.62f) + (Mathf.Sin(fifthPhase) * 0.32f)) * envelope * 0.72f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizePlayerRevive(int sampleRateHz)
        {
            // 重生/机甲应急回路启动：能量电容上行充能三和弦（330Hz / 440Hz / 659Hz）。
            const float durationSeconds = 0.45f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];
            float chargePhase = 0f;

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float progress = (float)index / sampleCount;
                float riseFrequencyHz = Mathf.Lerp(260f, 520f, progress);
                chargePhase += (2f * Mathf.PI * riseFrequencyHz) / sampleRateHz;

                float chord =
                    Mathf.Sin(2f * Mathf.PI * 329.63f * timeSeconds) * 0.30f +
                    Mathf.Sin(2f * Mathf.PI * 440.00f * timeSeconds) * 0.30f +
                    Mathf.Sin(2f * Mathf.PI * 659.25f * timeSeconds) * 0.25f;

                float envelope = Mathf.Sin(Mathf.Min(1f, progress * 5f) * Mathf.PI * 0.5f) *
                                 Mathf.Exp(-timeSeconds * 4.5f);
                float sample = ((Mathf.Sin(chargePhase) * 0.28f) + (chord * 0.72f)) * envelope * 0.78f;
                buffer[index] = ClampAudioSample(sample);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float[] SynthesizeBossEncounterStart(int sampleRateHz)
        {
            // Boss 遭遇警报：废土工业重低音号角（98Hz + 147Hz 失谐脉冲）。
            const float durationSeconds = 0.55f;
            int sampleCount = Mathf.RoundToInt(durationSeconds * sampleRateHz);
            float[] buffer = new float[sampleCount];

            for (int index = 0; index < sampleCount; index++)
            {
                float timeSeconds = (float)index / sampleRateHz;
                float progress = (float)index / sampleCount;
                float hornWave =
                    Mathf.Sin(2f * Mathf.PI * 98f * timeSeconds) * 0.50f +
                    Mathf.Sin(2f * Mathf.PI * 146.83f * timeSeconds) * 0.32f +
                    Mathf.Sin(2f * Mathf.PI * 293.66f * timeSeconds) * 0.16f;

                float envelope = Mathf.Sin(Mathf.Min(1f, progress * 4f) * Mathf.PI * 0.5f) *
                                 (1f - (0.65f * progress));
                buffer[index] = ClampAudioSample(hornWave * envelope * 0.75f);
            }

            ApplyEdgeDeclickEnvelope(buffer, sampleRateHz);
            return buffer;
        }

        private static float NextDeterministicNoise(ref uint state)
        {
            // Xorshift32 确定性伪随机噪声，保证每次合成输出稳定可测。
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return ((state & 0xFFFFu) / 32767.5f) - 1f;
        }

        private static void ApplyEdgeDeclickEnvelope(float[] samples, int sampleRateHz)
        {
            int fadeSampleCount = Mathf.Min(samples.Length / 4, Mathf.Max(16, sampleRateHz / 200));
            for (int index = 0; index < fadeSampleCount; index++)
            {
                float weight = (float)index / fadeSampleCount;
                samples[index] *= weight;
                samples[samples.Length - 1 - index] *= weight;
            }
        }

        private static float ClampAudioSample(float value)
        {
            return Mathf.Clamp(value, -0.98f, 0.98f);
        }
    }
}
