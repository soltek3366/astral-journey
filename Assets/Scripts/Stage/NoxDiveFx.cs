using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 噬星魔龍「星墜俯衝」的特效（第 23 批）。只管畫面和聲音，誰會受傷還是由 BossNoxDragon 決定。
    /// 起飛：星光往身體聚 → 蹬地，地面炸裂。　預兆：天上打開星門，兩顆引路星沿著長條的邊線飛過去。
    /// 俯衝：魔龍包著彗星火焰衝出來，經過的地面裂開、掀起星火浪、碎岩和水晶。　三次都衝完：三道裂縫一起噴出星光。
    /// </summary>
    public static class NoxDiveFx
    {
        public static readonly Color Hot = new Color(1f, 0.90f, 0.62f), Rose = NoxDragonRig.Rose, Violet = NoxDragonRig.Violet, Gold = NoxDragonRig.Gold, Ember = new Color(1f, 0.46f, 0.24f);
        static readonly Color Stone = new Color(0.20f, 0.15f, 0.26f), Dust = new Color(0.42f, 0.30f, 0.48f, 0.55f);
        static Shader shader;
        static Mesh rock;
        static Material rockMat;

        /// <summary>mode：0 裂縫、1 彗星火焰、2 星火浪、3 星門</summary>
        public static Material Mat(int mode, Color color, Color core, Color edge, Vector4 size)
        {
            if (shader == null) shader = Resources.Load<Shader>("StarDive");
            var m = new Material(shader) { name = "StarDive" + mode };
            m.SetFloat("_Mode", mode);
            m.SetColor("_Color", color); m.SetColor("_Core", core); m.SetColor("_Edge", edge);
            m.SetVector("_Size", size);
            m.SetVector("_State", new Vector4(0f, 60f, 1f, Random.Range(0f, 40f)));
            return m;
        }

        /// <summary>先把圖、形狀、著色器、聲音準備好（變身的演出時叫一次），第一次起飛才不會頓一下</summary>
        public static void Warm(Transform parent, Vector3 at)
        {
            var root = new GameObject("DiveWarm").transform;
            root.SetParent(parent, false);
            root.position = at + Vector3.down * 0.5f;   // 藏在地面下，只畫幾格
            for (int i = 0; i < 4; i++)
            {
                var own = new GameObject("Warm").AddComponent<FxOwnMat>();
                own.transform.SetParent(root, false);
                own.mat = Mat(i, Rose, Hot, Violet, new Vector4(1f, 1f, 1f, 0f));
                PowerFx.Add(own.transform, i == 1 ? NoxDiveComet.Cone : Rock, own.mat, Vector3.zero, Quaternion.identity, Vector3.one * 0.2f);
            }
            Throw(RockSystem("WarmRocks"), root.position, Vector3.zero, 0.1f);
            FxQuad.Spawn(SkillFxEx.Crack, root.position, Color.black, 0.1f, 0.1f, 0.2f, true, false);
            foreach (var n in new[] { "soar", "fall", "dive1", "dive2", "dive3", "flare", "land" }) foreach (var c in GameAudio.ClipsOf("nox_" + n)) c.LoadAudioData();
            Object.Destroy(root.gameObject, 0.3f);
        }

        // ───────────────────────── 起飛 ─────────────────────────

        /// <summary>蹲低：星光從四面八方往身體聚</summary>
        public static void Gather(Vector3 at)
        {
            GameAudio.Sfx("nox_soar");
            for (int i = 0; i < 18; i++)
            {
                Vector3 far = at + Quaternion.Euler(0f, i * 20f + 5f, 0f) * Vector3.forward * (9f + i % 3 * 2f) + Vector3.up * (0.5f + i % 5 * 1.4f);
                SkillFx.Trail(far, at + Vector3.up * 3f, 0.32f, i % 3 == 0 ? Gold : i % 3 == 1 ? Rose : BossNox.Star, 0.7f, 2.6f);
            }
            PowerFx.Aura(at, Violet, 8f, 4.5f, 5f, 0.45f);
        }

        /// <summary>蹬地飛上去：地面炸裂，碎岩往四面八方噴</summary>
        public static void TakeOff(Vector3 at)
        {
            Crater(at, 7.5f);
            for (int i = 0; i < 6; i++) PowerFx.Blast(at + Quaternion.Euler(0f, i * 60f + 20f, 0f) * Vector3.forward * 4.2f + Vector3.up * (0.6f + i % 2 * 0.9f), i % 3 == 0 ? Violet : i % 3 == 1 ? Ember : Rose, 3.2f + i % 2 * 0.9f, 0.45f + i * 0.04f);
            PowerFx.Aura(at, Rose, 3f, 9.5f, 5.5f, 0.8f);
            PowerFx.Aura(at, Violet, 5f, 13f, 3.0f, 1.0f);
            FxPillar.Spawn(at, new Color(0.85f, 0.42f, 0.80f, 0.55f), 5.0f, 34f, 0.8f);
            Rocks(at, 34, 13f, 1.0f);
            SkillFx.Flash(at + Vector3.up * 3f, Ember, 22f, 1.8f, 0.45f);
            FxFocusLines.Spawn(at + Vector3.up * 2f, new Color(1f, 0.80f, 0.95f), 0.9f, 0.45f);
            SkillFx.Shake(0.65f, 0.7f);
        }

        /// <summary>地上一個炸開的坑：裂痕、三圈衝擊波、煙塵</summary>
        public static void Crater(Vector3 at, float radius)
        {
            Vector3 g = new Vector3(at.x, 0.08f, at.z);
            FxQuad.Spawn(SkillFxEx.Crack, g, new Color(0.05f, 0.02f, 0.10f, 0.95f), radius * 2.0f, radius * 2.4f, 2.4f, true, false);
            FxQuad.Spawn(SkillFxEx.Crack, g + Vector3.up * 0.01f, new Color(1f, 0.55f, 0.75f, 1f), radius * 1.9f, radius * 2.3f, 1.3f, true, true);
            for (int i = 0; i < 3; i++) SkillFx.Shockwave(at, i == 0 ? Hot : i == 1 ? Rose : Violet, 0.6f, radius * (1.3f + i * 0.45f), 0.40f + i * 0.2f);
            SkillFx.Burst(g + Vector3.up * 0.4f, Dust, 20, 6f, 2.8f, 1.2f, -0.12f, false, false, false, radius * 0.45f);
            SkillFx.Burst(g + Vector3.up * 0.4f, Gold, 46, 15f, 0.22f, 0.9f, 1.2f, true, true, true, radius * 0.35f);
        }

        /// <summary>龍頭衝到玩家身邊的那一下</summary>
        public static void Strike(Vector3 at)
        {
            Crater(at, 4.6f);
            PowerFx.Blast(at + Vector3.up * 1.0f, Ember, 4.4f, 0.45f);
            PowerFx.Aura(at, Ember, 2f, 8.0f, 3.6f, 0.60f);
            PowerFx.Aura(at, Violet, 3f, 10.5f, 2.2f, 0.75f);
            Rocks(at, 24, 13f, 1.1f);
            SkillFx.Flash(at + Vector3.up * 2f, Ember, 20f, 1.7f, 0.35f);
            FxFocusLines.Spawn(at + Vector3.up, new Color(1f, 0.86f, 0.95f), 1f, 0.30f);
            HitStop.Freeze(0.05f);
            SkillFx.Shake(0.85f, 0.55f);
        }

        /// <summary>回到漩渦、從下面再衝出來</summary>
        public static void Rise(Vector3 at)
        {
            Crater(at, 6.5f);
            PowerFx.Aura(at, Violet, 3f, 10f, 6f, 1.1f);
            FxPillar.Spawn(at, new Color(0.75f, 0.45f, 1f, 0.6f), 5f, 22f, 0.9f);
            Rocks(at, 22, 10f, 0.9f);
            SkillFx.Shake(0.5f, 0.9f);
        }

        /// <summary>累得趴下：整個身體砸在地上</summary>
        public static void Collapse(Vector3 at)
        {
            Crater(at, 5.5f);
            Rocks(at, 14, 7f, 0.8f);
            SkillFx.Burst(at + Vector3.up * 5f, BossNox.Star, 40, 7f, 0.30f, 1.8f, 0.5f, false, false, true, 4f);
            SkillFx.Shake(0.6f, 0.55f);
        }

        // ───────────────────────── 碎岩 ─────────────────────────

        /// <summary>一塊有稜有角的石頭：每一面都是平的</summary>
        static Mesh Rock
        {
            get
            {
                if (rock != null) return rock;
                float g = 1.618f;
                var p = new[] { new Vector3(-1,g,0), new Vector3(1,g,0), new Vector3(-1,-g,0), new Vector3(1,-g,0), new Vector3(0,-1,g), new Vector3(0,1,g), new Vector3(0,-1,-g), new Vector3(0,1,-g), new Vector3(g,0,-1), new Vector3(g,0,1), new Vector3(-g,0,-1), new Vector3(-g,0,1) };
                for (int i = 0; i < p.Length; i++) p[i] = Vector3.Scale(p[i].normalized * (0.36f + i * 7 % 5 * 0.055f), new Vector3(1.15f, 0.62f, 0.92f));   // 扁扁的、不整齊
                int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
                var v = new Vector3[f.Length]; var t = new int[f.Length];
                for (int i = 0; i < f.Length; i++) { v[i] = p[f[i]]; t[i] = i; }
                rock = new Mesh { name = "fx_rock", vertices = v, triangles = t };
                rock.RecalculateNormals();
                return rock;
            }
        }

        /// <summary>會飛起來、翻滾、再掉下去的碎岩（用一個粒子系統畫全部）</summary>
        public static ParticleSystem RockSystem(string name)
        {
            var ps = SkillFx.NewSystem(name, Vector3.zero, Color.white, 0f, 1f, 1.5f, 2.6f, false, false, 160);
            var main = ps.main;
            main.startRotation3D = true;
            main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = false;
            var sz = ps.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.08f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (rockMat == null) { rockMat = WorldBuilder.NewMaterial(); rockMat.name = "FxRock"; rockMat.color = Stone; }
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Rock;
            r.sharedMaterial = rockMat;
            r.alignment = ParticleSystemRenderSpace.World;
            Object.Destroy(ps.gameObject, 6f);
            ps.Play();
            return ps;
        }

        public static void Throw(ParticleSystem ps, Vector3 at, Vector3 v, float size)
        {
            if (ps == null) return;
            var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = Random.Range(0.9f, 1.4f), rotation3D = Random.insideUnitSphere * 180f, angularVelocity3D = Random.insideUnitSphere * 420f, startColor = Color.white };
            ps.Emit(e, 1);
        }

        public static void Rocks(Vector3 at, int count, float speed, float size)
        {
            var ps = RockSystem("FxRocks");
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward;
                Throw(ps, at + d * Random.Range(0.4f, 2.2f) + Vector3.up * 0.2f, d * speed * Random.Range(0.25f, 0.8f) + Vector3.up * speed * Random.Range(0.55f, 1.15f), size * Random.Range(0.35f, 1.25f));
            }
        }
    }

    /// <summary>一次俯衝：先是星門和引路星，Go 之後地面沿著路線裂開；裂縫會留著，等 Flare 一起噴出星光</summary>
    public class NoxDivePath : MonoBehaviour
    {
        static readonly List<NoxDivePath> live = new List<NoxDivePath>();
        /// <summary>場上還有幾道裂縫（測試用）</summary>
        public static int Count { get { return live.Count; } }

        Vector3 from, dir;
        float length, half, speed, t = -1f, head, gone, left, wait;
        int no;
        bool flared;
        Material crack, wake, gate, flare;
        Transform door;
        const float GateAt = 8.5f;   // 星門在長條的第幾公尺（太遠會在畫面外）
        ParticleSystem rocks;

        public static NoxDivePath Spawn(Transform parent, Vector3 from, Vector3 to, float half, float warn, int no)
        {
            var o = new GameObject("DivePath").AddComponent<NoxDivePath>();
            o.transform.SetParent(parent, false);
            o.from = from; o.length = (to - from).magnitude; o.dir = (to - from).normalized; o.half = half; o.wait = warn; o.no = no;
            o.transform.SetPositionAndRotation(new Vector3(from.x, 0f, from.z), Quaternion.LookRotation(o.dir));
            o.Gate(warn);
            live.Add(o);
            return o;
        }

        // 預兆：天上的星門＋兩顆沿著邊線飛的引路星
        void Gate(float warn)
        {
            GameAudio.Sfx("nox_fall", 1f, 0.3f);
            gate = NoxDiveFx.Mat(3, NoxDiveFx.Rose, NoxDiveFx.Hot, NoxDiveFx.Violet, Vector4.zero);
            var q = new Mesh { name = "DiveGate", vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 2, 3, 1 } };
            q.RecalculateNormals();
            meshes.Add(q);
            door = PowerFx.Add(transform, q, gate, new Vector3(0f, 5.5f, GateAt), Quaternion.identity, Vector3.one * 0.01f).transform;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * half;
            for (int i = -1; i <= 1; i += 2)
                PowerFx.Bolt(from + side * i + Vector3.up * 0.5f, from + dir * length + side * i + Vector3.up * 0.5f, warn * 0.62f, NoxDiveFx.Gold, 0.75f);
        }

        /// <summary>龍從星門衝出來，seconds 秒衝完全程</summary>
        public void Go(NoxDragonRig rig, float seconds)
        {
            t = 0f; head = 0f; speed = length / seconds;
            GameAudio.Sfx("nox_dive" + (no % 3 + 1));
            var v = new Vector3[4]; var uv = new Vector2[4];
            float w = half * 1.7f;
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -w : w, z = i < 2 ? 0f : length; v[i] = new Vector3(x, 0.075f + no * 0.004f, z); uv[i] = new Vector2(z, x); }
            crack = NoxDiveFx.Mat(0, NoxDiveFx.Rose, NoxDiveFx.Hot, NoxDiveFx.Violet, new Vector4(half, length, 0f, 0.42f));
            Add("Crack", v, uv, null, new[] { 0, 2, 1, 2, 3, 1 }, crack);
            wake = NoxDiveFx.Mat(2, NoxDiveFx.Ember, NoxDiveFx.Hot, NoxDiveFx.Rose, new Vector4(3.6f, length, 5.5f, 0f));
            Walls("Wake", wake);
            rocks = NoxDiveFx.RockSystem("DiveRocks");
            NoxDiveComet.Wrap(rig, seconds * 1.35f);
            Vector3 g = from + dir * GateAt + Vector3.up * 5f;
            SkillFx.Glow(g, NoxDiveFx.Rose, 4f, 15f, 0.30f);
            SkillFx.Flash(g, NoxDiveFx.Rose, 24f, 1.6f, 0.4f);
            SkillFx.Burst(g, NoxDiveFx.Gold, 40, 18f, 0.35f, 0.9f, 0.3f);
        }

        // 裂縫兩邊各一片往外翻的浪
        void Walls(string name, Material mat)
        {
            const int N = 48, M = 6;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i <= N; i++)
                    for (int j = 0; j <= M; j++)
                    {
                        int k = v.Count;
                        v.Add(new Vector3(s * (0.4f + j * 0.5f), j * 0.8f, length * i / N)); n.Add(new Vector3(s, 0f, 0f)); uv.Add(new Vector2(length * i / N, (float)j / M));
                        if (i < N && j < M) tri.AddRange(new[] { k, k + 1, k + M + 1, k + 1, k + M + 2, k + M + 1 });
                    }
            Add(name, v.ToArray(), uv.ToArray(), n.ToArray(), tri.ToArray(), mat);
        }

        readonly List<Mesh> meshes = new List<Mesh>();
        void Add(string name, Vector3[] v, Vector2[] uv, Vector3[] n, int[] tri, Material mat)
        {
            var m = new Mesh { name = name, vertices = v, uv = uv, triangles = tri };
            if (n != null) m.normals = n; else m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(0f, 2f, length * 0.5f), new Vector3(16f, 14f, length + 4f));
            meshes.Add(m);
            PowerFx.Add(transform, m, mat, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        /// <summary>三次都衝完：每一道裂縫同時噴出星光，然後慢慢合起來</summary>
        public static void FlareAll()
        {
            if (live.Count == 0) return;
            GameAudio.Sfx("nox_flare");
            SkillFx.Shake(0.7f, 0.8f);
            foreach (var p in live) if (p != null) p.Flare();
        }

        void Flare()
        {
            if (flared || t < 0f) return;
            flared = true; left = 0f;
            flare = NoxDiveFx.Mat(2, new Color(1f, 0.62f, 0.22f), NoxDiveFx.Hot, NoxDiveFx.Rose, new Vector4(1.8f, length, 13f, 0f));
            Walls("Flare", flare);
            for (float d = 6f; d < length - 5f; d += 5.5f)
            {
                Vector3 at = from + dir * d;
                FxStreak.Spawn(at, at + Vector3.up * (14f + d % 3f * 2.5f), Mathf.Repeat(d, 11f) < 5.5f ? NoxDiveFx.Gold : NoxDiveFx.Violet, 0.9f, 0.50f + d % 7f * 0.05f);
                SkillFx.Burst(at + Vector3.up * 0.4f, d % 2f < 1f ? NoxDiveFx.Gold : BossNox.Star, 14, 14f, 0.26f, 1.3f, 0.5f, true, true, true, 0.6f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            gone += dt;
            if (door != null)
            {
                float k = t < 0f ? Mathf.SmoothStep(0f, 1f, gone / (wait * 0.8f)) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.45f);
                door.localScale = Vector3.one * Mathf.Max(0.01f, 17f * k);
                Set(gate, gone, 1f, k);
                if (t > 0.75f) { Destroy(door.gameObject); door = null; }
            }
            if (t < 0f) { if (gone > 6f) Destroy(gameObject); return; }
            t += dt;
            float was = head; head = Mathf.Min(length, t * speed);
            for (int i = Mathf.CeilToInt(was); i < head; i++) if (i >= 3 && i <= length - 3f) Break(i);
            if (flared) left += dt;
            else if (gone > 11f) { flared = true; left = 0f; }   // 沒有等到 Flare（魔龍先倒下了）：自己合起來
            Set(crack, t, speed, 1f - Mathf.Clamp01((left - 0.5f) / 0.9f));
            Set(wake, t, speed, 1f);
            if (flare != null) Set(flare, left, 260f, 1f);
            if (flared && left > 2.2f) Destroy(gameObject);
        }

        static void Set(Material m, float time, float speed, float alpha) { var s = m.GetVector("_State"); m.SetVector("_State", new Vector4(time, speed, alpha, s.w)); }

        // 每前進一公尺：碎岩往兩邊噴；隔幾公尺炸一次、長一叢水晶
        void Break(int d)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir), at = from + dir * d;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                NoxDiveFx.Throw(rocks, at + side * s * Random.Range(0.3f, 1.4f) + Vector3.up * 0.2f, side * s * Random.Range(2f, 6.5f) + dir * Random.Range(2f, 8f) + Vector3.up * Random.Range(6f, 13f), Random.Range(0.35f, 1.35f));
            }
            if (d % 5 == 0)
            {
                int k = d / 5; Vector3 p = at + side * (k % 2 == 0 ? 1.7f : -1.7f);
                PowerFx.Blast(p + Vector3.up * 0.8f, k % 2 == 0 ? NoxDiveFx.Ember : NoxDiveFx.Violet, 2.8f + k % 3 * 0.5f, 0.48f);
                SkillFx.Burst(p + Vector3.up * 0.3f, NoxDiveFx.Gold, 12, 13f, 0.20f, 0.8f, 1.4f, true, true, true, 0.8f);
                SkillFx.Burst(p + Vector3.up * 0.3f, new Color(0.40f, 0.28f, 0.46f, 0.45f), 4, 3f, 2.6f, 1.1f, -0.1f, false, false, false, 1.0f);
            }
            if (d % 7 == 3) PowerFx.Cluster(transform.parent, at + side * (d % 2 == 0 ? 1.9f : -1.9f), 1.9f, 4, d % 14 == 3 ? NoxDiveFx.Rose : NoxDiveFx.Violet, d + no * 5).gameObject.AddComponent<FxSink>();
        }

        void OnDestroy()
        {
            live.Remove(this);
            foreach (var m in new[] { crack, wake, gate, flare }) if (m != null) Destroy(m);
            foreach (var m in meshes) if (m != null) Destroy(m);
        }
    }

    /// <summary>包在魔龍外面的彗星火焰：前面一層尖尖的火殼，後面拖著五條光帶、一路灑星星</summary>
    [DefaultExecutionOrder(200)]
    public class NoxDiveComet : MonoBehaviour
    {
        NoxDragonRig rig;
        Material mat;
        float t, life;
        Vector3 last;
        Transform shell;
        TrailRenderer[] tail;
        ParticleSystem spark;

        const int A = 44, B = 22;
        static Mesh cone;
        /// <summary>前面圓圓尖尖、後面張開的火殼：頭在原點，往 -z 長 1，半徑 1</summary>
        public static Mesh Cone
        {
            get
            {
                if (cone != null) return cone;
                var v = new Vector3[(A + 1) * (B + 1)]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var tri = new List<int>();
                for (int j = 0; j <= B; j++)
                    for (int i = 0; i <= A; i++)
                    {
                        float y = (float)j * j / (B * B), a = i * Mathf.PI * 2f / A, r = Mathf.Sqrt(y); int k = j * (A + 1) + i;
                        Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        v[k] = o * r - Vector3.forward * y; n[k] = (o + Vector3.forward * (0.5f / Mathf.Max(0.12f, r))).normalized; uv[k] = new Vector2((float)i / A, y);
                        if (i < A && j < B) tri.AddRange(new[] { k, k + 1, k + A + 1, k + 1, k + A + 2, k + A + 1 });
                    }
                cone = new Mesh { name = "fx_comet", vertices = v, normals = n, uv = uv, triangles = tri.ToArray() };
                return cone;
            }
        }

        public static NoxDiveComet Wrap(NoxDragonRig rig, float life)
        {
            var c = new GameObject("NoxDiveComet").AddComponent<NoxDiveComet>();
            c.rig = rig; c.life = life; c.last = rig.HeadAt;
            c.transform.position = rig.HeadAt;
            c.transform.rotation = Quaternion.Euler(0f, rig.Yaw, 0f);
            c.mat = NoxDiveFx.Mat(1, NoxDiveFx.Ember, NoxDiveFx.Hot, NoxDiveFx.Rose, Vector4.zero);
            c.shell = PowerFx.Add(c.transform, Cone, c.mat, new Vector3(0f, 0f, 5.0f), Quaternion.identity, new Vector3(8.2f, 6.0f, 21f)).transform;
            c.tail = new TrailRenderer[5];
            for (int i = 0; i < 5; i++)
            {
                var g = new GameObject("Ribbon").transform;
                g.SetParent(c.transform, false);
                g.localPosition = new Vector3((i - 2) * 2.6f, i == 2 ? 0.4f : 0.9f + Mathf.Abs(i - 2) * 0.4f, -Mathf.Abs(i - 2) * 1.6f);
                c.tail[i] = PowerFx.Tail(g, i == 2 ? NoxDiveFx.Hot : i % 2 == 1 ? NoxDiveFx.Rose : NoxDiveFx.Violet, i == 2 ? 3.4f : 1.7f, 0.42f, 0.8f);
            }
            c.spark = SkillFx.NewSystem("DiveSparks", rig.HeadAt, NoxDiveFx.Gold, 5f, 0.5f, 0.9f, 0.4f, false, true, 260);
            c.spark.transform.SetParent(c.transform, false);
            c.spark.transform.localPosition = Vector3.zero;
            var em = c.spark.emission; em.rateOverTime = 0f; em.rateOverDistance = 4f;
            var sh = c.spark.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 3f;
            var main = c.spark.main; main.duration = life; main.stopAction = ParticleSystemStopAction.None;
            c.spark.Play();
                        return c;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (rig != null && t < life)
            {
                Vector3 p = rig.HeadAt, d = p - last;
                if (d.sqrMagnitude > 0.01f && d.sqrMagnitude < 100f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.6f);
                transform.position = p; last = p;
            }
            float k = Mathf.Clamp01(t / 0.10f) * (1f - Mathf.Clamp01((t - life * 0.72f) / (life * 0.28f)));
            var s = mat.GetVector("_State");
            mat.SetVector("_State", new Vector4(t, 1f, k, s.w));
            if (t >= life && shell != null) { Destroy(shell.gameObject); shell = null; foreach (var r in tail) r.emitting = false; }
            if (t >= life + 1.0f) Destroy(gameObject);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
