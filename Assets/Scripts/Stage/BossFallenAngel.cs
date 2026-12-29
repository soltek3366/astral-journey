using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>從天上掉下來的東西（黑羽毛、星星）：地上先亮紅圈，時間到就砸下來</summary>
    public class SkyDrop : MonoBehaviour
    {
        Monster owner;
        float left, radius, mult;
        Color color;

        public static void Drop(Transform parent, Vector3 pos, float radius, float time, Monster owner, float mult, Color c)
        {
            var go = new GameObject("SkyDrop");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var s = go.AddComponent<SkyDrop>();
            s.owner = owner; s.left = time; s.radius = radius; s.mult = mult; s.color = c;
            AttackWarn.Show(go.transform, radius, time);
        }

        void Update()
        {
            float old = left;
            left -= Time.deltaTime;
            Vector3 at = transform.position;
            if (old > 0.25f && left <= 0.25f) SkillFx.Trail(at + new Vector3(2f, 11f, 1f), at + Vector3.up * 0.3f, 0.25f, color, 0.7f, 3f);
            if (left > 0f) return;
            Destroy(gameObject);
            SkillFx.Shockwave(at, color, 0.4f, radius * 1.25f, 0.4f);
            SkillFx.Glow(at + Vector3.up * 0.8f, color, 0.8f, radius * 1.4f, 0.25f);
            var p = PlayerController.Instance;
            if (p == null || p.IsDead || owner == null || owner.IsDead) return;
            Vector3 d = p.transform.position - at; d.y = 0f;
            if (d.magnitude < 9f) GameAudio.SfxAt("slam", at);
            if (d.magnitude <= radius) Combat.MonsterActionHitPlayer(owner, p, mult);
            else p.NearMiss(at, radius);
        }
    }

    /// <summary>
    /// 第 9 關魔王「墮天使噗嚕」：往四面八方射出黑羽毛、飛到天上再砸下來、降下黑色的雨。
    /// 每隔一陣子張開「闇之護盾」（受傷只剩四分之一），同時場上會掉下三根光之羽毛：全部撿起來，護盾就會破，牠會摔下來（傷害 1.5 倍）。
    /// 血量剩一半以後：黑羽毛連射兩輪，光之羽毛會慢慢飄走。
    /// </summary>
    public class BossFallenAngel : StageBoss
    {
        static readonly Color Dark = new Color(0.55f, 0.30f, 0.95f), Gold = new Color(1f, 0.86f, 0.40f);
        const float SlamR = 3.8f, RainR = 2.1f, FeatherLen = 18f, PickR = 1.7f, ShieldGap = 16f;

        enum Act { Rest, Ring, Rise, Slam, Rain, Fallen }

        class Feather { public Transform t; public Vector3 home; public float phase; }

        static BossFallenAngel now;

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, next, shieldIn = 5f, haloA;
        int count, waves, volleys;
        bool enraged;
        Vector3 at;
        Transform slamSpot;   // 砸下來的紅圈（跟著它移動）
        Transform halo, shell;   // shell：護盾開著時，繞著身體轉的黑色晶片
        ParticleSystem aura;
        readonly List<LineWarn> lines = new List<LineWarn>();
        readonly List<Feather> feathers = new List<Feather>();

        public bool Shield { get; private set; }
        public bool Fallen { get { return act == Act.Fallen; } }
        public int Feathers { get { return feathers.Count; } }
        public Vector3 FeatherAt(int i) { return feathers[i].t.position; }
        public override string Status { get { return Shield ? "闇之護盾　再撿 " + feathers.Count + " 根光之羽毛就會破" : Fallen ? "摔下來了！傷害 1.5 倍" : null; } }

        protected override bool CanFall { get { return act == Act.Rest && !Shield; } }
        protected override int Weary { get { return Fallen ? 2 : 0; } }
        protected override void Background(float dt) { TurnHalo(dt); }

        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            now = this;
            BuildHalo();
        }

        void OnDestroy() { Clear(); if (now == this) now = null; }

        public override int OnHurt(int dmg)
        {
            if (Fallen) return Mathf.RoundToInt(dmg * 1.5f);
            return Shield ? Mathf.Max(1, Mathf.RoundToInt(dmg * 0.25f)) : dmg;
        }

        /// <summary>給自動測試用：護盾開著的時候，先去撿最近的光之羽毛</summary>
        public static bool NeedFeather(Vector3 p, out Vector3 spot)
        {
            spot = p;
            if (now == null || !now.Shield) return false;
            float best = float.MaxValue;
            foreach (var f in now.feathers)
                if (f.t != null && Flat(f.t.position - p) < best) { best = Flat(f.t.position - p); spot = f.t.position; }
            spot.y = 0f;
            return best < float.MaxValue;
        }

        // ───────────────────────── 每幀 ─────────────────────────

        public override void Tick(float dt)
        {
            TurnHalo(dt);
            if (P == null || P.IsDead) { Clear(); return; }
            if (!enraged && Rage)
            {
                enraged = true;
                shieldIn = Mathf.Min(shieldIn, 2f);
                GameUI.Banner(m.data.name + "生氣了！", "黑羽毛會連射兩輪，光之羽毛會飄走", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (transform.position.y < 1f) PushPlayer(1.9f);
            if (Shield) UpdateFeathers(dt);
            else if (!Fallen) shieldIn -= dt;
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 6f) m.Walk(P.transform.position, dt);
                    if (restLeft > 0f) break;
                    if (!Shield && shieldIn <= 0f) { RaiseShield(); Rest(0.8f); break; }
                    Next();
                    break;

                case Act.Ring:
                    if (t < dur) break;
                    var v = new ShadowKnife.Volley();
                    foreach (var l in lines) if (l != null) ShadowKnife.Throw(m, l.transform.position, l.Dir, FeatherLen, v);
                    lines.Clear();
                    GameAudio.SfxAt("arrow", transform.position);
                    if (--volleys > 0) BeginRing(0.8f, 0.5f); else Rest(1.2f);
                    break;

                case Act.Rise:   // 飛上天，影子（紅圈）追著玩家
                {
                    float k = Mathf.Clamp01(t / 0.6f);
                    Vector3 p = Vector3.Lerp(transform.position, new Vector3(at.x, 0f, at.z), dt * 6f);
                    p.y = 14f * k * k;
                    transform.position = p;
                    if (t < dur * 0.65f)
                    {
                        at = Clamp(Vector3.MoveTowards(at, P.transform.position, 9f * dt)); at.y = 0f;
                        if (slamSpot != null) slamSpot.position = at;
                    }
                    if (t < dur - 0.22f) break;
                    act = Act.Slam; t = 0f;
                    break;
                }

                case Act.Slam:
                {
                    float k = Mathf.Clamp01(t / 0.22f);
                    transform.position = at + Vector3.up * (14f * (1f - k));
                    if (k < 1f) break;
                    transform.position = at;
                    HitArea(at, SlamR, 1.3f, Dark);
                    SkillFx.Burst(at + Vector3.up, new Color(0.25f, 0.15f, 0.35f), 30, 7f, 0.4f, 0.8f, 1.2f);
                    Rest(1.7f);
                    break;
                }

                case Act.Rain:
                    m.LookAt(P.transform.position);
                    if (t < next) break;
                    next += enraged ? 0.55f : 0.7f;
                    if (waves-- <= 0) { Rest(1.5f); break; }
                    SkyDrop.Drop(stage.transform, Clamp(P.transform.position), RainR, 1.05f, m, 0.85f, Dark);
                    for (int i = 0; i < (enraged ? 4 : 3); i++)
                        SkyDrop.Drop(stage.transform, Clamp(P.transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(4.5f, 9f)), RainR, 1.15f + i * 0.1f, m, 0.85f, Dark);
                    break;

                case Act.Fallen:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f)) SkillFx.Glow(transform.position + Vector3.up * (m.Height + 0.3f), Gold, 0.9f, 0.2f, 0.5f);
                    if (t >= dur) { shieldIn = ShieldGap; Rest(0.4f); }
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            int k = count % 3;
            if (k == 1) { volleys = enraged ? 2 : 1; BeginRing(1.1f, 0f); return; }
            if (k == 2)
            {
                act = Act.Rise; dur = enraged ? 1.5f : 1.75f;
                at = Clamp(transform.position); at.y = 0f;
                slamSpot = new GameObject("SlamSpot").transform;
                slamSpot.SetParent(stage.transform, false);
                slamSpot.position = at;
                Destroy(slamSpot.gameObject, dur + 0.3f);
                AttackWarn.Show(slamSpot, SlamR, dur);
                GameAudio.Sfx("wind", 0.8f);
                m.Gather(0.15f);
                return;
            }
            act = Act.Rain; next = 0.3f; waves = enraged ? 6 : 5;
            m.Channel(next + waves * (enraged ? 0.55f : 0.7f));
            SkillFx.CastCircle(transform, Dark, 1.2f);
        }

        void BeginRing(float time, float turn)
        {
            act = Act.Ring; t = 0f; dur = time;
            int n = enraged ? 12 : 10;
            float a0 = Mathf.Atan2(ToPlayer().x, ToPlayer().z) * Mathf.Rad2Deg + turn * 360f / n;
            lines.Clear();
            for (int i = 0; i < n; i++) lines.Add(LineWarn.Show(stage.transform, transform.position, Quaternion.Euler(0f, a0 + i * 360f / n, 0f) * Vector3.forward, FeatherLen, 0.4f, dur));
            m.PlayAttack(dur + 0.3f, dur);
        }

        void Rest(float time)
        {
            act = Act.Rest;
            restLeft = enraged ? time * 0.8f : time;
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
        }

        // ───────────────────────── 闇之護盾和光之羽毛 ─────────────────────────

        void RaiseShield()
        {
            Shield = true;
            aura = SkillFx.Sparkle(transform, Dark, m.Height * 0.62f, 60f, 0.5f);
            aura.transform.localPosition = Vector3.up * (m.Height * 0.5f);
            shell = PowerFx.Shield(transform, Dark, m.Height * 0.72f, Vector3.up * (m.Height * 0.48f));
            SkillFx.Shockwave(transform.position, Dark, 0.5f, 6f, 0.6f);
            GameAudio.Sfx("cast");
            GameUI.Banner("闇之護盾！", "撿起三根光之羽毛來打破它", Gold);
            float a0 = Random.Range(0f, 360f);
            Vector3 c = new Vector3(stage.info.bossX + 1f, 0f, 0f);
            for (int i = 0; i < 3; i++)   // 三個方向各一根，不會擠在一起
            {
                Vector3 p = Obstacles.PushOut(Clamp(c + Quaternion.Euler(0f, a0 + i * 120f, 0f) * Vector3.forward * Random.Range(7f, 10f)), 1f);
                p.y = 0f;
                feathers.Add(new Feather { t = BuildFeather(p), home = p, phase = i * 2.1f });
            }
        }

        void UpdateFeathers(float dt)
        {
            for (int i = feathers.Count - 1; i >= 0; i--)
            {
                var f = feathers[i];
                if (enraged)   // 慢慢繞著圈飄
                {
                    f.phase += dt * 0.9f;
                    Vector3 p = Clamp(f.home + new Vector3(Mathf.Cos(f.phase), 0f, Mathf.Sin(f.phase)) * 2.4f);
                    f.t.position = new Vector3(p.x, 0f, p.z);
                }
                f.t.GetChild(0).localPosition = Vector3.up * (1.3f + Mathf.Sin(Time.time * 2.2f + i) * 0.2f);
                f.t.GetChild(0).localRotation = Quaternion.Euler(0f, Time.time * 90f, 24f);
                if (Flat(P.transform.position - f.t.position) > PickR) continue;
                SkillFx.Burst(f.t.position + Vector3.up * 1.2f, Gold, 26, 5f, 0.35f, 0.7f);
                GameAudio.Sfx("pickup");
                Destroy(f.t.gameObject);
                feathers.RemoveAt(i);
            }
            if (feathers.Count == 0) BreakShield();
        }

        void BreakShield()
        {
            Clear();
            stage.Weak++;
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
            lines.Clear();
            if (slamSpot != null) Destroy(slamSpot.gameObject);
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            act = Act.Fallen; t = 0f; dur = 4.8f;
            GameUI.Banner("護盾破了！", "趁現在猛打，傷害 1.5 倍", Gold);
            GameAudio.Sfx("break");
            SkillFx.Shockwave(transform.position, Gold, 0.4f, 7f, 0.5f);
            SkillFx.Flash(transform.position + Vector3.up * 2f, Gold, 14f, 3f, 0.5f);
            SkillFx.Shake(0.35f, 0.35f);
        }

        void Clear()
        {
            Shield = false;
            foreach (var f in feathers) if (f.t != null) Destroy(f.t.gameObject);
            feathers.Clear();
            if (aura != null) Destroy(aura.gameObject);
            if (shell != null) Destroy(shell.gameObject);
        }

        Transform BuildFeather(Vector3 pos)
        {
            var root = new GameObject("LightFeather").transform;
            root.SetParent(stage.transform, false);
            root.position = pos;
            var f = new GameObject("Feather").transform;
            f.SetParent(root, false);
            f.localPosition = Vector3.up * 1.3f;
            DropLook.Feather(f, new Vector3(0f, -0.9f, 0f), new Vector3(0f, 0f, 8f), 2.3f, new Color(1f, 0.95f, 0.72f), new Color(1f, 0.76f, 0.30f));
            DropLook.Feather(f, new Vector3(0f, -0.9f, 0.02f), new Vector3(0f, 180f, -8f), 2.3f, new Color(1f, 0.95f, 0.72f), new Color(1f, 0.76f, 0.30f));   // 背面也看得到
            GroundRing.Create(root, pos, PickR, Gold, 0.14f, 0.25f);
            SkillFx.Sparkle(root, Gold, 0.8f, 14f, 0.35f).transform.localPosition = Vector3.up * 1.2f;
            return root;
        }

        // ───────────────────────── 破掉的光環 ─────────────────────────

        void BuildHalo()   // 一圈少了一塊的光環，歪歪地飄在頭上
        {
            halo = new GameObject("BrokenHalo").transform;
            halo.SetParent(transform, false);
            float r = m.Height * 0.26f;
            var own = halo.gameObject.AddComponent<FxOwnMat>();
            own.mat = PowerFx.Mat(3, new Color(0.45f, 0.24f, 0.85f), new Color(0.90f, 0.78f, 1f));
            for (int i = 0; i < 15; i++)   // 一節一節的結晶
            {
                float a = i * 20f * Mathf.Deg2Rad;
                Vector3 along = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                PowerFx.Add(halo, PowerFx.GemMesh, own.mat, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r) - along * r * 0.2f, Quaternion.FromToRotation(Vector3.up, along), new Vector3(0.42f, r * 0.42f, 0.42f));
            }
            TurnHalo(0f);
        }

        void TurnHalo(float dt)
        {
            if (halo == null) return;
            haloA += dt * 25f;
            if (shell != null) shell.localRotation = Quaternion.Euler(0f, -haloA * 4f, 0f);
            halo.localPosition = Vector3.up * (m.Height + 0.35f + Mathf.Sin(Time.time * 1.6f) * 0.1f);
            halo.localRotation = Quaternion.Euler(14f, 0f, 9f) * Quaternion.Euler(0f, haloA, 0f);
        }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }
    }
}
