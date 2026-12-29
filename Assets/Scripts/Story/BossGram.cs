using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 序章的魔王「深淵魔狼　格拉姆」（第 31 批）：連撲三次，撲完會喘氣；躲進黑霧裡只剩兩隻眼睛，再從霧裡撲出來。
    /// 血量剩一半：對著天空的裂縫嚎叫，叫來兩隻小狼，黑水晶從每個人腳下長出來。血量打完不會死，會倒下來等艾倫伸手（StoryShow.cs）。
    /// </summary>
    public class BossGram : StageBoss
    {
        static readonly Color Abyss = new Color(0.36f, 0.52f, 1f), Eye = new Color(1f, 0.30f, 0.42f);
        const float PounceR = 2.6f, FogR = 3.0f, SpikeR = 1.9f;

        enum Act { Rest, Pounce, Tired, Fog, Leap, Howl }

        Act act = Act.Rest;
        float t, dur, restLeft = 1.0f, spin, spikeT;
        int count, left, spikes;
        bool enraged, howlNext, air;
        Vector3 from, to;
        PlayerController prey;
        ParticleSystem mist; SpriteRenderer[] eyes; Renderer[] body;
        Vector3 center; float halfX = 12f, halfZ = 10f;

        /// <summary>血量打完了：倒在地上，等劇情接手</summary>
        public bool Beaten { get; private set; }
        public bool Tired { get { return act == Act.Tired; } }
        public bool Hidden { get { return act == Act.Fog; } }
        protected override bool CanFall { get { return act == Act.Rest; } }
        protected override int Weary { get { return Beaten ? 2 : Tired ? 1 : 0; } }
        public override string Status { get { return Tired ? "喘氣中！傷害 1.5 倍" : Hidden ? "躲在黑霧裡。看牠的眼睛" : null; } }
        public override int OnHurt(int dmg) { return Beaten ? 0 : Tired ? Mathf.RoundToInt(dmg * 1.5f) : Hidden ? Mathf.Max(1, dmg / 4) : dmg; }
        public override bool Revive()
        {
            if (!Beaten) { Beaten = true; Show(true); transform.position = Ground(transform.position); if (mist != null) mist.Stop(); foreach (var w in AttackWarn.All.ToArray()) if (w != null) Destroy(w.gameObject); }
            return true;
        }

        /// <summary>場地：中心和一半的寬、深</summary>
        public void Arena(Vector3 c, float hx, float hz) { center = c; halfX = hx; halfZ = hz; }
        protected override Vector3 Clamp(Vector3 p) { p.x = Mathf.Clamp(p.x, center.x - halfX, center.x + halfX); p.z = Mathf.Clamp(p.z, center.z - halfZ, center.z + halfZ); return p; }

        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            center = transform.position;
            body = GetComponentsInChildren<Renderer>();
            Dress();
        }

        /// <summary>背上的水晶、眼睛的紅光、腳邊的黑霧</summary>
        void Dress()
        {
            float h = m.Height;
            Crystals(h);
            eyes = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++) { eyes[i] = StorySky.Halo(transform, new Vector3((i == 0 ? -1f : 1f) * h * 0.13f, h * 0.55f, h * 0.55f), h * 0.36f, Eye); }
            mist = StorySky.Smoke(transform, transform.position + Vector3.up * 0.5f, true);
            var e = mist.emission; e.rateOverTime = 9f;
            body = GetComponentsInChildren<Renderer>();
        }

        /// <summary>
        /// 背上的水晶：沿著背脊一排，中間最高、往尾巴越來越小，全部往後斜；兩旁再冒出一些小的。
        /// 每一根都從模型表面往裡面埋一段，掛在最近的那節背骨上，趴下來、跑起來都跟著身體。
        /// </summary>
        void Crystals(float h)
        {
            var skin = GetComponentInChildren<SkinnedMeshRenderer>(); var spine = new List<Transform>();
            foreach (var x in GetComponentsInChildren<Transform>()) if (x.name.StartsWith("spine_0")) spine.Add(x);
            if (skin == null || spine.Count < 3) return;
            spine.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            var bake = new Mesh(); skin.BakeMesh(bake, true); var v = bake.vertices; var to = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
            Destroy(bake);
            Vector3 front = transform.InverseTransformPoint(spine[2].position), rear = transform.InverseTransformPoint(spine[0].position), back = rear - front; back.y = 0f; back.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, back); front -= back * h * 0.02f; rear += back * h * 0.05f;
            var rng = new System.Random(31); System.Func<float, float> rand = x => ((float)rng.NextDouble() * 2f - 1f) * x;
            float[] tall = { 0.13f, 0.20f, 0.285f, 0.25f, 0.19f, 0.15f, 0.10f, 0.07f }; Color c = new Color(0.10f, 0.17f, 0.50f);
            for (int i = 0; i < tall.Length; i++)
            {
                float u = i / (tall.Length - 1f); Vector3 mid = Vector3.Lerp(front, rear, u);
                var big = Grow(v, mid + side * h * (i % 2 == 0 ? 0.016f : -0.016f), h * tall[i], 34f + u * 18f + rand(4f), (i % 2 == 0 ? 6f : -6f) + rand(4f), back, side, spine, 40 + i, c);
                if (i == 2 || i == 4) StorySky.Halo(big, new Vector3(0f, 0.45f, 0f), 1.3f, new Color(0.25f, 0.45f, 1f, 0.20f));
                if (i == 0 || i == tall.Length - 1) continue;
                for (int d = -1; d <= 1; d += 2)
                {
                    Grow(v, mid + side * d * h * (0.060f + rand(0.008f)) + back * h * rand(0.02f), h * (tall[i] * 0.52f + rand(0.012f)), 38f + rand(8f), d * (30f + rand(6f)), back, side, spine, 60 + i * 2 + d, c);
                }
            }
        }

        /// <summary>在背上的 at 這個位置長一根：找那裡最高的表面，往後斜 lean 度、往旁邊斜 tilt 度</summary>
        Transform Grow(Vector3[] v, Vector3 at, float size, float lean, float tilt, Vector3 back, Vector3 side, List<Transform> spine, int seed, Color c)
        {
            float top = -99f, r = m.Height * 0.045f;
            for (int k = 0; k < 4 && top < 0f; k++, r *= 1.5f) foreach (var p in v) if (p.y > top && (p.x - at.x) * (p.x - at.x) + (p.z - at.z) * (p.z - at.z) < r * r) top = p.y;
            at.y = top;
            Vector3 up = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, back)) * Vector3.up; up = Quaternion.AngleAxis(-tilt, back) * up;
            if (Vector3.Dot(up, side) * tilt < 0f) up = Vector3.Reflect(up, side);
            var s = StorySky.Shard(transform, at - up * size * 0.10f, Quaternion.LookRotation(Vector3.ProjectOnPlane(back, up), up), size, seed, c);
            Transform near = spine[0]; foreach (var x in spine) if ((x.position - s.position).sqrMagnitude < (near.position - s.position).sqrMagnitude) near = x;
            s.SetParent(near, true);
            return s;
        }
        void Show(bool on)
        {
            foreach (var r in body) if (r != null && !(r is ParticleSystemRenderer) && !(r is SpriteRenderer)) r.enabled = on;
            if (mist != null) { var e = mist.emission; e.rateOverTime = on ? 9f : 60f; }
        }

        PlayerController Pick()
        {
            var l = new List<PlayerController>();
            foreach (var q in PlayerController.Members) if (q != null && !q.IsDead) l.Add(q);
            return l.Count == 0 ? P : Random.value < 0.6f && !P.IsDead ? P : l[Random.Range(0, l.Count)];     // 比較常盯著你
        }

        public override void Tick(float dt)
        {
            if (Beaten) return;
            if (P == null || P.IsDead) return;
            if (prey == null || prey.IsDead) prey = Pick();
            if (!enraged && Rage)
            {
                enraged = howlNext = true;
                GameUI.Banner("格拉姆對著天空的裂縫嚎叫", "黑水晶會從腳下長出來", new Color(0.55f, 0.70f, 1f));
                SkillFx.Shockwave(transform.position, Abyss, 0.5f, 7f, 0.6f);
            }
            t += dt; Spikes(dt);
            if (act != Act.Pounce && act != Act.Leap && act != Act.Fog) PushPlayer(1.9f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt;
                    m.LookAt(prey.transform.position);
                    if (Flat(prey.transform.position - transform.position) > 4.5f) m.Walk(prey.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Pounce: case Act.Leap:     // 前半段蹲低瞄準，後半段撲過去
                {
                    float k = Mathf.Clamp01((t / dur - 0.45f) / 0.55f), r = act == Act.Leap ? FogR : PounceR;
                    bool last = act == Act.Leap || left <= 1; Vector3 way = Ground(to - from); way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
                    if (act == Act.Leap && k > 0f) Show(true);
                    if (k > 0f && !air) { air = true; GramFx.Launch(transform, m.Height, way, dur - t, last); }
                    Vector3 p = Vector3.Lerp(from, to, k); p.y = Mathf.Sin(k * Mathf.PI) * 2.1f;
                    transform.position = p; m.LookAt(to);
                    if (k > 0f) m.MarkMoving();
                    if (t < dur) break;
                    HitArea(to, r, act == Act.Leap ? 1.25f : 1f, Abyss); GramFx.Land(to, way, r, last);
                    if (act == Act.Pounce && --left > 0) { BeginPounce(); break; }
                    act = Act.Tired; t = 0f; dur = enraged ? 2.3f : 2.9f;
                    break;
                }

                case Act.Tired:
                    if (Mathf.Floor(t * 2.5f) != Mathf.Floor((t - dt) * 2.5f)) SkillFx.Glow(transform.position + transform.forward * 1.6f + Vector3.up * (m.Height * 0.6f), new Color(0.6f, 0.7f, 1f), 0.4f, 1.4f, 0.5f);
                    if (t >= dur) Rest(0.5f);
                    break;

                case Act.Fog:       // 在霧裡繞著人走，只看得到眼睛
                {
                    spin += dt * 1.5f;
                    Vector3 c = prey.transform.position, w = Clamp(c + new Vector3(Mathf.Cos(spin), 0f, Mathf.Sin(spin)) * 6.2f);
                    transform.position = Vector3.MoveTowards(Ground(transform.position), Ground(w), 9f * dt);
                    m.LookAt(c); m.MarkMoving();
                    if (t < dur) break;
                    act = Act.Leap; t = 0f; dur = enraged ? 0.95f : 1.1f; air = false;
                    from = Ground(transform.position); to = Ground(Clamp(prey.transform.position));
                    WarnAt(to, FogR, dur); GameAudio.SfxAt("roar", transform.position, 0.6f);
                    m.PlayAttack(dur + 0.35f, dur, dur * 0.55f);
                    break;
                }

                case Act.Howl:
                    if (t < dur) break;
                    if (Pack() == 0) for (int i = 0; i < 2; i++) StoryShow.Call("gram_cub", Clamp(transform.position + Quaternion.Euler(0f, i == 0 ? 80f : -80f, 0f) * transform.forward * 4.5f)).Aggro();
                    spikes = 3; spikeT = 0f;
                    SkillFx.Shake(0.3f, 0.4f);
                    Rest(1.4f);
                    break;
            }
            float glow = 0.75f + 0.25f * Mathf.Sin(Time.time * 7f);
            foreach (var e in eyes) if (e != null) { var c = Eye; c.a = Hidden ? glow : 0f; e.color = c; }      // 只有躲在霧裡才看得到兩點紅光
        }

        /// <summary>還有幾隻叫來的小狼</summary>
        public static int Pack() { int n = 0; foreach (var x in Monster.All) if (x != null && !x.IsDead && x.data.id == "gram_cub") n++; return n; }

        /// <summary>黑水晶：每個人腳下亮一圈，過一下長出來</summary>
        void Spikes(float dt)
        {
            if (spikes <= 0) return;
            spikeT -= dt;
            if (spikeT > 0f) return;
            spikeT = 1.15f; spikes--;
            foreach (var q in PlayerController.Members.ToArray())
                if (q != null && !q.IsDead) StartCoroutine(Spike(Ground(q.transform.position)));
        }

        System.Collections.IEnumerator Spike(Vector3 at)
        {
            WarnAt(at, SpikeR, 0.95f);
            yield return new WaitForSeconds(0.95f);
            if (Beaten) yield break;
            HitArea(at, SpikeR, 0.8f, Abyss);
            var s = StorySky.Shards(null, at - Vector3.up * 1.2f, 1.5f, 6, Random.Range(0, 999), new Color(0.12f, 0.18f, 0.52f));
            for (float k = 0f; k < 1f; k += Time.deltaTime * 9f) { s.position = at - Vector3.up * 1.2f * (1f - k); yield return null; }
            s.position = at; yield return new WaitForSeconds(0.7f);
            for (float k = 0f; k < 1f; k += Time.deltaTime * 3f) { s.position = at - Vector3.up * 1.9f * k; yield return null; }
            Destroy(s.gameObject);
        }

        void Next()
        {
            count++; t = 0f; prey = Pick();
            if (enraged && count % 6 == 0) howlNext = true;
            if (howlNext)
            {
                howlNext = false; act = Act.Howl; dur = 1.2f; m.Channel(dur); GameAudio.SfxAt("roar", transform.position);
                for (int i = 1; i <= 3; i++) SkillFx.Shockwave(transform.position + Vector3.up * 0.1f, Abyss, 0.5f, 3f * i, 0.5f + 0.2f * i);
                return;
            }
            if (count % 2 == 1) { left = 3; BeginPounce(); return; }
            act = Act.Fog; dur = enraged ? 1.9f : 2.5f; Show(false);
            Vector3 d = transform.position - prey.transform.position; spin = Mathf.Atan2(d.z, d.x);
            GramFx.Mist(transform.position + Vector3.up * 0.5f, 26, 2.4f, 2.0f, 1.0f, -0.05f, 1.2f);
        }

        void BeginPounce()
        {
            act = Act.Pounce; t = 0f; dur = enraged ? 0.9f : 1.05f; air = false; GramFx.Crouch(transform, m.Height, dur * 0.45f, left <= 1);
            if (prey == null || prey.IsDead) prey = Pick();
            from = Ground(transform.position); to = Ground(Clamp(prey.transform.position));
            WarnAt(to, PounceR, dur);
            m.PlayAttack(dur + 0.35f, dur, dur * 0.55f);
        }

        void Rest(float time) { act = Act.Rest; restLeft = enraged ? time * 0.75f : time; transform.position = Ground(transform.position); }
        static Vector3 Ground(Vector3 p) { p.y = 0f; return p; }
    }
}
