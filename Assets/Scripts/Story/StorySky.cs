using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 星辰祭那一晚的東西（第 31 批）：會飛的燈籠、流星雨、天空的裂縫、藍色的星星、隕石坑、紙月亮。
    /// 都是程式做的形狀和光，石頭用原本就有的 Meshy 模型。
    /// </summary>
    public static class StorySky
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        public static readonly Color Blue = new Color(0.50f, 0.80f, 1f), Pale = new Color(0.92f, 0.98f, 1f);

        /// <summary>轉一圈的形狀，每一層一個顏色（會發光的紙、星星）。p = 半徑、高度……由下往上</summary>
        static Mesh Shade(string name, int seg, float[] p, Color[] c, float wave = 0f)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            int rows = p.Length / 2;
            var v = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j < rows; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg, rib = 1f - wave * Mathf.Abs(Mathf.Sin(a * 4f));     // 紙燈籠的竹骨：一瓣一瓣
                    v.Add(new Vector3(Mathf.Cos(a) * p[j * 2] * rib, p[j * 2 + 1], Mathf.Sin(a) * p[j * 2] * rib));
                    col.Add(c[j] * (1f - wave * 1.6f * Mathf.Abs(Mathf.Sin(a * 4f)))); uv.Add(new Vector2(0.5f, 0.5f));
                    if (j == 0 || i == 0) continue;
                    int n = j * (seg + 1) + i, d = n - seg - 1;
                    tri.AddRange(new[] { n, d, d - 1, n, d - 1, n - 1 });
                }
            for (int i = 0; i < col.Count; i++) { var q = col[i]; q.a = c[i / (seg + 1)].a; col[i] = q; }
            m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return meshes[name] = m;
        }

        static Transform Lit(string name, Transform parent, Mesh mesh, bool add)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = SkillFx.Mat(Texture2D.whiteTexture, add);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        /// <summary>一團柔和的光，永遠面向鏡頭</summary>
        public static SpriteRenderer Halo(Transform parent, Vector3 at, float size, Color c)
        {
            var go = new GameObject("Halo"); go.transform.SetParent(parent, false); go.transform.localPosition = at;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = AmbientFx.SoftDotSprite; r.sharedMaterial = SkillFx.Mat(r.sprite.texture, true); r.color = c;
            float w = Mathf.Max(0.01f, r.sprite.bounds.size.x); go.transform.localScale = Vector3.one * (size / w);
            go.AddComponent<FaceCamera>();
            return r;
        }

        // ───────────────────────── 燈籠 ─────────────────────────

        /// <summary>一盞紙燈籠，裡面有火光</summary>
        public static Transform Lantern(Transform parent, Vector3 at, float size)
        {
            var root = new GameObject("PaperLantern").transform; root.SetParent(parent, false); root.position = at; root.localScale = Vector3.one * size;
            Color low = new Color(1f, 0.93f, 0.66f, 1f), mid = new Color(1f, 0.74f, 0.36f, 1f), top = new Color(0.90f, 0.42f, 0.20f, 1f), rim = new Color(0.42f, 0.22f, 0.12f, 1f);
            Lit("Paper", root, Shade("lantern", 32, new[] { 0.20f, 0f, 0.21f, 0.03f, 0.29f, 0.10f, 0.36f, 0.24f, 0.38f, 0.42f, 0.35f, 0.62f, 0.27f, 0.76f, 0.14f, 0.83f, 0f, 0.85f }, new[] { rim, low, low, low, mid, mid, top, top, top }, 0.07f), false);
            Halo(root, new Vector3(0f, 0.34f, 0f), 2.3f, new Color(1f, 0.62f, 0.26f, 0.55f));
            return root;
        }

        /// <summary>很多燈籠從廣場飛上去；第一盞是艾倫的，最低的那一盞是瑪莎婆婆的</summary>
        public static FloatUp[] Release(Vector3 center, Vector3 mine, Vector3 granny, int n)
        {
            var l = new List<FloatUp>();
            var rng = new System.Random(31);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 3f + (float)rng.NextDouble() * 11f;
                Vector3 at = i == 0 ? mine : i == 1 ? granny : center + new Vector3(Mathf.Cos(a) * d, 1.4f + (float)rng.NextDouble(), Mathf.Sin(a) * d);
                var f = Lantern(null, at, i < 2 ? 0.95f : 0.8f + (float)rng.NextDouble() * 0.35f).gameObject.AddComponent<FloatUp>();
                f.speed = i == 1 ? 0.55f : i == 0 ? 0.95f : 0.8f + (float)rng.NextDouble() * 0.75f; f.phase = (float)rng.NextDouble() * 9f; f.delay = i < 2 ? 0f : 0.4f + (float)rng.NextDouble() * 5.5f;
                l.Add(f);
            }
            return l.ToArray();
        }

        // ───────────────────────── 紙月亮 ─────────────────────────

        /// <summary>孩子們舉著的紙月亮：一根竹竿，上面一個月亮</summary>
        public static Transform PaperMoon(Vector3 at, Color c)
        {
            var root = new GameObject("PaperMoon").transform; root.position = at;
            var stick = WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.55f, 0f), new Vector3(0.045f, 0.62f, 0.045f), new Color(0.52f, 0.38f, 0.22f)); stick.name = "Stick";
            var ball = new GameObject("Moon").transform; ball.SetParent(root, false); ball.localPosition = new Vector3(0f, 1.55f, 0f);
