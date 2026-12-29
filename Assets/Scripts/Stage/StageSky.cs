using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 8～10 關的天氣和光線（第 12 批）：山頂飄雪、祭壇外的雲海、魔王城的星塵。Dawn 是結局時天亮的程度</summary>
    public class StageSky : MonoBehaviour
    {
        public static StageSky Now { get; private set; }
        public float Dawn;       // 0 = 原本的天色、1 = 星光把整座城照亮
        public float Fury;       // 0 = 原本的天色、1 = 魔龍出現，天空變成紫紅色（第 21 批）
        int no;
        ParticleSystem fall;
        Light sun;

        public static void Create(Transform root, int no)
        {
            var go = new GameObject("StageSky");
            go.transform.SetParent(root, false);
            Now = go.AddComponent<StageSky>();
            Now.no = no;
        }

        void OnDestroy() { if (Now == this) Now = null; }

        void Start()
        {
            var l = GameObject.Find("Directional Light");
            if (l != null) sun = l.GetComponent<Light>();
            RenderSettings.fogStartDistance = no == 8 ? 26f : no == 9 ? 38f : 30f;   // 換地圖時 SetupAtmosphere 會設回來
            RenderSettings.fogEndDistance = no == 8 ? 170f : no == 9 ? 190f : 150f;
            if (no == 8) fall = Fall("Snow", 330f, 0.07f, 0.17f, new Color(1f, 1f, 1f, 0.9f), new Vector3(-1.6f, -2.6f, -0.4f), 5f, false);
            else if (no == 10) fall = Fall("StarDust", 26f, 0.10f, 0.22f, new Color(0.75f, 0.85f, 1f, 0.9f), new Vector3(0.2f, -0.7f, 0f), 9f, true);
            else Clouds();
        }

        void LateUpdate()   // DayCycle 設好光線以後再調整
        {
            var p = PlayerController.Instance;
            if (fall != null && p != null) fall.gameObject.SetActive(!Rooms.Here(p.transform.position));   // 屋子裡不會下雪
            if (fall != null && p != null) fall.transform.position = new Vector3(p.transform.position.x, no == 8 ? 10f : 7f, p.transform.position.z + 2f);
            if (no == 8) { RenderSettings.fogColor = new Color(0.80f, 0.87f, 0.95f); return; }
            if (no == 9) { RenderSettings.fogColor = new Color(0.84f, 0.90f, 0.98f); return; }
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(new Color(0.15f, 0.12f, 0.27f), new Color(0.55f, 0.50f, 0.72f), Dawn), new Color(0.32f, 0.08f, 0.26f), Fury);
            float k = Mathf.Lerp(2f, 2.7f, Dawn);   // 沒有白天，但是要看得清楚怪物
            if (sun != null) { sun.intensity *= k; sun.color = Color.Lerp(sun.color, new Color(1f, 0.62f, 0.84f), Fury * 0.75f); }
            RenderSettings.ambientSkyColor *= k; RenderSettings.ambientEquatorColor *= k; RenderSettings.ambientGroundColor *= k;
            if (Fury > 0f) { var red = Color.Lerp(Color.white, new Color(1.25f, 0.72f, 1.0f), Fury); RenderSettings.ambientSkyColor *= red; RenderSettings.ambientEquatorColor *= red; RenderSettings.ambientGroundColor *= red; }
        }

        /// <summary>從上面慢慢飄下來的東西（雪、星塵）</summary>
        ParticleSystem Fall(string name, float rate, float size0, float size1, Color c, Vector3 speed, float life, bool glow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true;
            m.prewarm = false;
            m.maxParticles = Mathf.CeilToInt(rate * life * 1.1f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = life;
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            m.startColor = c;
            var e = ps.emission; e.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(48f, 2f, 42f);
            var v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(speed.x - 0.7f, speed.x + 0.7f); v.y = new ParticleSystem.MinMaxCurve(speed.y * 1.25f, speed.y * 0.8f); v.z = new ParticleSystem.MinMaxCurve(speed.z - 0.4f, speed.z + 0.4f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = AmbientFx.Mat(AmbientFx.SoftDot, glow);
            if (mat != null) r.sharedMaterial = mat; else r.enabled = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>祭壇四周的雲海：一大片白色的底，上面疊一團一團慢慢起伏的雲</summary>
        void Clouds()
        {
            var seaCol = new Color(0.72f, 0.77f, 0.86f);
            foreach (float s in new[] { -1f, 1f })
            {
                var g = WorldBuilder.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.05f, s * 86f), new Vector3(460f, 0.5f, 129f), seaCol);   // 從 z = 21.5 往外
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < 90; i++)
            {
                bool north = i % 5 != 0;
                float x = -75f + i * 37.7f % 150f, z = north ? 23f + i * 17.3f % 62f : -23f - i * 7.1f % 10f, size = 7f + i * 3.7f % 11f + (z - 20f) * (north ? 0.12f : 0f);
                var c = new GameObject("Cloud").AddComponent<SpriteRenderer>();
                c.sprite = AmbientFx.SoftDotSprite;
                c.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, false);
                c.color = i % 3 == 0 ? new Color(1f, 0.95f, 0.90f, 0.85f) : new Color(1f, 1f, 1f, 0.9f);
                c.transform.SetParent(transform, false);
                c.transform.position = new Vector3(x, (north ? 0.5f : -0.6f) + i * 1.9f % 1.6f, z);
                c.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
                c.transform.localScale = new Vector3(size * 1.7f, size * 0.62f, 1f);
                c.gameObject.AddComponent<CloudDrift>().seed = i;
            }
        }
    }

    /// <summary>雲慢慢左右飄、上下起伏</summary>
    public class CloudDrift : MonoBehaviour
    {
        public int seed;
        Vector3 home;
        void Start() { home = transform.position; }
        void Update() { transform.position = home + new Vector3(Mathf.Sin(Time.time * 0.12f + seed) * 1.6f, Mathf.Sin(Time.time * 0.3f + seed * 1.7f) * 0.25f, 0f); }
    }
}
