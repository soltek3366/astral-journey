using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public struct LogLine
        {
            public string text;
            public Color color;
            public float time;   // 什麼時候出現的（真實秒數）
        }

        public static readonly List<LogLine> LogLines = new List<LogLine>();
        public static readonly Vector3 SpawnPoint = new Vector3(0f, 0f, -4f);

        public static void Log(string text, Color color)
        {
            LogLines.Add(new LogLine { text = text, color = color, time = Time.unscaledTime });
            if (LogLines.Count > 60) LogLines.RemoveAt(0);
        }

        static bool booted;   // 已經處理過啟動參數（換地圖會重新建立 GameManager，測試參數只處理一次）

        void Awake()
        {
            Instance = this;
            var travel = MapTravel.Pending;   // 換地圖途中帶過來的角色資料
            MapTravel.Pending = null;
            if (travel == null) LogLines.Clear();   // 換地圖時保留聊天紀錄
            // 清空所有浮動文字，避免在 Play 模式下重複顯示上次的訊息
            FloatingText.Entries.Clear();

            bool firstBoot = !booted;
            booted = true;
            var args = firstBoot ? System.Environment.GetCommandLineArgs() : new string[0];

            // 先決定要蓋哪張地圖：換地圖 → 目的地；一般啟動 → 存檔記錄的地圖（舊存檔 = 微風湖畔）
            bool title = TitleScreen.Decide(firstBoot, args);
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-map" && StoryScene.Is(args[i + 1])) StoryMode.On = true;   // 測試用：直接從新故事的地圖開始
            var data = travel ?? (title || StoryMode.On ? null : SaveSystem.Peek());   // 標題畫面不讀檔，選了才讀
            string savedMap = MapRegistry.Normalize(data != null ? data.map : null);
            string mapId = title && travel == null ? StoryScene.Village : savedMap;   // 標題的背景是星落村（第 28 批）
            // 測試用：-map east_field 直接從某張地圖開始
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-map") mapId = args[i + 1];
            var map = MapRegistry.Select(mapId);

            // 建立遊戲世界
            gameObject.AddComponent<GameUI>();
            // 建立玩家角色
            var player = WorldBuilder.Build();

            if (data != null)
            {
                player.ApplySave(data);
                if (MapTravel.Loaded) StoryGuide.ShowRecap();   // 前情提要（第 30 批）；走到別張地圖不算
                MapTravel.Loaded = false;
                if (savedMap != map.id) player.transform.position = WorldBuilder.ClampToMap(map.start);   // 用 -map 換了地圖
                if (travel == null) Log("已讀取存檔。", new Color(0.6f, 1f, 0.6f));
            }
            else if (StoryMode.On) { StoryMode.NewHero(player); player.transform.position = WorldBuilder.ClampToMap(map.start); }
            else
                player.NewCharacter();

            // 測試用：啟動參數 -outfit custom:beginner_action 可直接套用某套外觀
            if (firstBoot) Debug.Log("[Game] 啟動參數：" + string.Join(" | ", args));
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-outfit") { player.outfitChosen = true; player.SetOutfit(args[i + 1]); }
                // 測試用：-goto x z 直接傳送到某個位置（例如野狼區 -40 38）
                if (args[i] == "-goto" && i + 2 < args.Length &&
                    float.TryParse(args[i + 1], out var gx) && float.TryParse(args[i + 2], out var gz))
                    player.transform.position = WorldBuilder.ClampToMap(new Vector3(gx, 0f, gz));
            }

            if (firstBoot) TestTools.Init(gameObject, args);   // 測試用：-shot、-walktest、-questtest、-maptest

            Debug.Log("[Game] 地圖=" + map.id + " 外觀=" + player.outfit + " 位置=" + player.transform.position);
            if (travel != null)
            {
                if (!StoryMode.On) Log("來到了" + map.name + "。", new Color(1f, 0.9f, 0.5f));
                MapTravel.Arrived();
            }
            else if (!StoryMode.On)
            {
                Log("歡迎來到" + map.name + "！", new Color(1f, 0.9f, 0.5f));
                Log(PlayerController.ActionMode ? "WASD 或左鍵點地面移動、左鍵點怪物攻擊、空白鍵翻滾、F 互動，Esc 打開系統選單看操作說明。"
                                                : "左鍵移動/攻擊/撿東西，Esc 打開系統選單看操作說明。", new Color(0.8f, 0.9f, 1f));
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnApplicationQuit()
        {
            // 離開時自動存檔
            if (PlayerController.Instance != null && !PlayerController.Instance.IsDead && !TitleScreen.Active)
                SaveSystem.Save(PlayerController.Instance);
        }
    }
}
