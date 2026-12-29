using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 全螢幕／視窗化（第 20 批）：第一次打開是全螢幕，之後記住選的那一種；切回視窗時回到上次的視窗大小。
    /// 標題畫面和系統選單可以選，F11 或 Alt+Enter 隨時切換。設定存在 PlayerPrefs，不寫進存檔。
    /// </summary>
    public class DisplayMode : MonoBehaviour
    {
        const string KeyFull = "FullScreen", KeyW = "WindowW", KeyH = "WindowH";
        static DisplayMode inst;
        static bool want;        // 想要的樣子
        static float wait;       // 剛切換：等畫面換好再檢查

        /// <summary>現在是不是全螢幕（剛按下去就算）</summary>
        public static bool Full { get { return wait > 0f ? want : Screen.fullScreen; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-fullscreen") >= 0) return;   // 啟動時指定了：照指定的
            Watch();
            Set(PlayerPrefs.GetInt(KeyFull, 1) == 1);
        }

        static void Watch()
        {
            if (inst != null) return;
            var go = new GameObject("DisplayMode");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<DisplayMode>();
        }

        /// <summary>切換；full = 全螢幕（用螢幕原本的解析度），否則是視窗</summary>
        public static void Set(bool full)
        {
            Watch();
            KeepSize();
            want = full;
            wait = 0.6f;
            PlayerPrefs.SetInt(KeyFull, full ? 1 : 0);
            Vector2Int d = Desktop;
            if (full) Screen.SetResolution(d.x, d.y, FullScreenMode.FullScreenWindow);
            else
            {
                int w = PlayerPrefs.GetInt(KeyW, 1280), h = PlayerPrefs.GetInt(KeyH, 720);
                if (w > d.x || h > d.y) { h = Mathf.Min(720, d.y * 4 / 5); w = h * 16 / 9; }   // 換了比較小的螢幕：縮到放得下
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
            }
            PlayerPrefs.Save();
        }

        static Vector2Int Desktop { get { return new Vector2Int(Display.main.systemWidth, Display.main.systemHeight); } }

        /// <summary>記住視窗現在多大（自己拉過大小也算）</summary>
        static void KeepSize()
        {
            if (Screen.fullScreen || Screen.width < 640 || Screen.height < 360) return;
            PlayerPrefs.SetInt(KeyW, Screen.width);
            PlayerPrefs.SetInt(KeyH, Screen.height);
        }

        void Update()
        {
            if (wait > 0f) { wait -= Time.unscaledDeltaTime; return; }
            if (GameInput.KeyDown(GKey.F11)) { Set(!Screen.fullScreen); return; }
            if (Screen.fullScreen == want) return;
            // 用 Alt+Enter 換的：一樣記住，全螢幕時用螢幕原本的解析度才不會糊
            Set(Screen.fullScreen);
        }

        void OnApplicationQuit() { if (wait <= 0f) KeepSize(); PlayerPrefs.Save(); }
    }
}
