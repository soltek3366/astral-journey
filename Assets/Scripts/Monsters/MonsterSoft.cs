using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 怪物的柔順動作（第 16 批）：身體像軟糖一樣用彈簧帶動——起步往後仰、停下來往前晃一下、轉彎會傾斜、落地會壓扁再彈回來，
    /// 被打到會往後縮、出招前先縮起來蓄力再彈出去、倒下是趴著或仰躺在地上，待著沒事還會做小動作。
    /// 有動畫的怪物和人物照樣播動畫，這裡只加一點彈性；沒有動畫的（噗嚕、蟲、大眼蠅…）由 SoftRig 的骨頭做出整套動作。
    /// 只改看起來的樣子，位置、攻擊時間、判定都不變。
    /// </summary>
    [DefaultExecutionOrder(-40)]   // 動畫、貼地之後
    public class MonsterSoft : MonoBehaviour
    {
        enum Style { Jelly, Imp, Angel, Worm, Fly, Hopper, Beast, Human, Plain, Quad }   // Quad：四隻腳的新怪物（第 24 批）
        enum Act { None, Strike, Gather, Channel }

        class Spring
        {
            public float x, v;
            public void Step(float target, float hz, float damp, float dt)
            {
                float w = 2f * Mathf.PI * hz;
                int n = dt > 0.018f ? 3 : 1;
                for (int i = 0; i < n; i++) { v += (w * w * (target - x) - 2f * damp * w * v) * dt / n; x += v * dt / n; }
            }
        }

        Monster m;
        Style style;
        SoftRig rig;
        Vector3 size;               // 本來的縮放
        float height, halfW, halfD;
        readonly Spring squash = new Spring(), pitch = new Spring(), roll = new Spring(), bendX = new Spring(), bendZ = new Spring(), tipX = new Spring(), tipZ = new Spring();
        Vector3 last, vel, velWas;
        float yawWas, fallV, clock, phase, move;
        Act act;
        float actT, actHit, actLen, actAmt;
        int daze;
        float lie, lieWas, tired, vanish = -1f, vanishLen = 1f, charmIn, charmT = -1f, lookYaw;
        bool dying;

        /// <summary>躺下去多少（0 = 站著、1 = 完全躺平）</summary>
        public float Lying { get { return lie; } }
        /// <summary>身體有多粗（半徑，公尺）：噗嚕、天使圓滾滾的，比較粗</summary>
        public float Girth { get { return height * (style == Style.Jelly ? 0.56f : style == Style.Imp || style == Style.Angel ? 0.52f : 0.38f); } }
        /// <summary>現在真正移動多快（公尺／秒）</summary>
        public float Speed { get; private set; }

        public static MonsterSoft Attach(Monster m, Transform visual)
        {
            var s = visual.gameObject.AddComponent<MonsterSoft>();
            var d = m.data;
            s.m = m; s.rig = visual.GetComponent<SoftRig>();
            s.size = visual.localScale;
            s.height = Mathf.Max(0.5f, MonsterModels.HeightOf(d));
            s.halfW = s.height * 0.4f; s.halfD = s.height * 0.4f;
            string look = d.character != null ? "" : d.look ?? d.id;
            s.style = d.character != null ? Style.Human : look == "puru" || look == "pudding" || look == "shroom_puru" ? Style.Jelly : look == "flower_rabbit" || look == "rock_boar" ? Style.Quad : look == "orange_puru" ? Style.Imp : look == "angel_puru" ? Style.Angel : look == "green_worm" ? Style.Worm
                    : look == "big_fly" ? Style.Fly : look == "grasshopper" ? Style.Hopper : visual.GetComponent<MonsterAnim>() != null ? Style.Beast : Style.Plain;
            if (s.style == Style.Worm) s.halfW = s.height * 0.27f;
            if (s.style == Style.Hopper) s.halfW = s.height * 0.24f;
            if (s.style == Style.Fly) s.halfW = s.height * 0.32f;
            if (s.style == Style.Angel) s.halfD = s.height * 0.30f;
            s.last = m.transform.position; s.yawWas = m.transform.eulerAngles.y;
            s.clock = Random.Range(0f, 10f); s.phase = Random.value; s.charmIn = Random.Range(1.5f, 6f);
            return s;
        }

        // ───────────────────────── Monster 呼叫的 ─────────────────────────

        /// <summary>出招：先縮起來蓄力，第 hit 秒彈出去。animated = 模型自己有攻擊動畫，只加一點點</summary>
        public void Strike(float hit, bool animated) { Begin(Act.Strike, Mathf.Max(0.05f, hit), hit + 0.3f, animated ? 0.35f : 1f); }
        /// <summary>準備衝或跳：壓低身體 time 秒</summary>
        public void Gather(float time) { Begin(Act.Gather, time, time, style == Style.Human ? 0.4f : 1f); }
        /// <summary>持續放招：身體鼓起來、輕輕搖，翅膀張開</summary>
        public void Channel(float time, bool animated) { Begin(Act.Channel, time, time, animated ? 0.3f : 1f); }
        /// <summary>吐一口：身體縮一下再彈回來</summary>
        public void Recoil() { squash.v -= 2.4f; pitch.v -= 90f; tipX.v -= 200f; }
        /// <summary>0 = 正常、1 = 站不穩喘氣、2 = 躺在地上</summary>
        public void Daze(int how) { if (how == daze) return; daze = how; if (how > 0) act = Act.None; }
        public void Cancel() { act = Act.None; }
        public void Die() { dying = true; act = Act.None; squash.v -= 2f; }
        public void Vanish(float time) { vanish = 0f; vanishLen = Mathf.Max(0.05f, time); squash.v += 3f; }

        /// <summary>被打到：往 from 的反方向縮一下</summary>
        public void Hurt(Vector3 from, bool heavy)
        {
            float k = (heavy ? 1.5f : 1f) * (m.data.isBoss ? 0.45f : 1f) * (style == Style.Human ? 0.45f : 1f);
            Vector3 d = m.transform.InverseTransformDirection(m.transform.position - from); d.y = 0f;
            d = d.sqrMagnitude > 0.001f ? d.normalized : Vector3.back;
            squash.v = Mathf.Max(squash.v - 2.6f * k, -4f);
            pitch.v = Mathf.Clamp(pitch.v + d.z * 170f * k, -260f, 260f);
            roll.v = Mathf.Clamp(roll.v - d.x * 170f * k, -260f, 260f);
            bendX.v = Mathf.Clamp(bendX.v + d.z * 260f * k, -400f, 400f);
            bendZ.v = Mathf.Clamp(bendZ.v - d.x * 260f * k, -400f, 400f);
            charmT = -1f; charmIn = Random.Range(3f, 7f);
        }

        void Begin(Act a, float hit, float len, float amount) { act = a; actT = 0f; actHit = Mathf.Max(0.05f, hit); actLen = len; actAmt = amount; charmT = -1f; }

        // ───────────────────────── 每一格 ─────────────────────────

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || m == null) return;
            clock += dt;

            // 身體怎麼移動：速度、加速度、轉彎、掉落
            Vector3 w = m.transform.position, d = w - last;
            last = w;
            if (d.sqrMagnitude > 9f) d = Vector3.zero;   // 瞬間移動
            float vy = d.y / dt, yaw = m.transform.eulerAngles.y, turn = Mathf.Clamp(Mathf.DeltaAngle(yawWas, yaw) / dt, -400f, 400f);
            yawWas = yaw;
            Vector3 v = m.transform.InverseTransformDirection(new Vector3(d.x, 0f, d.z) / dt);
            vel = Vector3.Lerp(vel, v, 1f - Mathf.Exp(-14f * dt));
            Vector3 acc = Vector3.ClampMagnitude((vel - velWas) / dt, 25f);
            velWas = vel;
            float speed = Speed = new Vector2(vel.x, vel.z).magnitude, soft = style == Style.Human ? 0.35f : style == Style.Beast ? 0.7f : 1f;
            if (fallV < -3f && vy > fallV * 0.4f && w.y < 0.4f) { squash.v -= Mathf.Clamp(-fallV * 0.3f, 1.2f, 4.5f); tipX.v += 300f; }   // 落地：壓扁再彈起來
            fallV = vy;
            bool up = daze == 0 && !dying;
            move = Mathf.MoveTowards(move, up && speed > 0.25f ? 1f : 0f, dt * 4.5f);

            float tS = Mathf.Clamp(Mathf.Abs(vy) * 0.018f, 0f, 0.22f) * soft;                      // 往上衝、往下掉的時候拉長
            float tP = Mathf.Clamp(-acc.z * 0.7f, -11f, 11f) * soft, tR = Mathf.Clamp(-turn * 0.035f + acc.x * 0.6f, -12f, 12f) * soft;
            float y = 0f, z = 0f, S = 0f, P = 0f, Q = 0f;                                          // 直接加上去的：高度、前後、拉長、前傾、側傾
            Vector2 wing = Vector2.zero;                                                           // 翅膀：平均角度、拍的幅度

            Acting(dt, ref tS, ref tP, ref tR, ref z);
            Charm(dt, speed, ref tS, ref y, ref Q);
            Talk(dt, ref tS, ref tP, ref y, ref Q);

            // 躺下、爬起來：倒下去越來越快，碰到地再彈一下；爬起來慢慢來
            float want = daze == 2 || dying ? 1f : 0f;
            lieWas = lie;
            lie = Mathf.MoveTowards(lie, want, dt * (want > 0f ? 2.6f : 1.7f));
            if (lie >= 1f && lieWas < 1f) { squash.v -= 2.4f * soft; tipX.v += 250f; }
            float down = want > 0f ? lie * lie : lie * lie * (3f - 2f * lie);
            tired = Mathf.MoveTowards(tired, daze == 1 ? 1f : 0f, dt * 3f);
            if (tired > 0f)   // 喘氣
            {
                float b = Mathf.Sin(clock * 9f);
                S += (style == Style.Human ? 0.012f : 0.05f) * b * tired;
                if (style != Style.Human) { tP += 8f * tired; tS -= 0.10f * tired; }
            }

            if (rig != null) Bones(dt, speed, acc, down, ref y, ref z, ref S, ref P, ref Q);
            else if (style == Style.Beast) S += Mathf.Sin(clock * 2.6f) * 0.014f * (1f - move) * (1f - down);

            if (down > 0f && (style == Style.Jelly || style == Style.Imp)) { tS -= 0.40f * down; Q += Mathf.Sin(clock * 3.2f) * 4f * down; P -= 9f * down; }   // 果凍：攤成一團

            squash.Step(tS, 3.4f, 0.30f, dt);
            pitch.Step(tP, 3.2f, 0.42f, dt);
            roll.Step(tR, 3.2f, 0.42f, dt);

            // 其他沒有動畫的：真的翻倒在地上（身體最低的地方剛好碰到地）
            float lieP = 0f, lieR = 0f;
            if (style == Style.Angel) lieP = -82f;
            else if (style == Style.Fly) lieR = 168f;                          // 四腳朝天
            else if (style == Style.Worm || style == Style.Hopper || style == Style.Quad) lieR = 88f;
            lieP *= down; lieR *= down;
            if (lieP != 0f || lieR != 0f)
            {
                float a = Mathf.Max(Mathf.Abs(lieP), Mathf.Abs(lieR)) * Mathf.Deg2Rad, half = lieR != 0f ? halfW : halfD;
                y += half * Mathf.Sin(a) * 0.92f + height * 0.68f * Mathf.Max(0f, -Mathf.Cos(a));
                S += Mathf.Sin(clock * 5f) * 0.02f * down;
                Q += Mathf.Sin(clock * 4f) * 4f * down;
            }

            float s = Mathf.Clamp(1f + squash.x + S, 0.4f, 1.55f), wide = 1f / Mathf.Sqrt(s), all = 1f;
            if (vanish >= 0f) { vanish += dt; float k = Mathf.Clamp01(vanish / vanishLen); all = Mathf.Max(0.001f, 1f - k * k); y += Mathf.Sin(k * Mathf.PI) * 0.12f * height; }
            transform.localScale = Vector3.Scale(size, new Vector3(wide, s, wide)) * all;
            transform.localRotation = Quaternion.Euler(lieP, 0f, lieR) * Quaternion.Euler(pitch.x + P, talkYaw, roll.x + Q);
            transform.localPosition = new Vector3(0f, y, z);
        }

        /// <summary>出招的身體動作</summary>
        void Acting(float dt, ref float tS, ref float tP, ref float tR, ref float z)
        {
            if (act == Act.None) return;
            float was = actT, a = actAmt;
            actT += dt;
            if (act == Act.Channel)
            {
                float k = Mathf.Clamp01(actT / 0.3f) * Mathf.Clamp01((actLen - actT) / 0.2f);
                tS += (0.09f + Mathf.Sin(clock * 8f) * 0.045f) * a * k;
                tR += Mathf.Sin(clock * 4f) * 6f * a * k;
                tP -= 7f * a * k;
                if (actT >= actLen) { squash.v += 2.6f * a; act = Act.None; }
                return;
            }
            if (actT < actHit)   // 蓄力：越縮越低，最後一刻輕輕發抖
            {
                float k = Mathf.Clamp01(actT / (actHit * 0.7f)), e = k * (2f - k), end = Mathf.Clamp01((actT / actHit - 0.6f) / 0.4f);
                tS -= 0.27f * e * a; tP -= 12f * e * a;
                tR += Mathf.Sin(clock * 55f) * 3.5f * end * a;
                z -= 0.10f * height * e * a * (m.data.isBoss ? 0.6f : 1f);
                return;
            }
            if (was < actHit) { squash.v += 4.2f * a; pitch.v += 200f * a; tipX.v -= 300f * a; }   // 彈出去
            if (act == Act.Gather) { act = Act.None; return; }
            float u = Mathf.Clamp01((actT - actHit) / Mathf.Max(0.05f, actLen - actHit));
            tP += 16f * (1f - u) * a;
            z += height * (m.data.isBoss ? 0.14f : 0.34f) * Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI) * a;
            if (actT >= actLen) act = Act.None;
        }

        /// <summary>沒事做的時候的小動作：蹦兩下、左右看看、抖一抖</summary>
        void Charm(float dt, float speed, ref float tS, ref float y, ref float Q)
        {
            if (style == Style.Human || style == Style.Plain) return;
            bool calm = act == Act.None && daze == 0 && !dying && speed < 0.2f && !m.data.isBoss;
            if (!calm) { charmT = -1f; lookYaw = Mathf.MoveTowards(lookYaw, 0f, dt * 200f); return; }
            if (charmT < 0f)
            {
                lookYaw = Mathf.MoveTowards(lookYaw, 0f, dt * 120f);
                charmIn -= dt;
                if (charmIn <= 0f) { charmT = 0f; charmIn = Random.Range(3.5f, 8f); }
                return;
            }
            charmT += dt / 1.1f;
            float k = charmT;
            if (k >= 1f) { charmT = -1f; return; }
            if (style == Style.Jelly || style == Style.Imp || style == Style.Angel || style == Style.Hopper)   // 開心地蹦兩下
            {
                float h = Mathf.Repeat(k * 2f, 1f), air = Mathf.Clamp01((h - 0.3f) / 0.7f);
                y += 4f * air * (1f - air) * height * 0.13f;
                tS += h < 0.3f ? -0.16f : 0.10f * Mathf.Abs(1f - 2f * air);
            }
            else if (style == Style.Beast) Q += Mathf.Sin(k * 48f) * 5f * Mathf.Sin(k * Mathf.PI);   // 甩甩身體
            lookYaw = Mathf.Sin(k * Mathf.PI * 2f) * 32f * Mathf.Sin(k * Mathf.PI);
        }

        // ───────────────────────── 說話（第 19 批） ─────────────────────────

        float talkYaw, talkT;
        int talkLine = -1;
        /// <summary>正在說話時用第幾種動作，-1 = 沒在說話（測試用）</summary>
        public int TalkAct { get; private set; }

        /// <summary>不是人形的魔王說話：蹦跳、點頭、左右搖、歪頭、抬頭大叫，每一句不一樣</summary>
        void Talk(float dt, ref float tS, ref float tP, ref float y, ref float Q)
        {
            TalkAct = -1;
            bool mine = style != Style.Human && StageStory.Active && StageStory.Speaker == m.data.name;
            if (!mine) { talkYaw = Mathf.MoveTowards(talkYaw, 0f, dt * 90f); talkLine = -1; return; }
            if (talkLine != StageStory.Index) { talkLine = StageStory.Index; talkT = 0f; }
            talkT += dt;
            string s = StageStory.Full;
            int k = s.Contains("！！") ? 4 : s.Contains("？") ? 3 : talkLine % 3;
            float busy = Mathf.Clamp01(1.6f - Mathf.Max(0f, talkT - s.Length / 32f - 0.6f)), beat = talkT * 8.5f;   // 字出完以後慢慢停下來
            TalkAct = k;
            float yaw = 0f;
            if (k == 0) { float h = Mathf.Abs(Mathf.Sin(beat * 0.62f)); y += h * height * 0.10f * busy; tS += (h - 0.45f) * 0.20f * busy; }      // 開心地跳
            else if (k == 1) { tP += Mathf.Max(0f, Mathf.Sin(beat * 0.7f)) * 13f * busy; tS += Mathf.Sin(beat) * 0.05f * busy; }                  // 一直點頭
            else if (k == 2) { Q += Mathf.Sin(beat * 0.42f) * 9f * busy; yaw = Mathf.Sin(beat * 0.21f) * 16f; tS += Mathf.Sin(beat) * 0.05f * busy; }   // 左右搖
            else if (k == 3) { Q += 13f * busy; yaw = Mathf.Sin(talkT * 1.7f) * 20f; tS += Mathf.Sin(beat * 0.8f) * 0.04f * busy; }              // 歪著頭想
            else { tP -= 13f * busy; tS += (0.12f + Mathf.Sin(clock * 22f) * 0.05f) * busy; Q += Mathf.Sin(clock * 27f) * 2.2f * busy; }         // 抬頭大叫
            talkYaw = Mathf.MoveTowards(talkYaw, yaw * busy, dt * 90f);
        }

        // ───────────────────────── 沒有動畫的怪物：走路、待機、骨頭 ─────────────────────────

        void Bones(float dt, float speed, Vector3 acc, float down, ref float y, ref float z, ref float S, ref float P, ref float Q)
        {
            float still = (1f - move) * (1f - down), breath = Mathf.Sin(clock * 2.3f);
            // 身體上半段、頭頂的東西慢半拍跟上
            bendX.Step(Mathf.Clamp(-acc.z * 1.1f, -16f, 16f) - P * 0.4f, 2.3f, 0.20f, dt);
            bendZ.Step(Mathf.Clamp(acc.x * 1.1f, -16f, 16f) - Q * 0.4f, 2.3f, 0.20f, dt);
            tipX.Step(bendX.x * 1.4f + squash.v * 5f, 2.9f, 0.16f, dt);
            tipZ.Step(bendZ.x * 1.4f, 2.9f, 0.16f, dt);
            tipX.x = Mathf.Clamp(tipX.x, -55f, 55f); tipZ.x = Mathf.Clamp(tipZ.x, -55f, 55f);
            bendX.x = Mathf.Clamp(bendX.x, -32f, 32f); bendZ.x = Mathf.Clamp(bendZ.x, -32f, 32f);
            bool busy = act != Act.None;
            float limp = Mathf.Max(down, 0f);

            switch (style)
            {
                case Style.Jelly:
                case Style.Imp:
                {
                    float air = Hop(dt, speed, 0.95f, 0.36f, 0.24f, ref y, ref z, ref S, ref P);
                    S += breath * 0.022f * still;
                    Upper(0.55f);
                    if (style == Style.Imp)
                    {
                        float arm = 38f * air + (busy ? 34f : 0f) + breath * 5f * still - 14f * limp;
                        rig["handL"].rot = new Vector3(0f, 0f, -arm); rig["handR"].rot = new Vector3(0f, 0f, arm);
                        Vector3 toe = new Vector3(18f * air, 0f, 0f);
                        rig["footL"].rot = rig["footR"].rot = toe;
                    }
                    break;
                }
                case Style.Quad:
                {
                    bool hare = (m.data.look ?? m.data.id) == "flower_rabbit";
                    float fl, fr, bl, br;
                    if (hare)   // 兔子：兩隻前腳、兩隻後腳一起蹬
                    {
                        float air = Hop(dt, speed, 1.15f, 0.34f, 0.30f, ref y, ref z, ref S, ref P);
                        fl = fr = -52f * air; bl = br = 58f * air;
                    }
                    else        // 野豬：對角的兩隻腳一起走，身體跟著一沉一沉
                    {
                        phase += dt * Mathf.Clamp(speed / (0.67f * height), 0.8f, 3.4f) * move;
                        float a = phase * Mathf.PI * 2f, st = Mathf.Sin(a) * 0.3f + Mathf.Asin(Mathf.Sin(a)) / (Mathf.PI * 0.5f) * 0.7f, lift = Mathf.Cos(a) * 0.075f * move;
                        rig["legFL"].off = rig["legBR"].off = new Vector3(0f, Mathf.Max(0f, -lift), 0f); rig["legFR"].off = rig["legBL"].off = new Vector3(0f, Mathf.Max(0f, lift), 0f);      // 往前跨的腳抬起來，踩地的腳往後推（第 32 批）
                        fl = br = st * 34f * move; fr = bl = -st * 34f * move;
                        y += Mathf.Abs(Mathf.Cos(a)) * 0.05f * height * move; Q += st * 3f * move; P += Mathf.Sin(a * 2f) * 2.5f * move;
                    }
                    S += breath * 0.018f * still;
                    float kick = limp * Mathf.Sin(clock * 9f) * 16f;
                    rig["legFL"].rot = new Vector3(fl + kick, 0f, 0f); rig["legFR"].rot = new Vector3(fr - kick, 0f, 0f);
                    rig["legBL"].rot = new Vector3(bl - kick, 0f, 0f); rig["legBR"].rot = new Vector3(br + kick, 0f, 0f);
                    rig["head"].rot = new Vector3(bendX.x * 0.7f + breath * 2.5f * still + (busy ? 12f : 0f), lookYaw * 0.7f, bendZ.x * 0.6f);
                    rig["shell"].rot = new Vector3(-bendX.x * 0.25f, 0f, -bendZ.x * 0.3f + Mathf.Sin(phase * Mathf.PI * 2f) * 2f * move);
                    if (hare) Tip(0.8f);
                    break;
                }
                case Style.Angel:
                {
                    // 一蹦一蹦地走，左右輕輕搖（第 32 批：原本腳很短，走起來像貼著地滑）
                    float leap = Hop(dt, speed, 0.90f, 0.36f, 0.17f, ref y, ref z, ref S, ref P), st = Mathf.Sin(phase * Mathf.PI * 2f);
                    Q += st * 4f * move;
                    S += breath * 0.02f * still;
                    rig["footL"].off = new Vector3(0f, Mathf.Max(0f, st) * 0.05f * move, 0f); rig["footR"].off = new Vector3(0f, Mathf.Max(0f, -st) * 0.05f * move, 0f);
                    rig["footL"].rot = new Vector3(st * 26f * move, 0f, 0f); rig["footR"].rot = new Vector3(-st * 26f * move, 0f, 0f);
                    float arm = st * 10f * move, raise = (busy ? 40f : 0f) + 26f * leap - 20f * limp;
                    rig["handL"].rot = new Vector3(-arm, 0f, -raise); rig["handR"].rot = new Vector3(arm, 0f, raise);
                    float air = Mathf.Clamp01(m.transform.position.y * 0.6f), fast = busy || air > 0f ? 5.5f : 2f + move;
                    float flap = (Mathf.Sin(clock * fast * Mathf.PI * 2f) * (busy || air > 0f ? 30f : 13f) + (busy ? 16f : 4f)) * (1f - limp) - 34f * limp;
                    Wings(flap, 10f);
                    Upper(0.45f);
                    rig["tip"].off = new Vector3(0f, Mathf.Sin(clock * 2f) * 0.018f - squash.x * 0.12f, 0f);
                    break;
                }
                case Style.Worm:
                {
                    // 一節一節往前蠕動
                    phase += dt * Mathf.Clamp(speed / (0.62f * height), 0.9f, 2.6f) * move;
                    string[] seg = { "s0", "s1", "s2", "s3", "top" };
                    float prev = 0f, prevZ = 0f;
                    for (int i = 0; i < seg.Length; i++)
                    {
                        float a = (phase - i * 0.2f) * Mathf.PI * 2f, up = i < 4 ? 1f : 0.6f;
                        float hy = Mathf.Max(0f, Mathf.Sin(a)) * 0.10f * up * move + Mathf.Sin(clock * 2.3f - i * 0.8f) * 0.012f * still;
                        float hz = -Mathf.Cos(a) * 0.045f * move;
                        var b = rig[seg[i]];
                        b.off = new Vector3(0f, hy - prev, hz - prevZ);
                        b.rot = new Vector3(Mathf.Cos(a) * 2.5f * move + (i > 0 ? bendX.x * 0.18f : 0f), Mathf.Sin(clock * 6f - i) * 12f * limp, (i > 0 ? bendZ.x * 0.22f : 0f));
                        prev = hy; prevZ = hz;
                    }
                    var head = rig["top"];
                    head.rot += new Vector3(-squash.x * 40f + breath * 2.5f * still - 16f * limp, lookYaw + Mathf.Sin(clock * 0.9f) * 7f * still, 0f);
                    Tip(1f);
                    break;
                }
                case Style.Fly:
                {
                    y += (Mathf.Sin(clock * 2.6f) * 0.10f + Mathf.Sin(clock * 5.7f) * 0.025f) * height * (1f - limp);
                    P += 13f * move * (1f - limp);
                    Q += Mathf.Sin(clock * 1.9f) * 4f * (1f - limp);
                    float hz = busy ? 13f : 10f, amp = Mathf.Lerp(34f, 7f, limp);
                    Wings(Mathf.Sin(clock * hz * Mathf.PI * 2f) * amp + 6f - 78f * limp, 22f * Mathf.Cos(clock * hz * Mathf.PI * 2f) * (1f - limp));
                    rig["tail"].rot = new Vector3(bendX.x * 0.8f + Mathf.Sin(clock * 2.6f - 0.9f) * 6f + 10f * move, bendZ.x * 0.6f, 0f);
                    rig["legs"].rot = new Vector3(bendX.x + 20f * move + Mathf.Sin(clock * 5f) * 5f + Mathf.Sin(clock * 17f) * 16f * limp, 0f, bendZ.x);
                    rig["root"].rot = new Vector3(0f, lookYaw * 0.6f, 0f);
                    break;
                }
                case Style.Hopper:
                {
                    float air = Hop(dt, speed, 1.25f, 0.42f, 0.34f, ref y, ref z, ref S, ref P), crouch = Mathf.Clamp01(-squash.x * 3f);
                    float kick = 46f * air - 16f * crouch + Mathf.Sin(clock * 19f) * 14f * limp;
                    rig["legL"].rot = new Vector3(kick, 0f, 0f); rig["legR"].rot = new Vector3(Mathf.Lerp(kick, -kick, limp), 0f, 0f);
                    rig["tail"].rot = new Vector3(bendX.x * 0.6f + breath * 3f * still + 10f * air, 0f, bendZ.x * 0.6f);
                    rig["top"].rot = new Vector3(bendX.x * 0.5f - breath * 3f * still, lookYaw + Mathf.Sin(clock * 1.1f) * 6f * still, bendZ.x * 0.5f);
                    Tip(1.2f);
                    break;
                }
            }
            rig.Apply();
        }

        /// <summary>
        /// 一蹦一蹦地走：著地時壓扁、腳釘在地上不滑，跳起來時拉長。回傳現在有多「在空中」（0～1）
        /// stride = 一跳多遠（身高的幾倍）、ground = 著地佔多少時間、high = 跳多高
        /// </summary>
        float Hop(float dt, float speed, float stride, float ground, float high, ref float y, ref float z, ref float S, ref float P)
        {
            if (move <= 0f) { phase = 0f; return 0f; }
            float hz = Mathf.Clamp(speed / (stride * height), 1f, 2.7f);
            phase = Mathf.Repeat(phase + dt * hz, 1f);
            float slip = Mathf.Min(speed / hz * ground * 0.5f, height * 0.22f) * move;   // 著地時身體落後、空中再追上，看起來腳沒有滑
            if (phase < ground)
            {
                float u = phase / ground;
                S -= 0.20f * Mathf.Sin(u * Mathf.PI) * move;
                z += Mathf.Lerp(slip, -slip, u);
                P += Mathf.Lerp(8f, -7f, u) * move;
                return 0f;
            }
            float k = (phase - ground) / (1f - ground), arc = 4f * k * (1f - k);
            y += arc * high * height * move;
            S += 0.11f * Mathf.Abs(1f - 2f * k) * move;
            z += Mathf.Lerp(-slip, slip, k * k * (3f - 2f * k));
            P += Mathf.Lerp(-7f, 8f, k) * move;
            return arc * move;
        }

        /// <summary>身體中段、上段慢半拍彎過去，頭頂的葉子再慢一點</summary>
        void Upper(float amount)
        {
            rig["mid"].rot = new Vector3(bendX.x * amount, lookYaw * 0.35f, bendZ.x * amount);
            rig["top"].rot = new Vector3(bendX.x * amount, lookYaw * 0.35f, bendZ.x * amount);
            Tip(1f);
        }

        void Tip(float amount)
        {
            rig["tip"].rot = new Vector3(tipX.x * amount + Mathf.Sin(clock * 2.9f) * 5f, 0f, tipZ.x * amount + Mathf.Sin(clock * 2.1f) * 6f);
        }

        void Wings(float raise, float twist)
        {
            rig["wingL"].rot = new Vector3(twist, 0f, -raise);
            rig["wingR"].rot = new Vector3(twist, 0f, raise);
        }
    }
}
