using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 程式產生的介面圖形（圓角面板、圓形按鈕、光暈）與自訂 GUISkin。
    /// 不需要任何圖片素材。
    /// </summary>
    public static class UIArt
    {
        public static Texture2D Panel, PanelLight, Button, ButtonHover, ButtonActive, BarBg, BarFill, Chip;
        public static Texture2D Circle, CircleFlat, Ring, Glow;
        public static GUIStyle PanelLightStyle, BarBgStyle, BarFillStyle, ChipStyle;
        public static GUISkin Skin;

        static bool ready;

        public static void Init()
        {
            if (ready && Skin != null) return;
            ready = true;

            Panel = RoundRect(48, 48, 12, new Color(0.10f, 0.13f, 0.21f, 0.86f), new Color(0.06f, 0.08f, 0.14f, 0.86f), new Color(0.62f, 0.74f, 0.92f, 0.55f), 1.5f);
            PanelLight = RoundRect(48, 48, 12, new Color(0.08f, 0.10f, 0.16f, 0.55f), new Color(0.05f, 0.06f, 0.10f, 0.55f), new Color(1f, 1f, 1f, 0.18f), 1f);
            Button = RoundRect(32, 32, 9, new Color(0.33f, 0.56f, 0.84f), new Color(0.18f, 0.34f, 0.60f), new Color(0.80f, 0.90f, 1f, 0.75f), 1.2f);
            ButtonHover = RoundRect(32, 32, 9, new Color(0.42f, 0.66f, 0.94f), new Color(0.24f, 0.42f, 0.70f), new Color(1f, 1f, 1f, 0.9f), 1.2f);
            ButtonActive = RoundRect(32, 32, 9, new Color(0.16f, 0.30f, 0.52f), new Color(0.24f, 0.42f, 0.68f), new Color(0.80f, 0.90f, 1f, 0.75f), 1.2f);
            BarBg = RoundRect(32, 14, 7, new Color(0f, 0f, 0f, 0.62f), new Color(0f, 0f, 0f, 0.62f), new Color(1f, 1f, 1f, 0.22f), 1f);
            BarFill = RoundRect(32, 14, 7, Color.white, new Color(0.78f, 0.78f, 0.78f), new Color(1f, 1f, 1f, 0f), 0f);
            Chip = RoundRect(24, 18, 9, new Color(0.85f, 0.25f, 0.25f), new Color(0.65f, 0.12f, 0.15f), new Color(1f, 1f, 1f, 0.5f), 1f);

            Circle = MakeCircle(128, true);
            CircleFlat = MakeCircle(128, false);
            Ring = MakeRing(128, 5f);
            Glow = MakeGlow(64);

            PanelLightStyle = Nine(PanelLight, 12);
            BarBgStyle = new GUIStyle { normal = { background = BarBg }, border = new RectOffset(7, 7, 0, 0) };
            BarFillStyle = new GUIStyle { normal = { background = BarFill }, border = new RectOffset(7, 7, 0, 0) };
            ChipStyle = Nine(Chip, 8);
            ChipStyle.alignment = TextAnchor.MiddleCenter;
            ChipStyle.fontSize = 11;
            ChipStyle.fontStyle = FontStyle.Bold;
            ChipStyle.normal.textColor = Color.white;

            BuildSkin();
        }

        static GUIStyle Nine(Texture2D t, int b)
        {
            return new GUIStyle { normal = { background = t }, border = new RectOffset(b, b, b, b) };
        }

        static void BuildSkin()
        {
            Skin = Object.Instantiate(GUI.skin);
            Color text = new Color(0.93f, 0.95f, 0.99f);

            Skin.label.normal.textColor = text;

            Skin.box.normal.background = Panel;
            Skin.box.border = new RectOffset(12, 12, 12, 12);
            Skin.box.normal.textColor = text;

            Skin.window.normal.background = Panel;
            Skin.window.onNormal.background = Panel;
            Skin.window.border = new RectOffset(12, 12, 12, 12);
            Skin.window.padding = new RectOffset(12, 12, 32, 12);
            Skin.window.fontSize = 15;
            Skin.window.fontStyle = FontStyle.Bold;
            Skin.window.alignment = TextAnchor.UpperCenter;
            Skin.window.contentOffset = new Vector2(0f, -22f);   // 標題畫在最上面那 32 點裡（內容從 32 開始），不跟第一行擠在一起
            Skin.window.normal.textColor = new Color(1f, 0.88f, 0.55f);
            Skin.window.onNormal.textColor = new Color(1f, 0.88f, 0.55f);

            var b = Skin.button;
            b.normal.background = Button;
            b.hover.background = ButtonHover;
            b.active.background = ButtonActive;
            b.focused.background = Button;
            b.onNormal.background = ButtonActive;
            b.onHover.background = ButtonHover;
            b.onActive.background = ButtonActive;
            b.border = new RectOffset(9, 9, 9, 9);
            b.fontStyle = FontStyle.Bold;
            b.normal.textColor = Color.white;
            b.hover.textColor = Color.white;
            b.active.textColor = new Color(0.85f, 0.9f, 1f);
            b.focused.textColor = Color.white;

            Skin.scrollView.normal.background = PanelLight;
            Skin.scrollView.border = new RectOffset(12, 12, 12, 12);
            Skin.scrollView.padding = new RectOffset(4, 4, 4, 4);
        }

        // ───────────────────────── 繪圖輔助 ─────────────────────────

        /// <summary>畫一個上色的圓（center/radius 為 GUI 座標）</summary>
        public static void DrawCircle(Vector2 c, float r, Color col, Texture2D tex = null)
        {
            Color old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), tex ?? Circle);
            GUI.color = old;
        }

        /// <summary>由下往上填滿的圓（冷卻遮罩用），frac = 0~1</summary>
        public static void DrawCircleFillFromTop(Vector2 c, float r, float frac, Color col)
        {
            if (frac <= 0f) return;
            float h = r * 2f * Mathf.Clamp01(frac);
            GUI.BeginGroup(new Rect(c.x - r, c.y - r, r * 2f, h));
            Color old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(0f, 0f, r * 2f, r * 2f), CircleFlat);
            GUI.color = old;
            GUI.EndGroup();
        }

        public static void RoundBar(Rect r, float frac, Color fill)
        {
            if (Event.current.type != EventType.Repaint) return;
            BarBgStyle.Draw(r, false, false, false, false);
            frac = Mathf.Clamp01(frac);
            if (frac <= 0f) return;
            Color old = GUI.color;
            GUI.color = fill;
            float w = Mathf.Max(r.height, (r.width - 2f) * frac);
            BarFillStyle.Draw(new Rect(r.x + 1f, r.y + 1f, w, r.height - 2f), false, false, false, false);
            GUI.color = old;
        }

        // ───────────────────────── 貼圖產生 ─────────────────────────

        static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
        }

        public static Texture2D RoundRect(int w, int h, float radius, Color top, Color bottom, Color border, float bw)
        {
            var t = NewTex(w, h);
            var px = new Color[w * h];
            float hx = w * 0.5f, hy = h * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px0 = x + 0.5f - hx, py0 = y + 0.5f - hy;
                    float dx = Mathf.Max(Mathf.Abs(px0) - (hx - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(py0) - (hy - radius), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - radius; // <0 內部
                    float a = Mathf.Clamp01(0.5f - d);
                    Color c = Color.Lerp(bottom, top, (float)y / (h - 1));
                    if (bw > 0f)
                    {
                        float bmix = Mathf.Clamp01(d + bw + 0.5f);
                        c = Color.Lerp(c, new Color(border.r, border.g, border.b, Mathf.Max(border.a, c.a)), bmix * border.a);
                    }
                    c.a *= a;
                    px[y * w + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>白色圓形；gloss = 上亮下暗＋白色外框，搭配 GUI.color 上色</summary>
        static Texture2D MakeCircle(int s, bool gloss)
        {
            var t = NewTex(s, s);
            var px = new Color[s * s];
            float c = s * 0.5f, r = s * 0.5f - 1f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    Color col = Color.white;
                    if (gloss)
                    {
                        float v = 0.72f + 0.28f * ((float)y / s);               // 上亮下暗
                        float rim = Mathf.Clamp01((d - (r - 6f)) / 6f);          // 外圈
                        v = Mathf.Lerp(v, 1f, rim * 0.8f);
                        float spec = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(c * 0.75f, s * 0.78f)) / (s * 0.28f));
                        v += spec * spec * 0.25f;
                        col = new Color(v, v, v, 1f);
                    }
                    col.a = a;
                    px[y * s + x] = col;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeRing(int s, float width)
        {
            var t = NewTex(s, s);
            var px = new Color[s * s];
            float c = s * 0.5f, r = s * 0.5f - 1f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    float outer = Mathf.Clamp01(r - d + 0.5f);
                    float inner = Mathf.Clamp01(d - (r - width) + 0.5f);
                    px[y * s + x] = new Color(1f, 1f, 1f, outer * inner);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeGlow(int s)
        {
            var t = NewTex(s, s);
            var px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
