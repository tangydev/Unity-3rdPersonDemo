using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SwayingGrass
{
    /// <summary>
    /// All controls in one place. Add new actions here, then read them from any script.
    /// Works with either of Unity's input backends.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard Keys => Keyboard.current;
        static Mouse Pointer => Mouse.current;
        static Gamepad Pad => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (Keys != null)
                {
                    if (Keys.wKey.isPressed || Keys.upArrowKey.isPressed) v.y += 1;
                    if (Keys.sKey.isPressed || Keys.downArrowKey.isPressed) v.y -= 1;
                    if (Keys.dKey.isPressed || Keys.rightArrowKey.isPressed) v.x += 1;
                    if (Keys.aKey.isPressed || Keys.leftArrowKey.isPressed) v.x -= 1;
                }
                if (Pad != null) v += Pad.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1);
            }
        }

        /// <summary>Camera rotation for this frame.</summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (Pointer != null) v += Pointer.delta.ReadValue() * 0.05f;
                if (Pad != null) v += Pad.rightStick.ReadValue() * (90f * Time.unscaledDeltaTime);
                return v;
            }
        }

        public static float Zoom => Pointer != null ? Mathf.Clamp(Pointer.scroll.ReadValue().y, -1f, 1f) : 0f;
        public static bool Sprint => (Keys != null && Keys.leftShiftKey.isPressed) || (Pad != null && Pad.leftStickButton.isPressed);
        public static bool Jump => (Keys != null && Keys.spaceKey.wasPressedThisFrame) || (Pad != null && Pad.buttonSouth.wasPressedThisFrame);
        public static bool FastForwardTime => (Keys != null && Keys.tKey.isPressed) || (Pad != null && Pad.rightShoulder.isPressed);
        public static bool Click => Pointer != null && Pointer.leftButton.wasPressedThisFrame;
        public static bool Cancel => Keys != null && Keys.escapeKey.wasPressedThisFrame;
#else
        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1);
        public static Vector2 Look => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static float Zoom => Mathf.Clamp(Input.mouseScrollDelta.y, -1f, 1f);
        public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
        public static bool Jump => Input.GetKeyDown(KeyCode.Space);
        public static bool FastForwardTime => Input.GetKey(KeyCode.T);
        public static bool Click => Input.GetMouseButtonDown(0);
        public static bool Cancel => Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
