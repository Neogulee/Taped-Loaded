using System;
using UnityEngine;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>소리 끄기 스위치와 소리 상태. 화면(M 키, 상태 띠)과 HUD 안내가 쓴다.</summary>
    public interface ISoundSwitch
    {
        bool Muted { get; }

        /// <summary>게임 밖의 이유로 소리가 안 나면 그 까닭(에디터 음소거, 출력 장치 없음 등). 괜찮으면 null.</summary>
        string Problem { get; }

        void ToggleMute();
    }

    /// <summary>
    /// 효과음을 내는 곳. AudioSource 몇 개를 돌려 쓰고, 같은 소리가 너무 촘촘하거나 너무 많이 겹치지 않게 거른다
    /// (최소 간격 안에 다시 오면 버리고, 동시 개수를 넘으면 가장 오래된 것을 끊는다).
    /// 소리는 모두 2D다. 좌우는 panStereo로만 나눈다. 껐는지는 PlayerPrefs에 남겨 다음 실행에도 이어진다.
    /// 소리가 안 날 때 까닭을 찾기 쉽게, 알아낼 수 있는 원인(에디터 음소거, Disable Unity Audio, 리스너, 출력 장치,
    /// Play를 불러도 재생되지 않음)을 살펴서 Problem으로 알리고 콘솔에도 한 번 남긴다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SfxPlayer : MonoBehaviour, ISoundSwitch
    {
        private const int VoiceCount = 24;
        private const float MasterVolume = 0.8f;
        private const string MutedPrefKey = "TapedLoaded.SoundMuted";
        private const string LogPrefix = "[Taped & Loaded] ";

        /// <summary>Play를 불러도 재생되지 않은 일이 이만큼 이어지면 문제로 본다. 출력이 잠깐 멈췄다 깨어나는 한 번은 넘긴다.</summary>
        private const int IgnoredPlaysToReport = 3;

        private AudioSource[] _voices;
        private Sfx[] _voiceSound;
        private float[] _voiceStarted;
        private float[] _lastPlayed;
        private SoundBank _bank;
        private AudioListener _listener;
        private int _ignoredPlaysInARow;
        private bool _loggedFirstPlay;
        private string _reportedProblem;
        private bool _audioDisabledInSettings;

        public bool Muted { get; private set; }

        public string Problem
        {
            get
            {
                if (_bank == null) return null;
                if (_listener == null || !_listener.isActiveAndEnabled) return "AudioListener가 없어요";
#if UNITY_EDITOR
                if (UnityEditor.EditorUtility.audioMasterMute) return "Unity 음소거가 켜져 있어요 (Game 창 위쪽의 스피커 단추)";
#endif
                if (_audioDisabledInSettings) return "Project Settings > Audio > Disable Unity Audio가 켜져 있어요";
                if (AudioListener.pause) return "Unity 오디오가 일시정지돼 있어요";
                if (AudioListener.volume <= 0.001f) return "AudioListener 볼륨이 0이에요";
                if (AudioSettings.outputSampleRate <= 0) return "소리 출력 장치를 찾지 못했어요";
                if (_ignoredPlaysInARow >= IgnoredPlaysToReport) return "Play를 불렀는데 Unity가 재생하지 않아요 (출력 장치를 확인해 주세요)";
                return null;
            }
        }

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
            _listener = EnsureListener(listenerCamera);
            _audioDisabledInSettings = IsUnityAudioDisabledInSettings();

            string muteText = Muted ? "켜짐(M으로 켜기)" : "꺼짐";
            Debug.Log(LogPrefix + $"효과음 {SoundBank.Count}개를 만들었어요. 출력 {AudioSettings.outputSampleRate}Hz, " +
                $"듣는 곳 '{_listener.gameObject.name}', 음소거 {muteText}.");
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

            // 막 Play한 소리가 재생 중이 아니면 Unity가 소리를 내지 않는 상태다(오디오 꺼짐, 출력 멈춤 등).
            bool ignored = !source.isPlaying;
            _ignoredPlaysInARow = ignored ? _ignoredPlaysInARow + 1 : 0;
            if (!_loggedFirstPlay)
            {
                _loggedFirstPlay = true;
                Debug.Log(LogPrefix + $"첫 효과음 {sound}: 크기 {source.volume:0.00}, " +
                    (ignored ? "Play를 불렀지만 재생되지 않았어요." : "재생 중."));
            }

            _voiceSound[voice] = sound;
            _voiceStarted[voice] = now;
            _lastPlayed[id] = now;
        }

        /// <summary>소리를 끄거나 켠다. 켤 때는 들리는지 바로 알 수 있게 확인음을 낸다.</summary>
        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(MutedPrefKey, Muted ? 1 : 0);
            PlayerPrefs.Save();

            if (!Muted)
            {
                Play(Sfx.Confirm);
                return;
            }

            if (_voices == null) return;
            for (int i = 0; i < _voices.Length; i++) _voices[i].Stop();
        }

        private void Update()
        {
            // 소리가 안 나는 까닭이 생기거나 바뀌면 콘솔에 한 번 남긴다.
            string problem = Problem;
            if (problem == _reportedProblem) return;
            if (problem != null) Debug.LogWarning(LogPrefix + "소리가 안 나요: " + problem);
            else if (_reportedProblem != null) Debug.Log(LogPrefix + "이제 소리가 날 수 있어요.");
            _reportedProblem = problem;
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
        private AudioListener EnsureListener(Camera listenerCamera)
        {
            GameObject host = listenerCamera != null ? listenerCamera.gameObject : gameObject;
            AudioListener listener = host.GetComponent<AudioListener>();
            if (listener == null) listener = host.AddComponent<AudioListener>();
            if (!listener.enabled) listener.enabled = true;
            if (listener.GetComponent<SoftClipper>() == null) listener.gameObject.AddComponent<SoftClipper>();
            return listener;
        }

        /// <summary>
        /// Project Settings > Audio > Disable Unity Audio. 켜져 있으면 에디터도 AudioSource.Play를 무시한다.
        /// 실행 중에는 읽을 방법이 없어서 에디터에서만 설정 파일을 본다.
        /// </summary>
        private static bool IsUnityAudioDisabledInSettings()
        {
#if UNITY_EDITOR
            UnityEngine.Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (assets == null || assets.Length == 0 || assets[0] == null) return false;
            var settings = new UnityEditor.SerializedObject(assets[0]);
            UnityEditor.SerializedProperty disabled = settings.FindProperty("m_DisableAudio");
            if (disabled == null) return false;
            return disabled.propertyType == UnityEditor.SerializedPropertyType.Boolean ? disabled.boolValue : disabled.intValue != 0;
#else
            return false;
#endif
        }
    }
}
