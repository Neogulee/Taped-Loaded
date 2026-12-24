using TapedLoaded.App.Views;
using TapedLoaded.Domain.Common;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && TL_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TapedLoaded.Presentation
{
    /// <summary>
    /// 키보드 입력. 구 입력 매니저와 새 Input System 중 프로젝트에서 켜진 쪽을 쓴다(NFR-06).
    /// 이동은 WASD 또는 방향키, 총 정보는 Tab 또는 I.
    /// </summary>
    public sealed class UnityInputSource : IInputSource
    {
        /// <summary>
        /// 이 설정에서 키보드를 읽을 수 있는지. Active Input Handling이 새 Input System인데 패키지가 없으면 false다.
        /// </summary>
        public static bool IsAvailable
        {
            get
            {
#if ENABLE_LEGACY_INPUT_MANAGER || (ENABLE_INPUT_SYSTEM && TL_INPUT_SYSTEM)
                return true;
#else
                return false;
#endif
            }
        }

        public Vec2 ReadMove()
        {
            float x = 0f;
            float y = 0f;

#if ENABLE_INPUT_SYSTEM && TL_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            x += Input.GetAxisRaw("Horizontal");
            y += Input.GetAxisRaw("Vertical");
#endif

            var move = new Vec2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
            return move.SqrMagnitude > 1f ? move.Normalized : move;
        }

        public bool WasGunInfoPressed()
        {
            bool pressed = false;

#if ENABLE_INPUT_SYSTEM && TL_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) pressed |= keyboard.tabKey.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I);
#endif

            return pressed;
        }

        public bool WasPausePressed()
        {
            bool pressed = false;

#if ENABLE_INPUT_SYSTEM && TL_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) pressed |= keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif

            return pressed;
        }
    }
}
