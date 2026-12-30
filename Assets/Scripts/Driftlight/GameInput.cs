using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// One place that knows about input, so the game works whichever input
    /// backend the project has enabled (Unity 6 projects can be on either).
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static UnityEngine.InputSystem.Keyboard K => UnityEngine.InputSystem.Keyboard.current;
        static UnityEngine.InputSystem.Mouse M => UnityEngine.InputSystem.Mouse.current;

        public static Vector2 Move()
        {
            if (K == null) return Vector2.zero;
            float x = (K.dKey.isPressed || K.rightArrowKey.isPressed ? 1 : 0) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1 : 0);
            float y = (K.wKey.isPressed || K.upArrowKey.isPressed ? 1 : 0) - (K.sKey.isPressed || K.downArrowKey.isPressed ? 1 : 0);
            return new Vector2(x, y);
        }

        public static bool DashPressed() =>
            K != null && (K.spaceKey.wasPressedThisFrame || K.leftShiftKey.wasPressedThisFrame);

        public static bool StartPressed() =>
            (K != null && K.spaceKey.wasPressedThisFrame) || (M != null && M.leftButton.wasPressedThisFrame);
#else
        public static Vector2 Move()
        {
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            return new Vector2(x, y);
        }

        public static bool DashPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);

        public static bool StartPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
    }
}
