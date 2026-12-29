using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 寶箱的樣子（第 19 批）：木板箱身、圓弧的蓋子、金屬包邊和鉚釘、鎖上鑲著會發光的寶石；每一關的木頭、金屬、寶石顏色都不一樣，
    /// 第三個（多兩瓶藥水的）比較大、多一條包邊和頂上的寶石。打開時蓋子往後彈開，光從裡面照出來，看得到滿滿的金幣和寶石。
    /// </summary>
    public class ChestLook : MonoBehaviour
    {
        const float W = 0.80f, D = 0.52f, H = 0.70f;   // 半寬、半深、箱身的高度

        // 每一關：木頭、金屬、寶石
        static readonly Color[,] Themes =
        {
            { C(0x8A5528), C(0xF2BE4A), C(0x59D8FF) }, { C(0x9A5C2A), C(0xE8B64C), C(0xFF7A3C) }, { C(0x5F6B2E), C(0xD9C25A), C(0x7CFF6A) }, { C(0x7A3F2C), C(0xE9B95A), C(0xFFB347) }, { C(0x5C5A66), C(0xC9D3E6), C(0x7FD0FF) },
            { C(0x3E3A66), C(0xB9C4F2), C(0x8CFFD2) }, { C(0x2F4A6B), C(0xD8C07A), C(0xFFE45A) }, { C(0x4C7596), C(0xE4F0FF), C(0x3FA8FF) }, { C(0xB9A488), C(0xF6CC5C), C(0xFFB52E) }, { C(0x352447), C(0xC79BFF), C(0xD06BFF) },
        };

        static Color C(int rgb) { return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f); }

        Transform lid, body;
        GameObject wait;            // 還沒打開時的光圈和亮點
        Color gem;
        bool pale;                  // 雪地、白色石板：光圈要淡一點，才不會白成一片
        float t = -1f;

        /// <summary>蓋子開了幾度（測試用）</summary>
        public float Angle { get; private set; }

        public static ChestLook Build(Transform at, int stage, bool rich, bool opened)
        {
            var o = at.gameObject.AddComponent<ChestLook>();
            int k = Mathf.Clamp(stage - 1, 0, Themes.GetLength(0) - 1);
            o.pale = stage == 8 || stage == 9;
            o.Make(Themes[k, 0], Themes[k, 1], Themes[k, 2], rich);
            if (opened) { o.t = 9f; o.Swing(1f); }
            else o.Wait();
            return o;
        }

        void Make(Color wood, Color metal, Color gemColor, bool rich)
        {
            gem = gemColor;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            body.localScale = Vector3.one * (rich ? 1.14f : 1f);
            Color dark = Color.Lerp(wood, Color.black, 0.42f), light = Color.Lerp(wood, Color.white, 0.14f), edge = Color.Lerp(metal, Color.black, 0.30f);
            Material gold = DropLook.Shiny(metal);

            // 箱身：上面比較寬的木箱，三排木板（中間那排淺一點），底下四隻腳
            Put(body, DropLook.Plate("chest_core", D * 2f - 0.06f, -W + 0.10f, 0.10f, -W + 0.02f, H, W - 0.02f, H, W - 0.10f, 0.10f), WorldBuilder.GetMaterial(dark), Vector3.zero, 0f);
            for (int i = 0; i < 3; i++)
            {
                float y0 = 0.12f + i * 0.195f, y1 = y0 + 0.175f, x0 = W - 0.085f + i * 0.026f, x1 = x0 + 0.024f;
                Put(body, DropLook.Plate("chest_board" + i, D * 2f, -x0, y0, -x1, y1, x1, y1, x0, y0), WorldBuilder.GetMaterial(i == 1 ? light : wood), Vector3.zero, 0f);
            }
            foreach (float x in new[] { -W + 0.16f, W - 0.16f }) foreach (float z in new[] { -D + 0.12f, D - 0.12f }) Ball(body, new Vector3(x, 0.07f, z), new Vector3(0.22f, 0.16f, 0.22f), gold);

            // 蓋子：圓弧形，合葉在後面（箱子自己的 -z）
            lid = new GameObject("Lid").transform;
            lid.SetParent(body, false);
            lid.localPosition = new Vector3(0f, H + 0.05f, -D);
            var dome = new GameObject("Dome").transform;
            dome.SetParent(lid, false);
            dome.localPosition = new Vector3(0f, 0f, D);
            for (int i = 0; i < 5; i++)   // 五片木板拼成的弧
            {
                float a0 = i * 36f + 1.6f, a1 = (i + 1) * 36f - 1.6f;
                Vector2 p = Arc(a0, 1f), q = Arc(a1, 1f), r = Arc(a1, 0.72f), s = Arc(a0, 0.72f);
                Put(dome, DropLook.Plate("chest_slat" + i, W * 2f - 0.04f, p.x, p.y, q.x, q.y, r.x, r.y, s.x, s.y), WorldBuilder.GetMaterial(i % 2 == 0 ? wood : light), Vector3.zero, 90f);
            }
            Put(dome, Half("chest_lidcore", 0.93f), WorldBuilder.GetMaterial(dark), Vector3.zero, 90f, new Vector3(1f, 1f, W * 2f - 0.10f));
            Put(dome, DropLook.Plate("chest_velvet", 0.02f, -W + 0.12f, -D + 0.10f, -W + 0.12f, D - 0.10f, W - 0.12f, D - 0.10f, W - 0.12f, -D + 0.10f), WorldBuilder.GetMaterial(new Color(0.50f, 0.10f, 0.16f)), new Vector3(0f, -0.012f, 0f), 0f, null, 90f);   // 蓋子裡面的紅絨布

            // 金屬包邊：兩邊（大的那個中間多一條），箱身一圈、蓋子一道弧
            foreach (float x in rich ? new[] { -0.62f, 0f, 0.62f } : new[] { -0.56f, 0.56f })
            {
                float w = x == 0f ? 0.13f : 0.17f;
                Put(body, DropLook.Plate("chest_strap" + (x == 0f ? "m" : ""), D * 2f + 0.07f, -w * 0.5f, 0.08f, -w * 0.5f, H + 0.01f, w * 0.5f, H + 0.01f, w * 0.5f, 0.08f), gold, new Vector3(x, 0f, 0f), 0f);
                Put(dome, Half("chest_arch", 1.075f), gold, new Vector3(x, 0f, 0f), 90f, new Vector3(1f, 1f, w));
                foreach (float y in new[] { 0.20f, 0.52f }) Ball(body, new Vector3(x, y, D + 0.04f), new Vector3(0.075f, 0.075f, 0.05f), DropLook.Shiny(edge));   // 鉚釘
                Vector2 n = Arc(50f, 1.09f);
                Ball(dome, new Vector3(x, n.y, -n.x), new Vector3(0.075f, 0.075f, 0.075f), DropLook.Shiny(edge));
            }
            // 箱口、蓋口的金邊，和四個角的包角
            Rim(body, new Vector3(0f, H + 0.005f, 0f), 0.075f, gold);
            Rim(dome, new Vector3(0f, 0.035f, 0f), 0.07f, gold);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) Put(body, DropLook.Plate("chest_corner", 0.17f, -0.085f, 0f, -0.085f, 0.17f, 0f, 0.23f, 0.085f, 0.17f, 0.085f, 0f), gold, new Vector3(x * (W - 0.10f), 0.10f, z * (D - 0.05f)), 0f);

            // 鎖：盾牌形的金屬片，中間一顆會發光的寶石，跟著蓋子一起掀開
            Put(dome, DropLook.Plate("chest_lock", 0.09f, -0.17f, 0.16f, -0.13f, 0.23f, 0.13f, 0.23f, 0.17f, 0.16f, 0.15f, -0.10f, 0f, -0.25f, -0.15f, -0.10f), gold, new Vector3(0f, 0f, D + 0.055f), 0f);
            Put(dome, DropLook.Plate("chest_lock2", 0.05f, -0.12f, 0.13f, -0.09f, 0.18f, 0.09f, 0.18f, 0.12f, 0.13f, 0.105f, -0.07f, 0f, -0.18f, -0.105f, -0.07f), DropLook.Shiny(edge), new Vector3(0f, 0f, D + 0.10f), 0f);
            Jewel(dome, new Vector3(0f, -0.13f, D + 0.12f), 0.30f, 0f);
            if (rich) for (int i = -1; i <= 1; i++) Jewel(dome, new Vector3(i * 0.20f, Arc(90f, 1.04f).y - 0.02f, 0f), i == 0 ? 0.30f : 0.20f, i * -22f);

            // 裡面：滿滿的金幣和幾顆寶石（蓋著的時候藏在蓋子裡）
            Put(body, DropLook.Plate("chest_inside", 0.02f, -W + 0.10f, -D + 0.09f, -W + 0.10f, D - 0.09f, W - 0.10f, D - 0.09f, W - 0.10f, -D + 0.09f), WorldBuilder.GetMaterial(new Color(0.16f, 0.08f, 0.06f)), new Vector3(0f, H + 0.03f, 0f), 0f, null, 90f);
            Material coin = DropLook.Shiny(new Color(1f, 0.80f, 0.26f)), coin2 = DropLook.Shiny(new Color(1f, 0.90f, 0.50f));
            Mesh disc = DropLook.Lathe("chest_coin", 14, false, 0f, 0f, 0.092f, 0f, 0.10f, 0.012f, 0.092f, 0.026f, 0.06f, 0.020f, 0f, 0.020f);
            Ball(body, new Vector3(0f, H + 0.01f, 0f), new Vector3(1.24f, 0.20f, 0.72f), coin);
            var rnd = new System.Random(7);
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.4f, r = Mathf.Sqrt((i + 0.5f) / 34f), x = Mathf.Cos(a) * r * 0.56f, z = Mathf.Sin(a) * r * 0.32f;
                var go = Put(body, disc, i % 3 == 0 ? coin2 : coin, new Vector3(x, H + 0.02f + 0.095f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)), z), 0f);
                go.localRotation = Quaternion.Euler(z * 60f + rnd.Next(-22, 22), rnd.Next(0, 360), -x * 40f + rnd.Next(-22, 22));
            }
            Color[] jewels = { gem, new Color(1f, 0.35f, 0.42f), new Color(0.45f, 1f, 0.62f), new Color(0.75f, 0.55f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                var j = Put(body, PowerFx.GemMesh, DropLook.Shiny(jewels[i]), new Vector3(-0.38f + i * 0.25f, H + 0.05f, (i % 2 == 0 ? 0.13f : -0.10f)), 0f, new Vector3(0.40f, 0.22f, 0.40f));
                j.localRotation = Quaternion.Euler(28f - i * 17f, i * 50f, 34f - i * 22f);
            }
        }

        /// <summary>蓋子的弧線：deg 0 = 前面，180 = 後面（x = 前後、y = 高）</summary>
        static Vector2 Arc(float deg, float k)
        {
            float a = (180f - deg) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a) * D * k, Mathf.Sin(a) * 0.44f * k + 0.02f);
        }

        /// <summary>半圓形的板子（厚 1，用縮放決定多厚）</summary>
        static Mesh Half(string name, float k)
        {
            const int N = 13;
            var p = new float[N * 2];
            for (int i = 0; i < N; i++) { Vector2 v = Arc(i * 180f / (N - 1), k); p[i * 2] = v.x; p[i * 2 + 1] = i == 0 || i == N - 1 ? 0f : v.y; }
            return DropLook.Plate(name, 1f, p);
        }

        static void Rim(Transform parent, Vector3 at, float h, Material mat)
        {
            float x = W + 0.015f, z = D + 0.015f, e = 0.075f;
            foreach (float s in new[] { -1f, 1f })
            {
                Put(parent, DropLook.Plate("chest_rim_x", e, -1f, -0.5f, -1f, 0.5f, 1f, 0.5f, 1f, -0.5f), mat, at + new Vector3(0f, 0f, s * (z - e * 0.5f)), 0f, new Vector3(x, h, 1f));
                Put(parent, DropLook.Plate("chest_rim_x", e, -1f, -0.5f, -1f, 0.5f, 1f, 0.5f, 1f, -0.5f), mat, at + new Vector3(s * (x - e * 0.5f), 0f, 0f), 90f, new Vector3(z, h, 1f));
            }
        }

        void Jewel(Transform parent, Vector3 at, float size, float lean)
        {
            var own = new GameObject("Jewel").AddComponent<FxOwnMat>();
            own.transform.SetParent(parent, false);
            own.transform.localPosition = at;
            own.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
            own.mat = PowerFx.Mat(3, gem, PowerFx.Hot(gem));
            PowerFx.Add(own.transform, PowerFx.GemMesh, own.mat, Vector3.zero, Quaternion.identity, new Vector3(size * 1.5f, size, size * 1.1f));
        }

        static Transform Put(Transform parent, Mesh mesh, Material mat, Vector3 at, float yaw, Vector3? scale = null, float pitch = 0f)
        {
            var r = PowerFx.Add(parent, mesh, mat, at, Quaternion.Euler(pitch, yaw, 0f), scale ?? Vector3.one);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            return r.transform;
        }

        static void Ball(Transform parent, Vector3 at, Vector3 size, Material mat)
        {
            WorldBuilder.Part(PrimitiveType.Sphere, parent, at, size, Color.white).GetComponent<Renderer>().sharedMaterial = mat;
        }

        // ───────────────────────── 光、打開 ─────────────────────────

        /// <summary>還沒打開：腳下淡淡的光圈、慢慢飄起來的亮點，遠遠就看得到</summary>
        void Wait()
        {
            wait = new GameObject("ChestGlow");
            wait.transform.SetParent(transform.parent, false);
            wait.transform.position = transform.position;
            var z = FxZone.Circle(wait.transform, transform.position, 1.75f, gem, PowerFx.Hot(gem), 0f);
            z.K = 1f; z.Alpha(pale ? 0.26f : 0.55f);
            var ps = SkillFx.Sparkle(wait.transform, PowerFx.Hot(gem), 0.8f, 7f, 0.13f);
            ps.transform.localPosition = Vector3.up * 0.8f;
        }

        public void Open()
        {
            if (t >= 0f) return;
            t = 0f;
            if (wait != null) Destroy(wait);
            Vector3 at = transform.position;
            Color gold = new Color(1f, 0.82f, 0.36f);
            SkillFx.Shockwave(at, gold, 0.4f, 2.8f, 0.5f);
            SkillFx.Flash(at + Vector3.up * 1.4f, gold, 7f, 2.6f, 0.9f);
        }

        void Update()
        {
            if (t < 0f) return;
            float old = t;
            t += Time.deltaTime;
            if (old > 2f) return;
            // 先震一下、往下壓，再「啵」地彈開，蓋子晃兩下停住
            body.localPosition = new Vector3(t < 0.22f ? Mathf.Sin(t * 95f) * 0.03f : 0f, 0f, 0f);
            float u = Mathf.Clamp01((t - 0.22f) / 0.75f);
            Swing(1f - Mathf.Pow(1f - u, 3f) * Mathf.Cos(u * 9.5f));
            if (old < 0.22f && t >= 0.22f)
            {
                Vector3 up = transform.position + Vector3.up * 0.9f;
                Color gold = new Color(1f, 0.84f, 0.40f);
                SkillFx.Burst(up, gold, 34, 5.5f, 0.22f, 0.9f, 2f);
                SkillFx.Burst(up, PowerFx.Hot(gem), 16, 3.4f, 0.16f, 1.1f, -0.4f);
                SkillFx.Glow(up, gold, 0.8f, 3.6f, 0.7f);
                PowerFx.Aura(transform.position + Vector3.up * 0.7f, gold, 0.45f, 0.75f, 2.4f, 1.3f);
                FxPillar.Spawn(transform.position + Vector3.up * 0.6f, new Color(1f, 0.80f, 0.38f, 0.55f), 1.5f, 5f, 1.4f);
            }
        }

        void Swing(float k)
        {
            Angle = 112f * k;
            lid.localRotation = Quaternion.Euler(-Angle, 0f, 0f);
        }
    }
}
