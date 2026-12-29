using UnityEngine;

namespace AstralJourney
{
    /// <summary>關卡魔王的基底：Monster 每幀呼叫 Tick，由它決定走位和出招（代替一般怪物的 AI）</summary>
    public abstract class StageBoss : MonoBehaviour
    {
        protected Monster m;
        protected StageManager stage;

        public virtual void Setup(Monster monster, StageManager manager) { m = monster; stage = manager; }
        public abstract void Tick(float dt);
        /// <summary>魔王被打到時可以改變傷害（暈眩時加倍、有小蟲保護時減少）</summary>
        public virtual int OnHurt(int dmg) { return dmg; }
        /// <summary>血量打到 0 的時候：回傳 true = 還沒結束，要變身（第 21 批）</summary>
        public virtual bool Revive() { return false; }
        /// <summary>顯示在魔王血條下面的狀態，null = 沒有</summary>
        public virtual string Status { get { return null; } }
        /// <summary>登場時從旁邊跑進來（false = 從天上掉下來）</summary>
        public virtual bool RunsIn { get { return false; } }

        // ───────────────────────── 暈眩條（第 10 批） ─────────────────────────
        // 每打一下就累積（傷害越高越多），滿了以後等這一招做完就倒下 4.5 秒，這時傷害 1.5 倍。每倒一次，下次要多打四分之一才會滿。

        public const float DizzyTime = 4.5f, DizzyMult = 1.5f;
        const float StunPart = 0.34f, StunSkill = 0.21f, StunPerHit = 0.012f, StunCounter = 0.08f;   // 光用普攻打掉 34% 血量會滿，用技能 21%（第 22 批）；每打一下、反擊再多一點
        float stun, stunNeed = 1f, dizzyT = -1f, bleedT;
        int bleeds;
        BreakKind nextKind = BreakKind.Down;
        /// <summary>現在是哪一種破綻（第 22 批）：倒地、浮空、重傷；沒有倒下是 None</summary>
        public BreakKind DizzyKind { get; private set; }
        public float DizzyLeft { get { return Dizzy ? DizzyTime - dizzyT : 0f; } }

        /// <summary>有沒有暈眩條（蛋、分身、會魔法的小怪沒有）</summary>
        public virtual bool HasStunBar { get { return true; } }
        public bool Dizzy { get { return dizzyT >= 0f; } }
        /// <summary>暈眩條（0～1）；倒下時是剩下的時間</summary>
        public float StunBar { get { return Dizzy ? 1f - dizzyT / DizzyTime : Mathf.Clamp01(stun / Need); } }
        float Need { get { return stunNeed * StageTask.StunNeed(StageManager.Diff); } }   // 難度越高要打越久
        /// <summary>倒下過幾次</summary>
        public int DizzyCount { get; private set; }

        /// <summary>現在可不可以倒下：在半空中、衝撞到一半時要等做完</summary>
        protected virtual bool CanFall { get { return true; } }
        /// <summary>倒下的瞬間：把做到一半的招式收掉</summary>
        protected virtual void OnFall() { }
        /// <summary>倒下時還要繼續跑的東西（已經丟出去的絲、毒液）</summary>
        protected virtual void Background(float dt) { }
        /// <summary>破綻的樣子：0 = 正常、1 = 站不穩（人跪下、野獸喘氣）、2 = 躺在地上</summary>
        protected virtual int Weary { get { return 0; } }

        /// <summary>每幀（Monster 呼叫）：倒下時不出招，其他時候照自己的 Tick</summary>
        public void Step(float dt)
        {
            Turn(dt);
            m.Daze(Dizzy ? (DizzyKind == BreakKind.Wound ? 1 : 2) : Weary);   // 重傷 = 跪著；倒下 = 真的躺在地上（第 16 批；原本是把站著的模型轉 78 度）
            if (!m.data.isBoss || (stage != null && stage.phase != StageManager.Phase.Boss)) return;
            Vector3 p = transform.position, q = Clamp(p);   // 被擊退也要留在魔王場裡，不然會卡在門外打不到
            if (q.x != p.x || q.z != p.z) transform.position = new Vector3(q.x, p.y, q.z);
        }

