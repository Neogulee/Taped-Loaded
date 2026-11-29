using System;
using UnityEngine;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>효과음 이름. 소리는 SoundBank가 시작할 때 코드로 만든다.</summary>
    public enum Sfx
    {
        // 전투
        ShotLight,
        Shot,
        ShotHeavy,
        EnemyShot,
        Hit,
        Crit,
        Kill,
        KillBig,
        Boom,
        Zap,
        Bounce,
        Hurt,
        Overheat,
        Jam,
        Pickup,
        Alarm,

        // 화면 흐름
        Confirm,
        Denied,
        Attach,
        Bag,
        Coin,
        Buy,
        Reroll,
        Reinforce,
        Reward,
        Clear,
        Victory,
        Defeat,
    }

    /// <summary>효과음 하나: 소리와, 얼마나 크게·얼마나 자주 낼지.</summary>
    public sealed class SfxSettings
    {
        public SfxSettings(AudioClip clip, float volume, float minInterval, int maxVoices)
        {
            Clip = clip;
            Volume = volume;
            MinInterval = minInterval;
            MaxVoices = maxVoices;
        }

        public AudioClip Clip { get; }

        /// <summary>기본 크기(0~1). 자주 나는 소리일수록 작다.</summary>
        public float Volume { get; }

        /// <summary>같은 소리를 다시 내기까지 기다릴 최소 시간(초). 한 스텝에 맞은 적이 열이어도 한 번만 난다.</summary>
        public float MinInterval { get; }

        /// <summary>같은 소리가 동시에 날 수 있는 최대 개수. 넘치면 가장 오래된 것을 끊는다.</summary>
        public int MaxVoices { get; }
    }

    /// <summary>
    /// 임시 효과음 묶음. 에셋 없이 SoundSynth로 시작할 때 한 번 만든다(SpriteFactory와 같은 방식).
    /// 소리 모양(레시피)과 크기·빈도를 한곳에 둬서, 소리 하나를 다듬을 때 이 파일만 보면 되게 했다.
    /// 크기는 사람 귀 기준(A 가중) 크기를 재서 맞췄다: 총소리·맞는 소리·줍는 소리처럼 자주 나는 것은 작게,
    /// 다치는 소리와 화면 흐름 소리는 크게.
    /// </summary>
    public sealed class SoundBank
    {
        private const float C4 = 261.63f;
        private const float Eb4 = 311.13f;
        private const float G4 = 392.00f;
        private const float C5 = 523.25f;
        private const float D5 = 587.33f;
        private const float E5 = 659.25f;
        private const float F5 = 698.46f;
        private const float G5 = 783.99f;
        private const float C6 = 1046.5f;
        private const float E6 = 1318.5f;
        private const float G6 = 1568.0f;
        private const float C7 = 2093.0f;

        private readonly SfxSettings[] _sounds = new SfxSettings[Count];

        public SoundBank()
        {
            // 전투: 크기, 최소 간격(초), 동시 개수
            Add(Sfx.ShotLight, ShotLight(), 0.15f, 0.045f, 6);
            Add(Sfx.Shot, Shot(), 0.17f, 0.045f, 6);
            Add(Sfx.ShotHeavy, ShotHeavy(), 0.44f, 0.06f, 4);
            Add(Sfx.EnemyShot, EnemyShot(), 0.2f, 0.06f, 4);
            Add(Sfx.Hit, Hit(), 0.11f, 0.035f, 3);
            Add(Sfx.Crit, Crit(), 0.24f, 0.06f, 3);
            Add(Sfx.Kill, Kill(), 0.28f, 0.045f, 4);
            Add(Sfx.KillBig, KillBig(), 0.61f, 0.1f, 2);
            Add(Sfx.Boom, Boom(), 0.56f, 0.07f, 4);
            Add(Sfx.Zap, Zap(), 0.2f, 0.06f, 3);
            Add(Sfx.Bounce, Bounce(), 0.24f, 0.06f, 3);
            Add(Sfx.Hurt, Hurt(), 0.8f, 0.1f, 1);
            Add(Sfx.Overheat, Overheat(), 0.2f, 0.15f, 2);
            Add(Sfx.Jam, Jam(), 0.75f, 0.15f, 2);
            Add(Sfx.Pickup, Pickup(), 0.12f, 0.03f, 4);
            Add(Sfx.Alarm, Alarm(), 0.18f, 0.5f, 1);

            // 화면 흐름
            Add(Sfx.Confirm, Confirm(), 0.28f, 0.03f, 2);
            Add(Sfx.Denied, Denied(), 0.49f, 0.05f, 2);
            Add(Sfx.Attach, Attach(), 0.47f, 0.05f, 2);
            Add(Sfx.Bag, Bag(), 0.54f, 0.05f, 2);
            Add(Sfx.Coin, Coin(), 0.26f, 0.05f, 3);
            Add(Sfx.Buy, Buy(), 0.29f, 0.05f, 2);
            Add(Sfx.Reroll, Reroll(), 0.59f, 0.05f, 2);
            Add(Sfx.Reinforce, Reinforce(), 0.53f, 0.05f, 2);
            Add(Sfx.Reward, Reward(), 0.48f, 0.1f, 1);
            Add(Sfx.Clear, Clear(), 0.8f, 0.2f, 1);
            Add(Sfx.Victory, Victory(), 0.8f, 0.2f, 1);
            Add(Sfx.Defeat, Defeat(), 0.8f, 0.2f, 1);

            for (int i = 0; i < _sounds.Length; i++)
            {
                if (_sounds[i] == null) Debug.LogWarning($"[Taped & Loaded] 효과음 {(Sfx)i}이(가) 없어요.");
            }
        }

        /// <summary>효과음 종류 수.</summary>
        public static int Count => Enum.GetValues(typeof(Sfx)).Length;

        /// <summary>없으면 null.</summary>
        public SfxSettings this[Sfx sound]
        {
            get
            {
                int index = (int)sound;
                return index >= 0 && index < _sounds.Length ? _sounds[index] : null;
            }
        }

        private void Add(Sfx sound, SoundSynth recipe, float volume, float minInterval, int maxVoices)
        {
            float[] samples = recipe.Render();
            AudioClip clip = AudioClip.Create("TL " + sound, samples.Length, 1, SoundSynth.SampleRate, false);
            if (!clip.SetData(samples, 0)) Debug.LogWarning($"[Taped & Loaded] 효과음 {sound}의 표본을 AudioClip에 넣지 못했어요.");
            _sounds[(int)sound] = new SfxSettings(clip, volume, minInterval, maxVoices);
        }

        // ───────────────────────── 전투 ─────────────────────────

        /// <summary>약한 탄(연사 빌드). 짧고 높다.</summary>
        private static SoundSynth ShotLight() => new SoundSynth(11)
            .Tone(Wave.Square, 0f, 0.05f, 1400f, 600f, 0.45f, curve: 2.5f, lowpass: 4000f)
            .Noise(0f, 0.022f, 9000f, 6000f, 0.3f, curve: 2f)
            .Tone(Wave.Sine, 0f, 0.035f, 420f, 220f, 0.25f, curve: 2f);

        /// <summary>보통 탄. 내려가는 사각파 + 터지는 잡음 + 낮은 퉁.</summary>
        private static SoundSynth Shot() => new SoundSynth(12)
            .Tone(Wave.Square, 0f, 0.085f, 950f, 260f, 0.55f, curve: 2.2f, lowpass: 3500f)
            .Noise(0f, 0.045f, 7000f, 2500f, 0.4f, curve: 2f)
            .Tone(Wave.Sine, 0f, 0.06f, 240f, 110f, 0.35f, curve: 2f);

        /// <summary>센 탄(산탄·묵직한 빌드, 강해진 탄). 길고 낮다.</summary>
        private static SoundSynth ShotHeavy() => new SoundSynth(13)
            .Tone(Wave.Square, 0f, 0.17f, 520f, 110f, 0.5f, curve: 2f, lowpass: 2500f)
            .Noise(0f, 0.14f, 5000f, 500f, 0.55f, curve: 1.8f)
            .Tone(Wave.Sine, 0f, 0.16f, 150f, 48f, 0.7f, curve: 1.6f);

        private static SoundSynth EnemyShot() => new SoundSynth(14)
            .Tone(Wave.Triangle, 0f, 0.11f, 560f, 300f, 0.7f, curve: 1.8f)
            .Noise(0f, 0.03f, 4000f, 2500f, 0.2f);

        /// <summary>탄이 로봇에 맞았다. 아주 짧은 쇳소리.</summary>
        private static SoundSynth Hit() => new SoundSynth(15)
            .Noise(0f, 0.028f, 8000f, 3500f, 0.55f, curve: 2.5f)
            .Tone(Wave.Sine, 0f, 0.035f, 1900f, 1400f, 0.4f, curve: 2.5f);

        /// <summary>치명타. 맑게 울리는 땡.</summary>
        private static SoundSynth Crit() => new SoundSynth(16)
            .Tone(Wave.Sine, 0f, 0.14f, 2650f, 2600f, 0.5f, curve: 3f)
            .Tone(Wave.Sine, 0f, 0.1f, 3970f, 3950f, 0.3f, curve: 3f)
            .Tone(Wave.Triangle, 0f, 0.05f, 1320f, 1300f, 0.25f, curve: 2f)
            .Noise(0f, 0.015f, 9000f, 7000f, 0.3f);

        /// <summary>로봇이 부서졌다. 우지끈 + 쇳조각.</summary>
        private static SoundSynth Kill() => new SoundSynth(17)
            .Noise(0f, 0.13f, 4200f, 700f, 0.6f, curve: 1.6f)
            .Tone(Wave.Square, 0f, 0.15f, 420f, 70f, 0.35f, curve: 1.8f, lowpass: 3000f)
            .Tone(Wave.Sine, 0.01f, 0.06f, 760f, 740f, 0.22f, curve: 2.5f)
            .Tone(Wave.Sine, 0.03f, 0.05f, 1180f, 1150f, 0.18f, curve: 2.5f);

        /// <summary>엘리트나 보스가 부서졌다.</summary>
        private static SoundSynth KillBig() => new SoundSynth(18)
            .Noise(0f, 0.5f, 3200f, 140f, 0.7f, curve: 1.5f)
            .Tone(Wave.Square, 0f, 0.42f, 300f, 38f, 0.35f, curve: 1.6f, lowpass: 2500f)
            .Tone(Wave.Sine, 0f, 0.45f, 120f, 34f, 0.75f, curve: 1.4f)
            .Tone(Wave.Sine, 0.05f, 0.12f, 820f, 800f, 0.2f, curve: 2.5f)
            .Tone(Wave.Sine, 0.11f, 0.1f, 1240f, 1210f, 0.16f, curve: 2.5f);

        /// <summary>폭발. 내려가는 잡음 + 낮은 쿵.</summary>
        private static SoundSynth Boom() => new SoundSynth(19)
            .Noise(0f, 0.42f, 3600f, 170f, 0.8f, curve: 1.8f)
            .Tone(Wave.Sine, 0f, 0.36f, 96f, 38f, 0.75f, curve: 1.5f)
            .Noise(0f, 0.05f, 9000f, 5000f, 0.25f);

        /// <summary>전기 연쇄. 음높이를 무작위로 흔든 톱니파.</summary>
        private static SoundSynth Zap() => new SoundSynth(20)
            .Tone(Wave.Saw, 0f, 0.13f, 950f, 620f, 0.5f, curve: 1.4f, jitterHz: 190f, jitterDepth: 0.55f)
            .Tone(Wave.Square, 0f, 0.1f, 1900f, 1240f, 0.18f, curve: 1.6f, jitterHz: 230f, jitterDepth: 0.6f)
            .Noise(0f, 0.07f, 10000f, 8000f, 0.18f);

        /// <summary>탄이 벽에 튕겼다. 고무 뿅.</summary>
        private static SoundSynth Bounce() => new SoundSynth(21)
            .Tone(Wave.Sine, 0f, 0.1f, 250f, 520f, 0.7f, curve: 1.5f, vibratoHz: 38f, vibratoDepth: 0.12f)
            .Tone(Wave.Triangle, 0f, 0.06f, 500f, 1040f, 0.15f, curve: 2f);

        /// <summary>플레이어가 다쳤다. 둔한 쿵 + 거친 잡음.</summary>
        private static SoundSynth Hurt() => new SoundSynth(22)
            .Tone(Wave.Sine, 0f, 0.24f, 190f, 55f, 0.45f, curve: 1.6f)
            .Tone(Wave.Square, 0f, 0.2f, 240f, 110f, 0.4f, curve: 1.5f, lowpass: 2500f)
            .Noise(0f, 0.12f, 3000f, 500f, 0.5f, curve: 1.6f);

        /// <summary>총이 과열됐다. 김 빠지는 쉬익.</summary>
        private static SoundSynth Overheat() => new SoundSynth(23)
            .Noise(0f, 0.6f, 9500f, 5200f, 0.55f, attack: 0.02f, curve: 1.3f)
            .Tone(Wave.Sine, 0f, 0.32f, 760f, 300f, 0.25f, curve: 1.5f)
            .Noise(0.02f, 0.4f, 3000f, 1200f, 0.2f, curve: 1.5f, lowpass: 2500f);

        /// <summary>총이 걸렸다. 철컥철컥.</summary>
        private static SoundSynth Jam() => new SoundSynth(24)
            .Tone(Wave.Square, 0f, 0.045f, 170f, 120f, 0.5f, curve: 2f, lowpass: 1500f)
            .Noise(0f, 0.02f, 5000f, 3000f, 0.4f)
            .Tone(Wave.Square, 0.08f, 0.05f, 140f, 100f, 0.5f, curve: 2f, lowpass: 1500f)
            .Noise(0.08f, 0.02f, 4500f, 2500f, 0.4f);

        /// <summary>잡동사니를 주웠다. 연달아 주우면 CombatAudio가 음을 올린다.</summary>
        private static SoundSynth Pickup() => new SoundSynth(25)
            .Tone(Wave.Triangle, 0f, 0.045f, C6, C6, 0.5f, curve: 1.3f)
            .Tone(Wave.Sine, 0.035f, 0.07f, G6, G6, 0.5f, curve: 1.8f)
            .Tone(Wave.Sine, 0.035f, 0.05f, G6 * 2f, G6 * 2f, 0.08f, curve: 2.5f);

        /// <summary>엘리트·보스 경보. 두 음을 세 번 오간다.</summary>
        private static SoundSynth Alarm()
        {
            var synth = new SoundSynth(26);
            for (int k = 0; k < 3; k++)
            {
                synth.Tone(Wave.Square, k * 0.2f, 0.1f, 620f, 640f, 0.45f, attack: 0.005f, curve: 0.6f, lowpass: 2500f);
                synth.Tone(Wave.Square, k * 0.2f + 0.1f, 0.1f, 830f, 850f, 0.45f, attack: 0.005f, curve: 0.6f, lowpass: 2500f);
            }

            return synth;
        }

        // ───────────────────────── 화면 흐름 ─────────────────────────

        private static SoundSynth Confirm() => new SoundSynth(27)
            .Tone(Wave.Sine, 0f, 0.05f, 880f, 880f, 0.5f, curve: 1.8f)
            .Tone(Wave.Sine, 0.04f, 0.07f, 1320f, 1320f, 0.5f, curve: 2.2f)
            .Tone(Wave.Triangle, 0f, 0.04f, 1760f, 1760f, 0.12f, curve: 2f);

        /// <summary>거절. 낮은 부저 두 번.</summary>
        private static SoundSynth Denied() => new SoundSynth(28)
            .Tone(Wave.Square, 0f, 0.075f, 150f, 145f, 0.5f, attack: 0.004f, curve: 0.8f, lowpass: 1600f)
            .Tone(Wave.Square, 0.095f, 0.1f, 118f, 112f, 0.5f, attack: 0.004f, curve: 1f, lowpass: 1600f);

        /// <summary>부품을 붙였다. 테이프를 쭉 찢는 소리(거친 잡음을 무작위로 끊어 냄) 뒤에 탁 붙는 소리.</summary>
        private static SoundSynth Attach() => new SoundSynth(29)
            .Noise(0f, 0.24f, 7000f, 2600f, 0.75f, attack: 0.01f, curve: 0.9f, lowpass: 7000f, grainHz: 75f, grainDepth: 0.85f)
            .Noise(0f, 0.2f, 2200f, 1200f, 0.25f, attack: 0.01f, curve: 1f, grainHz: 40f, grainDepth: 0.6f)
            .Tone(Wave.Square, 0.23f, 0.025f, 1800f, 900f, 0.3f, curve: 2f)
            .Tone(Wave.Sine, 0.23f, 0.06f, 320f, 170f, 0.45f, curve: 1.8f);

        /// <summary>가방에 넣었다. 부스럭 툭.</summary>
        private static SoundSynth Bag() => new SoundSynth(30)
            .Noise(0f, 0.13f, 1800f, 700f, 0.6f, attack: 0.006f, curve: 1.5f, lowpass: 2200f)
            .Tone(Wave.Sine, 0f, 0.09f, 230f, 150f, 0.35f, curve: 1.8f);

        /// <summary>고철을 얻었다. 철그럭 짤랑.</summary>
        private static SoundSynth Coin() => new SoundSynth(31)
            .Noise(0f, 0.05f, 3200f, 1200f, 0.3f, curve: 2f)
            .Tone(Wave.Sine, 0.02f, 0.07f, G6, G6, 0.45f, curve: 2f)
            .Tone(Wave.Sine, 0.08f, 0.28f, C7, C7, 0.5f, curve: 2.5f)
            .Tone(Wave.Triangle, 0.08f, 0.2f, C7 * 2f, C7 * 2f, 0.08f, curve: 3f);

        /// <summary>샀다. 금전 등록기처럼 세 음.</summary>
        private static SoundSynth Buy() => new SoundSynth(32)
            .Tone(Wave.Sine, 0f, 0.06f, E6, E6, 0.45f, curve: 2f)
            .Tone(Wave.Sine, 0.05f, 0.07f, G6, G6, 0.45f, curve: 2f)
            .Tone(Wave.Sine, 0.1f, 0.3f, C7, C7, 0.5f, curve: 2.5f)
            .Tone(Wave.Triangle, 0.1f, 0.22f, C6, C6, 0.18f, curve: 2f)
            .Noise(0f, 0.03f, 6000f, 4000f, 0.15f);

        /// <summary>다시 뽑았다. 카드 섞는 듯 짧게 세 번 + 올라가는 음.</summary>
        private static SoundSynth Reroll()
        {
            var synth = new SoundSynth(33);
            float[] rates = { 2400f, 3300f, 4400f };
            for (int k = 0; k < rates.Length; k++)
            {
                synth.Noise(k * 0.05f, 0.03f, rates[k], rates[k] * 0.7f, 0.45f, curve: 2f);
            }

            return synth.Tone(Wave.Triangle, 0f, 0.16f, 420f, 1250f, 0.3f, curve: 1.2f);
        }

        /// <summary>보강했다. 쇠를 두 번 두드리는 소리(어긋난 배음).</summary>
        private static SoundSynth Reinforce()
        {
            var synth = new SoundSynth(34);
            float[] pitches = { 1f, 1.12f };
            for (int k = 0; k < pitches.Length; k++)
            {
                float t = k * 0.13f;
                float m = pitches[k];
                synth.Noise(t, 0.012f, 7000f, 5000f, 0.35f);
                synth.Tone(Wave.Sine, t, 0.26f, 523f * m, 520f * m, 0.45f, curve: 3f);
                synth.Tone(Wave.Sine, t, 0.18f, 1307f * m, 1300f * m, 0.3f, curve: 3f);
                synth.Tone(Wave.Sine, t, 0.12f, 2271f * m, 2260f * m, 0.2f, curve: 3f);
            }

            return synth;
        }

        /// <summary>보상이 떴다. 올라가는 도·미·솔·도.</summary>
        private static SoundSynth Reward()
        {
            var synth = new SoundSynth(35);
            float[] notes = { C6, E6, G6 };
            for (int k = 0; k < notes.Length; k++)
            {
                synth.Tone(Wave.Triangle, k * 0.075f, 0.14f, notes[k], notes[k], 0.45f, curve: 1.6f);
            }

            return synth
                .Tone(Wave.Triangle, 0.225f, 0.32f, C7, C7, 0.45f, curve: 2f)
                .Tone(Wave.Sine, 0.225f, 0.32f, C6, C6, 0.2f, curve: 2f);
        }

        /// <summary>스테이지를 깼다.</summary>
        private static SoundSynth Clear()
        {
            var synth = new SoundSynth(36);
            float[] notes = { C5, E5, G5 };
            for (int k = 0; k < notes.Length; k++)
            {
                synth.Tone(Wave.Triangle, k * 0.1f, 0.12f, notes[k], notes[k], 0.4f, curve: 1.2f);
                synth.Tone(Wave.Square, k * 0.1f, 0.12f, notes[k], notes[k], 0.15f, curve: 1.2f, lowpass: 3000f);
            }

            return synth
                .Tone(Wave.Triangle, 0.3f, 0.42f, C6, C6, 0.4f, curve: 1.5f)
                .Tone(Wave.Square, 0.3f, 0.42f, C6, C6, 0.15f, curve: 1.5f, lowpass: 3000f)
                .Tone(Wave.Triangle, 0.3f, 0.42f, C5, C5, 0.35f, curve: 1.5f)
                .Tone(Wave.Triangle, 0f, 0.3f, C4, C4, 0.3f, curve: 1f);
        }

        /// <summary>런에서 이겼다. 짧은 팡파르.</summary>
        private static SoundSynth Victory()
        {
            var synth = new SoundSynth(37);
            float[] starts = { 0f, 0.12f, 0.24f, 0.36f, 0.72f, 0.84f, 0.96f, 1.08f, 1.44f };
            float[] notes = { G5, G5, G5, E5, F5, F5, F5, D5, C6 };
            float[] lengths = { 0.12f, 0.12f, 0.12f, 0.36f, 0.12f, 0.12f, 0.12f, 0.36f, 0.7f };
            for (int k = 0; k < notes.Length; k++)
            {
                float t = starts[k];
                float f = notes[k];
                float d = lengths[k];
                synth.Tone(Wave.Triangle, t, d, f, f, 0.38f, attack: 0.005f, curve: 1f);
                synth.Tone(Wave.Square, t, d, f, f, 0.14f, attack: 0.005f, curve: 1f, lowpass: 3000f);
                synth.Tone(Wave.Triangle, t, d, f / 2f, f / 2f, 0.3f, attack: 0.005f, curve: 1f);
            }

            return synth
                .Tone(Wave.Triangle, 1.44f, 0.7f, E5, E5, 0.2f, curve: 1.4f)
                .Tone(Wave.Triangle, 1.44f, 0.7f, G5, G5, 0.2f, curve: 1.4f);
        }

        /// <summary>런에서 졌다. 내려가는 솔·미♭·도.</summary>
        private static SoundSynth Defeat()
        {
            var synth = new SoundSynth(38);
            float[] starts = { 0f, 0.28f, 0.56f };
            float[] notes = { G4, Eb4, C4 };
            float[] lengths = { 0.28f, 0.28f, 0.75f };
            for (int k = 0; k < notes.Length; k++)
            {
                float t = starts[k];
                float f = notes[k];
                float d = lengths[k];
                synth.Tone(Wave.Triangle, t, d, f, f * 0.995f, 0.5f, attack: 0.01f, curve: 1.2f, vibratoHz: 5.5f, vibratoDepth: 0.012f);
                synth.Tone(Wave.Square, t, d, f / 2f, f / 2f * 0.99f, 0.18f, attack: 0.01f, curve: 1.2f, lowpass: 900f);
            }

            return synth;
        }
    }
}
