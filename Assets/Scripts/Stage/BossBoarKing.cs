using UnityEngine;

namespace AstralJourney
{
    /// <summary>地上的直線預兆（衝撞、飛刀、火球）：發光的跑道，箭頭一直往前跑，亮邊往前長，長滿的瞬間就打過來</summary>
    public class LineWarn : MonoBehaviour
    {
        FxZone zone;
        Color core;
        bool done;
        float total, t, length;

        public Vector3 Dir { get; private set; }
        public float HalfWidth { get; private set; }
        public float Left { get { return total - t; } }

        public static LineWarn Show(Transform parent, Vector3 from, Vector3 dir, float length, float halfWidth, float time)
        {
            GameAudio.Sfx("warn", 1f, 0.25f);
            var go = new GameObject("LineWarn");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<LineWarn>();
            w.total = Mathf.Max(0.05f, time);
            w.HalfWidth = halfWidth;
            Monster who = null;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = m.transform.position - from; d.y = 0f;
                if (d.sqrMagnitude < 0.5f) { who = m; break; }
            }
            w.core = PowerFx.Of(who != null ? who.transform : null);
            go.transform.SetPositionAndRotation(new Vector3(from.x, 0.04f, from.z), Quaternion.LookRotation(dir));
            w.zone = FxZone.Line(go.transform, from, dir, length, halfWidth, PowerFx.Danger, w.core);
            if (who != null) PowerFx.Charge(who.transform, w.core, w.total, Mathf.Clamp(who.Height, 1f, 4.5f));
            w.Point(from, dir, length);
            return w;
        }

        /// <summary>改方向（魔王還在瞄準時每幀呼叫）</summary>
        public void Point(Vector3 from, Vector3 dir, float len)
        {
            Dir = dir;
            length = len;
            transform.position = new Vector3(from.x, 0.04f, from.z);
            transform.rotation = Quaternion.LookRotation(dir);
            zone.Size(HalfWidth, len);
        }



        /// <summary>這個位置在不在長條裡（margin = 多算幾公尺）</summary>
        public bool Contains(Vector3 p, float margin)
        {
            Vector3 l = transform.InverseTransformPoint(new Vector3(p.x, transform.position.y, p.z));
            return Mathf.Abs(l.x) < HalfWidth + margin && l.z > -margin && l.z < length + margin;
        }

