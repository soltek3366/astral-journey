using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 8 關魔王「霜牙巨人」：重拳砸地、跳過來重壓、放出好幾排冰刺（打中會變慢）。
    /// 每隔一陣子會吹暴風雪：先在地上亮出冰柱後面的藍色安全區，躲進去就吹不到；吹完會喘氣（傷害 1.5 倍）。
    /// 血量剩一半以後：連跳兩次、冰刺變五排，暴風雪會換一邊再吹一次。
    /// </summary>
    public class BossFrostGiant : StageBoss
    {
        public const float PillarR = 1.5f;
        const float SmashR = 3.9f, LeapR = 4f, RowLen = 17f, RowW = 1.05f, InhaleTime = 3.3f, AgainTime = 2.7f, BlowTime = 2.2f, SafeW = 1.7f, SafeL = 6.5f;
        static readonly Color Ice = new Color(0.62f, 0.90f, 1f), Safe = new Color(0.25f, 0.95f, 1f);

        /// <summary>魔王場裡的四根冰柱（StageDecor 放模型和碰撞）</summary>
        public static readonly Vector3[] Pillars = { new Vector3(39.5f, 0f, 7f), new Vector3(39.5f, 0f, -7f), new Vector3(48.5f, 0f, 7f), new Vector3(48.5f, 0f, -7f) };

        enum Act { Rest, Smash, Row, Leap, Inhale, Blow, Tired }

        static BossFrostGiant now;

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, nextHit;
        int count, left, blows, hits;
        bool enraged, galeNext, toGale;
        Vector3 from, to;
        readonly List<LineWarn> lines = new List<LineWarn>();
        readonly List<GameObject> strips = new List<GameObject>();

        /// <summary>暴風雪正要吹、或正在吹</summary>
        public bool Gale { get { return act == Act.Inhale || act == Act.Blow; } }
        public bool Blowing { get { return act == Act.Blow; } }
        public bool Tired { get { return act == Act.Tired; } }
        public override string Status
        {
            get { return act == Act.Inhale ? "暴風雪　" + Mathf.CeilToInt(dur - t) + " 秒　躲到冰柱後面的藍色地方" : Blowing ? "暴風雪！不要離開冰柱後面" : Tired ? "喘氣中！傷害 1.5 倍" : null; }
        }

        protected override bool CanFall { get { return act == Act.Rest || act == Act.Tired; } }
        protected override int Weary { get { return Tired ? 1 : 0; } }
        protected override void OnFall() { Rest(0.6f); }

        public override void Setup(Monster monster, StageManager manager) { base.Setup(monster, manager); now = this; }
        void OnDestroy() { ClearStrips(); if (now == this) now = null; }

        public override int OnHurt(int dmg) { return Tired ? Mathf.RoundToInt(dmg * 1.5f) : dmg; }

        // ───────────────────────── 冰柱後面的安全區 ─────────────────────────

        /// <summary>第 i 根冰柱後面躲風的位置</summary>
        public Vector3 Shelter(int i)
        {
            Vector3 d = Pillars[i] - transform.position; d.y = 0f;
            return Pillars[i] + d.normalized * (PillarR + 1.6f);
        }

        /// <summary>這個位置有沒有被冰柱擋住風</summary>
        public bool Sheltered(Vector3 p)
        {
            foreach (var c in Pillars)
            {
                Vector3 d = c - transform.position; d.y = 0f; d.Normalize();
                Vector3 q = p - c; q.y = 0f;
                float along = Vector3.Dot(q, d), side = Mathf.Abs(Vector3.Dot(q, Vector3.Cross(Vector3.up, d)));
                if (along > 0f && along < SafeL && side < SafeW) return true;
            }
            return false;
        }

        /// <summary>給自動測試用：要不要先躲起來、躲去哪裡</summary>
        public static bool NeedSafe(Vector3 p, out Vector3 zone)
        {
            zone = p;
            if (now == null || !now.Gale) return false;
            float best = float.MaxValue;
            for (int i = 0; i < Pillars.Length; i++)
            {
                float d = Flat(now.Shelter(i) - p);
                if (d < best) { best = d; zone = now.Shelter(i); }
            }
            return true;
        }

        void ShowStrips()
        {
            ClearStrips();
            foreach (var c in Pillars)
            {
                Vector3 d = c - transform.position; d.y = 0f; d.Normalize();
                var go = new GameObject("SafeStrip");
                go.transform.SetParent(stage.transform, false);
                go.transform.position = c + d * (PillarR * 0.6f) + Vector3.up * 0.05f;
                go.transform.rotation = Quaternion.LookRotation(d);
                float len = SafeL - PillarR * 0.6f;
                var z = FxZone.Line(go.transform, go.transform.position, d, len, SafeW, Safe, PowerFx.Ice);
                z.K = 1f;
                strips.Add(go);
            }
        }

        void ClearStrips() { foreach (var s in strips) if (s != null) Destroy(s); strips.Clear(); }

        // ───────────────────────── 每幀 ─────────────────────────

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) { ClearStrips(); return; }
            if (!enraged && Rage)
            {
                enraged = true;
                if (!Gale) galeNext = true;
                GameUI.Banner(m.data.name + "生氣了！", "暴風雪會換一邊再吹一次", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
            }
            t += dt;
            if (transform.position.y < 1f) PushPlayer(2f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 4.5f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Smash:
                    m.LookAt(to);
                    if (t < dur) break;
                    HitArea(to, SmashR, 1.15f, Ice);
                    Ring(to, SmashR * 0.6f, 6);
                    if (--left > 0) BeginSmash(0.75f); else Rest(1.3f);
                    break;

                case Act.Row:
                    if (t < dur * 0.55f) Aim();   // 後面不再轉向，往兩排中間站就躲得掉
                    m.LookAt(P.transform.position);
                    if (t < dur) break;
                    bool hit = false;
                    foreach (var l in lines)
                    {
                        if (l == null) continue;
                        StartCoroutine(Spikes(l.transform.position, l.Dir));
                        hit |= l.Contains(P.transform.position, 0.2f);
                    }
                    lines.Clear();
                    SkillFx.Shake(0.3f, 0.3f);
                    GameAudio.SfxAt("ice", transform.position);
                    if (hit)
                    {
                        if (!P.Invulnerable) P.SlowDown(2f);
                        Combat.MonsterActionHitPlayer(m, P, 1.05f);
                    }
                    Rest(1.4f);
                    break;

                case Act.Leap:
                {
                    float k = Mathf.Clamp01(t / dur);
                    float j = Mathf.Clamp01((k - 0.18f) / 0.82f);   // 一開始先蹲低，落地的時間不變
                    transform.position = Vector3.Lerp(from, to, j) + Vector3.up * (Mathf.Sin(j * Mathf.PI) * 5.5f);
                    m.LookAt(to);
                    if (k < 1f) break;
                    transform.position = to;
                    if (toGale) { BeginInhale(blows == 0 ? InhaleTime : AgainTime); break; }
                    HitArea(to, LeapR, 1.25f, Ice);
                    Ring(to, LeapR * 0.7f, 8);
                    if (--left > 0) BeginLeap(P.transform.position, 0.95f, false); else Rest(1.7f);
                    break;
                }

                case Act.Inhale:   // 吸氣：雪花往嘴巴聚過去
                    if (Random.value < dt * 14f)
                    {
                        Vector3 far = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(4f, 8f) + Vector3.up * Random.Range(0.5f, 3f);
                        SkillFx.Trail(far, transform.position + Vector3.up * (m.Height * 0.8f), 0.45f, Ice, 0.3f, 4f);
                    }
                    if (t < dur) break;
                    act = Act.Blow; t = 0f; dur = BlowTime; nextHit = 0f; hits = 0;
                    m.PlayAttack(BlowTime, 0.3f);
                    GameAudio.Sfx("wind");
                    GameAudio.Sfx("roar", 0.6f);
                    SkillFx.Shake(0.25f, BlowTime);
                    break;

                case Act.Blow:
                    Blizzard(dt);
                    if (t >= nextHit)
                    {
                        nextHit += 0.45f;
                        if (!Sheltered(P.transform.position))
                        {
                            hits++;
                            if (!P.Invulnerable) P.SlowDown(1.2f);
                            Combat.MonsterActionHitPlayer(m, P, 0.42f);
                        }
                    }
                    if (t < dur) break;
                    ClearStrips();
                    if (hits == 0) stage.Weak++;   // 額外目標：整場暴風雪都沒被吹到
                    if (enraged && ++blows < 2) { BeginLeap(GaleSpot(), 0.8f, true); break; }
                    act = Act.Tired; t = 0f; dur = 3.6f;
                    GameUI.Banner(m.data.name + "喘不過氣了！", "趁現在打，傷害 1.5 倍", new Color(1f, 0.85f, 0.3f));
                    break;

                case Act.Tired:
                    if (Mathf.Floor(t * 2.5f) != Mathf.Floor((t - dt) * 2.5f)) SkillFx.Glow(transform.position + transform.forward * 1.2f + Vector3.up * (m.Height * 0.75f), new Color(0.9f, 0.95f, 1f), 0.5f, 1.8f, 0.6f);   // 喘氣的白霧
                    if (t >= dur) Rest(0.5f);
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            if (count % 4 == 0) galeNext = true;
            if (galeNext) { galeNext = false; blows = 0; BeginLeap(GaleSpot(), 0.9f, true); return; }
            if (count % 4 == 2)
            {
                act = Act.Row; dur = enraged ? 1.05f : 1.2f;
                lines.Clear();
                for (int i = 0; i < (enraged ? 5 : 3); i++) lines.Add(LineWarn.Show(stage.transform, transform.position, ToPlayer(), RowLen, RowW, dur));
                Aim();
                m.PlayAttack(dur + 0.6f, dur);
                return;
            }
            if (Flat(P.transform.position - transform.position) < 5.5f) { left = enraged ? 2 : 1; BeginSmash(1f); return; }
            left = enraged ? 2 : 1;
            BeginLeap(P.transform.position, 1.1f, false);
        }

        void BeginSmash(float time)
        {
            act = Act.Smash; t = 0f; dur = time;
            to = Ground(Clamp(transform.position + ToPlayer() * Mathf.Min(3.4f, Flat(P.transform.position - transform.position))));
            WarnAt(to, SmashR, dur);
            m.PlayAttack(dur + 0.6f, dur);
        }

        void BeginLeap(Vector3 at, float time, bool gale)
        {
            act = Act.Leap; t = 0f; dur = time; toGale = gale;
            from = Ground(transform.position);
            to = Ground(Obstacles.PushOut(Clamp(at), 1.2f));
            if (!gale) WarnAt(to, LeapR, dur);
            m.PlayAttack(dur + 0.6f, dur, dur * 0.28f);
        }

        void BeginInhale(float time)
        {
            act = Act.Inhale; t = 0f; dur = time;
            transform.rotation = Quaternion.LookRotation(ToPlayer());
            ShowStrips();
            GameUI.Banner("暴風雪要來了！", "躲到冰柱後面的藍色地方", Safe);
            GameAudio.Sfx("warn");
            m.Channel(time);
        }

        /// <summary>吹暴風雪站的位置：第一次在場地中間，第二次換到離玩家比較遠的那一邊</summary>
        Vector3 GaleSpot()
        {
            float c = stage.info.bossX + 1f;
            if (blows == 0) return new Vector3(c, 0f, 0f);
            return new Vector3(P.transform.position.x > c ? 35.5f : 52.5f, 0f, 0f);
        }

        void Blizzard(float dt)   // 從巨人往四面八方吹，被冰柱擋住就停
        {
            for (int n = Mathf.FloorToInt(dt * 80f + Random.value); n > 0; n--)
            {
                Vector3 d = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                float len = 16f;
                foreach (var c in Pillars)
                {
                    Vector3 q = c - transform.position; q.y = 0f;
                    float along = Vector3.Dot(q, d);
                    if (along > 0f && (q - d * along).magnitude < PillarR) len = Mathf.Min(len, along);
                }
                Vector3 a = transform.position + Vector3.up * Random.Range(0.4f, 2.4f);
                SkillFxStreak(a + d * 1.5f, a + d * len);
            }
        }

        static void SkillFxStreak(Vector3 a, Vector3 b) { SkillFx.Trail(a, b, 0.35f, new Color(0.62f, 0.84f, 1f), 0.5f, 2f); }

        void Rest(float time)
        {
            act = Act.Rest;
            restLeft = enraged ? time * 0.8f : time;
            transform.position = Ground(transform.position);
        }

        static Vector3 Ground(Vector3 p) { p.y = 0f; return p; }

        void Aim()
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i] != null) lines[i].Point(transform.position, Quaternion.Euler(0f, (i - (lines.Count - 1) * 0.5f) * 24f, 0f) * ToPlayer(), RowLen);
        }

        /// <summary>打中地面時冒出一圈冰刺</summary>
        static void Ring(Vector3 at, float r, int n)
        {
            for (int i = 0; i < n; i++) SkillFxEx.IceSpike(at + Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward * r, 1.1f);
        }

        static IEnumerator Spikes(Vector3 at, Vector3 dir)
        {
            for (float d = 2f; d <= RowLen; d += 2f)
            {
                SkillFxEx.IceSpike(at + dir * d, 1f + d * 0.03f);
                yield return null;
            }
        }

        Vector3 ToPlayer()
        {
            Vector3 d = P.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
        }
    }
}
