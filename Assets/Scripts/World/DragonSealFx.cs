using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 黃龍劍的特效（第 14 批）：敵人頭上浮出一面盤龍紋章，劍打到的時候紋章砸到地上；
    /// 三道龍爪痕從右上往左下撕過去；六顆龍珠繞著敵人轉，再收進去炸開；敵人從腳到頭被金光漫過去。
    /// </summary>
    static class DragonSealArt
    {
        /// <summary>圖案最多畫到這個半徑（MagicVfx 會把圖片最外圈 12% 淡掉）</summary>
        public const float Edge = 0.74f;

        static Texture2D plate, dragon, flames, pearl;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        /// <summary>一般半透明的材質；top = 畫在最上面（浮在空中的紋章），不然會被前面的東西擋住（地上的）；order 越大越後畫</summary>
        public static Material Mat(Texture tex, int order, bool top)
        {
            string key = tex.name + order + top;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            var src = SkillFx.Mat(tex, false);
            if (src == null) return null;
            m = new Material(src) { name = "FxSeal" };
            if (top) m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.renderQueue = (top ? 3110 : 3040) + order;
            mats[key] = m;
            return m;
        }

        static Texture2D New(int n, string name)
        {
            return new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        }

        static float Band(float r, float at, float wide) { return Mathf.Clamp01((wide - Mathf.Abs(r - at)) / 0.008f + 0.5f); }

        /// <summary>紋章的底：深琥珀色半透明，外圈兩道金環</summary>
        public static Texture2D Plate
        {
            get
            {
                if (plate != null) return plate;
                const int n = 256;
                plate = New(n, "FxSealPlate");
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float r = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude / Edge;
                        Color c = Color.Lerp(new Color(0.55f, 0.20f, 0.03f), new Color(0.16f, 0.05f, 0.03f), Mathf.Clamp01(r / 0.8f));
                        c.a = r < 0.84f ? 0.86f : 0f;
                        float gold = Mathf.Max(Band(r, 0.835f, 0.022f), Band(r, 0.765f, 0.006f));
                        c = Color.Lerp(c, new Color(1f, 0.80f, 0.28f, 1f), gold);
                        px[y * n + x] = c;
                    }
                plate.SetPixels(px); plate.Apply();
                return plate;
            }
        }

        /// <summary>紋章外面一圈往同一個方向轉的火焰</summary>
        public static Texture2D Flames
        {
            get
            {
                if (flames != null) return flames;
                const int n = 256;
                flames = New(n, "FxSealFlames");
                var a = new float[n * n];
                for (int i = 0; i < 18; i++)
                {
                    float d = i * 20f, len = i % 2 == 0 ? 0.985f : 0.93f;
                    Vector2 p = Ang(d, 0.855f), q = Ang(d + 9f, 0.90f), e = Ang(d + 20f, len);
                    Stroke(a, n, new[] { p.x, p.y, 0.030f, q.x, q.y, 0.024f, e.x, e.y, 0.002f }, 1f);
                }
                var px = new Color[n * n];
                for (int i = 0; i < px.Length; i++) px[i] = new Color(1f, 0.58f, 0.12f, a[i]);
                flames.SetPixels(px); flames.Apply();
                return flames;
            }
        }

        /// <summary>龍珠：玉綠色、邊緣金色、左上有亮點</summary>
        public static Texture2D Pearl
        {
            get
            {
                if (pearl != null) return pearl;
                const int n = 64;
                pearl = New(n, "FxPearl");
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f) / Edge;
                        float r = p.magnitude, lit = Mathf.Clamp01(1f - (p - new Vector2(-0.25f, 0.3f)).magnitude / 1.2f);
                        Color c = Color.Lerp(new Color(0.02f, 0.36f, 0.33f), new Color(0.25f, 0.86f, 0.66f), Mathf.Clamp01(lit * 1.5f));
                        c = Color.Lerp(c, Color.white, Mathf.Clamp01(lit * 3f - 2.05f));
                        c = Color.Lerp(c, new Color(1f, 0.86f, 0.35f), Mathf.Clamp01((r - 0.80f) / 0.08f));
                        c.a = Mathf.Clamp01((1f - r) / 0.06f);
                        px[y * n + x] = c;
                    }
                pearl.SetPixels(px); pearl.Apply();
                return pearl;
            }
        }

        static Vector2 Ang(float deg, float r) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r; }

        /// <summary>盤成一圈的龍，龍頭在中間面向左邊：身體有鱗、背鰭、四隻爪子（每一筆是「x, y, 粗細」的折線，紋章半徑 = 1）</summary>
        public static Texture2D Dragon
        {
            get
            {
                if (dragon != null) return dragon;
                const int n = 512;
                dragon = New(n, "FxSealDragon");
                var a = new float[n * n];
                // 身體：尾巴在右下（-38 度），逆時針繞一圈到左下，越來越粗，再捲進中間接到頭
                const float Tail = -38f, Neck = 222f, R = 0.57f;
                var body = new List<float>();
                for (int i = 0; i <= 26; i++)
                {
                    float u = i / 26f; Vector2 p = Ang(Mathf.Lerp(Tail, Neck, u), R);
                    body.AddRange(new[] { p.x, p.y, Mathf.Lerp(0.006f, 0.095f, Mathf.Sqrt(u)) });
                }
                body.AddRange(new[] { -0.27f, -0.50f, 0.098f, -0.08f, -0.47f, 0.095f, 0.08f, -0.33f, 0.090f, 0.13f, -0.14f, 0.088f, 0.06f, 0.05f, 0.095f });
                for (float d = 0f; d < Neck; d += 13f)   // 背鰭：往尾巴的方向倒
                {
                    float w = Mathf.Lerp(0.006f, 0.095f, Mathf.Sqrt((d - Tail) / (Neck - Tail)));
                    Vector2 p = Ang(d, R + w * 0.8f), q = Ang(d - 8f, R + w + 0.055f);
                    Stroke(a, n, new[] { p.x, p.y, 0.026f, q.x, q.y, 0.002f }, 1f);
                }
                foreach (float d in new[] { 28f, 78f, 138f, 186f })   // 四隻腳，各三根爪子
                {
                    Vector2 p = Ang(d, R - 0.03f), k = Ang(d + 7f, 0.42f);
                    Stroke(a, n, new[] { p.x, p.y, 0.042f, k.x, k.y, 0.026f }, 1f);
                    foreach (float s in new[] { -13f, 2f, 17f }) { Vector2 e = Ang(d + 7f + s, 0.335f); Stroke(a, n, new[] { k.x, k.y, 0.018f, e.x, e.y, 0.002f }, 1f); }
                }
                Stroke(a, n, body.ToArray(), 1f);
                for (float d = 6f; d < Neck; d += 8f)   // 鱗片
                {
                    float w = Mathf.Lerp(0.006f, 0.095f, Mathf.Sqrt((d - Tail) / (Neck - Tail)));
                    Vector2 p = Ang(d, R + w * 0.75f), q = Ang(d + 3.5f, R + w * 0.1f), e = Ang(d, R - w * 0.35f);
                    Stroke(a, n, new[] { p.x, p.y, 0.005f, q.x, q.y, 0.007f, e.x, e.y, 0.005f }, 0f);
                }
                foreach (var s in Head) Stroke(a, n, s, 1f);
                foreach (var s in Cuts) Stroke(a, n, s, 0f);
                var px = new Color[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = Color.Lerp(new Color(0.95f, 0.55f, 0.10f), new Color(1f, 0.93f, 0.55f), (float)(i / n) / n);
                    c.a = a[i];
                    px[i] = c;
                }
                dragon.SetPixels(px); dragon.Apply();
                return dragon;
            }
        }

        static readonly float[][] Head =
        {
            new[] { 0.05f, 0.08f, 0.125f,  -0.02f, 0.11f, 0.115f },                                              // 頭
            new[] { -0.02f, 0.13f, 0.090f,  -0.15f, 0.12f, 0.062f,  -0.25f, 0.135f, 0.045f,  -0.29f, 0.165f, 0.026f },   // 上顎、鼻子
            new[] { 0.01f, 0.01f, 0.060f,  -0.12f, -0.045f, 0.038f,  -0.23f, -0.035f, 0.012f },                  // 下顎
            new[] { 0.05f, 0.19f, 0.030f,  0.15f, 0.28f, 0.024f,  0.27f, 0.29f, 0.003f },                        // 兩支角
            new[] { -0.01f, 0.20f, 0.026f,  0.05f, 0.31f, 0.020f,  0.15f, 0.375f, 0.003f },
            new[] { 0.13f, 0.11f, 0.040f,  0.24f, 0.17f, 0.024f,  0.32f, 0.15f, 0.003f },                        // 鬃毛
            new[] { 0.14f, 0.05f, 0.040f,  0.25f, 0.06f, 0.022f,  0.33f, 0.02f, 0.003f },
            new[] { 0.13f, -0.02f, 0.036f,  0.24f, -0.05f, 0.018f,  0.30f, -0.12f, 0.003f },
            new[] { -0.27f, 0.13f, 0.011f,  -0.35f, 0.05f, 0.010f,  -0.33f, -0.08f, 0.008f,  -0.26f, -0.13f, 0.002f },   // 龍鬚
            new[] { -0.06f, -0.05f, 0.022f,  -0.10f, -0.14f, 0.012f,  -0.07f, -0.20f, 0.002f },                  // 下巴的鬍子
        };
        static readonly float[][] Cuts =
        {
            new[] { -0.075f, 0.155f, 0.006f,  -0.03f, 0.15f, 0.019f,  0.005f, 0.175f, 0.006f },                  // 眼睛
            new[] { 0.03f, 0.045f, 0.006f,  -0.10f, 0.03f, 0.017f,  -0.22f, 0.045f, 0.030f },                    // 張開的嘴
            new[] { -0.265f, 0.150f, 0.008f,  -0.255f, 0.150f, 0.008f },                                         // 鼻孔
        };

        /// <summary>一筆：兩點之間由粗變細的線，邊緣平滑；to = 1 畫上去、0 挖掉</summary>
        static void Stroke(float[] a, int n, float[] s, float to)
        {
            float half = n * 0.5f, unit = half * Edge;
            for (int k = 0; k + 5 < s.Length; k += 3)
            {
                Vector2 p = new Vector2(s[k], s[k + 1]) * unit + Vector2.one * half, q = new Vector2(s[k + 3], s[k + 4]) * unit + Vector2.one * half, d = q - p;
                float r0 = s[k + 2] * unit, r1 = s[k + 5] * unit, m = Mathf.Max(r0, r1) + 1.5f;
                int x0 = Mathf.Max(0, (int)(Mathf.Min(p.x, q.x) - m)), x1 = Mathf.Min(n - 1, (int)(Mathf.Max(p.x, q.x) + m));
                int y0 = Mathf.Max(0, (int)(Mathf.Min(p.y, q.y) - m)), y1 = Mathf.Min(n - 1, (int)(Mathf.Max(p.y, q.y) + m));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var c = new Vector2(x + 0.5f, y + 0.5f);
                        float u = Mathf.Clamp01(Vector2.Dot(c - p, d) / Mathf.Max(0.0001f, d.sqrMagnitude));
                        float on = Mathf.Clamp01(Mathf.Lerp(r0, r1, u) - (c - p - d * u).magnitude + 0.5f);
                        int i = y * n + x;
                        a[i] = Mathf.Lerp(a[i], to, on);
                    }
            }
        }

        public static MeshRenderer Quad(Transform parent, string name, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            mesh = SkillFxEx.QuadMesh(name,
                new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) },
                new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            return Show(go, mesh, null);
        }

        public static MeshRenderer Show(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        public static Quaternion CamRot { get { return Camera.main != null ? Camera.main.transform.rotation : Quaternion.Euler(45f, 0f, 0f); } }

        /// <summary>0 → 1，中間衝過頭一點再回來</summary>
        public static float Pop(float k)
        {
            k = Mathf.Clamp01(k) - 1f;
            return 1f + k * k * (2.7f * k + 1.7f);
        }
    }

    /// <summary>盤龍紋章：在敵人頭上轉著出現；劍打到時砸到敵人腳下的地上，變大、留在那裡慢慢轉，最後淡掉</summary>
    public class FxDragonSeal : FxExBase
    {
        const float Fall = 0.09f, Hold = 0.95f, Out = 0.3f;   // 砸到地上、停留、淡掉（秒）
        readonly Mesh[] mesh = new Mesh[3];
        readonly MeshRenderer[] rend = new MeshRenderer[3];
        readonly Color[] buf = new Color[4];
        float t, hitT = -1f, size, high;

        /// <summary>敵人的位置（跟著敵人走）</summary>
        public Vector3 At;

        /// <summary>high = 敵人多高（公尺）：紋章的大小跟著敵人</summary>
        public static FxDragonSeal Spawn(Vector3 at, float high)
        {
            var s = new GameObject("FxDragonSeal").AddComponent<FxDragonSeal>();
            s.At = at; s.high = high;
            s.size = Mathf.Clamp(high * 1.2f, 3.4f, 5.2f);
            string[] names = { "Plate", "Flames", "Dragon" };
            for (int i = 0; i < 3; i++) s.rend[i] = DragonSealArt.Quad(s.transform, names[i], out s.mesh[i]);
            s.Paint(true);
            s.LateUpdate();
            return s;
        }

        void Paint(bool top)
        {
            rend[0].sharedMaterial = DragonSealArt.Mat(DragonSealArt.Plate, 0, top);
            rend[1].sharedMaterial = DragonSealArt.Mat(DragonSealArt.Flames, 1, top);
            rend[2].sharedMaterial = DragonSealArt.Mat(DragonSealArt.Dragon, 2, top);
        }

        /// <summary>劍打到了：砸到地上</summary>
        public void Hit() { hitT = 0f; Paint(false); }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (hitT >= 0f) hitT += Time.deltaTime;
            if (hitT > Hold + Out || t > 3f) { Destroy(gameObject); return; }
            float down = hitT < 0f ? 0f : Mathf.Clamp01(hitT / Fall), show = Mathf.Clamp01(t / 0.2f);
            var rot = DragonSealArt.CamRot;
            Vector3 air = At + rot * new Vector3(0f, size * 0.5f + high * 0.9f, 0f), floor = new Vector3(At.x, 0.07f, At.z);
            transform.position = Vector3.Lerp(air, floor, down * down);
            transform.rotation = Quaternion.Slerp(rot, Quaternion.Euler(90f, rot.eulerAngles.y, 0f), down);
            float big = Mathf.Lerp(1f, 1.75f, DragonSealArt.Pop(hitT < 0f ? 0f : (hitT - Fall * 0.5f) / 0.16f) * (hitT > Fall * 0.5f ? 1f : 0f));
            transform.localScale = Vector3.one * (size / DragonSealArt.Edge) * DragonSealArt.Pop(show) * big;
            rend[1].transform.localRotation = Quaternion.Euler(0f, 0f, t * 70f);
            rend[2].transform.localRotation = Quaternion.Euler(0f, 0f, -200f * (1f - show) * (1f - show) - Mathf.Max(0f, hitT) * 12f);
            float fade = show * (1f - Mathf.Clamp01((hitT - Hold) / Out)), flash = hitT < 0f ? 0f : Mathf.Exp(-hitT * 7f);
            for (int i = 0; i < 3; i++)
            {
                Color c = i == 0 ? Color.Lerp(Color.white, new Color(3f, 2.2f, 1.2f), flash) : Color.white;   // 砸到地上時亮一下
                c.a = fade;
                SkillFxEx.SetColor(mesh[i], buf, c);
            }
        }

        protected override void OnDestroy() { base.OnDestroy(); foreach (var m in mesh) Destroy(m); }
    }

    /// <summary>
    /// 三道龍爪痕：貼在地上（在敵人後面、不會蓋住敵人），從畫面右上往左下撕過去。
    /// 中間最長；裡面是亮金色，外面深紅，爪尾帶一點紫
    /// </summary>
    public class FxDragonClaw : FxExBase
    {
        const int Cols = 36, Claws = 3, Rows = 6;
        const float Sweep = 0.14f, Lag = 0.035f, Life = 1.1f, Out = 0.4f;
        static readonly float[] Across = { 1f, 0.72f, 0.24f, -0.24f, -0.72f, -1f };
        Mesh mesh;
        readonly Color[] cols = new Color[Claws * (Cols + 1) * Rows];
        float t;

        /// <summary>length = 中間那道在畫面上看起來多長（公尺）</summary>
        public static FxDragonClaw Spawn(Vector3 at, float length)
        {
            var o = new GameObject("FxDragonClaw").AddComponent<FxDragonClaw>();
            o.transform.position = new Vector3(at.x, 0.09f, at.z);
            // 地上的東西從斜上方看會變扁：照鏡頭的俯角把前後方向拉長，畫面上才是要的形狀
            var rot = DragonSealArt.CamRot;
            Vector3 right = rot * Vector3.right, fwd = Vector3.Cross(right, Vector3.up);
            float stretch = 1f / Mathf.Max(0.45f, Mathf.Abs((rot * Vector3.forward).y));
            float ang = 214f * Mathf.Deg2Rad;   // 往左下
            Vector2 along = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), over = new Vector2(-along.y, along.x);
            var v = new Vector3[o.cols.Length];
            var tri = new List<int>();
            for (int c = 0; c < Claws; c++)
            {
                float len = length * (c == 1 ? 0.5f : 0.40f), gap = (c - 1) * length * 0.125f;
                for (int i = 0; i <= Cols; i++)
                {
                    float u = i / (float)Cols * 2f - 1f, bow = (1f - u * u) * length * 0.07f;
                    float half = length * (c == 1 ? 0.036f : 0.029f) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(u + 0.25f) / (u < -0.25f ? 0.75f : 1.25f)), 0.7f);   // 前面粗、尾巴尖
                    for (int r = 0; r < Rows; r++)
                    {
                        Vector2 p = along * (u * len + (c == 1 ? 0f : length * 0.03f)) + over * (gap + bow + Across[r] * half);
                        int a = (c * (Cols + 1) + i) * Rows + r;
                        v[a] = right * p.x + fwd * (p.y * stretch);
                        if (i < Cols && r < Rows - 1) tri.AddRange(new[] { a, a + Rows, a + 1, a + 1, a + Rows, a + Rows + 1 });
                    }
                }
            }
            var uv = new Vector2[v.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
            o.mesh = new Mesh { name = "FxDragonClaw", vertices = v, uv = uv, triangles = tri.ToArray() };
            DragonSealArt.Show(o.gameObject, o.mesh, DragonSealArt.Mat(Texture2D.whiteTexture, 4, false));
            o.Update();
            return o;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= Life) { Destroy(gameObject); return; }
            float fade = 1f - Mathf.Clamp01((t - (Life - Out)) / Out);
            for (int c = 0; c < Claws; c++)
            {
                float head = Mathf.Lerp(-1.1f, 1.5f, (t - c * Lag) / Sweep);
                for (int i = 0; i <= Cols; i++)
                {
                    float u = i / (float)Cols * 2f - 1f, on = Mathf.Clamp01((head - u) / 0.25f), hot = Mathf.Clamp01(1f - (head - u) / 0.5f);
                    Color rim = Color.Lerp(new Color(0.85f, 0.10f, 0.08f), new Color(0.42f, 0.06f, 0.45f), Mathf.Clamp01(u * 0.9f));
                    Color core = Color.Lerp(new Color(1f, 0.80f, 0.25f), new Color(1f, 0.42f, 0.12f), Mathf.Clamp01(t / 0.6f));   // 慢慢冷掉
                    core = Color.Lerp(core, Color.white, hot * 0.8f);
                    for (int r = 0; r < Rows; r++)
                    {
                        Color k = r == 2 || r == 3 ? core : rim;
                        k.a = (r == 0 || r == Rows - 1 ? 0f : 0.95f) * on * fade;
                        cols[(c * (Cols + 1) + i) * Rows + r] = k;
                    }
                }
            }
            mesh.colors = cols;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(mesh); }
    }

    /// <summary>六顆玉色的龍珠：從地上冒出來，拖著尾巴繞著敵人越轉越快、越轉越近，最後收進敵人身上炸開</summary>
    public class FxDragonPearls : FxExBase
    {
        const int Count = 6, Tail = 5;
        const float Orbit = 0.8f;
        Mesh mesh;
        readonly Vector3[] v = new Vector3[Count * Tail * 4];
        readonly Color[] cols = new Color[Count * Tail * 4];
        Transform follow;
        Vector3 offset;
        float t, size, wide, high;

        /// <summary>follow = 跟著的敵人（可以是 null）；at = 敵人腳下；high = 敵人多高（公尺）</summary>
        public static FxDragonPearls Spawn(Transform follow, Vector3 at, float high)
        {
            var b = new GameObject("FxDragonPearls").AddComponent<FxDragonPearls>();
            b.follow = follow; b.high = high;
            b.size = Mathf.Clamp(high * 0.2f, 0.5f, 0.8f);
            b.wide = Mathf.Clamp(high * 0.8f, 1.7f, 3.6f);
            at += Vector3.up * high * 0.45f;
            b.offset = follow != null ? at - follow.position : at;
            b.transform.position = at;
            var uv = new Vector2[b.v.Length];
            var tri = new int[Count * Tail * 6];
            for (int i = 0; i < Count * Tail; i++)
            {
                uv[i * 4] = new Vector2(0f, 0f); uv[i * 4 + 1] = new Vector2(1f, 0f); uv[i * 4 + 2] = new Vector2(0f, 1f); uv[i * 4 + 3] = new Vector2(1f, 1f);
                int a = i * 4, k = i * 6;
                tri[k] = a; tri[k + 1] = a + 2; tri[k + 2] = a + 1; tri[k + 3] = a + 2; tri[k + 4] = a + 3; tri[k + 5] = a + 1;
            }
            b.mesh = new Mesh { name = "FxDragonPearls", vertices = b.v, uv = uv, triangles = tri };
            b.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 14f);
            DragonSealArt.Show(b.gameObject, b.mesh, DragonSealArt.Mat(DragonSealArt.Pearl, 8, false));
            b.LateUpdate();
            return b;
        }

        /// <summary>第 i 顆在時間 s 的位置（離中心多遠）</summary>
        Vector3 Spot(int i, float s)
        {
            s = Mathf.Max(0f, s);
            float k = Mathf.Clamp01(s / Orbit), a = (i * 60f + 380f * k + 260f * k * k) * Mathf.Deg2Rad;
            float r = wide * Mathf.Min(1f, s / 0.12f) * (1f - k * k * k * k);
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a + i) * high * 0.16f * (1f - k), Mathf.Sin(a) * r);   // 高低有一點起伏
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (follow != null) transform.position = follow.position + offset;
            if (t >= Orbit)   // 收進去：炸開
            {
                Vector3 c = transform.position;
                SkillFx.Burst(c, new Color(0.45f, 1f, 0.8f), 30, 9f, 0.16f, 0.45f, 0.4f, false, true);
                SkillFx.Burst(c, new Color(1f, 0.8f, 0.3f), 26, 7f, 0.14f, 0.5f, 0.8f, false, true);
                SkillFx.Glow(c, new Color(1f, 0.95f, 0.7f), 0.8f, 4.2f, 0.2f);
                SkillFx.Shake(0.18f, 0.15f);
                Destroy(gameObject);
                return;
            }
            var rot = DragonSealArt.CamRot;
            Vector3 x = rot * Vector3.right, y = rot * Vector3.up;
            for (int i = 0; i < Count; i++)
                for (int k = 0; k < Tail; k++)   // 0 = 珠子本身（最後畫），後面幾個是越來越小的尾巴
                {
                    int q = (i * Tail + Tail - 1 - k) * 4;
                    Vector3 c = Spot(i, t - k * 0.022f);
                    float h = size * 0.5f / DragonSealArt.Edge * (1f - k * 0.16f);
                    v[q] = c - x * h - y * h; v[q + 1] = c + x * h - y * h; v[q + 2] = c - x * h + y * h; v[q + 3] = c + x * h + y * h;
                    var col = new Color(1f, 1f, 1f, k == 0 ? 1f : 0.42f - k * 0.08f);
                    for (int n = 0; n < 4; n++) cols[q + n] = col;
                }
            mesh.vertices = v;
            mesh.colors = cols;
        }

        protected override void OnDestroy() { base.OnDestroy(); Destroy(mesh); }
    }
    /// <summary>金光從敵人的腳漫到頭，整隻變成金黃色（保留明暗），過一下慢慢恢復。做法是在原本的材質上面多疊一層，結束就拿掉</summary>
    public class FxGoldSkin : FxExBase
    {
        const float Rise = 0.28f, Out = 0.35f;   // 漫到頭、恢復（秒）
        readonly List<Renderer> rends = new List<Renderer>();
        readonly List<Material> added = new List<Material>();
        float t, life, high;
        Transform body;

        /// <summary>high = 敵人多高（公尺）</summary>
        public static FxGoldSkin Spawn(Transform target, float life, float high)
        {
            var sh = Resources.Load<Shader>("GoldFlash");
            if (target == null || sh == null || !sh.isSupported) return null;
            var g = new GameObject("FxGoldSkin").AddComponent<FxGoldSkin>();
            g.life = life; g.high = high; g.body = target;
            foreach (var r in target.GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer || r is SpriteRenderer) || r.name == "Shadow" || r.name.StartsWith("Fx")) continue;
                var ms = r.sharedMaterials;
                if (ms.Length == 0 || ms[0] == null) continue;
                var m = new Material(sh) { name = "FxGoldSkin", mainTexture = ms[0].mainTexture };
                var more = new Material[ms.Length + 1];
                ms.CopyTo(more, 0);
                more[ms.Length] = m;
                r.sharedMaterials = more;
                g.rends.Add(r);
                g.added.Add(m);
            }
            g.Update();
            return g;
        }

        void Update()
        {
            t += Time.deltaTime;
            float a = 1f - Mathf.Clamp01((t - (life - Out)) / Out);
            float line = (body != null ? body.position.y : 0f) + Mathf.Lerp(-0.1f, high * 1.35f + 0.6f, t / Rise);
            foreach (var m in added) { m.SetFloat("_Amount", a); m.SetFloat("_Line", line); }
            if (t >= life) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            for (int i = 0; i < rends.Count; i++)
            {
                if (rends[i] != null)
                {
                    var keep = new List<Material>(rends[i].sharedMaterials);
                    keep.Remove(added[i]);
                    rends[i].sharedMaterials = keep.ToArray();
                }
                Destroy(added[i]);
            }
        }
    }
}
