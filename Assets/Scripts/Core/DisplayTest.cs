using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -checkdisplay 1 / 2，要真的開視窗，不能用 -batchmode）：第 20 批。
    /// 1 = 忘掉設定重新打開：預設全螢幕、切成視窗、選單放得下；2 = 再打開一次：記得是視窗和視窗的大小、切回全螢幕。
    /// 測完把設定刪掉。截圖放在 -shotdir 指定的資料夾。
    /// </summary>
    public class DisplayTest : MonoBehaviour
    {
        static int part;
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]   // 比 DisplayMode 早
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-checkdisplay");
            if (i < 0 || i + 1 >= a.Length) return;
            part = a[i + 1] == "2" ? 2 : 1;
            SaveSystem.Disabled = true;
            StageStory.Off = true;
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            if (part == 1) Forget();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Go() { if (part > 0) { var go = new GameObject("[DisplayTest]"); DontDestroyOnLoad(go); go.AddComponent<DisplayTest>(); } }

        static void Forget() { foreach (var k in new[] { "FullScreen", "WindowW", "WindowH" }) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 畫面" + (ok ? "　通過：" : "　失敗：") + what + "（" + Screen.width + "×" + Screen.height + (Screen.fullScreen ? " 全螢幕" : " 視窗") + "）");
        }

        static bool Native { get { return Screen.fullScreen && Screen.width == Display.main.systemWidth && Screen.height == Display.main.systemHeight; } }

        IEnumerator Shot(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-shotdir");
            yield return new WaitForEndOfFrame();
            if (i < 0) yield break;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(a[i + 1] + "/" + name + ".png", tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f);
            if (part == 1)
            {
                Check(Native && DisplayMode.Full, "第一次打開是全螢幕，用螢幕原本的解析度");
                yield return Shot("title_full");
                DisplayMode.Set(false);
                Check(!DisplayMode.Full, "按下「視窗化」按鈕馬上亮起來");
                yield return new WaitForSecondsRealtime(1.5f);
                Check(!Screen.fullScreen && Screen.width == 1280 && Screen.height == 720, "變成 1280×720 的視窗");
                yield return Shot("title_window");
                TitleScreen.StartAdventure(true);
                yield return StageTest.WaitMap(MapRegistry.Town);
                yield return new WaitForSecondsRealtime(1f);
                typeof(GameUI).GetField("showSystem", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(GameUI.Instance, true);   // 打開系統選單
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("menu_window");
                Screen.SetResolution(1100, 700, FullScreenMode.Windowed);   // 自己拉過視窗大小
                yield return new WaitForSecondsRealtime(1f);
            }
            else
            {
                Check(!Screen.fullScreen && !DisplayMode.Full, "再打開一次，記得是視窗");
                Check(Screen.width == 1100 && Screen.height == 700, "記得上次的視窗大小");
                DisplayMode.Set(true);
                yield return new WaitForSecondsRealtime(1.5f);
                Check(Native, "切回全螢幕");
                DisplayMode.Set(false);
                yield return new WaitForSecondsRealtime(1.5f);
                Check(!Screen.fullScreen && Screen.width == 1100, "再切成視窗，回到原本的大小");
                Screen.SetResolution(1100, 700, FullScreenMode.FullScreenWindow);   // 跟 Alt+Enter 一樣，不經過選單
                yield return new WaitForSecondsRealtime(2.5f);
                Check(Native && DisplayMode.Full && PlayerPrefs.GetInt("FullScreen", -1) == 1, "用 Alt+Enter 換成全螢幕，也會記住、解析度也對");
            }
            Debug.Log("[Test] 畫面測試完成（" + part + "）：通過 " + pass + "、失敗 " + fail);
            Application.Quit();
        }

        void OnDestroy() { if (part == 2) Forget(); }
    }
}
