using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 1 章三種新怪物的特別動作（第 24 批）；走路、追人、普通攻擊照原本的怪物，這裡只加上自己的招式：
    /// 蘑菇噗嚕 = 噴孢子雲、花叢兔 = 蹲在草裡裝成花叢再跳出來、岩背野豬 = 背上的石頭沒打碎以前很硬，會壓低身體往前衝。
    /// </summary>
    public class ComboMob : MonoBehaviour
    {
        protected Monster m;
        protected static PlayerController P { get { return PlayerController.Instance; } }
        protected float Far { get { if (P == null) return 99f; Vector3 d = P.transform.position - transform.position; d.y = 0f; return d.magnitude; } }

        public static void Attach(Monster m)
        {
            string look = m.data.look ?? m.data.id;
            ComboMob c = look == "shroom_puru" ? m.gameObject.AddComponent<SporeMob>() : look == "flower_rabbit" ? m.gameObject.AddComponent<BushHare>() : look == "rock_boar" ? (ComboMob)m.gameObject.AddComponent<RockBoar>() : null;
            if (c != null) { c.m = m; c.Begin(); }
        }

        protected virtual void Begin() { }
    }

    /// <summary>蘑菇噗嚕：身體鼓起來，腳下亮圈，一秒後噴出一團孢子；雲留在原地 3 秒，站在裡面會一直受傷</summary>
    public class SporeMob : ComboMob
    {
        float cool, t = -1f, radius;
        AttackWarn warn;
        protected override void Begin() { cool = Random.Range(2f, 4.5f); radius = m.data.elite ? 4.2f : 2.6f; }

        void Update()
        {
            if (m.IsDead) { if (warn != null) Destroy(warn.gameObject); enabled = false; return; }
            if (StageManager.Frozen) return;
            if (t >= 0f)
            {
                t += Time.deltaTime;
                if (m.Broken != BreakKind.None) { t = -1f; cool = 3f; if (warn != null) Destroy(warn.gameObject); return; }   // 打出破綻就噴不出來
                if (t < 1f) return;
                t = -1f; cool = Random.Range(5f, 7.5f);
                m.Recoil();
                GameAudio.SfxAt("slime", transform.position);
                SporeCloud.Create(m, transform.position, radius);
                return;
            }
            cool -= Time.deltaTime;
            if (cool > 0f || m.WindingUp || Far > radius + 1.2f || m.Broken != BreakKind.None) return;
            t = 0f;
            m.Hold(1.1f);
            m.Channel(1f);
            warn = AttackWarn.Show(transform, radius, 1f);
        }
    }

    /// <summary>孢子雲：每 0.7 秒傷一次，慢慢散掉</summary>
    public class SporeCloud : MonoBehaviour
    {
        const float Life = 3f;
        Monster from; float r, t, hit = 0.05f;

        public static void Create(Monster from, Vector3 at, float r)
        {
            var go = new GameObject("SporeCloud");
            go.transform.position = new Vector3(at.x, 0f, at.z);
            if (StageManager.Instance != null) go.transform.SetParent(StageManager.Instance.transform, true);
            var c = go.AddComponent<SporeCloud>();
            c.from = from; c.r = r;
            for (int i = 0; i < 3; i++)
                SkillFx.Burst(go.transform.position + Vector3.up * (0.4f + i * 0.35f), i == 1 ? new Color(0.95f, 0.75f, 0.85f, 0.7f) : new Color(0.72f, 0.92f, 0.70f, 0.6f), 26, r * 0.75f, 0.85f, Life * (0.75f + i * 0.12f), -0.03f, false, false, false, r * 0.35f);
            SkillFx.Shockwave(go.transform.position, new Color(0.75f, 0.95f, 0.72f), 0.3f, r, 0.6f);
        }

        void Update()
        {
            t += Time.deltaTime; hit -= Time.deltaTime;
            if (t > Life || from == null) { Destroy(gameObject, 1.5f); enabled = false; return; }
            var p = PlayerController.Instance;
            if (hit > 0f || p == null || p.IsDead || StageManager.Frozen) return;
            Vector3 d = p.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > r) return;
            hit = 0.7f;
            Combat.MonsterActionHitPlayer(from, p, 0.45f);
        }
    }

    /// <summary>花叢兔：一開始蹲在地上，只看得到背上的花叢（不在怪物名單裡，血條、地圖都沒有）；走近就跳出來</summary>
    public class BushHare : ComboMob
    {
        public bool Hiding { get; private set; }
        float pop = -1f, y0;

        protected override void Begin()
        {
            Hiding = true;
            y0 = -0.62f * m.Height;
            m.enabled = false;
            transform.position = new Vector3(transform.position.x, y0, transform.position.z);
            var c = GetComponent<Collider>(); if (c != null) c.enabled = false;
        }

        void Update()
        {
            if (!Hiding) { enabled = pop >= 0f; }
            if (Hiding && !StageManager.Frozen && Far < 3.6f) Out();
            if (pop < 0f) { if (Hiding && Mathf.Repeat(Time.time + y0 * 9f, 4.2f) < 0.35f) transform.position = new Vector3(transform.position.x, y0 + Mathf.Sin(Time.time * 40f) * 0.02f, transform.position.z); return; }   // 偶爾抖一下：看得出來怪怪的
            pop += Time.deltaTime / 0.42f;
            float k = Mathf.Clamp01(pop);
            transform.position = new Vector3(transform.position.x, Mathf.Lerp(y0, 0f, k) + 4f * k * (1f - k) * 1.1f, transform.position.z);
            if (pop < 1f) return;
            pop = -1f;
            m.enabled = true;
            var c = GetComponent<Collider>(); if (c != null) c.enabled = true;
            m.Aggro();
        }

        /// <summary>跳出來</summary>
        public void Out()
        {
            if (!Hiding) return;
            Hiding = false; pop = 0f;
            Vector3 d = P != null ? P.transform.position - transform.position : Vector3.back; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            GameAudio.SfxAt("pickup", transform.position);
            SkillFx.Burst(new Vector3(transform.position.x, 0.5f, transform.position.z), new Color(1f, 0.70f, 0.82f), 18, 3.2f, 0.24f, 0.8f, 0.5f, false, false, false);
            SkillFx.Burst(new Vector3(transform.position.x, 0.3f, transform.position.z), new Color(0.45f, 0.70f, 0.30f), 14, 2.6f, 0.22f, 0.7f, 0.6f, false, false, false);
        }
    }

    /// <summary>岩背野豬：石頭還在的時候只受到三分之一的傷害；打碎以後露出破綻，傷害恢復正常。每隔一陣子沿著直線衝一次</summary>
    public class RockBoar : ComboMob
    {
        const float Len = 9f;
        int shell, full;
        float cool = 3f, t = -1f, run = -1f;
        Vector3 dir;
        LineWarn line;
        bool hitOnce;
        public bool Shelled { get { return shell > 0; } }

        protected override void Begin()
        {
            full = shell = Mathf.RoundToInt(m.MaxHP * 0.45f);
            m.Guard = Block;
        }

        int Block(int dmg)
        {
            if (shell <= 0) return dmg;
            shell -= dmg;
            Vector3 top = transform.position + Vector3.up * m.Height * 0.8f;
            SkillFx.Burst(top, new Color(0.62f, 0.60f, 0.54f), 7, 2.6f, 0.24f, 0.6f, 0.9f, false, false, false);
            if (shell > 0) return Mathf.Max(1, dmg / 3);
            Shatter(top);
            return dmg;
        }

        void Shatter(Vector3 top)
        {
            m.Guard = null;
            var rig = GetComponentInChildren<SoftRig>();
            if (rig != null && rig["shell"].t != null) rig["shell"].t.localScale = new Vector3(0.80f, 0.42f, 0.86f);   // 背上的石頭垮下來
            SkillFx.Burst(top, new Color(0.58f, 0.56f, 0.50f), 30, 4.6f, 0.38f, 0.9f, 1f, false, false, false);
            SkillFx.Burst(top, new Color(0.45f, 0.62f, 0.28f), 16, 3.4f, 0.26f, 0.9f, 0.9f, false, false, false);
            SkillFx.Shockwave(transform.position, new Color(1f, 0.9f, 0.6f), 0.4f, 3.4f, 0.5f);
            SkillFx.Shake(0.25f, 0.3f);
            GameAudio.SfxAt("break", transform.position);
            Stop();
            m.AddBreak(1.2f, BreakKind.Down);
        }

        void Stop() { if (line != null) Destroy(line.gameObject); line = null; t = run = -1f; cool = 5f; }

        void Update()
        {
            if (m.IsDead) { Stop(); enabled = false; return; }
            if (StageManager.Frozen) return;
            float dt = Time.deltaTime;
            if (m.Broken != BreakKind.None) { if (t >= 0f || run >= 0f) Stop(); return; }
            if (t >= 0f)      // 壓低身體瞄準
            {
                t += dt;
                if (t < 0.9f) return;
                t = -1f; run = 0f; hitOnce = false;
                if (line != null) Destroy(line.gameObject); line = null;
                GameAudio.SfxAt("roar", transform.position, 0.5f);
                return;
            }
            if (run >= 0f)    // 衝
            {
                float step = 15f * dt;
                run += step;
                m.Hold(0.1f); m.MarkMoving();
                Vector3 np = transform.position + dir * step;
                bool stop = run >= Len || Obstacles.Blocked(np);
                if (!stop) transform.position = np;
                if (Mathf.Repeat(run, 1.4f) < step) SkillFx.Burst(transform.position + Vector3.up * 0.15f, new Color(0.72f, 0.64f, 0.50f), 6, 1.8f, 0.3f, 0.5f, 0.2f, false, false, false);
                if (!hitOnce && Far < 1.7f) { hitOnce = true; Combat.MonsterActionHitPlayer(m, P, 1.4f); }
                if (stop) { run = -1f; cool = Random.Range(5f, 7f); m.Hold(0.9f); }
                return;
            }
            cool -= dt;
            float far = Far;
            if (cool > 0f || m.WindingUp || far > 8f || far < 2.2f) return;
            dir = P.transform.position - transform.position; dir.y = 0f; dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);
            m.Hold(1f); m.Gather(0.9f);
            line = LineWarn.Show(transform.parent, transform.position, dir, Len, 0.8f, 0.9f);
            t = 0f;
        }
    }
}
