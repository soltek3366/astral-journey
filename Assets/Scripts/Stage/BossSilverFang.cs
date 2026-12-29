using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 5 關魔王「銀牙」（狼王）：連撲三次，撲完會喘氣（這時傷害 1.5 倍）；往後跳開再直線衝過來。
    /// 血量剩一半以後：嚎叫叫來兩隻小狼，動作變快，衝完會再衝一次。
    /// </summary>
    public class BossSilverFang : StageBoss
    {
        static readonly Color Silver = new Color(0.80f, 0.90f, 1f);
        const float PounceR = 2.7f, Body = 1.5f, Speed = 24f, MaxRun = 19f;

        enum Act { Rest, Pounce, Tired, Back, Aim, Charge, Howl }

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, run;
        int count, left;
        bool enraged, howlNext, hit;
        Vector3 from, to, dir;
        LineWarn line;

        public bool Tired { get { return act == Act.Tired; } }
        protected override bool CanFall { get { return act == Act.Rest; } }
        protected override int Weary { get { return Tired ? 1 : 0; } }
        public override string Status { get { return Tired ? "喘氣中！傷害 1.5 倍" : null; } }
        public override bool RunsIn { get { return true; } }
        public override int OnHurt(int dmg)
        {
            if (!Tired) return dmg;
            stage.Weak++;
            return Mathf.RoundToInt(dmg * 1.5f);
        }

        /// <summary>場上還有幾隻叫來的小狼</summary>
        public static int Pack()
        {
            int n = 0;
            foreach (var x in Monster.All) if (x != null && !x.IsDead && x.data.id == "wolf_mini") n++;
            return n;
        }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = howlNext = true;
                GameUI.Banner(m.data.name + "生氣了！", "會叫來小狼，動作變快", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (act != Act.Charge && act != Act.Pounce) PushPlayer(1.8f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 5f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Pounce:   // 前半段蹲低瞄準，後半段跳過去
                {
                    float k = Mathf.Clamp01((t / dur - 0.45f) / 0.55f);
                    Vector3 p = Vector3.Lerp(from, to, k);
                    p.y = Mathf.Sin(k * Mathf.PI) * 2.2f;
                    transform.position = p;
                    m.LookAt(to);
                    if (k > 0f) m.MarkMoving();
                    if (t < dur) break;
                    HitArea(to, PounceR, 1f, Silver);
                    if (--left > 0) { BeginPounce(); break; }
                    act = Act.Tired; t = 0f; dur = enraged ? 2.2f : 2.8f;
                    break;
                }

                case Act.Tired:
                    if (Mathf.Floor(t * 2.5f) != Mathf.Floor((t - dt) * 2.5f)) SkillFx.Glow(transform.position + transform.forward * 1.6f + Vector3.up * (m.Height * 0.7f), new Color(0.9f, 0.95f, 1f), 0.4f, 1.4f, 0.5f);   // 喘氣的白霧
                    if (t >= dur) Rest(0.4f);
                    break;

                case Act.Back:
                {
                    float k = Mathf.Clamp01(t / dur);
                    transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.6f);
                    m.LookAt(P.transform.position);
                    if (k < 1f) break;
                    transform.position = to;
                    BeginAim(enraged ? 0.8f : 0.95f);
                    break;
                }

                case Act.Aim:
                    if (t < dur * 0.6f) { dir = ToPlayer(); run = RunLength(); if (line != null) line.Point(transform.position, dir, run); }
                    m.LookAt(transform.position + dir * 5f);
                    if (t < dur) break;
                    act = Act.Charge; t = 0f; hit = false;
                    from = transform.position;
                    break;

                case Act.Charge:
                {
                    float d = Mathf.Min(run, t * Speed);
                    transform.position = from + dir * d;
                    transform.rotation = Quaternion.LookRotation(dir);
                    m.MarkMoving();
                    if (Random.value < dt * 25f) SkillFx.Shockwave(transform.position, Silver, 0.2f, 1.3f, 0.3f);
                    if (!hit && Flat(P.transform.position - transform.position) < Body + 0.6f) { hit = true; Combat.MonsterActionHitPlayer(m, P, 1.35f); SkillFx.Shake(0.25f, 0.2f); }
                    if (d < run) break;
                    if (--left > 0) BeginAim(0.7f); else Rest(1.3f);
                    break;
                }

                case Act.Howl:
                    if (t < dur) break;
                    for (int i = 0; i < 2; i++) stage.Spawn("wolf_mini", Clamp(transform.position + Quaternion.Euler(0f, i == 0 ? 80f : -80f, 0f) * transform.forward * 5f)).Aggro();
                    SkillFx.Shake(0.3f, 0.4f);
                    Rest(1f);
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            if (enraged && count % 6 == 0 && Pack() == 0) howlNext = true;
            if (howlNext)
            {
                howlNext = false;
                act = Act.Howl; dur = 1.1f;
                m.Channel(dur);
                for (int i = 1; i <= 3; i++) SkillFx.Shockwave(transform.position + Vector3.up * 0.1f, Silver, 0.5f, 3f * i, 0.5f + 0.2f * i);
                return;
            }
            if (count % 2 == 1) { left = 3; BeginPounce(); return; }
            left = enraged ? 2 : 1;
            act = Act.Back; dur = 0.45f;
            from = Ground(transform.position);
            to = Ground(Clamp(from - ToPlayer() * 7f));
        }

        void BeginPounce()
        {
            act = Act.Pounce; t = 0f; dur = enraged ? 0.85f : 1f;
            from = Ground(transform.position);
            to = Ground(Clamp(P.transform.position));
            WarnAt(to, PounceR, dur);
            m.PlayAttack(dur + 0.35f, dur, dur * 0.55f);
        }

        void BeginAim(float time)
        {
            act = Act.Aim; t = 0f; dur = time;
            dir = ToPlayer();
            run = RunLength();
            line = LineWarn.Show(stage.transform, transform.position, dir, run, Body, time);
            m.Gather(time);
        }

        void Rest(float time) { act = Act.Rest; restLeft = enraged ? time * 0.75f : time; transform.position = Ground(transform.position); }

        static Vector3 Ground(Vector3 p) { p.y = 0f; return p; }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }

        /// <summary>往 dir 衝可以跑多遠：到場地邊緣就停</summary>
        float RunLength()
        {
            for (float d = 0.5f; d <= MaxRun; d += 0.5f)
            {
                Vector3 q = transform.position + dir * d;
                if (q.x < stage.info.bossGateX + 4f || q.x > 54f || Mathf.Abs(q.z) > 16f) return d;
            }
            return MaxRun;
        }
    }
}
