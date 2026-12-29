using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 技能特效（全部用程式產生，不需要圖片或模型）：粒子爆散、地面衝擊波圈、旋轉魔法陣、閃電、閃光、跟著飛的火星、旋風。
    /// 下面的「組合」（HitSpark、FlameBurst、Thunder…）是給武器技能和魔法直接呼叫的。
    /// 原本的 2D 元素特效圖（SpellVfx）、劍光（SlashVfx）照舊，這裡是疊在上面的。
    /// </summary>
    public static class SkillFx
    {
        // ───────────────────────── 材質和程式畫的圖 ─────────────────────────

        static readonly Dictionary<Texture, Material> addMats = new Dictionary<Texture, Material>();
        static readonly Dictionary<Texture, Material> alphaMats = new Dictionary<Texture, Material>();
        static Texture2D dot, ring, rune, beam;

        /// <summary>疊加發光（additive）或一般半透明的材質；用 MagicVfx shader，沒有就用 Sprites/Default</summary>
        public static Material Mat(Texture tex, bool additive)
        {
            var dict = additive ? addMats : alphaMats;
            if (dict.TryGetValue(tex, out var m) && m != null) return m;
            var sh = Resources.Load<Shader>("MagicVfx");
            bool ok = sh != null && sh.isSupported;
            if (!ok) sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            m = new Material(sh) { name = additive ? "FxAdd" : "FxAlpha", mainTexture = tex };
            if (ok) m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            dict[tex] = m;
            return m;
        }

        static Texture2D NewTex(int w, int h, string name)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        /// <summary>柔和的圓點（粒子、閃光）</summary>
        public static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int n = 64;
                dot = NewTex(n, n, "FxDot");
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                    }
                dot.SetPixels(px); dot.Apply();
                return dot;
            }
        }

        /// <summary>一圈光環（衝擊波）</summary>
        public static Texture2D Ring
        {
            get
            {
                if (ring != null) return ring;
                const int n = 256;
                ring = NewTex(n, n, "FxRing");
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        if (r > 0.97f) { px[y * n + x] = new Color(1f, 1f, 1f, 0f); continue; }
                        float ax = dx / Mathf.Max(r, 0.01f), ay = dy / Mathf.Max(r, 0.01f);
                        float streak = Mathf.PerlinNoise(ax * 9f + 20f, ay * 9f + 20f) * 0.6f + Mathf.PerlinNoise(ax * 23f + 50f, ay * 23f + 50f) * 0.4f;   // 同一個方向的光絲長短一樣
                        float edge = r > 0.86f ? Mathf.Clamp01(1f - (r - 0.86f) / 0.05f) : Mathf.Exp(-(0.86f - r) * 26f);                                     // 外緣銳利、往裡面拖
                        float tail = Mathf.Clamp01((r - (0.86f - 0.55f * streak)) / (0.55f * streak + 0.01f)) * (r < 0.88f ? 1f : 0f);
                        float a = Mathf.Max(edge * (0.75f + 0.25f * streak), tail * tail * 0.42f * Mathf.Clamp01(streak * 1.6f - 0.2f));
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                ring.SetPixels(px); ring.Apply();
                return ring;
            }
        }

        /// <summary>魔法陣：三圈環、一圈符文、雙線六芒星、六個頂點的小圓、中間的花瓣（第 17 批重畫）</summary>
        public static Texture2D Rune
        {
            get
            {
                if (rune != null) return rune;
                const int n = 512;
                rune = NewTex(n, n, "FxRune");
                rune.filterMode = FilterMode.Trilinear;
                var px = new Color[n * n];
                var star = new Vector2[6];
                for (int k = 0; k < 6; k++) { float a = (90f + k * 60f) * Mathf.Deg2Rad; star[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.70f; }
                var sign = new int[24];   // 每個符文用哪幾筆畫
                for (int k = 0; k < 24; k++) sign[k] = (k * 37 + 11) % 61 | 1 << (k % 5);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                        float r = p.magnitude;
                        if (r > 0.99f) { px[y * n + x] = new Color(1f, 1f, 1f, 0f); continue; }
                        float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, thin = 1f;
                        float d = Mathf.Abs(r - 0.95f);                                       // 最外圈粗環
                        thin = Mathf.Min(thin, Mathf.Min(Mathf.Abs(r - 0.91f), Mathf.Abs(r - 0.76f)));
                        if (r > 0.775f && r < 0.895f)                                         // 一圈 24 個符文
                        {
                            float cell = Mathf.Repeat(ang, 360f) / 15f; int c = (int)cell % 24;
                            var q = new Vector2((cell - Mathf.Floor(cell) - 0.5f) * 0.21f, r - 0.835f);
                            int s = sign[c];
                            if ((s & 1) != 0) thin = Mathf.Min(thin, SegDist(q, new Vector2(-0.03f, -0.04f), new Vector2(-0.03f, 0.04f)));
                            if ((s & 2) != 0) thin = Mathf.Min(thin, SegDist(q, new Vector2(-0.03f, 0.04f), new Vector2(0.035f, 0.01f)));
                            if ((s & 4) != 0) thin = Mathf.Min(thin, SegDist(q, new Vector2(0.035f, -0.04f), new Vector2(0.035f, 0.04f)));
                            if ((s & 8) != 0) thin = Mathf.Min(thin, SegDist(q, new Vector2(-0.03f, -0.01f), new Vector2(0.035f, -0.04f)));
                            if ((s & 16) != 0) thin = Mathf.Min(thin, Mathf.Abs((q - new Vector2(0.002f, 0f)).magnitude - 0.022f));
                            if ((s & 32) != 0) thin = Mathf.Min(thin, SegDist(q, new Vector2(-0.03f, 0f), new Vector2(0.035f, 0f)));
                        }
                        if (r < 0.80f)
                        {
                            for (int k = 0; k < 6; k++)
                            {
                                float e = SegDist(p, star[k], star[(k + 2) % 6]);
                                d = Mathf.Min(d, e + 0.004f);                                  // 六芒星的主線
                                thin = Mathf.Min(thin, SegDist(p, star[k] * 0.86f, star[(k + 2) % 6] * 0.86f));   // 裡面再一層細線
                                thin = Mathf.Min(thin, Mathf.Abs((p - star[k]).magnitude - 0.055f));              // 頂點的小圓
                                Vector2 petal = new Vector2(Mathf.Cos((k * 60f + 30f) * Mathf.Deg2Rad), Mathf.Sin((k * 60f + 30f) * Mathf.Deg2Rad)) * 0.15f;
                                if (r < 0.31f) thin = Mathf.Min(thin, Mathf.Abs((p - petal).magnitude - 0.15f));  // 中間的花瓣
                            }
                            thin = Mathf.Min(thin, Mathf.Abs(r - 0.32f));
                        }
                        float al = Mathf.Max(Mathf.Clamp01(1f - d / 0.013f), Mathf.Clamp01(1f - thin / 0.0065f) * 0.85f);
                        al = Mathf.Max(al, Mathf.Exp(-Mathf.Min(d, thin + 0.012f) * 34f) * 0.30f);   // 線旁邊的光暈
                        al = Mathf.Max(al, Mathf.Clamp01(1f - Mathf.Abs(r - 0.835f) / 0.08f) * 0.10f);
                        px[y * n + x] = new Color(1f, 1f, 1f, al);
                    }
                rune.SetPixels(px); rune.Apply();
                return rune;
            }
        }

        /// <summary>閃電、光束：中間亮、兩邊淡</summary>
        public static Texture2D Beam
        {
            get
            {
                if (beam != null) return beam;
                beam = NewTex(4, 32, "FxBeam");
                var px = new Color[4 * 32];
                for (int y = 0; y < 32; y++)
                {
                    float v = Mathf.Abs((y + 0.5f) / 32f * 2f - 1f);
                    float a = Mathf.Clamp01(1f - v);
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(1f, 1f, 1f, a * a);
                }
                beam.SetPixels(px); beam.Apply();
                return beam;
            }
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static Vector3 Ground(Vector3 p) { return new Vector3(p.x, 0.06f, p.z); }

        // ───────────────────────── 基本零件 ─────────────────────────

        /// <summary>
        /// 一次噴出 count 顆粒子。up = true 往上錐形噴，false 往四面八方；gravity 正數會往下掉、負數往上飄；
        /// stretch = true 粒子沿速度拉長（火花、冰晶）
        /// </summary>
        public static ParticleSystem Burst(Vector3 pos, Color color, int count, float speed, float size, float life,
                                           float gravity = 0f, bool up = false, bool stretch = false, bool additive = true, float radius = 0.1f)
        {
            var ps = NewSystem("FxBurst", pos, color, speed, size, life, gravity, stretch, additive, Mathf.Max(1, count));
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });
            var sh = ps.shape;
            sh.shapeType = up ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            sh.angle = 30f;
            sh.radius = radius;
            if (up) sh.rotation = new Vector3(-90f, 0f, 0f);   // 錐形預設朝 +z，轉成朝上
            ps.Play();
            return ps;
        }

        /// <summary>一直冒、慢慢往上飄的光點（終極裝備的光暈）：掛在 parent 底下，不要了就刪掉物件</summary>
        public static ParticleSystem Sparkle(Transform parent, Color color, float radius, float rate, float size)
        {
            var ps = NewSystem("FxSparkle", parent.position, color, 0.25f, size, 1.6f, -0.08f, false, true, Mathf.CeilToInt(rate * 2f) + 4);
            ps.transform.SetParent(parent, false);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;
            ps.Play();
            return ps;
        }

        internal static ParticleSystem NewSystem(string name, Vector3 pos, Color color, float speed, float size, float life,
                                        float gravity, bool stretch, bool additive, int max)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.stopAction = ParticleSystemStopAction.Destroy;   // 粒子都消失後自己刪掉

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = Mat(Dot, additive);
            if (m != null) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.5f; }
            return ps;
        }

        /// <summary>地面上一圈往外擴的光環（衝擊波）</summary>
        public static void Shockwave(Vector3 pos, Color color, float r0, float r1, float life)
        {
            FxQuad.Spawn(Ring, Ground(pos), color, r0 * 2f, r1 * 2f, life, true, true);
        }

        /// <summary>一團面向鏡頭的閃光</summary>
        public static void Glow(Vector3 pos, Color color, float s0, float s1, float life)
        {
            FxQuad.Spawn(Dot, pos, color, s0, s1, life, false, true);
        }

        /// <summary>點光源閃一下（照亮附近的地面和怪物）</summary>
        public static void Flash(Vector3 pos, Color color, float range, float intensity, float life)
        {
            var go = new GameObject("FxLight");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            go.AddComponent<FxLight>().Init(l, life);
        }

        /// <summary>鋸齒狀的閃電，life 秒內會抖動幾次再消失</summary>
        public static void Bolt(Vector3 from, Vector3 to, Color color, float width, float life)
        {
            var go = new GameObject("FxBolt");
            go.AddComponent<FxBolt>().Init(from, to, color, width, life);
        }

        /// <summary>從 from 飛到 to（time 秒），一路灑粒子（火球的火星、風刃的風）</summary>
        public static void Trail(Vector3 from, Vector3 to, float time, Color color, float size, float perMeter)
        {
            var ps = NewSystem("FxTrail", from, color, 0.6f, size, 0.5f, -0.2f, false, true, 200);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.rateOverDistance = perMeter;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.15f;
            var main = ps.main;
            main.duration = Mathf.Max(0.05f, time);
            ps.Play();
            ps.gameObject.AddComponent<FxMover>().Init(ps, from, to, time);
        }

        /// <summary>旋風：粒子繞著中心轉圈往上捲</summary>
        public static void Swirl(Vector3 pos, Color color, float radius, float time)
        {
            var ps = NewSystem("FxSwirl", Ground(pos), color, 0f, 0.22f, 0.8f, 0f, true, true, 300);
            var main = ps.main;
            main.duration = Mathf.Max(0.1f, time);
            main.startSpeed = 0f;
            var em = ps.emission;
            em.rateOverTime = 90f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;
            sh.rotation = new Vector3(-90f, 0f, 0f);   // 圓圈躺平
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(3.2f);   // 圓圈轉平之後，本地 +z = 世界往上
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(9f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.4f);
            ps.Play();
        }

        // ───────────────────────── 鏡頭震動 ─────────────────────────

        public static void Shake(float amp, float time)
        {
            if (!PlayerController.Quiet && CameraController.Instance != null) CameraController.Instance.Shake(amp, time);
        }

        // ───────────────────────── 武器技能 ─────────────────────────

        static readonly Color Spark = new Color(1f, 0.9f, 0.55f);
        static readonly Color Gold = new Color(1f, 0.75f, 0.3f);
        static readonly Color FireCol = new Color(1f, 0.5f, 0.15f);
        static readonly Color IceCol = new Color(0.6f, 0.9f, 1f);
        static readonly Color BoltCol = new Color(0.75f, 0.85f, 1f);
        static readonly Color WindCol = new Color(0.7f, 1f, 0.8f);
        static readonly Color HealCol = new Color(0.45f, 1f, 0.55f);

        /// <summary>普攻打中：火花＋一團白光；heavy（第三段）再加地面衝擊波和比較大的震動</summary>
        public static void HitSpark(Vector3 at, bool heavy)
        {
            Burst(at, Spark, heavy ? 22 : 10, heavy ? 9f : 6f, 0.14f, 0.3f, 1.5f, false, true);
            Glow(at, new Color(1f, 0.95f, 0.8f, 0.9f), 0.4f, heavy ? 2.2f : 1.4f, 0.14f);
            if (heavy) { Shockwave(at, Gold, 0.4f, 2.6f, 0.35f); Shake(0.16f, 0.18f); }
            else Shake(0.05f, 0.08f);
        }

        /// <summary>重斬命中：金色火花、衝擊波、閃光</summary>
        public static void HeavyImpact(Vector3 at)
        {
            GameAudio.SfxAt("slam", at);
            PowerFx.Aura(at, Gold, 0.5f, 1.7f, 1.5f, 0.38f);
            Burst(at, Gold, 30, 10f, 0.18f, 0.45f, 1.2f, false, true);
            Glow(at, new Color(1f, 0.85f, 0.5f), 0.6f, 3.2f, 0.2f);
            Shockwave(at, Gold, 0.5f, 3.6f, 0.4f);
            Flash(at, Gold, 7f, 4f, 0.3f);
            Shake(0.22f, 0.22f);
        }

        /// <summary>炎爆斬：兩圈火焰衝擊波、往上噴的火星、橘色閃光</summary>
        public static void FlameBurst(Vector3 center)
        {
            GameAudio.SfxAt("fire", center);
            GameAudio.SfxAt("boom", center);
            PowerFx.Aura(center, FireCol, 1.0f, 4.1f, 2.4f, 0.75f);
            PowerFx.Aura(center, new Color(1f, 0.72f, 0.25f), 0.7f, 2.8f, 3.2f, 0.60f);
            PowerFx.Blast(center + Vector3.up * 0.9f, FireCol, 3.6f, 0.42f);
            Shockwave(center, FireCol, 0.6f, 8.6f, 0.45f);
            Shockwave(center, new Color(1f, 0.85f, 0.4f), 0.4f, 6.4f, 0.32f);
            Burst(center + Vector3.up * 0.3f, FireCol, 50, 7f, 0.22f, 0.9f, -0.3f, true, false, true, 2.5f);
            Burst(center + Vector3.up * 0.6f, new Color(1f, 0.8f, 0.4f), 30, 11f, 0.12f, 0.5f, 1f, false, true);
            Flash(center + Vector3.up, FireCol, 10f, 5f, 0.5f);
            Shake(0.28f, 0.3f);
        }

        /// <summary>治癒：腳下綠圈、往上飄的光點、柔和的綠光</summary>
        public static void Heal(Vector3 pos)
        {
            GameAudio.SfxAt("heal", pos);
            PowerFx.Aura(pos, HealCol, 0.75f, 1.15f, 2.6f, 1.0f);
            Shockwave(pos, HealCol, 0.5f, 2.6f, 0.6f);
            Burst(pos + Vector3.up * 0.1f, HealCol, 36, 2.6f, 0.2f, 1.1f, -0.4f, true, false, true, 0.9f);
            Burst(pos + Vector3.up * 1.2f, new Color(0.85f, 1f, 0.85f), 14, 1.2f, 0.3f, 0.8f, 0f, false);
            Flash(pos + Vector3.up * 1.2f, HealCol, 5f, 2f, 0.6f);
        }

        // ───────────────────────── 魔法 ─────────────────────────

        /// <summary>詠唱：腳下旋轉的魔法陣（跟著人）＋往上飄的元素光點</summary>
        public static void CastCircle(Transform owner, Color color, float time)
        {
            GameAudio.SfxAt("cast", owner.position);
            FxQuad.Spawn(Rune, Ground(owner.position), color, 3.0f, 4.2f, time + 0.15f, true, true, 55f, owner);
            PowerFx.Charge(owner, color, time, 2.2f);
            Burst(owner.position + Vector3.up * 0.1f, color, 18, 1.6f, 0.16f, Mathf.Clamp(time, 0.4f, 1f), -0.3f, true, false, true, 1.2f);
        }

        public static void FireTrail(Vector3 from, Vector3 to, float time) { Trail(from, to, time, FireCol, 0.3f, 14f); }
        public static void WindTrail(Vector3 from, Vector3 to, float time) { Trail(from, to, time, WindCol, 0.25f, 10f); }

        /// <summary>火焰箭爆炸：火花、煙、衝擊波、閃光</summary>
        public static void FireExplosion(Vector3 at)
        {
            GameAudio.SfxAt("fire", at);
            PowerFx.Blast(at, FireCol, 3.0f, 0.5f);
            Burst(at, FireCol, 30, 8f, 0.16f, 0.45f, 1f, false, true);
            Burst(at, new Color(0.35f, 0.2f, 0.12f, 0.6f), 8, 1.2f, 1.2f, 1.0f, -0.2f, true, false, false, 0.4f);   // 煙（一般半透明）
            Shockwave(at, FireCol, 0.3f, 3f, 0.35f);
            Flash(at, FireCol, 8f, 5f, 0.4f);
            Shake(0.12f, 0.15f);
        }

        /// <summary>冰凍箭：冰霜圈、往上噴的冰晶、白霧</summary>
        public static void IceBurst(Vector3 pos)
        {
            GameAudio.SfxAt("ice", pos);
            for (int i = 0; i < 5; i++) SkillFxEx.IceSpike(pos + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * (i == 0 ? 0f : 0.75f), i == 0 ? 1.05f : 0.62f);
            Shockwave(pos, IceCol, 0.4f, 3f, 0.5f);
            Burst(pos + Vector3.up * 0.2f, new Color(0.85f, 0.97f, 1f), 26, 7f, 0.14f, 0.6f, 2f, true, true, true, 0.6f);
            Burst(pos + Vector3.up * 0.5f, new Color(0.8f, 0.92f, 1f, 0.45f), 10, 0.8f, 1.3f, 1.0f, -0.05f, false, false, false, 0.6f);   // 白霧
            Flash(pos + Vector3.up, IceCol, 6f, 3f, 0.35f);
            Shake(0.08f, 0.12f);
        }

        /// <summary>雷擊：天上劈下兩道閃電、地面閃光和火花</summary>
        public static void Thunder(Vector3 pos)
        {
            GameAudio.SfxAt("thunder", pos, 1f, 0.12f);
            Vector3 hit = pos + Vector3.up * 0.3f;
            Bolt(pos + new Vector3(0.6f, 12f, 0.3f), hit, BoltCol, 0.35f, 0.4f);
            Bolt(pos + new Vector3(-0.8f, 11f, -0.4f), hit, new Color(0.9f, 0.95f, 1f), 0.2f, 0.3f);
            Shockwave(pos, BoltCol, 0.4f, 4f, 0.35f);
            Burst(hit, new Color(0.9f, 0.95f, 1f), 30, 9f, 0.12f, 0.35f, 1.5f, false, true);
            Glow(pos + Vector3.up * 0.8f, new Color(0.85f, 0.9f, 1f), 1f, 4f, 0.18f);
            Flash(pos + Vector3.up * 2f, BoltCol, 14f, 7f, 0.35f);
            Shake(0.3f, 0.3f);
        }

        /// <summary>雷擊波及旁邊的怪：從目標連過去的小閃電</summary>
        public static void ChainBolt(Vector3 from, Vector3 to)
        {
            Bolt(from, to, BoltCol, 0.15f, 0.3f);
            Burst(to, new Color(0.9f, 0.95f, 1f), 10, 5f, 0.1f, 0.3f, 1f, false, true);
        }

        /// <summary>旋風刃打中：綠色旋風往上捲</summary>
        public static void WindSwirl(Vector3 pos)
        {
            GameAudio.SfxAt("wind", pos);
            Swirl(pos, WindCol, 1.1f, 0.7f);
            Shockwave(pos, WindCol, 0.4f, 2.6f, 0.4f);
            Burst(pos + Vector3.up, new Color(0.5f, 0.9f, 0.45f), 12, 4f, 0.2f, 0.9f, 0.5f, false);   // 被捲起來的葉子
            Shake(0.06f, 0.1f);
        }
    }

    /// <summary>一張四邊形（躺平在地上，或面向鏡頭）：慢慢放大、旋轉、淡出；可以跟著某個物件走</summary>
    public class FxQuad : MonoBehaviour
    {
        Mesh mesh;
        readonly Color[] cols = new Color[4];
        Color color;
        float life, t, s0, s1, spin;
        bool flat;
        Transform follow;

        public static FxQuad Spawn(Texture tex, Vector3 pos, Color color, float size0, float size1, float life, bool flat, bool additive,
                                   float spinDegPerSec = 0f, Transform follow = null)
        {
            var go = new GameObject("FxQuad");
            go.transform.position = pos;
            var q = go.AddComponent<FxQuad>();
            q.color = color; q.life = Mathf.Max(0.05f, life); q.s0 = size0; q.s1 = size1; q.flat = flat; q.spin = spinDegPerSec; q.follow = follow;
            q.mesh = new Mesh { name = "FxQuad" };
            q.mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            q.mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            q.mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            q.mesh.colors = q.cols;
            go.AddComponent<MeshFilter>().sharedMesh = q.mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var m = SkillFx.Mat(tex, additive);
            if (m != null) mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            q.LateUpdate();
            return q;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            if (follow != null) transform.position = new Vector3(follow.position.x, transform.position.y, follow.position.z);
            if (flat) transform.rotation = Quaternion.Euler(90f, spin * t, 0f);   // 躺平在地上
            else if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, 1f - (1f - k) * (1f - k));   // 先快後慢地擴大
            var c = color;
            c.a *= k < 0.1f ? k / 0.1f : 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);   // 開頭淡入、最後 40% 淡出
            for (int i = 0; i < 4; i++) cols[i] = c;
            mesh.colors = cols;
            if (t >= life) Destroy(gameObject);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    /// <summary>點光源慢慢暗掉</summary>
    public class FxLight : MonoBehaviour
    {
        Light l;
        float life, t, i0;

        public void Init(Light light, float life) { l = light; this.life = Mathf.Max(0.05f, life); i0 = light.intensity; }

        void Update()
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / life);
            if (l != null) l.intensity = i0 * k * k;
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>閃電：每 0.05 秒重新抖一次形狀、亮度閃爍，最後淡掉</summary>
    public class FxBolt : MonoBehaviour
    {
        LineRenderer core, glow;
        Vector3 a, b;
        Color color;
        float life, t, next;
        const int Segs = 12;

        public void Init(Vector3 from, Vector3 to, Color color, float width, float life)
        {
            a = from; b = to; this.color = color; this.life = Mathf.Max(0.05f, life);
            core = Line("Core", width, true);
            glow = Line("Glow", width * 4f, true);
            Rebuild();
            Fade(1f);
        }

        LineRenderer Line(string name, float width, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = Segs + 1;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.textureMode = LineTextureMode.Stretch;
            var m = SkillFx.Mat(SkillFx.Beam, additive);
            if (m != null) lr.sharedMaterial = m;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        void Rebuild()
        {
            Vector3 dir = b - a;
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.001f) side = Vector3.right;
            side.Normalize();
            Vector3 side2 = Vector3.Cross(dir.normalized, side);
            float jitter = Mathf.Clamp(dir.magnitude * 0.07f, 0.2f, 1f);
            for (int i = 0; i <= Segs; i++)
            {
                float u = (float)i / Segs;
                float w = Mathf.Sin(u * Mathf.PI) * jitter;   // 兩端固定、中間抖最多
                Vector3 p = Vector3.Lerp(a, b, u) + side * Random.Range(-w, w) + side2 * Random.Range(-w, w) * 0.5f;
                core.SetPosition(i, p);
                glow.SetPosition(i, p);
            }
        }

        void Fade(float k)
        {
            var c = color; c.a = k;
            core.startColor = core.endColor = new Color(1f, 1f, 1f, k);
            var g = color; g.a = k * 0.45f;
            glow.startColor = glow.endColor = g;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= next) { next = t + 0.05f; Rebuild(); }
            float k = 1f - Mathf.Clamp01(t / life);
            Fade(k * Random.Range(0.6f, 1f));
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>讓一個粒子系統從 A 移到 B，到了就停止發射（粒子消失後自己刪掉）</summary>
    public class FxMover : MonoBehaviour
    {
        ParticleSystem ps;
        Vector3 a, b;
        float time, t;
        bool stopped;

        public void Init(ParticleSystem ps, Vector3 from, Vector3 to, float time) { this.ps = ps; a = from; b = to; this.time = Mathf.Max(0.05f, time); }

        void Update()
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(t / time));
            if (!stopped && t >= time) { stopped = true; if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }
    }
}
