using UnityEngine;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>
    /// 최종 출력에 거는 부드러운 천장. 소리가 한꺼번에 많이 겹쳐 1을 넘으려 하면 딱 잘리지 않고 둥글게 눌린다.
    /// AudioListener와 같은 오브젝트에 붙으면 전체 믹스에 걸린다. 0.7 아래는 그대로 지나간다.
    /// 오디오 스레드에서 돌므로 유니티 API를 쓰지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoftClipper : MonoBehaviour
    {
        private const float Knee = 0.7f;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i];
                float magnitude = x < 0f ? -x : x;
                if (magnitude <= Knee) continue;

                // 무릎 위는 over / (1 + over)로 눌러서 1에 닿지 않게 한다. 무릎에서 기울기가 1이라 이음매가 매끄럽다.
                float over = (magnitude - Knee) / (1f - Knee);
                float shaped = Knee + (1f - Knee) * (over / (1f + over));
                data[i] = x < 0f ? -shaped : shaped;
            }
        }
    }
}
