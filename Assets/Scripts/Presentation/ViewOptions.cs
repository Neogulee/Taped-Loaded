using UnityEngine;

namespace TapedLoaded.Presentation
{
    /// <summary>
    /// 화면 쪽 설정. 일시 정지 화면에서 바꾸고 PlayerPrefs에 남긴다. 규칙과는 상관없다(도메인·App은 모른다).
    /// 지금은 화면 흔들림 하나다. 소리 끄기는 <see cref="Audio.ISoundSwitch"/>가 맡는다.
    /// </summary>
    public static class ViewOptions
    {
        private const string ShakeKey = "tl.option.shake";
        private static bool _loaded;
        private static bool _screenShake = true;

        /// <summary>폭발·피격 때 화면을 흔들지. 기본은 켬. 멀미가 나는 사람은 끈다.</summary>
        public static bool ScreenShake
        {
            get
            {
                if (!_loaded)
                {
                    _screenShake = PlayerPrefs.GetInt(ShakeKey, 1) != 0;
                    _loaded = true;
                }

                return _screenShake;
            }

            set
            {
                _screenShake = value;
                _loaded = true;
                PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
