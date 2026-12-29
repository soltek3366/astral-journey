using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 戰鬥介面（動作模式）：左上小地圖和狀態、上方中央時間與擊倒訊息、左下搖桿、下方回城與藥水、
    /// 右下攻擊＋兩個技能＋奧義、頭上的等級圓圈與分格血條。按 F10 切成點擊操作時仍用原本的介面。
    /// </summary>
    public partial class GameUI
    {
        static readonly Color Dark = new Color(0.08f, 0.08f, 0.15f, 0.85f), Violet = new Color(0.55f, 0.35f, 1f), Amber = new Color(1f, 0.80f, 0.22f),
                              Foe = new Color(1f, 0.48f, 0.16f), Leaf = new Color(0.62f, 0.92f, 0.28f), Sky = new Color(0.35f, 0.72f, 1f);

        /// <summary>左下搖桿的方向（-1～1，y 往上）；沒拖就是 0</summary>
        public static Vector2 Stick { get; private set; }
        /// <summary>正按著畫面上的攻擊鈕</summary>
        public static bool AttackHeld { get; private set; }

        static string banTitle, banSub;
        static Color banColor;
        static float banAt = -99f;
        bool stickOn;
        GUIStyle numStyle;
        readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        /// <summary>上方中央的橫幅（擊倒、奧義）</summary>
        public static void Banner(string title, string sub, Color c)
        {
            if (Quiet(title)) return;   // 單機冒險不顯示擊倒訊息（StoryHud.cs，第 24 批）
            banTitle = title; banSub = sub; banColor = c; banAt = Time.unscaledTime;
        }

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Icon(string name, Rect r, Color c)
        {
            Texture2D t;
            if (!icons.TryGetValue(name, out t)) icons[name] = t = Resources.Load<Texture2D>("Hud/" + name);
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        // 斜體粗字（數字、倒數）
        void Num(Rect r, string text, Color c, int size)
        {
            if (numStyle == null) numStyle = new GUIStyle(shadowStyle) { fontStyle = FontStyle.BoldAndItalic };
            ShadowLabel(new Rect(r.x - 1.5f, r.y, r.width, r.height), text, new Color(0f, 0f, 0f, c.a * 0.8f), numStyle, size);
            ShadowLabel(r, text, c, numStyle, size);
        }

        // ───────────────────────── 主畫面 ─────────────────────────

        void DrawBattleHud(float W, float H)
        {
            if (Solo) { DrawSoloHud(W, H); return; }   // 單機冒險（StoryHud.cs，第 24 批）
            DrawFeel(W, H);       // 受傷紅邊、反擊提示（FeelHud.cs）
            DrawMinimap(W);
            DrawBattleStatus();
            DrawClock(W);
            DrawMatchHud(W, H);   // 能量對戰的比分、能量、結果（MatchHud.cs）
            DrawBanner(W);
            DrawMiniMenu(W);
            DrawStick(H, 74f);
            DrawRecentLog(H);
            DrawBattleButtons(W, H);
            DrawHits(W, H);   // 連擊數（BreakHud.cs，第 22 批）
            if (P.Recalling && Event.current.type == EventType.Repaint)
            {
                Rect r = new Rect(W * 0.5f - 110f, H - 150f, 220f, 10f);
                UIArt.RoundBar(r, 1f - P.RecallLeft / PlayerController.RecallTime, Sky);
                Num(new Rect(r.x, r.y - 26f, r.width, 22f), "回城中 " + P.RecallLeft.ToString("0.0"), Color.white, 15);
            }
        }

        // 小地圖下面：等級、HP、SP、經驗值
        void DrawBattleStatus()
        {
            Rect r = Reg(new Rect(10f, 222f, 224f, 90f));
            if (Event.current.type != EventType.Repaint) return;
            var s = P.stats;
            UIArt.PanelLightStyle.Draw(r, false, false, false, false);
            Vector2 c = new Vector2(r.x + 38f, r.y + 38f);
            DrawFace(c, 32f, PlayerFace, Amber);
            LevelBadge(c + new Vector2(24f, 24f), 12f, s.baseLevel);
            ShadowLabel(new Rect(r.x + 80f, r.y + 5f, 136f, 20f), s.charName, Color.white, shadowLeft, 14);
            ShadowLabel(new Rect(r.x + 80f, r.y + 6f, 136f, 18f), s.jobName, new Color(0.6f, 1f, 0.6f), shadowRight, 11);
            Bar(new Rect(r.x + 80f, r.y + 27f, 136f, 17f), (float)s.hp / s.MaxHP, s.hp < s.MaxHP / 4 ? HpColor(s) : Leaf, s.hp + " / " + s.MaxHP);
            Bar(new Rect(r.x + 80f, r.y + 48f, 136f, 13f), (float)s.sp / s.MaxSP, Sky, s.sp + " / " + s.MaxSP);
            float exp = s.baseLevel >= CharacterStats.MaxLevel ? 1f : (float)((double)s.baseExp / s.ExpToNext);
            UIArt.RoundBar(new Rect(r.x + 80f, r.y + 71f, 76f, 8f), exp, Amber);
            ShadowLabel(new Rect(r.x + 158f, r.y + 65f, 58f, 20f), "EXP " + (exp * 100f).ToString("0") + "%", Amber, shadowRight, 10);
        }

        // 上方中央：遊戲內時間、地圖名字；附近有魔王時多一條大血條
        void DrawClock(float W)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!MatchManager.Active)   // 對戰時這裡改成比分和倒數
            {
                UIArt.BarBgStyle.Draw(new Rect(W * 0.5f - 52f, 4f, 104f, 30f), false, false, false, false);
                int min = Mathf.FloorToInt(DayCycle.Now * 60f) % 1440;
                Num(new Rect(W * 0.5f - 52f, 6f, 104f, 26f), (min / 60).ToString("00") + ":" + (min % 60).ToString("00"), Color.white, 18);
                ShadowLabel(new Rect(W * 0.5f - 100f, 34f, 200f, 18f), MapRegistry.Current != null ? MapRegistry.Current.name : "", new Color(0.9f, 0.95f, 1f), shadowStyle, 12);
            }
            foreach (var m in Monster.All)
            {
                if (StageManager.Active || m == null || m.IsDead || !m.data.isBoss || Vector3.Distance(m.transform.position, P.transform.position) > 20f) continue;   // 關卡的魔王血條在 StageHud.cs
                Bar(new Rect(W * 0.5f - 180f, 100f, 360f, 16f), (float)m.hp / m.MaxHP, Foe, m.data.name + Elements.Tag(Elements.Of(m.data)) + "　" + m.hp + " / " + m.MaxHP);
                break;
            }
        }

        // 擊倒、連續擊倒、奧義的橫幅：從左邊滑進來，2.2 秒後淡出
        void DrawBanner(float W)
        {
            float t = Time.unscaledTime - banAt;
            if (t > 2.2f || Event.current.type != EventType.Repaint) return;
            float a = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((2.2f - t) / 0.4f);
            float x = W * 0.5f - 150f - (1f - Mathf.Clamp01(t / 0.15f)) * 60f;
            for (int i = 0; i < 10; i++)   // 兩端淡出的色帶
            {
                float k = 1f - Mathf.Abs(i - 4.5f) / 5.5f;
                Fill(new Rect(x + i * 30f, 56f, 30f, 36f), new Color(banColor.r * 0.75f, banColor.g * 0.75f, banColor.b * 0.75f, a * (0.25f + 0.65f * k)));
            }
            Num(new Rect(x, 55f, 300f, 22f), banTitle, new Color(1f, 1f, 1f, a), 18);
            ShadowLabel(new Rect(x, 74f, 300f, 18f), banSub, new Color(1f, 0.93f, 0.7f, a), shadowStyle, 12);
        }

        // 右上：對戰＋四個小圓鈕
        void DrawMiniMenu(float W)
        {
            if (!StageManager.InStage && BattleButton(new Vector2(W - 230f, 28f), 18f, Amber, "match", null, "M", 0f, 0f, true, false)) showMatch = !showMatch;
            if (CanOpenStages && BattleButton(new Vector2(W - 276f, 28f), 18f, CrystalCol, "attack", null, "N", 0f, 0f, true, false)) showStages = !showStages;
            string[] ic = { "status", "bag", "skill", "gear" }, keys = { "C", "I", "K", "Esc" };
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = new Vector2(W - 184f + i * 46f, 28f);
                bool badge = (i == 0 && P.stats.statPoints > 0) || (i == 2 && P.stats.skillPoints > 0);
                if (BattleButton(c, 18f, new Color(0.75f, 0.8f, 0.95f), ic[i], null, keys[i], 0f, 0f, true, false))
                {
                    if (i == 0) showStatus = !showStatus;
                    else if (i == 1) showInventory = !showInventory;
                    else if (i == 2) showSkills = !showSkills;
                    else showSystem = !showSystem;
                }
                if (badge && Event.current.type == EventType.Repaint) UIArt.DrawCircle(c + new Vector2(-13f, -13f), 5.5f, new Color(1f, 0.28f, 0.2f));
            }
        }

        // 左下搖桿：可以用滑鼠拖；用 WASD 走路時也會跟著動
        void DrawStick(float H, float R)
        {
            Vector2 c = new Vector2(R + 38f, H - R - 30f);
            Reg(new Rect(c.x - R, c.y - R, R * 2f, R * 2f));
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && Vector2.Distance(e.mousePosition, c) <= R) { stickOn = true; e.Use(); }
            if (e.type != EventType.Repaint) return;
            if (!GameInput.LeftHeld) stickOn = false;
            Vector2 v = Vector2.zero;
            if (stickOn) v = Vector2.ClampMagnitude((e.mousePosition - c) / R, 1f);
            Stick = new Vector2(v.x, -v.y);
            if (!stickOn)
            {
                Vector2 k = PlayerController.KeyMove();
                v = new Vector2(k.x, -k.y) * 0.75f;
            }
            UIArt.DrawCircle(c, R, new Color(0f, 0f, 0f, 0.16f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, R, new Color(1f, 1f, 1f, 0.4f), UIArt.Ring);
            if (v.sqrMagnitude > 0.01f) UIArt.DrawCircle(c + v.normalized * R, 15f, new Color(1f, 0.92f, 0.5f, 0.8f), UIArt.Glow);
            UIArt.DrawCircle(c + v * R * 0.62f, R * 0.34f, new Color(1f, 1f, 1f, 0.88f), UIArt.CircleFlat);
        }

        // 搖桿上面：最近 6 秒的訊息（最多 4 行，慢慢淡出，不擋畫面）
        void DrawRecentLog(float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            var log = GameManager.LogLines;
            float y = H - 206f;
            for (int i = log.Count - 1, n = 0; i >= 0 && n < 4; i--, n++)
            {
                float a = Mathf.Clamp01(6f - (Time.unscaledTime - log[i].time));
                if (a <= 0f) break;
                Color c = log[i].color;
                c.a = a;
                ShadowLabel(new Rect(16f, y - n * 18f, 520f, 18f), log[i].text, c, shadowLeft, 12);
            }
        }

        // ───────────────────────── 按鈕 ─────────────────────────

        static readonly string[] SkillIcons =   // 照 SkillId 的順序
        {
            "heavy", "flameburst", "heal", "firelance", "frostlance", "thunder", "wind",
            "wave", "leap", "dance", "dragon", "spike", "chain", "meteor", "nova", "clone", "huanglong", "omni",
            "doubleshot", "arrowrain", "impactarrow", "flamearrow", "starfall",          // 弓箭手
            "shadowstrike", "venomfang", "spinblade", "shuriken", "thousand",            // 刺客
            "whirlaxe", "earthcrush", "fireaxe", "warcry", "skyaxe",                     // 斧師
            "holylight", "sanctuary", "purifyrain", "guardlight", "judgment",            // 白魔法師
            "gale", "starshield", "starburst", "timeslow", "revive", "starprayer",       // 新故事（第 33 批）
        };

        void DrawBattleButtons(float W, float H)
        {
            bool rp = Event.current.type == EventType.Repaint;
            if (rp && !GameInput.LeftHeld) AttackHeld = false;

            // 下方中央：回城、藥水
            if (BattleButton(new Vector2(W * 0.5f - 54f, H - 56f), 27f, Sky, "recall", "回城", "B", 0f, 0f, true, P.Recalling)) P.ToggleRecall();
            int potions = P.PotionCount;
            string next = P.NextPotion();
            Color pcol = next == null || next == "red_potion" ? new Color(1f, 0.35f, 0.42f) : ItemDatabase.Get(next).color;
            Vector2 pc = new Vector2(W * 0.5f + 30f, H - 56f);
            if (rp) UIArt.BarBgStyle.Draw(new Rect(pc.x, pc.y - 15f, 74f, 30f), false, false, false, false);
            if (BattleButton(pc, 27f, pcol, "potion", "藥水", "H", 0f, 0f, potions > 0, false)) P.DrinkPotion();
            if (rp) Num(new Rect(pc.x + 26f, pc.y - 14f, 48f, 28f), potions.ToString(), Amber, 20);

            // 右下：攻擊、翻滾、Q、E、奧義
            Vector2 atk = new Vector2(W - 88f, H - 88f);
            if (BattleButton(atk, 58f, Sky, "attack", null, "G", 0f, 0f, true, AttackHeld)) { AttackHeld = true; P.ActionAttack(false); }
            if (BattleButton(new Vector2(W - 178f, H - 46f), 22f, new Color(0.6f, 0.95f, 0.85f), "dodge", "翻滾", "空白", P.DodgeCooldown / 0.5f, 0f, true, false)) P.Dodge(Vector3.zero);
            SlotButton(PlayerController.SlotE, new Vector2(W - 254f, H - 78f), 41f, "E");
            SlotButton(PlayerController.SlotQ, new Vector2(W - 208f, H - 176f), 41f, "Q");
            SlotButton(PlayerController.SlotR, new Vector2(W - 88f, H - 222f), 46f, "R");
        }

        void SlotButton(int slot, Vector2 c, float r, string key)
        {
            hudSlotPos[slot] = c;   // 拖技能時用（SkillDrag.cs）
            hudSlotR[slot] = r;
            if (DraggingSkill && Event.current.type == EventType.Repaint && PlayerController.CanSlot(slot, dragSkill))
                UIArt.DrawCircle(c, r * 1.6f + Mathf.Sin(Time.unscaledTime * 8f) * 4f, Amber, UIArt.Glow);
            int i = PlayerController.SlotSkill(slot);
            var info = SkillDatabase.Get(i);
            int lv = P.skillLevels[i];
            if (lv <= 0 && StoryMode.On)      // 新故事：還沒學會的格子是空的（第 30 批）
            {
                Reg(new Rect(c.x - r, c.y - r, r * 2f, r * 2f));
                if (Event.current.type != EventType.Repaint) return;
                EmptySlot(c, r, false);
                ShadowLabel(new Rect(c.x + r * 0.5f, c.y - r - 2f, 21f, 16f), key, new Color(1f, 1f, 1f, 0.7f), shadowStyle, 11);
                return;
            }
            bool ult = slot == PlayerController.SlotR, rp = Event.current.type == EventType.Repaint;
            float charge = PlayerController.UltCharge, left = ult ? 0f : Mathf.Max(0f, P.SkillCooldown(i));
            bool ready = lv > 0 && (ult ? charge >= 1f : left <= 0f);
            Color col = ult ? Amber : info.element != null ? Magic.ElementColor(info.element) : Violet;

            // 「＋」：有技能點數就能直接升級（先判斷，才不會按到底下的技能鈕）
            Vector2 up = c + new Vector2(-r * 0.78f, r * 0.62f);
            bool canUp = P.stats.skillPoints > 0 && lv < info.maxLevel && StageProgress.CanLearn(lv);
            var e = Event.current;
            if (canUp && e.type == EventType.MouseDown && e.button == 0 && Vector2.Distance(e.mousePosition, up) <= 13f) { e.Use(); P.LevelUpSkill(i); }

            if (BattleButton(c, r, col, SkillIcons[i], info.name.Split(' ')[0], key, left / Mathf.Max(0.1f, PlayerController.SlotCooldown(i)), left, ready, ult && ready))
                P.UseSlot(slot, Vector3.zero);
            if (!rp) return;
            if (ult)
            {
                const int dots = 40;   // 外圈一顆一顆亮起來 = 集氣
                for (int k = 0; k < dots; k++)
                {
                    float a = k * Mathf.PI * 2f / dots;
                    UIArt.DrawCircle(c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (r + 5f), 3f, k < charge * dots ? Amber : new Color(0f, 0f, 0f, 0.45f), UIArt.CircleFlat);
                }
                if (charge < 1f) Num(new Rect(c.x - r, c.y - 14f, r * 2f, 28f), Mathf.FloorToInt(charge * 100f) + "%", Color.white, 20);
            }
            if (lv <= 0) ShadowLabel(new Rect(c.x - r, c.y - r * 0.75f, r * 2f, 16f), "未學", new Color(1f, 0.85f, 0.6f), shadowStyle, 11);
            if (canUp)
            {
                UIArt.DrawCircle(up, 13f + Mathf.Sin(Time.unscaledTime * 5f), Amber);
                ShadowLabel(new Rect(up.x - 13f, up.y - 12f, 26f, 24f), "＋", Color.white, circleText, 15);
            }
        }

        /// <summary>戰鬥圓鈕：深色底＋彩色外圈＋圖示＋名字；按下的瞬間就回傳 true（不用等放開）</summary>
        bool BattleButton(Vector2 c, float r, Color col, string icon, string label, string key, float cdFrac, float cdLeft, bool enabled, bool glow)
        {
            Rect rr = Reg(new Rect(c.x - r, c.y - r, r * 2f, r * 2f));
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && Vector2.Distance(e.mousePosition, c) <= r) { e.Use(); return true; }
            if (e.type != EventType.Repaint) return false;

            Color ring = enabled ? col : new Color(0.5f, 0.5f, 0.58f);
            if (glow) UIArt.DrawCircle(c, r * 1.5f + Mathf.Sin(Time.unscaledTime * 6f) * 3f, new Color(col.r, col.g, col.b, 0.75f), UIArt.Glow);
            UIArt.DrawCircle(c + new Vector2(0f, 2f), r + 3f, new Color(0f, 0f, 0f, 0.4f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, r, Dark, UIArt.CircleFlat);
            UIArt.DrawCircle(c, r - 4f, new Color(ring.r * 0.42f, ring.g * 0.42f, ring.b * 0.42f, 0.95f), UIArt.CircleFlat);
            if (rr.Contains(e.mousePosition)) UIArt.DrawCircle(c, r - 4f, new Color(1f, 1f, 1f, 0.12f), UIArt.CircleFlat);
            float s = r * 0.66f;
            Icon(icon, new Rect(c.x - s, c.y - s, s * 2f, s * 2f), enabled ? Color.Lerp(col, Color.white, 0.65f) : new Color(0.75f, 0.75f, 0.8f, 0.45f));
            UIArt.DrawCircle(c, r, ring, UIArt.Ring);
            if (cdFrac > 0f) UIArt.DrawCircleFillFromTop(c, r, cdFrac, new Color(0f, 0f, 0f, 0.6f));
            if (cdLeft > 0f) Num(new Rect(c.x - r, c.y - 18f, r * 2f, 36f), cdLeft >= 1f ? Mathf.CeilToInt(cdLeft).ToString() : cdLeft.ToString("0.0"), Color.white, r > 30f ? 26 : 16);
            if (label != null)
            {
                float w = Mathf.Max(44f, label.Length * 13f + 14f);
                Rect lr = new Rect(c.x - w * 0.5f, c.y + r - 1f, w, 18f);
                UIArt.BarBgStyle.Draw(lr, false, false, false, false);
                ShadowLabel(lr, label, Color.white, shadowStyle, 12);
            }
            if (key != null)
            {
                float w = key.Length * 9f + 12f;
                Rect kr = new Rect(c.x + r * 0.5f, c.y - r - 2f, w, 16f);
                UIArt.BarBgStyle.Draw(kr, false, false, false, false);
                ShadowLabel(kr, key, Amber, tinyCenter, 10);
            }
            return false;
        }

        // ───────────────────────── 頭上的血條 ─────────────────────────

        void DrawBattleTags(Camera cam)
        {
            if (Solo) { DrawSoloTags(cam); return; }   // 第 24 批
            Vector2 g;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                bool near = Vector3.Distance(m.transform.position, P.transform.position) <= 15f;
                if ((!near && m.hp >= m.MaxHP && !m.data.isBoss) || (m.boss != null && m.data.caster == 0)) continue;   // 關卡魔王用上方的大血條
                if (WorldToGUI(cam, m.HeadPos, out g))
                {
                    Tag(g, m.data.level, m == P.BattleTarget || m.data.isBoss || m.brain != null ? m.data.name + Elements.Tag(Elements.Of(m.data)) : null, (float)m.hp / m.MaxHP, Foe, m.data.isBoss ? 90f : 56f, -1f);
                    BreakTag(g, m);
                }
            }
            DrawMatchTags(cam);
            if (!WorldToGUI(cam, P.HeadPos, out g)) return;
            g.y -= 12f;   // 不要擋到臉
            var s = P.stats;
            Tag(g, s.baseLevel, s.charName, (float)s.hp / s.MaxHP, s.hp < s.MaxHP / 4 ? HpColor(s) : Leaf, 74f, (float)s.sp / s.MaxSP);
            if (P.Casting)
            {
                Bar(new Rect(g.x - 37f, g.y + 12f, 74f, 6f), P.CastProgress, Amber, null);
                ShadowLabel(new Rect(g.x - 90f, g.y + 17f, 180f, 18f), P.CastName.Split(' ')[0], Amber, shadowStyle, 11);
            }
        }

        // 等級圓圈＋分格血條；sp 是負的 = 不畫第二條
        void Tag(Vector2 g, int lv, string name, float frac, Color col, float w, float sp)
        {
            Rect r = new Rect(g.x - w * 0.5f + 8f, g.y - 5f, w, 9f);
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + (sp >= 0f ? 8f : 4f)), new Color(0f, 0f, 0f, 0.7f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), col);
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height * 0.4f), new Color(1f, 1f, 1f, 0.25f));
            for (float x = 14f; x < r.width - 2f; x += 14f) Fill(new Rect(r.x + x, r.y, 1f, r.height), new Color(0f, 0f, 0f, 0.5f));
            if (sp >= 0f) Fill(new Rect(r.x, r.yMax + 1f, r.width * Mathf.Clamp01(sp), 3f), Sky);
            Vector2 c = new Vector2(r.x - 8f, r.y + 4.5f);
            UIArt.DrawCircle(c, 11f, new Color(0.06f, 0.06f, 0.12f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, 11f, col, UIArt.Ring);
            Num(new Rect(c.x - 14f, c.y - 9f, 28f, 18f), lv.ToString(), Color.white, 11);
            if (name != null) ShadowLabel(new Rect(r.x - 60f, r.y - 20f, w + 120f, 18f), name, Color.white, shadowStyle, 12);
        }
    }
}
