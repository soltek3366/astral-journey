using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 程式繪製的 2D 像素風紙片人（原創設計，不需要任何圖片素材）。
    /// 設計座標：左上角為 (0,0)、y 向下；S 為縮放（設計稿 96x128 → 實際 48x64 像素）。
    /// Pixel = true 時無反鋸齒、1 像素硬描邊、Point 取樣，呈現點陣圖風格。
    /// </summary>
    public class SpriteCanvas
    {
        public readonly int W, H;
        public float S = 1f;
        public bool Pixel;
        readonly Color[] px;
        static readonly Color ClearCol = new Color(0.16f, 0.11f, 0.10f, 0f);

        public SpriteCanvas(int w, int h)
        {
            W = w; H = h;
            px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = ClearCol;
        }

        void Blend(int x, int y, Color c, float cov)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            if (Pixel) cov = cov >= 0.5f ? 1f : 0f;
            float a = c.a * cov;
            if (a <= 0f) return;
            int i = y * W + x;
            Color d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 0f) return;
            Color r = (c * a + d * (d.a * (1f - a))) / oa;
            r.a = oa;
            px[i] = r;
        }

        /// <summary>三階賽璐璐：亮部、中間調、陰影、深陰影（陰影偏暖紫，比較有手繪感）</summary>
        static Color Cel(Color c, float nx, float ny, float k)
        {
            float l = -0.55f * nx - 0.65f * ny;
            Color o;
            if (l < -0.75f) o = new Color(c.r * 0.58f, c.g * 0.54f, c.b * 0.66f, c.a);
            else if (l < -0.2f) o = new Color(c.r * 0.78f, c.g * 0.75f, c.b * 0.84f, c.a);
            else o = c;
            if (l > 0.5f && k < 0.9f) o = Color.Lerp(o, new Color(1f, 0.98f, 0.9f, c.a), 0.22f);
            return o;
        }

        /// <summary>選擇性描邊：外框顏色取相鄰像素的深色版本（不是純黑），像素畫常用技巧</summary>
        public bool SelectiveOutline = true;

        public void Ellipse(float cx, float cy, float rx, float ry, Color c, bool shade = true)
        {
            cx *= S; cy *= S; rx *= S; ry *= S;
            if (rx < 0.3f || ry < 0.3f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + rx + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + ry + 1));
            float m = Mathf.Min(rx, ry);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float k = Mathf.Sqrt(nx * nx + ny * ny);
                    float cov = Mathf.Clamp01(0.5f - (k - 1f) * m);
                    if (cov <= 0f) continue;
                    Blend(x, y, shade ? Cel(c, nx, ny, k) : c, cov);
                }
        }

        public void Erase(float cx, float cy, float rx, float ry)
        {
            cx *= S; cy *= S; rx *= S; ry *= S;
            float m = Mathf.Min(rx, ry);
            for (int y = Mathf.Max(0, (int)(cy - ry - 1)); y < Mathf.Min(H, (int)(cy + ry + 2)); y++)
                for (int x = Mathf.Max(0, (int)(cx - rx - 1)); x < Mathf.Min(W, (int)(cx + rx + 2)); x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float cov = Mathf.Clamp01(0.5f - (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * m);
                    if (Pixel) cov = cov >= 0.5f ? 1f : 0f;
                    var p = px[y * W + x];
                    p.a *= 1f - cov;
                    px[y * W + x] = p;
                }
        }

        public void Rect(float x, float y, float w, float h, float r, Color c, bool shade = true)
        {
            x *= S; y *= S; w *= S; h *= S; r *= S;
            float cx = x + w * 0.5f, cy = y + h * 0.5f, hx = w * 0.5f, hy = h * 0.5f;
            r = Mathf.Min(r, Mathf.Min(hx, hy));
            for (int py = Mathf.Max(0, (int)y - 1); py < Mathf.Min(H, (int)(y + h) + 2); py++)
                for (int pxx = Mathf.Max(0, (int)x - 1); pxx < Mathf.Min(W, (int)(x + w) + 2); pxx++)
                {
                    float dx = Mathf.Max(Mathf.Abs(pxx + 0.5f - cx) - (hx - r), 0f);
                    float dy = Mathf.Max(Mathf.Abs(py + 0.5f - cy) - (hy - r), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov <= 0f) continue;
                    float nx = (pxx + 0.5f - cx) / hx, ny = (py + 0.5f - cy) / hy;
                    Blend(pxx, py, shade ? Cel(c, nx, ny, 0f) : c, cov);
                }
        }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            a *= S; b *= S; c *= S;
            float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
            float sign = Mathf.Sign((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
            for (int y = Mathf.Max(0, (int)minY - 1); y < Mathf.Min(H, (int)maxY + 2); y++)
                for (int x = Mathf.Max(0, (int)minX - 1); x < Mathf.Min(W, (int)maxX + 2); x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(EdgeDist(a, b, p, sign), Mathf.Min(EdgeDist(b, c, p, sign), EdgeDist(c, a, p, sign)));
                    float cov = Mathf.Clamp01(d + 0.5f);
                    if (cov > 0f) Blend(x, y, col, cov);
                }
        }

        public void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color col)
        {
            Tri(new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x2, y2), col);
            Tri(new Vector2(x0, y0), new Vector2(x2, y2), new Vector2(x3, y3), col);
        }

        static float EdgeDist(Vector2 a, Vector2 b, Vector2 p, float sign)
        {
            Vector2 e = b - a;
            float len = e.magnitude;
            if (len < 1e-4f) return 1e4f;
            return sign * ((e.x * (p.y - a.y) - e.y * (p.x - a.x)) / len);
        }

        public void Line(float x0, float y0, float x1, float y1, float w, Color c)
        {
            x0 *= S; y0 *= S; x1 *= S; y1 *= S; w *= S;
            Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), ab = b - a;
            float r = Mathf.Max(0.5f, w * 0.5f);
            for (int y = Mathf.Max(0, (int)(Mathf.Min(y0, y1) - r - 1)); y < Mathf.Min(H, (int)(Mathf.Max(y0, y1) + r + 2)); y++)
                for (int x = Mathf.Max(0, (int)(Mathf.Min(x0, x1) - r - 1)); x < Mathf.Min(W, (int)(Mathf.Max(x0, x1) + r + 2)); x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float d = Vector2.Distance(p, a + ab * t) - r;
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov > 0f) Blend(x, y, c, cov);
                }
        }

        /// <summary>外描邊。像素模式：1 像素硬邊；一般模式：柔邊</summary>
        public void Outline(Color oc, float thick = 2f)
        {
            var src = (Color[])px.Clone();
            if (Pixel)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (src[y * W + x].a >= 0.5f) continue;
                        int n = 0;
                        Color sum = Color.clear;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int sx = x + dx, sy = y + dy;
                                if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
                                Color s = src[sy * W + sx];
                                if (s.a >= 0.5f) { sum += s; n++; }
                            }
                        if (n == 0) continue;
                        Color e = oc;
                        if (SelectiveOutline)
                        {
                            Color avg = sum / n;
                            e = Color.Lerp(new Color(avg.r * 0.32f, avg.g * 0.26f, avg.b * 0.26f), oc, 0.35f);
                        }
                        e.a = 1f;
                        px[y * W + x] = e;
                    }
                return;
            }
            int r = Mathf.CeilToInt(thick);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color cur = src[y * W + x];
                    if (cur.a >= 0.99f) continue;
                    float maxA = 0f;
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int sx = x + dx, sy = y + dy;
                            if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
                            float w = Mathf.Clamp01(thick + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                            if (w > 0f) maxA = Mathf.Max(maxA, src[sy * W + sx].a * w);
                        }
                    if (maxA <= 0f) continue;
                    float oa = maxA * oc.a;
                    float a = cur.a + oa * (1f - cur.a);
                    Color c = a > 0f ? (cur * cur.a + oc * (oa * (1f - cur.a))) / a : oc;
                    c.a = a;
                    px[y * W + x] = c;
                }
        }

        /// <summary>輸出成可讀取的貼圖（可放大 scale 倍，最近點取樣保持像素感）</summary>
        public Texture2D ToTexture(int scale = 1)
        {
            int w = W * scale, h = H * scale;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var outPx = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = px[(y / scale) * W + (x / scale)];
                    if (c.a <= 0f) c = new Color(0f, 0f, 0f, 0f);
                    outPx[(h - 1 - y) * w + x] = c;
                }
            tex.SetPixels(outPx);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>最後一張轉成 Sprite 的畫布（給總覽圖用）</summary>
        public static SpriteCanvas LastPainted;

        public Sprite ToSprite(float worldHeight, float pivotFromBottomPx)
        {
            LastPainted = this;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = Pixel ? FilterMode.Point : FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var flipped = new Color[px.Length];
            for (int y = 0; y < H; y++)
                System.Array.Copy(px, y * W, flipped, (H - 1 - y) * W, W);
            tex.SetPixels(flipped);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, pivotFromBottomPx / H), H / worldHeight, 0, SpriteMeshType.FullRect);
        }
    }

    public enum HatType { None, Bandana, WizardHat, Hood, Cap, Headband, PriestCap }
    public enum WeaponType { None, Dagger, Sword, Staff, Bow, Mace, Axe }

    /// <summary>人物外觀參數（原創職業服裝）</summary>
    public class HumanLook
    {
        public Color skin = new Color(1f, 0.86f, 0.74f);
        public Color hair = new Color(0.55f, 0.34f, 0.18f);
        public int hairStyle;                       // 0 短髮 1 長髮 2 馬尾
        public Color eyes = new Color(0.25f, 0.16f, 0.12f);
        public Color shirt = new Color(0.86f, 0.72f, 0.5f);
        public Color trim = new Color(0.95f, 0.88f, 0.62f);
        public Color pants = new Color(0.45f, 0.32f, 0.22f);
        public Color shoes = new Color(0.32f, 0.21f, 0.15f);
        public Color? cape, robe, armor, apron;
        public HatType hat;
        public Color hatColor = Color.white;
        public WeaponType weapon = WeaponType.Dagger;
    }

    public static class SpriteFactory
    {
        public const float HumanHeight = 2.7f;
        static readonly Color Ink = new Color(0.18f, 0.12f, 0.12f);
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        static Color Dk(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }
        static Color Lt(Color c, float t) { return Color.Lerp(c, Color.white, t); }
        static Color C(float r, float g, float b) { return new Color(r, g, b); }
        static Vector2 V(float x, float y) { return new Vector2(x, y); }

        // ───────────────────────── 職業外觀（原創配色與造型） ─────────────────────────

        public static readonly string[] OutfitIds = { "beginner", "swordsman", "mage", "archer", "merchant", "priest", "thief" };
        public static readonly string[] OutfitNames = { "見習旅人", "劍士", "法師", "弓手", "商人", "牧師", "盜賊" };

        public static HumanLook Outfit(string id)
        {
            var L = new HumanLook();
            switch (id)
            {
                case "swordsman":
                    L.hair = C(0.72f, 0.30f, 0.18f); L.eyes = C(0.35f, 0.15f, 0.1f);
                    L.shirt = C(0.30f, 0.40f, 0.66f); L.trim = C(0.95f, 0.85f, 0.45f); L.pants = C(0.28f, 0.26f, 0.32f);
                    L.armor = C(0.78f, 0.80f, 0.85f); L.cape = C(0.75f, 0.20f, 0.20f);
                    L.weapon = WeaponType.Sword; break;
                case "mage":
                    L.hair = C(0.70f, 0.75f, 0.88f); L.hairStyle = 1; L.eyes = C(0.3f, 0.2f, 0.5f);
                    L.shirt = C(0.42f, 0.28f, 0.62f); L.robe = C(0.42f, 0.28f, 0.62f); L.trim = C(0.95f, 0.80f, 0.35f);
                    L.hat = HatType.WizardHat; L.hatColor = C(0.36f, 0.24f, 0.55f);
                    L.weapon = WeaponType.Staff; break;
                case "archer":
                    L.hair = C(0.95f, 0.80f, 0.45f); L.hairStyle = 2; L.eyes = C(0.2f, 0.4f, 0.25f);
                    L.shirt = C(0.38f, 0.58f, 0.32f); L.trim = C(0.85f, 0.72f, 0.45f); L.pants = C(0.50f, 0.38f, 0.25f);
                    L.hat = HatType.Bandana; L.hatColor = C(0.30f, 0.50f, 0.28f);
                    L.weapon = WeaponType.Bow; break;
                case "merchant":
                    L.hair = C(0.40f, 0.26f, 0.16f);
                    L.shirt = C(0.85f, 0.55f, 0.25f); L.trim = C(0.98f, 0.92f, 0.75f); L.pants = C(0.40f, 0.30f, 0.20f);
                    L.apron = C(0.55f, 0.42f, 0.30f); L.hat = HatType.Cap; L.hatColor = C(0.55f, 0.35f, 0.22f);
                    L.weapon = WeaponType.Axe; break;
                case "priest":
                    L.hair = C(0.62f, 0.42f, 0.25f); L.hairStyle = 1; L.eyes = C(0.25f, 0.3f, 0.55f);
                    L.shirt = C(0.94f, 0.94f, 0.98f); L.robe = C(0.94f, 0.94f, 0.98f); L.trim = C(0.30f, 0.45f, 0.80f);
                    L.hat = HatType.PriestCap; L.hatColor = C(0.94f, 0.94f, 0.98f);
                    L.weapon = WeaponType.Mace; break;
                case "thief":
                    L.hair = C(0.22f, 0.20f, 0.28f); L.eyes = C(0.45f, 0.15f, 0.2f);
                    L.shirt = C(0.38f, 0.32f, 0.45f); L.trim = C(0.70f, 0.25f, 0.30f); L.pants = C(0.18f, 0.16f, 0.22f);
                    L.cape = C(0.25f, 0.22f, 0.30f); L.hat = HatType.Bandana; L.hatColor = C(0.65f, 0.20f, 0.25f);
                    L.weapon = WeaponType.Dagger; break;
            }
            return L;
        }

        /// <summary>回傳 4 張：正面站、正面走、背面站、背面走</summary>
        public static Sprite[] Human(string key, HumanLook L)
        {
            if (cache.TryGetValue(key, out var s)) return s;
            s = new[] { PaintHuman(L, false, 0), PaintHuman(L, false, 1), PaintHuman(L, true, 0), PaintHuman(L, true, 1) };
            cache[key] = s;
            return s;
        }

        // ─────────── 新版：頭身比較高（約 1:3.5）的細緻像素人物 ───────────
        // 設計稿 128x192（S=0.5 → 64x96 像素），腳底在 y=186，面向右前方（3/4 視角）

        static Sprite PaintHuman(HumanLook L, bool back, int frame)
        {
            var c = new SpriteCanvas(64, 96) { S = 0.5f, Pixel = true };
            float lo = frame == 1 ? 5f : 0f, bob = frame == 1 ? -2f : 0f, arm = frame == 1 ? 4f : 0f;
            float hx = back ? 64f : 66f;
            bool robe = L.robe.HasValue;
            Color top = robe ? L.robe.Value : L.shirt;
            Color hairD = Dk(L.hair, 0.78f);
            Color skinD = Dk(L.skin, 0.86f);

            // 正面時：披風、長髮、馬尾在最後面
            if (!back)
            {
                if (L.cape.HasValue) c.Quad(46, 68 + bob, 86, 68 + bob, 98, 170, 34, 170, Dk(L.cape.Value, 0.75f));
                if (L.hairStyle == 1) c.Quad(44, 40 + bob, 66, 40 + bob, 64, 104 + bob, 40, 100 + bob, hairD);
                if (L.hairStyle == 2) { c.Ellipse(40, 46 + bob, 8, 16, hairD); c.Ellipse(36, 64 + bob, 6, 12, hairD); }
                c.Ellipse(hx - 4, 36 + bob, 26, 26, hairD);
            }

            // 腿與靴子
            if (!robe)
            {
                c.Rect(50 - lo, 122, 14, 44, 5, Dk(L.pants, 0.82f));
                c.Rect(48 - lo, 158, 17, 24, 5, Dk(L.shoes, 0.85f));
                c.Ellipse(58 - lo, 181, 10, 5, Dk(L.shoes, 0.85f));
                c.Rect(67 + lo, 122, 15, 44, 5, L.pants);
                c.Rect(66 + lo, 158, 18, 24, 5, L.shoes);
                c.Ellipse(78 + lo, 181, 11, 5, L.shoes);
                c.Rect(66 + lo, 158, 18, 5, 2, Lt(L.shoes, 0.25f), false); // 靴口
            }
            else
            {
                c.Ellipse(54 - lo * 0.5f, 182, 10, 5, L.shoes);
                c.Ellipse(76 + lo * 0.5f, 182, 11, 5, L.shoes);
            }

            // 後手臂
            c.Rect(36 - arm, 70 + bob, 12, 34, 6, Dk(top, 0.8f));
            c.Ellipse(42 - arm, 107 + bob, 5, 6, skinD);
            if (back)
            {
                c.Rect(82 + arm, 70 + bob, 12, 34, 6, Dk(top, 0.8f));
                c.Ellipse(88 + arm, 107 + bob, 5, 6, skinD);
            }

            // 脖子、軀幹
            c.Rect(59, 58 + bob, 13, 12, 3, skinD);
            c.Rect(45, 66 + bob, 42, 46, 10, top);
            if (!back) c.Rect(56, 66 + bob, 20, 8, 4, L.trim);                       // 領口
            if (!back && !robe) c.Line(66, 76 + bob, 66, 104 + bob, 2, Dk(top, 0.7f)); // 衣服中線

            if (robe)
            {
                c.Quad(46, 100 + bob, 86, 100 + bob, 98, 182, 34, 182, top);
                c.Rect(34, 174, 64, 8, 3, L.trim);
                c.Line(66, 104 + bob, 70, 176, 2, Dk(top, 0.72f));
            }
            else
            {
                c.Rect(46, 110 + bob, 40, 16, 5, Dk(L.pants, 0.95f));   // 腰臀
            }
            c.Rect(45, 104 + bob, 42, 7, 2, Dk(L.trim, 0.55f), false);   // 腰帶
            if (!back) c.Rect(60, 104 + bob, 9, 7, 1, L.trim, false);    // 皮帶扣

            if (L.apron.HasValue && !back) c.Rect(54, 80 + bob, 28, 70, 6, L.apron.Value);
            if (L.armor.HasValue)
            {
                Color a = L.armor.Value;
                if (!back) { c.Rect(50, 70 + bob, 32, 28, 7, a); c.Line(56, 80 + bob, 74, 80 + bob, 2, Lt(a, 0.4f)); }
                c.Ellipse(45, 71 + bob, 12, 9, a);
                c.Ellipse(87, 71 + bob, 12, 9, a);
            }
            if (back && L.cape.HasValue) c.Quad(42, 66 + bob, 90, 66 + bob, 100, 172, 32, 172, L.cape.Value);

            // 頭
            c.Ellipse(hx, 40 + bob, 21, 23, L.skin);
            if (back)
            {
                c.Ellipse(hx, 36 + bob, 24, 25, L.hair);
                for (int i = 0; i < 5; i++) // 後腦的髮尾
                {
                    float x = hx - 20 + i * 10f;
                    c.Tri(V(x - 6, 48 + bob), V(x + 6, 48 + bob), V(x + (i - 2) * 2f, 66 + bob + (i % 2) * 4), L.hair);
                }
                if (L.hairStyle == 1) c.Rect(hx - 20, 44 + bob, 40, 56, 12, L.hair);
                if (L.hairStyle == 2) { c.Ellipse(hx, 58 + bob, 7, 10, L.hair); c.Ellipse(hx, 74 + bob, 6, 12, L.hair); }
                c.Ellipse(hx - 8, 22 + bob, 9, 4, Lt(L.hair, 0.3f), false);
            }
            else
            {
                c.Ellipse(50, 44 + bob, 4, 6, skinD);                     // 耳朵
                // 頭頂髮量＋往外翹的髮束
                c.Ellipse(hx - 2, 26 + bob, 25, 16, L.hair);
                c.Tri(V(hx - 18, 20 + bob), V(hx - 4, 13 + bob), V(hx - 30, 12 + bob), L.hair);
                c.Tri(V(hx + 4, 13 + bob), V(hx + 18, 20 + bob), V(hx + 24, 11 + bob), L.hair);
                c.Tri(V(hx - 24, 30 + bob), V(hx - 18, 22 + bob), V(hx - 34, 26 + bob), L.hair);
                // 瀏海（往右下垂）
                for (int i = 0; i < 4; i++)
                {
                    float x = hx - 14 + i * 9f;
                    c.Tri(V(x - 6, 26 + bob), V(x + 7, 26 + bob), V(x + 4, 42 + bob + (i % 2) * 5), L.hair);
                }
                c.Tri(V(hx - 24, 28 + bob), V(hx - 14, 30 + bob), V(hx - 20, 56 + bob), L.hair); // 鬢角
                c.Ellipse(hx - 8, 20 + bob, 9, 3, Lt(L.hair, 0.35f), false);                       // 髮光
                c.Line(hx - 16, 18 + bob, hx - 4, 14 + bob, 2, Lt(L.hair, 0.2f));
            }

            // 帽子
            Color hc = L.hatColor;
            switch (L.hat)
            {
                case HatType.Bandana:
                    c.Rect(hx - 24, 16 + bob, 48, 10, 4, hc);
                    if (back) c.Tri(V(hx - 4, 24 + bob), V(hx + 4, 24 + bob), V(hx + 8, 44 + bob), hc);
                    else c.Tri(V(hx - 22, 18 + bob), V(hx - 36, 30 + bob), V(hx - 30, 14 + bob), hc);
                    break;
                case HatType.WizardHat:
                    c.Tri(V(hx - 18, 18 + bob), V(hx + 18, 18 + bob), V(hx + 14, -2), hc);
                    c.Ellipse(hx, 20 + bob, 34, 7, hc);
                    c.Rect(hx - 16, 11 + bob, 32, 5, 2, L.trim);
                    break;
                case HatType.Hood:
                    if (back) c.Ellipse(hx, 38 + bob, 26, 27, hc);
                    else c.Ellipse(hx - 2, 20 + bob, 25, 11, hc);
                    break;
                case HatType.Cap:
                    c.Ellipse(hx - 2, 18 + bob, 24, 12, hc);
                    if (!back) c.Rect(hx - 28, 22 + bob, 58, 6, 3, Dk(hc, 0.8f));
                    break;
                case HatType.Headband:
                    c.Rect(hx - 20, 16 + bob, 40, 6, 3, hc);
                    c.Ellipse(hx - 14, 13 + bob, 6, 4, hc);
                    c.Ellipse(hx + 12, 13 + bob, 6, 4, hc);
                    break;
                case HatType.PriestCap:
                    c.Ellipse(hx, 15 + bob, 20, 9, hc);
                    c.Rect(hx - 3, 2 + bob, 6, 13, 1, L.trim, false);
                    c.Rect(hx - 7, 6 + bob, 14, 4, 1, L.trim, false);
                    break;
            }

            // 臉（正面）
            if (!back)
            {
                c.Line(hx + 1, 38 + bob, hx + 8, 37 + bob, 2, Dk(L.hair, 0.6f));     // 眉毛
                c.Line(hx + 13, 37 + bob, hx + 18, 38 + bob, 2, Dk(L.hair, 0.6f));
                c.Ellipse(hx + 5, 45 + bob, 3.2f, 4.8f, L.eyes, false);              // 眼睛
                c.Ellipse(hx + 16, 45 + bob, 2.8f, 4.5f, L.eyes, false);
                c.Ellipse(hx + 6, 43 + bob, 1.4f, 1.6f, Color.white, false);
                c.Ellipse(hx + 17, 43 + bob, 1.3f, 1.5f, Color.white, false);
                c.Ellipse(hx + 2, 53 + bob, 3, 1.6f, new Color(1f, 0.55f, 0.55f, 0.5f), false);
                c.Line(hx + 9, 56 + bob, hx + 13, 56 + bob, 1.6f, C(0.62f, 0.3f, 0.28f)); // 嘴

                // 前手臂
                c.Rect(80 + arm, 70 + bob, 13, 34, 6, top);
                if (L.armor.HasValue) c.Ellipse(87, 71 + bob, 12, 9, L.armor.Value);
                c.Rect(80 + arm, 98 + bob, 13, 5, 2, L.trim, false);                  // 袖口
                c.Ellipse(86 + arm, 108 + bob, 5.5f, 6, L.skin);
            }

            c.Outline(Ink);
            return c.ToSprite(HumanHeight, 3f);
        }

        /// <summary>角色總覽圖：7 套職業，上排正面、下排背面（放大 scale 倍）</summary>
        public static Texture2D CharacterSheet(int scale = 3)
        {
            int cw = 64 * scale, ch = 96 * scale, cols = OutfitIds.Length;
            var sheet = new Texture2D(cw * cols, ch * 2, TextureFormat.RGBA32, false);
            var bg = new Color[sheet.width * sheet.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color(0.86f, 0.88f, 0.80f, 1f);
            sheet.SetPixels(bg);
            for (int i = 0; i < cols; i++)
                for (int row = 0; row < 2; row++)
                {
                    PaintHuman(Outfit(OutfitIds[i]), row == 1, 0);
                    var t = SpriteCanvas.LastPainted.ToTexture(scale);
                    var px = t.GetPixels();
                    int ox = i * cw, oy = (1 - row) * ch;
                    for (int y = 0; y < ch; y++)
                        for (int x = 0; x < cw; x++)
                        {
                            Color c = px[y * cw + x];
                            if (c.a < 0.01f) continue;
                            Color d = sheet.GetPixel(ox + x, oy + y);
                            sheet.SetPixel(ox + x, oy + y, Color.Lerp(d, new Color(c.r, c.g, c.b, 1f), c.a));
                        }
                    Object.DestroyImmediate(t);
                }
            sheet.Apply();
            return sheet;
        }

        /// <summary>
        /// 範本素材：把程式繪製的角色輸出成「素材規格」格式的 sprite sheet（8 列方向 × N 格），
        /// 讓人看得懂格式，也能用來測試讀取流程。frames 是要放哪幾格（0 = 站立、1 = 跨步）。
        /// </summary>
        public static Texture2D DirectionalSheet(HumanLook L, int[] frames)
        {
            const int fw = 64, fh = 96;
            string[] rows = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
            var sheet = new Texture2D(fw * frames.Length, fh * rows.Length, TextureFormat.RGBA32, false);
            var clear = new Color[sheet.width * sheet.height];
            sheet.SetPixels(clear);
            for (int r = 0; r < rows.Length; r++)
            {
                string d = rows[r];
                bool back = d.Contains("N");
                bool flip = d == "W" || d == "SW" || d == "NW";
                for (int c = 0; c < frames.Length; c++)
                {
                    PaintHuman(L, back, frames[c]);
                    var t = SpriteCanvas.LastPainted.ToTexture(1);
                    var px = t.GetPixels();
                    int ox = c * fw, oy = (rows.Length - 1 - r) * fh;
                    for (int y = 0; y < fh; y++)
                        for (int x = 0; x < fw; x++)
                            sheet.SetPixel(ox + x, oy + y, px[y * fw + (flip ? fw - 1 - x : x)]);
                    Object.DestroyImmediate(t);
                }
            }
            sheet.Apply();
            return sheet;
        }

        /// <summary>手的位置（相對腳底，世界座標）</summary>
        public static Vector3 HandPos { get { float k = HumanHeight / 192f; return new Vector3((86f - 64f) * k, (186f - 108f) * k, 0f); } }

        // ───────────────────────── 武器 ─────────────────────────

        public static float WeaponAngle(WeaponType t)
        {
            switch (t)
            {
                case WeaponType.Bow: return 0f;
                case WeaponType.Staff: return -12f;
                default: return -35f;
            }
        }

        public static Sprite Weapon(WeaponType t)
        {
            string key = "w_" + t;
            if (cache.TryGetValue(key, out var s)) return s[0];
            var c = new SpriteCanvas(16, 48) { S = 0.5f, Pixel = true };
            Color steel = C(0.88f, 0.90f, 0.94f), wood = C(0.55f, 0.38f, 0.22f), gold = C(0.95f, 0.78f, 0.3f);
            float h = 0.9f, pivot = 6f;
            switch (t)
            {
                case WeaponType.Dagger:
                    c.Rect(12, 40, 8, 34, 4, steel); c.Rect(6, 72, 20, 6, 2, gold); c.Rect(12, 78, 8, 14, 2, wood);
                    h = 0.85f; pivot = 4f; break;
                case WeaponType.Sword:
                    c.Rect(12, 4, 8, 70, 4, steel); c.Rect(15, 8, 2, 62, 1, Color.white, false);
                    c.Rect(4, 72, 24, 7, 3, gold); c.Rect(12, 79, 8, 14, 2, wood); c.Ellipse(16, 94, 4, 4, gold);
                    h = 1.25f; pivot = 4f; break;
                case WeaponType.Staff:
                    c.Rect(13, 14, 6, 80, 3, wood); c.Ellipse(16, 12, 9, 9, C(0.45f, 0.7f, 1f)); c.Ellipse(14, 9, 3, 3, Color.white, false);
                    c.Rect(10, 20, 12, 5, 2, gold);
                    h = 1.6f; pivot = 14f; break;
                case WeaponType.Bow:
                    for (int i = 0; i < 8; i++)
                    {
                        float a0 = Mathf.Lerp(-1.25f, 1.25f, i / 8f), a1 = Mathf.Lerp(-1.25f, 1.25f, (i + 1) / 8f);
                        c.Line(8 + Mathf.Cos(a0) * 20f, 48 + Mathf.Sin(a0) * 44f, 8 + Mathf.Cos(a1) * 20f, 48 + Mathf.Sin(a1) * 44f, 5, wood);
                    }
                    c.Line(14, 6, 14, 90, 1.5f, C(0.95f, 0.95f, 0.9f));
                    h = 1.4f; pivot = 24f; break;
                case WeaponType.Mace:
                    c.Rect(13, 26, 6, 66, 3, wood); c.Ellipse(16, 18, 12, 12, steel);
                    c.Tri(V(16, 2), V(12, 8), V(20, 8), steel); c.Tri(V(2, 18), V(6, 14), V(6, 22), steel); c.Tri(V(30, 18), V(26, 14), V(26, 22), steel);
                    h = 1.1f; pivot = 4f; break;
                case WeaponType.Axe:
                    c.Rect(13, 10, 6, 84, 3, wood); c.Ellipse(24, 22, 9, 15, steel); c.Ellipse(10, 22, 5, 9, steel);
                    h = 1.2f; pivot = 4f; break;
                default:
                    return null;
            }
            c.Outline(Ink);
            var sp = c.ToSprite(h, pivot);
            cache[key] = new[] { sp };
            return sp;
        }

        // ───────────────────────── 遊戲圖示 ─────────────────────────

        /// <summary>「星之旅詩」圖示：戴旅行帽、拄手杖、背包袱的粉紅果凍小魔物（原創設計）</summary>
        public static Texture2D GameIcon(int scale = 4)
        {
            var c = new SpriteCanvas(64, 64) { S = 0.5f, Pixel = true };
            Color gold = C(0.98f, 0.80f, 0.32f), sky = C(0.36f, 0.66f, 0.78f), deep = C(0.22f, 0.45f, 0.58f);
            Color pink = C(1f, 0.56f, 0.70f), hat = C(0.55f, 0.36f, 0.22f), wood = C(0.50f, 0.34f, 0.20f);

            // 圓形徽章底
            c.Ellipse(64, 64, 62, 62, gold);
            c.Ellipse(64, 64, 55, 55, deep, false);
            c.Ellipse(64, 58, 52, 48, sky, false);                    // 天空（下緣較深）
            c.Ellipse(64, 101, 40, 14, C(0.42f, 0.62f, 0.30f), false); // 草丘
            c.Ellipse(36, 34, 10, 5, new Color(1f, 1f, 1f, 0.9f), false); // 雲
            c.Ellipse(46, 31, 8, 5, new Color(1f, 1f, 1f, 0.9f), false);

            // 背後的包袱
            c.Ellipse(32, 76, 13, 14, C(0.85f, 0.70f, 0.45f));
            c.Line(26, 66, 40, 88, 3, C(0.55f, 0.40f, 0.25f));

            // 手杖
            c.Line(100, 42, 94, 112, 6, wood);
            c.Ellipse(101, 40, 6, 6, wood);

            // 果凍身體
            c.Ellipse(62, 84, 34, 28, pink);
            c.Ellipse(48, 72, 7, 4, new Color(1f, 1f, 1f, 0.85f), false);
            Eye(c, 66, 84, 4.5f, 7f, Ink);
            Eye(c, 82, 84, 4f, 6.5f, Ink);
            c.Ellipse(74, 98, 6, 3.5f, C(0.78f, 0.22f, 0.32f), false);
            c.Ellipse(56, 94, 5, 3, new Color(1f, 0.4f, 0.5f, 0.6f), false);
            c.Ellipse(92, 94, 4, 3, new Color(1f, 0.4f, 0.5f, 0.6f), false);
            c.Ellipse(94, 88, 6, 6, pink); // 握杖的小手

            // 旅行帽
            c.Rect(44, 30, 38, 26, 9, hat);
            c.Rect(44, 46, 38, 6, 2, C(0.80f, 0.25f, 0.22f), false);
            c.Ellipse(62, 58, 42, 9, Dk(hat, 0.9f));
            c.Tri(V(78, 34), V(92, 20), V(84, 40), gold); // 羽毛

            c.Outline(Ink);
            return c.ToTexture(scale);
        }

        // ───────────────────────── 怪物（像素風） ─────────────────────────

        public static Sprite Monster(MonsterData d)
        {
            string key = "m_" + d.id;
            if (cache.TryGetValue(key, out var s)) return s[0];
            var c = new SpriteCanvas(64, 64) { S = 0.5f, Pixel = true };
            Color col = d.color;
            switch (d.model)
            {
                case MonsterModel.Puru: Blob(c, col, false); break;
                case MonsterModel.Angel: Blob(c, col, true); break;
                case MonsterModel.Rabbit: Rabbit(c, col); break;
                case MonsterModel.Larva: Larva(c, col); break;
                case MonsterModel.Bug: Bug(c, col); break;
                case MonsterModel.Insect: Insect(c, col); break;
                case MonsterModel.Pig: Pig(c, col); break;
                case MonsterModel.Wolf: Wolf(c, col); break;
            }
            c.Outline(Ink);
            float h = d.scale * (d.model == MonsterModel.Wolf ? 1.8f : 1.65f);
            var sp = c.ToSprite(h, 3f);
            cache[key] = new[] { sp };
            return sp;
        }

        static void Eye(SpriteCanvas c, float x, float y, float rx, float ry, Color col)
        {
            c.Ellipse(x, y, rx, ry, col, false);
            c.Ellipse(x + rx * 0.3f, y - ry * 0.35f, Mathf.Max(2f, rx * 0.45f), Mathf.Max(2f, ry * 0.3f), Color.white, false);
        }

        static void Blob(SpriteCanvas c, Color col, bool angel)
        {
            if (angel)
            {
                Color w = C(1f, 1f, 0.97f);
                c.Ellipse(20, 60, 20, 13, w); c.Ellipse(18, 47, 14, 9, w);
                c.Ellipse(108, 60, 20, 13, w); c.Ellipse(110, 47, 14, 9, w);
            }
            c.Ellipse(64, 82, 46, 38, col);
            c.Ellipse(42, 64, 10, 6.5f, new Color(1f, 1f, 1f, 0.85f), false);
            Eye(c, 72, 82, 5f, 8f, Ink);
            Eye(c, 92, 82, 4.5f, 7.5f, Ink);
            c.Ellipse(82, 98, 7, 4, C(0.78f, 0.22f, 0.32f), false);
            c.Ellipse(62, 94, 6, 3, new Color(1f, 0.45f, 0.55f, 0.55f), false);
            c.Ellipse(102, 94, 5, 3, new Color(1f, 0.45f, 0.55f, 0.55f), false);
            if (angel)
            {
                c.Ellipse(64, 22, 24, 8, C(1f, 0.85f, 0.25f));
                c.Erase(64, 22, 15, 4f);
            }
        }

        static void Rabbit(SpriteCanvas c, Color col)
        {
            Color pink = C(1f, 0.68f, 0.72f);
            c.Ellipse(24, 96, 10, 10, col);
            c.Ellipse(52, 34, 10, 27, Dk(col, 0.92f));
            c.Ellipse(52, 37, 5, 18, pink, false);
            c.Ellipse(74, 30, 10, 27, col);
            c.Ellipse(74, 33, 5, 18, pink, false);
            c.Ellipse(62, 86, 40, 34, col);
            c.Ellipse(44, 118, 12, 6, col);
            c.Ellipse(82, 118, 12, 6, col);
            Eye(c, 72, 80, 5f, 7f, C(0.85f, 0.1f, 0.15f));
            Eye(c, 90, 80, 4.5f, 6.5f, C(0.85f, 0.1f, 0.15f));
            c.Ellipse(97, 91, 3.5f, 2.5f, pink, false);
        }

        static void Larva(SpriteCanvas c, Color col)
        {
            Color d = Dk(col, 0.8f);
            for (int i = 0; i < 4; i++) c.Ellipse(30 + i * 22, 118, 5, 4, Dk(col, 0.5f));
            c.Ellipse(30, 100, 18, 17, d);
            c.Ellipse(52, 95, 20, 20, col);
            c.Ellipse(76, 89, 21, 22, d);
            c.Line(96, 58, 90, 40, 3, Dk(col, 0.45f)); c.Ellipse(90, 39, 4, 4, Dk(col, 0.45f), false);
            c.Line(106, 58, 112, 40, 3, Dk(col, 0.45f)); c.Ellipse(112, 39, 4, 4, Dk(col, 0.45f), false);
            c.Ellipse(98, 78, 22, 21, col);
            Eye(c, 100, 76, 4.5f, 6.5f, Ink);
            Eye(c, 114, 76, 4f, 6f, Ink);
        }

        static void Bug(SpriteCanvas c, Color col)
        {
            Color wing = new Color(0.86f, 0.93f, 1f, 0.85f);
            c.Ellipse(46, 40, 24, 13, wing, false);
            c.Ellipse(74, 33, 22, 12, wing, false);
            c.Line(54, 92, 48, 108, 3, Ink);
            c.Line(70, 94, 72, 110, 3, Ink);
            c.Ellipse(62, 70, 32, 28, col);
            c.Ellipse(40, 70, 7, 20, C(1f, 0.85f, 0.15f));
            c.Ellipse(56, 70, 8, 25, C(1f, 0.85f, 0.15f));
            c.Ellipse(86, 62, 11, 12, C(0.92f, 0.18f, 0.12f));
            c.Ellipse(89, 57, 4, 3.5f, Color.white, false);
        }

        static void Insect(SpriteCanvas c, Color col)
        {
            Color d = Dk(col, 0.7f);
            c.Line(52, 90, 34, 104, 6, d); c.Line(34, 104, 44, 121, 5, d);
            c.Ellipse(50, 76, 10, 25, Dk(col, 0.8f));
            c.Ellipse(62, 80, 20, 28, col);
            c.Ellipse(68, 86, 10, 18, Lt(col, 0.35f), false);
            c.Line(66, 98, 70, 121, 5, d);
            c.Line(74, 72, 94, 82, 5, d);
            c.Line(70, 28, 60, 8, 3, d); c.Line(78, 28, 90, 8, 3, d);
            c.Ellipse(72, 44, 20, 18, col);
            c.Ellipse(80, 42, 7, 8, C(0.98f, 0.88f, 0.25f), false);
            c.Ellipse(82, 42, 3, 4, Ink, false);
        }

        static void Pig(SpriteCanvas c, Color col)
        {
            Color d = Dk(col, 0.75f), pink = C(0.95f, 0.65f, 0.6f);
            c.Line(18, 80, 10, 72, 4, d);
            c.Rect(32, 100, 11, 18, 3, d);
            c.Rect(74, 102, 11, 16, 3, d);
            c.Ellipse(58, 86, 42, 26, col);
            c.Ellipse(38, 80, 5, 17, Lt(col, 0.4f), false);
            c.Ellipse(54, 77, 5, 20, Lt(col, 0.4f), false);
            c.Ellipse(70, 79, 5, 18, Lt(col, 0.4f), false);
            c.Rect(48, 102, 11, 16, 3, col);
            c.Rect(88, 100, 11, 18, 3, col);
            c.Tri(V(80, 58), V(92, 54), V(83, 40), d);
            c.Ellipse(94, 74, 24, 22, col);
            c.Tri(V(97, 55), V(108, 58), V(106, 42), d);
            c.Ellipse(114, 81, 11, 9, pink);
            c.Ellipse(111, 81, 2, 3, Ink, false);
            c.Ellipse(118, 81, 2, 3, Ink, false);
            Eye(c, 99, 68, 4f, 6f, Ink);
        }

        static void Wolf(SpriteCanvas c, Color col)
        {
            Color d = Dk(col, 0.72f), light = Lt(col, 0.45f);
            c.Ellipse(18, 66, 18, 9, d);
            c.Rect(30, 90, 10, 29, 3, d);
            c.Rect(78, 90, 10, 29, 3, d);
            c.Ellipse(56, 80, 40, 22, col);
            c.Ellipse(50, 72, 26, 8, Lt(col, 0.2f), false);
            c.Rect(42, 92, 10, 27, 3, col);
            c.Rect(90, 90, 10, 29, 3, col);
            c.Ellipse(88, 84, 12, 12, light, false);
            c.Tri(V(85, 48), V(96, 45), V(88, 26), d);
            c.Ellipse(98, 60, 20, 18, col);
            c.Tri(V(100, 45), V(111, 48), V(107, 26), col);
            c.Ellipse(114, 68, 13, 8, col);
            c.Ellipse(124, 65, 3.5f, 3, Ink, false);
            c.Ellipse(104, 56, 4.5f, 3.5f, C(1f, 0.82f, 0.1f), false);
            c.Ellipse(105, 56, 2f, 3f, Ink, false);
        }
    }

    /// <summary>永遠面向鏡頭；依角色面向左右翻轉，並判斷是不是背對鏡頭。</summary>
    public class Billboard : MonoBehaviour
    {
        public Transform facingSource;
        public Transform flipRoot;
        public float roll;
        public bool FacingAway { get; private set; }

        // 遮擋改用「直立」的深度（SpriteUpright.shader），靠近牆時頭才不會插進牆裡
        static Shader upright;
        static readonly int FootId = Shader.PropertyToID("_Foot");
        SpriteRenderer[] sprites;
        readonly System.Collections.Generic.List<Material> made = new System.Collections.Generic.List<Material>();

        void Start()
        {
            if (upright == null) upright = Resources.Load<Shader>("SpriteUpright");
            if (upright == null || !upright.isSupported) return;   // 沒有就維持一般畫法
            sprites = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in sprites)
            {
                var m = new Material(upright);
                made.Add(m);
                sr.sharedMaterial = m;
            }
        }

        void OnDestroy()
        {
            foreach (var m in made) if (m != null) Destroy(m);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, roll);
            if (sprites != null)
            {
                Vector3 foot = transform.parent != null ? transform.parent.position : transform.position;
                // 用 sharedMaterial：怪物受傷變色時材質會被換成副本，這樣副本也更新得到
                foreach (var sr in sprites) if (sr != null && sr.sharedMaterial != null) sr.sharedMaterial.SetVector(FootId, foot);
            }
            if (facingSource == null) return;
            Vector3 f = facingSource.forward;
            Vector3 cf = cam.transform.forward; cf.y = 0f; cf.Normalize();
            FacingAway = Vector3.Dot(f, cf) > 0.3f;
            if (flipRoot != null)
            {
                float d = Vector3.Dot(f, cam.transform.right);
                if (Mathf.Abs(d) > 0.15f)
                {
                    var s = flipRoot.localScale;
                    s.x = d < 0f ? -1f : 1f;
                    flipRoot.localScale = s;
                }
            }
        }

        /// <summary>建立「Visual（面向鏡頭）→ Flip（左右翻轉）→ Body（SpriteRenderer）」結構</summary>
        public static SpriteRenderer Create(Transform owner, Sprite sprite, out Transform visual, out Transform flip)
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(owner, false);
            flip = new GameObject("Flip").transform;
            flip.SetParent(visual, false);
            var body = new GameObject("Body");
            body.transform.SetParent(flip, false);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var bb = visual.gameObject.AddComponent<Billboard>();
            bb.facingSource = owner;
            bb.flipRoot = flip;
            return sr;
        }
    }

    /// <summary>腳下的圓形影子（永遠貼地）</summary>
    public class BlobShadow : MonoBehaviour
    {
        static Sprite sprite;

        public static void Attach(Transform owner, float diameter)
        {
            if (sprite == null)
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                        px[y * s + x] = new Color(0f, 0f, 0f, Mathf.Clamp01((1f - d) * 2.2f));
                    }
                tex.SetPixels(px);
                tex.Apply(false, true);
                sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            }
            var go = new GameObject("Shadow");
            go.transform.SetParent(owner, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0f, 0f, 0f, 0.4f);
            sr.sortingOrder = -10;
            go.transform.localScale = new Vector3(diameter, diameter * 0.7f, 1f);
            go.AddComponent<BlobShadow>();
        }

        void LateUpdate()
        {
            var p = transform.parent.position;
            transform.position = new Vector3(p.x, 0.04f, p.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
