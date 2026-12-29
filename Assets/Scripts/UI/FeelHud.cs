using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 10 批的介面：受傷紅邊、反擊提示、有圖的頭像、改名字、音量、魔王的暈眩條。</summary>
    public partial class GameUI
    {
        // ───────────────────────── 受傷紅邊、反擊提示 ─────────────────────────

        static Texture2D edgeTex;

        void DrawFeel(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = P.HurtEdge;
            if (k > 0.01f)
            {
                if (edgeTex == null) edgeTex = MakeEdge(64);
                Color old = GUI.color;
                GUI.color = new Color(0.85f, 0.05f, 0.05f, k * 0.75f);
                GUI.DrawTexture(new Rect(0f, 0f, W, H), edgeTex);
                GUI.color = old;
            }
            if (P.CounterReady) Num(new Rect(W * 0.5f - 120f, H - 128f, 240f, 26f), "反擊機會！下一擊 1.5 倍", new Color(0.5f, 0.95f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 12f)), 17);
        }

        // 中間透明、越靠邊越紅的圖
        static Texture2D MakeEdge(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                    float d = Mathf.Pow(Mathf.Pow(u, 4f) + Mathf.Pow(v, 4f), 0.25f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01((d - 0.6f) / 0.45f), 1.6f)));
                }
            t.Apply();
            return t;
        }

        // ───────────────────────── 頭像 ─────────────────────────

        static readonly Dictionary<string, Texture2D> faces = new Dictionary<string, Texture2D>();

        /// <summary>人物頭像（Resources/Portraits/，六角框和星星已經畫在圖裡，第 25 批）；沒有圖就回傳 null</summary>
        public static Texture2D Face(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Texture2D t;
            if (!faces.TryGetValue(key, out t)) faces[key] = t = Resources.Load<Texture2D>("Portraits/" + key);
            return t;
        }

        /// <summary>畫六角框的插畫頭像（第 25 批）；r = 大約的半徑。沒有圖就畫圓形底色和外框，回傳 false</summary>
        bool DrawFace(Vector2 c, float r, string key, Color ring)
        {
            var t = Face(key);
            if (t != null)
            {
                float k = r * 1.08f / 224f;   // 圖是 512，六角框的半徑 224，中心在 (256, 268)
                GUI.DrawTexture(new Rect(c.x - 256f * k, c.y - 268f * k, 512f * k, 512f * k), t);
                return true;
            }
            UIArt.DrawCircle(c + new Vector2(0f, 2f), r + 2f, new Color(0f, 0f, 0f, 0.4f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, r, Dark, UIArt.CircleFlat);
            UIArt.DrawCircle(c, r, ring, UIArt.Ring);
            return false;
        }

        /// <summary>頭像右下角的小圓牌（等級）</summary>
        void LevelBadge(Vector2 c, float r, int lv)
        {
            UIArt.DrawCircle(c, r, new Color(0.06f, 0.06f, 0.12f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, r, Amber, UIArt.Ring);
            Num(new Rect(c.x - r - 4f, c.y - r, r * 2f + 8f, r * 2f), lv.ToString(), Color.white, Mathf.RoundToInt(r * 1.2f));
        }

        /// <summary>玩家現在的頭像</summary>
        static string PlayerFace { get { return P.Model3DName; } }

        /// <summary>劇情裡說話的人用哪張頭像；旁白和還沒露面的聲音沒有</summary>
        public static string SpeakerFace(string who)
        {
            if (who == "旅人") return PlayerFace;
            if (StoryMode.On && StoryFolk.FaceOf(who) != null) return StoryFolk.FaceOf(who);   // 新故事的人（第 28 批）
            if (who == "記憶") return StageStory.Playing > 0 ? "boss_" + StageDatabase.Get(StageStory.Playing).bossId : null;   // 這是誰的記憶
            if (TownTalk.FaceOf(who) != null) return TownTalk.FaceOf(who);   // 城鎮的居民
            if (who == "哥哥" || who == "信") return "brother";              // 信是哥哥寫的
            if (who == "莉娜") return "lina";
            if (who == "紙星星") return "brother";                            // 第 24 批
            if (who == "布丁") return "pudding";
            if (who == "奶奶") return "chr_granny";
            if (who == "小麥") return "chr_child";
            if (who == "老鐸") return "chr_merchant";
            if (who == "星語嚮導") return "guide";
            for (int i = 1; i <= StageDatabase.Count; i++)
            {
                var s = StageDatabase.Get(i);
                if (s != null && s.boss == who) return "boss_" + s.bossId;
            }
            return null;
        }

        /// <summary>劇情裡顯示的名字：旅人換成玩家自己取的名字</summary>
        public static string SpeakerName(string who) { return who == "旅人" ? P.stats.charName : who; }

        // ───────────────────────── 改名字 ─────────────────────────

        string newName;   // null = 沒有在改名字

        void NameRow()
        {
            GUILayout.BeginHorizontal();
            if (newName == null)
            {
                GUILayout.Label("名字：" + P.stats.charName + "　" + (P.Kit != null ? P.Kit.title : P.stats.jobName), bold);
                if (!StoryMode.On && GUILayout.Button("改名字", GUILayout.Width(70f))) { newName = P.stats.charName; GameInput.BeginTyping(); }
            }
            else
            {
                var e = Event.current;   // 要在輸入框之前看按鍵，不然會被它吃掉
                bool ok = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
                bool cancel = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
                newName = GUILayout.TextField(newName, 8);
                if (GUILayout.Button("確定", GUILayout.Width(50f)) || ok) EndName(true);
                else if (cancel) EndName(false);
            }
            GUILayout.EndHorizontal();
        }

        void EndName(bool save)
        {
            if (newName == null) return;
            if (save) P.Rename(newName);
            newName = null;
            GUIUtility.keyboardControl = 0;
            GameInput.EndTyping();
        }

        // ───────────────────────── 音量 ─────────────────────────

        /// <summary>一條音量：名字、減、條、加。每按一下 10%，也可以直接點條上的位置</summary>
        float VolumeRow(Rect r, string label, float v)
        {
            ShadowText(new Rect(r.x, r.y, 50f, r.height), label, Color.white, shadowLeft, 14);
            if (GUI.Button(new Rect(r.x + 52f, r.y, 26f, r.height), "－")) v -= 0.1f;
            Rect bar = new Rect(r.x + 84f, r.y + r.height * 0.5f - 6f, r.width - 84f - 82f, 12f);
            UIArt.RoundBar(bar, v, Amber);
            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && new Rect(bar.x - 6f, r.y, bar.width + 12f, r.height).Contains(e.mousePosition))
            {
                v = (e.mousePosition.x - bar.x) / bar.width;
                e.Use();
            }
            if (GUI.Button(new Rect(bar.xMax + 6f, r.y, 26f, r.height), "＋")) v += 0.1f;
            v = Mathf.Clamp01(Mathf.Round(v * 20f) / 20f);
            ShadowText(new Rect(bar.xMax + 36f, r.y, 46f, r.height), v <= 0f ? "關" : Mathf.RoundToInt(v * 100f) + "%", Color.white, shadowLeft, 13);
            return v;
        }

        void VolumeRows(Rect r)
        {
            GameAudio.MusicVol = VolumeRow(new Rect(r.x, r.y, r.width, 26f), "音樂", GameAudio.MusicVol);
            GameAudio.SfxVol = VolumeRow(new Rect(r.x, r.y + 32f, r.width, 26f), "音效", GameAudio.SfxVol);
            ScreenRow(new Rect(r.x, r.y + 64f, r.width, 26f));
        }

        /// <summary>畫面：全螢幕、視窗化兩顆按鈕，現在用的那一顆是亮的（第 20 批，DisplayMode.cs）</summary>
        void ScreenRow(Rect r)
        {
            ShadowText(new Rect(r.x, r.y, 50f, r.height), "畫面", Color.white, shadowLeft, 14);
            float w = (r.width - 52f - 48f) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                bool full = i == 0, on = DisplayMode.Full == full;
                Color old = GUI.color;
                GUI.color = on ? Color.white : new Color(0.52f, 0.52f, 0.58f);
                if (GUI.Button(new Rect(r.x + 52f + i * (w + 6f), r.y, w, r.height), (on ? "● " : "") + (full ? "全螢幕" : "視窗化")) && !on) DisplayMode.Set(full);
                GUI.color = old;
            }
            ShadowText(new Rect(r.xMax - 36f, r.y, 36f, r.height), "F11", Color.white, shadowLeft, 13);
        }

        // ───────────────────────── 魔王的暈眩條 ─────────────────────────

        /// <summary>魔王血條下面的黃色細條：打牠會累積，滿了就倒下；倒下時變成倒數</summary>
        void DrawStunBar(Rect r, StageBoss b)
        {
            if (b == null || !b.HasStunBar) return;
            Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.65f));
            float k = b.StunBar;
            Color c = b.Dizzy ? BreakInfo.Col(b.DizzyKind) : k >= 1f ? Color.Lerp(Amber, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f)) : Amber;
            Fill(new Rect(r.x, r.y, r.width * k, r.height), c);
        }

        static string BossStatus(StageBoss b)
        {
            if (b.Dizzy) return "破綻：" + BreakInfo.Name(b.DizzyKind) + "！" + BreakInfo.Tip(b.DizzyKind);
            return b.Status ?? (b.HasStunBar && b.StunBar >= 1f ? "站不穩了，快露出破綻了！" : null);
        }
    }
}