        void Turn(float dt)
        {
            if (Dizzy) { TickDizzy(dt); return; }
            if (HasStunBar && stun >= Need && CanFall && P != null && !P.IsDead) { FallDown(); return; }
            Tick(dt);
        }

        /// <summary>被打到（Monster.TakeDamage 呼叫）：先算魔王自己的弱點，再累積暈眩條</summary>
        public int Hurt(int raw)
        {
            int dmg = OnHurt(raw);
            if (!HasStunBar) return dmg;
            if (Dizzy) return Mathf.RoundToInt(dmg * BreakInfo.Mult(DizzyKind, HitFrom.Skill));
            AddStun(Mathf.Min(raw, dmg) / (m.MaxHP * (HitFrom.Skill ? StunSkill : StunPart)) + StunPerHit + (P != null && P.Countering ? StunCounter : 0f), HitFrom.Skill ? HitFrom.Kind : BreakKind.None);
            return dmg;
        }

        /// <summary>累積暈眩條；kind = 滿了以後會變成哪一種破綻（None = 不改）</summary>
        public void AddStun(float v, BreakKind kind = BreakKind.None) { if (Dizzy) return; stun += v; if (kind != BreakKind.None) nextKind = kind; }

        void SetKind(BreakKind kind)
        {
            DizzyKind = m.Dragon != null || kind == BreakKind.None ? BreakKind.Down : kind;   // 魔龍太大了，只會倒下
            if (DizzyKind == BreakKind.Wound) { bleeds = 10; bleedT = 0f; }
        }

        void FallDown()
        {
            dizzyT = 0f;
            DizzyCount++;
            SetKind(nextKind);
            OnFall();
            Color c = BreakInfo.Col(DizzyKind);
            GameUI.Banner("破綻！" + m.data.name + BreakInfo.Name(DizzyKind), "趁現在猛打：" + BreakInfo.Tip(DizzyKind), c);
            SkillFx.Shockwave(transform.position, c, 0.4f, 7f, 0.5f);
            SkillFx.Shake(0.4f, 0.35f);
            HitStop.Freeze(0.12f);
            GameAudio.Sfx("break");
        }

        void TickDizzy(float dt)
        {
            float old = dizzyT;
            dizzyT += dt;
            Background(dt);
            PushPlayer(Mathf.Min(2.4f, m.Height * 0.4f));
            Vector3 p = transform.position;
            bool air = DizzyKind == BreakKind.Air && dizzyT < DizzyTime - 0.35f;   // 浮空：飄在半空中，最後掉下來
            p.y = Mathf.MoveTowards(p.y, air ? 1.3f + Mathf.Sin(dizzyT * 3f) * 0.15f : 0f, (air ? 6f : 8f) * dt);   // 會飛的也掉到地上
            transform.position = p;
            if (air) transform.Rotate(0f, 40f * dt, 0f);
            bleedT -= dt;
            if (DizzyKind == BreakKind.Wound && bleeds > 0 && bleedT <= 0f) { bleedT = 0.3f; bleeds--; m.Bleed(0.003f); }
            if (Mathf.Floor(dizzyT * 5f) != Mathf.Floor(old * 5f))   // 頭上轉圈的星星
            {
                float a = dizzyT * 6f;
                SkillFx.Glow(transform.position + new Vector3(Mathf.Cos(a) * 1.2f, m.Height * 0.75f + 0.4f, Mathf.Sin(a) * 1.2f), new Color(1f, 0.9f, 0.3f), 0.9f, 0.2f, 0.45f);
            }
            if (dizzyT < DizzyTime) return;
            dizzyT = -1f;
            DizzyKind = BreakKind.None;
            nextKind = BreakKind.Down;
            stun = 0f;
            stunNeed *= 1.25f;
        }



