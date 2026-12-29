using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 全部介面用 IMGUI (OnGUI) 畫，不依賴任何 UI 套件，方便雛型快速修改。
    /// 之後要做正式介面時可換成 uGUI / UI Toolkit。
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        // 介面單例
        public static GameUI Instance { get; private set; }

        static readonly List<Rect> uiRects = new List<Rect>();
        static float uiScale = 1f;

        bool showStatus, showInventory, showSkills, showSystem, showHelp = true;
        NpcShop activeNpc;

        Rect statusRect = new Rect(10, 200, 290, 484);
        Rect invRect = new Rect(310, 56, 360, 566);
        Rect skillRect = new Rect(530, 50, 430, 640);
        Vector2 skillScroll;
        Rect shopRect = new Rect(310, 70, 460, 640);
        Rect systemRect = new Rect(0, 0, 500, 690);
        Rect guideRect = new Rect(0, 0, 320, 330);
        Vector2 invScroll, buyScroll, sellScroll;

        GUIStyle small, bold, centerSmall, shadowStyle, bigShadowStyle, wrapSmall;
        bool stylesReady;

        static PlayerController P { get { return PlayerController.Instance; } }

        // ───────────────────────── 初始化 ─────────────────────────
        void Awake()
        {
            Instance = this;
            GameInput.EndTyping();
            Stick = Vector2.zero;
            AttackHeld = false;
            if (PlayerController.ActionMode) showHelp = false;   // 戰鬥介面的按鈕上就有按鍵；Esc 選單可以再打開說明
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ───────────────────────── 遊戲邏輯 ─────────────────────────
        void Update()
        {
            // 讓浮動文字隨時間消失
            FloatingText.Tick(Time.deltaTime);
            if (GameInput.LeftDown && IsPointerOverUI()) GameAudio.Sfx("click");
            if (newName != null && !showStatus) EndName(false);   // 改名字改到一半就關掉視窗：不改，鍵盤恢復正常
            if (TitleScreen.Active || StageStory.Active || StoryShow.Busy || StageEnding.Busy) return;   // 播劇情時按鍵只用來看下一句
            if (StoryMode.On && (StoryTown.Dark || StoryKeys())) return;   // 商店、世界地圖、日記（StoryShopHud.cs，第 28 批）
            bool act = PlayerController.ActionMode;   // 動作模式的 A、S 拿去走路：改用 C、I、K
            if (GameInput.KeyDown(StoryMode.On ? GKey.U : act ? GKey.C : GKey.A)) showStatus = !showStatus;
            if (GameInput.KeyDown(act ? GKey.I : GKey.E)) showInventory = !showInventory;
            if (GameInput.KeyDown(act ? GKey.K : GKey.S)) showSkills = !showSkills;
            if (act && !Solo && GameInput.KeyDown(GKey.M) && !StageManager.InStage) showMatch = !showMatch;   // 能量對戰
            if (GameInput.KeyDown(GKey.N) && CanOpenStages) showStages = !showStages;   // 關卡地圖
            if (GameInput.KeyDown(GKey.Escape))
            {
                // Esc 鍵：若有 NPC 商店開著就關閉，否則切換系統選單
                if (showMemory) showMemory = false;
                else if (showStages && pickNo > 0) pickNo = 0;   // 從任務選單退回關卡地圖
                else if (showStages) showStages = false;
                else if (activeNpc != null) activeNpc = null;
                else showSystem = !showSystem;
            }
            // 走遠就關閉商店
            if (activeNpc != null && P != null && Vector3.Distance(P.transform.position, activeNpc.transform.position) > 5f)
                activeNpc = null;
        }

        // 由 GameManager 呼叫，打開 NPC 商店介面
        public void OpenNpc(NpcShop npc)
        {
            if (npc.kind == NpcKind.Stage) { showStages = true; return; }   // 關卡之門
            if (npc.kind == NpcKind.Story) { npc.GetComponent<ChapterSpot>().use(); return; }   // 第 1 章的人和機關（第 24 批）
            if (npc.kind == NpcKind.Memory) { OpenMemory(); return; }       // 記憶之碑（MemoryHud.cs）
            if (npc.kind == NpcKind.Talk)                                   // 居民：轉過來說話（TownTalk.cs）
            {
                Vector3 d = P.transform.position - npc.transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) npc.transform.rotation = Quaternion.LookRotation(d);
                QuestManager.Notify("talk", npc.npcId);
                StartCoroutine(StageStory.Talk(TownTalk.ById(npc.npcId).lines[TownTalk.Mood]));
                return;
            }
            activeNpc = npc;
            TalkPose.Chat(npc.transform, "歡迎！");   // 揮揮手（第 19 批）
            QuestManager.Notify("talk", npc.npcId);
        }

        // 判斷滑鼠是否在 UI 上，避免點到地圖或怪物
        public static bool IsPointerOverUI()
        {
            if (DraggingSkill) return true;
            Vector2 m = GameInput.MousePosition;
            Vector2 g = new Vector2(m.x, Screen.height - m.y) / uiScale;
            for (int i = 0; i < uiRects.Count; i++)
                if (uiRects[i].Contains(g)) return true;
            return false;
        }

        /// <summary>繞著 pivot 轉之後畫的東西。Unity 內建的那個沒算進 uiScale，全螢幕時會把東西甩到別的地方（第 30 批）</summary>
        public static void Spin(float deg, Vector2 pivot)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, deg), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
        }

        // 註冊 UI 區域，方便 IsPointerOverUI() 判斷
        static Rect Reg(Rect r)
        {
            uiRects.Add(r);
            return r;
        }

        // ───────────────────────── GUI 樣式 ─────────────────────────
        GUIStyle shadowLeft, shadowRight, circleText, tinyCenter;

        // 初始化 GUI 樣式
        void InitStyles()
        {
            UIArt.Init();
            if (stylesReady) return;
            stylesReady = true;
            var sk = UIArt.Skin;
            small = new GUIStyle(sk.label) { fontSize = 12 };
            wrapSmall = new GUIStyle(small) { wordWrap = true };
            bold = new GUIStyle(sk.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            centerSmall = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            centerSmall.normal.textColor = Color.white;
            shadowStyle = new GUIStyle(sk.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            bigShadowStyle = new GUIStyle(shadowStyle) { fontSize = 26 };
            shadowLeft = new GUIStyle(shadowStyle) { alignment = TextAnchor.MiddleLeft };
            shadowRight = new GUIStyle(shadowStyle) { alignment = TextAnchor.MiddleRight };
            circleText = new GUIStyle(shadowStyle) { fontSize = 15 };
            tinyCenter = new GUIStyle(shadowStyle) { fontSize = 10 };
        }

        // ───────────────────────── 主繪製 ─────────────────────────

        void OnGUI()
        {
            if (P == null) return;
            // 初始化 GUI 樣式
            InitStyles();
            // 設定 GUI 縮放，方便在不同解析度下保持相同的 UI 佈局
            GUI.skin = UIArt.Skin;
            // 計算 UI 縮放比例，最小為 0.75，最大為 1.5
            uiScale = Mathf.Max(0.75f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            if (Event.current.type == EventType.Layout) uiRects.Clear();

            float W = Screen.width / uiScale;
            float H = Screen.height / uiScale;

            if (TitleScreen.Active) { DrawTitle(W, H); return; }   // StageHud.cs
            if (StageStory.Active) { DrawStory(W, H); return; }    // TaskHud.cs
            if (StoryShow.Busy) { DrawShow(W, H); return; }   // 演出中：介面收起來，只有上下黑邊（第 31 批）
            if (StoryTown.Dark) return;   // 夢、睡覺：整個畫面是黑的（第 28 批）
            if (StageEnding.Busy) { if (StageEnding.Credits >= 0f) DrawEnding(W, H); return; }   // EndingHud.cs

            if (Event.current.type == EventType.Repaint)
            {
                DrawWorldLabels();
                DrawInteractHint();
                DrawNpcBubble();   // 店家隨進度變的一句話（MemoryHud.cs）
                DrawFloatingTexts();
            }

            if (PlayerController.ActionMode) DrawBattleHud(W, H);   // 戰鬥介面（BattleHud.cs）
            else
            {
                DrawPlayerFrame();
                DrawTargetFrame(W);
                DrawMinimap(W);
                DrawMenuButtons(W);
                DrawCameraButtons(W);
                DrawActionButtons(W, H);
                DrawSkillBar(W, H);
                DrawChatLog(H);
                DrawExpBar(W, H);
            }
            DrawStageHud(W, H);
            if (showHelp) DrawHelp(W);
            if (showStages) { showMemory = false; if (Solo) DrawJourney(W, H); else DrawStageMap(W, H); }   // 兩個大視窗不會疊在一起
            if (showMemory) DrawMemory(W, H);

            bool act = PlayerController.ActionMode;
            if (showStatus) statusRect = Reg(GUI.Window(1, statusRect, StatusWindow, StoryMode.On ? "能力值 (U)" : act ? "能力值 (C)" : "能力值 (A)"));
            if (showInventory) invRect = Reg(GUI.Window(2, invRect, InventoryWindow, act ? "物品欄 (I)" : "物品欄 (E)"));
            if (showSkills) skillRect = Reg(GUI.Window(3, skillRect, SkillWindow, act ? "技能 (K)" : "技能 (S)"));
            if (activeNpc != null)
            {
                if (activeNpc.kind == NpcKind.Guide)
                {
                    if (guideRect.x == 0) guideRect.position = new Vector2(W / 2 - 150, H / 2 - 140);
                    guideRect = Reg(GUI.Window(4, guideRect, GuideWindow, activeNpc.npcName));
                }
                else if (activeNpc.kind == NpcKind.Job) DrawJobWindow(W, H);   // 轉職官（JobHud.cs）
                else if (activeNpc.kind == NpcKind.Smith) DrawSmithWindow(W, H);   // 鐵匠（SmithHud.cs）
                else shopRect = Reg(GUI.Window(5, shopRect, ShopWindow, activeNpc.npcName));
            }
            if (showSystem)
            {
                if (systemRect.x == 0) systemRect.position = new Vector2(W / 2 - 250, H / 2 - 345);
                systemRect = Reg(GUI.Window(6, systemRect, SystemWindow, "系統選單 (Esc)"));
            }

            if (showMatch)
            {
                if (matchRect.x == 0) matchRect.position = new Vector2(W / 2 - 200, H / 2 - 165);
                matchRect = Reg(GUI.Window(7, matchRect, MatchWindow, "能量對戰 (M)"));
            }

            UpdateSkillDrag();   // 拖技能（SkillDrag.cs）
            if (P.IsDead) DrawDeath(W, H);
        }

        // ───────────────────────── 世界座標標籤 ─────────────────────────

        bool WorldToGUI(Camera cam, Vector3 world, out Vector2 g)
        {
            Vector3 s = cam.WorldToScreenPoint(world);
            g = new Vector2(s.x, Screen.height - s.y) / uiScale;
            return s.z > 0f;
        }

        /// <summary>動作模式：附近 NPC／掉落物頭上的「F 對話」提示</summary>
        void DrawInteractHint()
        {
            if (!PlayerController.ActionMode || P.InteractHint == null) return;
            var cam = Camera.main;
            Vector2 g;
            if (cam == null || !WorldToGUI(cam, P.InteractPos, out g)) return;
            Rect r = new Rect(g.x - 90, g.y - 30, 180, 24);
            UIArt.BarBgStyle.Draw(r, false, false, false, false);
            ShadowLabel(r, P.InteractHint, new Color(1f, 0.92f, 0.6f), shadowStyle, 13);
        }

        void DrawWorldLabels()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector2 g;

            bool battle = PlayerController.ActionMode;
            if (battle) DrawBattleTags(cam);   // 等級圓圈＋分格血條（BattleHud.cs）

            // 玩家腳下 HP/SP 條
            if (!battle && WorldToGUI(cam, P.transform.position, out g))
            {
                var s = P.stats;
                ShadowLabel(new Rect(g.x - 60, g.y + 2, 120, 18), s.charName, Color.white, shadowStyle, 12);
                Bar(new Rect(g.x - 30, g.y + 20, 60, 6), (float)s.hp / s.MaxHP, HpColor(s), null);
                Bar(new Rect(g.x - 30, g.y + 27, 60, 5), (float)s.sp / s.MaxSP, new Color(0.3f, 0.5f, 1f), null);
                if (P.Casting)   // 詠唱條＋魔法名稱
                {
                    Bar(new Rect(g.x - 30, g.y + 34, 60, 5), P.CastProgress, new Color(1f, 0.82f, 0.3f), null);
                    ShadowLabel(new Rect(g.x - 80, g.y + 40, 160, 18), P.CastName, new Color(1f, 0.9f, 0.6f), shadowStyle, 11);
                }
            }

            // 怪物 HP 條與名稱
            var hover = P.HoverMonster;
            foreach (var m in Monster.All)
            {
                if (battle || m == null || m.IsDead) continue;
                bool showBar = m.hp < m.MaxHP || m == P.Target;
                bool showName = m == hover || m.data.isBoss;
                if (!showBar && !showName) continue;
                if (!WorldToGUI(cam, m.HeadPos, out g)) continue;
                if (showName)
                {
                    Color nc = m.data.isBoss ? new Color(1f, 0.6f, 1f) : (m.data.aggressive ? new Color(1f, 0.7f, 0.7f) : Color.white);
                    ShadowLabel(new Rect(g.x - 100, g.y - 24, 200, 20), m.data.name + Elements.Tag(Elements.Of(m.data)) + " (Lv" + m.data.level + ")", nc, shadowStyle, 13);
                }
                if (showBar) Bar(new Rect(g.x - 30, g.y - 4, 60, 6), (float)m.hp / m.MaxHP, new Color(0.9f, 0.2f, 0.2f), null);
            }

            // NPC 名稱
            foreach (var n in NpcShop.All)
            {
                if (n == null || string.IsNullOrEmpty(n.npcName) || (Solo && Flat(n.transform.position) > 9f)) continue;   // 單機冒險：走近才看得到名字（第 24 批）
                if (WorldToGUI(cam, n.HeadPos, out g))
                    ShadowLabel(new Rect(g.x - 80, g.y - 10, 160, 20), n.npcName, new Color(0.6f, 0.9f, 1f), shadowStyle, 13);
            }

            // 傳送點的目的地
            foreach (var pt in MapPortal.All)
            {
                if (pt == null) continue;
                if (WorldToGUI(cam, pt.transform.position + Vector3.up * 2.4f, out g))
                    ShadowLabel(new Rect(g.x - 90, g.y - 10, 180, 20), "往" + pt.label, new Color(0.6f, 1f, 0.9f), shadowStyle, 13);
            }

            // 地上物品名稱
            foreach (var d in ItemDrop.All)
            {
                if (d == null) continue;
                if (WorldToGUI(cam, d.transform.position + Vector3.up * 0.9f, out g))
                    ShadowLabel(new Rect(g.x - 70, g.y - 10, 140, 18), d.DisplayName, new Color(1f, 1f, 0.75f), shadowStyle, 11);
            }
        }

        void DrawFloatingTexts()
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var e in FloatingText.Entries)
            {
                Vector2 g;
                if (!WorldToGUI(cam, e.worldPos, out g)) continue;
                float k = e.t / e.duration;
                float rise = k * (e.big ? 50f : 40f);
                Color c = e.color;
                c.a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
                var st = e.big ? bigShadowStyle : shadowStyle;
                if (PlayerController.ActionMode) Num(new Rect(g.x - 80 + e.offsetX * 2f, g.y - 15 - rise, 200, 34), e.text, c, e.big ? 28 : 19);
                else ShadowLabel(new Rect(g.x - 100 + e.offsetX, g.y - 15 - rise, 200, 30), e.text, c, st, st.fontSize);
            }
        }

        void ShadowLabel(Rect r, string text, Color c, GUIStyle st, int fontSize)
        {
            int old = st.fontSize;
            st.fontSize = fontSize;
            st.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.85f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.fontSize = old;
        }

        static Color HpColor(CharacterStats s)
        {
            return s.hp < s.MaxHP / 4 ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.3f, 0.85f, 0.3f);
        }

        void Bar(Rect r, float frac, Color c, string text)
        {
            UIArt.RoundBar(r, frac, c);
            if (!string.IsNullOrEmpty(text)) ShadowLabel(r, text, Color.white, shadowStyle, r.height >= 16 ? 12 : 10);
        }

        void ShadowText(Rect r, string text, Color c, GUIStyle st, int size)
        {
            if (Event.current.type == EventType.Repaint) ShadowLabel(r, text, c, st, size);
        }

        // ───────────────────────── 常駐介面 ─────────────────────────

        // 左上：圓形頭像＋名字＋HP/SP＋金幣
        void DrawPlayerFrame()
        {
            var s = P.stats;
            Vector2 c = new Vector2(60f, 60f);
            Reg(new Rect(8, 8, 344, 108));
            bool rp = Event.current.type == EventType.Repaint;

            if (rp)
            {
                UIArt.PanelLightStyle.Draw(new Rect(72, 18, 280, 86), false, false, false, false);

                // 頭像（Resources/Portraits/，FeelHud.cs）
                DrawFace(c, 48f, PlayerFace, new Color(0.98f, 0.82f, 0.42f));

                // 等級徽章
                Vector2 lb = c + new Vector2(-34f, 32f);
                UIArt.DrawCircle(lb, 17f, new Color(0.95f, 0.70f, 0.25f));
                UIArt.DrawCircle(lb, 17f, Color.white, UIArt.Ring);
                ShadowLabel(new Rect(lb.x - 17, lb.y - 15, 34, 14), "Lv", new Color(1f, 0.97f, 0.85f), tinyCenter, 9);
                ShadowLabel(new Rect(lb.x - 17, lb.y - 5, 34, 18), s.baseLevel.ToString(), Color.white, circleText, 14);

                ShadowLabel(new Rect(116, 20, 140, 22), s.charName, Color.white, shadowLeft, 16);
                ShadowLabel(new Rect(116, 20, 228, 22), s.jobName + (P.Sitting ? "（坐下中）" : ""), new Color(0.6f, 1f, 0.6f), shadowRight, 12);
            }

            Bar(new Rect(116, 45, 228, 18), (float)s.hp / s.MaxHP, HpColor(s), "HP  " + s.hp + " / " + s.MaxHP);
            Bar(new Rect(116, 66, 228, 14), (float)s.sp / s.MaxSP, new Color(0.35f, 0.55f, 1f), "SP  " + s.sp + " / " + s.MaxSP);
            if (rp)
            {
                UIArt.DrawCircle(new Vector2(123, 92), 6f, new Color(1f, 0.82f, 0.3f));
                ShadowLabel(new Rect(134, 83, 200, 18), s.coins.ToString("N0") + " 金幣", new Color(1f, 0.93f, 0.7f), shadowLeft, 12);
            }

            // 未分配點數提示（可點）
            float px = 14f;
            if (s.statPoints > 0)
            {
                Rect r = Reg(new Rect(px, 116, 118, 20));
                if (GUI.Button(r, "能力點數 " + s.statPoints, UIArt.ChipStyle)) showStatus = true;
                px += 124f;
            }
            if (s.skillPoints > 0)
            {
                Rect r = Reg(new Rect(px, 116, 118, 20));
                if (GUI.Button(r, "技能點數 " + s.skillPoints, UIArt.ChipStyle)) showSkills = true;
            }
        }

        // 上方中央：目前目標
        void DrawTargetFrame(float W)
        {
            var t = P.Target;
            if (t == null || t.IsDead) return;
            Rect r = Reg(new Rect(W / 2f - 160f, 10f, 320f, 54f));
            GUI.Box(r, "");
            Color nc = t.data.isBoss ? new Color(1f, 0.6f, 1f) : (t.data.aggressive ? new Color(1f, 0.7f, 0.7f) : Color.white);
            ShadowText(new Rect(r.x + 14, r.y + 5, 220, 22), t.data.name, nc, shadowLeft, 14);
            ShadowText(new Rect(r.x + 14, r.y + 5, r.width - 28, 22), "Lv " + t.data.level, new Color(1f, 0.9f, 0.6f), shadowRight, 13);
            Bar(new Rect(r.x + 12, r.y + 30, r.width - 24, 16), (float)t.hp / t.MaxHP, new Color(0.92f, 0.25f, 0.22f), t.hp + " / " + t.MaxHP);
        }

        // 右上：小地圖
        const float MapView = WorldBuilder.MapHalf + 2f;
        const float MiniSize = 176f;

        Vector2 MapPos(Rect m, Vector3 w)
        {
            return new Vector2(m.x + (w.x + MapView) / (2f * MapView) * m.width,
                               m.y + (1f - (w.z + MapView) / (2f * MapView)) * m.height);
        }

        void DrawMinimap(float W)
        {
            Rect frame = Reg(new Rect(PlayerController.ActionMode ? 10f : W - MiniSize - 16f, 10f, MiniSize + 8f, MiniSize + 30f));
            GUI.Box(frame, "");
            if (Event.current.type != EventType.Repaint) return;

            Rect m = new Rect(frame.x + 4f, frame.y + 4f, MiniSize, MiniSize);
            float gh = EnvironmentArt.GroundHalf;
            float u0 = (-MapView + gh) / (2f * gh), us = MapView / gh;
            GUI.DrawTextureWithTexCoords(m, EnvironmentArt.MinimapTexture, new Rect(u0, u0, us, us));

            float px2m = MiniSize / (2f * MapView);
            UIArt.DrawCircle(MapPos(m, EnvironmentArt.PondCenter), EnvironmentArt.PondRadius * px2m, new Color(0.35f, 0.6f, 0.85f), UIArt.CircleFlat);

            foreach (var n in NpcShop.All)
                if (n != null) UIArt.DrawCircle(MapPos(m, n.transform.position), 3.5f, new Color(0.4f, 0.9f, 1f));
            foreach (var pt in MapPortal.All)
                if (pt != null) UIArt.DrawCircle(MapPos(m, pt.transform.position), 4.5f, new Color(0.45f, 1f, 0.8f));
            foreach (var mo in Monster.All)
            {
                if (mo == null || mo.IsDead) continue;
                bool boss = mo.data.isBoss;
                UIArt.DrawCircle(MapPos(m, mo.transform.position), boss ? 5f : 2.6f,
                    boss ? new Color(1f, 0.5f, 1f) : (mo.data.aggressive ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.75f, 0.35f)));
            }

            DrawMatchMap(m);   // 對戰：得分區、能量球、隊友

            // 玩家：箭頭方向＋圓點
            Vector2 pp = MapPos(m, Rooms.Outside(P.transform.position));   // 在屋子裡就畫在門口
            Vector3 f = P.transform.forward;
            float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            Matrix4x4 saved = GUI.matrix;
            Spin(ang, pp);
            Color old = GUI.color;
            GUI.color = new Color(1f, 0.9f, 0.3f);
            GUI.DrawTexture(new Rect(pp.x - 1.5f, pp.y - 12f, 3f, 10f), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = saved;
            UIArt.DrawCircle(pp, 5.5f, Color.white);
            UIArt.DrawCircle(pp, 4f, new Color(1f, 0.85f, 0.2f));

            UIArt.DrawCircle(new Vector2(m.x + 12f, m.y + 12f), 9f, new Color(0f, 0f, 0f, 0.5f), UIArt.CircleFlat);
            ShadowLabel(new Rect(m.x + 3f, m.y + 3f, 18f, 18f), "N", Color.white, tinyCenter, 11);

            Vector3 p = Rooms.Outside(P.transform.position);
            ShadowLabel(new Rect(frame.x, m.yMax + 4f, frame.width, 20f),
                (Rooms.Now != null ? Rooms.Now.name : MapRegistry.Current != null ? MapRegistry.Current.name : "") + "   X " + Mathf.RoundToInt(p.x) + "  Z " + Mathf.RoundToInt(p.z), new Color(0.9f, 0.95f, 1f), shadowStyle, 12);
        }

        // 小地圖下方：圓形選單按鈕
        void DrawMenuButtons(float W)
        {
            var s = P.stats;
            string[] labels = { "能力", "背包", "技能", "設定" };
            string[] keys = { "A", "E", "S", "Esc" };
            Color[] cols = { new Color(0.98f, 0.66f, 0.36f), new Color(0.45f, 0.75f, 0.98f), new Color(0.58f, 0.86f, 0.45f), new Color(0.72f, 0.72f, 0.88f) };
            const float r = 22f;
            float x0 = W - MiniSize - 16f + 4f + r;
            float y = 10f + MiniSize + 30f + 12f + r;
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = new Vector2(x0 + i * 44.5f, y);
                bool badge = (i == 0 && s.statPoints > 0) || (i == 2 && s.skillPoints > 0);
                if (RoundButton(c, r, cols[i], labels[i], null, 0f, true, 12, null))
                {
                    if (i == 0) showStatus = !showStatus;
                    else if (i == 1) showInventory = !showInventory;
                    else if (i == 2) showSkills = !showSkills;
                    else showSystem = !showSystem;
                }
                ShadowText(new Rect(c.x - r, c.y + r, r * 2f, 14f), keys[i], new Color(0.9f, 0.95f, 1f), tinyCenter, 10);
                if (badge && Event.current.type == EventType.Repaint)
                {
                    UIArt.DrawCircle(c + new Vector2(16f, -16f), 6.5f, new Color(1f, 0.25f, 0.2f));
                    UIArt.DrawCircle(c + new Vector2(16f, -16f), 6.5f, Color.white, UIArt.Ring);
                }
            }
        }

        // 小地圖左邊：旋轉視角（2.5D）
        void DrawCameraButtons(float W)
        {
            var cc = CameraController.Instance;
            if (cc == null) return;
            float x = W - MiniSize - 16f - 26f;
            Color col = new Color(0.55f, 0.65f, 0.8f);
            if (RoundButton(new Vector2(x, 36f), 19f, col, "左轉", null, 0f, true, 11, null)) cc.RotateStep(-45f);
            if (RoundButton(new Vector2(x, 82f), 19f, col, "右轉", null, 0f, true, 11, null)) cc.RotateStep(45f);
            if (RoundButton(new Vector2(x, 128f), 19f, col, "重置", null, 0f, true, 11, null)) cc.ResetView();
        }

        // 右下：攻擊大按鈕＋技能＋藥水＋坐下
        static readonly float[] SkillCdMax = { 1f, 2f, 1f };

        void DrawActionButtons(float W, float H)
        {
            Vector2 c = new Vector2(W - 92f, H - 112f);
            if (RoundButton(c, 54f, new Color(0.58f, 0.74f, 1f), "攻擊", null, 0f, true, 22, null)) P.AttackNearest();

            Vector2[] pos = { c + new Vector2(-122f, 6f), c + new Vector2(-88f, -88f), c + new Vector2(-4f, -124f) };
            Color[] cols = { new Color(1f, 0.66f, 0.30f), new Color(1f, 0.42f, 0.32f), new Color(0.45f, 0.90f, 0.55f) };
            string[] names = { "重斬", "炎爆斬", "療癒" };
            for (int i = 0; i < 3; i++)
            {
                int lv = P.skillLevels[i];
                bool ok = lv > 0 && P.stats.sp >= SkillDatabase.SpCost(i, Mathf.Max(1, lv));
                float cd = P.SkillCooldown(i) / SkillCdMax[i];
                if (RoundButton(pos[i], 36f, cols[i], names[i], lv > 0 ? "Lv " + lv : "未學", cd, ok, 15, "F" + (i + 1)))
                    P.UseSkill(i);
            }

            // 元素魔法：攻擊鈕上方一排（F6～F9）
            string[] magicNames = { "火箭", "冰箭", "雷擊", "風刃" };
            for (int j = 0; j < magicNames.Length; j++)
            {
                int i = SkillDatabase.FirstMagic + j;
                var info = SkillDatabase.Get(i);
                int lv = P.skillLevels[i];
                bool ok = lv > 0 && P.stats.sp >= SkillDatabase.SpCost(i, Mathf.Max(1, lv));
                float cd = Mathf.Max(0f, P.SkillCooldown(i)) / info.cooldown;
                if (RoundButton(c + new Vector2(-190f + 60f * j, -262f), 26f, Magic.ElementColor(info.element), magicNames[j], lv > 0 ? "Lv " + lv : "未學", cd, ok, 13, info.key))
                    P.UseSkill(i);
            }

            int red = P.inventory.Count("red_potion"), org = P.inventory.Count("orange_potion");
            if (RoundButton(c + new Vector2(-206f, 30f), 27f, new Color(1f, 0.45f, 0.52f), "紅水", "x" + red, 0f, red > 0, 12, "F4"))
                P.UseItem("red_potion");
            if (RoundButton(c + new Vector2(-186f, -74f), 27f, new Color(1f, 0.72f, 0.35f), "橙水", "x" + org, 0f, org > 0, 12, "F5"))
                P.UseItem("orange_potion");
            if (RoundButton(c + new Vector2(6f, -200f), 22f, P.Sitting ? new Color(0.55f, 0.9f, 0.75f) : new Color(0.65f, 0.7f, 0.82f), "坐下", null, 0f, true, 11, null))
                P.ToggleSitPublic();
        }

        // 下方中間：技能列（數字鍵 1～0），在聊天框右邊、藥水按鈕左邊
        void DrawSkillBar(float W, float H)
        {
            const float S = 42f, Gap = 3f;
            var bar = PlayerController.SkillBar;
            float w = bar.Length * S + (bar.Length - 1) * Gap;
            float x0 = Mathf.Max(464f, W * 0.5f - w * 0.5f);
            float y0 = H - 24f - S;
            int hover = -1;
            Rect hoverRect = new Rect();
            for (int k = 0; k < bar.Length; k++)
            {
                int i = (int)bar[k];
                var info = SkillDatabase.Get(i);
                int lv = P.skillLevels[i];
                Rect r = Reg(new Rect(x0 + k * (S + Gap), y0, S, S));
                bool ok = lv > 0 && P.stats.sp >= SkillDatabase.SpCost(i, Mathf.Max(1, lv));
                if (Event.current.type == EventType.Repaint)
                {
                    // 底色：劍士金色、魔法依元素、共通綠色；不能用時變灰
                    Color col = info.job == "劍士" ? new Color(1f, 0.72f, 0.3f) : info.element != null ? Magic.ElementColor(info.element) : new Color(0.45f, 0.9f, 0.55f);
                    if (!ok) col = Color.Lerp(col, new Color(0.42f, 0.44f, 0.5f), 0.7f);
                    Color old = GUI.color;
                    GUI.color = new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, S + 2f, S + 2f), Texture2D.whiteTexture);
                    GUI.color = new Color(col.r * 0.75f, col.g * 0.75f, col.b * 0.75f, 0.92f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 1f, 1f, 0.12f);
                    GUI.DrawTexture(new Rect(r.x, r.y, S, S * 0.45f), Texture2D.whiteTexture);   // 上半亮一點
                    // 冷卻：從上往下蓋一層暗色，中間顯示剩幾秒
                    float cdMax = i < SkillCdMax.Length ? SkillCdMax[i] : info.cooldown;
                    float cdLeft = Mathf.Max(0f, P.SkillCooldown(i));
                    float cd = cdMax > 0f ? Mathf.Clamp01(cdLeft / cdMax) : 0f;
                    if (cd > 0f)
                    {
                        GUI.color = new Color(0f, 0f, 0f, 0.6f);
                        GUI.DrawTexture(new Rect(r.x, r.y, S, S * cd), Texture2D.whiteTexture);
                    }
                    GUI.color = old;
                    string label = cd > 0f && cdLeft >= 1f ? Mathf.CeilToInt(cdLeft).ToString() : info.bar;
                    ShadowLabel(new Rect(r.x, r.y + 9f, S, 20f), label, ok ? Color.white : new Color(0.85f, 0.85f, 0.88f), circleText, 13);
                    ShadowLabel(new Rect(r.x + 1f, r.y, 14f, 14f), ((k + 1) % 10).ToString(), new Color(1f, 0.92f, 0.6f), tinyCenter, 10);
                    ShadowLabel(new Rect(r.x, r.y + S - 14f, S, 14f), lv > 0 ? "Lv" + lv : "未學", new Color(1f, 0.95f, 0.72f), tinyCenter, 9);
                    if (r.Contains(Event.current.mousePosition)) { hover = i; hoverRect = r; }
                }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) P.UseSkill(i);
            }
            if (hover >= 0)
            {
                var hi = SkillDatabase.Get(hover);
                string tip = "[" + hi.job + "] " + hi.name.Split(' ')[0] + "　SP " + SkillDatabase.SpCost(hover, Mathf.Max(1, P.skillLevels[hover]))
                           + (hi.castTime > 0f ? "　詠唱 " + hi.castTime.ToString("0.##") + " 秒" : "");
                ShadowLabel(new Rect(hoverRect.center.x - 150f, hoverRect.y - 22f, 300f, 18f), tip, new Color(1f, 0.95f, 0.8f), shadowStyle, 12);
            }
        }

        /// <summary>圓形按鈕。enabled 只影響外觀；點擊一律回傳，由遊戲邏輯回應（例如提示 SP 不足）。</summary>
        bool RoundButton(Vector2 c, float r, Color col, string label, string sub, float cdFrac, bool enabled, int fontSize, string key)
        {
            Rect rr = Reg(new Rect(c.x - r, c.y - r, r * 2f, r * 2f));
            if (Event.current.type == EventType.Repaint)
            {
                // 滑鼠在按鈕上方時會有光暈
                bool hover = rr.Contains(Event.current.mousePosition);
                // 外圈陰影
                UIArt.DrawCircle(c + new Vector2(0f, 3f), r + 2f, new Color(0f, 0f, 0f, 0.35f), UIArt.CircleFlat);
                if (hover) UIArt.DrawCircle(c, r + 10f, new Color(col.r, col.g, col.b, 0.55f), UIArt.Glow);
                Color body = enabled ? col : Color.Lerp(col, new Color(0.42f, 0.44f, 0.5f), 0.7f);
                UIArt.DrawCircle(c, r, body);
                UIArt.DrawCircle(c, r, new Color(1f, 1f, 1f, enabled ? 0.9f : 0.45f), UIArt.Ring);
                if (cdFrac > 0f) UIArt.DrawCircleFillFromTop(c, r, cdFrac, new Color(0f, 0f, 0f, 0.55f));

                float ly = sub != null ? c.y - r * 0.2f : c.y;
                ShadowLabel(new Rect(c.x - r, ly - 12f, r * 2f, 24f), label, enabled ? Color.white : new Color(0.85f, 0.85f, 0.88f), circleText, fontSize);
                if (sub != null)
                    ShadowLabel(new Rect(c.x - r, c.y + r * 0.22f, r * 2f, 16f), sub, new Color(1f, 0.95f, 0.72f), tinyCenter, 11);
                if (key != null)
                {
                    Rect kr = new Rect(c.x + r * 0.42f, c.y - r - 3f, 26f, 16f);
                    UIArt.BarBgStyle.Draw(kr, false, false, false, false);
                    ShadowLabel(kr, key, new Color(1f, 0.92f, 0.6f), tinyCenter, 10);
                }
            }
            return GUI.Button(rr, GUIContent.none, GUIStyle.none);
        }

        // 左下：系統訊息
        void DrawChatLog(float H)
        {
            const int lines = 6;
            const float lh = 19f;
            Rect r = Reg(new Rect(12, H - 28 - lines * lh - 12, 440, lines * lh + 12));
            if (Event.current.type != EventType.Repaint) return;
            UIArt.PanelLightStyle.Draw(r, false, false, false, false);
            var log = GameManager.LogLines;
            int start = Mathf.Max(0, log.Count - lines);
            for (int i = start; i < log.Count; i++)
            {
                float y = r.y + 6 + (i - start) * lh;
                UIArt.ChipStyle.Draw(new Rect(r.x + 6, y + 1, 36, 16), new GUIContent("系統"), false, false, false, false);
                ShadowLabel(new Rect(r.x + 48, y, r.width - 54, 18), log[i].text, log[i].color, shadowLeft, 12);
            }
        }

        // 最下方：經驗值條
        void DrawExpBar(float W, float H)
        {
            var s = P.stats;
            float expFrac = s.baseLevel >= CharacterStats.MaxLevel ? 1f : (float)((double)s.baseExp / s.ExpToNext);
            Reg(new Rect(0, H - 18, W, 18));
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(0, H - 18, W, 18), Texture2D.whiteTexture);
            GUI.color = old;
            ShadowLabel(new Rect(10, H - 18, 90, 18), "Lv " + s.baseLevel + " Base", new Color(1f, 0.9f, 0.55f), shadowLeft, 11);
            UIArt.RoundBar(new Rect(100, H - 14, W - 180, 10), expFrac, new Color(1f, 0.8f, 0.25f));
            ShadowLabel(new Rect(W - 76, H - 18, 66, 18), (expFrac * 100f).ToString("0.0") + "%", Color.white, shadowRight, 11);
        }

        void DrawHelp(float W)
        {
            float more = StoryMode.On ? 34f : 0f;      // 新故事多兩行（第 33 批）
            Rect r = Reg(new Rect(PlayerController.ActionMode ? 204 : 12, PlayerController.ActionMode ? 10 : 144, 290, 186 + more));
            GUI.Box(r, "");
            GUI.Label(new Rect(r.x + 10, r.y + 6, 260, 20), "操作說明", bold);
            GUI.Label(new Rect(r.x + 10, r.y + 28, 275, 150 + more), Solo
                ? "WASD：走路　滑鼠左鍵 / G：攻擊\n空白鍵：翻滾　H：喝藥水\n" + (StoryMode.On ? "Q、E、R、T：技能　V：終極技能\nC：專屬能力（星魂覺醒、白黑星）\nTab、1～3：換人操作" : "Q、E：技能　R：奧義（按住＝瞄準，放開施放）") + "\nF：說話、看線索、碰機關\n右鍵拖曳 / Z、X：旋轉視角　滾輪：遠近　Home：重置\nF11：全螢幕／視窗\n" + (StoryMode.On ? "U" : "C") + " 能力　I 物品　K 技能　" + (StoryMode.On ? "M 世界地圖　N 日記" : "N 地圖") + "　Esc 選單"
                : PlayerController.ActionMode
                ? "左鍵：點地面移動、點怪物攻擊　WASD：移動　G：攻擊\n" +
                  "Q、E：技能　R：奧義（按住＝瞄準，放開施放）\n" +
                  "空白鍵：翻滾　H：藥水　B：回城　F：對話／撿取\n" +
                  "M：能量對戰（3 對 3）　T：在得分區得分\n" +
                  "右鍵拖曳 / Z、X：旋轉視角　滾輪：縮放　Home：重置\n" +
                  "1~0、F1~F3、F6~F9：其他技能（要扣 SP）\n" +
                  "Insert：坐下　F10：切回點擊操作　F11：全螢幕／視窗\n" +
                  "C 能力　I 物品　K 技能　Esc 系統"
                : "左鍵：移動 / 攻擊怪物 / 撿物品 / 對話\n" +
                  "按住左鍵：持續移動\n" +
                  "右鍵拖曳 / Z、X：旋轉視角　滾輪：縮放　Home：重置\n" +
                  "1~0：技能列（劍士、魔法師新技能）\n" +
                  "F1~F3：技能　F6~F9：魔法　F4/F5：喝藥水\n" +
                  "Insert：坐下（回復加倍）　F10：動作操作　F11：全螢幕\n" +
                  "A 能力　E 物品　S 技能　Esc 系統", wrapSmall);
            if (GUI.Button(new Rect(r.xMax - 24, r.y + 4, 20, 20), "x")) showHelp = false;
        }

        void DrawDeath(float W, float H)
        {
            if (StageManager.Active) return;   // 關卡的失敗畫面在 StageHud.cs
            if (MatchManager.Active)   // 對戰：倒數後自動在基地復活
            {
                ShadowText(new Rect(W / 2 - 200, H / 2 - 40, 400, 40), Mathf.Max(1, Mathf.CeilToInt(Match.playerRespawn)) + " 秒後在基地復活", new Color(1f, 0.6f, 0.5f), shadowStyle, 24);
                return;
            }
            Rect r = Reg(new Rect(W / 2 - 150, H / 2 - 60, 300, 120));
            GUI.Box(r, "");
            ShadowLabel(new Rect(r.x, r.y + 15, r.width, 30), "你已經死亡了……", new Color(1f, 0.5f, 0.5f), shadowStyle, 18);
            if (GUI.Button(new Rect(r.x + 60, r.y + 65, 180, 34), "回到儲存點")) P.Respawn();
        }

        // ───────────────────────── 視窗 ─────────────────────────

        void StatusWindow(int id)
        {
            var s = P.stats;
            NameRow();   // 名字、改名字（FeelHud.cs）
            GUILayout.Label("剩餘能力點數：" + s.statPoints, bold);
            StatRow("STR", ref s.str, "物理攻擊力");
            StatRow("AGI", ref s.agi, "攻速、迴避");
            StatRow("VIT", ref s.vit, "最大HP、防禦");
            StatRow("INT", ref s.intel, "最大SP、治癒量");
            StatRow("DEX", ref s.dex, "命中、攻速");
            StatRow("LUK", ref s.luk, "爆擊、完全迴避");
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label("ATK  " + s.StatusAtk + " + " + s.equipAtk, small);
            GUILayout.Label("MATK " + (s.Matk - s.equipMatk) + " + " + s.equipMatk, small);
            GUILayout.Label("HIT  " + s.Hit, small);
            GUILayout.Label("CRIT " + s.Crit, small);
            GUILayout.Label("裝備 HP +" + s.equipHpPct + "%  SP +" + s.equipSp, small);
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            GUILayout.Label("DEF  " + (s.vit / 2) + " + " + s.equipDef, small);
            GUILayout.Label("FLEE " + s.Flee + " + " + s.PerfectDodge, small);
            GUILayout.Label("ASPD " + s.Aspd, small);
            GUILayout.Label("移動速度 +" + s.equipSpeed + "%", small);
            GUILayout.Label("下一級需 " + s.ExpToNext + " EXP", small);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label(P.EquipSummary(), wrapSmall);   // 飾品、終極裝備的特殊效果
            if (GUILayout.Button("關閉")) { showStatus = false; EndName(false); }
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        void StatRow(string label, ref int value, string tip)
        {
            var s = P.stats;
            int cost = CharacterStats.StatCost(value);
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, bold, GUILayout.Width(44));
            GUILayout.Label(value.ToString(), GUILayout.Width(32));
            GUI.enabled = s.statPoints >= cost && value < 99;
            if (GUILayout.Button("+", GUILayout.Width(28)))
            {
                s.statPoints -= cost;
                value++;
                P.OnStatsChanged();
            }
            GUI.enabled = true;
            GUILayout.Label("需" + cost + "點  " + tip, small);
            GUILayout.EndHorizontal();
        }

        void InventoryWindow(int id)
        {
            var inv = P.inventory;
            GUILayout.Label("金幣：" + P.stats.coins.ToString("N0"), bold);

            GUILayout.Label("【裝備中】", small);
            EquipRow("武器", 0);
            EquipRow("頭飾", PlayerController.Head);
            EquipRow("衣服", 1);
            EquipRow("鞋子", 2);
            EquipRow("飾品1", PlayerController.Acc1);
            EquipRow("飾品2", PlayerController.Acc2);

            GUILayout.Label("【道具】", small);
            string actId = null;
            int actType = 0; // 1 使用 2 裝備
            invScroll = GUILayout.BeginScrollView(invScroll);   // 用剩下的高度，裝備說明變兩行也不會把下面擠出視窗
            for (int i = 0; i < inv.items.Count; i++)
            {
                var it = inv.items[i];
                var d = ItemDatabase.Get(it.id);
                if (d == null) continue;
                GUILayout.BeginHorizontal();
                bool eq = EquipDatabase.IsEquip(d);
                string why = eq ? EquipDatabase.Why(d, P.stats) : null;   // 裝備：等級不夠、職業不對就不能按，名字變紅
                string tip = eq ? d.desc + "　" + EquipDatabase.Need(d) + (why != null ? "（" + why + "）" : "") : d.desc;
                Color oldCol = GUI.color;
                if (why != null) GUI.color = CantColor;
                else GUI.color = HeroWeapons.Tone(d, false, oldCol);      // 專屬武器的品質顏色（第 33 批）
                GUILayout.Label(new GUIContent(d.name + " x" + it.count, tip), GUILayout.Width(200));
                GUI.color = oldCol;
                if (d.type == ItemType.Consumable)
                {
                    if (GUILayout.Button("使用", GUILayout.Width(60))) { actId = it.id; actType = 1; }
                }
                else if (d.type == ItemType.Book) { if (GUILayout.Button("翻開", GUILayout.Width(60))) { actId = it.id; actType = 5; } }   // 技能書（第 30 批）
                else if (eq)
                {
                    GUI.enabled = why == null;
                    if (d.type == ItemType.Accessory)   // 飾品：選要戴第 1 格還是第 2 格
                    {
                        if (GUILayout.Button("戴1", GUILayout.Width(29))) { actId = it.id; actType = 3; }
                        if (GUILayout.Button("戴2", GUILayout.Width(29))) { actId = it.id; actType = 4; }
                    }
                    else if (GUILayout.Button("裝備", GUILayout.Width(60))) { actId = it.id; actType = 2; }
                    GUI.enabled = true;
                }
                else GUILayout.Label(d.type == ItemType.Material ? "強化素材" : "收集品", small, GUILayout.Width(60));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label(string.IsNullOrEmpty(GUI.tooltip) ? " " : GUI.tooltip, wrapSmall, GUILayout.Height(34));
            if (GUILayout.Button("關閉")) showInventory = false;

            if (actId != null)
            {
                if (actType == 1) P.UseItem(actId);
                else if (actType == 5) { showInventory = false; StorySkills.Read(actId); }
                else if (actType == 2) P.Equip(actId);
                else P.EquipAt(actId, actType == 3 ? PlayerController.Acc1 : PlayerController.Acc2);
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        void EquipRow(string slot, int k)
        {
            var d = ItemDatabase.Get(P.SlotAt(k));
            GUILayout.BeginHorizontal();
            Color was = GUI.color;
            if (d != null) GUI.color = HeroWeapons.Tone(d, false, was);
            GUILayout.Label(new GUIContent(slot + "：" + (d != null ? d.name + "（" + d.desc + "）" : "（無）"), d != null ? EquipDatabase.Need(d) : ""), GUILayout.Width(260));
            GUI.color = was;
            GUI.enabled = d != null && !(k == 0 && StoryMode.On);      // 新故事：專屬武器只能換，不能空手
            if (GUILayout.Button("卸下", GUILayout.Width(60))) P.UnequipAt(k);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        void SkillWindow(int id)
        {
            if (P.Kit != null) { KitWindow(); return; }             // 新故事：專屬技能（KitHud.cs，第 33 批）
            GUILayout.Label("職業：" + JobDatabase.Names[P.stats.job] + "　剩餘技能點數：" + P.stats.skillPoints, bold);
            if (PlayerController.ActionMode) SkillPicker();         // 拖技能到 Q、E、R（SkillDrag.cs）
            skillScroll = GUILayout.BeginScrollView(skillScroll);   // 技能變多了，可以捲動
            for (int i = 0; i < SkillDatabase.Count; i++)
            {
                if (!JobDatabase.Allows(P.stats.job, i)) continue;   // 只列目前職業的技能（和共通的療癒）
                if (StoryMode.On && P.skillLevels[i] <= 0) continue;  // 新故事：還沒學會的不列出來（第 30 批）
                var info = SkillDatabase.Get(i);
                int lv = P.skillLevels[i];
                GUILayout.BeginHorizontal();
                bool act = PlayerController.ActionMode;
                GUILayout.Label("[" + info.job + "] " + info.key + "  " + (act ? info.name.Split(' ')[0] : info.name), bold, GUILayout.Width(act ? 190 : 250));
                if (act)
                {
                    string[] sk = { "Q", "E", "R" };   // 亮黃色 = 目前放在這一格
                    for (int k = 0; k < 3; k++)
                    {
                        if (!PlayerController.CanSlot(k, i)) continue;
                        Color old = GUI.color;
                        if (PlayerController.SlotSkill(k) == i) GUI.color = new Color(1f, 0.85f, 0.3f);
                        if (GUILayout.Button(sk[k], GUILayout.Width(26))) PlayerController.SetSlot(k, i);
                        GUI.color = old;
                    }
                }
                GUILayout.Label("Lv " + lv + "/" + info.maxLevel, GUILayout.Width(60));
                GUI.enabled = P.stats.skillPoints > 0 && lv < info.maxLevel && StageProgress.CanLearn(lv);
                if (GUILayout.Button("+", GUILayout.Width(28)))
                {
                    P.stats.skillPoints--;
                    P.skillLevels[i]++;
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Label("【" + Elements.Names[(int)Elements.OfSkill(i)] + "】" + info.desc + "　SP " + SkillDatabase.SpCost(i, Mathf.Max(1, lv))
                    + (SkillDatabase.IsMagic(i) ? "　詠唱 " + info.castTime.ToString("0.##") + " 秒" : ""), wrapSmall);
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();
            if (StoryMode.On) GUILayout.Label(StorySkills.Hint(), wrapSmall);
            if (GUILayout.Button("關閉")) showSkills = false;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        void ShopWindow(int id)
        {
            var s = P.stats;
            var inv = P.inventory;
            DrawNpcQuests();
            GUILayout.Label("持有金幣：" + s.coins.ToString("N0"), bold);

            GUILayout.Label("【購買】", small);
            ShopTabs();   // 武器防具商人：武器／衣服／鞋子分頁（EquipHud.cs）
            string buyId = null; int buyCount = 0;
            buyScroll = GUILayout.BeginScrollView(buyScroll, GUILayout.Height(SellsEquip() ? 240 : 170));
            foreach (var itemId in activeNpc.stock)
            {
                var d = ItemDatabase.Get(itemId);
                if (d == null || !ShopShows(d)) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(d.name + "（" + d.desc + "）", GUILayout.Width(220));
                GUILayout.Label(d.buyPrice + " z", GUILayout.Width(60));
                GUI.enabled = s.coins >= d.buyPrice;
                if (GUILayout.Button("買1", GUILayout.Width(44))) { buyId = itemId; buyCount = 1; }
                GUI.enabled = s.coins >= d.buyPrice * 10;
                if (GUILayout.Button("買10", GUILayout.Width(50))) { buyId = itemId; buyCount = 10; }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                NeedLine(d);   // 裝備：「Lv15　劍士、斧師」，現在穿不了就變紅
            }
            GUILayout.EndScrollView();

            GUILayout.Label("【販賣】", small);
            string sellId = null; bool sellAll = false;
            sellScroll = GUILayout.BeginScrollView(sellScroll, GUILayout.Height(150));
            foreach (var it in inv.items)
            {
                var d = ItemDatabase.Get(it.id);
                if (d == null || d.sellPrice <= 0) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(d.name + " x" + it.count, GUILayout.Width(220));
                GUILayout.Label(d.sellPrice + " z", GUILayout.Width(60));
                if (GUILayout.Button("賣1", GUILayout.Width(44))) { sellId = it.id; }
                if (GUILayout.Button("全賣", GUILayout.Width(50))) { sellId = it.id; sellAll = true; }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("一鍵賣掉所有收集品"))
            {
                int total = 0;
                var list = new List<InvItem>(inv.items);
                foreach (var it in list)
                {
                    var d = ItemDatabase.Get(it.id);
                    if (d == null || d.type != ItemType.Etc) continue;
                    total += d.sellPrice * it.count;
                    inv.Remove(it.id, it.count);
                }
                s.coins += total;
                if (total > 0) GameManager.Log("賣出收集品，獲得 " + total + " 金幣", new Color(1f, 0.9f, 0.5f));
            }
            if (GUILayout.Button("關閉")) activeNpc = null;
            GUILayout.EndHorizontal();

            if (buyId != null)
            {
                var d = ItemDatabase.Get(buyId);
                int cost = d.buyPrice * buyCount;
                if (s.coins >= cost)
                {
                    s.coins -= cost;
                    inv.Add(buyId, buyCount);
                    GameManager.Log("購買 " + d.name + " x" + buyCount + "（-" + cost + " z）", new Color(1f, 0.9f, 0.5f));
                }
            }
            if (sellId != null)
            {
                var d = ItemDatabase.Get(sellId);
                int n = sellAll ? inv.Count(sellId) : 1;
                if (inv.Remove(sellId, n))
                {
                    s.coins += d.sellPrice * n;
                    GameManager.Log("賣出 " + d.name + " x" + n + "（+" + d.sellPrice * n + " z）", new Color(1f, 0.9f, 0.5f));
                }
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        /// <summary>NPC 視窗裡的任務區塊（暫時版；正式的任務介面在下一步）</summary>
        void DrawNpcQuests()
        {
            if (activeNpc == null || string.IsNullOrEmpty(activeNpc.npcId) || SaveSystem.Adventure) return;   // 舊任務要走去其他地圖，闖關時先不顯示
            var quests = QuestManager.ForNpc(activeNpc.npcId);
            if (quests.Count == 0) return;
            QuestData accept = null, turnIn = null;
            GUILayout.Label("【任務】", bold);
            foreach (var q in quests)
            {
                var st = QuestManager.GetState(q);
                string talk = st == QuestState.Available ? q.dialog.offer
                            : st == QuestState.ReadyToTurnIn ? q.dialog.complete
                            : q.dialog.progress;
                GUILayout.Label("◆ " + q.title, small);
                if (!string.IsNullOrEmpty(talk)) GUILayout.Label(talk, wrapSmall);
                if (st != QuestState.Available) GUILayout.Label(QuestManager.ProgressText(q), wrapSmall);
                if (st == QuestState.Available && GUILayout.Button("接受任務")) accept = q;
                if (st == QuestState.ReadyToTurnIn && GUILayout.Button("回報任務")) turnIn = q;
            }
            GUILayout.Space(6);
            if (accept != null) QuestManager.Accept(accept);
            if (turnIn != null) QuestManager.TurnIn(turnIn);
        }

        void GuideWindow(int id)
        {
            GUILayout.Label("歡迎光臨嚮導服務！", bold);
            GUILayout.Label("有什麼可以為您服務的嗎？", small);
            GUILayout.Space(6);
            DrawNpcQuests();
            if (GUILayout.Button("儲存遊戲紀錄"))
            {
                SaveSystem.Save(P);
            }
            if (GUILayout.Button("恢復 HP / SP（免費）"))
            {
                P.stats.hp = P.stats.MaxHP;
                P.stats.sp = P.stats.MaxSP;
                GameManager.Log("嚮導：已為您恢復體力！", new Color(0.6f, 1f, 0.6f));
            }
            if (GUILayout.Button("離開")) activeNpc = null;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        void SystemWindow(int id)
        {
            if (!Solo)
            {
                GUILayout.Label("存檔位置：", small);
                GUILayout.Label(SaveSystem.FilePath, wrapSmall);
                GUILayout.Space(6);
            }
            VolumeRows(GUILayoutUtility.GetRect(400f, 96f));   // 音樂、音效、全螢幕／視窗化（FeelHud.cs）
            if (GUILayout.Button("存檔")) SaveSystem.Save(P);
            if (StageManager.InStage && GUILayout.Button(Solo ? "先回城鎮（走到哪裡會記得）" : "放棄這一關，回城鎮")) { showSystem = false; StageManager.Leave(); }
            if (GUILayout.Button("存檔並回到標題畫面")) { showSystem = false; TitleScreen.Return(); }
            GUI.enabled = SaveSystem.HasSave;
            if (GUILayout.Button("讀取存檔"))
            {
                MapTravel.LoadSave(SaveSystem.Peek());   // 存檔在別張地圖時會先換過去
            }
            GUI.enabled = true;
            if (!Solo && GUILayout.Button("建立新角色（刪除存檔）"))
            {
                SaveSystem.Delete();
                P.NewCharacter();
                GameManager.Log("已建立新角色。", new Color(1f, 0.9f, 0.5f));
                // 新角色從微風湖畔開始
                if (MapRegistry.Current != null && MapRegistry.Current.id != MapRegistry.Town)
                    MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);
            }
            GUILayout.Space(4);
            ArtLibrary.Outfits(out var oIds, out var oNames);
            if (!StoryMode.On)   // 新故事的主角固定是艾倫，不換外觀（第 28 批）
            {
                GUILayout.Label(Solo ? "換一套外觀：" : "職業外觀（目前只換造型與武器外觀）：", small);
                int cur = System.Array.IndexOf(oIds, P.outfit);
                int pick = GUILayout.SelectionGrid(Mathf.Max(0, cur), oNames, 3);
                if (pick != cur) { P.outfitChosen = true; P.SetOutfit(oIds[pick]); }
            }
            if (!Solo && oIds.Length == SpriteFactory.OutfitIds.Length)
                GUILayout.Label("把角色素材放進 exe 旁邊的 Art/Characters 就會出現在這裡", small);
            GUILayout.Space(4);
            if (GUILayout.Button(showHelp ? "隱藏操作說明" : "顯示操作說明")) showHelp = !showHelp;
            if (GUILayout.Button(CameraController.BattleView ? "野外戰鬥視角：開（從上往下看）" : "野外戰鬥視角：關（原本的低角度）")) CameraController.BattleView = !CameraController.BattleView;
            GUILayout.Space(6);
            if (!Solo) GUILayout.Label("小提示：\n• 城鎮周圍是噗嚕、草原兔、綠毛蟲\n• 越往外圍怪越強，橘噗嚕會主動攻擊\n• 西北角有野狼群、東北角有首領天使噗嚕\n• 嚮導可以免費回滿血並存檔", wrapSmall);
            if (GUILayout.Button("關閉")) showSystem = false;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }
    }
}