var body = WorldBuilder.Part(PrimitiveType.Sphere, ball, Vector3.zero, Vector3.one * 0.88f, Color.Lerp(c, Color.white, 0.12f)); body.name = "Paper";
            Vector3[] dent = { new Vector3(-0.32f, 0.38f, -0.86f), new Vector3(0.42f, 0.02f, -0.90f), new Vector3(-0.18f, -0.42f, -0.88f), new Vector3(0.20f, 0.66f, -0.72f), new Vector3(-0.72f, -0.08f, -0.69f), new Vector3(0.62f, -0.52f, -0.58f) };
            for (int i = 0; i < dent.Length; i++)      // 孩子們用顏料畫的坑
            {
                Vector3 d = dent[i].normalized; float w = 0.20f - i * 0.018f;
                var pit = WorldBuilder.Part(PrimitiveType.Sphere, ball, d * 0.425f, new Vector3(w, w, 0.05f), c * 0.72f); pit.name = "Dent"; pit.transform.localRotation = Quaternion.LookRotation(d);
            }
            Halo(ball, Vector3.zero, 2.1f, new Color(c.r, c.g, c.b, 0.42f));
            return root;
        }

        // ───────────────────────── 天空 ─────────────────────────

        static LineRenderer Line(Transform parent, Color a, Color b, float w0, float w1)
        {
            var go = new GameObject("SkyLine"); go.transform.SetParent(parent, false);
            var l = go.AddComponent<LineRenderer>(); l.sharedMaterial = SkillFx.Mat(Texture2D.whiteTexture, true); l.useWorldSpace = true; l.numCapVertices = 4;
            l.startColor = a; l.endColor = b; l.startWidth = w0; l.endWidth = w1;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        /// <summary>一顆流星從 a 飛到 b；big = 掉下來的那顆藍色星星</summary>
        public static Meteor Fall(Vector3 a, Vector3 b, float sec, Color c, float size)
        {
            var go = new GameObject("Meteor"); var m = go.AddComponent<Meteor>();
            m.a = a; m.b = b; m.time = sec; m.size = size;
            m.tail = Line(go.transform, new Color(c.r, c.g, c.b, 0f), new Color(c.r, c.g, c.b, 0.85f), 0.02f * size, 0.62f * size);
            m.core = Line(go.transform, new Color(1f, 1f, 1f, 0f), Color.white, 0.01f * size, 0.24f * size);
            m.head = Halo(go.transform, Vector3.zero, 5.5f * size, new Color(c.r, c.g, c.b, 0.9f));
            m.dot = Halo(go.transform, Vector3.zero, 1.9f * size, Color.white);
            return m;
        }

        /// <summary>天空裂開的那道縫：從 at 開始往兩邊爬開</summary>
        public static SkyCrack Crack(Vector3 at, Vector3 right, float size)
        {
            var go = new GameObject("SkyCrack"); var k = go.AddComponent<SkyCrack>();
            var rng = new System.Random(7);
            Vector3 up = Vector3.up;
            System.Func<Vector2, Vector3> w = q => at + (right * q.x + up * q.y) * size;
            var main = new List<Vector2>();
            float y = 1f;
            for (int i = 0; i <= 15; i++) { float t = i / 15f; main.Add(new Vector2(Mathf.Lerp(-0.34f, 0.42f, t) + ((float)rng.NextDouble() - 0.5f) * 0.16f, Mathf.Lerp(1f, -0.85f, t))); }
            System.Action<List<Vector2>, float, float> add = (pts, wide, from) =>
            {
                var world = new Vector3[pts.Count]; for (int i = 0; i < pts.Count; i++) world[i] = w(pts[i]);
                k.parts.Add(new SkyCrack.Part { pts = world, from = from, wide = wide * size, glow = Line(go.transform, new Color(0.30f, 0.62f, 1f, 0.30f), new Color(0.30f, 0.62f, 1f, 0.30f), 1f, 1f), core = Line(go.transform, Pale, Pale, 1f, 1f) });
            };
            add(main, 0.075f, 0f);
            for (int b = 0; b < 7; b++)
            {
                int i = 2 + b * 2 > 13 ? 13 : 2 + b * 2; float side = b % 2 == 0 ? 1f : -1f; var pts = new List<Vector2> { main[i] }; Vector2 q = main[i];
                int n = 3 + rng.Next(4);
                for (int j = 0; j < n; j++) { q += new Vector2(side * (0.09f + (float)rng.NextDouble() * 0.10f), ((float)rng.NextDouble() - 0.62f) * 0.17f); pts.Add(q); }
                add(pts, 0.034f, i / 15f * 0.7f);
            }
            k.halo = Halo(go.transform, at, 3.4f * size, new Color(0.30f, 0.60f, 1f, 0.35f)); k.halo.transform.position = at;
            return k;
        }

        // ───────────────────────── 隕石坑 ─────────────────────────

        public static readonly Vector3 CraterAt = new Vector3(45.5f, 0f, 3f);
        static GameObject Rock(string model, Transform root, Vector3 at, float h, float yaw, Color tint)
        {
            var go = MeshyProps.Spawn(model, root, at, yaw, new Vector3(0f, h, 0f), false);
            if (go != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) foreach (var m in r.materials) m.color = tint;
            return go;
        }

        static Transform Decal(Transform root, Vector3 at, float size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>());
            go.name = "Burn"; go.transform.SetParent(root, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); go.transform.localScale = Vector3.one * size;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = SkillFx.Mat(AmbientFx.SoftDot, false); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = go.GetComponent<MeshFilter>().mesh; m.colors = new[] { c, c, c, c };
            return go.transform;
        }

        /// <summary>隕石坑：外面一圈翻起來的石頭還在冒煙，正中間的草是綠的</summary>
        public static GameObject Crater()
        {
            var root = new GameObject("Crater").transform;
            Vector3 c = CraterAt;
            Decal(root, c + Vector3.up * 0.03f, 17f, new Color(0.10f, 0.07f, 0.06f, 0.95f));
            Decal(root, c + Vector3.up * 0.04f, 11f, new Color(0.05f, 0.05f, 0.09f, 0.95f));
            Decal(root, c + Vector3.up * 0.05f, 7.6f, new Color(0.30f, 0.48f, 0.20f, 1f));                      // 沒有燒到的草地
            Decal(root, c + Vector3.up * 0.055f, 5.4f, new Color(0.38f, 0.58f, 0.26f, 1f));
            var rng = new System.Random(45);
            for (int i = 0; i < 22; i++)
            {
                float a = i * Mathf.PI * 2f / 22f + ((float)rng.NextDouble() - 0.5f) * 0.12f, d = 5.6f + (float)rng.NextDouble() * 1.1f, k = (float)rng.NextDouble();
                Vector3 at = c + new Vector3(Mathf.Cos(a) * d, -0.16f, Mathf.Sin(a) * d * 0.92f);
                bool road = Mathf.Abs(at.z - c.z) < 2.2f;                                                      // 路的兩頭留著，走得進去
                Rock(k < 0.5f ? "rock_cluster" : "rock_boulder", root, at, road ? 0.28f + k * 0.15f : 1.0f + k * 0.9f, k * 700f, Color.Lerp(new Color(0.42f, 0.36f, 0.38f), new Color(0.66f, 0.56f, 0.54f), k));
                if (!road) Obstacles.AddCircle(at.x, at.z, 0.7f);
            }
// 從正中間往外裂開的地面，裂縫裡還有藍色的光
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f + (float)rng.NextDouble() * 0.3f, d = 2.3f; int n = 7; var pts = new Vector3[n];
                for (int j = 0; j < n; j++) { pts[j] = c + new Vector3(Mathf.Cos(a) * d, 0.09f, Mathf.Sin(a) * d * 0.92f); a += ((float)rng.NextDouble() - 0.5f) * 0.30f; d += 0.42f + (float)rng.NextDouble() * 0.22f; }
                for (int k = 0; k < 2; k++)
                {
                    var l = Line(root, k == 0 ? new Color(0.20f, 0.50f, 1f, 0.34f) : new Color(0.75f, 0.93f, 1f, 0.95f), new Color(0.20f, 0.50f, 1f, 0f), k == 0 ? 0.42f : 0.10f, 0.03f);
                    l.alignment = LineAlignment.TransformZ; l.transform.rotation = Quaternion.Euler(90f, 0f, 0f); l.positionCount = n; l.SetPositions(pts);
                }
            }
            for (int i = 0; i < 7; i++)      // 星星的碎片
            {
                float a = i * 0.9f + 0.5f, d = 4.4f + (i % 3) * 0.5f; if (Mathf.Abs(Mathf.Sin(a)) < 0.35f) continue;
                Vector3 at = c + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d * 0.92f);
                Shards(root, at, 0.55f + (i % 3) * 0.22f, 5, 60 + i, new Color(0.36f, 0.70f, 1f)); Halo(root, at + Vector3.up * 0.5f, 2.2f, new Color(0.30f, 0.60f, 1f, 0.32f));
            }            for (int i = 0; i < 26; i++)     // 沒有燒到的草和花
            {
                float a = i * 2.4f, d = 0.75f + Mathf.Sqrt(i / 26f) * 1.55f;
                TownLook.Tuft(root, c + new Vector3(Mathf.Cos(a) * d * 1.15f, 0f, Mathf.Sin(a) * d), i % 3 == 0 ? new Color(0.62f, 0.82f, 1f) : i % 3 == 1 ? new Color(1f, 0.95f, 0.80f) : new Color(1f, 0.70f, 0.80f), 300 + i);
            }
            for (int i = 0; i < 7; i++) Smoke(root, c + new Vector3(Mathf.Cos(i * 0.9f + 0.4f) * 5.4f, 0.3f, Mathf.Sin(i * 0.9f + 0.4f) * 4.8f));
            var li = new GameObject("CraterLight").AddComponent<Light>(); li.transform.SetParent(root, false); li.transform.position = c + new Vector3(-0.6f, 3.4f, 1.6f); li.type = LightType.Point; li.color = new Color(0.72f, 0.88f, 1f); li.range = 15f; li.intensity = 1.15f; li.shadows = LightShadows.None;
            var drift = new GameObject("Motes"); drift.transform.SetParent(root, false); drift.transform.position = c + Vector3.up * 0.2f;
            var p = drift.AddComponent<ParticleSystem>(); p.Stop();
            var mn = p.main; mn.startLifetime = 4.5f; mn.startSpeed = 0f; mn.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f); mn.startColor = new Color(0.62f, 0.86f, 1f, 0.9f); mn.maxParticles = 90; mn.prewarm = true; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.gravityModifier = -0.03f;
            var em = p.emission; em.rateOverTime = 13f; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 3.6f; sh.rotation = new Vector3(90f, 0f, 0f);
            Fade(p); var rr = drift.GetComponent<ParticleSystemRenderer>(); rr.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true); p.Play();
            return root.gameObject;
        }

        static void Fade(ParticleSystem p)
        {
            var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = g;
        }

        /// <summary>慢慢往上飄的煙；dark = 格拉姆的黑霧</summary>
        public static ParticleSystem Smoke(Transform root, Vector3 at, bool dark = false)
        {
            var go = new GameObject(dark ? "BlackFog" : "Smoke"); go.transform.SetParent(root, false); go.transform.position = at;
            var p = go.AddComponent<ParticleSystem>(); p.Stop();
            var m = p.main; m.startLifetime = dark ? 2.2f : 3.6f; m.startSpeed = dark ? 0.4f : 0.55f; m.startSize = dark ? new ParticleSystem.MinMaxCurve(1.8f, 3.4f) : new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            m.startColor = dark ? new Color(0.03f, 0.03f, 0.09f, 0.62f) : new Color(0.55f, 0.55f, 0.62f, 0.30f); m.maxParticles = dark ? 160 : 30; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = dark ? -0.01f : -0.03f; m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var e = p.emission; e.rateOverTime = dark ? 46f : 3.2f;
            var s = p.shape; s.shapeType = dark ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone; s.radius = dark ? 1.7f : 0.25f; if (!dark) { s.angle = 8f; s.rotation = new Vector3(-90f, 0f, 0f); }
            Fade(p); if (dark) { s.scale = new Vector3(1f, 0.25f, 1f); m.startRotation = 0f; }
            var r = go.GetComponent<ParticleSystemRenderer>(); if (dark) r.pivot = new Vector3(0f, 0.42f, 0f); r.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, false); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
            return p;
        }

        // ───────────────────────── 藍黑色的水晶 ─────────────────────────

        /// <summary>掛在骨頭上的星星印記（左手背）</summary>
        public static Transform StarMark(Transform body)
        {
            Transform hand = body; foreach (var x in body.GetComponentsInChildren<Transform>()) if (x.name.EndsWith("LeftHand")) hand = x;
            var root = new GameObject("StarMark").transform; root.position = hand == body ? body.position + Vector3.up : hand.position; root.SetParent(hand, true);
            var glow = Halo(root, Vector3.zero, 0.2f, new Color(0.45f, 0.78f, 1f, 0.95f)); glow.gameObject.AddComponent<Beat>().size = 1.5f;
            for (int i = 0; i < 4; i++)      // 四道光芒
            {
                var l = Lit("Ray", root, Shade("ray31", 8, new[] { 0f, -1f, 0.09f, 0f, 0f, 1f }, new[] { new Color(0.5f, 0.85f, 1f, 1f), Color.white, new Color(0.5f, 0.85f, 1f, 1f) }), true);
                l.gameObject.AddComponent<StarRay>().turn = i * 45f; l.localScale = Vector3.one * (i % 2 == 0 ? 0.40f : 0.22f);
            }
            return root;
        }

        /// <summary>一叢尖尖的水晶，長在 parent 上（從地上刺出來的、結尾的水晶）</summary>
        public static Transform Shards(Transform parent, Vector3 at, float size, int n, int seed, Color c)
        {
            var root = new GameObject("Shards").transform; root.SetParent(parent, false); root.localPosition = at;
            var rng = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f + (float)rng.NextDouble() * 40f, lean = i == 0 ? 6f : 20f + (float)rng.NextDouble() * 26f, h = size * (i == 0 ? 1.3f : 0.5f + (float)rng.NextDouble() * 0.5f);
                Shard(root, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, i == 0 ? 0f : size * 0.10f), Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(lean, 0f, 0f), h, seed + i, c);
            }
            return root;
        }

        /// <summary>一根水晶：六面、尖端是斜的、微微彎。根部是暗色，越往尖端越亮，才像從裡面長出來</summary>
        public static Transform Shard(Transform parent, Vector3 at, Quaternion turn, float h, int seed, Color c)
        {
            var go = new GameObject("Shard"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = turn;
            float w = 0.85f + Mathf.Abs(seed * 37 % 10) * 0.035f; go.transform.localScale = new Vector3(h * w, h, h * w);
            go.AddComponent<MeshFilter>().sharedMesh = ShardMesh(Mathf.Abs(seed) % 4); go.AddComponent<MeshRenderer>().sharedMaterial = ShardMat(c);
            return go.transform;
        }

        static Mesh ShardMesh(int kind)
        {
            Mesh m; string name = "crystal31_" + kind;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            var rng = new System.Random(kind * 71 + 5); const int N = 6;
            float[] rad = { 0.10f, 0.14f, 0.155f, 0.115f }, high = { -0.22f, 0.12f, 0.52f, 0.76f };
            var ring = new Vector3[rad.Length, N]; float bend = 0.05f + 0.03f * kind; var fat = new float[N]; for (int i = 0; i < N; i++) fat[i] = 0.82f + (float)rng.NextDouble() * 0.36f;
            for (int j = 0; j < rad.Length; j++) for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, y = high[j] + (j == 3 ? ((float)rng.NextDouble() - 0.5f) * 0.18f : 0f);
                ring[j, i] = new Vector3(Mathf.Cos(a) * rad[j] * fat[i], y, Mathf.Sin(a) * rad[j] * fat[i] + bend * y * y);
            }
            Vector3 tip = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.07f, 1f, bend + 0.02f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            System.Action<Vector3, Vector3, Vector3> face = (p, q, s) => { foreach (var x in new[] { p, q, s }) { tri.Add(v.Count); v.Add(x); uv.Add(new Vector2(0.5f, Mathf.Clamp(x.y, 0.02f, 0.98f))); } };
            for (int i = 0; i < N; i++)
            {
                int k = (i + 1) % N;
                for (int j = 0; j < rad.Length - 1; j++) { face(ring[j, i], ring[j + 1, i], ring[j + 1, k]); face(ring[j, i], ring[j + 1, k], ring[j, k]); }
                face(ring[rad.Length - 1, i], tip, ring[rad.Length - 1, k]);
            }
            m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return meshes[name] = m;
        }

        static readonly Dictionary<Color, Material> shardMats = new Dictionary<Color, Material>();
        static Material ShardMat(Color c)
        {
            Material m;
            if (shardMats.TryGetValue(c, out m) && m != null) return m;
            var t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color low = Color.Lerp(c, Color.black, 0.62f), high = Color.Lerp(c, new Color(0.42f, 0.74f, 1f), 0.62f), end = Color.Lerp(c, new Color(0.86f, 0.96f, 1f), 0.86f);
            for (int i = 0; i < 32; i++) { float y = i / 31f; Color q = y < 0.35f ? Color.Lerp(low, c, y / 0.35f) : y < 0.8f ? Color.Lerp(c, high, (y - 0.35f) / 0.45f) : Color.Lerp(high, end, (y - 0.8f) / 0.2f); q.a = 1f; t.SetPixel(0, i, q); }
            t.Apply();
            m = WorldBuilder.NewMaterial(); m.mainTexture = t; m.color = Color.white; m.SetFloat("_Glossiness", 0.78f);
            return shardMats[c] = m;
        }
    }
    /// <summary>印記的光芒：面向鏡頭，轉到自己的角度</summary>
    public class StarRay : MonoBehaviour { public float turn; float t, k; void LateUpdate() { if (k == 0f) k = transform.localScale.x; t += Time.deltaTime; if (Camera.main != null) transform.rotation = Camera.main.transform.rotation * Quaternion.Euler(0f, 0f, turn); float v = Mathf.Clamp01(t / 1.6f) * (0.85f + 0.15f * Mathf.Sin(t * 3.4f)); transform.localScale = new Vector3(k, k * v, k); } }

    /// <summary>永遠面向鏡頭</summary>
    public class FaceCamera : MonoBehaviour { void LateUpdate() { if (Camera.main != null) transform.rotation = Camera.main.transform.rotation; } }

    /// <summary>慢慢飛上天的燈籠：左右飄，越高越小聲……飛到很高就不見</summary>
    public class FloatUp : MonoBehaviour
    {
        public float speed = 1f, phase, delay;
        float t; Vector3 from;
        void Start() { from = transform.position; }
        void Update()
        {
            t += Time.deltaTime;
            float u = Mathf.Max(0f, t - delay), rise = u < 1.5f ? u * u / 3f : u - 0.75f;
            transform.position = from + new Vector3(Mathf.Sin(u * 0.5f + phase) * 0.6f + u * 0.10f, rise * speed + Mathf.Sin(t * 1.3f + phase) * 0.06f, Mathf.Cos(u * 0.37f + phase) * 0.4f);
            transform.rotation = Quaternion.Euler(Mathf.Sin(t * 0.9f + phase) * 4f, t * 9f, Mathf.Cos(t * 0.8f + phase) * 4f);
            if (transform.position.y > 60f) Destroy(gameObject);
        }
    }

    /// <summary>流星：頭很亮，後面一條慢慢淡掉的光</summary>
    public class Meteor : MonoBehaviour
    {
        public Vector3 a, b; public float time = 1f, size = 1f;
        public LineRenderer tail, core; public SpriteRenderer head, dot;
        public bool Landed { get { return t >= time; } }
        float t;
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time), left = Mathf.Clamp01((t - time) / 0.8f);
            Vector3 p = Vector3.Lerp(a, b, k), q = Vector3.Lerp(a, b, Mathf.Max(k - 0.34f, left * 1.01f - 0.01f));
            tail.positionCount = core.positionCount = 2; tail.SetPosition(0, q); tail.SetPosition(1, p); core.SetPosition(0, Vector3.Lerp(q, p, 0.4f)); core.SetPosition(1, p);
            float fade = Mathf.Clamp01(t / 0.15f) * (1f - left);
            head.transform.position = dot.transform.position = p;
            Dim(head, 0.9f * fade * (1f - left)); Dim(dot, fade * (1f - left));
            if (left >= 1f) Destroy(gameObject);
        }
        static void Dim(SpriteRenderer r, float v) { var c = r.color; c.a = v; r.color = c; }
    }

    /// <summary>天空的裂縫：一節一節爬開，裂開以後一直微微亮著</summary>
    public class SkyCrack : MonoBehaviour
    {
        public class Part { public Vector3[] pts; public float from, wide; public LineRenderer glow, core; }
        public readonly List<Part> parts = new List<Part>();
        public SpriteRenderer halo;
        public bool still;       // 一出現就是裂好的樣子
        float t;
        void Update()
        {
            t += Time.deltaTime;
            float open = still ? 1.4f : t / 1.1f, beat = 0.86f + 0.14f * Mathf.Sin(Time.time * 2.1f), hot = still ? 0f : Mathf.Clamp01(1.6f - t);
            foreach (var p in parts)
            {
                float k = Mathf.Clamp01((open - p.from) / 0.75f); int n = p.pts.Length; float at = k * (n - 1); int whole = Mathf.FloorToInt(at);
                int count = k <= 0f ? 0 : Mathf.Min(n, whole + 2);
                p.glow.positionCount = p.core.positionCount = count;
                for (int i = 0; i < count; i++) { Vector3 q = i <= whole ? p.pts[i] : Vector3.Lerp(p.pts[whole], p.pts[Mathf.Min(n - 1, whole + 1)], at - whole); p.glow.SetPosition(i, q); p.core.SetPosition(i, q); }
                float w = p.wide * beat * (1f + hot);
                p.core.startWidth = w * 0.9f; p.core.endWidth = w * 0.10f; p.glow.startWidth = w * 4.2f; p.glow.endWidth = w * 0.8f;
            }
            var c = halo.color; c.a = Mathf.Clamp01(open) * (0.26f * beat + hot * 0.5f); halo.color = c;
        }
    }
}
