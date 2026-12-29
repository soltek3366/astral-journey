using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 空氣感粒子：斜向光束、浮塵（夜晚變螢火蟲）、落葉、噴泉水花、煙囪的煙。
    /// 貼圖都用程式產生；材質用 MagicVfx shader（半透明或疊加發光），找不到就整個跳過。
    /// </summary>
    public class AmbientFx : MonoBehaviour
    {
        // ── 共用貼圖與材質（TownLights 也會用） ──
        static Texture2D softDot, leaf, shaft;
        static Sprite softDotSprite, shaftSprite;
        static Shader shader;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Texture2D SoftDot { get { if (softDot == null) softDot = MakeSoftDot(); return softDot; } }
        static Texture2D Leaf { get { if (leaf == null) leaf = MakeLeaf(); return leaf; } }
        static Texture2D Shaft { get { if (shaft == null) shaft = MakeShaft(); return shaft; } }

        public static Sprite SoftDotSprite
        {
            get
            {
                if (softDotSprite == null) softDotSprite = Sprite.Create(SoftDot, new Rect(0, 0, SoftDot.width, SoftDot.height), new Vector2(0.5f, 0.5f), SoftDot.width);
                return softDotSprite;
            }
        }

        static Sprite ShaftSprite
        {
            get
            {
                if (shaftSprite == null) shaftSprite = Sprite.Create(Shaft, new Rect(0, 0, Shaft.width, Shaft.height), new Vector2(0.5f, 0.5f), Shaft.width);   // 1 × 4 公尺
                return shaftSprite;
            }
        }

        /// <summary>某張貼圖的材質（additive = 疊加發光）；沒有 MagicVfx shader 時回傳 null</summary>
        public static Material Mat(Texture2D tex, bool additive)
        {
            string key = tex.name + (additive ? "+" : "");
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            if (shader == null) shader = Resources.Load<Shader>("MagicVfx");
            if (shader == null || !shader.isSupported) { Debug.LogWarning("[Ambient] 找不到 MagicVfx shader，不顯示空氣粒子和夜晚燈光"); return null; }
            m = new Material(shader) { name = "Ambient " + key, mainTexture = tex };
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mats[key] = m;
            return m;
        }

        // ── 這張地圖的效果 ──
        Transform follow;
        ParticleSystem dust, leaves;
        readonly List<SpriteRenderer> shafts = new List<SpriteRenderer>();
        readonly List<float> shaftPhase = new List<float>();
        Vector3 sunAxis;

        public static void Create(Transform world, MapDef map, Transform player)
        {
            if (Mat(SoftDot, true) == null) return;
            var fx = new GameObject("AmbientFx").AddComponent<AmbientFx>();
            fx.transform.SetParent(world, false);
            fx.follow = player;
            fx.sunAxis = -(Quaternion.Euler(WorldBuilder.SunEuler) * Vector3.forward);   // 往太陽的方向
            fx.BuildShafts(map.seed);
            fx.BuildDust();
            fx.BuildLeaves(map.town ? 1.2f : StageDecor.Bare ? 0f : 3f);
            if (map.town || map.id == StoryScene.Village) fx.BuildFountain();
            foreach (var c in TownLights.Chimneys) fx.BuildSmoke(c);
        }

        void LateUpdate()
        {
            float night = DayCycle.Night;
            if (follow != null)
            {
                dust.transform.position = follow.position;
                leaves.transform.position = follow.position + Vector3.up * (Rooms.Here(follow.position) ? -200f : 10f);   // 屋子裡沒有落葉
            }
            // 白天浮塵 → 夜晚螢火蟲
            var dm = dust.main;
            dm.startColor = Color.Lerp(new Color(1f, 0.95f, 0.8f, 0.55f), new Color(0.80f, 1f, 0.45f, 0.95f), night);
            dm.startSize = new ParticleSystem.MinMaxCurve(Mathf.Lerp(0.05f, 0.12f, night), Mathf.Lerp(0.12f, 0.22f, night));

            // 光束：沿陽光方向、面向鏡頭，慢慢呼吸；夜晚消失、黃昏偏金色
            var cam = Camera.main;
            float day = 1f - night;
            for (int i = 0; i < shafts.Count; i++)
            {
                var sr = shafts[i];
                sr.enabled = day > 0.01f;
                if (!sr.enabled || cam == null) continue;
                Vector3 f = cam.transform.position - sr.transform.position;
                f -= sunAxis * Vector3.Dot(f, sunAxis);
                if (f.sqrMagnitude > 0.001f) sr.transform.rotation = Quaternion.LookRotation(f.normalized, sunAxis);
                var c = DayCycle.SunColor * new Color(1f, 0.95f, 0.8f);
                // 離鏡頭 8 公尺內看不到、16 公尺外正常（f = 鏡頭到光束中心線的垂直距離），避免鏡頭前出現一大條白光
                float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 16f, f.magnitude));
                c.a = day * near * (0.18f + 0.07f * Mathf.Sin(Time.time * 0.35f + shaftPhase[i]));
                sr.color = c;
            }
        }

        void BuildShafts(int seed)
        {
            var rng = new System.Random(seed + 4242);
            var mat = Mat(Shaft, true);
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject("LightShaft");
                go.transform.SetParent(transform, false);
                float w = 3f + (float)rng.NextDouble() * 3f, len = 18f + (float)rng.NextDouble() * 8f;
                Vector3 ground = new Vector3(rng.Next(-55, 56), 0f, rng.Next(-55, 56));
                go.transform.position = ground + sunAxis * (len * 0.5f - 1f);
                go.transform.localScale = new Vector3(w, len / 4f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ShaftSprite;
                sr.sharedMaterial = mat;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;
                shafts.Add(sr);
                shaftPhase.Add((float)rng.NextDouble() * 10f);
            }
        }

        void BuildDust()
        {
            dust = NewSystem("Dust", follow.position, Mat(SoftDot, true), 400);
            var m = dust.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            var e = dust.emission;
            e.rateOverTime = 30f;
            var s = dust.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(40f, 5f, 40f);
            s.position = new Vector3(0f, 2.6f, 0f);
            var n = dust.noise;
            n.enabled = true;
            n.strength = 0.35f;
            n.frequency = 0.25f;
            n.scrollSpeed = 0.15f;
            FadeInOut(dust);
            dust.Play();
        }

        void BuildLeaves(float rate)
        {
            leaves = NewSystem("Leaves", follow.position + Vector3.up * 10f, Mat(Leaf, false), 200);
            var m = leaves.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 12f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.68f, 0.25f), new Color(0.85f, 0.62f, 0.22f));   // 綠到橘黃之間
            var e = leaves.emission;
            e.rateOverTime = rate;
            var s = leaves.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(44f, 1f, 44f);
            var v = leaves.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);     // 風往東吹
            v.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.8f);   // 慢慢落下
            v.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var r = leaves.rotationOverLifetime;
            r.enabled = true;
            r.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            var n = leaves.noise;
            n.enabled = true;
            n.strength = 0.6f;
            n.frequency = 0.4f;
            FadeInOut(leaves);
            leaves.Play();
        }

        void BuildFountain()
        {
            // 水柱頂端往上噴、落回池裡的水滴
            var spray = NewSystem("FountainSpray", new Vector3(0f, StoryScene.On ? 3.5f : 4.4f, StoryScene.On ? 0f : 3f), Mat(SoftDot, false), 300);
            var m = spray.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 3.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            m.startColor = new Color(0.85f, 0.93f, 1f, 0.85f);
            m.gravityModifier = 0.9f;
            var e = spray.emission;
            e.rateOverTime = 90f;
            var s = spray.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 14f;
            s.radius = 0.12f;
            s.rotation = new Vector3(-90f, 0f, 0f);   // 朝上
            FadeInOut(spray);
            spray.Play();

            // 下層池邊一圈淡淡的水霧
            var mist = NewSystem("FountainMist", new Vector3(0f, 0.95f, 3f), Mat(SoftDot, false), 120);
            m = mist.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startColor = new Color(0.92f, 0.96f, 1f, 0.22f);
            e = mist.emission;
            e.rateOverTime = 15f;
            s = mist.shape;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.radius = 2.9f;
            s.radiusThickness = 0.1f;
            s.rotation = new Vector3(-90f, 0f, 0f);   // 躺平在水面
            var v = mist.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.y = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            Grow(mist, 1.8f);
            FadeInOut(mist);
            mist.Play();
        }

        void BuildSmoke(Vector3 top)
        {
            var smoke = NewSystem("ChimneySmoke", top + Vector3.up * 0.2f, Mat(SoftDot, false), 60);
            var m = smoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.78f, 0.78f, 0.80f, 0.45f);
            var e = smoke.emission;
            e.rateOverTime = 2.5f;
            var s = smoke.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 8f;
            s.radius = 0.15f;
            s.rotation = new Vector3(-90f, 0f, 0f);
            var v = smoke.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);   // 被風往東吹
            v.y = new ParticleSystem.MinMaxCurve(0f, 0.1f);
            v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var n = smoke.noise;
            n.enabled = true;
            n.strength = 0.3f;
            n.frequency = 0.3f;
            Grow(smoke, 3.2f);
            FadeInOut(smoke);
            smoke.Play();
        }

        ParticleSystem NewSystem(string name, Vector3 pos, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // 停下來才能改設定
            var m = ps.main;
            m.duration = 5f;
            m.loop = true;
            m.prewarm = true;   // 一進地圖就已經有粒子在飄
            m.maxParticles = max;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void FadeInOut(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        static void Grow(ParticleSystem ps, float to)
        {
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, to));
        }

        // ── 程式產生的小貼圖 ──

        static Texture2D NewTex(string name, int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        /// <summary>柔和圓點（浮塵、水花、煙、燈光光暈）</summary>
        static Texture2D MakeSoftDot()
        {
            const int n = 64;
            var t = NewTex("SoftDot", n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Exp(-d * d * 4f) * Mathf.Clamp01(1f - d));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>葉片（兩頭尖的橢圓，中間一條淡淡的葉脈）</summary>
        static Texture2D MakeLeaf()
        {
            const int n = 32;
            var t = NewTex("Leaf", n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float half = 0.42f * Mathf.Pow(Mathf.Clamp01(1f - u * u), 0.8f);   // 葉片半寬
                    float a = Mathf.Clamp01((half - Mathf.Abs(v)) * n * 0.5f);
                    float vein = Mathf.Abs(v) < 0.05f ? 0.8f : 1f;
                    px[y * n + x] = new Color(vein, vein, vein, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>光束（橫向高斯、上下兩端淡出）</summary>
        static Texture2D MakeShaft()
        {
            const int w = 32, h = 128;
            var t = NewTex("Shaft", w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h;
                    float a = Mathf.Exp(-u * u * 5f) * Mathf.SmoothStep(0f, 1f, v / 0.25f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.4f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
