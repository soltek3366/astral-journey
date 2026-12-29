using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 一般怪物的破綻（第 22 批）：被打會累積，集滿就倒地、浮空或重傷 2.5 秒，這段時間不會動也不會出手。
    /// 關卡魔王用自己的暈眩條（StageBoss），規則一樣，只是比較久。
    /// </summary>
    public class MonsterBreak : MonoBehaviour
    {
        public const float Time0 = 2.5f, Elite = 3.2f;
        const float BasicPart = 0.9f, SkillPart = 0.26f;       // 光用普攻要打掉九成血才會滿；用技能打掉 26% 就滿
        const float EliteBasic = 0.5f, EliteSkill = 0.2f;      // 小頭目血多，比例小一點
        const float High = 1.15f;                              // 浮空時離地多高

        Monster m;
        float gauge, need = 1f, left, total, y, vy, bleedT;
        int bleeds;
        BreakKind next = BreakKind.Down;

        public BreakKind Kind { get; private set; }
        public bool On { get { return Kind != BreakKind.None; } }
        /// <summary>破綻條（0～1）；露出破綻時是剩下的時間</summary>
        public float Bar { get { return On ? Mathf.Clamp01(left / total) : Mathf.Clamp01(gauge / need); } }
        public float Left { get { return On ? left : 0f; } }
        /// <summary>露出破綻幾次（測試用）</summary>
        public int Count { get; private set; }

        public static MonsterBreak Attach(Monster m) { var b = m.gameObject.AddComponent<MonsterBreak>(); b.m = m; return b; }

        /// <summary>被打到：已經露出破綻就加傷害，還沒有就累積</summary>
        public int Hurt(int dmg)
        {
            if (On) return Mathf.RoundToInt(dmg * BreakInfo.Mult(Kind, HitFrom.Skill));
            float part = m.data.elite || m.data.isBoss ? (HitFrom.Skill ? EliteSkill : EliteBasic) : (HitFrom.Skill ? SkillPart : BasicPart);
            Add(dmg / (m.MaxHP * part), HitFrom.Skill ? HitFrom.Kind : next);
            return dmg;
        }

        public void Add(float v, BreakKind kind) { if (On) return; gauge += v; if (kind != BreakKind.None) next = kind; }

        /// <summary>每幀（Monster 呼叫）：回傳 true = 正在露出破綻，AI 不要動</summary>
        public bool Tick(float dt)
        {
            if (!On)
            {
                if (gauge < need) { gauge = Mathf.Max(0f, gauge - 0.02f * dt); return false; }
                Begin(next, m.data.elite || m.data.isBoss ? Elite : Time0);
            }
            left -= dt;
            Vector3 p = transform.position;
            float floor = left < 0.25f ? m.BaseY : Kind == BreakKind.Air ? High + Mathf.Sin(left * 4f) * 0.12f : 0f;
            if (Kind == BreakKind.Air && left >= 0.25f)   // 浮空：打一下就再彈高一點
            {
                vy += ((floor - y) * 26f - vy * 6f) * dt;
                y = Mathf.Clamp(y + vy * dt, 0f, 2.6f);
            }
            else { y = Mathf.MoveTowards(y, floor, 9f * dt); vy = 0f; }
            transform.position = new Vector3(p.x, y, p.z);
            if (Kind == BreakKind.Air) transform.Rotate(0f, 70f * dt, 0f);
            Bleed(dt);
            if (left > 0f) return true;
            End();
            return true;
        }

        void Begin(BreakKind kind, float time)
        {
            Count++;
            y = transform.position.y;
            Set(kind, time);
            m.StopAttack();
            Vector3 at = transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f);
            Color c = BreakInfo.Col(kind);
            FloatingText.Spawn(m.HeadPos + Vector3.up * 0.5f, "破綻！" + BreakInfo.Name(kind), c, true);
            SkillFx.Shockwave(new Vector3(at.x, 0f, at.z), c, 0.3f, 3.6f, 0.4f);
            SkillFx.Burst(at, c, 18, 6f, 0.2f, 0.45f);
            GameAudio.SfxAt("break", transform.position, 0.8f, 0.2f);
            HitStop.Freeze(m.data.elite ? 0.12f : 0.07f);
        }

        void Set(BreakKind kind, float time)
        {
            if (kind == BreakKind.Air && Kind != BreakKind.Air) vy = 7f;
            if (kind == BreakKind.Wound) { bleeds = 10; bleedT = 0f; }
            Kind = kind;
            left = total = time;
            m.Daze(kind == BreakKind.Wound ? 1 : 2);
        }

        /// <summary>被重擊：浮空的再往上彈</summary>
        public void Bump(bool heavy) { if (Kind == BreakKind.Air) vy = Mathf.Max(vy, heavy ? 5.5f : 2.6f); }

        void Bleed(float dt)
        {
            if (Kind != BreakKind.Wound || bleeds <= 0) return;
            bleedT -= dt;
            if (bleedT > 0f) return;
            bleedT = 0.24f;
            bleeds--;
            m.Bleed(m.data.isBoss ? 0.004f : m.data.elite ? 0.008f : 0.015f);
        }

        void End()
        {
            Kind = BreakKind.None;
            gauge = 0f;
            need *= 1.3f;   // 每次都要多打一點，不會一直躺著
            m.Daze(0);
        }
    }
}
