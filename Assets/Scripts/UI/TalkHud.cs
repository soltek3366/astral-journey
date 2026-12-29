using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 對話畫面（第 25 批）：說話的人頭上冒出泡泡，旁邊是六角框的插畫頭像，尖角指著他。
    /// 看得到後面的場景，沒有上下黑邊。旁白放在畫面下方；找不到人（信、還沒露面的聲音）就放中間、沒有尖角。
    /// </summary>
    public partial class GameUI
    {
        static readonly Color TalkInk = new Color(0.227f, 0.180f, 0.204f), TalkGold = new Color(0.94f, 0.77f, 0.40f);
        static Texture2D talkBubble, talkTail, talkStar, talkPill;   // Resources/Hud/，都是 3 倍大小

        string talkSaid;          // 正在說的這一句
        int talkLine = -1;
        float talkAt;             // 這一句開始的時間（泡泡彈出來）
        Transform talkBody;       // 說話的人；null = 不在場
        float talkHigh;           // 頭頂多高

        static void TalkArt()
        {
            if (talkBubble != null) return;
            talkBubble = Resources.Load<Texture2D>("Hud/talk_bubble");
            talkTail = Resources.Load<Texture2D>("Hud/talk_tail");
            talkStar = Resources.Load<Texture2D>("Hud/talk_star");
            talkPill = Resources.Load<Texture2D>("Hud/talk_pill");
        }

        /// <summary>四個角不變形、中間拉長（圖是 3 倍大小；m = 角的大小，k = 縮放）</summary>
        static void Nine(Rect r, Texture2D t, float m, float k)
        {
            float u = m * 3f / t.width, v = m * 3f / t.height;
            m *= k;
            float px = GUI.matrix.m00;
            System.Func<float, float> snap = q => Mathf.Round(q * px) / px;   // 對齊螢幕像素，九塊中間才不會有細縫
            float[] x = { snap(r.x), snap(r.x + m), snap(r.xMax - m), snap(r.xMax) }, y = { snap(r.y), snap(r.y + m), snap(r.yMax - m), snap(r.yMax) }, tx = { 0f, u, 1f - u, 1f }, ty = { 1f, 1f - v, v, 0f };
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    GUI.DrawTextureWithTexCoords(new Rect(x[i], y[j], x[i + 1] - x[i], y[j + 1] - y[j]), t, new Rect(tx[i], ty[j + 1], tx[i + 1] - tx[i], ty[j] - ty[j + 1]));
        }

        /// <summary>米白色的泡泡</summary>
        static void TalkBox(Rect r, float k = 1f) { Nine(new Rect(r.x - 10f * k, r.y - 10f * k, r.width + 20f * k, r.height + 20f * k), talkBubble, 28f, k); }

        /// <summary>尖角：從泡泡下緣的 x 伸出去，指著 tip</summary>
        static void TalkTail(float x, float yMax, Vector2 tip, float k = 1f)
        {
            Matrix4x4 old = GUI.matrix, m = Matrix4x4.identity;
            float top = yMax - 6.3f * k, lean = Mathf.Clamp((tip.x - x) / (37f * k), -1.3f, 1.3f);
            m[0, 1] = lean; m[0, 3] = -lean * yMax;   // 往旁邊斜
            GUI.matrix = old * m;
            GUI.DrawTexture(new Rect(x - 20f * k, top, 40f * k, 48f * k), talkTail);
            GUI.matrix = old;
        }

        static void TalkStar(Vector2 c, float r, Color col)
        {
            Color old = GUI.color;
            GUI.color = new Color(col.r, col.g, col.b, col.a * old.a);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), talkStar);
            GUI.color = old;
        }

        static void TalkPill(Rect r, Color col)
        {
            Color old = GUI.color;
            GUI.color = new Color(col.r, col.g, col.b, col.a * old.a);
            Nine(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), talkPill, 20f, 1f);
            GUI.color = old;
        }

        /// <summary>兩邊有星星的長條：旁白、選擇</summary>
        static void TalkPlate(Rect r)
        {
            TalkBox(r);
            TalkStar(new Vector2(r.x, r.center.y), 17f, TalkGold);
            TalkStar(new Vector2(r.xMax, r.center.y), 17f, TalkGold);
        }

        string cutFrom, cutTo;

        /// <summary>換行：盡量在標點後面斷，詞不會被切開；最後一行不會只剩一兩個字</summary>
        string TalkLines(string text, int size, float width)
        {
            PlainLabel(Rect.zero, "", TalkInk, size, true, true);   // 準備好字型
            plain.fontSize = size;
            if (cutFrom == text) return cutTo;
            cutFrom = text; cutTo = text;
            if (plain.CalcSize(new GUIContent(text)).x <= width) return text;
            var sb = new System.Text.StringBuilder();
            string left = text;
            while (left.Length > 0)
            {
                int n = left.Length;
                while (n > 1 && plain.CalcSize(new GUIContent(left.Substring(0, n))).x > width) n--;
                if (n < left.Length)
                {
                    int full = n, keep = Mathf.Max(2, Mathf.CeilToInt(full * 0.5f));
                    for (n = full; n > keep && !(End(left[n - 1]) && !End(left[n])); n--) { }            // 往回找標點
                    if (n <= keep) for (n = Mathf.Min(full, left.Length - 3); n > 2 && End(left[n]); n--) { }   // 沒有標點：至少留三個字給下一行，標點不放在行首
                }
                sb.Append(left, 0, n);
                left = left.Substring(n);
                if (left.Length > 0) sb.Append('\n');
            }
            return cutTo = sb.ToString();
        }

        /// <summary>這一句的字要多大的地方（已經換好行）</summary>
        Vector2 TalkSize(string text, int size, float width)
        {
            string all = TalkLines(text, size, width);
            return plain.CalcSize(new GUIContent(all));
        }

        /// <summary>show = 只顯示前面幾個字（一個字一個字出現時，換行的位置不會跳）</summary>
        void TalkText(Rect r, string text, int size, float width, int show)
        {
            string all = TalkLines(text, size, width);
            plain.fontSize = size; plain.wordWrap = false; plain.normal.textColor = TalkInk; plain.alignment = TextAnchor.UpperLeft;
            int k = 0, n = 0;
            while (k < all.Length && n < show) { if (all[k] != '\n') n++; k++; }
            plain.Draw(r, all.Substring(0, k), false, false, false, false);
        }

        /// <summary>名牌的顏色跟頭像上的星星一樣</summary>
        static Color TalkTint(string face)
        {
            switch (face)
            {
                case "hero_sword": case "chr_player": case "chr_swordsman": case "brother": case "guide": return new Color(0.27f, 0.49f, 0.81f);
                case "hero_archer": case "chr_archer": case "chr_granny": case "boss_bug_queen": case "chr_item_merchant": return new Color(0.33f, 0.61f, 0.36f);
                case "pudding": case "chr_child": case "chr_merchant": case "lina": return new Color(0.90f, 0.52f, 0.19f);
                case "hero_priest": case "chr_priest": case "boss_puru_king": return new Color(0.84f, 0.35f, 0.41f);
                case "hero_axe": case "boss_boar_king": case "chr_weapon_merchant": return new Color(0.80f, 0.30f, 0.20f);
                case "boss_silver_fang": case "boss_frost_giant": case "chr_child_b": return new Color(0.30f, 0.62f, 0.78f);
                case "boss_blight_wing": return new Color(0.50f, 0.58f, 0.22f);
                default: return new Color(0.48f, 0.36f, 0.75f);
            }
        }

        /// <summary>說話的人站在哪裡</summary>
        void FindTalker(string who)
        {
            talkBody = null;
            if (who == "旅人" || (StoryMode.On && who == StoryMode.Hero)) { talkBody = (StoryMode.On ? Party.Hero : P).transform; talkHigh = 2.9f; return; }
            var mate = Party.ByName(who);      // 夥伴（第 31 批）
            if (mate != null) { talkBody = mate.transform; talkHigh = 2.9f; return; }
            if (who == "布丁" && Buddy.Now != null) { talkBody = Buddy.Now.transform; talkHigh = 1.5f; return; }
            var pose = TalkPose.Of(who);
            if (pose != null) { talkBody = pose.transform; talkHigh = pose.High; return; }
            float best = 40f;
            foreach (var m in FindObjectsByType<Monster>(FindObjectsInactive.Exclude))   // 魔王：只站著說話的時候不在怪物名單裡，所以要自己找
            {
                float d = m.data != null && m.data.name == who ? Flat(m.transform.position) : 99f;
                if (d < best) { best = d; talkBody = m.transform; talkHigh = m.HeadPos.y - m.transform.position.y; }
            }
        }

        /// <summary>泡泡的尖角指著誰的頭上（畫面座標）；不在場、在畫面外就是 false</summary>
        bool TalkTip(float W, float H, out Vector2 g)
        {
            g = Vector2.zero;
            var cam = Camera.main;
            return cam != null && talkBody != null && WorldToGUI(cam, talkBody.position + Vector3.up * talkHigh, out g) && g.x > 10f && g.x < W - 10f && g.y > -160f && g.y < H - 20f;
        }

        void DrawStory(float W, float H)
        {
            Reg(new Rect(0f, 0f, W, H));
            TalkArt();
            if (StageStory.Options != null)   // 要選了（StoryHud.cs，第 24 批）
            {
                Fill(new Rect(0f, 0f, W, H), new Color(0.06f, 0.04f, 0.12f, 0.40f));
                DrawStoryChoice(W, H);
                return;
            }
            string who = StageStory.Speaker;
            if (Event.current.type == EventType.Repaint)
            {
                if (who == "記憶")   // 回憶：畫面泛黃、四邊變亮
                {
                    Fill(new Rect(0f, 0f, W, H), new Color(1f, 0.86f, 0.55f, 0.20f));
                    if (edgeTex == null) edgeTex = MakeEdge(64);
                    Color old = GUI.color;
                    GUI.color = new Color(1f, 0.93f, 0.75f, 0.8f);
                    GUI.DrawTexture(new Rect(0f, 0f, W, H), edgeTex);
                    GUI.color = old;
                }
                if (talkSaid != StageStory.Full || talkLine != StageStory.Index) { talkSaid = StageStory.Full; talkLine = StageStory.Index; talkAt = Time.unscaledTime; FindTalker(who); }
                if (who == "旁白") DrawTell(W, H); else DrawSay(W, H, who);
            }
            Rect skip = new Rect(W - 130f, 16f, 112f, 30f);
            if (Event.current.type == EventType.Repaint)
            {
                TalkPill(skip, skip.Contains(Event.current.mousePosition) ? new Color(1f, 0.90f, 0.62f) : new Color(0.99f, 0.96f, 0.88f));
                PlainLabel(skip, "跳過 Esc", TalkInk, 14, false);
            }
            if (GUI.Button(skip, "", GUIStyle.none)) StageStory.Skip();
        }

        /// <summary>旁白：畫面下方的一張長條</summary>
        void DrawTell(float W, float H)
        {
            Vector2 s = TalkSize(StageStory.Full, 21, 640f);
            float w = Mathf.Max(320f, s.x + 84f), h = Mathf.Max(62f, s.y + 34f);
            Rect r = new Rect(W * 0.5f - w * 0.5f, H - 44f - h, w, h);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((Time.unscaledTime - talkAt) / 0.15f));
            TalkPlate(r);
            GUI.color = old;
            TalkText(new Rect(r.center.x - s.x * 0.5f, r.center.y - s.y * 0.5f - 1f, s.x + 4f, s.y), StageStory.Full, 21, 640f, StageStory.Shown);
            More(new Vector2(r.xMax - 30f, r.yMax - 15f));
        }

        /// <summary>泡泡（含頭像）的左上角：在說話的人頭上；靠近畫面邊緣就往裡面推，不會跑出去</summary>
        public static Vector2 TalkPlace(float W, float H, float all, float h, bool here, Vector2 tip)
        {
            float room = Mathf.Max(0f, 104f - h * 0.5f);   // 頭像比泡泡高，上下要多留的空間
            float x = here ? Mathf.Clamp(tip.x - all * 0.46f, 24f, Mathf.Max(24f, W - 24f - all)) : W * 0.5f - all * 0.5f;
            return new Vector2(x, Mathf.Clamp(tip.y - 37f - h, 10f + Mathf.Max(room, 26f), H - 10f - room - h));
        }

        /// <summary>找得到說話的人嗎（自動測試用）：回傳他站的地方</summary>
        public bool TalkFinds(string who, out Vector3 at)
        {
            FindTalker(who);
            at = talkBody != null ? talkBody.position : Vector3.zero;
            return talkBody != null;
        }

        /// <summary>有人說話：六角頭像＋泡泡，尖角指著他</summary>
        void DrawSay(float W, float H, string who)
        {
            const float Hex = 84f, Half = 69f;   // 頭像外框的半徑、半寬
            bool mem = who == "記憶";
            string face = SpeakerFace(who), name = mem ? "〈" + (StoryMode.On ? "不是自己的記憶" : StageStory.Get(StageStory.Playing).memoryTitle) + "〉" : SpeakerName(who);
            bool pic = Face(face) != null;
            float left = pic ? 32f : 26f, side = pic ? Half * 2f - 12f : 0f;
            Vector2 s = TalkSize(StageStory.Full, 22, 390f);
            float nameW = shadowStyle.CalcSize(new GUIContent(name)).x + 18f;
            float w = Mathf.Max(s.x + left + 34f, Mathf.Max(200f, nameW + 80f)), h = Mathf.Max(pic ? 92f : 70f, s.y + 42f), all = side + w;
            Vector2 tip;
            bool here = TalkTip(W, H, out tip) && !mem;
            if (!here) tip = new Vector2(W * 0.5f, H * 0.80f);
            Vector2 p = TalkPlace(W, H, all, h, here, tip);
            float x = p.x;
            Rect r = new Rect(x + side, p.y, w, h);

            // 彈出來
            float t = Mathf.Clamp01((Time.unscaledTime - talkAt) / 0.16f), pop = Mathf.Lerp(0.86f, 1f, 1f - (1f - t) * (1f - t));
            Vector2 at = new Vector2(tip.x, r.yMax);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(at.x * (1f - pop), at.y * (1f - pop), 0f), Quaternion.identity, new Vector3(pop, pop, 1f));
            TalkBox(r);
            if (here) TalkTail(Mathf.Clamp(tip.x, r.x + 36f, r.xMax - 36f), r.yMax, tip);
            if (pic)
            {
                Vector2 c = new Vector2(x + Half, r.center.y);
                DrawFace(c, Hex / 1.08f, face, Gold);
                TalkStar(new Vector2(r.x + 1f, c.y), 17f, TalkGold);
            }
            Rect n = new Rect(r.x + (pic ? 34f : 24f), r.y - 15f, nameW + 14f, 28f);
            TalkPill(n, TalkTint(face));
            PlainLabel(n, name, Color.white, 16, false);
            TalkText(new Rect(r.x + left, r.center.y - s.y * 0.5f + 3f, s.x + 4f, s.y), StageStory.Full, 22, 390f, StageStory.Shown);
            More(new Vector2(r.xMax - 20f, r.yMax - 17f));
            GUI.matrix = old;
        }

        /// <summary>說完了：右下角的小星星一閃一閃，點一下繼續</summary>
        static void More(Vector2 c)
        {
            if (StageStory.LineDone) TalkStar(c, 8f + 1.6f * Mathf.Sin(Time.unscaledTime * 5f), TalkGold);
        }

        /// <summary>畫面下方輕輕出現的一句話（撿到東西、機關的反應）</summary>
        void TalkNote(float W, float H, string text, float a)
        {
            TalkArt();
            Vector2 s = TalkSize(text, 16, 620f);
            Rect r = new Rect(W * 0.5f - s.x * 0.5f - 20f, H - 118f - s.y - 16f, s.x + 40f, s.y + 16f);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            TalkBox(r, 0.58f);
            TalkText(new Rect(r.x + 20f, r.y + 6f, s.x + 4f, s.y), text, 16, 620f, int.MaxValue);
            GUI.color = old;
        }

        /// <summary>走路時頭上的小泡泡（布丁、城鎮的居民），沒有頭像</summary>
        void MiniTalk(Vector2 tip, string text, float a)
        {
            TalkArt();
            Vector2 s = TalkSize(text, 15, 300f);
            Rect r = new Rect(tip.x - s.x * 0.5f - 15f, tip.y - 21f - s.y - 15f, s.x + 30f, s.y + 15f);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            TalkBox(r, 0.58f);
            TalkTail(tip.x, r.yMax, tip, 0.58f);
            TalkText(new Rect(r.x + 15f, r.y + 6f, s.x + 4f, s.y), text, 15, 300f, int.MaxValue);
            GUI.color = old;
        }
    }
}
