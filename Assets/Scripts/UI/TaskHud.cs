using UnityEngine;

namespace AstralJourney
{
    /// <summary>任務的介面：關卡地圖點一關以後的任務選單、過關結算</summary>
    public partial class GameUI
    {
        int pickNo, pickDiff;          // 關卡地圖選了哪一關（0 = 還沒選）、哪個難度
        bool pickHunt;
        static readonly Color Dim = new Color(0.8f, 0.8f, 0.9f), Good = new Color(0.55f, 1f, 0.6f);

        /// <summary>選一關：預設停在打過的最高難度</summary>
        void PickStage(int no)
        {
            pickNo = no;
            pickHunt = false;
            pickDiff = Mathf.Max(0, StageProgress.Top[no - 1] - 1);
        }

        // 選項按鈕：選到的外面有一圈顏色
        bool Choice(Rect r, string text, bool on, bool enabled, Color c)
        {
            if (on && Event.current.type == EventType.Repaint) Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), c);
            GUI.enabled = enabled;
            bool hit = GUI.Button(r, text);
            GUI.enabled = true;
            return hit;
        }

        void DrawTaskPick(Rect r)
        {
            var s = StageDatabase.Get(pickNo);
            int top = StageProgress.Top[pickNo - 1];
            float x = r.x + 50f, w = r.width - 100f;
            ShadowText(new Rect(r.x, r.y + 14f, r.width, 34f), "第 " + s.no + " 關　" + s.place, Gold, shadowStyle, 26);
            var ch = StageStory.Get(s.no);
            ShadowText(new Rect(r.x, r.y + 48f, r.width, 22f), (ch != null ? ch.title + "　　" : "") + "魔王　" + s.boss, new Color(0.85f, 0.7f, 1f), shadowStyle, 14);

            if (Choice(new Rect(x, r.y + 84f, w * 0.5f - 8f, 42f), "主線劇情　三區小怪＋魔王", !pickHunt, true, CrystalCol)) pickHunt = false;
            if (Choice(new Rect(x + w * 0.5f + 8f, r.y + 84f, w * 0.5f - 8f, 42f), top > 0 ? "討伐任務　直接打魔王" : "討伐任務　先打贏主線", pickHunt, top > 0, CrystalCol)) pickHunt = true;

            for (int i = 0; i < 3; i++)
            {
                Rect b = new Rect(x + i * (w + 14f) / 3f, r.y + 142f, (w - 28f) / 3f, 38f);
                if (Choice(b, StageTask.Names[i], pickDiff == i, StageProgress.Open(s.no, i), StageTask.Colors[i])) pickDiff = i;
                int rank = StageProgress.RankOf(s.no, i);
                string note = !StageProgress.Open(s.no, i) ? "先打贏" + StageTask.Names[i - 1] : rank > 0 ? "評價 " + StageProgress.RankName[rank] : i == 0 ? "還沒過關" : StageTask.Levels[i];
                ShadowText(new Rect(b.x, b.yMax + 5f, b.width, 18f), note, rank > 0 ? RankCol[rank] : Color.gray, shadowStyle, 12);
            }

            float y = r.y + 214f;
            ShadowText(new Rect(x, y, w, 22f), "額外目標（每達成一個，多拿 1 個強化石；全部達成，多拿 1 個魔王素材）", Gold, shadowLeft, 14);
            for (int i = 0; i < 3; i++) ShadowText(new Rect(x + 14f, y + 24f + i * 21f, w, 20f), "・" + GoalText(s, pickHunt, pickDiff, i), Color.white, shadowLeft, 14);
            y += 94f;
            ShadowText(new Rect(x, y, w, 22f), "過關素材", Gold, shadowLeft, 14);
            ShadowText(new Rect(x + 14f, y + 22f, w, 20f), StageTask.Describe(StageTask.Base(s.no, pickDiff, pickHunt)) + (pickHunt ? "" : "　（寶箱另外算）"), Color.white, shadowLeft, 14);
            ShadowText(new Rect(x + 14f, y + 44f, w, 20f), "目前有：" + Held(s.no), Dim, shadowLeft, 12);

            float by = r.yMax - 58f;
            if (GUI.Button(new Rect(x, by, 120f, 40f), "返回")) { pickNo = 0; return; }
            bool seen = !pickHunt && pickDiff == 0 && StageProgress.Seen[s.no - 1] != 0;
            if (seen && GUI.Button(new Rect(x + 134f, by, 150f, 40f), "重看劇情出發")) { StageProgress.Seen[s.no - 1] = 0; Go(s.no); return; }
            if (GUI.Button(new Rect(x + w - 220f, by, 220f, 40f), "出發　" + StageTask.Names[pickDiff])) Go(s.no);
        }

        void Go(int no)
        {
            showStages = false;
            pickNo = 0;
            StageManager.Enter(no, pickDiff, pickHunt);
        }

        static string GoalText(StageInfo s, bool hunt, int diff, int i)
        {
            return i == 0 ? Clock(StageTask.Par(s, hunt, diff)) + " 內過關" : i == 1 ? "受傷不超過 5 次" : StageTask.Goal(s.no);
        }

        static string Held(int no)
        {
            var inv = P.inventory;
            string s = "強化石 " + inv.Count(StageTask.Stone);
            if (StageTask.Mat(no) != null) s += "、" + ItemDatabase.Get(StageTask.Mat(no)).name + " " + inv.Count(StageTask.Mat(no));
            return s + "、星核碎屑 " + inv.Count(StageTask.Shard);
        }

        // ───────────────────────── 結算 ─────────────────────────

        void DrawStageResult(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 270f, H * 0.5f - 235f, 540f, 470f));
            GUI.Box(r, "");
            ShadowText(new Rect(r.x, r.y + 14f, r.width, 40f), "第 " + Stage.info.no + " 關　" + (StageManager.Hunt ? "討伐成功！" : "過關！"), Gold, shadowStyle, 28);
            ShadowText(new Rect(r.x, r.y + 52f, r.width, 20f), (StageManager.Hunt ? "討伐任務" : "主線劇情") + "・" + StageTask.Names[StageManager.Diff], StageTask.Colors[StageManager.Diff], shadowStyle, 14);
            if (Event.current.type == EventType.Repaint) Num(new Rect(r.x + 24f, r.y + 80f, 130f, 110f), StageProgress.RankName[Stage.rank], RankCol[Stage.rank], 96);
            float x = r.x + 176f;
            ShadowText(new Rect(x, r.y + 82f, 340f, 22f), "時間 " + Clock(StageManager.RunTime) + "　受傷 " + StageManager.RunHits + " 次　倒下 " + StageManager.RunDeaths + " 次", Color.white, shadowLeft, 15);
            for (int i = 0; i < 3; i++)
            {
                bool ok = Stage.goals[i];
                ShadowText(new Rect(x, r.y + 112f + i * 25f, 60f, 22f), ok ? "達成" : "未達成", ok ? Good : Color.gray, shadowLeft, 14);
                ShadowText(new Rect(x + 62f, r.y + 112f + i * 25f, 290f, 22f), GoalText(Stage.info, StageManager.Hunt, StageManager.Diff, i), ok ? Color.white : Color.gray, shadowLeft, 14);
            }
            Rect m = new Rect(r.x + 30f, r.y + 204f, r.width - 60f, 74f);
            if (Event.current.type == EventType.Repaint) Fill(m, new Color(0.08f, 0.06f, 0.18f, 0.75f));
            ShadowText(new Rect(m.x, m.y + 6f, m.width, 22f), "獲得素材", Gold, shadowStyle, 14);
            ShadowText(new Rect(m.x, m.y + 28f, m.width, 22f), StageTask.Describe(Stage.loot), Color.white, shadowStyle, 16);
            ShadowText(new Rect(m.x, m.y + 50f, m.width, 18f), "目前有：" + Held(Stage.info.no), Dim, shadowStyle, 12);
            ShadowText(new Rect(r.x, r.y + 286f, r.width, 46f), "獲得：" + Stage.rewardText, new Color(1f, 0.93f, 0.6f), shadowStyle, 15);
            ShadowText(new Rect(r.x, r.y + 334f, r.width, 36f), Stage.rewardHint + (Stage.rewardHint != "" && Stage.opened != "" ? "\n" : "") + Stage.opened, Dim, shadowStyle, 13);
            if (GUI.Button(new Rect(r.x + 50f, r.yMax - 62f, 205f, 42f), "回城鎮")) StageManager.Leave();
            if (GUI.Button(new Rect(r.x + 285f, r.yMax - 62f, 205f, 42f), "再打一次")) StageManager.Enter(Stage.info.no, StageManager.Diff, StageManager.Hunt);
        }
    }
}
