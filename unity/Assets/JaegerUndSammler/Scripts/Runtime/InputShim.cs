using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JaegerUndSammler
{
    public enum Btn { Left, Right, Middle }

    public enum KeyId { W, A, S, D, Q, E, Up, Down, Left, Right, Shift, Space, Tab, N, F, G, H, T, Plus, Minus, Digit1, Digit2, Digit3, Digit4, Escape }

    /// <summary>
    /// Thin input layer: works with the new Input System (default in Unity 6)
    /// and with the old Input Manager.
    /// </summary>
    public static class InputShim
    {
        public static Vector2 MousePosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        public static bool HasMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null;
#else
                return Input.mousePresent;
#endif
            }
        }

        /// <summary>Mouse wheel in "notches" (positive = up).</summary>
        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current == null) return 0;
                float y = Mouse.current.scroll.ReadValue().y;
                return Mathf.Clamp(y / 120f, -3f, 3f);
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static bool Held(Btn b)
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            return b == Btn.Left ? m.leftButton.isPressed : b == Btn.Right ? m.rightButton.isPressed : m.middleButton.isPressed;
#else
            return Input.GetMouseButton((int)b);
#endif
        }

        public static bool Down(Btn b)
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            return b == Btn.Left ? m.leftButton.wasPressedThisFrame : b == Btn.Right ? m.rightButton.wasPressedThisFrame : m.middleButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown((int)b);
#endif
        }

        public static bool Up(Btn b)
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            return b == Btn.Left ? m.leftButton.wasReleasedThisFrame : b == Btn.Right ? m.rightButton.wasReleasedThisFrame : m.middleButton.wasReleasedThisFrame;
#else
            return Input.GetMouseButtonUp((int)b);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Key Map(KeyId k)
        {
            switch (k)
            {
                case KeyId.W: return UnityEngine.InputSystem.Key.W; case KeyId.A: return UnityEngine.InputSystem.Key.A; case KeyId.S: return UnityEngine.InputSystem.Key.S; case KeyId.D: return UnityEngine.InputSystem.Key.D;
                case KeyId.Q: return UnityEngine.InputSystem.Key.Q; case KeyId.E: return UnityEngine.InputSystem.Key.E;
                case KeyId.Up: return UnityEngine.InputSystem.Key.UpArrow; case KeyId.Down: return UnityEngine.InputSystem.Key.DownArrow;
                case KeyId.Left: return UnityEngine.InputSystem.Key.LeftArrow; case KeyId.Right: return UnityEngine.InputSystem.Key.RightArrow;
                case KeyId.Shift: return UnityEngine.InputSystem.Key.LeftShift; case KeyId.Space: return UnityEngine.InputSystem.Key.Space; case KeyId.Tab: return UnityEngine.InputSystem.Key.Tab;
                case KeyId.N: return UnityEngine.InputSystem.Key.N; case KeyId.F: return UnityEngine.InputSystem.Key.F; case KeyId.G: return UnityEngine.InputSystem.Key.G; case KeyId.H: return UnityEngine.InputSystem.Key.H;
                case KeyId.T: return UnityEngine.InputSystem.Key.T;
                case KeyId.Plus: return UnityEngine.InputSystem.Key.NumpadPlus; case KeyId.Minus: return UnityEngine.InputSystem.Key.NumpadMinus;
                case KeyId.Digit1: return UnityEngine.InputSystem.Key.Digit1; case KeyId.Digit2: return UnityEngine.InputSystem.Key.Digit2;
                case KeyId.Digit3: return UnityEngine.InputSystem.Key.Digit3; case KeyId.Digit4: return UnityEngine.InputSystem.Key.Digit4;
                default: return UnityEngine.InputSystem.Key.Escape;
            }
        }
#else
        static KeyCode Map(KeyId k)
        {
            switch (k)
            {
                case KeyId.W: return KeyCode.W; case KeyId.A: return KeyCode.A; case KeyId.S: return KeyCode.S; case KeyId.D: return KeyCode.D;
                case KeyId.Q: return KeyCode.Q; case KeyId.E: return KeyCode.E;
                case KeyId.Up: return KeyCode.UpArrow; case KeyId.Down: return KeyCode.DownArrow;
                case KeyId.Left: return KeyCode.LeftArrow; case KeyId.Right: return KeyCode.RightArrow;
                case KeyId.Shift: return KeyCode.LeftShift; case KeyId.Space: return KeyCode.Space; case KeyId.Tab: return KeyCode.Tab;
                case KeyId.N: return KeyCode.N; case KeyId.F: return KeyCode.F; case KeyId.G: return KeyCode.G; case KeyId.H: return KeyCode.H;
                case KeyId.T: return KeyCode.T;
                case KeyId.Plus: return KeyCode.KeypadPlus; case KeyId.Minus: return KeyCode.KeypadMinus;
                case KeyId.Digit1: return KeyCode.Alpha1; case KeyId.Digit2: return KeyCode.Alpha2;
                case KeyId.Digit3: return KeyCode.Alpha3; case KeyId.Digit4: return KeyCode.Alpha4;
                default: return KeyCode.Escape;
            }
        }
#endif

        public static bool Key(KeyId k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].isPressed;
#else
            return Input.GetKey(Map(k));
#endif
        }

        public static bool KeyDown(KeyId k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb[Map(k)].wasPressedThisFrame;
#else
            return Input.GetKeyDown(Map(k));
#endif
        }

        // ------------------------------------------------------------ primary pointer (mouse, pen or first finger)

        /// <summary>Primary pointer went down this frame (left mouse button or a finger).</summary>
        public static bool PrimaryDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var p = Pointer.current;
                return p != null && p.press.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Primary pointer was released this frame.</summary>
        public static bool PrimaryUp
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var p = Pointer.current;
                return p != null && p.press.wasReleasedThisFrame;
#else
                return Input.GetMouseButtonUp(0);
#endif
            }
        }

        public static Vector2 PrimaryPosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var p = Pointer.current;
                return p != null ? p.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        // ------------------------------------------------------------ touch

        public static int TouchCount
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var ts = Touchscreen.current;
                if (ts == null) return 0;
                int n = 0;
                foreach (var t in ts.touches) if (t.press.isPressed) n++;
                return n;
#else
                return Input.touchCount;
#endif
            }
        }

        /// <summary>Position of the i-th active touch point.</summary>
        public static Vector2 TouchPosition(int i)
        {
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts == null) return Vector2.zero;
            int n = 0;
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                if (n == i) return t.position.ReadValue();
                n++;
            }
            return Vector2.zero;
#else
            return i < Input.touchCount ? Input.GetTouch(i).position : Vector2.zero;
#endif
        }
    }
}
