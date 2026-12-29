using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 諾克斯的第二型態「噬星魔龍」（第 21 批）：從場地北邊的漩渦探出上半身，跟著玩家左右移動，用整個場地攻擊。
    /// 星爪：抬起爪子拍玩家站的地方，兩隻輪流。　星火吐息：頭往後縮，沿著長條噴出星火。　橫掃：爪子從場地外面一路掃到另一邊。　落星：吼叫，星星掉下來。
    /// 大招「星墜俯衝」（血量一半以下）：離開漩渦飛上天，沿著大長條衝過場地三次；衝完回到漩渦，累得趴在地上，傷害 1.5 倍。
    /// </summary>
    public class BossNoxDragon : StageBoss
    {
        const float ClawR = 3.3f, BreathLen = 26f, BreathW = 1.6f, SweepW = 2.0f, StarR = 2.3f, DiveW = 2.7f, DiveLen = 44f;
        const float HomeZ = 7.2f;

        enum Act { Rest, Claw, Breath, Sweep, Stars, Soar, Dive, Land, Tired }

        Act act = Act.Rest;
        float t, dur, restLeft = 1.4f, next;
        int count, waves, which, bigAt = 5;
        bool enraged, diveNext, diveSeen, hitOnce, flown;
        NoxDragonRig rig;
        readonly List<LineWarn> lines = new List<LineWarn>();
        LineWarn path;
        NoxDivePath rift;          // 這一次俯衝的特效（第 23 批）
        bool jumped;
        Vector3 from, to;

        public NoxDragonRig Rig { get { return rig; } }
        public bool Tired { get { return act == Act.Tired; } }
        /// <summary>正在放大招「星墜俯衝」</summary>
        public bool Diving { get { return act == Act.Soar || act == Act.Dive || act == Act.Land; } }
        /// <summary>發怒了（音樂會加快）</summary>
        public bool Enraged { get { return enraged; } }
        /// <summary>現在在做什麼（測試用）</summary>
        public string Doing { get { return act.ToString(); } }
        public override string Status { get { return Tired ? "牠累得趴下了！傷害 1.5 倍" : act == Act.Soar ? "飛上去了……看清楚紅色的長條" : act == Act.Dive ? "星墜俯衝！離開紅色的長條" : null; } }

        protected override bool CanFall { get { return act == Act.Rest; } }
        protected override void OnFall() { CleanUp(); Rest(0.8f); rig.Down = true; }
        protected override void Background(float dt) { rig.Down = true; }
        void OnDestroy() { CleanUp(); }

        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            rig = m.Dragon;
            NoxDiveFx.Warm(manager.transform, monster.transform.position);
        }

        Vector3 Heart { get { return new Vector3(stage.info.bossX, 0f, 0f); } }
        public override int OnHurt(int dmg) { return Tired ? Mathf.RoundToInt(dmg * 1.5f) : dmg; }

        public override void Tick(float dt)
        {
            if (rig == null) return;
            if (P == null || P.IsDead) { rig.Down = false; return; }
            if (!enraged && Rage)
            {
                enraged = true;
                rig.Glow = 0.55f;
                rig.Roar(0.9f);
                GameAudio.Sfx("roar");
                GameUI.Banner("魔龍發怒了！", "攻擊變快，還會飛上天衝下來", new Color(1f, 0.35f, 0.6f));
                SkillFx.Shockwave(transform.position, NoxDragonRig.Rose, 0.5f, 10f, 0.7f);
                SkillFx.Shake(0.4f, 0.6f);
            }
            if (!diveSeen && m.hp <= m.MaxHP * 0.5f) diveSeen = diveNext = true;
            t += dt;
            rig.Down = Tired;
            if (!Diving) { PushPlayer(1.9f); if (!Tired) Follow(dt); }

            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed * (enraged ? 1.25f : 1f);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Claw:   // 兩隻爪子輪流拍
                    if (t < next) break;
                    if (waves-- <= 0) { Rest(1.3f); break; }
                    float warn = enraged ? 0.95f : 1.1f;
                    next = t + warn + (enraged ? 0.05f : 0.25f);
                    Vector3 at = Clamp(P.transform.position);
                    which = waves == 0 && count % 2 == 0 ? 1 - which : at.x < rig.Face.x ? 0 : 1;
                    if (rig.Clawing) which = 1 - which;
                    WarnAt(at, ClawR, warn);
                    rig.Slam(which, at, warn, () => ClawHit(at));
                    break;

                case Act.Breath:
                    rig.Rear(Mathf.Clamp01(t / (dur * 0.7f)));
                    if (Random.value < dt * 26f) SkillFx.Glow(rig.Mouth + Random.insideUnitSphere * 0.8f, NoxDragonRig.Rose, 1.8f, 0.3f, 0.3f);
                    if (t < dur) break;
                    rig.Rear(0f);
                    rig.Roar(0.5f);
                    Breathe();
                    if (--waves > 0) BeginBreath(0.95f); else Rest(1.5f);
                    break;

                case Act.Sweep:   // 紅色長條滿了，爪子掃過去
                    if (path != null && path.Left > 0.02f) break;
                    if (path != null)
                    {
                        SkillFx.Trail(from + Vector3.up * 0.8f, to + Vector3.up * 0.8f, SweepTime, NoxDragonRig.Rose, 1.6f, 2.2f);
                        if (path.Contains(P.transform.position, 0.2f)) Combat.MonsterActionHitPlayer(m, P, 1.15f);
                        else P.NearMiss(new Vector3(P.transform.position.x, 0f, path.transform.position.z), SweepW);
                        path = null;
                        GameAudio.Sfx("slam");
                        SkillFx.Shake(0.35f, 0.35f);
                        next = t + 0.45f;
                    }
                    if (t < next) break;
                    if (--waves > 0) BeginSweep(); else Rest(1.2f);
                    break;

                case Act.Stars:
                    if (t < next) break;
                    next += enraged ? 0.36f : 0.46f;
                    if (waves-- <= 0) { Rest(1.6f); break; }
                    if (waves % 2 == 0) Drop(P.transform.position, 1.05f);
                    for (int i = 0; i < (enraged ? 3 : 2); i++) Drop(Heart + new Vector3(Random.Range(-11f, 11f), 0f, Random.Range(-13f, 5f)), 1.25f);
                    break;

                case Act.Soar:   // 先蹲低，再離開漩渦飛上天
                    {
                        float k = Mathf.Clamp01((t - 0.35f) / (dur - 0.35f));
                        if (!jumped && t >= 0.35f) { jumped = true; NoxDiveFx.TakeOff(from); NoxDiveComet.Wrap(rig, dur - 0.35f); }
                        rig.Fly = k > 0.15f;
                        rig.Yaw = 180f;
                        rig.Pitch = -75f * k;
                        rig.Face = from + new Vector3(0f, 0f, 5f * k);
                        rig.High = k <= 0f ? -1.6f * Mathf.Sin(t / 0.35f * Mathf.PI * 0.5f) : Mathf.Lerp(-1.6f, 34f, k * k);
                        if (k >= 1f) BeginDive();
                        break;
                    }

                case Act.Dive: TickDive(); break;

                case Act.Land:   // 從漩渦裡再探出來，累得趴下
                    {
                        rig.Yaw = 180f;
                        rig.Rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur * 1.4f));
                        if (!jumped && t >= 0.25f) { jumped = true; NoxDiveFx.Rise(rig.Root); }
                        if (t < dur) break;
                        act = Act.Tired; t = 0f; dur = 5.5f;
                        rig.Rise = 1f;
                        GameUI.Banner("魔龍累得趴下了！", "趁現在猛打，傷害 1.5 倍", new Color(1f, 0.85f, 0.3f));
                        GameAudio.Sfx("nox_land");
                        NoxDiveFx.Collapse(rig.Face);
                        break;
                    }

                case Act.Tired:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f)) SkillFx.Glow(rig.HeadAt + Vector3.up * 2.2f + Random.insideUnitSphere, new Color(1f, 0.9f, 0.3f), 1.2f, 0.2f, 0.5f);
                    if (t >= dur) Rest(0.8f);
                    break;
            }
            Place();
        }

        /// <summary>怪物的位置 = 臉在地面的位置，玩家打的就是臉</summary>
        void Place()
        {
            Vector3 f = Diving ? Clamp(rig.Face) : rig.Face;
            transform.position = new Vector3(f.x, 0f, f.z);
            transform.rotation = Quaternion.Euler(0f, rig.Yaw, 0f);
        }

        Vector3 Home() { return new Vector3(Mathf.Clamp(P.transform.position.x, Heart.x - 7.5f, Heart.x + 7.5f), 0f, HomeZ); }

        /// <summary>頭慢慢跟著玩家左右移動；玩家靠近時就停下來讓人打</summary>
        void Follow(float dt)
        {
            Vector3 d = P.transform.position - rig.Face;
            float v = Flat(d) < 5f ? 0.6f : m.data.moveSpeed;
            rig.Face = Vector3.MoveTowards(rig.Face, Home(), v * dt);
            rig.Fly = false; rig.High = 0f; rig.Pitch = 0f; rig.Rise = 1f;
            if (act == Act.Breath && t > dur * 0.6f) return;   // 要噴的時候不轉頭
            float yaw = Quaternion.LookRotation(new Vector3(d.x, 0f, Mathf.Min(d.z, -0.5f))).eulerAngles.y;
            rig.Yaw = Mathf.MoveTowardsAngle(rig.Yaw, 180f + Mathf.Clamp(Mathf.DeltaAngle(180f, yaw), -38f, 38f), 70f * dt);
        }

        void Next()
        {
            count++;
            t = 0f; next = 0f;
            if (diveNext || (diveSeen && count >= bigAt)) { diveNext = false; BeginSoar(); return; }
            switch (count % 4)
            {
                case 1: act = Act.Claw; waves = enraged ? 4 : 3; return;
                case 2: waves = enraged ? 3 : 2; act = Act.Breath; BeginBreath(1.25f); return;
                case 3: waves = enraged ? 3 : 2; act = Act.Sweep; BeginSweep(); return;
            }
            act = Act.Stars; waves = enraged ? 9 : 7; next = 0.7f;
            rig.Roar(1.1f);
            GameAudio.Sfx("roar", 1f, 0.7f);
            SkillFx.Shockwave(rig.Face, NoxDragonRig.Violet, 0.5f, 9f, 0.6f);
        }

        // ───────────────────────── 星爪 ─────────────────────────

        void ClawHit(Vector3 at)
        {
            if (m.IsDead) return;
            HitArea(at, ClawR, 1.1f, NoxDragonRig.Violet);
            PowerFx.Slam(at, ClawR, NoxDragonRig.Violet);
            PowerFx.Cluster(stage.transform, at + new Vector3(0f, 0f, 1.6f), 1.5f, 5, NoxDragonRig.Violet, count).gameObject.AddComponent<FxSink>();
        }

        // ───────────────────────── 星火吐息 ─────────────────────────

        void BeginBreath(float time)
        {
            t = 0f; dur = time;
            Vector3 d = P.transform.position - rig.Face; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = Vector3.back;
            // 平常：先兩道（站中間就好），再一道對著玩家。發怒：三道 → 兩道 → 三道
            foreach (float a in waves % 2 == 0 ? new[] { -14f, 14f } : enraged ? new[] { -27f, 0f, 27f } : new[] { 0f })
            {
                lines.Add(LineWarn.Show(stage.transform, rig.Face, Quaternion.Euler(0f, a, 0f) * d.normalized, BreathLen, BreathW, dur));
            }
            SkillFx.CastCircle(transform, NoxDragonRig.Rose, dur);
        }

        void Breathe()
        {
            bool hit = false;
            foreach (var l in lines)
            {
                if (l == null) continue;
                DragonFx.Breath(rig.Mouth, l.transform.position, l.Dir, BreathLen);
                hit |= l.Contains(P.transform.position, 0.15f);
                Destroy(l.gameObject);
            }
            lines.Clear();
            GameAudio.Sfx("fire");
            GameAudio.Sfx("thunder", 1f, 0.6f);
            SkillFx.Shake(0.35f, 0.4f);
            if (hit) Combat.MonsterActionHitPlayer(m, P, 1.2f);
        }

        // ───────────────────────── 橫掃 ─────────────────────────

        const float SweepTime = 0.40f;

        void BeginSweep()
        {
            float z = Mathf.Clamp(P.transform.position.z, -14f, 5f), s = waves % 2 == 0 ? 1f : -1f;
            from = new Vector3(Heart.x + s * 16f, 0f, z); to = new Vector3(Heart.x - s * 16f, 0f, z);
            float warn = enraged ? 0.95f : 1.15f;
            path = LineWarn.Show(stage.transform, from, new Vector3(-s, 0f, 0f), 32f, SweepW, warn);
            rig.Sweep(s > 0f ? 1 : 0, from, to, warn, SweepTime);
        }

        // ───────────────────────── 大招「星墜俯衝」 ─────────────────────────

        void BeginSoar()
        {
            bigAt = count + 7;
            act = Act.Soar; t = 0f; dur = 1.3f; waves = 3; jumped = false;
            from = rig.Face;
            GameUI.Banner("星墜俯衝！", "牠會沿著紅色的長條衝過來，衝完就會累", NoxDragonRig.Rose);
            NoxDiveFx.Gather(rig.Face);
            NoxChange.View(4f);   // 鏡頭多退一點，長條才看得完整
        }

        void BeginDive()
        {
            act = Act.Dive; t = 0f; dur = enraged ? 1.05f : 1.2f; hitOnce = false; flown = false;
            Vector3 p = Clamp(P.transform.position);
            float a = new[] { 0f, 62f, -62f }[waves % 3] + Random.Range(-10f, 10f);
            Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.back;
            from = p - d * DiveLen * 0.5f; to = p + d * DiveLen * 0.5f;
            path = LineWarn.Show(stage.transform, from, d, DiveLen, DiveW, dur);
            rift = NoxDivePath.Spawn(stage.transform, from, to, DiveW, dur, 3 - waves);
        }

        void TickDive()
        {
            const float Fly = 0.75f;
            if (t < dur) { rig.Face = from; rig.High = 40f; rig.Fly = true; rig.Yaw = Quaternion.LookRotation(to - from).eulerAngles.y; rig.Pitch = 0f; return; }
            float k = (t - dur) / Fly;
            if (!flown) { flown = true; path = null; rig.Rate = 1f; rig.PutAt(from, 9f, to - from); if (rift != null) rift.Go(rig, Fly); }
            rig.High = 2.2f + Mathf.Pow(Mathf.Abs(k * 2f - 1f), 3f) * 7f;   // 從天上切下來，再拉上去
            rig.Face = Vector3.LerpUnclamped(from, to, k);
            rig.Pitch = Mathf.Lerp(34f, -22f, k);
            Vector3 d = (to - from).normalized, q = P.transform.position;
            if (!hitOnce && Vector3.Dot(q - rig.Face, d) < 2f)   // 頭衝到玩家身邊的那一刻
            {
                hitOnce = true;
                Vector3 off = q - from; off.y = 0f; off -= d * Vector3.Dot(off, d);
                NoxDiveFx.Strike(q - off);
                if (off.magnitude < DiveW + 0.2f) Combat.MonsterActionHitPlayer(m, P, 1.6f);
                else P.NearMiss(q - off, DiveW);
            }
            if (k < 1.35f) return;
            if (--waves > 0) { BeginDive(); return; }
            act = Act.Land; t = 0f; dur = 1.4f; jumped = false;
            rig.Sink(Home());
            NoxDivePath.FlareAll();   // 三道裂縫一起噴出星光
            NoxChange.View(0f);
        }

        // ───────────────────────── 小工具 ─────────────────────────

        void Drop(Vector3 at, float time) { SkyDrop.Drop(stage.transform, Clamp(at), StarR, time, m, 0.9f, waves % 2 == 0 ? NoxDragonRig.Gold : BossNox.Star); }

        void Rest(float time) { act = Act.Rest; t = 0f; restLeft = enraged ? time * 0.8f : time; rig.Rear(0f); }

        void CleanUp()
        {
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
            lines.Clear();
            if (path != null) Destroy(path.gameObject);
            path = null;
        }

        void Update()   // 被打倒：場上的紅圈收掉
        {
            if (m != null && m.IsDead) CleanUp();
        }
    }

    /// <summary>地上長出來的結晶：停一下，再沉下去不見</summary>
    public class FxSink : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Clamp01(t * 9f);
            if (t > 0.9f) transform.position += Vector3.down * 2.6f * Time.deltaTime;
            if (t > 1.6f) Destroy(gameObject);
        }
    }

    public static class DragonFx
    {
        /// <summary>一道星火：從嘴巴噴到地面，再沿著長條一路炸過去</summary>
        public static void Breath(Vector3 mouth, Vector3 start, Vector3 dir, float length)
        {
            Vector3 a = start + dir * 2.5f + Vector3.up * 0.9f, b = start + dir * length + Vector3.up * 0.9f;
            FxStreak.Spawn(mouth, a, NoxDragonRig.Rose, 2.4f, 0.4f);
            FxStreak.Spawn(a, b, NoxDragonRig.Rose, 3.4f, 0.45f);
            FxStreak.Spawn(a, b, new Color(1f, 0.92f, 0.75f), 1.2f, 0.36f);
            PowerFx.Bolt(mouth, b, 0.26f, NoxDragonRig.Rose, 1.8f);
            for (float d = 3f; d < length; d += 3.2f)
            {
                PowerFx.Blast(start + dir * d + Vector3.up * 0.7f, Mathf.Repeat(d, 6.4f) < 3.2f ? NoxDragonRig.Rose : NoxDragonRig.Violet, 2.9f, 0.45f + d * 0.012f);
                SkillFx.Burst(start + dir * d + Vector3.up * 0.4f, NoxDragonRig.Gold, 6, 5f, 0.22f, 0.7f, 0.5f);
            }
            SkillFx.Flash(a, NoxDragonRig.Rose, 14f, 2.2f, 0.35f);
        }

        /// <summary>場地四周翻騰的紫紅色雲：慢慢繞著中心轉</summary>
        public static Transform Clouds(Transform parent, Vector3 center)
        {
            var root = new GameObject("DragonClouds").transform;
            root.SetParent(parent, false);
            root.position = center;
            root.gameObject.AddComponent<DragonClouds>();
            return root;
        }
    }

    /// <summary>魔龍出現以後，場地外面一圈紫紅色的雲（第 21 批）</summary>
    public class DragonClouds : MonoBehaviour
    {
        const int N = 58;
        readonly SpriteRenderer[] puff = new SpriteRenderer[N];
        public float Show = 1f;
        float now, t;

        void Start()
        {
            for (int i = 0; i < N; i++)
            {
                var c = puff[i] = new GameObject("Puff").AddComponent<SpriteRenderer>();
                c.sprite = AmbientFx.SoftDotSprite;
                c.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, i % 4 == 0);
                c.transform.SetParent(transform, false);
            }
            Update();
        }

        void Update()
        {
            t += Time.deltaTime;
            now = Mathf.MoveTowards(now, Show, Time.deltaTime * 0.8f);
            for (int i = 0; i < N; i++)
            {
                float a = i * 2.39996f + t * (0.05f + i % 5 * 0.012f), r = 1f + i % 7 * 0.085f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 19.5f * r, 0.5f + i % 3 * 0.6f + Mathf.Sin(t * 0.6f + i) * 0.3f, Mathf.Sin(a) * 19f * r + 1.5f);
                puff[i].transform.localPosition = p;
                puff[i].transform.rotation = Quaternion.Euler(40f, 0f, i * 23f + t * 6f);
                float s = 7f + i * 3.7f % 7f;
                puff[i].transform.localScale = new Vector3(s * 1.5f, s * 0.8f, 1f);
                Color c = i % 4 == 0 ? new Color(0.85f, 0.22f, 0.55f, 0.20f) : i % 3 == 0 ? new Color(0.42f, 0.10f, 0.36f, 0.62f) : new Color(0.24f, 0.08f, 0.32f, 0.66f);
                if (p.z > 6f) c = Color.Lerp(c, new Color(0.78f, 0.24f, 0.52f, c.a * 0.9f), 0.65f);   // 龍的背後亮一點，輪廓才清楚
                if (p.z < -8f) c.a *= 0.35f;   // 鏡頭這一邊淡一點，才不會擋住玩家
                c.a *= now;
                puff[i].color = c;
            }
            if (Show <= 0f && now <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 變身的演出（第 21 批），大約 12 秒：諾克斯跪下 → 把天上的星核吸進身體 → 黑色的星把他吞進去，心跳三下 → 砸出一個漩渦 →
    /// 黑影從漩渦裡升起來、兩隻爪子拍下來 → 張開翅膀吼叫，現出真面目 → 開始第二場。按住空白鍵半秒以上可以快轉。
    /// </summary>
    public static class NoxChange
    {
        /// <summary>演到第幾段（測試用）：0 沒在演、1 跪下、2 吸星核、3 被吞掉、4 黑影升起來、5 張開翅膀吼叫</summary>
        public static int Step { get; private set; }
        /// <summary>魔龍吼出那一聲了沒（第 22 批）：吼了第二首音樂才開始</summary>
        public static bool Roared { get; private set; }

        /// <summary>打魔龍時的鏡頭：退多遠、往北看多少、俯角少幾度</summary>
        const float BattleBack = 12.5f, BattleNorth = 8.5f, BattleLower = 9f;

        /// <summary>打魔龍時的鏡頭，more = 再多退幾公尺（第 23 批）</summary>
        public static void View(float more) { if (CameraController.Instance != null) CameraController.Instance.Wide(BattleBack + more, BattleNorth, BattleLower); }

        static float held;
        static int seen;
        static bool Fast   // 要按住一下才算，不然打鬥時剛好在翻滾就會跳過去
        {
            get
            {
                if (seen != Time.frameCount) { seen = Time.frameCount; held = GameInput.KeyHeld(GKey.Space) ? held + Time.deltaTime : 0f; }
                return held > 0.5f;
            }
        }

        static float Dt { get { return Time.deltaTime * (Fast ? 5f : 1f); } }

        public static IEnumerator Play(StageManager s, Monster nox)
        {
            var cc = CameraController.Instance;
            var p = PlayerController.Instance;
            Vector3 heart = new Vector3(s.info.bossX, 0f, 0f), at = nox.transform.position;
            Color violet = BossNox.Violet, rose = NoxDragonRig.Rose;
            Step = 1;
            Roared = false;
            nox.enabled = false;   // 演出時打不到
            var look = new GameObject("ChangeLook").transform;
            look.SetParent(s.transform, false);
            look.position = at;
            if (cc != null) { cc.target = look; cc.Wide(-7f, 0f, 14f); }
            HitStop.Freeze(0.22f);
            SkillFx.Shake(0.4f, 0.5f);
            GameAudio.Sfx("nox_crack");   // 第 22 批：變身有自己的一整套聲音
            SkillFx.Shockwave(at, violet, 0.4f, 7f, 0.6f);

            // 1 跪下
            nox.Daze(1);
            GameUI.Banner("諾克斯：「……還沒……我不會放手的。」", "", new Color(0.80f, 0.75f, 1f));
            for (float t = 0f; t < 1.7f; t += Dt) { nox.Pose(Dt, false); yield return null; }

            // 2 站起來飄到半空中，天上的星核碎片一塊一塊飛進身體
            Step = 2;
            nox.Daze(0);
            nox.Channel(6f);
            GameUI.Banner("諾克斯：「星核……把你的光，全部給我！」", "", rose);
            GameAudio.Sfx("nox_devour");   // 2.6 秒的上升音：越來越高、越來越擠，吸完那一刻切斷
            var aura = PowerFx.Shroud(s.transform, violet, 1.5f, 3.8f, 0.9f);
            SkillFx.CastCircle(nox.transform, violet, 2.4f);
            var core = StarCore.Now; var sky = StageSky.Now;
            float spark = 0f;
            for (float t = 0f; t < 2.6f; t += Dt)
            {
                float k = Mathf.Clamp01(t / 2.6f);
                nox.transform.position = at + Vector3.up * (Mathf.SmoothStep(0f, 1f, k * 1.4f) * 2.0f + Mathf.Sin(t * 30f) * 0.03f);
                aura.position = nox.transform.position + Vector3.down * 0.3f;
                look.position = Vector3.Lerp(at, at + new Vector3(0f, 1.5f, 1.5f), k);
                if (core != null) { core.Into = nox.transform.position + Vector3.up * 1.4f; core.Eaten = k; }
                if (sky != null) sky.Fury = k * 0.6f;
                if (cc != null) cc.Shake(0.05f + 0.12f * k, 0.2f);
                if (t >= spark)
                {
                    spark += 0.13f;
                    Vector3 far = at + Quaternion.Euler(0f, spark * 1370f, 0f) * new Vector3(0f, 0f, 9f) + Vector3.up * (3f + spark * 1.2f);
                    SkillFx.Trail(core != null && Random.value < 0.6f ? core.transform.position + Random.insideUnitSphere * 2f : far, nox.transform.position + Vector3.up * 1.4f, 0.35f, Random.value < 0.5f ? NoxDragonRig.Gold : BossNox.Star, 0.5f, 3f);
                }
                nox.Pose(Dt, false);
                yield return null;
            }

            if (core != null) core.Eaten = 1f;

            // 3 黑色的星把他整個吞進去，心跳三下
            Step = 3;
            Vector3 up = nox.transform.position + Vector3.up * 1.2f;
            var dark = NoxDarkStar.Spawn(s.transform, nox, up, 10);
            dark.Grow(5.2f, 1.35f, 2.2f);
            GameAudio.Sfx("nox_gulp");
            int beat = 0;
            for (float t = 0f; t < 2.0f; t += Dt)
            {
                nox.Pose(Dt, false);
                if (t > 0.5f && nox.Visual != null && nox.Visual.gameObject.activeSelf) { nox.Visual.gameObject.SetActive(false); if (aura != null) Object.Destroy(aura.gameObject); }
                if (t > 0.55f + beat * 0.48f && beat < 3)
                {
                    beat++;
                    dark.Grow(5.2f + beat * 0.9f, 1.35f - beat * 0.25f, 9f);
                    GameAudio.Sfx("nox_beat" + beat);   // 心跳一下比一下重
                    SkillFx.Shockwave(at, beat == 3 ? rose : violet, 0.6f, 7f + beat * 3f, 0.5f);
                    SkillFx.Flash(up, rose, 14f, 1.6f + beat * 0.6f, 0.3f);
                    SkillFx.Shake(0.18f + beat * 0.10f, 0.3f);
                }
                if (sky != null) sky.Fury = 0.6f + 0.4f * t / 2f;
                yield return null;
            }

            // 4 黑色的星飛到場地北邊砸出一個漩渦；黑影從裡面升起來，只看得到發亮的眼睛，兩隻爪子一左一右拍下來
            Step = 4;
            Vector3 home = heart + new Vector3(0f, 0f, 7.2f), hole = home + new Vector3(0f, 0f, 3f), was = look.position, view = heart + new Vector3(0f, 2.6f, 2f);
            GameAudio.Sfx("wind");
            for (float t = 0f; t < 0.55f; t += Dt)
            {
                float k = Mathf.Clamp01(t / 0.55f);
                dark.transform.position = Vector3.Lerp(up, hole, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 5f;
                look.position = Vector3.Lerp(was, view, k);
                yield return null;
            }
            dark.Vanish();
            NoxFx.EndBlast(hole, 30f);
            GameAudio.Sfx("nox_crash");
            GameAudio.Sfx("nox_rise", 0.8f);   // 深淵裡的低吼，跟黑影一起越靠越近
            if (sky != null) sky.Fury = 1f;
            DragonFx.Clouds(s.transform, heart);
            s.northEnd = 7f;
            Object.Destroy(nox.gameObject);
            var m = s.Spawn("nox_dragon", home);
            m.transform.position = home;
            m.enabled = false;
            m.boss = m.gameObject.AddComponent<BossNoxDragon>();
            m.boss.Setup(m, s);
            s.boss = m;
            var rig = m.Dragon;
            rig.Sink(home);
            rig.HideHands();
            rig.Veil = 1f; rig.Spread = 0f;
            if (cc != null) cc.Wide(0f, 5f, 21f);   // 鏡頭壓低，從下往上看
            const float Up = 1.7f;
            for (float t = 0f; t < Up; t += Dt)
            {
                float k = Mathf.Clamp01(t / Up);
                rig.Rate = Fast ? 5f : 1f;
                rig.Rise = Mathf.SmoothStep(0f, 1f, k);
                look.position = view;
                if (cc != null) cc.Shake(0.10f + 0.14f * k, 0.2f);
                if (Mathf.Floor(k * 3.99f) != Mathf.Floor((k - Dt / Up) * 3.99f)) SkillFx.Shockwave(hole, rose, 1f, 10f, 0.6f);
                if (Random.value < 0.6f)   // 星光從四周被吸進漩渦
                {
                    Vector3 far = Quaternion.Euler(0f, Random.value * 360f, 0f) * new Vector3(0f, 0f, 9f) + Vector3.up * Random.Range(1f, 8f);
                    SkillFx.Trail(hole + far, hole + Vector3.up * 0.4f, 0.4f, Random.value < 0.5f ? NoxDragonRig.Gold : violet, 0.45f, 3f);
                }
                yield return null;
            }
            rig.Rise = 1f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 c = home + new Vector3(i == 0 ? -6.6f : 6.6f, 0f, 0.2f);
                bool hit = false;
                rig.Slam(i, c, 0.46f, () => { hit = true; PowerFx.Slam(c, 4f, violet); SkillFx.Shockwave(c, rose, 0.5f, 7f, 0.5f); SkillFx.Shake(0.5f, 0.4f); GameAudio.Sfx("nox_claw"); });
                for (float t = 0f; t < 1.2f && !hit; t += Dt) yield return null;
            }

            // 5 吸一口氣，張開翅膀吼叫：黑影褪掉、現出顏色，報上名字
            Step = 5;
            rig.Rear(1f);
            GameAudio.Sfx("nox_inhale", 0.8f);
            for (float t = 0f; t < 0.45f; t += Dt) yield return null;
            rig.Rear(0f);
            rig.Roar(1.5f);
            Roared = true;   // 音樂跟著這一聲咆哮一起進來
            GameAudio.Sfx("nox_roar");
            GameUI.Banner("噬星魔龍　諾克斯", "他跟星核變成了一體。打牠的胸口，看清楚兩隻爪子", rose);
            Vector3 chest = hole + Vector3.up * 4f;
            for (int i = 0; i < 4; i++) SkillFx.Shockwave(hole, i % 2 == 0 ? rose : violet, 0.6f, 9f + i * 4f, 0.5f + i * 0.18f);
            FxFocusLines.Spawn(chest, new Color(1f, 0.80f, 0.95f), 1f, 0.9f);
            SkillFx.Flash(chest, rose, 26f, 2.4f, 0.5f);
            SkillFx.Burst(chest + Vector3.up, NoxDragonRig.Gold, 60, 14f, 0.38f, 1.3f, 0.2f);
            SkillFx.Burst(chest + Vector3.up, BossNox.Star, 50, 11f, 0.30f, 1.5f, 0f);
            SkillFx.Shake(0.55f, 1.2f);
            for (float t = 0f; t < 1.9f; t += Dt)
            {
                rig.Veil = 1f - Mathf.Clamp01(t / 0.30f);
                float k = Mathf.Clamp01(t / 0.38f) - 1f;
                rig.Spread = 1f + k * k * (2.6f * k + 1.6f);   // 一下子張開，稍微超過再收回來
                if (t > 1.1f && cc != null) cc.Wide(BattleBack, BattleNorth, BattleLower);
                yield return null;
            }
            rig.Veil = 0f; rig.Spread = 1f;
            rig.Rate = 1f;
            if (StageManager.Diff == 0 && p != null && !p.IsDead)   // 普通難度：水晶再幫一次忙
            {
                p.stats.hp = p.stats.MaxHP; p.stats.sp = p.stats.MaxSP;
                SkillFx.Heal(p.transform.position);
                GameAudio.Sfx("heal");
                GameUI.Banner("水晶發光了……「最後一次，一起上吧。」", "HP 和 SP 補滿了", new Color(0.65f, 0.90f, 1f));
            }
            if (cc != null && p != null) { cc.target = p.transform; cc.Wide(BattleBack, BattleNorth, BattleLower); }
            Object.Destroy(look.gameObject, 0.1f);
            m.enabled = true;
            Step = 0;
            s.phase = StageManager.Phase.Boss;
        }

        /// <summary>魔龍倒下以後：星核回到天上，天色、鏡頭、雲慢慢恢復</summary>
        public static IEnumerator Calm(StageManager s)
        {
            foreach (var c in s.GetComponentsInChildren<DragonClouds>()) c.Show = 0f;
            s.northEnd = 99f;
            var core = StarCore.Now; var sky = StageSky.Now;
            if (core != null) core.Into = new Vector3(s.info.bossX, 2f, 7f);
            for (float t = 0f; t < 1.7f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, t / 1.7f);
                if (core != null) core.Eaten = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.9f);   // 龍開始散掉，碎片才飛回去
                if (sky != null) sky.Fury = k;
                yield return null;
            }
            if (core != null) core.Eaten = 0f;
            if (sky != null) sky.Fury = 0f;
            if (CameraController.Instance != null) CameraController.Instance.Wide(0f, 0f, 0f);   // 看完牠散掉，鏡頭才拉回來
        }
    }
}
