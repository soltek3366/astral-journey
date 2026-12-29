using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralJourney
{
    /// <summary>
    /// 進入 Play 模式時自動建立整個遊戲世界。
    /// 不需要任何場景設定或美術素材：開新的空場景、按 Play 即可。
    /// 換地圖會重新載入場景，載入完成後再建立一次。
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            OldData.Bring();   // 改名以前的存檔和設定搬過來（只做一次）
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Create(); }

        static void Create()
        {
            if (GameManager.Instance != null) return;
            var go = new GameObject("[AstralJourney]");
            go.AddComponent<GameManager>();
        }
    }
}
