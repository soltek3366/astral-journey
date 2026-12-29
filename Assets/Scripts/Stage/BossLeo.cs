using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>法師丟出來的火球：沿直線飛，同一批只會打中玩家一次</summary>
    public class SpellBall : MonoBehaviour
    {
        Monster owner;
        ShadowKnife.Volley volley;
        Vector3 dir;
        float left, speed, mult;
        bool magic;     // 光或闇：打中時不是火的爆炸
        Color tint;

        public static void Throw(Monster owner, Vector3 from, Vector3 dir, float length, float speed, float mult, ShadowKnife.Volley v)
        {
            var go = new GameObject("SpellBall");
            go.transform.SetParent(owner.transform.parent, false);
            go.transform.position = new Vector3(from.x, 1.2f, from.z);
            var b = go.AddComponent<SpellBall>();
            b.owner = owner; b.volley = v; b.dir = dir; b.left = length; b.speed = speed; b.mult = mult;
            var el = Elements.Of(owner.data);
            b.magic = el == Element.Light || el == Element.Dark || el == Element.Wood;
            b.tint = Tint(el);
            if (owner.data.character == "hero_archer")   // 風羽獵手：射出去的是箭（第 19 批）
            {
                go.transform.rotation = Quaternion.LookRotation(dir);
                PowerFx.ArrowBody(go.transform, b.tint, 1.9f);
            }
            else PowerFx.Orb(go.transform, b.tint, 0.85f, true);
            SkillFx.Trail(go.transform.position, go.transform.position + dir * length, length / speed, b.tint, 0.5f, 5f);
        }

        /// <summary>法術的顏色：光、闇、風（草）、其他是火</summary>
        public static Color Tint(Element el) { return el == Element.Light ? new Color(1f, 0.90f, 0.55f) : el == Element.Dark ? new Color(0.60f, 0.35f, 1f) : el == Element.Wood ? new Color(0.50f, 1f, 0.60f) : new Color(1f, 0.5f, 0.15f); }

        void Update()
        {
            float step = speed * Time.deltaTime;
            transform.position += dir * step;
            left -= step;
            var p = PlayerController.Instance;
            if (!volley.hit && owner != null && !owner.IsDead && p != null && !p.IsDead)
            {
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 1f)
                {
                    volley.hit = true;
                    Combat.MonsterActionHitPlayer(owner, p, mult);
                    if (magic) { PowerFx.Blast(transform.position, tint, 2.4f, 0.4f); SkillFx.Shockwave(transform.position, tint, 0.3f, 2.4f, 0.35f); SkillFx.Burst(transform.position, tint, 20, 5f, 0.25f, 0.5f); }
                    else SkillFx.FireExplosion(transform.position);
                    left = 0f;
                }
            }
            if (left <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>會魔法的小怪（見習法師、首席弟子）：保持距離，地上先出現直線，再沿著直線丟火球。重擊可以打斷</summary>
    public class MageMob : StageBoss
    {
        const float Len = 13f;
        float cool, t = -1f, dur;
        public override bool HasStunBar { get { return false; } }
        readonly List<LineWarn> lines = new List<LineWarn>();

        public override void Setup(Monster monster, StageManager manager) { base.Setup(monster, manager); cool = Random.Range(0.6f, 2.2f); }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > 13f && m.hp >= m.MaxHP) return;   // 還沒發現玩家
            d = dist > 0.1f ? d / dist : transform.forward;
            if (t >= 0f)   // 詠唱中
            {
                t += dt;
                if (t < dur * 0.6f) Aim(d);
                m.LookAt(P.transform.position);
                if (t < dur) return;
                t = -1f;
                var v = new ShadowKnife.Volley();
                foreach (var l in lines) if (l != null) SpellBall.Throw(m, l.transform.position, l.Dir, Len, 15f, 1f, v);   // 被重擊打斷：直線已經消失，就不會丟
                lines.Clear();
                cool = Random.Range(1.6f, 2.6f);
                return;
            }
            cool -= dt;
            if (dist > 8.5f) m.Walk(P.transform.position, dt);
            else if (dist < 3.5f && cool > 0.5f) m.Walk(transform.position - d * 4f, dt);   // 太近就往後退
            else m.LookAt(P.transform.position);
            if (cool > 0f || dist > 10f) return;
            t = 0f; dur = 1f;
            lines.Clear();
            for (int i = 0; i < m.data.caster; i++) lines.Add(LineWarn.Show(stage.transform, transform.position, d, Len, 0.4f, dur));
            Aim(d);
            var el = Elements.Of(m.data);
            SkillFx.CastCircle(transform, SpellBall.Tint(el), dur);
            m.PlayAttack(dur + 0.4f, dur);
        }

        void Aim(Vector3 d)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i] != null) lines[i].Point(transform.position, Quaternion.Euler(0f, (i - (lines.Count - 1) * 0.5f) * 18f, 0f) * d, Len);
        }
    }

    /// <summary>
    /// 第 7 關魔王「雷歐」（墮落法師）：扇形火球、一整排冰刺（打中會變慢），被貼身太久會瞬間移動。
    /// 每隔一陣子會詠唱「大雷雨」：念完以前打中他 8 下就會中斷並暈眩（傷害 1.5 倍），沒打斷就整場落雷。
    /// 血量剩一半以後：火球變 5 顆，丟火球和冰刺時同時落雷。
    /// </summary>
    public class BossLeo : StageBoss
    {
        public const int BreakHits = 8;
        const float ChantTime = 5.5f, FireLen = 18f, IceLen = 17f, StrikeR = 2.3f;
        static readonly Color Volt = new Color(0.70f, 0.80f, 1f), FireCol = new Color(1f, 0.5f, 0.2f), IceCol = new Color(0.6f, 0.9f, 1f);

        enum Act { Rest, Fire, Ice, Chant, Broken, Storm }

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, next, blinkCd = 4f;
        int count, hits, waves;
        bool enraged, chantNext;
        GameObject circle;
        readonly List<LineWarn> lines = new List<LineWarn>();

        public bool Chanting { get { return act == Act.Chant; } }
        public bool Broken { get { return act == Act.Broken; } }
        protected override int Weary { get { return Broken ? 1 : 0; } }
        public bool Storming { get { return act == Act.Storm; } }
        public override string Status
        {
            get { return Chanting ? "詠唱大雷雨　" + Mathf.CeilToInt(dur - t) + " 秒　再打 " + hits + " 下就中斷" : Broken ? "詠唱中斷！傷害 1.5 倍" : Storming ? "大雷雨！避開紅圈" : null; }
        }

        void OnDestroy() { if (circle != null) Destroy(circle); }

        protected override bool CanFall { get { return act == Act.Rest || act == Act.Chant || act == Act.Storm; } }
        protected override void OnFall()
        {
            if (Chanting) stage.Weak++;   // 念到一半倒下，也算打斷詠唱
            if (circle != null) Destroy(circle);
            Rest(0.6f);
        }

        public override int OnHurt(int dmg)
        {
            if (Chanting && --hits <= 0)
            {
                stage.Weak++;
                act = Act.Broken; t = 0f; dur = 4.5f;
                if (circle != null) Destroy(circle);
                GameUI.Banner("詠唱中斷！", "趁現在猛打，傷害 1.5 倍", new Color(1f, 0.85f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.85f, 0.4f), 0.4f, 6f, 0.5f);
                SkillFx.Shake(0.3f, 0.3f);
            }
            return Broken ? Mathf.RoundToInt(dmg * 1.5f) : dmg;
        }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = true;
                if (!Chanting) chantNext = true;
                GameUI.Banner(m.data.name + "生氣了！", "會同時放兩種魔法", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            blinkCd -= dt;
            PushPlayer(1.1f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 10f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Fire:
                    if (t < dur * 0.6f) Aim(FireLen);   // 後面不再轉向，這時往旁邊走就躲得掉
                    m.LookAt(P.transform.position);
                    if (t < dur) break;
                    var v = new ShadowKnife.Volley();
                    foreach (var l in lines) if (l != null) SpellBall.Throw(m, l.transform.position, l.Dir, FireLen, 17f, 0.95f, v);
                    lines.Clear();
                    Rest(1.1f);
                    break;

                case Act.Ice:
                    if (t < dur * 0.55f) Aim(IceLen);
                    if (t < dur) break;
                    if (lines[0] != null) IceRow(lines[0]);
                    lines.Clear();
                    Rest(1.2f);
                    break;

                case Act.Chant:
                    m.LookAt(P.transform.position);
                    if (Random.value < dt * 5f) SkillFx.Bolt(transform.position + new Vector3(Random.Range(-2f, 2f), 7f, Random.Range(-2f, 2f)), transform.position + Vector3.up * m.Height, Volt, 0.15f, 0.2f);
                    if (t < dur) break;
                    act = Act.Storm; t = 0f; next = 0f; waves = enraged ? 6 : 5;
                    m.Channel((waves + 1) * 0.95f);
                    GameUI.Banner("大雷雨！", "避開紅圈，跑到空的地方", Volt);
                    break;

                case Act.Broken:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f)) SkillFx.Glow(transform.position + Vector3.up * (m.Height + 0.3f), new Color(1f, 0.9f, 0.3f), 0.9f, 0.2f, 0.5f);
                    if (t >= dur) Rest(0.4f);
                    break;

                case Act.Storm:
                    if (t < next) break;
                    next += 0.95f;
                    if (waves-- <= 0) { Rest(1.4f); break; }
                    Strike(P.transform.position, 0f);
                    for (int i = 0; i < 6; i++) Strike(new Vector3(Random.Range(stage.info.bossGateX + 5f, 53f), 0f, Random.Range(-14f, stage.info.north - 2f)), 0.1f + i * 0.13f);   // 一道一道劈，不會同時
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            if (count % 4 == 0) chantNext = true;
            if (chantNext) { chantNext = false; BeginChant(); return; }
            if (blinkCd <= 0f && Flat(P.transform.position - transform.position) < 4f)   // 被貼身太久就閃開
            {
                blinkCd = 6f;
                Vector3 best = transform.position;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 q = Clamp(P.transform.position + Quaternion.Euler(0f, i * 45f + count * 20f, 0f) * Vector3.forward * 8f);
                    if (Flat(q - P.transform.position) > Flat(best - P.transform.position) + 0.5f) best = q;
                }
                Blink(best);
            }
            bool ice = count % 2 == 0;
            act = ice ? Act.Ice : Act.Fire;
            dur = enraged ? 0.95f : 1.1f;
            float len = ice ? IceLen : FireLen;
            lines.Clear();
            for (int i = 0; i < (ice ? 1 : enraged ? 5 : 3); i++) lines.Add(LineWarn.Show(stage.transform, transform.position, ToPlayer(), len, ice ? 1.6f : 0.45f, dur));
            Aim(len);
            SkillFx.CastCircle(transform, ice ? IceCol : FireCol, dur);
            if (enraged) Strike(P.transform.position + P.transform.right * (Random.value < 0.5f ? 3f : -3f), 0f);   // 兩種魔法一起放：往哪邊躲也要看
            m.PlayAttack(dur + 0.4f, dur);
        }

        void BeginChant()
        {
            Blink(new Vector3(stage.info.bossX, 0f, 0f));
            act = Act.Chant; t = 0f; dur = ChantTime; hits = BreakHits;
            circle = FxQuad.Spawn(SkillFx.Rune, transform.position + Vector3.up * 0.08f, Volt, 5f, 9f, dur + 0.2f, true, true, 60f).gameObject;
            GameUI.Banner(m.data.name + "開始詠唱！", "念完以前打中他 " + BreakHits + " 下", Volt);
            m.Channel(dur);
        }

        void Rest(float time) { act = Act.Rest; restLeft = enraged ? time * 0.8f : time; }

        void Strike(Vector3 at, float later) { LightningStrike.Drop(stage.transform, Clamp(at), StrikeR, 1.15f + later, m, 0.9f); }

        void IceRow(LineWarn line)
        {
            StartCoroutine(Spikes(line.transform.position, line.Dir));
            SkillFx.Shake(0.25f, 0.3f);
            if (!line.Contains(P.transform.position, 0.2f)) return;
            if (!P.Invulnerable) P.SlowDown(2f);
            Combat.MonsterActionHitPlayer(m, P, 1.15f);
        }

        /// <summary>冰刺從近到遠一根一根竄出來</summary>
        static IEnumerator Spikes(Vector3 from, Vector3 dir)
        {
            for (float d = 1.6f; d <= IceLen; d += 1.7f)
            {
                SkillFxEx.IceSpike(from + dir * d, 1f + d * 0.03f);
                yield return null;
            }
        }

        void Aim(float len)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i] != null) lines[i].Point(transform.position, Quaternion.Euler(0f, (i - (lines.Count - 1) * 0.5f) * 14f, 0f) * ToPlayer(), len);
        }

        void Blink(Vector3 to)
        {
            Puff(transform.position);
            to = Clamp(to);
            transform.position = new Vector3(to.x, 0f, to.z);
            transform.rotation = Quaternion.LookRotation(ToPlayer());
            Puff(transform.position);
        }

        static void Puff(Vector3 p)
        {
            SkillFx.Burst(p + Vector3.up * 1.4f, Volt, 24, 4f, 0.3f, 0.5f);
            SkillFx.Shockwave(p, Volt, 0.3f, 2.6f, 0.4f);
        }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }
    }
}