        /// <summary>依照怪物 id 掛上對應的魔王</summary>
        public static StageBoss Attach(Monster m)
        {
            if (m.data.id == "boar_king") return m.gameObject.AddComponent<BossBoarKing>();
            if (m.data.id == "bug_queen") return m.gameObject.AddComponent<BossBugQueen>();
            if (m.data.id == "night_shade") return m.gameObject.AddComponent<BossNightShade>();
            if (m.data.id == "gram") return m.gameObject.AddComponent<BossGram>();   // 新故事（第 31 批）
            if (m.data.id == "silver_fang") return m.gameObject.AddComponent<BossSilverFang>();
            if (m.data.id == "blight_wing") return m.gameObject.AddComponent<BossBlightWing>();
            if (m.data.id == "leo") return m.gameObject.AddComponent<BossLeo>();
            if (m.data.id == "frost_giant") return m.gameObject.AddComponent<BossFrostGiant>();
            if (m.data.id == "fallen_angel") return m.gameObject.AddComponent<BossFallenAngel>();
            if (m.data.id == "nox") return m.gameObject.AddComponent<BossNox>();
            if (m.data.id == "nox_dragon") return m.gameObject.AddComponent<BossNoxDragon>();
            return m.gameObject.AddComponent<BossPuruKing>();
        }

        /// <summary>魔王該生氣了：血量剩一半，困難和極限一開始就是</summary>
        protected bool Rage { get { return StageManager.Diff > 0 || m.hp <= m.MaxHP / 2; } }
        /// <summary>出招之間休息得多快：難度越高休息越短</summary>
        protected static float RestSpeed { get { return StageManager.Diff == StageTask.Extreme ? 1.4f : StageManager.Diff == StageTask.Hard ? 1.15f : 1f; } }

        protected static PlayerController P { get { return PlayerController.Instance; } }
        protected static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        /// <summary>留在魔王場裡</summary>
        protected virtual Vector3 Clamp(Vector3 p)
        {
            if (stage == null) return WorldBuilder.ClampToMap(p);   // 新故事的魔王沒有關卡（第 31 批）
            p.x = Mathf.Clamp(p.x, stage.info.bossGateX + 4f, 54f);
            p.z = Mathf.Clamp(p.z, -16f, Mathf.Min(16f, stage.info.north - 1f));
            return WorldBuilder.ClampToMap(p);
        }

        /// <summary>魔王是實心的：玩家太靠近就往外推，不會被蓋在身體裡</summary>
        protected void PushPlayer(float radius)
        {
            foreach (var q in PlayerController.Members)   // 夥伴也一樣（第 31 批）
            {
                if (q == null || q.IsDead) continue;
                Vector3 d = q.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude >= radius) continue;
                if (d.sqrMagnitude < 0.01f) d = -transform.forward;
                Vector3 want = new Vector3(transform.position.x, 0f, transform.position.z) + d.normalized * radius;
                q.transform.position = WorldBuilder.ClampToMap(Vector3.MoveTowards(q.transform.position, want, 18f * Time.deltaTime));
            }
        }

        /// <summary>固定在地上的紅圈（不跟著魔王移動）</summary>
        protected AttackWarn WarnAt(Vector3 pos, float radius, float time)
        {
            var spot = new GameObject("WarnSpot");
            if (stage != null) spot.transform.SetParent(stage.transform, false);
            spot.transform.position = new Vector3(pos.x, 0f, pos.z);
            Destroy(spot, time + 0.3f);
            GameAudio.Sfx("warn", 1f, 0.25f);
            return AttackWarn.Show(spot.transform, radius, time);
        }

