using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 6 關魔王「蝕翼」（毒霧飛蟲王）：沿直線連續俯衝，衝完會掉到地上喘氣（這時傷害 1.5 倍）；吐毒液；
    /// 讓整個場地充滿毒霧，只有三個綠圈裡是安全的，其中一個就在牠旁邊，可以站在裡面繼續打。
    /// 血量剩一半以後：綠圈會繞著牠慢慢移動，俯衝多一次。
    /// </summary>
    public class BossBlightWing : StageBoss
    {
        public const float SafeR = 3.4f, FogWarn = 2.8f;
        const float Body = 1.7f, Speed = 23f, MaxRun = 19f, SpitR = 2f, SpitTime = 1f;
        static readonly Color Toxic = new Color(0.60f, 0.85f, 0.25f), SafeCol = new Color(0.35f, 1f, 0.75f);

        enum Act { Rest, Aim, Dive, Down, Spit, ToCenter, Fog }

        static BossBlightWing now;

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, run, height, nextShot, tick, spin, angle;
        int count, left;
        bool enraged, hit, fogNext;
        Vector3 from, dir;
        LineWarn line;
        ParticleSystem gas;
        ParticleSystem.Particle[] buf;
        readonly Transform[] zones = new Transform[3];
        readonly List<Vector4> flying = new List<Vector4>();   // 吐出去的毒液：x、z = 落點，w = 還有幾秒

        public bool Down { get { return act == Act.Down; } }
        protected override bool CanFall { get { return act == Act.Rest || act == Act.Spit || act == Act.Fog; } }
        protected override void OnFall() { if (act == Act.Fog) ClearFog(); Rest(0.6f); }
        protected override void Background(float dt) { height = 0f; UpdateSpit(dt); }
        protected override int Weary { get { return Down ? 2 : 0; } }
        public bool FogOn { get { return act == Act.Fog && t >= FogWarn; } }
        public Vector3 Zone(int i) { return zones[i].position; }
        public override string Status { get { return Down ? "掉下來了！傷害 1.5 倍" : act == Act.Fog ? (FogOn ? "毒霧！待在綠圈裡" : "毒霧要來了，快進綠圈！") : null; } }
        public override int OnHurt(int dmg)
        {
            if (!Down) return dmg;
            stage.Weak++;
            return Mathf.RoundToInt(dmg * 1.5f);
        }

        public override void Setup(Monster monster, StageManager manager) { base.Setup(monster, manager); now = this; }
        void OnDestroy() { if (now == this) now = null; ClearFog(); }

        /// <summary>毒霧要來了、人卻不在綠圈裡：回傳 true 和最近的綠圈中心</summary>
        public static bool NeedSafe(Vector3 p, out Vector3 zone)
        {
            zone = p;
            if (now == null || now.act != Act.Fog) return false;
            float best = float.MaxValue;
            foreach (var z in now.zones)
                if (z != null && Flat(z.position - p) < best) { best = Flat(z.position - p); zone = z.position; }
            return best > SafeR - 0.8f;
        }

        public override void Tick(float dt)
        {
            UpdateSpit(dt);
            if (P == null || P.IsDead) { ClearFog(); return; }
            if (!enraged && Rage)
            {
                enraged = fogNext = true;
                GameUI.Banner(m.data.name + "生氣了！", "綠圈會開始移動，跟著它走", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (act != Act.Dive) PushPlayer(1.7f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 6f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Aim:
                    if (t < dur * 0.6f) { dir = ToPlayer(); run = RunLength(); if (line != null) line.Point(transform.position, dir, run); }
                    m.LookAt(transform.position + dir * 5f);
                    if (t < dur) break;
                    act = Act.Dive; t = 0f; hit = false;
                    from = transform.position;
                    break;

                case Act.Dive:
                {
                    float d = Mathf.Min(run, t * Speed);
                    transform.position = from + dir * d;
                    transform.rotation = Quaternion.LookRotation(dir);
                    m.MarkMoving();
                    if (Random.value < dt * 25f) SkillFx.Burst(transform.position + Vector3.up, Toxic, 4, 1.2f, 0.5f, 0.6f);
                    if (!hit && Flat(P.transform.position - transform.position) < Body + 0.5f) { hit = true; Combat.MonsterActionHitPlayer(m, P, 1.2f); SkillFx.Shake(0.25f, 0.2f); }
                    if (d < run) break;
                    if (--left > 0) { BeginAim(0.75f); break; }
                    act = Act.Down; t = 0f; dur = enraged ? 2.6f : 3.2f;
                    SkillFx.Shockwave(transform.position, new Color(0.8f, 0.75f, 0.6f), 0.4f, 4f, 0.4f);
                    break;
                }

                case Act.Down:
                    if (t >= dur) Rest(0.6f);
                    break;

                case Act.Spit:
                    m.LookAt(P.transform.position);
                    if (t < nextShot) break;
                    nextShot += 0.45f;
                    Spit();
                    if (--left <= 0) Rest(1.5f);
                    break;

                case Act.ToCenter:
                    transform.position = Vector3.Lerp(from, Center, Mathf.SmoothStep(0f, 1f, t / dur));
                    m.MarkMoving();
                    if (t >= dur) BeginFog();
                    break;

                case Act.Fog:
                    TickFog(dt);
                    break;
            }
            // 平常飛在半空中，喘氣時掉到地上
            height = Mathf.MoveTowards(height, act == Act.Down ? 0.1f : 1f, (act == Act.Down ? 7f : 2.5f) * dt);
            transform.position = new Vector3(transform.position.x, height, transform.position.z);
        }

        Vector3 Center { get { return new Vector3(stage.info.bossX + 1f, 0f, 0f); } }

        void Next()
        {
            count++;
            t = 0f;
            if (count % 3 == 0) fogNext = true;
            if (fogNext)
            {
                fogNext = false;
                act = Act.ToCenter; dur = 0.8f;
                from = transform.position;
                return;
            }
            if (count % 3 == 1) { left = enraged ? 3 : 2; BeginAim(enraged ? 0.9f : 1.05f); return; }
            act = Act.Spit;
            left = enraged ? 5 : 3;
            nextShot = 0.2f;
            m.Channel(nextShot + left * 0.45f);
        }

        void Rest(float time) { act = Act.Rest; restLeft = time; }

        // ── 俯衝 ──

        void BeginAim(float time)
        {
            act = Act.Aim; t = 0f; dur = time;
            dir = ToPlayer();
            run = RunLength();
            line = LineWarn.Show(stage.transform, transform.position, dir, run, Body, time);
            m.Gather(time);
        }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }

        /// <summary>往 dir 衝可以飛多遠：超過玩家 5 公尺或到場地邊緣就停，掉下來時才不會離太遠</summary>
        float RunLength()
        {
            float max = Mathf.Min(MaxRun, Flat(P.transform.position - transform.position) + 5f);
            for (float d = 0.5f; d <= max; d += 0.5f)
            {
                Vector3 q = transform.position + dir * d;
                if (q.x < stage.info.bossGateX + 4f || q.x > 54f || Mathf.Abs(q.z) > 16f) return d;
            }
            return max;
        }

        // ── 毒液 ──

        void Spit()
        {
            Vector3 aim = Clamp(P.transform.position);
            WarnAt(aim, SpitR, SpitTime);
            m.Recoil();
            SkillFx.Trail(transform.position + Vector3.up * m.Height * 0.5f, aim, SpitTime, Toxic, 0.45f, 8f);
            flying.Add(new Vector4(aim.x, 0f, aim.z, SpitTime));
        }

        void UpdateSpit(float dt)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                Vector4 f = flying[i];
                f.w -= dt;
                flying[i] = f;
                if (f.w > 0f) continue;
                flying.RemoveAt(i);
                Vector3 at = new Vector3(f.x, 0f, f.z);
                SkillFx.Burst(at + Vector3.up * 0.3f, Toxic, 18, 4f, 0.35f, 0.5f, 1.5f, true);
                HitArea(at, SpitR, 0.8f, Toxic);
            }
        }

        // ── 毒霧 ──

        void BeginFog()
        {
            act = Act.Fog; t = 0f; tick = 0f; spin = 0f;
            dur = FogWarn + (enraged ? 10f : 8f);
            nextShot = FogWarn + 1.4f;
            angle = Random.Range(0f, 360f);
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i] = new GameObject("SafeZone").transform;
                zones[i].SetParent(stage.transform, false);
                GroundRing.Create(zones[i], Vector3.zero, SafeR, SafeCol, 0.3f, 0.14f);
                var l = zones[i].gameObject.AddComponent<Light>();   // 霧裡也看得到綠圈在哪裡
                l.type = LightType.Point; l.color = SafeCol; l.range = 7f; l.intensity = 1.6f;
            }
            PlaceZones();
            gas = StageWeather.Haze(stage.transform, Center + Vector3.up * 0.9f, new Vector3(30f, 1.2f, 38f), new Color(0.50f, 0.68f, 0.14f, 0.46f), 170f, 3f, 5.5f, 2.2f);
            GameUI.Banner("毒霧要來了！", "快跑進綠色圈圈裡", Toxic);
            SkillFx.Swirl(transform.position, Toxic, 3f, FogWarn);
            m.Channel(dur);
        }

        void PlaceZones()
        {
            for (int i = 0; i < zones.Length; i++)
            {
                float a = (angle + spin + i * 120f) * Mathf.Deg2Rad, r = i == 0 ? 3.3f : 8.5f;   // 第一個就在魔王旁邊
                zones[i].position = Center + new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r);
            }
        }

        void TickFog(float dt)
        {
            m.LookAt(P.transform.position);
            if (enraged && t > FogWarn) { spin += 10f * dt; PlaceZones(); }
            ClearGasInZones();
            if (t >= dur) { ClearFog(); Rest(1.6f); return; }
            if (t < FogWarn) return;
            if (t >= nextShot && t < dur - 1.2f) { nextShot += enraged ? 2.3f : 2.8f; Spit(); }
            bool safe = false;
            foreach (var z in zones) if (Flat(z.position - P.transform.position) <= SafeR + 0.2f) safe = true;
            tick -= dt;
            if (safe || tick > 0f) return;
            tick = 0.7f;
            FloatingText.Spawn(P.HeadPos + Vector3.up * 0.5f, "中毒!", Toxic);
            P.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(P.stats.MaxHP * 0.05f)));   // 翻滾也躲不掉
        }

        /// <summary>綠圈裡面的霧很快就散掉</summary>
        void ClearGasInZones()
        {
            if (gas == null) return;
            if (buf == null) buf = new ParticleSystem.Particle[gas.main.maxParticles];
            int n = gas.GetParticles(buf);
            for (int i = 0; i < n; i++)
                foreach (var z in zones)
                    if (Flat(buf[i].position - z.position) < SafeR + 0.6f && buf[i].remainingLifetime > 0.25f) buf[i].remainingLifetime = 0.25f;
            gas.SetParticles(buf, n);
        }

        void ClearFog()
        {
            for (int i = 0; i < zones.Length; i++) { if (zones[i] != null) Destroy(zones[i].gameObject); zones[i] = null; }
            if (gas != null) { gas.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(gas.gameObject, 2.5f); }
            gas = null;
        }
    }
}
