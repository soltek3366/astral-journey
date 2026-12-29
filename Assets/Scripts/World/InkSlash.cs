using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>手繪刀光的造型（Resources/Ink）：火舌、雷、雙刃、碎羽、突刺、砍中</summary>
    public enum InkKind { Flame, Bolt, Twin, Feather, Pierce, Burst }

    /// <summary>
    /// 手繪風的刀光（第 26 批）：所有揮砍、斬痕、衝刺、劍氣都用同一套圖和著色器（InkSlash.shader），
    /// 差別在造型、顏色、路線。每一刀隨機換造型，連續揮也不會每次長一樣。
    /// </summary>
    static class Ink
    {
        static readonly Texture2D[] tex = new Texture2D[6];
        static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        static InkKind last;

        public static Texture2D Tex(InkKind k)
        {
            int i = (int)k;
            if (tex[i] == null) tex[i] = Resources.Load<Texture2D>("Ink/ink_" + k.ToString().ToLower());
            return tex[i];
        }

        /// <summary>top = 畫在最上面（不會被人和怪物擋住）；order 越大越後畫</summary>
        public static Material Mat(int order, bool top)
        {
            int key = order * 2 + (top ? 1 : 0);
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            var sh = Resources.Load<Shader>("InkSlash");
            if (sh == null || !sh.isSupported) sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            m = new Material(sh) { name = "InkSlash", renderQueue = (top ? 3110 : 3040) + order };
            if (top) m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            mats[key] = m;
            return m;
        }

        /// <summary>兩種造型輪流用，不會連續兩刀一樣</summary>
        public static InkKind Pick(InkKind a, InkKind b)
        {
            last = last == a ? b : last == b ? a : Random.value < 0.6f ? a : b;
            return last;
        }

        public static InkKind Any() { return Random.value < 0.5f ? Pick(InkKind.Flame, InkKind.Bolt) : Pick(InkKind.Feather, InkKind.Twin); }

        /// <summary>每個揮劍動作適合的造型</summary>
        public static InkKind ForSwing(string kind)
        {
            switch (kind)
            {
                case "slash": return Pick(InkKind.Flame, InkKind.Feather);
                case "heavy": return Pick(InkKind.Bolt, InkKind.Twin);
                case "slash2": return Pick(InkKind.Feather, InkKind.Bolt);
                case "spin": return Pick(InkKind.Twin, InkKind.Flame);
                case "gs_sweep": return Pick(InkKind.Bolt, InkKind.Feather);
                case "gs_rise": return Pick(InkKind.Feather, InkKind.Twin);
                default: return Pick(InkKind.Flame, InkKind.Bolt);
            }
        }

        /// <summary>沿著路線的一條帶子：outer[i]、inner[i] 是第 i 格的外緣和內側（尾巴 → 刀尖）</summary>
        public static Mesh Strip(string name, Vector3[] outer, Vector3[] inner)
        {
            const int R = 9;   // 從內側到外緣切成 8 格：弧線外面長、裡面短，切太粗圖案會歪成鋸齒
            int n = outer.Length;
            var v = new Vector3[n * R];
            var uv = new Vector2[n * R];
            var c = new Color32[n * R];
            for (int i = 0; i < n; i++)
                for (int r = 0; r < R; r++)
                {
                    float y = r / (R - 1f);
                    v[i * R + r] = Vector3.Lerp(inner[i], outer[i], y);
                    uv[i * R + r] = new Vector2(i / (n - 1f), y);
                    c[i * R + r] = new Color32(255, 255, 255, 255);
                }
            var m = new Mesh { name = name, vertices = v, uv = uv, colors32 = c, triangles = BladeArt.Strip(n - 1, R) };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>水平的一段圓弧，中間朝 +z</summary>
        public static Mesh ArcStrip(string name, float inner, float outer, float sweepDeg)
        {
            const int N = 65;
            var o = new Vector3[N];
            var i = new Vector3[N];
            for (int k = 0; k < N; k++)
            {
                float a = Mathf.Deg2Rad * sweepDeg * (k / (N - 1f) - 0.5f);
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                o[k] = d * outer; i[k] = d * inner;
            }
            return Strip(name, o, i);
        }
    }

    /// <summary>手繪刀光的共同部分：把網格掛上去，每幀告訴著色器畫到哪裡、碎掉多少</summary>
    public abstract class FxInk : FxExBase
    {
        class Layer { public Renderer r; public Mesh mesh; public float alpha, glow; public InkKind kind; }

        readonly List<Layer> layers = new List<Layer>();
        MaterialPropertyBlock block;
        protected BladeTone tone;
        protected float seed, t;

        protected void AddLayer(Mesh mesh, InkKind kind, int order, bool top, float alpha, float glow)
        {
            var g = gameObject;
            if (layers.Count > 0) { g = new GameObject("Layer"); g.transform.SetParent(transform, false); }
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Ink.Mat(order, top);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            layers.Add(new Layer { r = r, mesh = mesh, alpha = alpha, glow = glow, kind = kind });
            if (seed == 0f) seed = Random.Range(0.05f, 1f);
        }

        /// <summary>head = 畫到哪裡（0 尾巴～1 刀尖）；gone = 碎掉多少（0～1）</summary>
        protected void Paint(float head, float gone)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var l in layers)
            {
                if (l.r == null) continue;
                Dress(block, l.kind, tone, head, gone, seed, l.alpha, l.glow);
                l.r.SetPropertyBlock(block);
            }
        }

        public static void Dress(MaterialPropertyBlock b, InkKind kind, BladeTone tone, float head, float gone, float seed, float alpha, float glow)
        {
            var tex = Ink.Tex(kind);
            if (tex != null) b.SetTexture("_MainTex", tex);
            b.SetColor("_Rim", tone.rim); b.SetColor("_Body", tone.body); b.SetColor("_Deep", tone.deep);
            b.SetVector("_Show", new Vector4(head, gone, seed, alpha));
            b.SetFloat("_Glow", glow);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (var l in layers) if (l.mesh != null) Destroy(l.mesh);
        }
    }

    /// <summary>飛出去的劍氣：一道彎彎的手繪刀光，邊飛邊變大，飛到底碎開</summary>
    public class FxInkWave : FxInk
    {
        Vector3 a, b;
        float time;

        public static FxInkWave Spawn(Vector3 from, Vector3 to, float time, float size, float tilt, InkKind kind, BladeTone tone)
        {
            var o = new GameObject("FxInkWave").AddComponent<FxInkWave>();
            o.a = from; o.b = to; o.time = Mathf.Max(0.05f, time); o.tone = tone;
            o.AddLayer(Ink.ArcStrip("FxInkWave", size * 0.30f, size * 1.18f, 165f), kind, 7, true, 1f, 0.95f);
            Vector3 d = to - from; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Vector3.forward;
            o.transform.rotation = Quaternion.AngleAxis(tilt, d.normalized) * Quaternion.LookRotation(d);
            o.LateUpdate();
            return o;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            float k = t / time, end = 0.16f;
            if (t >= time + end) { Destroy(gameObject); return; }
            transform.position = Vector3.LerpUnclamped(a, b, Mathf.Min(k, 1f + end * 0.5f)) - transform.forward * transform.localScale.z * 1.2f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.15f, k);
            Paint(Mathf.Clamp01(t / 0.07f) * 1.2f, Mathf.Clamp01((t - time * 0.85f) / (time * 0.15f + end)));
        }
    }
}
