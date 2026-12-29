using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 對戰競技場的電腦訓練家（隊友和對手共用）。身體是一隻 Monster，所以玩家原本的攻擊和技能都打得到；走位和決定由這裡負責。
    /// 順序：血少就撤退 → 能量夠就去得分 → 附近有對手就打 → 撿能量球 → 打怪。
    /// 每個人有普攻和一招範圍技能（地上先亮圈，0.9 秒後才打下來，可以走開或翻滾）。
    /// </summary>
    public class Trainer : MonoBehaviour
    {
        public enum Kind { Fire, Ice, Thunder, Wind, Blade }

        public static readonly List<Trainer> All = new List<Trainer>();

        public MatchManager.Slot slot;
        public int energy;
        public bool Hidden { get; private set; }

        const float SkillRadius = 2.6f, SkillDelay = 0.9f;

        Monster body;
        Renderer[] rends;
        float think, atkCd, skillCd, reveal, channel = -1f, healT, castT = -1f, strikeT = -1f;
        int want;                    // 帶到幾顆能量就去得分
        bool retreat, brave;         // brave = 血少也不撤退（出場時一半機率）
        Vector3 castAt, dest;
        GameObject castMark;
        Monster foe;                 // 要打的怪物或對手；null 而且 foePlayer = true 代表玩家
        bool foePlayer;
        EnergyOrb orb;
        GoalZone goal;

        static MatchManager M { get { return MatchManager.Instance; } }
        static PlayerController P { get { return PlayerController.Instance; } }
        bool Melee { get { return slot.kind == Kind.Blade; } }
        float Range { get { return Melee ? 2.6f : 7.5f; } }
        Color Col { get { return KindColor(slot.kind); } }
        public float Hp { get { return (float)body.hp / body.MaxHP; } }
        public bool Scoring { get { return channel >= 0f; } }

        public static Color KindColor(Kind k)
        {
            switch (k)
            {
                case Kind.Fire: return new Color(1f, 0.5f, 0.2f);
                case Kind.Ice: return new Color(0.55f, 0.85f, 1f);
                case Kind.Thunder: return new Color(1f, 0.9f, 0.35f);
                case Kind.Wind: return new Color(0.5f, 1f, 0.65f);
                default: return new Color(0.85f, 0.8f, 1f);
            }
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); if (castMark != null) Destroy(castMark); }

        /// <summary>在自己的基地出場。等級跟玩家一樣，血量照玩家的血量算，所以不管玩家幾級都打得起來</summary>
        public static void Spawn(MatchManager.Slot s)
        {
            var st = P.stats;
            var d = new MonsterData
            {
                id = "trainer", name = s.name, character = s.model, level = st.baseLevel,
                hp = Mathf.RoundToInt(st.MaxHP * 2.2f), def = st.Def / 2, flee = 0, hit = 999,
                exp = Mathf.Max(1, (int)(st.ExpToNext / 60)), moveSpeed = 4.3f, scale = 1f
            };
            var go = new GameObject("Trainer_" + s.name);
            go.transform.SetParent(M.transform, true);
            var t = go.AddComponent<Trainer>();
            t.slot = s;
            t.body = go.AddComponent<Monster>();
            t.body.brain = t;
            t.body.Init(d, null, MatchManager.BasePos(s.team) + new Vector3(0f, 0f, s.team == MatchManager.Blue ? 2.8f - s.index * 5.6f : 2.8f - s.index * 2.8f));
            go.transform.rotation = Quaternion.Euler(0f, s.team == MatchManager.Blue ? 90f : -90f, 0f);
            if (s.team == MatchManager.Blue) Monster.All.Remove(t.body);   // 隊友不會被玩家鎖定、打到
            t.rends = go.GetComponentsInChildren<Renderer>();
            GroundRing.Create(go.transform, go.transform.position, 0.95f, MatchManager.TeamColor[s.team], 0.16f, 0.25f);
            t.want = Random.Range(9, 17);
            t.brave = Random.value < 0.5f;
            t.skillCd = Random.Range(3f, 6f);
            s.trainer = t;
        }

        // ───────────────────────── 每幀（Monster.Update 呼叫） ─────────────────────────

        public void Tick(float dt)
        {
            if (M == null || !M.Playing) return;
            atkCd -= dt; skillCd -= dt; reveal -= dt; think -= dt;
            Vector3 pos = transform.position;

            SetHidden(reveal <= 0f && slot.team != MatchManager.Blue && M.HiddenAt(pos, slot.team));
            Heal(dt, pos);
            if (castT >= 0f) UpdateSkill(dt);
            if (strikeT >= 0f) { strikeT -= dt; if (strikeT < 0f) Strike(); return; }   // 出手的瞬間站著不動
            if (castT > SkillDelay - 0.45f) return;

            for (int i = M.orbs.Count - 1; i >= 0; i--)   // 走過去就會撿起來
                if (energy < MatchManager.MaxEnergy && MatchManager.Flat(M.orbs[i].transform.position - pos) < 1.6f)
                {
                    energy = Mathf.Min(MatchManager.MaxEnergy, energy + M.orbs[i].value);
                    M.Take(M.orbs[i]);
                }

            if (think <= 0f) { think = Random.Range(0.3f, 0.45f); Decide(pos); }
            Act(dt, pos);
        }

        void Decide(Vector3 pos)
        {
            foe = null; foePlayer = false; orb = null; goal = null;
            if (Hp < 0.2f && !brave) retreat = true;
            if (Hp > 0.85f) retreat = false;
            if (retreat) { dest = MatchManager.BasePos(slot.team); return; }

            float enemyDist = FindEnemy(pos, 9f);
            var g = M.NearestGoal(slot.team, pos);
            float gd = g != null ? MatchManager.Flat(g.transform.position - pos) : 999f;
            bool enough = energy >= want || (energy > 0 && M.timeLeft < 30f) || (energy >= 5 && gd < 13f);
            if (g != null && enough && (enemyDist > 4f || gd < g.radius)) { goal = g; foe = null; foePlayer = false; return; }
            if (foe != null || foePlayer) return;

            float best = 12f;
            foreach (var o in M.orbs)
            {
                float d = MatchManager.Flat(o.transform.position - pos);
                if (d < best) { best = d; orb = o; }
            }
            if (orb != null) return;

            // 打怪：挑近的，而且盡量留在自己負責的那一路（上、下、中）
            float lane = slot.index == 0 ? 21f : slot.index == 1 ? -21f : 0f, bestScore = 60f;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead || m.brain != null) continue;
                Vector3 mp = m.transform.position;
                float s = MatchManager.Flat(mp - pos) + Mathf.Abs(mp.z - lane) * 0.6f - (m.data.isBoss ? 15f : 0f);
                if (s < bestScore) { bestScore = s; foe = m; }
            }
            if (foe == null) dest = new Vector3(0f, 0f, lane);
        }

        /// <summary>找最近、看得到的對手（躲在草叢裡的找不到），回傳距離</summary>
        float FindEnemy(Vector3 pos, float range)
        {
            float best = range;
            foreach (var t in All)
            {
                if (t == null || t.slot.team == slot.team || t.Hidden || t.body.IsDead) continue;
                if (slot.team == MatchManager.Orange && t.reveal <= 0f && M.HiddenAt(t.transform.position, t.slot.team)) continue;
                float d = MatchManager.Flat(t.transform.position - pos);
                if (d < best) { best = d; foe = t.body; }
            }
            if (slot.team == MatchManager.Orange && !P.IsDead && !M.PlayerHidden)
            {
                float d = MatchManager.Flat(P.transform.position - pos);
                if (d < best) { best = d; foe = null; foePlayer = true; }
            }
            return foe != null || foePlayer ? best : 999f;
        }

        void Act(float dt, Vector3 pos)
        {
            if (goal != null)
            {
                if (!M.IsOpen(goal) || energy <= 0) { channel = -1f; think = 0f; return; }
                if (MatchManager.Flat(goal.transform.position - pos) > goal.radius - 1.2f) { channel = -1f; body.Walk(goal.transform.position, dt); return; }
                channel = Mathf.Max(0f, channel) + dt;
                if (channel < MatchManager.ScoreTime(energy)) return;
                channel = -1f;
                int n = energy;
                energy = 0;
                want = Random.Range(9, 17);
                slot.scored += M.Score(slot.team, goal, n, slot.name, pos);
                think = 0f;
                return;
            }
            channel = -1f;
            if (retreat) { if (MatchManager.Flat(dest - pos) > 1.5f) body.Walk(dest, dt); return; }
            if (orb != null) { body.Walk(orb.transform.position, dt); return; }

            if (foePlayer && P.IsDead) foePlayer = false;
            if (foe != null && foe.IsDead) foe = null;
            if (foe == null && !foePlayer) { if (MatchManager.Flat(dest - pos) > 2f) body.Walk(dest, dt); return; }

            Vector3 tp = foePlayer ? P.transform.position : foe.transform.position;
            float dist = MatchManager.Flat(tp - pos);
            bool rival = foePlayer || foe.brain != null;
            if (skillCd <= 0f && castT < 0f && dist < 9f && (rival || foe.data.isBoss)) { BeginSkill(tp); return; }
            if (dist > Range) { body.Walk(tp, dt); return; }
            body.LookAt(tp);
            if (atkCd <= 0f)
            {
                atkCd = Melee ? 1.1f : 1.4f;
                strikeT = 0.28f;
                body.PlayAttack(0.6f);
            }
            else if (!Melee && rival && dist < 4f) body.Walk(pos + (pos - tp).normalized * 4f, dt);   // 遠程：被靠近就拉開
        }

        // ───────────────────────── 攻擊 ─────────────────────────

        Vector3 Chest { get { return transform.position + Vector3.up * 1.5f; } }

        void Strike()
        {
            reveal = 1.5f;
            if (foePlayer ? P.IsDead : foe == null || foe.IsDead) return;
            Vector3 tp = foePlayer ? P.transform.position : foe.transform.position;
            if (MatchManager.Flat(tp - transform.position) > Range + 1.5f) return;   // 跑掉了
            if (Melee) SlashVfx.Play(Chest, transform.rotation * Quaternion.Euler(0f, 0f, -25f), 2.2f, 0.4f, 130f, Col, 0.25f);
            else SkillFx.Trail(Chest, tp + Vector3.up * 1.2f, 0.15f, Col, 0.35f, 8f);
            SkillFx.HitSpark(tp + Vector3.up * 1.2f, false);
            if (foePlayer) HitPlayer(0.065f);
            else foe.HurtBy(this, foe.brain != null ? 0.075f : foe.data.isBoss ? 0.012f : 0.35f);
        }

        void BeginSkill(Vector3 at)
        {
            skillCd = Random.Range(5.5f, 8f);
            castT = SkillDelay;
            castAt = new Vector3(at.x, 0f, at.z);
            reveal = 2f;
            body.LookAt(at);
            body.PlayAttack(0.9f);
            castMark = new GameObject("TrainerSkill");
            castMark.transform.position = castAt;
            if (slot.team == MatchManager.Orange) AttackWarn.Show(castMark.transform, SkillRadius, SkillDelay);   // 對手的技能：紅圈，要閃
            else GroundRing.Create(castMark.transform, castAt, SkillRadius, MatchManager.TeamColor[0], 0.12f, 0.2f);
        }

        void UpdateSkill(float dt)
        {
            castT -= dt;
            if (castT >= 0f) return;
            if (castMark != null) Destroy(castMark);
            switch (slot.kind)
            {
                case Kind.Fire: SkillFx.FireExplosion(castAt + Vector3.up * 0.5f); break;
                case Kind.Ice: SkillFx.IceBurst(castAt); break;
                case Kind.Thunder: SkillFx.Thunder(castAt); break;
                case Kind.Wind: SkillFx.WindSwirl(castAt); break;
                default:
                    SlashVfx.Play(castAt + Vector3.up, transform.rotation, SkillRadius, 1f, 340f, Col, 0.4f);
                    SkillFx.Shockwave(castAt, Col, 0.4f, SkillRadius + 0.6f, 0.4f);
                    break;
            }
            if (slot.team == MatchManager.Orange && MatchManager.Flat(P.transform.position - castAt) <= SkillRadius) HitPlayer(0.16f);
            foreach (var t in new List<Trainer>(All))
                if (t != null && t.slot.team != slot.team && MatchManager.Flat(t.transform.position - castAt) <= SkillRadius) t.body.HurtBy(this, 0.2f);
            foreach (var m in new List<Monster>(Monster.All))
                if (m != null && m.brain == null && MatchManager.Flat(m.transform.position - castAt) <= SkillRadius) m.HurtBy(this, m.data.isBoss ? 0.03f : 0.8f);
        }

        /// <summary>打玩家：傷害是玩家最大血量的 frac；翻滾無敵中會閃掉</summary>
        void HitPlayer(float frac)
        {
            if (P.IsDead) return;
            if (P.Invulnerable) { FloatingText.Spawn(P.HeadPos, "閃避!", new Color(0.6f, 1f, 1f)); return; }
            P.lastTrainer = this;
            P.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(P.stats.MaxHP * frac * Random.Range(0.85f, 1.15f))));
            P.lastTrainer = null;
        }

        /// <summary>被打（Monster 呼叫）：得分中斷、從草叢現身</summary>
        public void OnHurt() { channel = -1f; reveal = 1.5f; }

        // ───────────────────────── 補血、躲草叢 ─────────────────────────

        void Heal(float dt, Vector3 pos)
        {
            float r = M.HealRate(slot.team, pos);
            if (r <= 0f || body.hp >= body.MaxHP) return;
            healT += dt;
            if (healT < 0.5f) return;
            healT = 0f;
            body.hp = Mathf.Min(body.MaxHP, body.hp + Mathf.CeilToInt(body.MaxHP * r * 0.5f));
        }

        /// <summary>對手躲進草叢：看不到、也鎖定不到</summary>
        void SetHidden(bool h)
        {
            if (h == Hidden) return;
            Hidden = h;
            foreach (var r in rends) if (r != null) r.enabled = !h;
            foreach (var l in GetComponentsInChildren<LineRenderer>(true)) l.enabled = !h;
            if (h) Monster.All.Remove(body);
            else if (!Monster.All.Contains(body)) Monster.All.Add(body);
        }
    }
}
