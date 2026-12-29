using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 單機冒險的介面（第 24 批）：畫面上只留故事需要的東西——左上臉和血量、一行目標，右上小地圖，右下技能。
    /// 不畫搖桿、時間、座標、等級圓圈、擊倒訊息、回城鈕。關卡地圖改成故事書的旅程地圖，過關畫面改成「第一章　完」。
    /// </summary>
    public partial class GameUI
    {
        /// <summary>用單機冒險的介面：主線冒險、動作操作（能量對戰的競技場、測試用的自由模式照舊）</summary>
        public static bool Solo { get { return SaveSystem.Adventure && PlayerController.ActionMode && !MatchManager.InArena; } }

        static readonly Color Ink = new Color(0.30f, 0.20f, 0.12f), InkSoft = new Color(0.30f, 0.20f, 0.12f, 0.65f), Sheet = new Color(0.95f, 0.88f, 0.72f);

        static string whisper, chapTitle, chapSub;
        static float whisperAt = -99f, chapAt = -99f;

        /// <summary>畫面下方輕輕出現的一句話（撿到東西、機關的反應）</summary>
        public static void Whisper(string text) { whisper = text; whisperAt = Time.unscaledTime; }

        /// <summary>章節開頭的大字：慢慢出現、慢慢消失</summary>
        public static void Chapter(string title, string sub) { chapTitle = title; chapSub = sub; chapAt = Time.unscaledTime; }

        /// <summary>單機冒險不顯示的橫幅：擊倒、連續擊倒、奧義名稱</summary>
        static bool Quiet(string title) { return Solo && (title == "擊倒" || title == PlayerController.UltWord || title.StartsWith(PlayerController.UltWord + "準備") || title.EndsWith("連續擊倒！")); }

        // ───────────────────────── 走路、戰鬥時的畫面 ─────────────────────────

        void DrawSoloHud(float W, float H)
        {
            DrawFeel(W, H);          // 受傷紅邊、反擊提示
            DrawSoloStatus();
            if (StoryMode.On && StoryShow.Boss != null) DrawSoloBoss(W);
            DrawMates();             // 夥伴的血量（PartyHud.cs，第 31 批）
            DrawSoloMap(W);
            DrawSoloMenu(W);
            DrawGuide(W, H);         // 水晶記號：要去哪裡（StoryGuide.cs，第 30 批）
            DrawStick(H, 58f);       // 左下的移動圓（第 30 批）
            DrawSoloSkills(W, H);
            DrawHits(W, H);
            DrawSoloLog(H);
            DrawSoloWords(W, H);
            DrawRecap(W, H);         // 前情提要（StoryGuide.cs，第 30 批）
            if (StoryMode.On) DrawStoryHud(W, H);   // 商店、世界地圖、日記、地名、村民的泡泡（StoryShopHud.cs，第 28 批）
        }

        void DrawSoloStatus()
        {
            if (Event.current.type != EventType.Repaint) return;
            var s = P.stats;
            Vector2 c = new Vector2(50f, 50f);
            DrawFace(c, 34f, PlayerFace, new Color(1f, 0.90f, 0.62f));
            bool low = s.hp < s.MaxHP / 4;
            UIArt.RoundBar(new Rect(92f, 32f, 210f, 15f), (float)s.hp / s.MaxHP, low ? HpColor(s) : new Color(0.95f, 0.42f, 0.38f));
            if (P.ShieldPart > 0f)      // 護盾：血條上面一層淡藍色的光（第 33 批）
            {
                float w = 206f * Mathf.Clamp01(P.ShieldPart);
                Fill(new Rect(94f, 33f, w, 5f), new Color(0.72f, 0.92f, 1f, 0.95f)); UIArt.DrawCircle(new Vector2(94f + w, 35.5f), 7f, new Color(0.72f, 0.92f, 1f, 0.8f), UIArt.Glow);
            }
            if (P.Kit != null) DrawPower();
            else UIArt.RoundBar(new Rect(92f, 51f, 150f, 9f), (float)s.sp / s.MaxSP, new Color(0.45f, 0.72f, 1f));
            ShadowLabel(new Rect(94f, 12f, 200f, 19f), s.charName + "　Lv " + s.baseLevel, Color.white, shadowLeft, 13);
            string goal = SoloGoal;
            if (goal == null) return;
            float fresh = StoryMode.On ? Mathf.Clamp01(1f - (StoryGuide.Age - 1.5f) / 1.5f) : 0f;      // 目標剛換：亮三秒（第 30 批）
            if (fresh > 0f) Fill(new Rect(14f, 95f, 28f + shadowLeft.CalcSize(new GUIContent(goal)).x * 1.05f + 14f, 25f), new Color(1f, 0.80f, 0.30f, 0.38f * fresh));
            Mark(new Vector2(27f, 107f), 32f + fresh * 10f);
            ShadowLabel(new Rect(42f, 96f, 420f, 22f), goal, new Color(1f, 0.95f, 0.82f), shadowLeft, 15);
        }

        /// <summary>血條下面：艾倫的星魂（還沒會用星魂之前不畫）、莉雅現在是白星還是黑星（第 33 批）</summary>
        void DrawPower()
        {
            if (P.SoulShown)
            {
                bool on = P.AwakeLeft > 0f, full = PlayerController.Soul >= PlayerController.SoulMax;
                float k = on ? P.AwakeLeft / PlayerController.AwakeTime : PlayerController.Soul / PlayerController.SoulMax, beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                if (on || (full && P.PowerKnown)) UIArt.DrawCircle(new Vector2(92f + 150f * k, 55.5f), 13f + beat * 4f, new Color(0.55f, 0.85f, 1f, 0.55f), UIArt.Glow);
                UIArt.RoundBar(new Rect(92f, 51f, 150f, 9f), k, on ? Color.Lerp(new Color(0.60f, 0.88f, 1f), Color.white, beat * 0.6f) : new Color(0.42f, 0.70f, 1f));
                ShadowLabel(new Rect(248f, 46f, 150f, 18f), on ? "覺醒 " + Mathf.CeilToInt(P.AwakeLeft) : full && P.PowerKnown ? "按 C 覺醒" : "星魂", on || (full && P.PowerKnown) ? new Color(0.80f, 0.95f, 1f) : new Color(0.75f, 0.82f, 0.95f, 0.85f), shadowLeft, 12);
            }
            else if (P.PowerKnown)
            {
                bool dark = P.DarkStar; Vector2 a = new Vector2(100f, 57f), b = new Vector2(121f, 57f);
                TalkArt();
                UIArt.DrawCircle(dark ? b : a, 14f, dark ? new Color(0.62f, 0.38f, 1f, 0.8f) : new Color(0.75f, 0.92f, 1f, 0.8f), UIArt.Glow);
                TalkStar(a, dark ? 6f : 9f, new Color(0.96f, 0.99f, 1f, dark ? 0.35f : 1f)); TalkStar(b, dark ? 9f : 6f, new Color(0.62f, 0.42f, 1f, dark ? 1f : 0.4f));
                ShadowLabel(new Rect(136f, 48f, 220f, 18f), dark ? "黑星　魔法變強" : "白星　治療變強", dark ? new Color(0.84f, 0.74f, 1f) : new Color(0.88f, 0.97f, 1f), shadowLeft, 12);
            }
        }

        /// <summary>左上那一行：現在要做什麼（一句話，沒有波數、沒有剩幾隻）</summary>
        static string SoloGoal
        {
            get
            {
                if (StoryMode.On) return StoryMode.Goal;   // 新故事（第 28 批）
                if (!StageManager.Active) return CanOpenStages ? "穿過星之門，前往下一段路" : null;
                if (Stage.phase == StageManager.Phase.Boss) return null;
                if (Stage.phase == StageManager.Phase.Rest) return Stage.supplied ? "去見" + Stage.info.boss : "在營火旁邊休息一下";
                if (Stage.phase != StageManager.Phase.Area) return null;
                return ChapterOne.Now != null ? ChapterOne.Now.Goal : Stage.MobsLeft > 0 ? "趕走擋在路上的魔物" : "繼續往前走";
            }
        }

        void DrawSoloMap(float W)
        {
            const float S = 128f;
            Rect m = Reg(new Rect(W - S - 16f, 16f, S, S));
            if (Event.current.type != EventType.Repaint) return;
            Fill(new Rect(m.x - 4f, m.y - 4f, S + 8f, S + 8f), new Color(0.93f, 0.85f, 0.66f, 0.85f));
            Fill(new Rect(m.x - 2f, m.y - 2f, S + 4f, S + 4f), new Color(0.32f, 0.22f, 0.13f, 0.95f));
            float gh = EnvironmentArt.GroundHalf, u0 = (-MapView + gh) / (2f * gh), us = MapView / gh;
            GUI.DrawTextureWithTexCoords(m, EnvironmentArt.MinimapTexture, new Rect(u0, u0, us, us));
            float k = S / (2f * MapView);
            UIArt.DrawCircle(MapPos(m, EnvironmentArt.PondCenter), EnvironmentArt.PondRadius * k, new Color(0.35f, 0.6f, 0.85f), UIArt.CircleFlat);
            if (ChapterMap.On)
            {
                Fill(new Rect(MapPos(m, new Vector3(ChapterMap.RiverX - ChapterMap.RiverHalf, 0f, 0f)).x, m.y, ChapterMap.RiverHalf * 2f * k, S), new Color(0.35f, 0.6f, 0.85f));
                if (ChapterMap.BridgeUp) { Vector2 b = MapPos(m, new Vector3(ChapterMap.RiverX, 0f, 0f)); Fill(new Rect(b.x - 5f, b.y - 2f, 10f, 4f), new Color(0.75f, 0.65f, 0.48f)); }
            }
            if (StoryScene.River)   // 星落村的河和石橋（第 28 批）
            {
                Fill(new Rect(MapPos(m, new Vector3(StoryScene.RiverX - StoryScene.RiverHalf, 0f, 0f)).x, m.y, StoryScene.RiverHalf * 2f * k, S), new Color(0.35f, 0.6f, 0.85f));
                Vector2 b = MapPos(m, new Vector3(StoryScene.RiverX, 0f, StoryScene.BridgeZ)); Fill(new Rect(b.x - 5f, b.y - 2f, 10f, 4f), new Color(0.75f, 0.65f, 0.48f));
            }
            foreach (var n in NpcShop.All) if (n != null && !string.IsNullOrEmpty(n.npcName)) UIArt.DrawCircle(MapPos(m, n.transform.position), 3f, new Color(1f, 0.86f, 0.45f));
            GuideOnMap(m);           // 要去的地方（第 30 批）
            Vector2 pp = MapPos(m, Rooms.Outside(P.transform.position));   // 在屋子裡就畫在門口
            Vector3 f = P.transform.forward;
            Matrix4x4 saved = GUI.matrix;
            Spin(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, pp);
            Fill(new Rect(pp.x - 1.5f, pp.y - 10f, 3f, 8f), Color.white);
            GUI.matrix = saved;
            UIArt.DrawCircle(pp, 4.5f, Color.white);
            UIArt.DrawCircle(pp, 3.2f, new Color(0.95f, 0.42f, 0.38f));
            ShadowLabel(new Rect(m.x - 20f, m.yMax + 5f, S + 40f, 20f), Rooms.Now != null ? Rooms.Now.name : MapRegistry.Current != null ? MapRegistry.Current.name : "", new Color(1f, 0.95f, 0.82f), shadowStyle, 13);
        }

        void DrawSoloMenu(float W)
        {
            bool tale = StoryMode.On;      // 新故事多兩個：世界地圖、日記（第 28 批）
            bool mates = tale && Party.Roster.Count > 0;      // 有夥伴以後多一個：隊伍（第 31 批）
            string[] ic = mates ? new[] { "status", "bag", "skill", "worldmap", "diary", "gear", "party" } : tale ? new[] { "status", "bag", "skill", "worldmap", "diary", "gear" } : new[] { "status", "bag", "skill", "gear" }, keys = mates ? new[] { "U", "I", "K", "M", "N", "Esc", "P" } : tale ? new[] { "U", "I", "K", "M", "N", "Esc" } : new[] { "C", "I", "K", "Esc" };
            for (int i = 0; i < ic.Length; i++)
            {
                Vector2 c = new Vector2(W - 168f, 30f + i * 37f);
                bool badge = (i == 0 && P.stats.statPoints > 0) || (i == 2 && P.stats.skillPoints > 0);
                if (BattleButton(c, 14f, new Color(0.93f, 0.85f, 0.66f), ic[i], null, keys[i], 0f, 0f, true, false))
                {
                    if (i == 0) showStatus = !showStatus;
                    else if (i == 1) showInventory = !showInventory;
                    else if (i == 2) showSkills = !showSkills;
                    else if (tale && i == 3) { showWorld = !showWorld; showDiary = false; }
                    else if (tale && i == 4) { showDiary = !showDiary; showWorld = false; diaryPage = 99; }
                    else if (i == 6) { showParty = !showParty; showWorld = showDiary = false; }
                    else showSystem = !showSystem;
                }
                if (badge && Event.current.type == EventType.Repaint) UIArt.DrawCircle(c + new Vector2(-10f, -10f), 4.5f, new Color(1f, 0.42f, 0.32f));
            }
        }

        /// <summary>右下一排：藥水、Q、E、奧義。攻擊（滑鼠左鍵、G）和翻滾（空白鍵）不另外畫鈕</summary>
        void DrawSoloSkills(float W, float H)
        {
            if (Event.current.type == EventType.Repaint && !GameInput.LeftHeld) AttackHeld = false;
            int potions = P.PotionCount;
            string next = P.NextPotion();
            bool five = PlayerController.SkillSlots == 5;
            Vector2 pc = new Vector2(W - (five ? 412f : 288f), H - 52f);
            if (BattleButton(pc, 21f, next == null ? new Color(1f, 0.35f, 0.42f) : ItemDatabase.Get(next).color, "potion", null, "H", 0f, 0f, potions > 0, false)) P.DrinkPotion();
            if (Event.current.type == EventType.Repaint) Num(new Rect(pc.x + 2f, pc.y + 4f, 30f, 22f), potions.ToString(), Color.white, 15);
            if (!five)
            {
                SlotButton(PlayerController.SlotQ, new Vector2(W - 220f, H - 60f), 29f, PlayerController.SlotName(PlayerController.SlotQ));
                SlotButton(PlayerController.SlotE, new Vector2(W - 145f, H - 60f), 29f, PlayerController.SlotName(PlayerController.SlotE));
                SlotButton(PlayerController.SlotR, new Vector2(W - 62f, H - 70f), 36f, PlayerController.SlotName(PlayerController.SlotR));
                return;
            }
            // 新故事：主動技能 Q、E、R、T，終極技能 V，上面是專屬能力 C（第 33 批）
            for (int n = 0; n < 5; n++)
            {
                int k = SlotOrder(n, 5); bool ult = k == PlayerController.SlotR;
                SlotButton(k, ult ? new Vector2(W - 60f, H - 68f) : new Vector2(W - 346f + n * 68f, H - 58f), ult ? 36f : 27f, PlayerController.SlotName(k));
            }
            if (!P.PowerKnown) return;
            bool star = !P.SoulShown, on = P.AwakeLeft > 0f, ready = star || PlayerController.Soul >= PlayerController.SoulMax;
            Color tone = star && P.DarkStar ? new Color(0.62f, 0.42f, 1f) : new Color(0.52f, 0.82f, 1f);
            if (BattleButton(new Vector2(W - 60f, H - 152f), 24f, tone, star ? "starcycle" : "awake", null, "C", star || on ? 0f : 1f - PlayerController.Soul / PlayerController.SoulMax, 0f, ready || on, on || (ready && !star))) P.UsePower();
        }

        /// <summary>左下（移動圓上面）最近的訊息：撿到東西、升級；「擊敗了誰、得到多少經驗」不顯示</summary>
        void DrawSoloLog(float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            var log = GameManager.LogLines;
            for (int i = log.Count - 1, n = 0; i >= 0 && n < 3; i--)
            {
                float a = Mathf.Clamp01(5f - (Time.unscaledTime - log[i].time));
                if (a <= 0f) break;
                if (log[i].text.StartsWith("擊敗了") || log[i].text == "遊戲已儲存。") continue;
                Color c = log[i].color;
                c.a = a;
                ShadowLabel(new Rect(20f, H - 178f - n * 20f, 520f, 20f), log[i].text, c, shadowLeft, 13);
                n++;
            }
        }

        /// <summary>章節大字、輕輕的一句話、魔王招式的提醒</summary>
        void DrawSoloWords(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - chapAt;
            if (t < 4.6f)
            {
                float a = Mathf.Clamp01(t / 0.9f) * Mathf.Clamp01((4.6f - t) / 1.1f), w = 260f * Mathf.Clamp01(t / 1.4f);
                ShadowLabel(new Rect(0f, H * 0.27f - 34f, W, 26f), chapTitle, new Color(1f, 0.88f, 0.55f, a), shadowStyle, 18);
                Fill(new Rect(W * 0.5f - w * 0.5f, H * 0.27f - 2f, w, 1.5f), new Color(1f, 0.88f, 0.55f, a * 0.8f));
                Num(new Rect(0f, H * 0.27f + 4f, W, 52f), chapSub, new Color(1f, 1f, 1f, a), 36);
            }
            t = Time.unscaledTime - whisperAt;
            if (t < 4.5f && !(StageManager.Active && (Stage.showResult || Stage.phase == StageManager.Phase.Fail)))
            {
                TalkNote(W, H, whisper, Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((4.5f - t) / 0.8f));   // 跟對話一樣的紙條（TalkHud.cs，第 25 批）
            }
            t = Time.unscaledTime - banAt;
            if (t < 2.4f && banTitle != null)
            {
                float a = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((2.4f - t) / 0.4f);
                ShadowLabel(new Rect(0f, 78f, W, 28f), banTitle, new Color(1f, 0.93f, 0.72f, a), shadowStyle, 21);
                ShadowLabel(new Rect(0f, 106f, W, 20f), banSub, new Color(1f, 1f, 1f, a * 0.9f), shadowStyle, 14);
            }
        }

        /// <summary>頭上的標記：血條只在受傷的時候出現；名字只有小頭目才有；沒有等級</summary>
        void DrawSoloTags(Camera cam)
        {
            Vector2 g;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead || (m.boss != null && m.data.caster == 0) || !WorldToGUI(cam, m.HeadPos, out g)) continue;
                if (m.hp < m.MaxHP)
                {
                    float w = m.data.elite ? 84f : 46f;
                    Fill(new Rect(g.x - w * 0.5f - 1.5f, g.y - 1.5f, w + 3f, 8f), new Color(0f, 0f, 0f, 0.55f));
                    Fill(new Rect(g.x - w * 0.5f, g.y, w * Mathf.Clamp01((float)m.hp / m.MaxHP), 5f), new Color(1f, 0.55f, 0.36f));
                    BreakTag(g, m);
                }
                if (m.data.elite && Flat(m.transform.position) < 15f) ShadowLabel(new Rect(g.x - 90f, g.y - 22f, 180f, 18f), m.data.name, new Color(1f, 0.93f, 0.72f), shadowStyle, 13);
            }
            if (P.Casting && WorldToGUI(cam, P.HeadPos, out g))
            {
                Bar(new Rect(g.x - 37f, g.y, 74f, 6f), P.CastProgress, Amber, null);
                ShadowLabel(new Rect(g.x - 90f, g.y + 6f, 180f, 18f), P.CastName.Split(' ')[0], Amber, shadowStyle, 11);
            }
            var b = Buddy.Now;
            if (b != null && b.BubbleLeft > 0f && !string.IsNullOrEmpty(b.Bubble) && WorldToGUI(cam, b.HeadPos, out g))
            {
                MiniTalk(g, b.Bubble, Mathf.Clamp01(b.BubbleLeft / 0.4f));
            }
        }

        static float Flat(Vector3 p) { Vector3 d = p - P.transform.position; d.y = 0f; return d.magnitude; }

        GUIStyle plain;
        string foldFrom, foldTo; float foldW;

        /// <summary>自己換行：句號、逗號、下引號不會單獨掉到下一行。show = 只顯示前面幾個字（一個字一個字出現時，換行的位置不會跳）</summary>
        string Fold(string s, GUIStyle st, int size, float width, int show = int.MaxValue)
        {
            if (foldFrom != s || foldW != width)
            {
                foldFrom = s; foldW = width;
                int old = st.fontSize; st.fontSize = size;
                var sb = new System.Text.StringBuilder(); string line = "";
                for (int i = 0; i < s.Length; i++)
                {
                    if (s[i] == '\n') { sb.Append(line).Append('\n'); line = ""; continue; }
                    if (line.Length > 1 && st.CalcSize(new GUIContent(line + s[i])).x > width)
                    {
                        int cut = line.Length;
                        while (cut > 1 && (End(cut < line.Length ? line[cut] : s[i]) || line[cut - 1] == '「' || line[cut - 1] == '〈')) cut--;
                        sb.Append(line.Substring(0, cut)).Append('\n'); line = line.Substring(cut);
                    }
                    line += s[i];
                }
                foldTo = sb.Append(line).ToString();
                st.fontSize = old;
            }
            if (show >= s.Length) return foldTo;
            int k = 0, n = 0;
            while (k < foldTo.Length && n < show) { if (foldTo[k] != '\n' || s[n] == '\n') n++; k++; }
            return foldTo.Substring(0, k);
        }

        static bool End(char c) { return "。，、？！」…—～：；）〉".IndexOf(c) >= 0; }

        /// <summary>沒有黑邊的字（寫在淺色紙上）</summary>
        void PlainLabel(Rect r, string text, Color c, int size, bool left, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (plain == null) plain = new GUIStyle(shadowStyle) { fontStyle = FontStyle.Bold };
            plain.fontSize = size; plain.alignment = left ? (wrap ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft) : wrap ? TextAnchor.UpperCenter : TextAnchor.MiddleCenter; plain.wordWrap = false; plain.normal.textColor = c;
            plain.Draw(r, wrap ? Fold(text, plain, size, r.width) : text, false, false, false, false);
        }

        // ───────────────────────── 魔王血條 ─────────────────────────

        void DrawSoloBoss(float W)
        {
            var m = StoryMode.On ? StoryShow.Boss : Stage.boss;      // 新故事的魔王（第 31 批）
            if (m == null || (!StoryMode.On && Stage.phase != StageManager.Phase.Boss) || Event.current.type != EventType.Repaint) return;
            Rect b = new Rect(W * 0.5f - 230f, 40f, 460f, 13f);
            ShadowLabel(new Rect(b.x, 14f, b.width, 24f), m.data.name + (StageManager.Diff > 0 ? "（" + StageTask.Names[StageManager.Diff] + "）" : ""), new Color(1f, 0.93f, 0.72f), shadowStyle, 17);
            Fill(new Rect(b.x - 2f, b.y - 2f, b.width + 4f, b.height + 4f), new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(b.x, b.y, b.width * Mathf.Clamp01((float)m.hp / m.MaxHP), b.height), m.hp <= m.MaxHP / 2 ? new Color(1f, 0.32f, 0.26f) : new Color(0.95f, 0.50f, 0.36f));
            Fill(new Rect(b.x, b.y, b.width * Mathf.Clamp01((float)m.hp / m.MaxHP), 4f), new Color(1f, 1f, 1f, 0.22f));
            DrawStunBar(new Rect(b.x, b.yMax + 4f, b.width, 5f), m.boss);
            if (m.boss != null && BossStatus(m.boss) != null) ShadowLabel(new Rect(b.x, b.yMax + 10f, b.width, 20f), BossStatus(m.boss), Gold, shadowStyle, 13);
        }

        // ───────────────────────── 選擇 ─────────────────────────

        /// <summary>劇情裡的選擇：兩張長條（TalkHud.cs），沒有「正確答案」的提示，一定要選</summary>
        void DrawStoryChoice(float W, float H)
        {
            var o = StageStory.Options;
            for (int i = 0; i < o.Length; i++)
            {
                Rect r = o.Length > 2 ? new Rect(W * 0.5f - 210f, H * 0.24f + i * 92f, 420f, 82f) : new Rect(W * 0.5f + (i == 0 ? -372f : 32f), H * 0.46f, 340f, 82f);   // 三個選項就直的排（第 31 批）
                bool on = r.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    TalkPlate(r);
                    if (on) Fill(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, r.height - 26f), new Color(1f, 0.84f, 0.45f, 0.35f));
                    PlainLabel(new Rect(r.x, r.y - 6f, r.width, r.height), o[i], TalkInk, 23, false);
                    PlainLabel(new Rect(r.x, r.yMax - 30f, r.width, 18f), (i + 1).ToString(), new Color(TalkInk.r, TalkInk.g, TalkInk.b, 0.6f), 12, false);
                }
                if (GUI.Button(r, "", GUIStyle.none)) { StageStory.Pick(i + 1); return; }
            }
        }

        // ───────────────────────── 旅程地圖 ─────────────────────────

        static readonly float[] Stops = { 92f, 330f, 212f, 236f, 322f, 356f, 462f, 270f, 590f, 354f, 716f, 246f, 640f, 126f, 492f, 134f, 356f, 112f, 214f, 100f };

        /// <summary>故事書的旅程地圖：一條路串起十個地方，還沒走到的地方蓋著霧</summary>
        void DrawJourney(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 410f, H * 0.5f - 262f, 820f, 524f));
            int here = Mathf.Min(StageProgress.Unlocked, StageDatabase.Count);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(0f, 0f, W, H), new Color(0.04f, 0.03f, 0.08f, 0.55f));
                Fill(new Rect(r.x + 7f, r.y + 9f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
                Fill(r, new Color(0.55f, 0.40f, 0.24f)); Fill(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), Sheet);
                for (int i = 0; i < 46; i++)   // 紙的斑點
                {
                    float a = Mathf.Repeat(i * 0.618f, 1f), b = Mathf.Repeat(i * 0.377f + 0.2f, 1f);
                    UIArt.DrawCircle(new Vector2(r.x + 30f + a * (r.width - 60f), r.y + 30f + b * (r.height - 60f)), 8f + i % 5 * 9f, new Color(0.72f, 0.54f, 0.32f, 0.05f), UIArt.Glow);
                }
                PlainLabel(new Rect(r.x, r.y + 14f, r.width, 34f), "走過的路", Ink, 25, false);
                for (int i = 0; i + 1 < StageDatabase.Count; i++)   // 腳印一樣的虛線
                {
                    Vector2 a = Stop(r, i), b = Stop(r, i + 1), side = new Vector2(-(b - a).y, (b - a).x) * (i % 2 == 0 ? 0.16f : -0.16f);
                    bool walked = i + 1 < here;
                    int n = Mathf.RoundToInt((b - a).magnitude / 13f);
                    for (int k = 1; k < n; k++)
                    {
                        float u = k / (float)n;
                        Vector2 p = Vector2.Lerp(a, b, u) + side * (4f * u * (1f - u));
                        UIArt.DrawCircle(p, 2.6f, walked ? new Color(0.70f, 0.28f, 0.18f, 0.9f) : new Color(0.45f, 0.34f, 0.22f, 0.35f), UIArt.CircleFlat);
                    }
                }
            }
            for (int i = 0; i < StageDatabase.Count; i++)
            {
                var s = StageDatabase.Get(i + 1);
                bool open = s.no <= StageProgress.Unlocked, done = StageProgress.Top[i] > 0;
                Vector2 c = Stop(r, i);
                const float R = 41f;
                bool over = open && Vector2.Distance(Event.current.mousePosition, c) < R + 4f;
                if (Event.current.type == EventType.Repaint)
                {
                    UIArt.DrawCircle(c + new Vector2(2f, 4f), R + 4f, new Color(0f, 0f, 0f, 0.28f), UIArt.CircleFlat);
                    UIArt.DrawCircle(c, R + 4f, open ? (over || i + 1 == here ? new Color(0.86f, 0.36f, 0.22f) : Ink) : new Color(0.62f, 0.52f, 0.40f), UIArt.CircleFlat);
                    var pic = open ? Pic("place_" + s.no.ToString("00")) : null;
                    if (pic != null) GUI.DrawTexture(new Rect(c.x - R, c.y - R, R * 2f, R * 2f), pic);
                    else
                    {
                        UIArt.DrawCircle(c, R, open ? new Color(0.48f, 0.58f, 0.36f) : new Color(0.84f, 0.77f, 0.64f), UIArt.CircleFlat);
                        if (!open) for (int k = 0; k < 4; k++) UIArt.DrawCircle(c + new Vector2(Mathf.Cos(k * 1.7f + i) * 16f, Mathf.Sin(k * 2.1f + i) * 11f), 24f, new Color(1f, 0.98f, 0.92f, 0.55f), UIArt.Glow);
                    }
                    PlainLabel(new Rect(c.x - 80f, c.y + R + 5f, 160f, 20f), open ? s.place : "？", open ? Ink : InkSoft, 14, false);
                    if (done) { UIArt.DrawCircle(c + new Vector2(30f, 28f), 11f, new Color(0.95f, 0.74f, 0.28f), UIArt.CircleFlat); PlainLabel(new Rect(c.x + 18f, c.y + 17f, 24f, 22f), "✓", Ink, 14, false); }
                    if (i + 1 == here) DrawFace(c + new Vector2(-32f, -34f + Mathf.Sin(Time.unscaledTime * 2.4f) * 2.5f), 19f, PlayerFace, new Color(0.86f, 0.36f, 0.22f));
                }
                if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); GameAudio.Sfx("click"); PickStage(s.no); pickDiff = 0; }
            }
            if (pickNo > 0) DrawJourneyPick(r);
            else
            {
                if (GUI.Button(new Rect(r.center.x - 150f, r.yMax - 50f, 140f, 32f), "想起來的事")) OpenMemory();
                if (GUI.Button(new Rect(r.center.x + 10f, r.yMax - 50f, 140f, 32f), "收起地圖")) showStages = false;
            }
        }

        static Vector2 Stop(Rect r, int i) { return new Vector2(r.x + 8f + Stops[i * 2], r.y + 32f + Stops[i * 2 + 1]); }

        readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>();
        Texture2D Pic(string name)
        {
            Texture2D t;
            if (!pics.TryGetValue(name, out t)) pics[name] = t = Resources.Load<Texture2D>("Hud/" + name);
            return t;
        }

        /// <summary>選了一個地方：像翻開那一頁。全部走完以後，才會多出困難、極限和討伐</summary>
        void DrawJourneyPick(Rect r)
        {
            var s = StageDatabase.Get(pickNo);
            var ch = StageStory.Get(pickNo);
            bool more = StageProgress.Top[StageDatabase.Count - 1] > 0, seen = StageProgress.Seen[pickNo - 1] != 0;
            Rect b = new Rect(r.center.x - 230f, r.center.y - 128f, 460f, more ? 292f : 248f);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(b.x + 6f, b.y + 8f, b.width, b.height), new Color(0f, 0f, 0f, 0.4f));
                Fill(b, new Color(0.55f, 0.40f, 0.24f)); Fill(new Rect(b.x + 4f, b.y + 4f, b.width - 8f, b.height - 8f), new Color(0.99f, 0.95f, 0.84f));
                string title = ch.title; int cut = title.IndexOf('　');
                PlainLabel(new Rect(b.x, b.y + 20f, b.width, 22f), (cut > 0 ? title.Substring(0, cut) : title) + "・" + s.place, InkSoft, 15, false);
                PlainLabel(new Rect(b.x, b.y + 46f, b.width, 36f), cut > 0 ? title.Substring(cut + 1) : "", Ink, 26, false);
                PlainLabel(new Rect(b.x + 46f, b.y + 94f, b.width - 92f, 60f), StageStory.HasMemory(pickNo) ? "想起了〈" + ch.memoryTitle + "〉。\n" + ch.memory[0] : "水晶指著這個方向。", InkSoft, 15, false, true);
            }
            float y = b.y + 162f;
            if (more)
            {
                for (int i = 0; i < 3; i++) if (Choice(new Rect(b.x + 40f + i * 96f, y, 88f, 30f), StageTask.Names[i], pickDiff == i, StageProgress.Open(s.no, i), new Color(0.86f, 0.36f, 0.22f))) pickDiff = i;
                if (Choice(new Rect(b.x + 40f + 288f, y, 92f, 30f), "討伐", pickHunt, true, new Color(0.86f, 0.36f, 0.22f))) pickHunt = !pickHunt;
                y += 44f;
            }
            if (GUI.Button(new Rect(b.x + 40f, y, 110f, 40f), "再想一下")) { pickNo = 0; return; }
            if (seen && pickDiff == 0 && !pickHunt && GUI.Button(new Rect(b.x + 160f, y, 130f, 40f), "重看故事")) { StageProgress.Seen[s.no - 1] = 0; if (s.no == 1) StageProgress.RestartChapter(); Go(s.no); return; }
            if (GUI.Button(new Rect(b.x + 300f, y, 120f, 40f), "出發")) Go(s.no);
        }

        // ───────────────────────── 一章結束、倒下 ─────────────────────────

        void DrawSoloResult(float W, float H)
        {
            var s = Stage.info;
            var ch = StageStory.Get(s.no);
            Rect r = Reg(new Rect(W * 0.5f - 250f, H * 0.5f - 205f, 500f, 410f));
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(0f, 0f, W, H), new Color(0.04f, 0.03f, 0.08f, 0.45f));
                Fill(new Rect(r.x + 7f, r.y + 9f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
                Fill(r, new Color(0.55f, 0.40f, 0.24f)); Fill(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), Sheet);
                int cut = ch.title.IndexOf('　');
                PlainLabel(new Rect(r.x, r.y + 28f, r.width, 34f), (cut > 0 ? ch.title.Substring(0, cut) : ch.title) + "　完", Ink, 27, false);
                PlainLabel(new Rect(r.x, r.y + 62f, r.width, 24f), cut > 0 ? ch.title.Substring(cut + 1) : "", InkSoft, 16, false);
                Fill(new Rect(r.center.x - 90f, r.y + 94f, 180f, 1.5f), InkSoft);
                PlainLabel(new Rect(r.x, r.y + 106f, r.width, 24f), "想起了〈" + ch.memoryTitle + "〉", new Color(0.70f, 0.28f, 0.18f), 18, false);
                PlainLabel(new Rect(r.x + 50f, r.y + 134f, r.width - 100f, 66f), ch.memory[ch.memory.Length - 1], InkSoft, 15, false, true);
                PlainLabel(new Rect(r.x + 50f, r.y + 206f, r.width - 100f, 20f), "行囊裡多了", InkSoft, 13, false);
                PlainLabel(new Rect(r.x + 40f, r.y + 228f, r.width - 80f, 62f), Stage.rewardText + "\n" + StageTask.Describe(Stage.loot), Ink, 14, false, true);
                if (Stage.rewardHint != "") PlainLabel(new Rect(r.x + 40f, r.y + 298f, r.width - 80f, 36f), Stage.rewardHint, InkSoft, 13, false, true);
            }
            if (GUI.Button(new Rect(r.center.x - 100f, r.yMax - 66f, 200f, 42f), "繼續旅程")) StageManager.Leave();
        }

        void DrawSoloFail(float W, float H)
        {
            bool offer = StageManager.RunDeaths >= 3;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(0f, 0f, W, H), new Color(0.03f, 0.02f, 0.07f, 0.72f));
                Num(new Rect(0f, H * 0.36f, W, 40f), "……還沒走完。", new Color(1f, 0.94f, 0.80f), 30);
                ShadowLabel(new Rect(0f, H * 0.36f + 46f, W, 24f), "布丁在旁邊等你站起來。", new Color(0.85f, 0.83f, 0.95f), shadowStyle, 16);
            }
            Reg(new Rect(0f, 0f, W, H));
            if (TitleButton(W, H * 0.52f, "站起來，繼續走")) StageManager.Retry();
            if (TitleButton(W, H * 0.52f + 54f, "先回城鎮休息")) StageManager.Leave();
            if (offer) StageManager.Blessing = GUI.Toggle(new Rect(W * 0.5f - 120f, H * 0.52f + 112f, 260f, 26f), StageManager.Blessing, " 帶著哥哥的祝福（受傷減少 30%）");
        }
    }
}
