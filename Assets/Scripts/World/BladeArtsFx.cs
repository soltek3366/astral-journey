using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>劍光的一組顏色：最外緣、中間、最裡面</summary>
    public struct BladeTone
    {
        public Color rim, body, deep;
        public BladeTone(Color rim, Color body, Color deep) { this.rim = rim; this.body = body; this.deep = deep; }

        /// <summary>從一個顏色配出一組：亮部偏白、暗部偏深</summary>
        public static BladeTone From(Color c)
        {
            c.a = 1f;
            Color deep = Color.Lerp(c, Color.black, 0.55f); deep.a = 1f;
            return new BladeTone(Color.Lerp(c, Color.white, 0.78f), c, deep);
        }

        public static readonly BladeTone Moon = new BladeTone(new Color(0.88f, 0.97f, 1f), new Color(0.16f, 0.64f, 1f), new Color(0.08f, 0.24f, 0.62f));     // 分身劍：藍月
        public static readonly BladeTone Azure = new BladeTone(new Color(0.90f, 1f, 1f), new Color(0.10f, 0.86f, 0.94f), new Color(0.05f, 0.36f, 0.52f));    // 普通揮砍、超究第一段：青
        public static readonly BladeTone Violet = new BladeTone(new Color(1f, 0.92f, 1f), new Color(0.72f, 0.36f, 1f), new Color(0.32f, 0.05f, 0.58f));      // 超究第二段：紫
        public static readonly BladeTone Gold = new BladeTone(new Color(1f, 0.98f, 0.80f), new Color(1f, 0.70f, 0.14f), new Color(0.72f, 0.24f, 0.04f));     // 超究第三段、最後一劍：金
    }

    /// <summary>
    /// 分身劍、超究武神斬的劍光（第 15 批）。用一般的半透明疊色，不用「疊加發光」：
    /// 好幾道劍光疊在一起也不會變成一團白，每一刀的形狀、顏色、方向都看得清楚。
    /// </summary>
    static class BladeArt
    {
        /// <summary>鏡頭的右邊、畫面的上方（都貼在地面上）</summary>
        public static Vector3 Right { get { Vector3 r = DragonSealArt.CamRot * Vector3.right; r.y = 0f; return r.sqrMagnitude > 0.001f ? r.normalized : Vector3.right; } }
        public static Vector3 Fwd { get { return Vector3.Cross(Right, Vector3.up); } }

        /// <summary>從斜上方看，前後方向會變扁多少</summary>
        static float Squash { get { return Mathf.Max(0.45f, Mathf.Abs((DragonSealArt.CamRot * Vector3.forward).y)); } }

        /// <summary>畫面上的角度（0 = 往右、90 = 往上）→ 地面上的方向</summary>
        public static Vector3 Ground(float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return (Right * Mathf.Cos(a) + Fwd * (Mathf.Sin(a) / Squash)).normalized;
        }

        /// <summary>地面上的方向 → 畫面上的角度</summary>
        public static float Screen(Vector3 d)
        {
            return Mathf.Atan2(Vector3.Dot(d, Fwd) * Squash, Vector3.Dot(d, Right)) * Mathf.Rad2Deg;
        }

        public static Material Mat(int order, bool top) { return DragonSealArt.Mat(Texture2D.whiteTexture, order, top); }

        /// <summary>一條帶子的三角形：cols 段、每段 rows 個點</summary>
        public static int[] Strip(int cols, int rows)
        {
            var tri = new int[cols * (rows - 1) * 6];
            int n = 0;
            for (int i = 0; i < cols; i++)
                for (int r = 0; r < rows - 1; r++)
                {
                    int a = i * rows + r;
                    tri[n++] = a; tri[n++] = a + rows; tri[n++] = a + 1;
                    tri[n++] = a + 1; tri[n++] = a + rows; tri[n++] = a + rows + 1;
                }
            return tri;
        }

        public static Mesh Make(string name, Vector3[] v, int cols, int rows)
        {
            var uv = new Vector2[v.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);   // 白色圖的正中間
            var m = new Mesh { name = name, vertices = v, uv = uv, triangles = Strip(cols, rows), colors = new Color[v.Length] };
            m.RecalculateBounds();
            return m;
        }

        public static Color Fade(Color c, float a) { c.a *= a; return c; }
    }

    /// <summary>
    /// 一刀的斬痕：面向鏡頭的手繪刀光（第 26 批）。從起點往終點一口氣劃過去（看得出往哪邊砍），再從起點開始一絲一絲碎掉
    /// </summary>
    public class FxBladeArc : FxInk
    {
        const int N = 33;
        float sweep, life;

        /// <summary>
        /// deg = 在畫面上往哪個方向砍；length = 多長；width = 整張圖多寬（火舌、碎片也算在內）；
        /// bow = 弧往外凸多少（負的 = 凸向另一邊）；life = 總共幾秒；delay = 晚幾秒才出現
        /// </summary>
        public static FxBladeArc Spawn(Vector3 at, float deg, float length, float width, float bow, BladeTone tone, float life, float delay = 0f, InkKind kind = InkKind.Burst)
        {
            var o = new GameObject("FxBladeArc").AddComponent<FxBladeArc>();
            o.transform.position = at;
            o.tone = tone; o.life = life; o.t = -delay;
            o.sweep = Mathf.Min(0.08f, life * 0.35f);
            float a = deg * Mathf.Deg2Rad, side = bow < 0f ? -1f : 1f;
            Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), over = new Vector2(-along.y, along.x) * side;
            var outer = new Vector3[N];
            var inner = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f) * 2f - 1f;
                Vector2 p = along * (u * length * 0.5f) + over * ((1f - u * u) * Mathf.Abs(bow));
                Vector2 q = (over + along * (4f * u * Mathf.Abs(bow) / length)).normalized;   // 跟弧線垂直的方向
                outer[i] = p + q * width * 0.5f;
                inner[i] = p - q * width * 0.5f;
            }
            o.AddLayer(Ink.Strip("FxBladeArc", outer, inner), kind, 6, true, 1f, 0.85f);
            o.LateUpdate();
            return o;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (t >= life) { Destroy(gameObject); return; }
            transform.rotation = DragonSealArt.CamRot;
            float gone = Mathf.Clamp01((t - sweep) / (life - sweep));
            transform.localScale = Vector3.one * (1f + 0.12f * gone);
            Paint(t <= 0f ? -1f : t / sweep * 1.2f, gone);
        }
    }

    /// <summary>
    /// 地上的劍陣：每砍一刀就多一道劍痕，最後拼成一個完整的圖案（分身劍 = 五芒星，超究 = 十字＋斜十字＋劍輪），
    /// 收尾的一擊打到時整個亮起來、往外散掉。畫在地上，不會蓋住人和怪物
    /// </summary>
    public class FxBladeSeal : FxExBase
    {
        const int Rows = 5;
        static readonly float[] Across = { -1f, -0.45f, 0f, 0.45f, 1f };

        class Mark { public Mesh mesh; public Color[] cols; public BladeTone tone; public float born, grow; public int n; }

        readonly List<Mark> marks = new List<Mark>();
        float t, breakT = -1f;
        Vector3 goal;

        public static FxBladeSeal Spawn(Vector3 at)
        {
            var o = new GameObject("FxBladeSeal").AddComponent<FxBladeSeal>();
            o.transform.position = o.goal = new Vector3(at.x, 0.08f, at.z);
            return o;
        }

        /// <summary>敵人移動了：整個圖案慢慢跟過去</summary>
        public Vector3 Center { get { return goal; } }

        public void Follow(Vector3 at) { goal = new Vector3(at.x, 0.08f, at.z); }

        /// <summary>中間粗、兩頭尖（Max：sin(π) 會算出很小的負數，開根號就壞了）</summary>
        static float Taper(float k) { return Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI)), 0.6f); }

        /// <summary>一道筆直的劍痕（世界座標）：中間粗、兩頭尖</summary>
        public void Line(Vector3 a, Vector3 b, float width, BladeTone tone, float grow = 0.10f)
        {
            Add(i => Vector3.Lerp(a, b, i), Taper, 16, width, tone, grow);
        }

        /// <summary>繞著中心的一段弧（度，世界座標的方向）；span = 360 就是一整圈</summary>
        public void Arc(float radius, float from, float span, float width, BladeTone tone, float grow = 0.10f)
        {
            Vector3 c = goal;
            bool ring = Mathf.Abs(span) >= 359f;
            Add(k => { float a = (from + span * k) * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius; },
                k => ring ? 1f : Taper(k), ring ? 72 : 18, width, tone, grow);
        }

        void Add(System.Func<float, Vector3> path, System.Func<float, float> thick, int n, float width, BladeTone tone, float grow)
        {
            var v = new Vector3[(n + 1) * Rows];
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                Vector3 p = path(k) - goal, d = path(k + 0.01f) - path(k - 0.01f);
                p.y = 0f; d.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, d.normalized) * width * 0.5f * thick(k);
                for (int r = 0; r < Rows; r++) v[i * Rows + r] = p + side * Across[r];
            }
            var m = new Mark { tone = tone, born = t, grow = Mathf.Max(0.02f, grow), n = n, cols = new Color[v.Length], mesh = BladeArt.Make("FxBladeSeal", v, n, Rows) };
            var go = new GameObject("Mark");
            go.transform.SetParent(transform, false);
            DragonSealArt.Show(go, m.mesh, BladeArt.Mat(5, false));
            marks.Add(m);
            Paint(m);
        }

        /// <summary>收尾的一擊打到了：整個圖案亮起來，往外散掉</summary>
        public void Break() { if (breakT < 0f) breakT = 0f; }

        void Paint(Mark m)
        {
            float head = (t - m.born) / m.grow, flash = Mathf.Exp(-(t - m.born) * 9f), fade = 1f;
            if (breakT >= 0f) { flash = Mathf.Max(flash, Mathf.Exp(-breakT * 5f)); fade = 1f - Mathf.Clamp01((breakT - 0.25f) / 0.4f); }
            Color core = m.tone.rim, mid = Color.Lerp(m.tone.body, m.tone.rim, 0.15f + flash * 0.55f);
            for (int i = 0; i <= m.n; i++)
            {
                float on = Mathf.Clamp01((head * 1.15f - i / (float)m.n) / 0.15f) * fade;
                int k = i * Rows;
                m.cols[k] = m.cols[k + 4] = BladeArt.Fade(m.tone.deep, 0f);
                m.cols[k + 1] = m.cols[k + 3] = BladeArt.Fade(mid, on * 0.9f);
                m.cols[k + 2] = BladeArt.Fade(core, on);
            }
            m.mesh.colors = m.cols;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (breakT >= 0f) { breakT += Time.deltaTime; transform.localScale = Vector3.one * (1f + 0.22f * Mathf.Clamp01(breakT / 0.65f)); }
            if (breakT > 0.65f || t > 5f) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-14f * Time.deltaTime));
            foreach (var m in marks) Paint(m);
        }

        protected override void OnDestroy() { base.OnDestroy(); foreach (var m in marks) if (m.mesh != null) Destroy(m.mesh); }
    }

}
