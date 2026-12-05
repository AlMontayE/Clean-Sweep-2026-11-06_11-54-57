using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Roomwright.Lite.Demo
{
    /// <summary>The keys the demo uses.</summary>
    public enum LiteDemoKey { W, A, S, D, F, H, Space, Shift, Escape }

    /// <summary>
    /// Keyboard and mouse for the demo: from the Input System when it is the active input handling, otherwise from the
    /// old Input Manager, so the demo runs in either kind of project.
    /// </summary>
    public static class LiteDemoInput
    {
#if ENABLE_INPUT_SYSTEM
        static Key Map(LiteDemoKey k)
        {
            switch (k)
            {
                case LiteDemoKey.W: return Key.W;
                case LiteDemoKey.A: return Key.A;
                case LiteDemoKey.S: return Key.S;
                case LiteDemoKey.D: return Key.D;
                case LiteDemoKey.F: return Key.F;
                case LiteDemoKey.Space: return Key.Space;
                case LiteDemoKey.Shift: return Key.LeftShift;
                case LiteDemoKey.Escape: return Key.Escape;
                default: return Key.H;
            }
        }

        public static bool Down(LiteDemoKey k) => Keyboard.current != null && Keyboard.current[Map(k)].wasPressedThisFrame;
        public static bool Held(LiteDemoKey k) => Keyboard.current != null && (Keyboard.current[Map(k)].isPressed || (k == LiteDemoKey.Shift && Keyboard.current.rightShiftKey.isPressed));
        static UnityEngine.InputSystem.Controls.ButtonControl Button(int b)
        {
            var m = Mouse.current;
            return m == null ? null : b == 0 ? m.leftButton : b == 1 ? m.rightButton : m.middleButton;
        }
        public static bool MouseHeld(int b) { var c = Button(b); return c != null && c.isPressed; }
        /// <summary>Mouse movement this frame, in pixels.</summary>
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        /// <summary>Scroll this frame, in wheel notches.</summary>
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
        /// <summary>The mouse position in screen pixels (origin bottom left).</summary>
        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        static KeyCode Map(LiteDemoKey k)
        {
            switch (k)
            {
                case LiteDemoKey.Space: return KeyCode.Space;
                case LiteDemoKey.Shift: return KeyCode.LeftShift;
                case LiteDemoKey.Escape: return KeyCode.Escape;
                default: return (KeyCode)System.Enum.Parse(typeof(KeyCode), k.ToString());
            }
        }

        public static bool Down(LiteDemoKey k) => Input.GetKeyDown(Map(k));
        public static bool Held(LiteDemoKey k) => Input.GetKey(Map(k)) || (k == LiteDemoKey.Shift && Input.GetKey(KeyCode.RightShift));
        public static bool MouseHeld(int b) => Input.GetMouseButton(b);
        /// <summary>Mouse movement this frame, in pixels (roughly: the old axes are scaled by their sensitivity).</summary>
        public static Vector2 MouseDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
        /// <summary>Scroll this frame, in wheel notches.</summary>
        public static float Scroll => Input.mouseScrollDelta.y;
        /// <summary>The mouse position in screen pixels (origin bottom left).</summary>
        public static Vector2 MousePosition => Input.mousePosition;
#endif
    }
}
