using UnityEngine;

namespace AstralJourney
{
    /// <summary>隊伍的介面（第 31 批）：左上角每個人的血條、扶人的圈圈、隊伍視窗（P）</summary>
    public partial class GameUI
    {
        const float MateTop = 142f, MateStep = 40f;
        /// <summary>隊伍的血條佔了多高（地名往下移才不會蓋到）</summary>
        static float MateRows { get { return Party.InField ? (PlayerController.Members.Count - 1) * MateStep : 0f; } }

        /// <summary>左上角：其他人的臉和血量，點一下換成操作那個人</summary>
        void DrawMates()
        {
            if (!Party.InField) return;
            var e = Event.current;
            int row = 0;
            foreach (var p in PlayerController.Members)
            {
                if (p == null || p.Mine) continue;
                float y = MateTop + row * MateStep;
                Rect hit = Reg(new Rect(14f, y - 17f, 176f, 36f));
                if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition) && !p.IsDead) { e.Use(); PlayerController.Control(p); GameAudio.Sfx("ready", 0.5f); return; }
                if (e.type == EventType.Repaint)
                {
                    bool over = hit.Contains(e.mousePosition) && !p.IsDead;
                    float k = (float)p.stats.hp / Mathf.Max(1, p.stats.MaxHP);
                    var old = GUI.color;
                    if (p.IsDead) GUI.color = new Color(0.62f, 0.62f, 0.70f, 0.85f);
                    DrawFace(new Vector2(36f, y), 18f, p.memberId != null ? Party.Def(p.memberId).face : SpeakerFace(StoryMode.Hero), over ? Color.white : new Color(1f, 0.90f, 0.62f));
                    GUI.color = old;
                    ShadowLabel(new Rect(62f, y - 17f, 130f, 17f), p.stats.charName + (p.IsDead ? "　倒下了" : ""), p.IsDead ? new Color(1f, 0.62f, 0.55f) : Color.white, shadowLeft, 12);
                    UIArt.RoundBar(new Rect(62f, y + 2f, 112f, 9f), k, k < 0.25f ? new Color(1f, 0.32f, 0.26f) : new Color(0.95f, 0.42f, 0.38f));
                    if (row == 0)
                    {
                        Rect t = new Rect(180f, y - 4f, 34f, 17f);
                        UIArt.BarBgStyle.Draw(t, false, false, false, false);
                        ShadowLabel(t, "Tab", Amber, tinyCenter, 10);
                    }
                }
                row++;
            }
            if (e.type == EventType.Repaint) DrawLift();
        }

        /// <summary>扶人：倒下的人頭上一圈慢慢滿起來</summary>
        void DrawLift()
        {
            var p = Party.Lifting;
            Vector2 g;
            if (p == null || Camera.main == null || !WorldToGUI(Camera.main, p.transform.position + Vector3.up * 1.6f, out g)) return;
            UIArt.DrawCircle(g, 17f, new Color(0f, 0f, 0f, 0.45f), UIArt.CircleFlat);
            UIArt.DrawCircleFillFromTop(g, 15f, Party.LiftK, new Color(0.55f, 1f, 0.65f, 0.9f));
            UIArt.DrawCircle(g, 17f, Color.white, UIArt.Ring);
            ShadowLabel(new Rect(g.x - 60f, g.y + 18f, 120f, 18f), "扶" + p.stats.charName + "起來", Color.white, shadowStyle, 12);
        }

        // ───────────────────────── 隊伍視窗 ─────────────────────────

        bool showParty;
        string partyPick;      // 選了誰；"" = 艾倫

        /// <summary>打開隊伍視窗（自動測試、截圖用）</summary>
        public void ShowPartyForTest(bool on) { showParty = on; partyPick = null; }

        void DrawParty(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 400f, H * 0.5f - 235f, 800f, 470f));
            bool paint = Event.current.type == EventType.Repaint;
            if (paint)
            {
                PaperSheet(r, W, H);
                PlainLabel(new Rect(r.x, r.y + 16f, r.width, 34f), "一起走的人", Ink, 25, false);
                PlainLabel(new Rect(r.x, r.y + 50f, r.width, 20f), "Tab 換人操作，其他人會自己打。最多三個夥伴同行，其他人在後備。", InkSoft, 13, false);
                PlainLabel(new Rect(r.x + 34f, r.y + 250f, 200f, 22f), "後備", Ink, 17, true);
                Fill(new Rect(r.x + 84f, r.y + 262f, 420f, 1.5f), InkSoft);
            }
            if (partyPick == null) partyPick = PlayerController.Instance.memberId ?? "";
            // 上面：艾倫＋三個位置；下面：後備
            Member(new Rect(r.x + 30f, r.y + 84f, 114f, 152f), "", paint);
            int slot = 1, bench = 0;
            foreach (var m in Party.Roster)
                if (m.field) Member(new Rect(r.x + 30f + slot++ * 122f, r.y + 84f, 114f, 152f), m.id, paint);
                else Member(new Rect(r.x + 30f + bench++ * 122f, r.y + 280f, 114f, 152f), m.id, paint);
            for (; slot <= Party.Max; slot++)
            {
                Rect q = new Rect(r.x + 30f + slot * 122f, r.y + 84f, 114f, 152f);
                if (paint) { Fill(q, new Color(0.62f, 0.47f, 0.30f, 0.18f)); PlainLabel(q, "空位", InkSoft, 15, false); }
            }
            if (bench == 0 && paint) PlainLabel(new Rect(r.x + 34f, r.y + 290f, 440f, 24f), "現在沒有人在後備。", InkSoft, 14, true);

            // 右邊：選到的人
            Rect b = new Rect(r.x + 530f, r.y + 84f, 242f, 322f);
            var s = Party.Get(partyPick);
            var d = Party.Def(partyPick);
            var stats = s != null ? s.stats : Party.Hero.stats;
            var known = s != null ? s.skillLevels : Party.Hero.skillLevels;
            if (paint)
            {
                Fill(b, new Color(0.62f, 0.47f, 0.30f)); Fill(new Rect(b.x + 3f, b.y + 3f, b.width - 6f, b.height - 6f), Card);
                PlainLabel(new Rect(b.x + 16f, b.y + 12f, 210f, 28f), stats.charName, Ink, 21, true);
                PlainLabel(new Rect(b.x + 16f, b.y + 40f, 210f, 20f), (d != null ? d.title : "魔劍士") + "　Lv " + stats.baseLevel, InkSoft, 14, true);
                PlainLabel(new Rect(b.x + 16f, b.y + 62f, 210f, 20f), "體力 " + stats.hp + "／" + stats.MaxHP, Ink, 14, true);
                PlainLabel(new Rect(b.x + 16f, b.y + 88f, 212f, 64f), d != null ? d.about : "九年前的星辰祭，一個人站在村口。手比腦袋先記得怎麼揮劍。", InkSoft, 13, true, true);
                string l = ""; int n = 0;
                for (int i = 0; i < known.Length && n < 8; i++) if (known[i] > 0 && JobDatabase.Allows(stats.job, i)) { l += (n > 0 ? (n % 2 == 0 ? "\n" : "　") : "") + SkillDatabase.Get(i).name.Split(' ')[0]; n++; }
                PlainLabel(new Rect(b.x + 16f, b.y + 156f, 210f, 18f), "會的招式", InkSoft, 13, true);
                PlainLabel(new Rect(b.x + 16f, b.y + 176f, 212f, 84f), l, Ink, 14, true, true);
            }
            bool fight = Party.Fighting;
            Rect go = new Rect(b.x + 16f, b.yMax - 48f, 100f, 34f), more = new Rect(b.xMax - 116f, b.yMax - 48f, 100f, 34f);
            var body = s == null ? Party.Hero : s.field ? Party.Body(s.id) : null;
            if (body != null && Tab(go, body.Mine ? "操作中" : "換我操作", body.Mine, !body.Mine && !body.IsDead)) PlayerController.Control(body);
            if (s != null && s.field && Tab(more, "到後備", false, !fight)) Party.Swap(null, s.id);
            if (s != null && !s.field)
            {
                bool full = Party.Fielded >= Party.Max;
                if (!full && Tab(go, "上場", false, !fight)) Party.Swap(s.id, null);
                if (full && paint) PlainLabel(new Rect(b.x + 16f, b.yMax - 48f, 212f, 34f), "隊伍滿了，先讓一個人到後備", Brick, 13, false);
            }
            if (fight && s != null && paint) PlainLabel(new Rect(r.x + 530f, r.yMax - 60f, 242f, 18f), "打鬥中不能換人上場", Brick, 13, false);
            if (Tab(new Rect(r.xMax - 158f, r.yMax - 42f, 130f, 30f), "收起來（P）", false)) showParty = false;
        }

        /// <summary>隊伍視窗裡的一個人</summary>
        void Member(Rect q, string id, bool paint)
        {
            var s = Party.Get(id);
            var stats = s != null ? s.stats : Party.Hero.stats;
            string face = s != null ? Party.Def(id).face : SpeakerFace(StoryMode.Hero);
            bool on = partyPick == id, me = (PlayerController.Instance.memberId ?? "") == id;
            if (paint)
            {
                Fill(q, on ? Brick : new Color(0.62f, 0.47f, 0.30f)); Fill(new Rect(q.x + 3f, q.y + 3f, q.width - 6f, q.height - 6f), on ? new Color(1f, 0.92f, 0.70f) : q.Contains(Event.current.mousePosition) ? new Color(1f, 0.96f, 0.84f) : Card);
                DrawFace(new Vector2(q.center.x, q.y + 56f), 40f, face, me ? Brick : Gold);
                PlainLabel(new Rect(q.x, q.y + 102f, q.width, 22f), stats.charName, Ink, 16, false);
                UIArt.RoundBar(new Rect(q.x + 14f, q.y + 128f, q.width - 28f, 9f), (float)stats.hp / Mathf.Max(1, stats.MaxHP), new Color(0.95f, 0.42f, 0.38f));
            }
            if (GUI.Button(q, "", GUIStyle.none)) { partyPick = id; GameAudio.Sfx("click"); }
        }
    }
}
