using UnityEngine;

namespace AstralJourney
{
    /// <summary>標題畫面的狀態：顯示時玩家不能動，也不會存檔（這時的角色只是背景）</summary>
    public static class TitleScreen
    {
        public static bool Active { get; private set; }
        static bool returnRequested;

        /// <summary>GameManager 蓋世界之前決定：開遊戲、從選單回標題時顯示；帶測試參數啟動時不顯示</summary>
        public static bool Decide(bool firstBoot, string[] args)
        {
            Active = returnRequested;
            if (returnRequested) StoryMode.On = false;   // 回到標題：選了才知道玩哪一個（第 28 批）
            returnRequested = false;
            if (!firstBoot) return Active;
            Active = true;
            foreach (var a in args) if (a.EndsWith("test") || a == "-shot" || a == "-map" || a == "-goto") Active = false;
            if (System.Array.IndexOf(args, "-titletest") >= 0) Active = true;   // 測試標題畫面（第 28 批）
            return Active;
        }

        /// <summary>存檔並回到標題</summary>
        public static void Return()
        {
            if (MapTravel.Busy || PlayerController.Instance == null) return;
            returnRequested = true;
            if (StoryMode.On)   // 新故事：先存現在的位置，再換到標題的背景（第 28 批）
            {
                SaveSystem.Save(PlayerController.Instance);
                MapTravel.KeepSave = true;
                MapTravel.Go(StoryScene.Village, new Vector3(0f, 0f, -8f));
                return;
            }
            MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);   // 換地圖時會自動存檔
        }

        /// <summary>開始闖關：newGame = 從 1 級重新開始（原本的闖關存檔會先留一份備份）</summary>
        public static void StartAdventure(bool newGame)
        {
            var p = PlayerController.Instance;
            if (MapTravel.Busy || p == null) return;
            StoryMode.On = false;
            SaveSystem.Adventure = true;
            PlayerController.ActionMode = true;
            var d = newGame ? null : SaveSystem.Peek();
            if (d == null)
            {
                SaveSystem.Backup();
                p.NewCharacter();
                d = SaveSystem.Capture(p);
                d.map = MapRegistry.Town; d.px = GameManager.SpawnPoint.x; d.pz = GameManager.SpawnPoint.z;   // 標題的背景是星落村，舊版從微風湖畔開始（第 28 批）
            }
            MapTravel.Restart(d);
        }

        /// <summary>有沒有新故事的存檔</summary>
        public static bool HasStory { get { return System.IO.File.Exists(SaveSystem.StoryPath); } }

        /// <summary>新故事《星界旅程》：newGame = 從序章開始（原本的存檔會先留一份備份）</summary>
        public static void StartStory(bool newGame)
        {
            var p = PlayerController.Instance;
            if (MapTravel.Busy || p == null) return;
            StoryMode.On = true;
            var d = newGame ? null : SaveSystem.Peek();
            if (d == null)
            {
                SaveSystem.Backup();
                StoryMode.NewHero(p);
                d = SaveSystem.Capture(p);
                d.map = StoryScene.Village; d.px = StoryScene.HomeDoor.x; d.pz = StoryScene.HomeDoor.z;
            }
            MapTravel.Restart(d);
        }