        /// <summary>範圍攻擊打中的瞬間：人在圈內就受傷，mult 是攻擊力倍率</summary>
        protected void HitArea(Vector3 pos, float radius, float mult, Color c)
        {
            SkillFx.Shockwave(pos, c, 0.4f, radius * 1.15f, 0.45f);
            SkillFx.Shake(0.25f, 0.25f);
            GameAudio.SfxAt("slam", pos);
            foreach (var q in PlayerController.Members.ToArray())   // 圈子裡的每個人都會被打到（第 31 批）
            {
                if (q == null || q.IsDead) continue;
                if (Flat(q.transform.position - pos) <= radius) Combat.MonsterActionHitPlayer(m, q, mult);
                else q.NearMiss(pos, radius);   // 最後一刻翻出去，也可能是完美閃避
            }
        }
    }

    /// <summary>
    /// 第 1 關魔王「噗嚕王」：跳起來壓下、原地重壓、吐出小噗嚕。每次出招後會停下來喘氣，那時就是進攻的機會。
    /// 血量剩一半以後：跳壓變成連跳三次，小噗嚕多吐一隻。
    /// </summary>
    public class BossPuruKing : StageBoss
    {
        static readonly Color Pink = new Color(1f, 0.5f, 0.72f);
        const float JumpRadius = 3.6f, SlamRadius = 4.4f, SpitTime = 0.7f;

        enum Act { Rest, Jump, Slam, Spit }

        Act act = Act.Rest;
        float t, dur = 1f, restLeft = 0.8f;
        int jumpsLeft, count;
        Vector3 from, to;
        readonly System.Collections.Generic.List<Monster> minis = new System.Collections.Generic.List<Monster>();

        public bool Enraged { get; private set; }
        protected override bool CanFall { get { return act == Act.Rest; } }


        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            AddCrown();
        }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            stage.Weak += minis.RemoveAll(x => x == null || x.IsDead);   // 額外目標：打倒吐出來的小噗嚕
            if (!Enraged && Rage)
            {
                Enraged = true;
                GameUI.Banner(m.data.name + "生氣了！", "會連跳三次，不要貪刀", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (transform.position.y < 1f) PushPlayer(2.6f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 6f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Jump:
                {
                    float k = Mathf.Clamp01(t / dur);
                    float j = Mathf.Clamp01((k - 0.16f) / 0.84f);   // 一開始先蹲低，落地的時間不變
                    Vector3 p = Vector3.Lerp(from, to, j);
                    p.y = Mathf.Sin(j * Mathf.PI) * 6.5f;
                    transform.position = p;
                    if (k < 1f) break;
                    HitArea(to, JumpRadius, 1.3f, Pink);
                    if (--jumpsLeft > 0) BeginJump(); else Rest(Enraged ? 2.4f : 1.9f);
                    break;
                }

                case Act.Slam:
                {
                    float k = Mathf.Clamp01(t / dur);
                    transform.position = new Vector3(from.x, k > 0.6f ? Mathf.Sin((k - 0.6f) / 0.4f * Mathf.PI) * 2f : 0f, from.z);   // 最後一刻小跳一下再壓
                    if (k < 1f) break;
                    HitArea(from, SlamRadius, 1f, Pink);
                    Rest(1.7f);
                    break;
                }

                case Act.Spit:
                    m.LookAt(P.transform.position);
                    if (t < SpitTime) break;
                    for (int i = 0; i < (Enraged ? 3 : 2); i++)
                    {
                        Vector3 d = Quaternion.Euler(0f, (i - 1) * 50f, 0f) * transform.forward;
                        var mini = stage.Spawn("puru_mini", Clamp(transform.position + d * 4.5f));
                        mini.Aggro();
                        minis.Add(mini);
                    }
                    SkillFx.Shockwave(transform.position, Pink, 0.3f, 4f, 0.4f);
                    Rest(1.6f);
                    break;
            }
        }

        void Next()
        {
            count++;
            float d = Flat(P.transform.position - transform.position);
            if (count % 4 == 3 && Minis() < 4) { act = Act.Spit; t = 0f; m.PlayAttack(SpitTime + 0.3f, SpitTime); return; }
            if (d < 4.2f && count % 2 == 0)
            {
                act = Act.Slam; t = 0f; dur = 0.95f;
                from = new Vector3(transform.position.x, 0f, transform.position.z);
                WarnAt(from, SlamRadius, dur);
                m.Gather(dur * 0.6f);
                return;
            }
            jumpsLeft = Enraged ? 3 : 1;
            BeginJump();
        }

        void BeginJump()
        {
            act = Act.Jump;
            t = 0f;
            dur = Enraged ? 0.9f : 1.1f;
            from = new Vector3(transform.position.x, 0f, transform.position.z);
            to = Clamp(P.transform.position);
            to.y = 0f;
            m.LookAt(to);
            WarnAt(to, JumpRadius, dur);
            m.Gather(dur * 0.16f);
        }

        void Rest(float time)
        {
            act = Act.Rest;
            restLeft = time;
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
        }

        int Minis()
        {
            int n = 0;
            foreach (var x in Monster.All) if (x != null && !x.IsDead && x.data.id == "puru_mini") n++;
            return n;
        }

        // 頭上的金色皇冠：掛在最高的骨頭上，會跟著身體彈跳
        void AddCrown()
        {
            float top = m.Height;
            Transform head = null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var b in r.bones)
                    if (b != null && !b.name.EndsWith("_tip") && (head == null || b.position.y > head.position.y)) head = b;
            var crown = new GameObject("Crown").transform;
            crown.position = transform.position + Vector3.up * (top * 0.93f);
            crown.rotation = transform.rotation;
            var gold = new Color(1f, 0.78f, 0.2f);
            Material shine = DropLook.Shiny(gold), dark = DropLook.Shiny(new Color(0.86f, 0.55f, 0.12f));
            PowerFx.Add(crown, DropLook.Lathe("crown_band", 32, false, 0.70f, -0.10f, 0.80f, -0.08f, 0.80f, 0.16f, 0.76f, 0.20f, 0.70f, 0.18f, 0.70f, -0.10f), shine, Vector3.zero, Quaternion.identity, Vector3.one);
            PowerFx.Add(crown, DropLook.Lathe("crown_edge", 32, false, 0.79f, -0.13f, 0.85f, -0.09f, 0.79f, -0.05f), dark, Vector3.zero, Quaternion.identity, Vector3.one);
            for (int i = 0; i < 8; i++)   // 八個尖角（一高一低），尖端一顆珠子，圈上鑲寶石
            {
                float a = i * 45f, h = i % 2 == 0 ? 1f : 0.68f;
                Quaternion q = Quaternion.Euler(0f, a, 0f);
                Vector3 d = q * Vector3.forward;
                PowerFx.Add(crown, DropLook.Lathe("crown_spike", 10, false, 0.21f, 0f, 0.17f, 0.12f, 0.07f, 0.42f, 0.03f, 0.56f, 0f, 0.58f), shine, d * 0.74f + Vector3.up * 0.13f, q * Quaternion.Euler(9f, 0f, 0f), new Vector3(1f, h, 0.42f));
                PowerFx.Add(crown, DropLook.Lathe("crown_pearl", 12, false, 0f, -0.08f, 0.057f, -0.057f, 0.08f, 0f, 0.057f, 0.057f, 0f, 0.08f), i % 2 == 0 ? DropLook.Shiny(new Color(0.95f, 0.24f, 0.38f)) : dark, d * (0.74f + h * 0.09f) + Vector3.up * (0.14f + h * 0.62f), Quaternion.identity, Vector3.one * (i % 2 == 0 ? 1.25f : 0.9f));
                if (i % 2 == 0) PowerFx.Add(crown, DropLook.Lathe("crown_gem", 6, true, 0f, -0.10f, 0.09f, 0f, 0f, 0.10f), DropLook.Shiny(new Color(0.30f, 0.72f, 1f)), d * 0.80f + Vector3.up * 0.04f, q, new Vector3(1f, 1f, 0.7f));
            }
            crown.SetParent(head != null ? head : transform, true);
        }
    }
}
