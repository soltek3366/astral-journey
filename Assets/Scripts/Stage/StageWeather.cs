using UnityEngine;

namespace AstralJourney
{
    /// <summary>關卡的天氣：第 6 關的夜霧，第 7 關的暴風雨（大雨、水花、閃電，打小怪時會有落雷）</summary>
    public class StageWeather : MonoBehaviour
    {
        bool storm;
        ParticleSystem mist, rain, splash;
        Light sun;
        float flash, nextFlash = 2f, nextStrike = 7f;

        public bool Raining { get { return rain != null && rain.isPlaying; } }

        public static void Create(Transform root, bool storm)
        {
            var go = new GameObject("StageWeather");
            go.transform.SetParent(root, false);
            go.AddComponent<StageWeather>().storm = storm;
        }

        void Start()
        {
            var l = GameObject.Find("Directional Light");
            if (l != null) sun = l.GetComponent<Light>();
            RenderSettings.fogStartDistance = storm ? 28f : 20f;   // 換地圖時 SetupAtmosphere 會設回來
            RenderSettings.fogEndDistance = storm ? 120f : 85f;
            if (storm) BuildRain();
            else mist = Haze(transform, Vector3.up, new Vector3(52f, 1.5f, 44f), new Color(0.62f, 0.74f, 0.82f, 0.13f), 9f, 6f, 11f, 9f);
        }

        void LateUpdate()   // DayCycle 設好光線以後再加上閃電
        {
            var p = PlayerController.Instance;
            if (p == null) return;
            Vector3 at = p.transform.position;
            at.y = 0f;
            if (Rooms.Here(at)) at = new Vector3(0f, -200f, 0f);   // 屋子裡不會下雨、起霧
            if (!storm)
            {
                if (mist != null) mist.transform.position = at + Vector3.up;
                RenderSettings.fogColor = new Color(0.16f, 0.26f, 0.31f);
                if (sun != null) sun.intensity *= 1.5f;   // 月光亮一點，才看得清楚怪物
                RenderSettings.ambientSkyColor *= 1.5f; RenderSettings.ambientEquatorColor *= 1.5f; RenderSettings.ambientGroundColor *= 1.5f;
                return;
            }
            RenderSettings.fogColor = Color.Lerp(new Color(0.20f, 0.25f, 0.33f), new Color(0.62f, 0.70f, 0.85f), flash);
            if (rain != null) rain.transform.position = at + new Vector3(-3f, 13f, 2f);
            if (splash != null) splash.transform.position = at + Vector3.up * 0.07f;
            nextFlash -= Time.deltaTime;
            if (nextFlash <= 0f)
            {
                nextFlash = Random.Range(4f, 9f);
                flash = 1f;
                Vector3 far = at + new Vector3(Random.Range(-26f, 26f), 0f, 48f);   // 海面上的閃電
                SkillFx.Bolt(far + Vector3.up * 34f, far + new Vector3(Random.Range(-5f, 5f), 0f, 0f), new Color(0.80f, 0.88f, 1f), 1.1f, 0.35f);
            }
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.6f);
            if (sun != null) sun.intensity += flash * 0.8f;
            Strikes(p);
        }

        /// <summary>打小怪時，玩家附近會落雷：先有紅圈，怪物被劈到也會受傷</summary>
        void Strikes(PlayerController p)
        {
            var s = StageManager.Instance;
            if (s == null || s.phase != StageManager.Phase.Area || s.MobsLeft == 0 || p.IsDead) return;
            nextStrike -= Time.deltaTime;
            if (nextStrike > 0f) return;
            nextStrike = Random.Range(5f, 8f);
            Vector2 off = Random.insideUnitCircle * 3f;
            LightningStrike.Drop(transform, p.transform.position + new Vector3(off.x, 0f, off.y), 2.6f, 1.3f, null, 0f);
        }

