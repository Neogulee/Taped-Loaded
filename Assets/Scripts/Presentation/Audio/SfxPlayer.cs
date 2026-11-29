using System;
using UnityEngine;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>소리 끄기 스위치. 화면(M 키)과 HUD 안내가 쓴다.</summary>
    public interface ISoundSwitch
    {
        bool Muted { get; }

        void ToggleMute();
    }

    /// <summary>
    /// 효과음을 내는 곳. AudioSource 몇 개를 돌려 쓰고, 같은 소리가 너무 촘촘하거나 너무 많이 겹치지 않게 거른다
    /// (최소 간격 안에 다시 오면 버리고, 동시 개수를 넘으면 가장 오래된 것을 끊는다).
    /// 소리는 모두 2D다. 좌우는 panStereo로만 나눈다. 껐는지는 PlayerPrefs에 남겨 다음 실행에도 이어진다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SfxPlayer : MonoBehaviour, ISoundSwitch
    {
        private const int VoiceCount = 24;
        private const float MasterVolume = 0.8f;
        private const string MutedPrefKey = "TapedLoaded.SoundMuted";

        private AudioSource[] _voices;
        private Sfx[] _voiceSound;
        private float[] _voiceStarted;
        private float[] _lastPlayed;
        private SoundBank _bank;

        public bool Muted { get; private set; }

        /// <summary>목소리를 만들고, 카메라에 AudioListener가 없으면 붙인다. 출력 끝에는 부드러운 천장(SoftClipper)을 건다.</summary>
        public void Initialize(SoundBank bank, Camera listenerCamera)
        {
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));

            _voices = new AudioSource[VoiceCount];
            _voiceSound = new Sfx[VoiceCount];
            _voiceStarted = new float[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                _voices[i] = source;
                _voiceStarted[i] = float.NegativeInfinity;
            }

            _lastPlayed = new float[SoundBank.Count];
            for (int i = 0; i < _lastPlayed.Length; i++) _lastPlayed[i] = float.NegativeInfinity;

            Muted = PlayerPrefs.GetInt(MutedPrefKey, 0) != 0;
            EnsureListener(listenerCamera);
        }

        /// <summary>
        /// 소리 하나를 낸다. volume은 기본 크기에 곱하고, pitch는 1이 원래 음높이(2면 한 옥타브 위),
        /// pan은 -1(왼쪽)~1(오른쪽)이다. 꺼져 있거나 같은 소리가 방금 났으면 아무것도 하지 않는다.
        /// </summary>
        public void Play(Sfx sound, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (Muted || _bank == null) return;
            SfxSettings settings = _bank[sound];
            if (settings == null || settings.Clip == null) return;

            float now = Time.unscaledTime;
            int id = (int)sound;
            if (now - _lastPlayed[id] < settings.MinInterval) return;

            int voice = PickVoice(sound, settings.MaxVoices);
            AudioSource source = _voices[voice];
            source.Stop();
            source.clip = settings.Clip;
            source.volume = Mathf.Clamp01(settings.Volume * volume * MasterVolume);
            source.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            source.panStereo = Mathf.Clamp(pan, -1f, 1f);
            source.Play();

            _voiceSound[voice] = sound;
            _voiceStarted[voice] = now;
            _lastPlayed[id] = now;
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(MutedPrefKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
            if (!Muted || _voices == null) return;
            for (int i = 0; i < _voices.Length; i++) _voices[i].Stop();
        }

        /// <summary>
        /// 같은 소리가 이미 최대 개수만큼 나고 있으면 그중 가장 오래된 목소리를 쓴다.
        /// 아니면 쉬는 목소리를 쓰고, 모두 바쁘면 가장 오래된 목소리를 끊는다.
        /// </summary>
        private int PickVoice(Sfx sound, int maxVoices)
        {
            int same = 0;
            int oldestSame = -1;
            int free = -1;
            int oldest = -1;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying)
                {
                    if (free < 0) free = i;
                    continue;
                }

                if (oldest < 0 || _voiceStarted[i] < _voiceStarted[oldest]) oldest = i;
                if (_voiceSound[i] != sound) continue;

                same++;
                if (oldestSame < 0 || _voiceStarted[i] < _voiceStarted[oldestSame]) oldestSame = i;
            }

            if (same >= Mathf.Max(1, maxVoices) && oldestSame >= 0) return oldestSame;
            if (free >= 0) return free;
            return oldest >= 0 ? oldest : 0;
        }

        /// <summary>
        /// 씬에는 카메라만 있고 AudioListener가 없을 수 있다. 없으면 소리가 하나도 안 들리므로 카메라에 붙인다.
        /// 카메라가 없으면 이 오브젝트에 붙인다(소리가 모두 2D라 듣는 자리는 상관없다).
        /// </summary>
        private void EnsureListener(Camera listenerCamera)
        {
            GameObject host = listenerCamera != null ? listenerCamera.gameObject : gameObject;
            AudioListener listener = host.GetComponent<AudioListener>();
            if (listener == null) listener = host.AddComponent<AudioListener>();
            if (listener.GetComponent<SoftClipper>() == null) listener.gameObject.AddComponent<SoftClipper>();
        }
    }
}
