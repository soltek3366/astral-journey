using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 諾克斯丟出來的流星：慢慢追著玩家。打中它就會飛回去；撞到諾克斯，他會站不穩（傷害 1.5 倍）。
    /// 血量剩一半以後，諾克斯會先把它打回來一次。被它撞到會爆炸。
    /// </summary>
    public class NoxComet : StageBoss
    {
        const float BoomR = 2.8f, Life = 14f;
        public BossNox nox;
        public int backs;            // 諾克斯還會打回來幾次
        public float speed = 5f;
        public bool Returning { get; private set; }
        float t, trail;
        bool gone;
        Transform star, halo;

        public override bool HasStunBar { get { return false; } }

        /// <summary>外型：一顆長了很多角的星星，外面一圈光（怪物本來的模型藏起來）</summary>
        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            if (m.Visual == null) return;
            foreach (var r in m.Visual.GetComponentsInChildren<Renderer>()) r.enabled = false;
            star = new GameObject("Star").transform;
            star.SetParent(transform, false);
            star.localPosition = Vector3.up * 1.4f;
            var own = star.gameObject.AddComponent<FxOwnMat>();
            own.mat = PowerFx.Mat(3, new Color(0.30f, 0.45f, 1f), new Color(0.92f, 0.97f, 1f));
            for (int i = 0; i < 14; i++)   // 六根長角＋八根短角
            {
                Vector3 d = i < 6 ? new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }[i] : new Vector3(i % 2 == 0 ? 1f : -1f, i % 4 < 2 ? 1f : -1f, i < 10 ? 1f : -1f);
                float w = i < 6 ? 1.5f : 1.2f;
                PowerFx.Add(star, PowerFx.GemMesh, own.mat, Vector3.zero, Quaternion.FromToRotation(Vector3.up, d), new Vector3(w, i < 6 ? 1.35f : 0.85f, w));
            }
            PowerFx.Tail(star, BossNox.Star, 1.5f, 0.5f, 0.7f);
            var h = new GameObject("Halo").AddComponent<SpriteRenderer>();
            h.sprite = AmbientFx.SoftDotSprite;
            h.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            h.color = new Color(0.45f, 0.65f, 1f, 0.8f);
            h.transform.SetParent(transform, false);
            h.transform.localPosition = Vector3.up * 1.4f;
            h.transform.localScale = Vector3.one * 5.5f;
            halo = h.transform;
        }

        /// <summary>被打到：不會受傷，改成飛回去</summary>
        public override int OnHurt(int dmg)
        {
            if (stage.phase != StageManager.Phase.Boss) return dmg;   // 魔王倒下以後，跟小怪一起清掉
            if (!Returning)
            {
                Returning = true;
                GameAudio.Sfx("perfect");
                SkillFx.Shockwave(transform.position, BossNox.Star, 0.4f, 4f, 0.4f);
                SkillFx.Shake(0.2f, 0.15f);
            }
            return 0;
        }

        public override void Tick(float dt)
        {
            if (gone || nox == null) return;
            t += dt;
            Vector3 goal = Returning ? nox.transform.position : P.transform.position;
            Vector3 d = goal - transform.position; d.y = 0f;
            float v = speed * (Returning ? 3f : 1f);
            transform.position += d.normalized * Mathf.Min(v * dt, d.magnitude);
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            if (star != null) star.Rotate(140f * dt, 260f * dt, 0f);
            if (halo != null && Camera.main != null) halo.rotation = Camera.main.transform.rotation;   // 光暈面向鏡頭
            if ((trail -= dt) <= 0f)
            {
                trail = 0.08f;
                SkillFx.Glow(transform.position + Vector3.up * 1.2f, BossNox.Star, 1.5f, 0.3f, 0.45f);
            }
            if (d.magnitude < 1.4f)
            {
                if (!Returning) { Boom(); return; }
                if (backs > 0)   // 諾克斯打回來：更快
                {
                    backs--;
                    Returning = false;
                    speed *= 1.35f;
                    nox.Swat();
                    SkillFx.Shockwave(transform.position, BossNox.Star, 0.4f, 4f, 0.4f);
                    return;
                }
                nox.Hit();
                Vanish();
                return;
            }
            if (t > Life) Boom();
        }

        void Boom()
        {
            HitArea(transform.position, BoomR, 1.3f, BossNox.Star);
            GameAudio.SfxAt("boom", transform.position);
            Vanish();
        }

        public void Vanish()
        {
            if (gone) return;
            gone = true;
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 最終關魔王「諾克斯」：落星、十字星光、貼身時放出新星再瞬間移動。
    /// 每隔一陣子丟出大流星：把它打回去，諾克斯就會站不穩（傷害 1.5 倍）。
    /// 血量剩一半以後：流星要打回去兩次，還會讓星星一圈一圈落下。第一次剩一半時，水晶會發光補滿玩家的 HP 和 SP（只有普通難度）。
    /// 第 19 批的兩個大招：
    /// 魔法「終焉」（血量 65% 以下）：黑色的星星在天上越長越大，場上三圈星光一圈一圈熄滅，要站在最後那一圈裡才擋得住；這時用流星打中他可以打斷。
    /// 血量打到 0 不會倒下，會把星核吞下去，變成「噬星魔龍」（BossNoxDragon.cs，第 21 批）。
    /// 特有最強技能「萬星歸墟」（血量 35% 以下）：場地中央的黑色星星把人往裡面吸，十顆星星一輪一輪射出星光，最後整個爆開，要跑出大紅圈。
    /// </summary>
    public class BossNox : StageBoss
    {
        public static readonly Color Star = new Color(0.55f, 0.75f, 1f), Violet = new Color(0.62f, 0.42f, 1f);
        const float StarR = 2.3f, BeamLen = 20f, BeamW = 0.85f, NovaR = 5f;

        const float EndTime = 6.2f, EndMult = 2.1f, LightRing = 6.5f;                                             // 終焉
        const float AbyssGrow = 1.8f, AbyssGap = 0.95f, AbyssWarn = 2.1f, AbyssR = 8f, AbyssMult = 2.3f, LanceLen = 20f, LanceW = 0.8f;   // 萬星歸墟
        const int AbyssWaves = 5, AbyssLines = 5;

        enum Act { Rest, Stars, Cross, Nova, Comet, Night, Stagger, End, Abyss }

        Act act = Act.Rest;
        float t, dur, restLeft = 0.8f, next, blinkCd = 3f;
        int count, waves, turns;
        bool enraged, nightNext, cometNext, endNext, endSeen, abyssNext, abyssSeen, falling, bursting;
        int bigAt = 6;               // 出到第幾招時再放一次大招
        bool bigTurn;                // 輪流：終焉、萬星歸墟
        NoxDarkStar dark;
        FxZone field;
        AttackWarn burst;
        readonly List<NoxLight> lights = new List<NoxLight>();
        NoxComet comet;
        readonly List<LineWarn> lines = new List<LineWarn>();

        public bool Staggered { get { return act == Act.Stagger; } }
        protected override int Weary { get { return Staggered ? 1 : 0; } }
        public bool Night { get { return act == Act.Night; } }
        /// <summary>正在放魔法「終焉」、正在放「萬星歸墟」</summary>
        public bool Ending { get { return act == Act.End; } }
        public bool Abyss { get { return act == Act.Abyss; } }
        /// <summary>「終焉」還亮著的星光，最後一個是撐到最後的那一圈（測試用）</summary>
        public List<NoxLight> Lights { get { return lights; } }
        public NoxComet CometNow { get { return comet; } }

        /// <summary>他穿黑衣服，站在黑夜裡：身上帶一點光才看得清楚動作</summary>
        public override void Setup(Monster monster, StageManager manager)
        {
            base.Setup(monster, manager);
            var g = new GameObject("NoxGlow").AddComponent<ForestGlow>();
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 3.2f, 1.8f);
            g.range = 7f; g.day = 1.6f; g.night = 1.9f; g.color = new Color(0.80f, 0.82f, 1f);
        }

        /// <summary>水晶幫過忙了沒有（測試用）</summary>
        public bool Helped { get; private set; }
        public override string Status
        {
            get { return Staggered ? "站不穩了！傷害 1.5 倍" : Ending ? "魔法「終焉」　" + Mathf.Max(0, Mathf.CeilToInt(EndTime - t)) + " 秒　站進最後一圈星光" : Abyss ? (bursting ? "萬星歸墟　快跑出大紅圈！" : "萬星歸墟　別被吸進去，站在星光之間") : comet != null ? (comet.Returning ? "流星飛回去了！" : "打中流星，把它打回去！") : Night ? "星落之夜！看清楚紅圈再走" : null; }
        }

        protected override bool CanFall { get { return act == Act.Rest || act == Act.Stagger; } }
        protected override void OnFall() { if (comet != null) comet.Vanish(); CleanUp(); Rest(0.6f); }
        void OnDestroy() { if (comet != null) comet.Vanish(); CleanUp(); }

        /// <summary>大招放到一半被打倒：馬上停掉，人落回地上</summary>
        void Update()
        {
            if (!m.IsDead || !Ending && !Abyss) return;
            CleanUp();
            act = Act.Rest;
        }

        public override int OnHurt(int dmg) { return Staggered ? Mathf.RoundToInt(dmg * 1.5f) : dmg; }

        /// <summary>第一型態被打倒：場上的招式全部收掉，開始變身（NoxChange，第 21 批）</summary>
        public override bool Revive()
        {
            if (stage.phase != StageManager.Phase.Boss) return true;
            if (comet != null) comet.Vanish();
            comet = null;
            CleanUp();
            act = Act.Rest;
            stage.Change(m);
            return true;
        }

        public override void Tick(float dt)
        {
            if (P == null || P.IsDead) return;
            if (!enraged && Rage)
            {
                enraged = nightNext = true;
                GameUI.Banner("「我不會放手的！」", "流星要打回去兩次，星星會一圈一圈落下", new Color(1f, 0.35f, 0.3f));
                SkillFx.Shockwave(transform.position, new Color(1f, 0.3f, 0.25f), 0.5f, 7f, 0.6f);
                if (StageManager.Diff == 0) Help();
            }
            if (!endSeen && m.hp <= m.MaxHP * 0.65f) endSeen = endNext = true;
            if (!abyssSeen && m.hp <= m.MaxHP * 0.35f) abyssSeen = abyssNext = true;
            t += dt;
            blinkCd -= dt;
            PushPlayer(1.1f);
            switch (act)
            {
                case Act.Rest:
                    restLeft -= dt * RestSpeed;
                    m.LookAt(P.transform.position);
                    if (Flat(P.transform.position - transform.position) > 8f) m.Walk(P.transform.position, dt);
                    if (restLeft <= 0f) Next();
                    break;

                case Act.Stars:   // 追著玩家腳下連續落星
                    m.LookAt(P.transform.position);
                    if (t < next) break;
                    next += enraged ? 0.42f : 0.5f;
                    if (waves-- <= 0) { Rest(1.2f); break; }
                    Drop(P.transform.position, StarR, 0.95f, 0.9f);
                    if (enraged && waves % 2 == 0) Drop(P.transform.position + P.transform.right * (Random.value < 0.5f ? 4f : -4f), StarR, 1.1f, 0.9f);
                    break;

                case Act.Cross:   // 十字星光；第二次轉 45 度
                    if (t < dur) break;
                    bool hit = false;
                    foreach (var l in lines)
                    {
                        if (l == null) continue;
                        Vector3 a = l.transform.position + Vector3.up * 1.1f;
                        SkillFx.Bolt(a, a + l.Dir * BeamLen, Star, 1.1f, 0.3f);
                        SkillFx.Trail(a, a + l.Dir * BeamLen, 0.2f, Violet, 0.6f, 2f);
                        hit |= l.Contains(P.transform.position, 0.15f);
                    }
                    lines.Clear();
                    GameAudio.SfxAt("thunder", transform.position, 0.8f);
                    SkillFx.Shake(0.2f, 0.2f);
                    if (hit) Combat.MonsterActionHitPlayer(m, P, 1.1f);
                    if (--turns > 0) BeginCross(0.85f); else Rest(1.2f);
                    break;

                case Act.Nova:
                    if (t < dur) break;
                    SkillFx.Flash(transform.position + Vector3.up, Violet, 12f, 2.5f, 0.4f);
                    HitArea(transform.position, NovaR, 1.2f, Violet);
                    Away();
                    Rest(0.7f);
                    break;

                case Act.Comet:
                    m.LookAt(P.transform.position);
                    if (t < dur) break;
                    Launch();
                    Rest(2.4f);
                    break;

                case Act.Night:   // 一圈一圈往外、再往內的落星：看紅圈在哪一圈，站到另一圈
                    m.LookAt(P.transform.position);
                    if (t < next) break;
                    next += 1.15f;
                    if (waves-- <= 0) { Rest(1.8f); break; }
                    float r = new[] { 4.5f, 9f, 13.5f, 9f, 4.5f, 9f }[(waves + 5) % 6];
                    int n = Mathf.RoundToInt(r * 1.35f);
                    float a0 = Random.Range(0f, 360f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = transform.position + Quaternion.Euler(0f, a0 + i * 360f / n, 0f) * Vector3.forward * r;
                        if (Flat(p - Clamp(p)) < 0.5f) SkyDrop.Drop(stage.transform, p, StarR, 1.2f, m, 0.9f, Star);
                    }
                    break;

                case Act.End: TickEnd(); break;
                case Act.Abyss: TickAbyss(dt); break;

                case Act.Stagger:
                    if (Mathf.Floor(t * 3f) != Mathf.Floor((t - dt) * 3f)) SkillFx.Glow(transform.position + Vector3.up * (m.Height + 0.3f), new Color(1f, 0.9f, 0.3f), 0.9f, 0.2f, 0.5f);
                    if (t >= dur) Rest(0.4f);
                    break;
            }
        }

        void Next()
        {
            count++;
            t = 0f;
            float d = Flat(P.transform.position - transform.position);
            if (nightNext) { nightNext = false; BeginNight(); return; }
            if (count % 4 == 3) cometNext = true;
            if (cometNext && comet == null)
            {
                cometNext = false;
                Away();
                act = Act.Comet; dur = 1f;
                SkillFx.CastCircle(transform, Star, dur);
                GameUI.Banner("大流星！", "打中它，把它打回去", Star);
                m.PlayAttack(dur + 0.5f, dur);
                return;
            }
            if (abyssNext) { abyssNext = false; BeginAbyss(); return; }
            if (endNext) { endNext = false; BeginEnd(); return; }
            if (enraged && endSeen && count >= bigAt)   // 之後每隔 8 招再放一次，兩個輪流
            {
                bigTurn = !bigTurn;
                if (bigTurn || !abyssSeen) BeginEnd(); else BeginAbyss();
                return;
            }
            if (enraged && count % 9 == 0) { BeginNight(); return; }
            if (d < 4.2f && blinkCd <= 0f)
            {
                blinkCd = 7f;
                act = Act.Nova; dur = 1.05f;
                AttackWarn.Show(transform, NovaR, dur);
                GameAudio.Sfx("warn", 1f, 0.25f);
                SkillFx.CastCircle(transform, Violet, dur);
                m.PlayAttack(dur + 0.5f, dur);
                return;
            }
            if (count % 2 == 0) { turns = enraged ? 3 : 2; BeginCross(1.1f); return; }
            act = Act.Stars; next = 0.2f; waves = enraged ? 5 : 4;
            SkillFx.CastCircle(transform, Star, 1.2f);
            m.Channel(next + waves * (enraged ? 0.42f : 0.5f));
        }

        void BeginCross(float time)
        {
            act = Act.Cross; t = 0f; dur = time;
            Vector3 d = P.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = transform.forward;
            lines.Clear();
            for (int i = 0; i < 4; i++) lines.Add(LineWarn.Show(stage.transform, transform.position, Quaternion.Euler(0f, i * 90f, 0f) * d.normalized, BeamLen, BeamW, dur));
            m.PlayAttack(dur + 0.4f, dur);
        }

        void BeginNight()
        {
            Blink(new Vector3(stage.info.bossX, 0f, 0f));
            act = Act.Night; t = 0f; next = 0.6f; waves = 6;
            GameUI.Banner("星落之夜！", "看清楚紅圈在哪一圈，站到沒有的地方", Star);
            SkillFx.CastCircle(transform, Violet, 2f);
            m.Channel(next + waves * 1.15f);
        }

        // ───────────────────────── 魔法「終焉」（第 19 批） ─────────────────────────

        void BeginEnd()
        {
            bigAt = count + 8;
            Vector3 c = new Vector3(stage.info.bossX, 0f, 0f);
            Blink(c);
            act = Act.End; t = 0f; falling = false;
            GameUI.Banner("魔法「終焉」！", "星光會一圈一圈熄滅，站進最後亮著的那一圈", Violet);
            GameAudio.Sfx("roar");
            m.Channel(EndTime);
            SkillFx.CastCircle(transform, Violet, 3f);
            dark = NoxDarkStar.Spawn(stage.transform, m, c + SkyAt, 6);
            dark.Grow(6f, 1.35f, 0.42f);
            field = FxZone.Circle(stage.transform, c, 23f, PowerFx.Danger, Violet, 0.55f);
            lights.Clear();
            float a = Random.Range(0f, 360f);
            for (int i = 0; i < 3; i++)   // 第 1 圈 2.6 秒熄、第 2 圈 4.1 秒熄、第 3 圈撐到最後
                lights.Add(NoxLight.Spawn(stage.transform, Clamp(c + Quaternion.Euler(0f, a + i * 120f, 0f) * Vector3.forward * LightRing), i == 0 ? 2.6f : i == 1 ? 4.1f : 99f));
        }

        static readonly Vector3 SkyAt = new Vector3(0f, 7f, 4.5f);   // 黑色星星掛在他後上方，鏡頭才看得到

        void TickEnd()
        {
            Hover(Mathf.Clamp01(t * 1.5f) * 1.5f);
            m.LookAt(P.transform.position);
            if (field != null) field.K = Mathf.Clamp01(t / EndTime);
            if (Mathf.Floor(t) != Mathf.Floor(t - Time.deltaTime)) { GameAudio.Sfx("warn", 0.8f, 0.2f); SkillFx.Shockwave(transform.position, Violet, 0.5f, 9f, 0.7f); }
            if (dark != null && t > EndTime - 0.45f)   // 黑色的星星掉下來
            {
                if (!falling) { falling = true; GameAudio.Sfx("fire"); }
                float k = Mathf.Clamp01((t - (EndTime - 0.45f)) / 0.45f);
                dark.transform.position = Heart + Vector3.Lerp(SkyAt, Vector3.up * 1.5f, k * k);
            }
            if (t < EndTime) return;
            NoxLight last = lights.Count > 0 ? lights[lights.Count - 1] : null;
            bool safe = last != null && last.Inside(P.transform.position);
            Vector3 at = new Vector3(stage.info.bossX, 0f, 0f);
            CleanUp();
            NoxFx.EndBlast(at, 30f);
            if (safe)
            {
                SkillFx.Shockwave(P.transform.position, Star, 0.4f, 4.5f, 0.6f);
                GameUI.Banner("星光擋住了終焉", "他用光力氣了，趁現在打他", Star);
            }
            else Combat.MonsterActionHitPlayer(m, P, EndMult);
            Rest(2.8f);
        }

        // ───────────────────────── 特有最強技能「萬星歸墟」（第 19 批） ─────────────────────────

        Vector3 Heart { get { return new Vector3(stage.info.bossX, 0f, 0f); } }

        void BeginAbyss()
        {
            bigAt = count + 8;
            Blink(Clamp(Heart + new Vector3(0f, 0f, 7.5f)));   // 站到黑色星星後面，舉起雙手
            transform.rotation = Quaternion.LookRotation(Vector3.back);
            act = Act.Abyss; t = 0f; next = AbyssGrow; waves = 0;
            lines.Clear();
            GameUI.Banner("最強技能「萬星歸墟」！", "別被吸進去，站在星光之間；最後快跑出大紅圈", new Color(1f, 0.55f, 0.95f));
            GameAudio.Sfx("roar");
            m.Channel(AbyssGrow + AbyssWaves * AbyssGap + AbyssWarn);
            dark = NoxDarkStar.Spawn(stage.transform, m, Heart + Vector3.up * 4.6f, 10);   // 浮高一點，才不會擋住玩家
            dark.Grow(3.4f, 2.6f, 1.6f);
            SkillFx.Shake(0.35f, 1.2f);
        }

        void TickAbyss(float dt)
        {
            Hover(Mathf.Clamp01(t * 1.5f) * 1.8f);
            // 往中間吸：跑得贏，站著不動就會被拉過去
            Vector3 d = Heart - P.transform.position; d.y = 0f;
            float pull = bursting ? 1.1f : t < AbyssGrow ? 1.2f : 1.9f;
            if (d.magnitude > 1.5f) P.transform.position = WorldBuilder.ClampToMap(P.transform.position + d.normalized * Mathf.Min(pull * dt, d.magnitude - 1.5f));

            if (t < next) return;
            if (bursting)   // 爆開
            {
                CleanUp();
                NoxFx.EndBlast(Heart, 22f);
                HitArea(Heart, AbyssR, AbyssMult, Violet);
                m.PlayAttack(0.6f, 0.05f);
                Rest(3.2f);
                return;
            }
            if (lines.Count > 0) Lances();                 // 上一輪射出去
            if (waves < AbyssWaves)
            {
                float a = waves * 36f + 12f * (waves / 2);   // 下一輪剛好在上一輪的中間
                for (int i = 0; i < AbyssLines; i++) lines.Add(LineWarn.Show(stage.transform, Heart, Quaternion.Euler(0f, a + i * 72f, 0f) * Vector3.back, LanceLen, LanceW, AbyssGap));
                waves++;
                next += AbyssGap;
            }
            else   // 星星全部收回去，準備爆開
            {
                bursting = true;
                burst = WarnAt(Heart, AbyssR, AbyssWarn);
                next = t + AbyssWarn;
                if (dark != null) dark.Grow(4.8f, 0.6f, 1.3f);
                GameUI.Banner("要爆開了！", "快跑出大紅圈", PowerFx.Danger);
            }
        }
        /// <summary>五道星光同時射出去</summary>
        void Lances()
        {
            bool hit = false;
            foreach (var l in lines)
            {
                if (l == null) continue;
                NoxFx.StarLance(Heart, l.Dir, LanceLen);
                hit |= l.Contains(P.transform.position, 0.15f);
                Destroy(l.gameObject);
            }
            lines.Clear();
            GameAudio.SfxAt("thunder", Heart, 0.7f);
            SkillFx.Shake(0.15f, 0.15f);
            if (hit) Combat.MonsterActionHitPlayer(m, P, 1.0f);
        }

        void Hover(float y)
        {
            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, y + Mathf.Sin(t * 2.4f) * 0.12f * Mathf.Clamp01(y), p.z);
        }

        /// <summary>把大招留在場上的東西收乾淨，回到地上</summary>
        void CleanUp()
        {
            if (dark != null) dark.Vanish();
            if (field != null) field.Fade(0.4f, false);
            foreach (var l in lights) if (l != null) l.Out();
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
            if (burst != null) Destroy(burst.gameObject);
            lights.Clear(); lines.Clear();
            dark = null; field = null; burst = null; bursting = false;
            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, 0f, p.z);
        }

        // ───────────────────────── 流星 ─────────────────────────

        void Launch()
        {
            var s = stage.Spawn("nox_comet", transform.position + transform.forward * 2f);
            comet = s.gameObject.AddComponent<NoxComet>();
            comet.nox = this;
            comet.backs = enraged ? 1 : 0;
            comet.speed = enraged ? 5.6f : 4.8f;
            s.boss = comet;
            comet.Setup(s, stage);
            GameAudio.Sfx("fire");
        }

        /// <summary>把流星打回去給玩家</summary>
        public void Swat()
        {
            m.PlayAttack(0.6f, 0.15f);
            GameAudio.Sfx("swing");
            GameUI.Banner("他打回來了！", "再打一次", Star);
        }

        /// <summary>被自己的流星打中</summary>
        public void Hit()
        {
            comet = null;
            stage.Weak++;
            CleanUp();   // 正在放大招的話也會被打斷
            SkillFx.Shockwave(transform.position, Star, 0.5f, 7f, 0.5f);
            SkillFx.Flash(transform.position + Vector3.up, Star, 12f, 3f, 0.4f);
            SkillFx.Shake(0.4f, 0.35f);
            HitStop.Freeze(0.1f);
            GameAudio.Sfx("break");
            if (Dizzy) return;
            act = Act.Stagger; t = 0f; dur = 5f;
            GameUI.Banner("諾克斯站不穩了！", "趁現在猛打，傷害 1.5 倍", new Color(1f, 0.85f, 0.3f));
        }

        // ───────────────────────── 水晶 ─────────────────────────

        void Help()
        {
            Helped = true;
            P.stats.hp = P.stats.MaxHP;
            P.stats.sp = P.stats.MaxSP;
            SkillFx.Heal(P.transform.position);
            SkillFx.Shockwave(P.transform.position, Star, 0.5f, 5f, 0.7f);
            GameAudio.Sfx("heal");
            StartCoroutine(Whisper());
        }

        System.Collections.IEnumerator Whisper()
        {
            yield return new WaitForSeconds(2.2f);
            GameUI.Banner("水晶發光了……「往前跑就對了。」", "HP 和 SP 補滿了", new Color(0.65f, 0.90f, 1f));
        }

        // ───────────────────────── 小工具 ─────────────────────────

        void Drop(Vector3 at, float r, float time, float mult) { SkyDrop.Drop(stage.transform, Clamp(at), r, time, m, mult, Star); }

        void Rest(float time) { act = Act.Rest; restLeft = enraged ? time * 0.8f : time; }

        /// <summary>瞬間移動到離玩家遠一點的地方</summary>
        void Away()
        {
            Vector3 best = transform.position;
            for (int i = 0; i < 8; i++)
            {
                Vector3 q = Clamp(P.transform.position + Quaternion.Euler(0f, i * 45f + count * 20f, 0f) * Vector3.forward * 8.5f);
                if (Flat(q - P.transform.position) > Flat(best - P.transform.position) + 0.5f) best = q;
            }
            Blink(best);
        }

        void Blink(Vector3 to)
        {
            Puff(transform.position);
            to = Clamp(to);
            transform.position = new Vector3(to.x, 0f, to.z);
            Vector3 d = P.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            Puff(transform.position);
        }

        static void Puff(Vector3 p)
        {
            SkillFx.Burst(p + Vector3.up * 1.4f, Violet, 24, 4f, 0.3f, 0.5f);
            SkillFx.Shockwave(p, Star, 0.3f, 2.6f, 0.4f);
        }
    }
}
