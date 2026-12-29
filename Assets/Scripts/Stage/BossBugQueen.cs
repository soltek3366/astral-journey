using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 3 關魔王「巨蟲母后」：產卵、吐絲、重壓。場上還有蛋或小蟲時，母后受到的傷害只剩三成，所以要先清小怪再打魔王。
    /// 吐絲打中會走得很慢。血量剩一半以後：一次產更多蛋、絲也更多。
    /// </summary>
    public class BossBugQueen : StageBoss
    {
        const float SilkR = 2f, SilkTime = 0.95f, SlamR = 4.2f;
        static readonly Color Silk = new Color(0.95f, 0.95f, 1f), Green = new Color(0.55f, 1f, 0.45f);

        enum Act { Rest, Lay, Silk, Slam }

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, nextShot, shieldT;
        int count, shots;
        bool enraged, told;
        Vector3 from;
        readonly List<Vector4> flying = new List<Vector4>();   // 吐出去的絲：x、z = 落點，w = 還有幾秒

        public override string Status { get { return Brood() > 0 ? "被保護著：先打蛋和小蟲" : null; } }
        protected override bool CanFall { get { return act == Act.Rest || act == Act.Silk; } }
        protected override void OnFall() { Rest(0.6f); }
        protected override void Background(float dt) { UpdateSilk(dt); }

        /// <summary>場上還有幾個蛋和小蟲</summary>
        public static int Brood()
        {
            int n = 0;
            foreach (var x in Monster.All) if (x != null && !x.IsDead && (x.data.id == "bug_egg" || x.data.id == "bug_mini")) n++;
            return n;
        }

        public override int OnHurt(int dmg)
        {
            if (Brood() == 0) return dmg;
            if (!told) { told = true; GameUI.Banner("母后被保護著！", "先把蛋和小蟲清掉", Green); }
            return Mathf.Max(1, Mathf.RoundToInt(dmg * 0.3f));
        }

        public override void Tick(float dt)
        {
            UpdateSilk(dt);
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = true;
                GameUI.Banner(m.data.name + "生氣了！", "蛋和絲都變多了", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            shieldT -= dt;
            if (shieldT <= 0f && Brood() > 0) { shieldT = 0.8f; SkillFx.Shockwave(transform.position, Green, 2.4f, 3.1f, 0.8f); }   // 被保護時腳下有綠光
            PushPlayer(2.5f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 7f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Lay:
                    if (t < dur) break;
                    LayEggs(enraged ? 5 : 3);
                    Rest(1.6f);
                    break;

                case Act.Silk:
                    m.LookAt(P.transform.position);
                    if (t < nextShot) break;
                    nextShot += 0.45f;
                    Vector3 aim = Clamp(P.transform.position);
                    WarnAt(aim, SilkR, SilkTime);
                    m.Recoil();
                    SkillFx.Trail(transform.position + Vector3.up * m.Height * 0.7f, aim, SilkTime, Silk, 0.35f, 8f);
                    flying.Add(new Vector4(aim.x, 0f, aim.z, SilkTime));
                    if (--shots <= 0) Rest(1.8f);
                    break;

                case Act.Slam:
                {
                    float k = Mathf.Clamp01(t / dur);
                    transform.position = new Vector3(from.x, k > 0.6f ? Mathf.Sin((k - 0.6f) / 0.4f * Mathf.PI) * 1.6f : 0f, from.z);
                    if (k < 1f) break;
                    transform.position = from;
                    HitArea(from, SlamR, 1.2f, Green);
                    Rest(1.6f);
                    break;
                }
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            if (count % 6 == 1 && Brood() == 0) { act = Act.Lay; dur = 0.9f; m.PlayAttack(1.2f, dur); return; }
            if (Flat(P.transform.position - transform.position) < 4.6f && count % 2 == 0)
            {
                act = Act.Slam; dur = 1f;
                from = new Vector3(transform.position.x, 0f, transform.position.z);
                WarnAt(from, SlamR, dur);
                m.Gather(dur * 0.6f);
                return;
            }
            act = Act.Silk;
            shots = enraged ? 5 : 3;
            nextShot = 0.2f;
            m.Channel(nextShot + shots * 0.45f);
        }

        void Rest(float time) { act = Act.Rest; restLeft = time; }

        void UpdateSilk(float dt)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                Vector4 f = flying[i];
                f.w -= dt;
                flying[i] = f;
                if (f.w > 0f) continue;
                flying.RemoveAt(i);
                Vector3 at = new Vector3(f.x, 0f, f.z);
                SkillFx.Shockwave(at, Silk, 0.3f, SilkR * 1.1f, 0.4f);
                if (P == null || P.IsDead || Flat(P.transform.position - at) > SilkR) continue;
                if (!P.Invulnerable) P.SlowDown(2.5f);
                Combat.MonsterActionHitPlayer(m, P, 0.6f);
            }
        }

        void LayEggs(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (count * 25f + i * 360f / n) * Mathf.Deg2Rad;
                var e = stage.Spawn("bug_egg", Clamp(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.5f));
                e.boss = e.gameObject.AddComponent<BugEgg>();
                e.boss.Setup(e, stage);
            }
            SkillFx.Shockwave(transform.position, Green, 0.3f, 6f, 0.5f);
        }
    }

    /// <summary>母后生的蛋：不會動，8 秒內沒打破就孵出一隻小蟲</summary>
    public class BugEgg : StageBoss
    {
        public const float HatchTime = 8f;
        float t;
        public override bool HasStunBar { get { return false; } }

        public override int OnHurt(int dmg) { if (dmg >= m.hp) stage.Weak++; return dmg; }   // 額外目標：打破蛋

        public override void Tick(float dt)
        {
            t += dt;
            float k = t / HatchTime;
            transform.localScale = Vector3.one * (0.85f + 0.2f * k + (k > 0.7f ? Mathf.Sin(t * 25f) * 0.04f : 0f));   // 快孵出來時會抖
            if (t < HatchTime) return;
            SkillFx.Shockwave(transform.position, new Color(0.55f, 1f, 0.45f), 0.2f, 1.8f, 0.4f);
            stage.Spawn("bug_mini", transform.position).Aggro();
            Destroy(gameObject);
        }
    }
}
