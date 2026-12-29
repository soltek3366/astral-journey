using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 城鎮裡的造型零件（第 21 批）：記憶之碑和關卡之門共用的星星、拱形石板、金線、小花，
    /// 還有關卡之門整個的樣子（GateLook）。形狀都用 DropLook 的車削、尖角、平板拼出來，不再直接用方塊。
    /// </summary>
    public static class TownLook
    {
        static Mesh star;
        static Texture2D swirl;

        /// <summary>立體的五角星：半徑 1，中間鼓起來，面向 -z</summary>
        public static Mesh Star
        {
            get
            {
                if (star != null) return star;
                var v = new List<Vector3>(); var tri = new List<int>();
                for (int i = 0; i < 10; i++)
                {
                    Vector3 a = Tip(i), b = Tip(i + 1);
                    v.Add(new Vector3(0f, 0f, -0.30f)); v.Add(a); v.Add(b);
                    v.Add(new Vector3(0f, 0f, 0.30f)); v.Add(b); v.Add(a);
                }
                for (int i = 0; i < v.Count; i++) tri.Add(i);
                star = new Mesh { name = "town_star", hideFlags = HideFlags.DontSave };
                star.SetVertices(v); star.SetTriangles(tri, 0); star.RecalculateNormals(); star.RecalculateBounds();
                return star;
            }
        }

        static Vector3 Tip(int i)
        {
            float a = i * 36f * Mathf.Deg2Rad, r = i % 2 == 0 ? 1f : 0.46f;
            return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f);
        }

        /// <summary>上面是半圓的石板：半寬 w、底 y0、圓心高 y1、厚 thick，底部比上面寬 foot</summary>
        public static Mesh Arch(string name, float w, float y0, float y1, float thick, float foot = 0f)
        {
            const int N = 17;
            var p = new float[(N + 2) * 2];
            p[0] = -w - foot; p[1] = y0;
            for (int i = 0; i < N; i++) { float a = Mathf.PI * (1f - i / (N - 1f)); p[2 + i * 2] = Mathf.Cos(a) * w; p[3 + i * 2] = y1 + Mathf.Sin(a) * w; }
            p[N * 2 + 2] = w + foot; p[N * 2 + 3] = y0;
            return DropLook.Plate(name, thick, p);
        }

        public static Transform Put(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(rot); go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }
        public static Transform Put(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 rot = default(Vector3)) { return Put(parent, mesh, mat, pos, rot, Vector3.one); }

        /// <summary>會發光的結晶材質；掛在 owner 上，owner 不見時一起清掉</summary>
        public static Material Glowing(Transform owner, Color c)
        {
            var g = new GameObject("Mat");
            g.transform.SetParent(owner, false);
            return g.AddComponent<FxOwnMat>().mat = PowerFx.Mat(3, c, PowerFx.Hot(c));
        }

        /// <summary>兩點之間的細線（星座的連線）</summary>
        public static void Rod(Transform parent, Vector3 a, Vector3 b, float r, Material mat)
        {
            Vector3 d = b - a;
            var t = Put(parent, DropLook.Lathe("town_rod", 6, false, 1f, 0f, 1f, 1f), mat, a, Vector3.zero, new Vector3(r, d.magnitude, r));
            t.localRotation = Quaternion.FromToRotation(Vector3.up, d);
        }

        public static SpriteRenderer Halo(Transform parent, Vector3 at, float size, Color c)
        {
            var h = new GameObject("Halo").AddComponent<SpriteRenderer>();
            h.sprite = AmbientFx.SoftDotSprite;
            h.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            h.color = c;
            h.transform.SetParent(parent, false);
            h.transform.localPosition = at;
            h.transform.localScale = Vector3.one * size;
            h.gameObject.AddComponent<FxFaceCam>();
            return h;
        }

        /// <summary>腳邊的一小叢葉子和星星形狀的小花</summary>
        public static void Tuft(Transform parent, Vector3 pos, Color flower, int seed)
        {
            var g = new GameObject("Tuft").transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            Mesh leaf = DropLook.Horn("town_leaf", 5, 0.30f, 0.045f, 0.004f, 62f);
            Color green = new Color(0.36f, 0.56f, 0.28f), green2 = new Color(0.47f, 0.66f, 0.33f);
            for (int i = 0; i < 9; i++) Put(g, leaf, WorldBuilder.GetMaterial(i % 2 == 0 ? green : green2), Vector3.zero, new Vector3(0f, seed * 31f + i * 40f, -8f - i % 3 * 14f), Vector3.one * (0.8f + i * 37 % 5 * 0.12f));
            for (int i = 0; i < 3; i++)
            {
                float b = seed + i * 2.1f;
                var at = new Vector3(Mathf.Cos(b) * 0.13f, 0.20f + i * 0.05f, Mathf.Sin(b) * 0.13f - 0.04f);
                Put(g, Star, WorldBuilder.GetMaterial(flower), at, new Vector3(50f, i * 50f, 0f), Vector3.one * 0.075f);
            }
        }

        /// <summary>漩渦的圖（傳送門用）：兩條手臂往中間捲，裡面撒著星點</summary>
        public static Texture2D Swirl
        {
            get
            {
                if (swirl != null) return swirl;
                const int N = 192;
                swirl = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "TownSwirl", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = (x + 0.5f) / N * 2f - 1f, w = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + w * w), a = Mathf.Atan2(w, u);
                        float arm = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 2f + Mathf.Log(r + 0.06f) * 5.2f), 2.6f);
                        float wisp = Mathf.PerlinNoise(u * 5f + 7f, w * 5f + 3f);
                        float k = arm * (0.45f + 0.75f * wisp) * Mathf.SmoothStep(0f, 1f, (1f - r) * 3.2f) + Mathf.Exp(-r * r * 26f) * 0.8f;
                        px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(k));
                    }
                var rnd = new System.Random(21);
                for (int i = 0; i < 70; i++)   // 星點
                {
                    float r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.86f, a = (float)rnd.NextDouble() * 6.283f;
                    int x = (int)((Mathf.Cos(a) * r * 0.5f + 0.5f) * N), y = (int)((Mathf.Sin(a) * r * 0.5f + 0.5f) * N);
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) px[(y + dy) * N + x + dx].a = Mathf.Max(px[(y + dy) * N + x + dx].a, dx == 0 && dy == 0 ? 1f : dx == 0 || dy == 0 ? 0.55f : 0.15f);
                }
                swirl.SetPixels(px); swirl.Apply();
                return swirl;
            }
        }
    }

    /// <summary>
    /// 關卡之門的樣子（第 21 批）：兩根往中間彎的紫水晶柱合成尖拱，中間是慢慢轉的星空漩渦，
    /// 頂上飄著一本翻開的故事書（劇本），書上升起一顆星。
    /// </summary>
    public class GateLook : MonoBehaviour
    {
        static readonly Color Violet = new Color(0.62f, 0.34f, 1f), Pink = new Color(1f, 0.52f, 0.92f), Night = new Color(0.20f, 0.12f, 0.42f), GoldCol = new Color(0.98f, 0.78f, 0.34f);

        Transform spinA, spinB, book, wish;
        readonly List<Transform> bits = new List<Transform>();
        float t;

        public static void Build(Transform at) { at.gameObject.AddComponent<GateLook>().Make(); }

        void Make()
        {
            Color stone = new Color(0.55f, 0.52f, 0.68f), deep = new Color(0.32f, 0.28f, 0.46f);
            Material gold = DropLook.Shiny(GoldCol), shaft = DropLook.Shiny(new Color(0.36f, 0.20f, 0.62f)), glow = TownLook.Glowing(transform, Violet), hot = TownLook.Glowing(transform, new Color(1f, 0.84f, 0.45f));

            // 兩層圓台階，邊上鑲金線
            TownLook.Put(transform, DropLook.Lathe("gate_step", 28, false, 0f, 0f, 1.30f, 0f, 1.32f, 0.05f, 1.27f, 0.11f, 0f, 0.11f), WorldBuilder.GetMaterial(deep), Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.80f));
            TownLook.Put(transform, DropLook.Lathe("gate_step2", 28, false, 0f, 0.10f, 1.10f, 0.10f, 1.12f, 0.16f, 1.07f, 0.22f, 0f, 0.22f), WorldBuilder.GetMaterial(stone), Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.76f));
            TownLook.Put(transform, DropLook.Lathe("gate_line", 28, false, 1.115f, 0.10f, 1.150f, 0.115f, 1.115f, 0.14f), gold, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.77f));

            Mesh pillar = DropLook.Horn("gate_pillar", 8, 2.42f, 0.17f, 0.045f, 76f), vine = DropLook.Horn("gate_vine", 6, 2.42f, 0.045f, 0.02f, 76f);
            foreach (float s in new[] { -1f, 1f })   // 左右兩根柱子
            {
                var g = new GameObject("Side").transform;
                g.SetParent(transform, false);
                g.localRotation = Quaternion.Euler(0f, s < 0f ? 0f : 180f, 0f);
                TownLook.Put(g, DropLook.Lathe("gate_base", 8, true, 0f, 0f, 0.30f, 0f, 0.30f, 0.12f, 0.24f, 0.18f, 0.22f, 0.32f, 0.27f, 0.38f, 0f, 0.38f), WorldBuilder.GetMaterial(stone), new Vector3(-0.80f, 0.20f, 0f), new Vector3(0f, 22.5f, 0f));
                TownLook.Put(g, pillar, shaft, new Vector3(-0.80f, 0.50f, 0f), new Vector3(0f, 0f, 18f));
                foreach (float z in new[] { -0.13f, 0.13f }) TownLook.Put(g, vine, glow, new Vector3(-0.80f, 0.50f, z), new Vector3(0f, 0f, 18f));   // 柱子上會發光的紋路
                foreach (float k in new[] { 0.02f, 0.36f, 0.68f })   // 金環
                {
                    Vector3 p; float lean; Along(k, out p, out lean);
                    float r = Mathf.Lerp(0.17f, 0.045f, k) + 0.045f;
                    TownLook.Put(g, DropLook.Lathe("gate_ring", 16, false, 0.8f, -0.05f, 1f, -0.03f, 1f, 0.03f, 0.8f, 0.05f), gold, p, new Vector3(0f, 0f, -lean), new Vector3(r, 1f, r));
                }
                for (int i = 0; i < 4; i++)   // 柱子外側長出來的水晶刺
                {
                    Vector3 p; float lean; Along(0.20f + i * 0.20f, out p, out lean);
                    TownLook.Put(g, PowerFx.GemMesh, glow, p, new Vector3(0f, 0f, 62f - lean), new Vector3(0.34f, 0.40f - i * 0.045f, 0.34f));
                }
                for (int i = 0; i < 4; i++)   // 腳邊的晶石
                    TownLook.Put(g, PowerFx.GemMesh, glow, new Vector3(-1.00f + i % 2 * 0.10f, 0.12f, -0.30f + i * 0.19f), new Vector3(i * 12f - 18f, i * 50f, 24f), new Vector3(0.42f, 0.34f + i * 13 % 4 * 0.09f, 0.42f));
            }

            // 門裡面：深紫色的底、兩層反方向轉的漩渦
            var hole = new GameObject("Portal").transform;
            hole.SetParent(transform, false);
            hole.localPosition = new Vector3(0f, 1.32f, 0f);
            hole.localScale = new Vector3(0.80f, 1.10f, 1f);
            foreach (float k in new[] { 1.5f, 1.2f }) Disc(hole, AmbientFx.SoftDot, false, k, new Color(0.10f, 0.04f, 0.30f, 1f), 0.03f);
            spinA = Disc(hole, TownLook.Swirl, true, 1.0f, new Color(0.50f, 0.28f, 0.95f, 0.85f), 0f);
            spinB = Disc(hole, TownLook.Swirl, true, 0.72f, new Color(0.95f, 0.50f, 0.90f, 0.60f), -0.02f);

            // 拱頂：金色的星和一顆水晶
            TownLook.Put(transform, TownLook.Star, gold, new Vector3(0f, 2.62f, -0.02f), Vector3.zero, new Vector3(0.27f, 0.27f, 0.34f));
            TownLook.Put(transform, TownLook.Star, hot, new Vector3(0f, 2.62f, -0.02f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.62f));

            // 飄在門上面的故事書
            book = new GameObject("Book").transform;
            book.SetParent(transform, false);
            Material page = WorldBuilder.GetMaterial(new Color(1f, 0.96f, 0.84f)), cover = DropLook.Shiny(new Color(0.42f, 0.18f, 0.60f)), ink = WorldBuilder.GetMaterial(new Color(0.62f, 0.52f, 0.66f));
            foreach (float s in new[] { -1f, 1f })
            {
                var half = new GameObject("Half").transform;
                half.SetParent(book, false);
                half.localRotation = Quaternion.Euler(0f, 0f, s * 14f);
                TownLook.Put(half, DropLook.Plate("gate_cover", 0.03f, -0.18f, -0.23f, -0.18f, 0.23f, 0.18f, 0.23f, 0.18f, -0.23f), cover, new Vector3(s * 0.18f, 0f, 0f), new Vector3(90f, 0f, 0f));
                TownLook.Put(half, DropLook.Plate("gate_page", 0.06f, -0.16f, -0.20f, -0.16f, 0.20f, 0.16f, 0.20f, 0.16f, -0.20f), page, new Vector3(s * 0.165f, 0.04f, 0f), new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 4; i++) TownLook.Put(half, DropLook.Plate("gate_ink", 0.006f, -0.11f, -0.012f, -0.11f, 0.012f, 0.11f, 0.012f, 0.11f, -0.012f), ink, new Vector3(s * 0.165f, 0.073f, -0.13f + i * 0.085f), new Vector3(90f, 0f, 0f));   // 一行一行的字
                foreach (float z in new[] { -1f, 1f }) TownLook.Put(half, TownLook.Star, gold, new Vector3(s * 0.33f, 0.005f, z * 0.205f), new Vector3(90f, 0f, 0f), Vector3.one * 0.045f);   // 書角
            }
            wish = TownLook.Put(book, TownLook.Star, hot, new Vector3(0f, 0.28f, 0f), Vector3.zero, Vector3.one * 0.12f);
            TownLook.Halo(book, new Vector3(0f, 0.26f, 0f), 0.95f, new Color(1f, 0.78f, 0.40f, 0.38f));

            for (int i = 0; i < 6; i++)   // 繞著門飄的小水晶和小星星
                bits.Add(TownLook.Put(transform, i % 2 == 0 ? PowerFx.GemMesh : TownLook.Star, i % 2 == 0 ? glow : hot, Vector3.zero, Vector3.zero, i % 2 == 0 ? new Vector3(0.30f, 0.20f, 0.30f) : Vector3.one * 0.075f));
            TownLook.Halo(transform, new Vector3(0f, 1.3f, 0.12f), 3.4f, new Color(0.56f, 0.30f, 1f, 0.16f));
            var lamp = new GameObject("GateGlow").AddComponent<ForestGlow>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0f, 1.4f, -0.9f);
            lamp.range = 5.5f; lamp.day = 0.5f; lamp.night = 1.8f; lamp.color = Violet;
            SkillFx.Sparkle(transform, Pink, 0.8f, 7f, 0.16f).transform.localPosition = new Vector3(0f, 1.4f, 0f);
            Update();
        }

        /// <summary>左邊那根柱子上，從下往上 k（0～1）的位置，和那裡往右歪了幾度</summary>
        static void Along(float k, out Vector3 p, out float lean)
        {
            p = new Vector3(-0.80f, 0.50f, 0f);
            const int N = 24;
            for (int i = 0; i < N; i++) { float a = (-18f + 76f * k * (i + 0.5f) / N) * Mathf.Deg2Rad; p += new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * 2.42f * k / N; }
            lean = -18f + 76f * k;
        }

        /// <summary>一面圓形的光：直徑 2 × size</summary>
        static Transform Disc(Transform parent, Texture2D tex, bool add, float size, Color c, float z)
        {
            var r = new GameObject("Disc").AddComponent<SpriteRenderer>();
            r.sprite = tex == AmbientFx.SoftDot ? AmbientFx.SoftDotSprite : Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            r.sharedMaterial = AmbientFx.Mat(tex, add);
            r.color = c;
            r.transform.SetParent(parent, false);
            r.transform.localPosition = new Vector3(0f, 0f, z);
            r.transform.localScale = Vector3.one * size * 2f;
            return r.transform;
        }

        void Update()
        {
            t += Time.deltaTime;
            spinA.localRotation = Quaternion.Euler(0f, 0f, t * 34f);
            spinB.localRotation = Quaternion.Euler(0f, 0f, t * 58f + 40f);
            book.localPosition = new Vector3(0f, 3.02f + Mathf.Sin(t * 1.6f) * 0.05f, -0.06f);
            book.localRotation = Quaternion.Euler(-24f, Mathf.Sin(t * 0.7f) * 14f, 0f);
            wish.localRotation = Quaternion.Euler(0f, t * 70f, 0f);
            for (int i = 0; i < bits.Count; i++)
            {
                float a = t * 0.55f + i * Mathf.PI / 3f;
                bits[i].localPosition = new Vector3(Mathf.Cos(a) * 1.18f, 1.25f + Mathf.Sin(t * 1.1f + i * 1.9f) * 0.45f, Mathf.Sin(a) * 0.62f);
                bits[i].localRotation = Quaternion.Euler(0f, t * 80f + i * 60f, i % 2 == 0 ? 14f : 0f);
            }
        }
    }
}
