using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>夜影丟出來的飛刀：沿直線飛，同一批只會打中玩家一次</summary>
    public class ShadowKnife : MonoBehaviour
    {
        public class Volley { public bool hit; }   // 同一批飛刀共用

        Monster owner;
        Volley volley;
        Vector3 dir;
        float left;
        const float Speed = 24f;

        public static void Throw(Monster owner, Vector3 from, Vector3 dir, float length, Volley v)
        {
            var go = new GameObject("ShadowKnife");
            go.transform.SetParent(owner.transform.parent, false);
            go.transform.position = new Vector3(from.x, 1.2f, from.z);
            go.transform.rotation = Quaternion.LookRotation(dir);
            var k = go.AddComponent<ShadowKnife>();
            k.owner = owner; k.volley = v; k.dir = dir; k.left = length;
            PowerFx.Blade(go.transform, new Color(0.62f, 0.36f, 1f), 1.35f);
        }

        void Update()
        {
            float step = Speed * Time.deltaTime;
            transform.position += dir * step;
            left -= step;
            var p = PlayerController.Instance;
            if (!volley.hit && owner != null && !owner.IsDead && p != null && !p.IsDead)
            {
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 1f) { volley.hit = true; Combat.MonsterActionHitPlayer(owner, p, 0.8f); }
            }
            if (left <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 第 4 關魔王「夜影」（人形）：丟一排飛刀、消失後出現在玩家背後揮刀。
    /// 血量剩一半以後會變出 3 個分身，只有真身腳下有影子：打中真身就識破（4 秒內傷害 1.5 倍），打錯的分身會爆炸。
    /// </summary>
    public class BossNightShade : StageBoss
    {
        static readonly Color Purple = new Color(0.62f, 0.35f, 1f);
        const float KnifeLen = 17f, StrikeR = 2.8f, SplitTime = 9f;

        enum Act { Rest, Throw, Vanish, Strike, Split, Exposed }

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f;
        int count, strikes;
        bool enraged, hidden, splitNext, volleyOut;
        Vector3 strikeAt;
        GameObject shadow;
        Renderer[] rends;
        readonly List<LineWarn> lines = new List<LineWarn>();
        readonly List<Monster> clones = new List<Monster>();
        readonly List<Vector4> bombs = new List<Vector4>();   // 打錯的分身：x、z = 位置，w = 還有幾秒爆炸

        public int Clones { get { return clones.Count; } }
        public bool Hidden { get { return hidden; } }
        public bool Exposed { get { return act == Act.Exposed; } }
        public bool HasShadow { get { return shadow != null; } }
        public List<Monster> CloneList { get { return clones; } }
        public override string Status { get { return Exposed ? "被識破了！傷害 1.5 倍" : act == Act.Split ? "哪一個腳下有影子？" : null; } }

        protected override bool CanFall { get { return act == Act.Rest; } }
        protected override int Weary { get { return Exposed ? 1 : 0; } }
        protected override void Background(float dt) { UpdateBombs(dt); }

        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            rends = GetComponentsInChildren<Renderer>();
        }

        public override int OnHurt(int dmg)
        {
            if (act == Act.Split)   // 打中真身：分身全部消失
            {
                ClearClones();
                stage.Weak++;
                act = Act.Exposed; t = 0f; dur = 4f;
                GameUI.Banner("識破了！", "趁現在猛打，傷害 1.5 倍", new Color(1f, 0.85f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.85f, 0.4f), 0.4f, 5f, 0.5f);
            }
            return Exposed ? Mathf.RoundToInt(dmg * 1.5f) : dmg;
        }

        public override void Tick(float dt)
        {
            UpdateBombs(dt);
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = splitNext = true;
                GameUI.Banner(m.data.name + "生氣了！", "分身沒有影子，找出真正的牠", new Color(1f, 0.35f, 0.3f));
            }
            t += dt;
            if (!hidden) PushPlayer(1.2f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 7f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Throw:
                    if (t < dur * 0.55f) Aim();   // 後面不再轉向，這時往旁邊走就躲得掉
                    m.LookAt(P.transform.position);
                    if (t < dur) break;
                    Release(m, new ShadowKnife.Volley());
                    Rest(1.5f);
                    break;

                case Act.Vanish:
                    if (t < dur) break;
                    if (splitNext) { splitNext = false; Split(); break; }
                    transform.position = Clamp(P.transform.position - P.transform.forward * 2.4f);
                    transform.rotation = Quaternion.LookRotation(ToPlayer(transform.position));
                    Show();
                    act = Act.Strike; t = 0f; dur = enraged ? 0.65f : 0.8f;
                    strikeAt = transform.position + ToPlayer(transform.position) * 1.8f;
                    WarnAt(strikeAt, StrikeR, dur);
                    m.PlayAttack(dur + 0.4f, dur);
                    break;

                case Act.Strike:
                    if (t < dur) break;
                    HitArea(strikeAt, StrikeR, 1.25f, Purple);
                    if (--strikes > 0) BeginVanish(); else Rest(1.7f);
                    break;

                case Act.Split:
                    m.LookAt(P.transform.position);
                    if (!volleyOut && t > SplitTime - 1f) { volleyOut = true; AimAll(); }
                    if (t < SplitTime) break;
                    var v = new ShadowKnife.Volley();   // 一直沒找出來：四個方向同時丟飛刀
                    foreach (var l in lines) if (l != null) ShadowKnife.Throw(m, l.transform.position, l.Dir, KnifeLen, v);
                    lines.Clear();
                    ClearClones();
                    Rest(1.8f);
                    break;

                case Act.Exposed:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f)) SkillFx.Glow(transform.position + Vector3.up * (m.Height + 0.3f), new Color(1f, 0.9f, 0.3f), 0.9f, 0.2f, 0.5f);
                    if (t >= dur) Rest(0.5f);
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            if (enraged && count % 5 == 0) splitNext = true;
            if (splitNext || count % 2 == 0) { strikes = enraged ? 2 : 1; BeginVanish(); return; }
            act = Act.Throw;
            dur = enraged ? 0.85f : 1f;
            lines.Clear();
            for (int i = 0; i < (enraged ? 5 : 3); i++) lines.Add(LineWarn.Show(stage.transform, transform.position, ToPlayer(transform.position), KnifeLen, 0.4f, dur));
            Aim();
            m.PlayAttack(dur + 0.4f, dur);
        }

        void Rest(float time) { act = Act.Rest; restLeft = time; }

        // ── 飛刀 ──

        void Aim()
        {
            Vector3 d = ToPlayer(transform.position);
            for (int i = 0; i < lines.Count; i++)
                if (lines[i] != null) lines[i].Point(transform.position, Quaternion.Euler(0f, (i - (lines.Count - 1) * 0.5f) * 15f, 0f) * d, KnifeLen);
        }

        void Release(Monster owner, ShadowKnife.Volley v)
        {
            foreach (var l in lines) if (l != null) ShadowKnife.Throw(owner, l.transform.position, l.Dir, KnifeLen, v);
            lines.Clear();
        }

        void AimAll()
        {
            lines.Clear();
            lines.Add(LineWarn.Show(stage.transform, transform.position, ToPlayer(transform.position), KnifeLen, 0.4f, 1f));
            foreach (var c in clones) if (c != null) lines.Add(LineWarn.Show(stage.transform, c.transform.position, ToPlayer(c.transform.position), KnifeLen, 0.4f, 1f));
        }

        // ── 消失、出現 ──

        void BeginVanish()
        {
            Smoke(transform.position);
            act = Act.Vanish; t = 0f; dur = 0.6f;
            hidden = true;
            foreach (var r in rends) if (r != null) r.enabled = false;
            Monster.All.Remove(m);   // 看不到的時候也打不到
        }

        void Show()
        {
            hidden = false;
            foreach (var r in rends) if (r != null) r.enabled = true;
            if (!Monster.All.Contains(m)) Monster.All.Add(m);
            Smoke(transform.position);
        }

        static void Smoke(Vector3 p)
        {
            SkillFx.Burst(p + Vector3.up * 1.2f, new Color(0.34f, 0.20f, 0.52f), 22, 3.5f, 0.6f, 0.6f, 0f);
            SkillFx.Shockwave(p, Purple, 0.3f, 2.4f, 0.4f);
        }

        // ── 分身 ──

        void Split()
        {
            int real = Random.Range(0, 4);
            Vector3 c = Clamp(P.transform.position);
            c.x = Mathf.Clamp(c.x, stage.info.bossGateX + 10f, 48f);
            c.z = Mathf.Clamp(c.z, -10f, stage.info.north - 6f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 at = Clamp(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.5f);
                if (i == real) { transform.position = at; Show(); continue; }
                var k = stage.Spawn("shade_clone", at);
                k.boss = k.gameObject.AddComponent<ShadeClone>();
                k.boss.Setup(k, stage);
                ((ShadeClone)k.boss).owner = this;
                clones.Add(k);
                Smoke(at);
            }
            shadow = new GameObject("RealShadow");   // 真身腳下的深色影子
            shadow.transform.SetParent(transform, false);
            BlobShadow.Attach(shadow.transform, 3.4f);
            BlobShadow.Attach(shadow.transform, 2.8f);
            act = Act.Split; t = 0f; volleyOut = false;
        }

        /// <summary>打錯了：分身消失，原地過一下爆炸</summary>
        public void Popped(Monster c)
        {
            if (!clones.Remove(c)) return;
            Smoke(c.transform.position);
            WarnAt(c.transform.position, StrikeR, 0.8f);
            bombs.Add(new Vector4(c.transform.position.x, 0f, c.transform.position.z, 0.8f));
            Destroy(c.gameObject);
        }

        void ClearClones()
        {
            foreach (var c in clones) if (c != null) { Smoke(c.transform.position); Destroy(c.gameObject); }
            clones.Clear();
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
            lines.Clear();
            if (shadow != null) Destroy(shadow);
            shadow = null;
        }

        void UpdateBombs(float dt)
        {
            for (int i = bombs.Count - 1; i >= 0; i--)
            {
                Vector4 b = bombs[i];
                b.w -= dt;
                bombs[i] = b;
                if (b.w > 0f) continue;
                bombs.RemoveAt(i);
                HitArea(new Vector3(b.x, 0f, b.z), StrikeR, 1f, Purple);
            }
        }

        static Vector3 ToPlayer(Vector3 from)
        {
            Vector3 d = P.transform.position - from;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }
    }

    /// <summary>夜影的分身：站著看玩家，沒有影子，被打一下就消失</summary>
    public class ShadeClone : StageBoss
    {
        public BossNightShade owner;
        bool hit;
        public override bool HasStunBar { get { return false; } }

        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public override int OnHurt(int dmg) { hit = true; return 0; }

        public override void Tick(float dt)
        {
            if (P != null) m.LookAt(P.transform.position);
            if (hit && owner != null) owner.Popped(m);
        }
    }
}