        /// <summary>原本的自由探索（用原本的存檔和角色）</summary>
        public static void StartFree()
        {
            var p = PlayerController.Instance;
            if (MapTravel.Busy || p == null) return;
            StoryMode.On = false;
            SaveSystem.Adventure = false;
            var d = SaveSystem.Peek();
            if (d == null) { p.NewCharacter(); d = SaveSystem.Capture(p); }
            MapTravel.Restart(d);
        }
    }

    /// <summary>闖關的介面：標題畫面、關卡地圖、關卡目標、魔王血條、過關和失敗畫面</summary>
    public partial class GameUI
    {
        bool showStages, confirmNew;
        bool oldTitle;      // 標題的「舊版十關」那一頁（第 28 批）
        static readonly Color CrystalCol = new Color(0.66f, 0.38f, 1f), Gold = new Color(1f, 0.84f, 0.35f);
        static readonly Color[] RankCol = { Color.gray, new Color(0.55f, 0.8f, 1f), new Color(0.55f, 1f, 0.6f), new Color(1f, 0.84f, 0.3f) };

        static StageManager Stage { get { return StageManager.Instance; } }

        // ───────────────────────── 標題畫面 ─────────────────────────

        void DrawTitle(float W, float H)
        {
            Reg(new Rect(0f, 0f, W, H));
            if (Event.current.type == EventType.Repaint)
            {
                if (CameraController.Instance != null) CameraController.Instance.RotateStep(3f * Time.unscaledDeltaTime);   // 背景的城鎮慢慢轉
                Fill(new Rect(0f, 0f, W, H), new Color(0.03f, 0.03f, 0.10f, 0.42f));
                for (int i = 0; i < 8; i++) Fill(new Rect(0f, H * 0.5f + i * H * 0.0625f, W, H * 0.0625f + 1f), new Color(0.02f, 0.02f, 0.08f, 0.06f * i));
                Num(new Rect(0f, H * 0.14f, W, 100f), "星界旅程", Gold, 84);
                ShadowLabel(new Rect(0f, H * 0.14f + 104f, W, 30f), oldTitle ? "舊版十關" : "被遺忘的天空", new Color(0.9f, 0.85f, 1f), shadowStyle, 20);
            }
            VolumeRows(new Rect(24f, H - 116f, 270f, 92f));   // 音樂、音效、全螢幕／視窗化（FeelHud.cs）
            if (!oldTitle) { DrawStoryTitle(W, H); return; }
            bool has = SaveSystem.HasSaveFile(true);
            float y = H * 0.50f;
            if (confirmNew)
            {
                ShadowText(new Rect(0f, y - 8f, W, 28f), "已經有一段旅程了，要從頭開始嗎？", Color.white, shadowStyle, 18);
                if (TitleButton(W, y + 34f, "重新開始")) { confirmNew = false; TitleScreen.StartAdventure(true); }
                if (TitleButton(W, y + 88f, "取消")) confirmNew = false;
                return;
            }
            if (has) { if (TitleButton(W, y, "繼續冒險")) TitleScreen.StartAdventure(false); y += 54f; }
            if (TitleButton(W, y, "新的冒險")) { if (has) confirmNew = true; else TitleScreen.StartAdventure(true); }
            y += 54f;
            if (TitleButton(W, y, "回上一頁")) oldTitle = false;
        }

        /// <summary>標題的第一頁：新故事（第 28 批）</summary>
        void DrawStoryTitle(float W, float H)
        {
            bool has = TitleScreen.HasStory;
            float y = H * 0.50f;
            if (confirmNew)
            {
                ShadowText(new Rect(0f, y - 8f, W, 28f), "已經有一段旅程了，要從頭開始嗎？", Color.white, shadowStyle, 18);
                if (TitleButton(W, y + 34f, "重新開始")) { confirmNew = false; TitleScreen.StartStory(true); }
                if (TitleButton(W, y + 88f, "取消")) confirmNew = false;
                return;
            }
            if (has) { if (TitleButton(W, y, "繼續")) TitleScreen.StartStory(false); y += 54f; }
            if (TitleButton(W, y, "新的旅程")) { if (has) confirmNew = true; else TitleScreen.StartStory(true); }
            y += 54f;
            if (TitleButton(W, y, "舊版十關")) oldTitle = true;
            y += 54f;
            if (TitleButton(W, y, "離開遊戲")) Application.Quit();
        }

        bool TitleButton(float W, float y, string text) { return GUI.Button(new Rect(W * 0.5f - 130f, y, 260f, 44f), text); }

        // ───────────────────────── 關卡地圖 ─────────────────────────

        static bool CanOpenStages { get { return SaveSystem.Adventure && !StoryMode.On && !StageManager.InStage && !MatchManager.InArena; } }

        void DrawStageMap(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 390f, H * 0.5f - 235f, 780f, 470f));
            GUI.Box(r, "");
            if (pickNo > 0) { DrawTaskPick(r); return; }   // 已經選了一關：選任務和難度（TaskHud.cs）
            ShadowText(new Rect(r.x, r.y + 16f, r.width, 34f), "關卡地圖", Gold, shadowStyle, 26);
            ShadowText(new Rect(r.x, r.y + 50f, r.width, 22f), "打贏魔王，就會打開下一關。打過的關卡可以選難度和討伐任務", new Color(0.85f, 0.85f, 0.95f), shadowStyle, 13);
            for (int i = 0; i < StageDatabase.Count; i++)
            {
                var s = StageDatabase.Get(i + 1);
                bool open = s.no <= StageProgress.Unlocked;
                int rank = StageProgress.Rank[i];
                Rect c = new Rect(r.x + 24f + (i % 5) * 148f, r.y + 84f + (i / 5) * 166f, 140f, 156f);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(c, open ? new Color(0.16f, 0.14f, 0.30f, 0.92f) : new Color(0.10f, 0.10f, 0.14f, 0.85f));
                    Fill(new Rect(c.x, c.y, c.width, 3f), open ? CrystalCol : new Color(0.3f, 0.3f, 0.36f));
                    Num(new Rect(c.x, c.y + 10f, c.width, 34f), s.no.ToString(), open ? Color.white : Color.gray, 28);
                    ShadowLabel(new Rect(c.x, c.y + 46f, c.width, 20f), s.place, open ? Color.white : Color.gray, shadowStyle, 14);
                    ShadowLabel(new Rect(c.x, c.y + 66f, c.width, 18f), open ? "魔王　" + s.boss : "魔王　？？？", open ? new Color(0.85f, 0.7f, 1f) : Color.gray, shadowStyle, 12);
                    if (rank > 0) ShadowLabel(new Rect(c.x, c.y + 88f, c.width, 20f), "評價 " + StageProgress.RankName[rank] + "　" + Clock(StageProgress.BestTime[i]), RankCol[rank], shadowStyle, 13);
                }
                Rect b = new Rect(c.x + 14f, c.yMax - 42f, c.width - 28f, 32f);
                if (!open) ShadowText(b, "未開放", Color.gray, shadowStyle, 13);
                else if (!s.Ready) ShadowText(b, "製作中", Gold, shadowStyle, 13);
                else if (GUI.Button(b, rank > 0 ? "選擇任務" : "主線劇情")) PickStage(s.no);
            }
            if (GUI.Button(new Rect(r.center.x - 150f, r.yMax - 48f, 140f, 32f), "記憶圖鑑")) OpenMemory();
            if (GUI.Button(new Rect(r.center.x + 10f, r.yMax - 48f, 140f, 32f), "關閉")) showStages = false;
        }

        static string Clock(float sec) { int t = Mathf.FloorToInt(sec); return (t / 60) + ":" + (t % 60).ToString("00"); }

        // ───────────────────────── 關卡中 ─────────────────────────

        void DrawStageHud(float W, float H)
        {
            if (!StageManager.Active) return;
            if (Solo)   // 單機冒險（StoryHud.cs，第 24 批）
            {
                DrawSoloBoss(W);
                if (Stage.phase == StageManager.Phase.Fail) DrawSoloFail(W, H);
                else if (Stage.showResult) { if (StageManager.Diff == 0 && !StageManager.Hunt) DrawSoloResult(W, H); else DrawStageResult(W, H); }
                return;
            }
            if (Event.current.type == EventType.Repaint)
            {
                string goal = null;
                if (Stage.phase == StageManager.Phase.Area) goal = "第 " + (Stage.area + 1) + "／" + Stage.info.areas.Length + " 區　第 " + (Stage.wave + 1) + "／" + Stage.info.areas[Mathf.Min(Stage.area, Stage.info.areas.Length - 1)].waves.Length + " 波　剩 " + Stage.MobsLeft + " 隻";
                else if (Stage.phase == StageManager.Phase.Rest) goal = !Stage.supplied ? "到營火旁邊補給" : P.stats.statPoints >= 5 ? "按 C 把能力點加好，再挑戰魔王" : "往右走，挑戰魔王";
                if (goal != null)
                {
                    UIArt.BarBgStyle.Draw(new Rect(W * 0.5f - 120f, 96f, 240f, 28f), false, false, false, false);
                    ShadowLabel(new Rect(W * 0.5f - 120f, 96f, 240f, 28f), goal, Color.white, shadowStyle, 15);
                }
                if (Stage.phase == StageManager.Phase.Area) ShadowLabel(new Rect(W * 0.5f - 160f, 126f, 320f, 20f), (StageManager.Diff > 0 ? StageTask.Names[StageManager.Diff] + "　" : "") + "寶箱 " + StageManager.ChestCount + "／" + Stage.info.areas.Length, StageManager.Diff > 0 ? StageTask.Colors[StageManager.Diff] : Gold, shadowStyle, 13);
                if (Stage.boss != null && Stage.phase == StageManager.Phase.Boss)
                {
                    var m = Stage.boss;
                    Rect b = new Rect(W * 0.5f - 260f, 100f, 520f, 20f);
                    DrawFace(new Vector2(b.x - 32f, b.y + 14f), 28f, "boss_" + m.data.id, Foe);
                    DrawStunBar(new Rect(b.x, b.yMax + 4f, b.width, 6f), m.boss);
                    ShadowLabel(new Rect(b.x, b.yMax + 12f, b.width, 20f), "魔王　" + m.data.name + Elements.Tag(Elements.Of(m.data)) + (StageManager.Diff > 0 ? "（" + StageTask.Names[StageManager.Diff] + "）" : ""), StageManager.Diff > 0 ? StageTask.Colors[StageManager.Diff] : new Color(1f, 0.8f, 0.95f), shadowStyle, 14);
                    int need = StageTask.GoalCount(Stage.info.no), did = Mathf.Min(Stage.Weak, need);
                    bool big = m.Dragon != null;   // 魔龍的臉就在血條下面：額外目標移到小地圖旁邊，才不會擋住
                    ShadowLabel(big ? new Rect(240f, 14f, 260f, 20f) : new Rect(b.x, b.yMax + 54f, b.width, 20f), "額外目標：" + StageTask.Goal(Stage.info.no) + (need > 1 ? "　" + did + "／" + need : did > 0 ? "　達成" : ""), did >= need ? Good : Dim, shadowStyle, 12);
                    Bar(b, (float)m.hp / m.MaxHP, m.hp <= m.MaxHP / 2 ? new Color(1f, 0.25f, 0.2f) : Foe, m.hp + " / " + m.MaxHP);
                    if (StageManager.Diff == 0) Fill(new Rect(b.center.x - 1f, b.y, 2f, b.height), new Color(1f, 1f, 1f, 0.7f));   // 一半：魔王會生氣（困難以上一開始就生氣）
                    if (m.boss != null && BossStatus(m.boss) != null) ShadowLabel(new Rect(b.x, b.yMax + 32f, b.width, 22f), BossStatus(m.boss), Gold, shadowStyle, 15);
                }
            }
            if (Stage.phase == StageManager.Phase.Fail) DrawStageFail(W, H);
            else if (Stage.showResult) DrawStageResult(W, H);
        }

        // 過關結算 DrawStageResult 搬到 TaskHud.cs

        void DrawStageFail(float W, float H)
        {
            bool offer = StageManager.RunDeaths >= 3;
            Rect r = Reg(new Rect(W * 0.5f - 200f, H * 0.5f - 110f, 400f, offer ? 260f : 210f));
            GUI.Box(r, "");
            ShadowText(new Rect(r.x, r.y + 18f, r.width, 36f), "倒下了……", new Color(1f, 0.55f, 0.5f), shadowStyle, 26);
            ShadowText(new Rect(r.x, r.y + 56f, r.width, 22f), Stage.supplied ? "可以從補給點重新挑戰魔王，小怪不用重打" : "從第 " + (Stage.area + 1) + " 區重來，前面打完的不用重打", Color.white, shadowStyle, 14);
            if (GUI.Button(new Rect(r.x + 100f, r.y + 92f, 200f, 38f), Stage.supplied ? "再挑戰魔王" : "再試一次")) StageManager.Retry();
            if (GUI.Button(new Rect(r.x + 100f, r.y + 138f, 200f, 38f), "回城鎮")) StageManager.Leave();
            if (offer) StageManager.Blessing = GUI.Toggle(new Rect(r.x + 90f, r.y + 194f, 260f, 26f), StageManager.Blessing, " 接受旅人的祝福（受傷減少 30%）");
        }
    }
}