        void BuildRain()
        {
            rain = NewSystem("Rain", AmbientFx.Mat(AmbientFx.SoftDot, false), 1900);
            var m = rain.main;
            m.startLifetime = 0.55f;
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            m.startColor = new Color(0.78f, 0.87f, 1f, 0.75f);
            var e = rain.emission; e.rateOverTime = 2900f;
            var sh = rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(46f, 1f, 40f);
            var v = rain.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(6f); v.y = new ParticleSystem.MinMaxCurve(-24f); v.z = new ParticleSystem.MinMaxCurve(-2f);   // 被風吹斜
            var r = rain.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.075f; r.lengthScale = 1f;
            rain.Play();

            splash = NewSystem("Splash", SkillFx.Mat(SkillFx.Ring, false), 160);   // 地上一圈一圈的水花
            m = splash.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            m.startColor = new Color(0.75f, 0.85f, 1f, 0.35f);
            e = splash.emission; e.rateOverTime = 190f;
            sh = splash.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36f, 0f, 28f);
            var sz = splash.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 1f));
            Fade(splash, 0.05f);
            splash.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            splash.Play();
        }

        // ── 共用：一大片慢慢飄的霧（夜霧、蝕翼的毒霧） ──

        public static ParticleSystem Haze(Transform parent, Vector3 pos, Vector3 box, Color color, float rate, float size0, float size1, float life)
        {
            var go = new GameObject("Haze");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = Setup(go, AmbientFx.Mat(AmbientFx.SoftDot, false), Mathf.CeilToInt(rate * life * 1.2f));
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = color;
            var e = ps.emission; e.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.2f, 0.7f); v.y = new ParticleSystem.MinMaxCurve(0f, 0.1f); v.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            Fade(ps, 0.3f);
            ps.Play();
            return ps;
        }

        ParticleSystem NewSystem(string name, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return Setup(go, mat, max);
        }

        static ParticleSystem Setup(GameObject go, Material mat, int max)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // 停下來才能改設定
            var m = ps.main;
            m.loop = true;
            m.maxParticles = max;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null) r.sharedMaterial = mat; else r.enabled = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Fade(ParticleSystem ps, float inTime)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inTime), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }
    }

    /// <summary>一道落雷：地上先亮紅圈，時間到就劈下來。owner = 放雷的魔王，null = 天氣的雷（怪物也會被劈到）</summary>
    public class LightningStrike : MonoBehaviour
    {
        Monster owner;
        bool weather;
        float left, radius, mult;

        public static void Drop(Transform parent, Vector3 pos, float radius, float time, Monster owner, float mult)
        {
            var go = new GameObject("LightningStrike");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var s = go.AddComponent<LightningStrike>();
            s.owner = owner; s.weather = owner == null; s.left = time; s.radius = radius; s.mult = mult;
            AttackWarn.Show(go.transform, radius, time);
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left > 0f) return;
            Vector3 at = transform.position;
            Destroy(gameObject);
            if (weather || Near(at)) SkillFx.Thunder(at);
            else Bolt(at);
            var p = PlayerController.Instance;
            bool hit = p != null && !p.IsDead && Flat(p.transform.position - at) <= radius;
            if (!weather)
            {
                if (hit && owner != null && !owner.IsDead) Combat.MonsterActionHitPlayer(owner, p, mult);
                return;
            }
            if (hit && p.Invulnerable) FloatingText.Spawn(p.HeadPos, "閃避!", new Color(0.6f, 1f, 1f));
            else if (hit) p.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(p.stats.MaxHP * 0.12f)));
            foreach (var m in Monster.All.ToArray())
                if (m != null && !m.IsDead && Flat(m.transform.position - at) <= radius) m.TakeDamage(Mathf.Max(1, m.MaxHP / 4), false);
        }

        static bool Near(Vector3 at) { var p = PlayerController.Instance; return p != null && Flat(p.transform.position - at) < 4f; }

        /// <summary>遠一點的落雷：效果簡單一些，很多道一起落下也不會卡</summary>
        static void Bolt(Vector3 at)
        {
            Color c = new Color(0.75f, 0.85f, 1f);
            SkillFx.Bolt(at + new Vector3(0.6f, 12f, 0.3f), at, c, 0.35f, 0.35f);
            SkillFx.Shockwave(at, c, 0.4f, 3.4f, 0.35f);
            SkillFx.Glow(at + Vector3.up * 0.8f, c, 1f, 3.5f, 0.2f);
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
    }
}