        void Update()
        {
            t += Time.deltaTime;
            zone.K = Mathf.Clamp01(t / total);
            if (!done && t >= total)
            {
                done = true;
                var z = FxZone.Line(null, transform.position, Dir, length, HalfWidth, PowerFx.Danger, core, 0.5f);
                z.K = 1f; z.Fade(0.25f, true);
            }
            if (t >= total + 0.08f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 第 2 關魔王「蠻牙」：先畫出直線，再往那個方向衝撞。引牠撞上場地裡的大石頭會暈 4 秒，暈眩時受到兩倍傷害。
    /// 靠太近會甩頭。血量剩一半以後：衝完會轉身再衝一次。
    /// </summary>
    public class BossBoarKing : StageBoss
    {
        public const float RockR = 1.6f;
        const float Body = 1.6f, Speed = 18f, MaxRun = 19f, SwingR = 3.2f;

        /// <summary>魔王場裡的四顆大石頭（StageDecor 放模型和碰撞）</summary>
        public static readonly Vector3[] Rocks = { new Vector3(38.5f, 0f, 7.5f), new Vector3(38.5f, 0f, -7.5f), new Vector3(48.5f, 0f, 7.5f), new Vector3(48.5f, 0f, -7.5f) };

        enum Act { Rest, Aim, Charge, Swing, Stun }

        Act act = Act.Rest;
        float t, dur, restLeft = 1f, run;
        int count, again;
        bool hit, willStun, enraged;
        Vector3 dir, from;
        LineWarn line;

        public bool Stunned { get { return act == Act.Stun; } }
        protected override bool CanFall { get { return act == Act.Rest; } }
        protected override int Weary { get { return Stunned ? 2 : 0; } }
        public override string Status { get { return Stunned ? "暈眩中！傷害兩倍" : null; } }
        public override bool RunsIn { get { return true; } }

        public override int OnHurt(int dmg) { return Stunned ? dmg * 2 : dmg; }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = true;
                GameUI.Banner(m.data.name + "生氣了！", "衝完會轉身再衝一次", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (act != Act.Charge) PushPlayer(2f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 5f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Aim:
                    if (t < dur * 0.6f) { dir = ToPlayer(); run = RunLength(out willStun); if (line != null) line.Point(transform.position, dir, run); }   // 後面四成時間不再轉向，這時離開就躲得掉
                    m.LookAt(transform.position + dir * 5f);
                    if (t < dur) break;
                    act = Act.Charge; t = 0f; hit = false;
                    from = transform.position;
                    break;

                case Act.Charge:
                {
                    float d = Mathf.Min(run, t * Speed);
                    transform.position = new Vector3(from.x, 0f, from.z) + dir * d;
                    transform.rotation = Quaternion.LookRotation(dir);
                    m.MarkMoving();
                    if (Random.value < dt * 25f) SkillFx.Shockwave(transform.position, new Color(0.75f, 0.62f, 0.42f), 0.2f, 1.4f, 0.35f);   // 腳下揚塵
                    if (!hit && Flat(P.transform.position - transform.position) < Body + 0.6f) { hit = true; Combat.MonsterActionHitPlayer(m, P, 1.5f); SkillFx.Shake(0.3f, 0.25f); }
                    if (d < run) break;
                    if (willStun) { BeginStun(); break; }
                    if (enraged && again == 0) { again = 1; BeginAim(0.65f); break; }
                    Rest(1.3f);
                    break;
                }

                case Act.Swing:
                    if (t < dur) break;
                    HitArea(from, SwingR, 1f, new Color(1f, 0.7f, 0.4f));
                    Rest(1.2f);
                    break;

                case Act.Stun:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f))   // 頭上的星星
                    {
                        float a = t * 5f;
                        SkillFx.Glow(transform.position + new Vector3(Mathf.Cos(a), m.Height + 0.3f, Mathf.Sin(a)), new Color(1f, 0.9f, 0.3f), 0.9f, 0.2f, 0.5f);
                    }
                    if (t >= dur) Rest(0.6f);
                    break;
            }
        }

        void Next()
        {
            count++;
            again = 0;
            if (Flat(P.transform.position - transform.position) < 4.2f && count % 3 == 0)
            {
                act = Act.Swing; t = 0f; dur = 0.8f;
                m.PlayAttack(dur + 0.35f, dur);
                from = transform.position + ToPlayer() * 2f;
                WarnAt(from, SwingR, dur);
                return;
            }
            BeginAim(enraged ? 0.95f : 1.15f);
        }

        void BeginAim(float time)
        {
            act = Act.Aim; t = 0f; dur = time;
            dir = ToPlayer();
            run = RunLength(out willStun);
            line = LineWarn.Show(stage.transform, transform.position, dir, run, Body, time);
            m.Gather(time);
        }

        void BeginStun()
        {
            stage.Weak++;
            act = Act.Stun; t = 0f; dur = 4f;
            Vector3 at = transform.position + dir * Body;
            GameAudio.Sfx("boom");
            GameAudio.Sfx("break");
            SkillFx.Shake(0.5f, 0.4f);
            SkillFx.Shockwave(at, new Color(1f, 0.85f, 0.4f), 0.4f, 5f, 0.5f);
            SkillFx.Burst(at + Vector3.up * 1.5f, new Color(0.6f, 0.56f, 0.5f), 24, 6f, 0.35f, 0.8f, 1.5f);
            GameUI.Banner("撞暈了！", "趁現在猛打，傷害兩倍", new Color(1f, 0.85f, 0.3f));
        }

        void Rest(float time) { act = Act.Rest; restLeft = time; }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }

        /// <summary>往 dir 衝可以跑多遠：撞到石頭（stun = true）或場地邊緣就停</summary>
        float RunLength(out bool stun)
        {
            stun = false;
            Vector3 p = transform.position;
            for (float d = 0.25f; d <= MaxRun; d += 0.25f)
            {
                Vector3 q = p + dir * d;
                foreach (var r in Rocks)
                    if (Vector3.Dot(r - p, dir) > 0f && Flat(q - r) < RockR + Body * 0.75f) { stun = true; return d; }
                if (q.x < stage.info.bossGateX + 4f || q.x > 54f || Mathf.Abs(q.z) > 16f) return d;
            }
            return MaxRun;
        }
    }
}
