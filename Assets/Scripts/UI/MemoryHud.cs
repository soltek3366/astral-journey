using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 11 批的介面：記憶圖鑑、店家頭上的一句話。</summary>
    public partial class GameUI
    {
        bool showMemory, memTalk;   // memTalk：正在看這一關的對話（不是記憶）
        int memPick;
        Vector2 memScroll;
        GUIStyle memText;
        static readonly Color Paper = new Color(1f, 0.94f, 0.80f), Blue = new Color(0.6f, 0.9f, 1f);
        static readonly string[] ChapterNames = { "第一章　被遺忘的草原", "第二章　森林與港口", "第三章　不會天亮的夜", "第四章　暴風雨與雪", "第五章　星之彼岸" };

        void OpenMemory()
        {
            showMemory = true;
            showStages = false;
            activeNpc = null;
            memTalk = false;
            memPick = 1;
            for (int i = 1; i <= StageDatabase.Count; i++) if (StageStory.HasMemory(i)) memPick = i;   // 停在最新找回的那一段
            GameAudio.Sfx("heal");
        }

        void DrawMemory(float W, float H)
        {
            if (memText == null) memText = new GUIStyle(shadowLeft) { wordWrap = true, alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal, fontSize = 17 };
            Rect r = Reg(new Rect(W * 0.5f - 460f, H * 0.5f - 275f, 920f, 550f));
            GUI.Box(r, "");
            ShadowText(new Rect(r.x, r.y + 14f, r.width, 34f), "記憶圖鑑", Gold, shadowStyle, 26);
            ShadowText(new Rect(r.x, r.y + 48f, r.width, 20f), "找回的記憶　" + StageStory.MemoryCount + "／" + StageDatabase.Count, Paper, shadowStyle, 14);

            // 左邊：五章，每章兩段
            for (int c = 0; c < 5; c++)
            {
                float y = r.y + 78f + c * 82f;
                ShadowText(new Rect(r.x + 26f, y, 380f, 20f), ChapterNames[c], new Color(0.85f, 0.78f, 1f), shadowLeft, 13);
                for (int k = 0; k < 2; k++) MemorySlot(new Rect(r.x + 24f + k * 194f, y + 21f, 186f, 54f), c * 2 + k + 1);
            }

            // 右邊：選到的那一段
            Rect p = new Rect(r.x + 424f, r.y + 80f, 470f, 404f);
            if (Event.current.type == EventType.Repaint) { Fill(p, new Color(0.10f, 0.08f, 0.16f, 0.85f)); Fill(new Rect(p.x, p.y, p.width, 3f), MemoryStone.Warm); }
            if (StageStory.HasMemory(memPick)) DrawMemoryPage(p, memPick);
            else ShadowText(p, "這段記憶還沒有找回來。\n打贏第 " + memPick + " 關的魔王，碎片就會把它還給你。", Dim, shadowStyle, 16);
            if (GUI.Button(new Rect(r.center.x - 70f, r.yMax - 50f, 140f, 34f), "關閉")) showMemory = false;
        }

        void MemorySlot(Rect b, int no)
        {
            bool has = StageStory.HasMemory(no);
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                if (memPick == no) Fill(new Rect(b.x - 2f, b.y - 2f, b.width + 4f, b.height + 4f), MemoryStone.Warm);
                Fill(b, has ? new Color(0.23f, 0.18f, 0.32f, 1f) : new Color(0.12f, 0.12f, 0.17f, 1f));
                Vector2 c = new Vector2(b.x + 28f, b.center.y);
                if (has) DrawFace(c, 21f, "boss_" + StageDatabase.Get(no).bossId, MemoryStone.Warm);
                else { UIArt.DrawCircle(c, 21f, new Color(0.2f, 0.2f, 0.27f), UIArt.CircleFlat); Num(new Rect(c.x - 20f, c.y - 13f, 40f, 26f), "？", Color.gray, 20); }
                ShadowLabel(new Rect(b.x + 56f, b.y + 7f, b.width - 60f, 22f), has ? StageStory.Get(no).memoryTitle : "？？？", has ? Paper : Color.gray, shadowLeft, 15);
                ShadowLabel(new Rect(b.x + 56f, b.y + 29f, b.width - 60f, 18f), has ? StageDatabase.Get(no).boss + "的記憶" : "還沒找回來", Dim, shadowLeft, 12);
            }
            if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(e.mousePosition)) { memPick = no; memTalk = false; memScroll = Vector2.zero; e.Use(); }
        }

        void DrawMemoryPage(Rect p, int no)
        {
            var ch = StageStory.Get(no);
            var s = StageDatabase.Get(no);
            if (Event.current.type == EventType.Repaint) DrawFace(new Vector2(p.x + 62f, p.y + 62f), 46f, "boss_" + s.bossId, MemoryStone.Warm);
            ShadowText(new Rect(p.x + 124f, p.y + 20f, p.width - 134f, 32f), "〈" + ch.memoryTitle + "〉", Gold, shadowLeft, 23);
            ShadowText(new Rect(p.x + 124f, p.y + 52f, p.width - 134f, 20f), s.boss + "的記憶　・　" + s.place, Color.white, shadowLeft, 14);
            ShadowText(new Rect(p.x + 124f, p.y + 74f, p.width - 134f, 20f), ch.title, new Color(0.85f, 0.78f, 1f), shadowLeft, 13);

            Rect v = new Rect(p.x + 22f, p.y + 124f, p.width - 36f, p.height - 176f);
            float w = v.width - 22f;
            if (!memTalk)
            {
                float y = v.y;
                foreach (var line in ch.memory) y += Para(new Rect(v.x, y, w, 0f), line, Paper) + 12f;
                Fill(new Rect(v.x, y + 2f, w, 1f), new Color(1f, 1f, 1f, 0.2f));
                Para(new Rect(v.x, y + 14f, w, 0f), P.stats.charName + "：" + ch.clue, Blue);
            }
            else
            {
                float h = 0f;   // 先量整段多高，才知道能捲多遠
                var parts = ch.ending != null && StageEnding.Ended ? new[] { ch.open, ch.boss, ch.after, ch.ending, ch.epilogue } : new[] { ch.open, ch.boss, ch.after };
                foreach (var part in parts) { h += 30f; foreach (var l in part) h += memText.CalcHeight(new GUIContent(TalkLine(l)), w) + 6f; }
                memScroll = GUI.BeginScrollView(v, memScroll, new Rect(0f, 0f, w, h));
                float y = 0f;
                string[] head = { "出發", "魔王登場", "打贏以後", "道別", "尾聲" };
                int i = 0;
                foreach (var part in parts)
                {
                    ShadowText(new Rect(0f, y, w, 22f), "— " + head[i++] + " —", Dim, shadowLeft, 13);
                    y += 24f;
                    foreach (var l in part) y += Para(new Rect(0f, y, w, 0f), TalkLine(l), l.StartsWith("旅人|") ? Blue : l.StartsWith("旁白|") ? new Color(0.85f, 0.80f, 1f) : Color.white) + 6f;
                    y += 6f;
                }
                GUI.EndScrollView();
            }
            if (GUI.Button(new Rect(p.xMax - 164f, p.yMax - 42f, 150f, 32f), memTalk ? "看記憶" : "看這一關的對話")) { memTalk = !memTalk; memScroll = Vector2.zero; }
        }

        /// <summary>「名字|台詞」改成「名字：台詞」，旅人換成玩家的名字；旁白只留文字</summary>
        static string TalkLine(string l)
        {
            int k = l.IndexOf('|');
            string who = l.Substring(0, k);
            return who == "旁白" ? l.Substring(k + 1) : SpeakerName(who) + "：" + l.Substring(k + 1);
        }

        // 畫一段會自動換行的字，回傳用掉多高
        float Para(Rect r, string text, Color c)
        {
            r.height = memText.CalcHeight(new GUIContent(text), r.width);
            memText.normal.textColor = c;
            GUI.Label(r, text, memText);
            return r.height;
        }

        // ───────────────────────── 店家頭上的一句話 ─────────────────────────

        void DrawNpcBubble()
        {
            if (!SaveSystem.Adventure || activeNpc != null || showStages || showMemory || showMatch || StageManager.InStage) return;
            NpcShop near = null;
            float best = 4.5f;
            foreach (var n in NpcShop.All)
            {
                if (n == null || TownTalk.Shop(n.npcId, 0) == null) continue;
                Vector3 d = n.transform.position - P.transform.position; d.y = 0f;
                if (d.magnitude < best) { best = d.magnitude; near = n; }
            }
            var cam = Camera.main;
            Vector2 g;
            if (near == null || cam == null || !WorldToGUI(cam, near.HeadPos, out g)) return;
            string text = TownTalk.Shop(near.npcId, TownTalk.Mood);
            TalkPose.Chat(near.transform, text);   // 邊說邊做動作（第 19 批）
            MiniTalk(new Vector2(g.x, g.y - 38f), text, 1f);   // 跟對話一樣的泡泡（第 25 批）
        }
    }
}
