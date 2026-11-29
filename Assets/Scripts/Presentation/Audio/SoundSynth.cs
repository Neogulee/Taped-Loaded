using System;
using System.Collections.Generic;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>목소리 하나의 파형.</summary>
    public enum Wave
    {
        Sine,
        Square,
        Triangle,
        Saw,

        /// <summary>음높이마다 새 값을 뽑아 붙들어 두는 잡음. 음높이가 높으면 쉿, 낮으면 우르릉이 된다.</summary>
        Noise,
    }

    /// <summary>
    /// 에셋 없이 쓰는 임시 효과음을 코드로 만든다(SpriteFactory의 소리판).
    /// 소리 하나는 겹쳐 내는 목소리 몇 개로 이루어진다. 목소리마다 파형, 시작 시각, 길이, 음높이(처음 → 끝, 지수로 미끄러짐),
    /// 크기와 포락선(attack 동안 올라갔다가 거듭제곱 곡선으로 0까지 줄어듦)을 정한다. 다 더한 뒤 최댓값을 0.9로 맞춘다.
    /// 잡음도 정해진 씨앗을 쓰므로 같은 입력이면 늘 같은 소리가 난다. 유니티를 모르는 순수 계산이다.
    /// </summary>
    public sealed class SoundSynth
    {
        public const int SampleRate = 44100;

        private const float TargetPeak = 0.9f;

        private readonly List<Voice> _voices = new List<Voice>();
        private readonly uint _seed;

        public SoundSynth(uint seed)
        {
            _seed = seed;
        }

        /// <summary>
        /// 목소리 하나를 더한다. 시간은 초, 음높이는 Hz.
        /// curve가 클수록 빨리 사그라든다(1이면 곧게, 1보다 작으면 오래 버티다 끝에 줄어든다).
        /// duty는 사각파의 위쪽 비율, vibrato는 규칙적인 음높이 흔들기(고무), jitter는 무작위 음높이 흔들기(전기),
        /// lowpass는 이 Hz 위를 깎는 한 극 저역 필터(0이면 끔), grain은 무작위로 크기를 끊어 내기(테이프 찢기)다.
        /// </summary>
        public SoundSynth Tone(
            Wave wave,
            float start,
            float duration,
            float from,
            float to,
            float volume,
            float attack = 0.002f,
            float curve = 2f,
            float duty = 0.5f,
            float vibratoHz = 0f,
            float vibratoDepth = 0f,
            float jitterHz = 0f,
            float jitterDepth = 0f,
            float lowpass = 0f,
            float grainHz = 0f,
            float grainDepth = 0f)
        {
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            if (from <= 0f || to <= 0f) throw new ArgumentOutOfRangeException(nameof(from), "음높이는 0보다 커야 한다.");

            _voices.Add(new Voice
            {
                Wave = wave,
                Start = start,
                Duration = duration,
                From = from,
                To = to,
                Volume = volume,
                Attack = attack,
                Curve = curve,
                Duty = duty,
                VibratoHz = vibratoHz,
                VibratoDepth = vibratoDepth,
                JitterHz = jitterHz,
                JitterDepth = jitterDepth,
                Lowpass = lowpass,
                GrainHz = grainHz,
                GrainDepth = grainDepth,
            });
            return this;
        }

        /// <summary>잡음 목소리. from/to는 잡음 값을 새로 뽑는 빠르기(Hz)다.</summary>
        public SoundSynth Noise(
            float start,
            float duration,
            float from,
            float to,
            float volume,
            float attack = 0.002f,
            float curve = 2f,
            float lowpass = 0f,
            float grainHz = 0f,
            float grainDepth = 0f) =>
            Tone(Wave.Noise, start, duration, from, to, volume, attack, curve,
                lowpass: lowpass, grainHz: grainHz, grainDepth: grainDepth);

        /// <summary>모노 표본(-0.9~0.9)을 만든다.</summary>
        public float[] Render()
        {
            int total = 0;
            for (int i = 0; i < _voices.Count; i++)
            {
                Voice voice = _voices[i];
                total = Math.Max(total, ToSamples(voice.Start) + ToSamples(voice.Duration));
            }

            var output = new float[total];
            for (int i = 0; i < _voices.Count; i++) RenderVoice(_voices[i], SeedFor(i), output);

            float peak = 0f;
            for (int i = 0; i < output.Length; i++) peak = Math.Max(peak, Math.Abs(output[i]));
            if (peak > 0f)
            {
                float gain = TargetPeak / peak;
                for (int i = 0; i < output.Length; i++) output[i] *= gain;
            }

            return output;
        }

        private static int ToSamples(float seconds) => (int)Math.Round(seconds * (double)SampleRate);

        private uint SeedFor(int index)
        {
            uint seed = unchecked(_seed * 2654435761u + (uint)(index + 1) * 40503u);
            return seed == 0u ? 1u : seed;
        }

        private static void RenderVoice(Voice voice, uint seed, float[] output)
        {
            int begin = ToSamples(voice.Start);
            int count = ToSamples(voice.Duration);
            if (count <= 0) return;

            var noise = new XorShift(seed);
            var jitter = new XorShift(seed ^ 0x9E3779B9u);
            var grain = new XorShift(seed ^ 0x85EBCA6Bu);

            double step = Math.Pow(voice.To / (double)voice.From, 1.0 / count);
            double baseFrequency = voice.From;
            double attack = Math.Min(voice.Attack, voice.Duration * 0.5);
            double release = Math.Max(voice.Duration - attack, 1e-6);
            double lowpassAlpha = voice.Lowpass > 0f ? 1.0 - Math.Exp(-2.0 * Math.PI * voice.Lowpass / SampleRate) : 0.0;

            double phase = 0.0;
            double held = noise.NextSigned();
            double jitterPhase = 0.0;
            double jitterValue = jitter.NextSigned();
            double grainPhase = 0.0;
            double grainValue = grain.NextSigned();
            double filtered = 0.0;

            for (int i = 0; i < count; i++)
            {
                double frequency = baseFrequency;
                baseFrequency *= step;

                if (voice.VibratoDepth > 0f)
                {
                    frequency *= 1.0 + voice.VibratoDepth * Math.Sin(2.0 * Math.PI * voice.VibratoHz * i / SampleRate);
                }

                if (voice.JitterDepth > 0f && voice.JitterHz > 0f)
                {
                    jitterPhase += voice.JitterHz / (double)SampleRate;
                    while (jitterPhase >= 1.0)
                    {
                        jitterPhase -= 1.0;
                        jitterValue = jitter.NextSigned();
                    }

                    frequency *= 1.0 + voice.JitterDepth * jitterValue;
                }

                phase += frequency / SampleRate;
                while (phase >= 1.0)
                {
                    phase -= 1.0;
                    if (voice.Wave == Wave.Noise) held = noise.NextSigned();
                }

                double sample = Oscillate(voice.Wave, phase, voice.Duty, held);
                if (lowpassAlpha > 0.0)
                {
                    filtered += lowpassAlpha * (sample - filtered);
                    sample = filtered;
                }

                double time = i / (double)SampleRate;
                double envelope = time < attack
                    ? time / Math.Max(attack, 1e-6)
                    : Math.Pow(Clamp01(1.0 - (time - attack) / release), voice.Curve);

                if (voice.GrainDepth > 0f && voice.GrainHz > 0f)
                {
                    grainPhase += voice.GrainHz / (double)SampleRate;
                    while (grainPhase >= 1.0)
                    {
                        grainPhase -= 1.0;
                        grainValue = grain.NextSigned();
                    }

                    envelope *= 1.0 - voice.GrainDepth * (0.5 + 0.5 * grainValue);
                }

                int index = begin + i;
                if (index < output.Length) output[index] += (float)(sample * envelope * voice.Volume);
            }
        }

        private static double Oscillate(Wave wave, double phase, float duty, double held)
        {
            switch (wave)
            {
                case Wave.Sine:
                    return Math.Sin(2.0 * Math.PI * phase);
                case Wave.Square:
                    // 위쪽 비율이 0.5가 아니어도 평균이 0이 되게 옮긴다(소리가 한쪽으로 쏠리지 않게).
                    return (phase < duty ? 1.0 : -1.0) + (1.0 - 2.0 * duty);
                case Wave.Triangle:
                    return 1.0 - 4.0 * Math.Abs(phase - 0.5);
                case Wave.Saw:
                    return 2.0 * phase - 1.0;
                default:
                    return held;
            }
        }

        private static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;

        private struct Voice
        {
            public Wave Wave;
            public float Start;
            public float Duration;
            public float From;
            public float To;
            public float Volume;
            public float Attack;
            public float Curve;
            public float Duty;
            public float VibratoHz;
            public float VibratoDepth;
            public float JitterHz;
            public float JitterDepth;
            public float Lowpass;
            public float GrainHz;
            public float GrainDepth;
        }

        /// <summary>잡음용 난수(xorshift32). 도메인 난수와 따로 돈다.</summary>
        private struct XorShift
        {
            private uint _state;

            public XorShift(uint seed)
            {
                _state = seed == 0u ? 1u : seed;
            }

            /// <summary>-1 이상 1 미만.</summary>
            public double NextSigned()
            {
                uint x = _state;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                _state = x;
                return (x >> 8) * (1.0 / 16777216.0) * 2.0 - 1.0;
            }
        }
    }
}
