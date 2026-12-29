using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 格拉姆撲擊的特效（第 31 批）。只管畫面和聲音，誰會受傷由 BossGram 決定，範圍跟紅圈一樣大。
    /// 蓄力：藍光和黑霧往身體聚，腳下先裂開。　撲出：蹬地炸開碎石，身體包著藍色彗星火焰，前爪拖出光痕，身後留下水晶殘影。
    /// 落地：四道發光的爪痕、一圈黑水晶刺出地面、碎石和衝擊波。最後一下和從霧裡撲出來的那一下最大。
    /// </summary>
    public static class GramFx
    {
        public static readonly Color Abyss = new Color(0.26f, 0.46f, 1f), Ice = new Color(0.72f, 0.90f, 1f), Deep = new Color(0.30f, 0.16f, 0.85f);
        static readonly Color Dark = new Color(0.03f, 0.04f, 0.12f, 0.80f), Gem = new Color(0.20f, 0.36f, 0.92f);

        /// <summary>蹲低瞄準：time 秒後撲出去</summary>
        public static void Crouch(Transform wolf, float h, float time, bool big)
        {
            Vector3 at = wolf.position, mid = at + Vector3.up * h * 0.5f;
            int n = big ? 16 : 10;
            for (int i = 0; i < n; i++)
            {
                Vector3 far = mid + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (h * (1.1f + i % 3 * 0.25f)) + Vector3.up * (i % 4 * 0.6f - 0.7f);
                SkillFx.Trail(far, mid + Vector3.up * 0.4f, Mathf.Max(0.12f, time * (0.55f + i % 3 * 0.2f)), i % 3 == 0 ? Ice : i % 3 == 1 ? Abyss : Deep, 0.24f, 3.2f);
            }
            PowerFx.Aura(at, Abyss, h * 0.62f, h * 0.30f, h * 0.55f, time + 0.05f, wolf);
            Mist(at + Vector3.up * 0.25f, big ? 14 : 8, 1.6f, 1.2f, 0.7f, -0.10f, h * 0.35f);
            Cracks(at, h * 0.55f, 0.8f);
            GameAudio.SfxAt("cast_ice", at, big ? 0.6f : 0.35f);
        }

        /// <summary>蹬地撲出去</summary>
        public static void Launch(Transform wolf, float h, Vector3 dir, float time, bool big)
        {
            Vector3 at = wolf.position; at.y = 0f; float k = big ? 1.3f : 1f;
            Cracks(at, h * 0.75f * k, 1.1f);
            NoxDiveFx.Rocks(at - dir * h * 0.2f, big ? 18 : 10, 7.5f * k, 0.36f);
            SkillFx.Shockwave(at, Ice, 0.4f, h * 1.0f * k, 0.32f); SkillFx.Shockwave(at, Abyss, 0.3f, h * 1.45f * k, 0.50f);
            PowerFx.Aura(at, Abyss, h * 0.18f, h * 0.62f * k, 1.1f * k, 0.38f);
            GramSpray.Spawn(at, -dir, 160f, big ? 16 : 10, h * 1.5f * k, 0.42f);
            Mist(at + Vector3.up * 0.3f - dir * 0.6f, 12, 4.5f, 1.5f, 0.8f, -0.1f, h * 0.3f);
            SkillFx.Shake(big ? 0.28f : 0.16f, 0.2f);
            GameAudio.SfxAt("wind", at, 0.7f, 0f); if (big) GameAudio.SfxAt("nox_dive1", at, 0.5f, 0f);
            GramDive.Wrap(wolf, h, dir, time, big);
        }

        /// <summary>落地。radius = 真正會受傷的範圍</summary>
        public static void Land(Vector3 at, Vector3 dir, float radius, bool big)
        {
            at.y = 0f; float k = big ? 1.35f : 1f;
            GramClaw.Spawn(at - dir * radius * (big ? 1.2f : 0.9f), dir, radius * (big ? 2.7f : 2.1f), radius * 0.36f, big ? 1.7f : 1.1f);
            Cracks(at, radius * 0.95f, big ? 1.9f : 1.2f);
            SkillFx.Shockwave(at, Ice, 0.5f, radius * 1.0f, 0.28f); SkillFx.Shockwave(at, Abyss, 0.4f, radius * 1.35f, 0.45f); if (big) SkillFx.Shockwave(at, Deep, 0.4f, radius * 1.8f, 0.65f);
            GramSpray.Spawn(at, dir, 360f, big ? 26 : 16, radius * 1.35f * k, big ? 0.62f : 0.45f);
            PowerFx.Aura(at, Abyss, radius * 0.35f, radius * 0.98f, 1.5f * k, 0.55f); PowerFx.Aura(at, Deep, radius * 0.5f, radius * 1.05f, 0.9f * k, 0.75f);
            NoxDiveFx.Rocks(at, big ? 24 : 12, big ? 9f : 7f, 0.38f);
            Mist(at + Vector3.up * 0.3f, big ? 20 : 12, 5f, 2.0f, 0.9f, -0.12f, radius * 0.5f);
            SkillFx.Burst(at + Vector3.up * 0.4f, Ice, big ? 40 : 22, 9f, 0.18f, 0.7f, 1.3f, true, true, true, radius * 0.3f);
            SkillFx.Flash(at + Vector3.up * 1.4f, Abyss, 9f * k, big ? 5f : 3f, 0.35f);
            GramSpikes.Ring(at, dir, radius, big ? 13 : 8, big ? 2.3f : 1.35f, Gem);
            if (big)
            {
                FxFocusLines.Spawn(at + Vector3.up, new Color(0.78f, 0.88f, 1f), 0.8f, 0.28f);
                GameAudio.SfxAt("nox_crash", at, 0.7f, 0f);
            }
            SkillFx.Shake(big ? 0.60f : 0.34f, big ? 0.42f : 0.26f);
            GameAudio.SfxAt("imp_ice", at, 0.8f, 0f);
        }

        /// <summary>黑霧：往上抬半張圖，才不會被地面切出一條線</summary>
        public static void Mist(Vector3 at, int n, float speed, float size, float life, float gravity, float radius)
        {
            var p = SkillFx.Burst(at, Dark, n, speed, size, life, gravity, false, false, false, radius); var s = p.shape; s.scale = new Vector3(1f, 0.3f, 1f);
            var r = p.GetComponent<ParticleSystemRenderer>(); r.pivot = new Vector3(0f, 0.42f, 0f); r.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, false);
        }

        /// <summary>地上的裂痕：黑色的縫，裡面透出藍光</summary>
        static void Cracks(Vector3 at, float r, float life)
        {
            Vector3 g = new Vector3(at.x, 0.075f, at.z);
            FxQuad.Spawn(SkillFxEx.Crack, g, new Color(0.02f, 0.03f, 0.10f, 0.95f), r * 1.8f, r * 2.1f, life, true, false);
            FxQuad.Spawn(SkillFxEx.Crack, g + Vector3.up * 0.012f, new Color(0.40f, 0.66f, 1f, 1f), r * 1.75f, r * 2.05f, life * 0.65f, true, true);
        }
    }

    /// <summary>撲在空中的時候：彗星火焰、前爪的光痕、背上水晶的光帶、水晶殘影</summary>
    [DefaultExecutionOrder(200)]
    public class GramDive : MonoBehaviour
    {
        Transform wolf, shell; SkinnedMeshRenderer skin; Material mat; float t, life, h, ghostT; Vector3 last; bool big;
        readonly List<TrailRenderer> tails = new List<TrailRenderer>();

        public static void Wrap(Transform wolf, float h, Vector3 dir, float time, bool big)
        {
            var c = new GameObject("GramDive").AddComponent<GramDive>();
            c.wolf = wolf; c.h = h; c.life = time; c.big = big; c.last = wolf.position; c.skin = wolf.GetComponentInChildren<SkinnedMeshRenderer>();
            c.transform.position = wolf.position; c.transform.rotation = Quaternion.LookRotation(dir);
            c.mat = NoxDiveFx.Mat(1, GramFx.Abyss, GramFx.Ice, GramFx.Deep, Vector4.zero);
            c.shell = PowerFx.Add(c.transform, NoxDiveComet.Cone, c.mat, new Vector3(0f, h * 0.48f, h * 0.95f), Quaternion.identity, new Vector3(h * 0.40f, h * 0.36f, h * (big ? 2.9f : 2.3f))).transform;
            var bones = new Dictionary<string, Transform>(); foreach (var x in wolf.GetComponentsInChildren<Transform>()) bones[x.name] = x;
            foreach (var n in new[] { "frontLeg.L_05", "frontLeg.R_05" }) if (bones.ContainsKey(n)) c.Tail(bones[n], GramFx.Ice, h * 0.16f, 0.34f);
            foreach (var n in new[] { "spine_01", "spine_03", "tail_05" }) if (bones.ContainsKey(n)) c.Tail(bones[n], n == "spine_03" ? GramFx.Abyss : GramFx.Deep, h * 0.24f, 0.30f);
        }

        void Tail(Transform bone, Color c, float width, float time) { var g = new GameObject("DiveTail").transform; g.SetParent(bone, false); tails.Add(PowerFx.Tail(g, c, width, time, 0.85f)); }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (wolf != null && t < life)
            {
                Vector3 p = wolf.position, d = p - last; last = p; transform.position = p;
                if (d.sqrMagnitude > 0.0004f && d.sqrMagnitude < 25f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.5f);
                ghostT -= Time.deltaTime;
                if (ghostT <= 0f && skin != null) { ghostT = big ? 0.055f : 0.075f; GramGhost.Spawn(skin, big ? 0.34f : 0.26f); }
            }
            var s = mat.GetVector("_State"); mat.SetVector("_State", new Vector4(t, 1f, 0.72f * Mathf.Clamp01(t / 0.06f) * (1f - Mathf.Clamp01((t - life) / 0.16f)), s.w));
            if (t >= life) foreach (var r in tails) if (r != null) r.emitting = false;
            if (t >= life + 0.5f) Destroy(gameObject);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); foreach (var r in tails) if (r != null) Destroy(r.gameObject); }
    }

    /// <summary>留在後面的水晶殘影：狼現在的樣子，很快淡掉</summary>
    public class GramGhost : MonoBehaviour
    {
        Material mat; Mesh mesh; float t, life;
        public static void Spawn(SkinnedMeshRenderer skin, float life)
        {
            var g = new GameObject("GramGhost").AddComponent<GramGhost>(); g.life = life;
            g.mesh = new Mesh(); skin.BakeMesh(g.mesh, true);
            g.mat = PowerFx.Mat(3, GramFx.Abyss, GramFx.Ice); g.mat.SetFloat("_ZW", 0f);
            g.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            PowerFx.Add(g.transform, g.mesh, g.mat, Vector3.zero, Quaternion.identity, skin.transform.lossyScale);
            g.Step(0f);
        }
        void Update() { Step(Time.deltaTime); }
        void Step(float dt)
        {
            t += dt; float k = Mathf.Clamp01(t / life); var s = mat.GetVector("_State");
            mat.SetVector("_State", new Vector4(0.42f * (1f - k) * (1f - k), 0f, 1f, s.w));
            if (t >= life) Destroy(gameObject);
        }
        void OnDestroy() { if (mat != null) Destroy(mat); if (mesh != null) Destroy(mesh); }
    }

    /// <summary>往外噴的光：一條一條沿著拋物線飛出去再落下，頭尾都是尖的，長短高低都不一樣</summary>
    public class GramSpray : MonoBehaviour
    {
        class One { public LineRenderer l; public Vector3 v; public float life; public Color c; }
        readonly List<One> all = new List<One>(); Vector3 at; float t, longest; const int N = 9; const float G = 17f, Lag = 0.024f;

        public static void Spawn(Vector3 at, Vector3 dir, float wide, int n, float reach, float life)
        {
            var s = new GameObject("GramSpray").AddComponent<GramSpray>(); s.at = at + Vector3.up * 0.15f;
            for (int i = 0; i < n; i++)
            {
                var o = new One { life = life * Random.Range(0.65f, 1.1f), c = i % 3 == 0 ? GramFx.Ice : i % 3 == 1 ? GramFx.Abyss : GramFx.Deep }; s.longest = Mathf.Max(s.longest, o.life);
                Vector3 d = Quaternion.Euler(0f, wide * ((i + 0.5f) / n - 0.5f) + Random.Range(-9f, 9f), 0f) * dir;
                o.v = d * reach / o.life * Random.Range(0.55f, 1.05f) + Vector3.up * G * 0.5f * o.life * Random.Range(0.75f, 1.35f);
                var g = new GameObject("Ray"); g.transform.SetParent(s.transform, false); o.l = g.AddComponent<LineRenderer>();
                o.l.sharedMaterial = SkillFx.Mat(SkillFx.Beam, true); o.l.positionCount = N; o.l.widthMultiplier = Random.Range(0.18f, 0.42f);
                o.l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0f)); o.l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.l.receiveShadows = false; s.all.Add(o);
            }
            s.Update();
        }

        void Update()
        {
            t += Time.deltaTime;
            foreach (var o in all)
            {
                for (int j = 0; j < N; j++) { float u = Mathf.Max(0f, t - j * Lag); Vector3 p = at + o.v * u - Vector3.up * G * 0.5f * u * u; p.y = Mathf.Max(0.08f, p.y); o.l.SetPosition(j, p); }
                float a = 1f - Mathf.Clamp01((t / o.life - 0.55f) / 0.45f); var c = o.c; c.a = a; o.l.startColor = Color.Lerp(c, new Color(1f, 1f, 1f, a), 0.35f); o.l.endColor = c;
            }
            if (t >= longest) Destroy(gameObject);
        }
    }

    /// <summary>地上四道爪痕：從後往前劃開，中間最亮，慢慢冷掉。貼著地面</summary>
    public class GramClaw : MonoBehaviour
    {
        readonly List<LineRenderer> dark = new List<LineRenderer>(), glow = new List<LineRenderer>(), core = new List<LineRenderer>();
        Vector3 from, dir, side; float len, gap, life, t; const int N = 14;

        public static void Spawn(Vector3 from, Vector3 dir, float len, float gap, float life)
        {
            var c = new GameObject("GramClaw").AddComponent<GramClaw>(); c.from = from; c.dir = dir; c.side = Vector3.Cross(Vector3.up, dir); c.len = len; c.gap = gap; c.life = life;
            for (int i = 0; i < 4; i++) { c.dark.Add(c.Line(false, 0.62f * gap)); c.glow.Add(c.Line(true, 0.80f * gap)); c.core.Add(c.Line(true, 0.26f * gap)); }
            c.Step(0f);
        }

        LineRenderer Line(bool add, float width)
        {
            var g = new GameObject("Claw").transform; g.SetParent(transform, false); g.rotation = Quaternion.Euler(90f, 0f, 0f);
            var l = g.gameObject.AddComponent<LineRenderer>(); l.sharedMaterial = SkillFx.Mat(SkillFx.Beam, add); l.alignment = LineAlignment.TransformZ; l.useWorldSpace = true; l.positionCount = N;
            l.widthMultiplier = width; l.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.30f, 1f), new Keyframe(0.62f, 0.75f), new Keyframe(1f, 0f));
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        void Update() { Step(Time.deltaTime); }
        void Step(float dt)
        {
            t += dt; float cut = Mathf.Clamp01(t / 0.10f), k = Mathf.Clamp01(t / life), a = 1f - k * k;
            for (int i = 0; i < 4; i++)
            {
                float off = (i - 1.5f) * gap, reach = len * (i == 0 || i == 3 ? 0.80f : 1f), start = i == 0 || i == 3 ? len * 0.12f : 0f;
                for (int j = 0; j < N; j++)
                {
                    float u = j / (N - 1f) * cut; Vector3 p = from + dir * (start + reach * u) + side * (off * (0.75f + 0.45f * u) + Mathf.Sin(u * Mathf.PI) * gap * 0.55f); p.y = 0.10f;
                    dark[i].SetPosition(j, p); p.y = 0.115f; glow[i].SetPosition(j, p); p.y = 0.13f; core[i].SetPosition(j, p);
                }
                Tint(dark[i], new Color(0.02f, 0.02f, 0.08f, 0.95f * a)); Tint(glow[i], new Color(0.24f, 0.44f, 1f, 0.95f * a)); Tint(core[i], new Color(0.86f, 0.95f, 1f, Mathf.Clamp01(1.3f - k * 1.9f)));
            }
            if (t >= life) Destroy(gameObject);
        }
        static void Tint(LineRenderer l, Color c) { l.startColor = c; l.endColor = c; }
    }

    /// <summary>落地時從地面刺出來的一圈黑水晶：往外斜，刺出來、停一下、碎掉沉回去</summary>
    public class GramSpikes : MonoBehaviour
    {
        class One { public Transform t; public Vector3 at, up; public float h, wait; }
        readonly List<One> all = new List<One>(); float t; bool broke;

        public static void Ring(Vector3 at, Vector3 dir, float radius, int n, float tall, Color c)
        {
            var g = new GameObject("GramSpikes").AddComponent<GramSpikes>(); float turn = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                float yaw = turn + (i + 0.5f) * 360f / n + Random.Range(-9f, 9f), r = radius * (i % 2 == 0 ? 0.88f : 0.66f); Vector3 o = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float h = tall * (i % 2 == 0 ? 1f : 0.62f) * Random.Range(0.8f, 1.15f); var turnUp = Quaternion.LookRotation(o) * Quaternion.Euler(i % 2 == 0 ? 34f : 20f, 0f, 0f);
                var one = new One { at = at + o * r, up = turnUp * Vector3.up, h = h, wait = i % 3 * 0.025f }; one.t = StorySky.Shard(g.transform, one.at, turnUp, h, i * 5 + 1, c); g.all.Add(one);
            }
            g.Update();
        }

        void Update()
        {
            t += Time.deltaTime;
            foreach (var o in all)
            {
                float u = t - o.wait, k = u < 0.10f ? Mathf.Clamp01(u / 0.10f) * 1.12f : u < 0.18f ? Mathf.Lerp(1.12f, 1f, (u - 0.10f) / 0.08f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.30f);
                o.t.position = o.at - o.up * o.h * 1.05f * (1f - k);
            }
            if (!broke && t > 0.60f) { broke = true; for (int i = 0; i < all.Count; i += 2) SkillFx.Burst(all[i].at + all[i].up * all[i].h * 0.6f, GramFx.Ice, 6, 3.2f, 0.13f, 0.5f, 1.2f, true); }
            if (t > 1.1f) Destroy(gameObject);
        }
    }
}
