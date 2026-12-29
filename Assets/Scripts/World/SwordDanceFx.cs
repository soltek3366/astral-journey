using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 乾脆的一刀（第 16 批）：每個揮劍動作只取「劍真的揮過去」的那一小段，
    /// 照「擺好蓄勢的姿勢 → 一瞬間揮過去 → 停在揮完的姿勢」播。路線是把動作慢放、一格一格量出來的，刀光照著它畫，跟手上的劍對得起來。
    /// </summary>
    public static class SwordCuts
    {
        class Cut
        {
            public readonly float from, to;     // 動作片段裡的秒數
            public readonly float[] v;          // 9 個點，每點 6 個數字：手的位置 xyz、劍指的方向 xyz（人物自己的座標，前面 = +z）
            public Cut(float from, float to, float[] v) { this.from = from; this.to = to; this.v = v; }
        }

        // slash 右→左橫斬、heavy 左→右反手、slash2 右下→左上斜斬、spin 迴旋一圈、gs_rise 上挑、gs_slam 當頭劈下、gs_sweep 高位橫掃
        static readonly Dictionary<string, Cut> all = new Dictionary<string, Cut>
        {
            { "slash", new Cut(0.470f, 0.665f, new[] {
                1.05f, 1.31f, -0.13f, -0.75f, 0.35f, -0.48f,   1.05f, 1.36f, 0.31f, -0.45f, 0.13f, -0.86f,   0.69f, 1.43f, 0.75f, 0.22f, -0.06f, -0.88f,
                0.27f, 1.51f, 0.91f, 0.70f, -0.18f, -0.52f,   -0.14f, 1.58f, 0.85f, 0.91f, -0.22f, 0.07f,   -0.42f, 1.64f, 0.59f, 0.67f, -0.14f, 0.71f,
                -0.49f, 1.65f, 0.27f, 0.12f, 0.07f, 0.91f,   -0.46f, 1.61f, -0.02f, -0.39f, 0.27f, 0.78f,   -0.38f, 1.50f, -0.21f, -0.62f, 0.50f, 0.34f }) },
            { "heavy", new Cut(1.085f, 1.300f, new[] {
                -0.51f, 1.11f, 0.52f, 0.17f, 0.01f, -0.98f,   -0.17f, 1.21f, 0.71f, -0.28f, -0.11f, -0.88f,   0.23f, 1.31f, 0.77f, -0.66f, -0.23f, -0.60f,
                0.69f, 1.40f, 0.65f, -0.90f, -0.32f, -0.08f,   0.92f, 1.37f, 0.32f, -0.72f, -0.20f, 0.46f,   1.05f, 1.33f, -0.02f, -0.42f, -0.07f, 0.87f,
                1.01f, 1.31f, -0.29f, -0.07f, -0.02f, 0.98f,   0.87f, 1.29f, -0.52f, 0.21f, -0.05f, 0.96f,   0.71f, 1.30f, -0.71f, 0.42f, -0.09f, 0.90f }) },
            { "slash2", new Cut(0.625f, 0.845f, new[] {
                0.87f, 1.38f, -0.20f, -0.07f, 0.22f, -0.93f,   0.84f, 1.44f, 0.07f, 0.39f, -0.12f, -0.87f,   0.70f, 1.49f, 0.26f, 0.76f, -0.35f, -0.50f,
                0.51f, 1.55f, 0.38f, 0.87f, -0.46f, 0.02f,   0.34f, 1.60f, 0.46f, 0.73f, -0.41f, 0.53f,   0.16f, 1.64f, 0.51f, 0.42f, -0.22f, 0.87f,
                -0.01f, 1.69f, 0.49f, 0.06f, 0.04f, 1.00f,   -0.17f, 1.75f, 0.38f, -0.27f, 0.31f, 0.90f,   -0.28f, 1.78f, 0.22f, -0.55f, 0.56f, 0.58f }) },
            { "spin", new Cut(0.620f, 1.070f, new[] {
                0.26f, 2.05f, -0.53f, 0.14f, -0.29f, 0.94f,   0.00f, 2.10f, -0.54f, 0.50f, -0.36f, 0.79f,   -0.37f, 1.98f, -0.41f, 0.85f, -0.23f, 0.40f,
                -0.66f, 1.67f, -0.13f, 0.95f, 0.07f, -0.16f,   -0.65f, 1.20f, 0.25f, 0.49f, 0.61f, -0.59f,   -0.30f, 0.80f, 0.56f, -0.33f, 0.78f, -0.42f,
                0.25f, 0.66f, 0.55f, -0.76f, 0.31f, 0.32f,   0.59f, 0.87f, 0.24f, -0.35f, -0.25f, 0.87f,   0.65f, 1.12f, -0.07f, 0.10f, -0.38f, 0.91f }) },
            { "gs_rise", new Cut(0.870f, 1.085f, new[] {
                0.16f, 1.14f, -0.55f, 0.65f, -0.74f, 0.13f,   0.22f, 1.10f, -0.45f, 0.59f, -0.76f, 0.21f,   0.26f, 1.06f, -0.32f, 0.46f, -0.79f, 0.37f,
                0.26f, 1.05f, -0.17f, 0.30f, -0.76f, 0.53f,   0.24f, 1.06f, 0.01f, 0.13f, -0.70f, 0.69f,   0.20f, 1.11f, 0.20f, -0.12f, -0.31f, 0.81f,
                0.17f, 1.17f, 0.38f, -0.39f, 0.16f, 0.89f,   0.09f, 1.35f, 0.53f, -0.53f, 0.51f, 0.39f,   0.01f, 1.54f, 0.63f, -0.60f, 0.72f, -0.10f }) },
            { "gs_slam", new Cut(1.360f, 1.640f, new[] {
                0.03f, 1.98f, 0.71f, 0.02f, 0.67f, -0.74f,   0.01f, 1.82f, 0.80f, 0.02f, 0.77f, -0.63f,   0.00f, 1.63f, 0.88f, 0.03f, 0.87f, -0.47f,
                -0.02f, 1.40f, 0.93f, 0.03f, 0.95f, -0.23f,   -0.04f, 1.14f, 0.92f, 0.03f, 0.96f, 0.12f,   -0.07f, 0.90f, 0.84f, 0.03f, 0.84f, 0.53f,
                -0.11f, 0.72f, 0.74f, 0.07f, 0.60f, 0.79f,   -0.13f, 0.58f, 0.62f, 0.08f, 0.43f, 0.90f,   -0.16f, 0.50f, 0.51f, 0.08f, 0.30f, 0.95f }) },
            { "gs_sweep", new Cut(2.470f, 2.670f, new[] {
                0.83f, 1.79f, 0.39f, 0.13f, 0.68f, -0.69f,   0.63f, 1.75f, 0.58f, 0.44f, 0.58f, -0.57f,   0.40f, 1.71f, 0.76f, 0.76f, 0.48f, -0.38f,
                0.10f, 1.67f, 0.76f, 0.80f, 0.44f, 0.01f,   -0.22f, 1.64f, 0.73f, 0.78f, 0.41f, 0.45f,   -0.41f, 1.60f, 0.54f, 0.45f, 0.40f, 0.69f,
                -0.60f, 1.56f, 0.33f, 0.09f, 0.38f, 0.92f,   -0.59f, 1.47f, 0.12f, -0.20f, 0.59f, 0.67f,   -0.59f, 1.39f, -0.08f, -0.42f, 0.78f, 0.41f }) },
        };

        static Cut Get(string kind) { Cut c; return all.TryGetValue(kind, out c) ? c : all["slash"]; }

        /// <summary>wind 秒蓄勢、swing 秒揮過去、hold 秒停住。幾乎不跟上一個動作混在一起，每一刀的姿勢才看得清楚</summary>
        public static void Play(MonsterAnim a, string kind, float wind, float swing, float hold)
        {
            if (a == null) return;
            Cut c = Get(kind);
            a.OnceWarp(kind, new[] { new Vector2(0f, c.from - 0.05f), new Vector2(wind, c.from), new Vector2(wind + swing, c.to), new Vector2(wind + swing + hold, c.to + 0.02f) }, 0.035f);
        }

        public static bool Has(string kind) { return all.ContainsKey(kind); }

        /// <summary>普通攻擊的一刀：從上一刀收尾的姿勢順順地舉起來 → at 秒開始揮、swing 秒揮完 → 剩下的時間慢慢收，總共 total 秒</summary>
        public static void PlayFlow(MonsterAnim a, string kind, float at, float swing, float total)
        {
            Cut c = Get(kind);
            float pre = Mathf.Min(0.22f, at * 1.1f);
            a.OnceWarp(kind, new[] { new Vector2(0f, c.from - pre), new Vector2(at * 0.7f, c.from - 0.02f), new Vector2(at, c.from), new Vector2(at + swing, c.to), new Vector2(Mathf.Max(at + swing + 0.05f, total), c.to + 0.14f) }, Mathf.Clamp(at * 0.7f, 0.05f, 0.14f));
        }

        /// <summary>擺一個姿勢不動：heavy = 劍收在身後準備衝、gs_slam = 劍高舉過頭</summary>
        public static void Pose(MonsterAnim a, string kind, float at, float hold)
        {
            if (a != null) a.OnceWarp(kind, new[] { new Vector2(0f, at - 0.04f), new Vector2(hold, at) }, 0.08f);
        }

        static Vector3 Row(Cut c, int i, int o) { i = Mathf.Clamp(i, 0, 8) * 6 + o; return new Vector3(c.v[i], c.v[i + 1], c.v[i + 2]); }

        static Vector3 Smooth(Cut c, float k, int o)   // 通過每一點的平滑曲線
        {
            float x = Mathf.Clamp01(k) * 8f;
            int i = Mathf.Min(7, (int)x);
            float t = x - i;
            Vector3 a = Row(c, i - 1, o), b = Row(c, i, o), d = Row(c, i + 1, o), e = Row(c, i + 2, o);
            return 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t * t + (3f * b - a - 3f * d + e) * t * t * t);
        }

        /// <summary>揮到 k（0～1）的時候，手在哪、劍指哪（人物自己的座標）</summary>
        public static void At(string kind, float k, out Vector3 hand, out Vector3 dir)
        {
            Cut c = Get(kind);
            hand = Smooth(c, k, 0);
            dir = Smooth(c, k, 3).normalized;
        }

        /// <summary>這一刀打到的時候，劍尖在畫面上往哪個方向走（0 = 右、90 = 上）</summary>
        public static float ScreenDeg(string kind, Quaternion facing)
        {
            Vector3 h0, d0, h1, d1;
            At(kind, 0.5f, out h0, out d0);
            At(kind, 0.8f, out h1, out d1);
            Vector3 m = Quaternion.Inverse(DragonSealArt.CamRot) * (facing * (h1 + d1 * 2f - h0 - d0 * 2f));
            return Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg;
        }
    }

    /// <summary>揮劍的刀光：沿著劍真正走過的路線畫一道手繪刀光（第 26 批）。人在移動時跟著人，揮完留在原地從尾巴碎開</summary>
    public class FxBladeSwing : FxInk
    {
        const int N = 73;
        const float Pivot = 1.35f, Lean = 14f;   // 整片刀光往鏡頭轉一點點，橫斬才不會扁成一條線
        Transform who;
        float sweep, life;

        /// <summary>blade = 劍多長；delay = 蓄勢幾秒後開始；sweep = 幾秒揮完；big = 刀光比劍長多少倍</summary>
        public static FxBladeSwing Spawn(Transform who, string kind, float blade, BladeTone tone, float delay, float sweep, float life, float big)
        {
            var o = new GameObject("FxBladeSwing").AddComponent<FxBladeSwing>();
            o.who = who; o.tone = tone; o.t = -delay; o.sweep = Mathf.Max(0.02f, sweep); o.life = Mathf.Max(o.sweep + 0.14f, life);
            var outer = new Vector3[N];
            var inner = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                Vector3 h, d;
                SwordCuts.At(kind, i / (N - 1f), out h, out d);
                h.y -= Pivot;
                outer[i] = h + d * blade * big * 1.32f;   // 圖裡最亮的那一道剛好落在劍尖附近，外面留給火舌和碎片
                inner[i] = h + d * blade * 0.16f;
            }
            InkKind ink = Ink.ForSwing(kind);
            o.AddLayer(Ink.Strip("FxBladeSwing", outer, inner), ink, 8, false, 1f, 0.95f);
            o.AddLayer(Ink.Strip("FxBladeSwingGhost", outer, inner), ink, 5, true, 0.38f, 0f);   // 被人或怪物擋住的地方也淡淡看得到
            o.LateUpdate();
            return o;
        }

        void LateUpdate()
        {
            float old = t;
            t += Time.deltaTime;
            if (t >= life) { Destroy(gameObject); return; }
            if (who != null && old <= sweep) transform.SetPositionAndRotation(who.position + Vector3.up * Pivot, Quaternion.AngleAxis(-Lean, BladeArt.Right) * who.rotation);
            Paint(t <= 0f ? -1f : t / sweep * 1.15f, Mathf.Clamp01((t - sweep) / (life - sweep)));
        }
    }

    /// <summary>高速衝過去拖在後面的光：一道往前刺的手繪刀光，火舌往兩邊後面甩，從尾巴碎開（第 26 批）</summary>
    public class FxBladeDash : FxInk
    {
        const int N = 17;
        float run, life;

        /// <summary>width = 中間那道光多粗；run = 幾秒衝到；life = 總共留多久</summary>
        public static FxBladeDash Spawn(Vector3 a, Vector3 b, float width, BladeTone tone, float run, float life)
        {
            var o = new GameObject("FxBladeDash").AddComponent<FxBladeDash>();
            o.tone = tone; o.run = Mathf.Max(0.03f, run); o.life = Mathf.Max(o.run + 0.12f, life);
            Vector3 mid = (a + b) * 0.5f, side = Vector3.Cross((b - a).normalized, DragonSealArt.CamRot * Vector3.forward).normalized * width * 1.5f;
            if (Random.value < 0.5f) side = -side;
            o.transform.position = mid;
            var outer = new Vector3[N];
            var inner = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (N - 1f)) - mid;
                outer[i] = p + side; inner[i] = p - side;
            }
            o.AddLayer(Ink.Strip("FxBladeDash", outer, inner), InkKind.Pierce, 4, false, 1f, 0.85f);
            o.LateUpdate();
            return o;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (t >= life) { Destroy(gameObject); return; }
            Paint(t / run * 1.1f, Mathf.Clamp01((t - run) / (life - run)));
        }
    }

    /// <summary>
    /// 光劍：分身劍 = 從手上飛出去、圍著敵人浮在空中（劍尖朝下），等人來拿；
    /// 超究最後一劍 = 包在手上的劍外面、放大的劍光，跟著手一起揮
    /// </summary>
    public class FxLightSword : FxExBase
    {
        const int Rows = 9;
        static readonly float[] Across = { -1f, -1.12f, -1f, -0.5f, 0f, 0.5f, 1f, 1.12f, 1f };
        // 輪廓：每一點是（離手多遠, 半寬）：劍柄 → 往前翹的護手 → 劍身 → 劍尖
        static readonly Vector2[] Shape =
        {
            new Vector2(-0.16f, 0.10f), new Vector2(-0.15f, 0.24f), new Vector2(0f, 0.24f), new Vector2(0.015f, 1.00f), new Vector2(0.035f, 2.10f), new Vector2(0.055f, 1.80f),
            new Vector2(0.072f, 0.90f), new Vector2(0.10f, 0.80f), new Vector2(0.20f, 0.92f), new Vector2(0.45f, 0.86f), new Vector2(0.70f, 0.88f),
            new Vector2(0.84f, 0.92f), new Vector2(0.90f, 0.70f), new Vector2(0.95f, 0.40f), new Vector2(0.985f, 0.14f), new Vector2(1f, 0.0f),
        };
        Mesh mesh;
        readonly Color[] cols = new Color[Shape.Length * Rows];
        BladeTone core, edge;
        Transform held;
        Vector3 from, to;
        float t, fly = 0.18f, endT = -1f, spin, len;
        bool holding;

        static FxLightSword Make(float length, float width, float glow, BladeTone core, BladeTone edge)
        {
            var o = new GameObject("FxLightSword").AddComponent<FxLightSword>();
            o.core = core; o.edge = edge; o.len = length;
            var v = new Vector3[o.cols.Length];
            for (int i = 0; i < Shape.Length; i++)
            {
                float w = width * 0.5f * Shape[i].y;
                for (int r = 0; r < Rows; r++)
                    v[i * Rows + r] = new Vector3(Shape[i].x * length, Across[r] * w * (r == 0 || r == Rows - 1 ? 1.12f : 1f) + (r == 0 ? -glow : r == Rows - 1 ? glow : 0f), 0f);
            }
            o.mesh = BladeArt.Make("FxLightSword", v, Shape.Length - 1, Rows);
            return o;
        }

        /// <summary>從 a 轉著飛到 b，浮在那裡、劍尖朝下</summary>
        public static FxLightSword Fly(Vector3 a, Vector3 b, float delay, float length, BladeTone core, BladeTone edge)
        {
            var o = Make(length, length * 0.13f, 0.10f, core, edge);
            o.from = a; o.to = b; o.t = -delay; o.spin = b.x < a.x ? 450f : -270f;
            DragonSealArt.Show(o.gameObject, o.mesh, BladeArt.Mat(6, false));
            o.LateUpdate();
            return o;
        }

        /// <summary>包在手上的劍外面</summary>
        public static FxLightSword Hold(Transform weapon, float length, BladeTone core, BladeTone edge)
        {
            var o = Make(length, length * 0.13f, 0.20f, core, edge);
            o.held = weapon; o.holding = true;
            DragonSealArt.Show(o.gameObject, o.mesh, BladeArt.Mat(7, true));
            o.LateUpdate();
            return o;
        }

        /// <summary>敵人移動了：跟著換位置</summary>
        public void MoveTo(Vector3 at) { to = at; }

        /// <summary>被拿走、或是用完了：很快淡掉</summary>
        public void Release() { if (endT < 0f) endT = 0f; }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (endT >= 0f) endT += Time.deltaTime;
            if (endT > 0.16f || t > 4f || (holding && held == null)) { Destroy(gameObject); return; }
            Quaternion cam = DragonSealArt.CamRot;
            float grow = 1f;
            if (holding)
            {
                Vector3 up = held.up, f = cam * Vector3.forward;
                f = Vector3.ProjectOnPlane(f, up);
                if (f.sqrMagnitude < 0.0004f) f = Vector3.ProjectOnPlane(cam * Vector3.up, up);
                f.Normalize();
                transform.SetPositionAndRotation(held.position, Quaternion.LookRotation(f, Vector3.Cross(f, up)));
                grow = Mathf.Clamp01(t / 0.16f);
            }
            else
            {
                float k = Mathf.Clamp01(t / fly), e = 1f - (1f - k) * (1f - k);
                transform.position = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 0.8f + len * 0.5f + Mathf.Sin(t * 5f) * 0.05f * k);
                transform.rotation = cam * Quaternion.Euler(0f, 0f, -90f + spin * (1f - e));
            }
            float fade = (t <= 0f ? 0f : Mathf.Clamp01(t / 0.05f)) * (endT < 0f ? 1f : 1f - Mathf.Clamp01(endT / 0.16f));
            for (int i = 0; i < Shape.Length; i++)
            {
                float x = Shape[i].x, on = Mathf.Clamp01((grow * 1.15f - x) / 0.12f) * fade;
                float shine = Mathf.Exp(-Mathf.Pow((x - (Mathf.Repeat(t, 0.7f) * 3.2f - 0.4f)) / 0.12f, 2f));   // 一道亮光從劍柄滑到劍尖
                Color body = Color.Lerp(x < 0.07f ? core.deep : core.body, core.rim, shine * 0.8f), mid = x < 0.06f ? core.body : core.rim;
                int q = i * Rows;
                cols[q] = cols[q + 8] = BladeArt.Fade(edge.body, 0f);
                cols[q + 1] = cols[q + 7] = BladeArt.Fade(edge.body, on * 0.7f);
                cols[q + 2] = cols[q + 6] = BladeArt.Fade(edge.rim, on);
                cols[q + 3] = cols[q + 5] = BladeArt.Fade(body, on);
                cols[q + 4] = BladeArt.Fade(mid, on);
            }
            mesh.colors = cols;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(mesh); }
    }

    /// <summary>大招時的畫面：敵人後面的景物一層一層變暗、畫面四個角也變暗，人和劍光才跳得出來</summary>
    public class FxDuelDim : FxExBase
    {
        const int Layers = 6, Ring = 32;
        readonly Mesh[] mesh = new Mesh[Layers + 1];
        readonly Transform[] tf = new Transform[Layers + 1];
        Color[] flat, corner;
        Camera cam;
        Vector3 at;
        float t, endT = -1f, max;

        public static FxDuelDim Spawn(Vector3 at, float max)
        {
            var o = new GameObject("FxDuelDim").AddComponent<FxDuelDim>();
            o.cam = Camera.main; o.at = at; o.max = max;
            o.flat = new Color[4]; o.corner = new Color[(Ring + 1) * 2];
            for (int i = 0; i <= Layers; i++)
            {
                var g = new GameObject(i < Layers ? "Back" : "Corner");
                g.transform.SetParent(o.transform, false);
                o.tf[i] = g.transform;
                if (i < Layers)
                    o.mesh[i] = BladeArt.Make("FxDuelDim", new[] { new Vector3(-1f, -1f, 0f), new Vector3(-1f, 1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(1f, 1f, 0f) }, 1, 2);
                else
                {
                    var v = new Vector3[(Ring + 1) * 2];
                    for (int k = 0; k <= Ring; k++)
                    {
                        float a = k * Mathf.PI * 2f / Ring;
                        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        v[k * 2] = d * 0.72f; v[k * 2 + 1] = d * 1.55f;
                    }
                    o.mesh[i] = BladeArt.Make("FxDuelCorner", v, Ring, 2);
                }
                DragonSealArt.Show(g, o.mesh[i], i < Layers ? BladeArt.Mat(-40 + (Layers - i), false) : BladeArt.Mat(-20, true));
            }
            o.LateUpdate();
            return o;
        }

        public void Move(Vector3 p) { at = p; }
        public void Release() { if (endT < 0f) endT = 0f; }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (endT >= 0f) endT += Time.deltaTime;
            if (endT > 0.35f || t > max || cam == null) { Destroy(gameObject); return; }
            float a = Mathf.Clamp01(t / 0.3f) * (endT < 0f ? 1f : 1f - Mathf.Clamp01(endT / 0.35f));
            transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            float focus = Vector3.Dot(at - cam.transform.position, cam.transform.forward), tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i <= Layers; i++)
            {
                float z = i < Layers ? Mathf.Max(1f, focus + 2.4f + i * 1.5f) : cam.nearClipPlane * 2f + 0.2f, h = z * tan;
                tf[i].localPosition = new Vector3(0f, 0f, z);
                tf[i].localScale = new Vector3(h * cam.aspect * 1.05f, h * 1.05f, 1f);
            }
            for (int k = 0; k < 4; k++) flat[k] = new Color(0.01f, 0.02f, 0.09f, 0.17f * a);
            for (int k = 0; k <= Ring; k++) { corner[k * 2] = new Color(0.01f, 0.02f, 0.08f, 0f); corner[k * 2 + 1] = new Color(0.01f, 0.02f, 0.08f, 0.62f * a); }
            for (int i = 0; i < Layers; i++) mesh[i].colors = flat;
            mesh[Layers].colors = corner;
        }

        protected override void OnDestroy() { base.OnDestroy(); foreach (var m in mesh) if (m != null) Destroy(m); }
    }

    /// <summary>速度線：從畫面四周往中間射的細線，蓄力和騰空那一拍用</summary>
    public class FxFocusLines : FxExBase
    {
        const int N = 54;
        Mesh mesh;
        readonly Vector3[] v = new Vector3[N * 3];
        readonly Color[] cols = new Color[N * 3];
        Camera cam;
        Vector3 at;
        Color color;
        float t, life, next, power;

        public static FxFocusLines Spawn(Vector3 at, Color color, float power, float life)
        {
            var o = new GameObject("FxFocusLines").AddComponent<FxFocusLines>();
            o.cam = Camera.main; o.at = at; o.color = color; o.power = power; o.life = life;
            var tri = new int[N * 3];
            var uv = new Vector2[N * 3];
            for (int i = 0; i < tri.Length; i++) { tri[i] = i; uv[i] = new Vector2(0.5f, 0.5f); }
            o.mesh = new Mesh { name = "FxFocusLines", vertices = o.v, uv = uv, triangles = tri, colors = o.cols, bounds = new Bounds(Vector3.zero, Vector3.one * 100f) };
            DragonSealArt.Show(o.gameObject, o.mesh, BladeArt.Mat(-10, true));
            o.LateUpdate();
            return o;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (t >= life || cam == null) { Destroy(gameObject); return; }
            float z = cam.nearClipPlane * 2f + 0.25f, h = z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * z, cam.transform.rotation);
            transform.localScale = new Vector3(h, h, 1f);
            if (t < next) return;   // 每 0.04 秒換一組，線才會閃動
            next = t + 0.04f;
            Vector3 c = cam.WorldToViewportPoint(at);
            Vector2 mid = new Vector2((c.x * 2f - 1f) * cam.aspect, c.y * 2f - 1f);
            float a = power * Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((life - t) / 0.1f), far = 1.3f * Mathf.Sqrt(1f + cam.aspect * cam.aspect);
            for (int i = 0; i < N; i++)
            {
                float g = (i + Random.value * 0.8f) * Mathf.PI * 2f / N, w = Random.Range(0.004f, 0.016f), r = Random.Range(0.62f, 1.15f);
                Vector2 d = new Vector2(Mathf.Cos(g), Mathf.Sin(g)), s = new Vector2(-d.y, d.x) * w * far;
                Vector2 o = mid + d * far;
                v[i * 3] = o + s; v[i * 3 + 1] = o - s; v[i * 3 + 2] = mid + new Vector2(d.x * r * 1.25f, d.y * r * 0.85f);
                cols[i * 3] = cols[i * 3 + 1] = BladeArt.Fade(color, a); cols[i * 3 + 2] = BladeArt.Fade(color, 0f);
            }
            mesh.vertices = v;
            mesh.colors = cols;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(mesh); }
    }

    /// <summary>把怪物挑到空中（只有看起來浮起來，位置、判定都不變），時間到或被劈下來就落地</summary>
    public class MonsterPop : MonoBehaviour
    {
        Monster who;
        float t, height, time, slam = -1f, now, put;

        public static void Up(Monster m, float height, float time)
        {
            if (m == null || m.IsDead || m.Visual == null) return;
            var p = m.GetComponent<MonsterPop>();
            if (p == null) { p = m.gameObject.AddComponent<MonsterPop>(); p.who = m; }
            p.height = m.data.isBoss ? height * 0.45f : height;   // 魔王比較重
            p.time = time; p.t = 0f; p.slam = -1f;
        }

        /// <summary>現在離地多高（特效、傷害點要跟著）</summary>
        public static float Of(Monster m) { var p = m != null ? m.GetComponent<MonsterPop>() : null; return p != null ? p.now : 0f; }

        /// <summary>一下子砸回地上</summary>
        public static void Down(Monster m) { var p = m != null ? m.GetComponent<MonsterPop>() : null; if (p != null && p.slam < 0f) p.slam = 0f; }

        void LateUpdate()   // Monster 的動作算完之後才加高度
        {
            var v = who != null ? who.Visual : null;
            if (v == null) { Destroy(this); return; }
            Vector3 p = v.localPosition;
            float rest = Mathf.Abs(p.y - put) < 0.0001f ? p.y - now : p.y;   // 這一格動作沒有重設位置：扣掉上次加的
            t += Time.deltaTime;
            if (slam >= 0f) slam += Time.deltaTime;
            float up = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.22f), 2f), down = slam >= 0f ? 1f - Mathf.Clamp01(slam / 0.07f) : Mathf.Clamp01((time - t) / 0.2f);
            now = height * up * down;
            bool end = who.IsDead || t >= time || slam > 0.07f;
            if (end) now = 0f;
            p.y = put = rest + now;
            v.localPosition = p;
            if (end) Destroy(this);
        }
    }
}
