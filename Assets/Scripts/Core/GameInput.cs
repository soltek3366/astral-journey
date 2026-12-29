using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace AstralJourney
{
    public enum GKey { F1, F2, F3, F4, F5, A, E, S, Insert, Escape, Z, X, Home, F6, F7, F8, F9,
                       W, D, Up, Down, Left, Right, Space, F, C, I, K, F10, F11,
                       N1, N2, N3, N4, N5, N6, N7, N8, N9, N0,   // 數字鍵 1～0（技能列）
                       Q, R, G, H, B, // 戰鬥：技能、奧義、攻擊、藥水、回城
                       T, M, N,       // 對戰：得分、開對戰視窗；闖關：關卡地圖
                       Tab, P,        // 新故事：換人操作、隊伍（第 31 批）
                       V, U }         // 新故事：終極技能、能力值（第 33 批）

    /// <summary>
    /// 輸入包裝：同時支援舊版 Input Manager 與新版 Input System，
    /// 不論專案設定為哪一種都能編譯執行。
    /// </summary>
    public static class GameInput
    {
        /// <summary>正在改名字：鍵盤只用來打字，不會走路或打開視窗</summary>
        public static bool Typing { get; private set; }

        public static void BeginTyping()
        {
            Typing = true;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.imeCompositionMode = IMECompositionMode.On;   // 可以打中文
#endif
        }

        public static void EndTyping()
        {
            Typing = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.imeCompositionMode = IMECompositionMode.Auto;
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static Key Map(GKey k)
        {
            switch (k)
            {
                case GKey.F1: return Key.F1;
                case GKey.F2: return Key.F2;
                case GKey.F3: return Key.F3;
                case GKey.F4: return Key.F4;
                case GKey.F5: return Key.F5;
                case GKey.F6: return Key.F6;
                case GKey.F7: return Key.F7;
                case GKey.F8: return Key.F8;
                case GKey.F9: return Key.F9;
                case GKey.A: return Key.A;
                case GKey.E: return Key.E;
                case GKey.S: return Key.S;
                case GKey.Insert: return Key.Insert;
                case GKey.Z: return Key.Z;
                case GKey.X: return Key.X;
                case GKey.Home: return Key.Home;
                case GKey.W: return Key.W;
                case GKey.D: return Key.D;
                case GKey.Up: return Key.UpArrow;
                case GKey.Down: return Key.DownArrow;
                case GKey.Left: return Key.LeftArrow;
                case GKey.Right: return Key.RightArrow;
                case GKey.Space: return Key.Space;
                case GKey.F: return Key.F;
                case GKey.C: return Key.C;
                case GKey.I: return Key.I;
                case GKey.K: return Key.K;
                case GKey.F10: return Key.F10;
                case GKey.F11: return Key.F11;   // 全螢幕／視窗
                case GKey.N1: return Key.Digit1;
                case GKey.N2: return Key.Digit2;
                case GKey.N3: return Key.Digit3;
                case GKey.N4: return Key.Digit4;
                case GKey.N5: return Key.Digit5;
                case GKey.N6: return Key.Digit6;
                case GKey.N7: return Key.Digit7;
                case GKey.N8: return Key.Digit8;
                case GKey.N9: return Key.Digit9;
                case GKey.N0: return Key.Digit0;
                case GKey.Q: return Key.Q;
                case GKey.R: return Key.R;
                case GKey.G: return Key.G;
                case GKey.H: return Key.H;
                case GKey.B: return Key.B;
                case GKey.T: return Key.T;
                case GKey.M: return Key.M;
                case GKey.N: return Key.N;
                case GKey.Tab: return Key.Tab;   // 換人操作（第 31 批）
                case GKey.P: return Key.P;       // 隊伍
                case GKey.V: return Key.V;
                case GKey.U: return Key.U;
                default: return Key.Escape;
            }
        }

        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool LeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool RightHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
        public static float MouseDeltaX => Mouse.current != null ? Mouse.current.delta.ReadValue().x * 0.1f : 0f;
        public static bool KeyDown(GKey k) => !Typing && Keyboard.current != null && Keyboard.current[Map(k)].wasPressedThisFrame;
        public static bool KeyHeld(GKey k) => !Typing && Keyboard.current != null && Keyboard.current[Map(k)].isPressed;
#else
        static KeyCode Map(GKey k)
        {
            switch (k)
            {
                case GKey.F1: return KeyCode.F1;
                case GKey.F2: return KeyCode.F2;
                case GKey.F3: return KeyCode.F3;
                case GKey.F4: return KeyCode.F4;
                case GKey.F5: return KeyCode.F5;
                case GKey.F6: return KeyCode.F6;
                case GKey.F7: return KeyCode.F7;
                case GKey.F8: return KeyCode.F8;
                case GKey.F9: return KeyCode.F9;
                case GKey.A: return KeyCode.A;
                case GKey.E: return KeyCode.E;
                case GKey.S: return KeyCode.S;
                case GKey.Insert: return KeyCode.Insert;
                case GKey.Z: return KeyCode.Z;
                case GKey.X: return KeyCode.X;
                case GKey.Home: return KeyCode.Home;
                case GKey.W: return KeyCode.W;
                case GKey.D: return KeyCode.D;
                case GKey.Up: return KeyCode.UpArrow;
                case GKey.Down: return KeyCode.DownArrow;
                case GKey.Left: return KeyCode.LeftArrow;
                case GKey.Right: return KeyCode.RightArrow;
                case GKey.Space: return KeyCode.Space;
                case GKey.F: return KeyCode.F;
                case GKey.C: return KeyCode.C;
                case GKey.I: return KeyCode.I;
                case GKey.K: return KeyCode.K;
                case GKey.F10: return KeyCode.F10;
                case GKey.F11: return KeyCode.F11;   // 全螢幕／視窗
                case GKey.N1: return KeyCode.Alpha1;
                case GKey.N2: return KeyCode.Alpha2;
                case GKey.N3: return KeyCode.Alpha3;
                case GKey.N4: return KeyCode.Alpha4;
                case GKey.N5: return KeyCode.Alpha5;
                case GKey.N6: return KeyCode.Alpha6;
                case GKey.N7: return KeyCode.Alpha7;
                case GKey.N8: return KeyCode.Alpha8;
                case GKey.N9: return KeyCode.Alpha9;
                case GKey.N0: return KeyCode.Alpha0;
                case GKey.Q: return KeyCode.Q;
                case GKey.R: return KeyCode.R;
                case GKey.G: return KeyCode.G;
                case GKey.H: return KeyCode.H;
                case GKey.B: return KeyCode.B;
                case GKey.T: return KeyCode.T;
                case GKey.M: return KeyCode.M;
                case GKey.N: return KeyCode.N;
                case GKey.Tab: return KeyCode.Tab;   // 換人操作（第 31 批）
                case GKey.P: return KeyCode.P;       // 隊伍
                case GKey.V: return KeyCode.V;
                case GKey.U: return KeyCode.U;
                default: return KeyCode.Escape;
            }
        }

        public static Vector2 MousePosition => Input.mousePosition;
        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool RightHeld => Input.GetMouseButton(1);
        public static float Scroll => Input.mouseScrollDelta.y;
        public static float MouseDeltaX => Input.GetAxis("Mouse X");
        public static bool KeyDown(GKey k) => !Typing && Input.GetKeyDown(Map(k));
        public static bool KeyHeld(GKey k) => !Typing && Input.GetKey(Map(k));
#endif
    }
}
