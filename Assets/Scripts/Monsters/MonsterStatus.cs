using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 敵人身上的狀態（第 33 批）：緩速（走路、出手變慢）、破甲（防禦下降）、燃燒（每 0.5 秒扣血）。
    /// 同一種狀態再打一次只會重新計時，不會疊加；比較強的蓋過比較弱的。
    /// </summary>
    public class MonsterStatus : MonoBehaviour
    {
        Monster me;
        float slowK = 1f, slowT, sunderK, sunderT, burnT, burnTick;
        int burnHit;
        PlayerController burnBy;
        ParticleSystem slowFx, burnFx, sunderFx;

        public static MonsterStatus On(Monster m)
        {
            if (m.status == null) { m.status = m.gameObject.AddComponent<MonsterStatus>(); m.status.me = m; }
            return m.status;
        }

        /// <summary>走路、出手的速度剩多少</summary>
        public float SlowK { get { return slowT > 0f ? slowK : 1f; } }
        /// <summary>防禦少了多少（0～1）</summary>
        public float SunderK { get { return sunderT > 0f ? sunderK : 0f; } }
        public bool Burning { get { return burnT > 0f; } }

        public void Slow(float k, float time)
        {
            slowK = slowT > 0f ? Mathf.Min(slowK, k) : k; slowT = Mathf.Max(slowT, time);
            if (slowFx == null) slowFx = Glitter(new Color(0.56f, 0.60f, 1f), 14f);
            Say("緩速", new Color(0.68f, 0.72f, 1f));
        }

        public void Sunder(float k, float time)
        {
            bool fresh = sunderT <= 0f || k > sunderK + 0.001f;
            sunderK = sunderT > 0f ? Mathf.Max(sunderK, k) : k; sunderT = Mathf.Max(sunderT, time);
            if (sunderFx == null) sunderFx = Glitter(new Color(1f, 0.72f, 0.36f), 6f);
            if (fresh) Say("破甲", new Color(1f, 0.76f, 0.42f));
        }

        public void Burn(PlayerController by, int hit, float time)
        {
            if (burnT <= 0f) { burnTick = 0.5f; Say("燃燒", new Color(1f, 0.58f, 0.24f)); }
            burnHit = Mathf.Max(burnT > 0f ? burnHit : 0, hit); burnT = Mathf.Max(burnT, time); burnBy = by;
            if (burnFx == null) burnFx = Glitter(new Color(1f, 0.46f, 0.12f), 24f);
        }

        void Say(string text, Color c) { FloatingText.Spawn(me.HeadPos + Vector3.up * 0.35f, text, c); }

        ParticleSystem Glitter(Color c, float rate)
        {
            var p = SkillFx.Sparkle(transform, c, Mathf.Max(0.4f, me.data.scale * 0.45f), rate, 0.17f);
            p.transform.position = transform.position + Vector3.up * Mathf.Max(0.5f, me.Height * 0.5f);
            return p;
        }

        static void Off(ref ParticleSystem p) { if (p != null) Destroy(p.gameObject); p = null; }

        void Update()
        {
            if (me == null || me.IsDead) { Off(ref slowFx); Off(ref sunderFx); Off(ref burnFx); enabled = false; return; }
            float dt = Time.deltaTime;
            if (slowT > 0f && (slowT -= dt) <= 0f) Off(ref slowFx);
            if (sunderT > 0f && (sunderT -= dt) <= 0f) Off(ref sunderFx);
            if (burnT <= 0f) return;
            burnT -= dt; burnTick -= dt;
            if (burnTick <= 0f) { burnTick += 0.5f; HitFrom.By = burnBy; me.TakeDamage(burnHit, false); HitFrom.By = null; }
            if (burnT <= 0f) Off(ref burnFx);
        }
    }
}
