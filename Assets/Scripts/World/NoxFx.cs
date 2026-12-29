using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 諾克斯兩個大招用的黑色星星（第 19 批）：中間全黑、外圍一圈紫光，光點不停往裡面掉，外面有發亮的星星繞著轉。
    /// 「終焉」時掛在天上越長越大，最後掉下來；「萬星歸墟」時浮在場地中央，把周圍的東西往裡面吸。諾克斯倒下就自己消失。
    /// </summary>
    public class NoxDarkStar : MonoBehaviour
    {
        Monster owner;
        Transform ball, halo;
        Transform[] stars;
        ParticleSystem gather;
        FxDuelDim dim;
        float t, now = 0.05f, want = 1f, speed = 1f, shown, ring = 1f;
        bool gone;

        /// <summary>現在多大（公尺，直徑）</summary>
        public float Size { get { return now; } }

        public static NoxDarkStar Spawn(Transform parent, Monster owner, Vector3 at, int count)
        {
            var go = new GameObject("NoxDarkStar");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var s = go.AddComponent<NoxDarkStar>();
            s.owner = owner;
            s.ball = PowerFx.Orb(go.transform, BossNox.Violet, 1f, false);
            var mat = s.ball.GetComponent<FxOwnMat>().mat;
            mat.SetColor("_Color", new Color(0.46f, 0.14f, 0.92f));
            mat.SetColor("_Core", new Color(0f, 0f, 0.015f));   // 裡面是黑的，只有邊緣發光
            s.halo = s.ball.Find("Halo");
            s.halo.GetComponent<SpriteRenderer>().color = new Color(0.40f, 0.18f, 1f, 0.55f);
            s.stars = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var o = new GameObject("Star" + i).transform;
                o.SetParent(go.transform, false);
                var own = o.gameObject.AddComponent<FxOwnMat>();
                Color c = i % 2 == 0 ? BossNox.Star : new Color(1f, 0.86f, 0.55f);
                own.mat = PowerFx.Mat(3, c, Color.white);
                foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })   // 六個角的星星
                    PowerFx.Add(o, PowerFx.GemMesh, own.mat, Vector3.zero, Quaternion.FromToRotation(Vector3.up, d), new Vector3(0.75f, 0.62f, 0.75f));
                PowerFx.Tail(o, c, 0.55f, 0.55f, 0.85f);
                s.stars[i] = o;
            }
            var ps = SkillFx.NewSystem("NoxGather", at, BossNox.Violet, 0f, 0.42f, 0.8f, 0f, true, true, 160);
            ps.transform.SetParent(go.transform, false);
            var main = ps.main;
            main.loop = true; main.startSpeed = -8.5f; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission; em.rateOverTime = 70f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 7f; sh.radiusThickness = 0.2f;
            ps.Play();
            s.gather = ps;
            s.dim = FxDuelDim.Spawn(new Vector3(at.x, 0f, at.z), 0.55f);
            s.Step(0f);
            return s;
        }

        /// <summary>慢慢變成 size 公尺；ringSize = 外面的星星繞多大圈（星星大小的倍數）；rate = 每秒靠近幾成</summary>
        public void Grow(float size, float ringSize, float rate) { want = size; ring = ringSize; speed = rate; }

        public Vector3 StarAt(int i) { return stars[i % stars.Length].position; }

        void Update()
        {
            if (owner == null || owner.IsDead) { Vanish(); return; }
            Step(Time.deltaTime);
        }

        void Step(float dt)
        {
            t += dt;
            now = Mathf.Lerp(now, want, 1f - Mathf.Exp(-speed * dt));
            shown = Mathf.Lerp(shown, ring, 1f - Mathf.Exp(-2.2f * dt));
            float beat = 1f + Mathf.Sin(t * 7f) * 0.025f;
            ball.localScale = Vector3.one * now * beat;
            for (int i = 0; i < stars.Length; i++)
            {
                float k = Mathf.Clamp01(t * 6f - i * 0.8f), a = t * (1.5f + 1.2f / Mathf.Max(0.4f, shown)) + i * Mathf.PI * 2f / stars.Length;   // 一顆一顆亮起來，越靠近轉得越快
                float r = now * 0.5f * shown + 0.6f + Mathf.Sin(t * 1.7f + i) * 0.25f;
                stars[i].localPosition = Quaternion.Euler(16f, 0f, -12f) * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 2f + i) * 0.35f, Mathf.Sin(a) * r);
                stars[i].localScale = Vector3.one * k * Mathf.Clamp(shown * 0.8f, 0.35f, 1f);
                stars[i].localRotation = Quaternion.Euler(t * 90f + i * 40f, t * 130f, 0f);
            }
            if (dim != null) dim.Move(new Vector3(transform.position.x, 0f, transform.position.z));
        }

        public void Vanish()
        {
            if (gone) return;
            gone = true;
            if (dim != null) dim.Release();
            Destroy(gameObject);
        }

        void OnDestroy() { if (dim != null) dim.Release(); }
    }

    /// <summary>「終焉」時的一圈星光：站在裡面才擋得住。快熄滅時會一閃一閃</summary>
    public class NoxLight : MonoBehaviour
    {
        FxZone zone;
        Transform dome;
        Material mat;
        float t;
        bool gone;
        public const float Radius = 3.1f;
        /// <summary>第幾秒熄滅</summary>
        public float Ends;

        public static NoxLight Spawn(Transform parent, Vector3 at, float ends)
        {
            var go = new GameObject("NoxLight");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, 0f, at.z);
            var l = go.AddComponent<NoxLight>();
            l.Ends = ends;
            Color c = new Color(0.45f, 0.85f, 1f);
            l.zone = FxZone.Circle(go.transform, go.transform.position, Radius, c, Color.white, 0f);
            l.zone.K = 1f;
            l.dome = PowerFx.Shield(go.transform, c, Radius, Vector3.zero);
            l.mat = l.dome.GetComponent<FxOwnMat>().mat;
            SkillFx.Sparkle(go.transform, new Color(0.75f, 0.95f, 1f), 2.4f, 22f, 0.2f).transform.localPosition = Vector3.up * 0.4f;
            SkillFx.Shockwave(go.transform.position, c, 0.3f, Radius * 1.3f, 0.5f);
            return l;
        }

        public bool Inside(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; return !gone && d.magnitude <= Radius; }

        void Update()
        {
            if (gone) return;
            t += Time.deltaTime;
            float left = Ends - t, a = Mathf.Clamp01(t * 4f);
            if (left < 0.9f && Ends < 90f) a *= 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 11f));   // 快熄了
            zone.Alpha(a);
            var s = mat.GetVector("_State");
            mat.SetVector("_State", new Vector4(a * 0.5f, 0f, 1f, s.w));
            dome.localScale = Vector3.one * Mathf.Clamp01(t * 5f);
            if (left <= 0f) Out();
        }

        public void Out()
        {
            if (gone) return;
            gone = true;
            SkillFx.Burst(transform.position + Vector3.up, new Color(0.6f, 0.9f, 1f), 26, 4f, 0.2f, 0.6f, 1f);
            Destroy(gameObject);
        }
    }

    public static class NoxFx
    {
        /// <summary>「終焉」落地：黑色的火球吞掉整個場地，星星往四面八方噴出去</summary>
        public static void EndBlast(Vector3 at, float size)
        {
            Vector3 up = at + Vector3.up * 1.2f;
            Color deep = new Color(0.42f, 0.16f, 0.95f);
            PowerFx.Blast(up, deep, size * 0.75f, 0.85f);
            PowerFx.Blast(up, new Color(0.45f, 0.40f, 1f), size * 0.22f, 0.30f);
            PowerFx.Aura(at, deep, size * 0.12f, size * 0.5f, 6f, 1.0f);
            FxPillar.Spawn(at, new Color(0.42f, 0.22f, 0.95f, 0.55f), size * 0.18f, 26f, 1.2f);
            FxPillar.Spawn(at, new Color(0.65f, 0.65f, 1f, 0.5f), size * 0.05f, 26f, 0.7f);
            for (int i = 0; i < 3; i++) SkillFx.Shockwave(at, i == 1 ? BossNox.Star : deep, 0.5f, size * (0.55f + i * 0.14f), 0.55f + i * 0.2f);
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 22.5f + 7f, 0f) * Vector3.forward;
                SkillFx.Trail(up, at + d * size * 0.55f + Vector3.up * (1.2f + i % 4 * 1.3f), 0.45f, i % 2 == 0 ? BossNox.Star : BossNox.Violet, 0.75f, 2.4f);
            }
            SkillFx.Burst(up, BossNox.Star, 60, 13f, 0.32f, 1.1f, 0.6f);
            SkillFx.Flash(up, new Color(0.45f, 0.30f, 1f), size, 1.4f, 0.5f);
            FxFocusLines.Spawn(up, new Color(0.80f, 0.75f, 1f), 1f, 0.5f);
            SkillFx.Shake(0.65f, 0.7f);
            HitStop.Freeze(0.09f);
            GameAudio.Sfx("boom");
            GameAudio.Sfx("thunder");
        }

        /// <summary>「萬星歸墟」的一道星光：從黑色星星射到場地邊</summary>
        public static void StarLance(Vector3 from, Vector3 dir, float length)
        {
            Vector3 a = new Vector3(from.x, 1.2f, from.z), b = a + dir * length;
            FxStreak.Spawn(a, b, new Color(0.62f, 0.78f, 1f), 1.7f, 0.35f);
            FxStreak.Spawn(a, b, Color.white, 0.6f, 0.28f);
            PowerFx.Bolt(a, b, 0.22f, BossNox.Star, 1.0f);
            for (float d = 4f; d < length; d += 4.5f) SkillFx.Glow(a + dir * d, BossNox.Violet, 1.4f, 0.4f, 0.4f);
        }
    }
}
