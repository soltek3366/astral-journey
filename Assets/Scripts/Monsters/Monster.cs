using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 怪物 AI：閒置 → 遊蕩；主動怪看到玩家會追；被打就反擊；離家太遠會回去。
    /// </summary>
    public class Monster : MonoBehaviour
    {
        public static readonly List<Monster> All = new List<Monster>();

        public MonsterData data;
        public int hp;
        public MonsterSpawner spawner;
        public Trainer brain;      // 電腦訓練家才有：走位和攻擊由它決定
        public StageBoss boss;     // 關卡魔王才有：出招由它決定
        Trainer foe, killer;       // 正在反擊的訓練家、最後一下是誰打的（null = 玩家）

        enum State { Idle, Wander, Chase, Return, Dead }

        State state = State.Idle;
        float timer, atkTimer, flashTimer, animT, attackAnim;
        Vector3 home, wanderDest;
        bool movedThisFrame;
        float baseY;
        float moveHold, moveBlend, phase;   // 停下判斷、走路↔待機過渡（0～1）、彈跳節奏
        bool meshyVisual;                   // 3D 模型（不是面向鏡頭的紙片）才能轉 Visual
        // 動作模式：出手預兆、擊退、硬直
        float windup, windupTotal, stagger;
        float kbT, kbLen, kbDist, kbHigh;   // 重擊：彈到第幾秒、總共幾秒、多遠、多高
        Vector3 kbDir;
        HitFlinch flinch;                   // 人形的才有
        AttackWarn warn;
        public bool WindingUp => windup > 0f;
        /// <summary>緩速、破甲、燃燒（第 33 批）；沒有中過是 null</summary>
        [System.NonSerialized] public MonsterStatus status;
        /// <summary>走路、出手的速度（緩速的時候小於 1）</summary>
        public float SlowK { get { return status != null ? status.SlowK : 1f; } }
        /// <summary>算傷害用的防禦（破甲的時候變少）</summary>
        public int Def { get { return status != null ? Mathf.RoundToInt(data.def * (1f - status.SunderK)) : data.def; } }

        // ───────── 破綻（第 22 批） ─────────
        MonsterBreak brk;
        /// <summary>一般怪物的破綻；關卡魔王、蛋、分身、訓練家沒有（魔王用自己的暈眩條）</summary>
        public MonsterBreak Weak { get { if (brk == null && brain == null && !IsDead && (boss == null || data.caster > 0)) brk = MonsterBreak.Attach(this); return brk; } }
        /// <summary>破綻條（還沒被打過是 null）</summary>
        public MonsterBreak Breaking { get { return brk; } }
        /// <summary>現在露出哪一種破綻（魔王也算）</summary>
        public BreakKind Broken { get { return IsDead ? BreakKind.None : brk != null && brk.On ? brk.Kind : boss != null ? boss.DizzyKind : BreakKind.None; } }
        /// <summary>破綻還剩幾秒</summary>
        public float BrokenLeft { get { return brk != null && brk.On ? brk.Left : boss != null ? boss.DizzyLeft : 0f; } }
        /// <summary>直接加破綻條（0～1）</summary>
        public void AddBreak(float v, BreakKind kind) { if (boss != null && boss.HasStunBar) boss.AddStun(v, kind); else if (Weak != null) Weak.Add(v, kind); }
        public float BaseY { get { return baseY; } }
        /// <summary>打斷正在準備的攻擊</summary>
        public void StopAttack() { if (windup > 0f) EndWindup(); atkTimer = Mathf.Max(atkTimer, data.attackDelay * 0.5f); stagger = 0f; if (soft != null) soft.Cancel(); }
        /// <summary>重傷流血：扣最大血量的 part，不會直接打死</summary>
        public void Bleed(float part)
        {
            if (IsDead || hp <= 1) return;
            int d = Mathf.Min(hp - 1, Mathf.Max(1, Mathf.RoundToInt(MaxHP * part)));
            hp -= d;
            FloatingText.Spawn(HeadPos, d.ToString(), BreakInfo.Col(BreakKind.Wound));
            SkillFx.Burst(transform.position + Vector3.up * Height * 0.5f, BreakInfo.Col(BreakKind.Wound), 5, 2.4f, 0.12f, 0.4f, 0.5f);
        }

        Transform visual;
        public Transform Visual { get { return visual; } }
        DirectionalSprite customDs; // 有外部素材時才有
        MonsterAnim anim3d;         // Meshy 綁骨架的 3D 怪物才有
        WolfRest rest;              // 狼倒下來的姿勢
        MonsterSoft soft;           // 柔順的動作（第 16 批）；紙片怪物沒有
        WalkFeet feet;              // 腳踩在地上（第 32 批）
        NoxDragonRig dragon;        // 噬星魔龍（第 21 批）：動作自己做
        public NoxDragonRig Dragon { get { return dragon; } }
        bool armed;                 // 手上拿著會揮的武器：攻擊用揮砍
        int daze;                   // 0 = 正常、1 = 站不穩、2 = 躺在地上
        float walkSpeed, runSpeed;  // 走路、跑步動作本來的速度（公尺／秒）
        RunPose runPose;            // 人形的敵人：跟主角一樣往前傾著跑（第 19 批）
        /// <summary>人形敵人的跑步姿勢（測試用）；不是人形就是 null</summary>
        public RunPose Running { get { return runPose; } }
        public MonsterSoft Soft { get { return soft; } }
        bool customAttackStarted;
        Renderer[] rends;
        Color[] baseColors;

        public bool IsDead { get { return state == State.Dead; } }
        public bool Chasing { get { return state == State.Chase; } }
        public int MaxHP { get { return data.hp; } }
        public float Height
        {
            get
            {
                if (dragon != null) return 3.4f;          // 魔龍：臉的高度，傷害數字才看得到
                float h = MonsterModels.HeightOf(data);   // 3D 模型的實際高度
                if (h <= 0f) h = data.scale * (data.model == MonsterModel.Wolf ? 1.45f : 1.3f);
                return h + (data.flying ? 0.3f : 0f);
            }
        }
        public Vector3 HeadPos { get { return transform.position + Vector3.up * (Height + 0.4f); } }

        void OnEnable() { if (brain == null || brain.slot.team == MatchManager.Orange) All.Add(this); }   // 隊友不放進來，玩家打不到
        void OnDisable() { All.Remove(this); }

        public void Init(MonsterData d, MonsterSpawner sp, Vector3 pos)
        {
            data = d;
            spawner = sp;
            hp = d.hp;
            home = new Vector3(pos.x, 0f, pos.z);
            baseY = d.flying ? 1.0f : 0f;
            transform.position = new Vector3(pos.x, baseY, pos.z);
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            visual = MonsterVisuals.Build(d, transform);
            customDs = visual.GetComponentInChildren<DirectionalSprite>();
            anim3d = visual.GetComponent<MonsterAnim>();
            dragon = visual.GetComponent<NoxDragonRig>();
            meshyVisual = dragon == null && customDs == null && visual.GetComponent<Billboard>() == null;
            if (meshyVisual) soft = MonsterSoft.Attach(this, visual);
            if (meshyVisual) feet = WalkFeet.Attach(this, visual, anim3d);
            if (anim3d != null && MonsterModels.NameOf(d) == "mon_wolf") rest = WolfRest.Attach(visual, transform, MonsterModels.HeightOf(d));      // 狼倒下來是趴著（第 31 批）
            flinch = visual.GetComponentInChildren<HitFlinch>();
            if (d.character != null && anim3d != null) runPose = RunPose.Attach(visual, d.scale);
            if (d.character != null && d.isBoss) TalkPose.Attach(visual, d.name);   // 說話時的動作（第 19 批）
            armed = !string.IsNullOrEmpty(d.weapon) && CharacterModels.Swings(d.weapon);
            walkSpeed = GroundTable.Stride(MonsterModels.NameOf(d), "walk") * MonsterModels.HeightOf(d);
            runSpeed = GroundTable.Stride(MonsterModels.NameOf(d), "run") * MonsterModels.HeightOf(d);
            rends = visual.GetComponentsInChildren<Renderer>();
            baseColors = new Color[rends.Length];
            for (int i = 0; i < rends.Length; i++) baseColors[i] = rends[i].material.color;

            if (d.echo) EchoAura.Attach(this);   // 星影：身上的光（第 19 批；放在記顏色之後，閃紅光時才不會染到）

            var col = gameObject.AddComponent<SphereCollider>();
            float mh = MonsterModels.HeightOf(d);   // 3D 模型放大了，點擊範圍跟著放大
            col.radius = Mathf.Max(0.65f * d.scale, mh * 0.45f);
            col.center = new Vector3(0f, Mathf.Max(0.5f * d.scale, mh * 0.5f), 0f);

            timer = Random.Range(1f, 4f);
            animT = Random.Range(0f, 10f);
            ComboMob.Attach(this);   // 蘑菇噗嚕、花叢兔、岩背野豬的特別動作（第 24 批）
        }

        /// <summary>身上有東西擋著：傷害先經過這裡（岩背野豬背上的石頭，第 24 批）</summary>
        public System.Func<int, int> Guard;

        void Update()
        {
            if (state == State.Dead) return;
            float dt = Time.deltaTime;
            atkTimer -= dt * SlowK;
            movedThisFrame = false;

            var p = Prey(dt);
            bool pAlive = p != null && !p.IsDead && !Rooms.Here(p.transform.position);   // 人進屋了就不追
            if (RunTo != null)                                                         // 演出：一路跑過去，到了就不見（第 31 批）
            {
                MoveTo(RunTo.Value, data.moveSpeed * 2.1f, dt); Animate(dt);
                if (FlatDist(transform.position, RunTo.Value) < 1.2f) Destroy(gameObject);
                return;
            }
            if ((boss == null && ChapterMap.On || StoryMode.On) && StageManager.Frozen) { Animate(dt); return; }   // 說話、演出的時候大家都停下來（第 24 批）

            if (kbT < kbLen) KnockHop(dt);                                             // 被重擊：彈起來往後飛
            if (brk != null && brk.Tick(dt)) { Animate(dt); return; }                  // 露出破綻：躺著、浮著、跪著（第 22 批）
            if (stagger > 0f) { stagger -= dt; Animate(dt); return; }                  // 硬直中不能動
            if (windup > 0f) { UpdateWindup(dt, p, pAlive); Animate(dt); return; }     // 出手前的預兆
            if (brain != null) { brain.Tick(dt); Animate(dt); return; }                // 電腦訓練家
            if (boss != null) { boss.Step(dt); Animate(dt); return; }                  // 關卡魔王（暈眩條滿了會倒下，那時不出招）

            switch (state)
            {
                case State.Idle:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        wanderDest = WorldBuilder.ClampToMap(home + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f)));
                        state = State.Wander;
                        timer = 6f;
                    }
                    TryAggro(p, pAlive);
                    break;

                case State.Wander:
                    timer -= dt;
                    if (MoveTo(wanderDest, data.moveSpeed * (runPose != null ? 1f : 0.6f), dt) || timer <= 0f)   // 人形的不慢慢走，跟主角一樣用跑的
                    {
                        state = State.Idle;
                        timer = Random.Range(2f, 5f);
                    }
                    TryAggro(p, pAlive);
                    break;

                case State.Chase:
                    if (foe != null) { ChaseTrainer(dt); break; }
                    if (!pAlive || FlatDist(transform.position, home) > 25f)
                    {
                        state = State.Return;
                        break;
                    }
                    float d = FlatDist(transform.position, p.transform.position);
                    if (d > data.attackRange)
                    {
                        MoveTo(p.transform.position, data.moveSpeed, dt);
                    }
                    else
                    {
                        Face(p.transform.position);
                        if (atkTimer <= 0f)
                        {
                            if (PlayerController.ActionMode) StartWindup();   // 動作模式：先亮紅圈，過一下才出手
                            else
                            {
                                atkTimer = data.attackDelay;
                                attackAnim = 0.25f;
                                PlayAttack(0.6f, 0.15f);
                                Combat.MonsterHitPlayer(this, p);
                            }
                        }
                    }
                    break;

                case State.Return:
                    if (MoveTo(home, data.moveSpeed * 1.5f, dt))
                    {
                        hp = MaxHP; // 回家補滿
                        state = State.Idle;
                        timer = 2f;
                    }
                    break;
            }

            Animate(dt);
        }

        /// <summary>演出用：跑去哪裡（第 31 批）</summary>
        [System.NonSerialized] public Vector3? RunTo;

        PlayerController prey; float preyLeft;
        /// <summary>追誰（第 31 批）：隊伍裡最近的、還站著的人，過幾秒才重新看一次；只有一個人的時候就是玩家</summary>
        PlayerController Prey(float dt)
        {
            var l = PlayerController.Members;
            if (l.Count < 2) return PlayerController.Instance;
            preyLeft -= dt;
            if (prey != null && !prey.IsDead && preyLeft > 0f && !Rooms.Here(prey.transform.position)) return prey;
            float best = 1e9f; prey = null; preyLeft = 2.5f;
            foreach (var q in l)
            {
                if (q == null || q.IsDead || Rooms.Here(q.transform.position)) continue;
                float d = FlatDist(transform.position, q.transform.position);
                if (d < best) { best = d; prey = q; }
            }
            return prey != null ? prey : PlayerController.Instance;
        }

        void TryAggro(PlayerController p, bool pAlive)
        {
            if (!data.aggressive || !pAlive) return;
            if (MatchManager.Active && MatchManager.Instance.PlayerHidden) return;   // 躲在高草叢裡
            if (FlatDist(transform.position, p.transform.position) < 7f) state = State.Chase;
        }

        public void Aggro()
        {
            if (brain == null && state != State.Dead && state != State.Chase) state = State.Chase;
        }

        // ── 給電腦訓練家用 ──

        /// <summary>往目的地走一步（會繞過障礙物）</summary>
        public void Walk(Vector3 dest, float dt) { MoveTo(WorldBuilder.ClampToMap(dest), data.moveSpeed, dt); }
        public void LookAt(Vector3 target) { Face(target); }
        /// <summary>這一幀算有在走（衝撞是自己改位置，跑步動作才會播）</summary>
        public void MarkMoving() { movedThisFrame = true; }
        /// <summary>登場演出時 AI 沒有在跑：只更新動作</summary>
        public void Pose(float dt, bool moving) { state = State.Chase; movedThisFrame = moving; Animate(dt); }

        /// <summary>
        /// 播攻擊動作：先縮起來蓄力，第 hit 秒打出去（傷害也在那一刻），duration 秒收完。
        /// snap = 打出去那一段花幾秒（撲過去、跳過去的要長一點），0 = 自動。每個模型有的動作不一樣，找得到哪個就播哪個
        /// </summary>
        public void PlayAttack(float duration, float hit = -1f, float snap = 0f)
        {
            if (hit < 0f) hit = duration * 0.5f;
            bool clip = anim3d != null && anim3d.Strike(hit, duration, armed, snap);
            if (soft != null) soft.Strike(hit, clip);
        }

        /// <summary>準備衝、準備跳：壓低身體 time 秒</summary>
        public void Gather(float time) { if (soft != null) soft.Gather(time); }

        /// <summary>持續放招 time 秒：舉著手（狼 = 仰頭嚎叫、噗嚕 = 鼓起來）輕輕搖</summary>
        public void Channel(float time)
        {
            bool clip = anim3d != null && anim3d.Channel(time);
            if (soft != null) soft.Channel(time, clip);
        }

        /// <summary>吐出一口：身體縮一下</summary>
        public void Recoil() { if (soft != null) soft.Recoil(); }

        /// <summary>0 = 正常、1 = 站不穩（人跪下、野獸喘氣）、2 = 躺在地上。每幀呼叫也沒關係，改變時才換動作</summary>
        public void Daze(int how)
        {
            if (how == daze || IsDead) return;
            daze = how;
            if (rest != null) { rest.Down = how == 2; if (how == 2) { anim3d.Stop(); anim3d.Loop("idle"); } }
            else if (anim3d != null) { if (how == 2) anim3d.Lie(); else if (how == 1) anim3d.Kneel(); else anim3d.GetUp(); }
            if (soft != null) soft.Daze(how);
        }

        /// <summary>被訓練家打到：傷害 = 最大血量的 frac</summary>
        public void HurtBy(Trainer t, float frac)
        {
            if (IsDead) return;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(data.hp * frac * Random.Range(0.85f, 1.15f)));
            hp -= dmg;
            var p = PlayerController.Instance;
            if (p != null && FlatDist(p.transform.position, transform.position) < 14f)
                FloatingText.Spawn(HeadPos, dmg.ToString(), new Color(0.85f, 0.85f, 0.85f, 0.8f));
            Flash();
            if (soft != null && t != null) soft.Hurt(t.transform.position, false);
            if (brain != null) brain.OnHurt();
            if (hp <= 0) { killer = t; Die(); return; }
            if (brain == null) { foe = t; Aggro(); }
        }

        /// <summary>被怪物打到：扣一點血，但不會被怪物打倒</summary>
        public void Scratch(float frac) { if (!IsDead) { hp = Mathf.Max(1, hp - Mathf.RoundToInt(data.hp * frac)); Flash(); } }

        void ChaseTrainer(float dt)
        {
            if (FlatDist(transform.position, home) > 15f) { foe = null; state = State.Return; return; }
            if (FlatDist(transform.position, foe.transform.position) > data.attackRange) { MoveTo(foe.transform.position, data.moveSpeed, dt); return; }
            Face(foe.transform.position);
            if (atkTimer > 0f) return;
            atkTimer = data.attackDelay;
            attackAnim = 0.25f;
            PlayAttack(0.6f, 0.15f);
            foe.GetComponent<Monster>().Scratch(data.isBoss ? 0.08f : 0.015f);
        }

        readonly Obstacles.Detour detour = new Obstacles.Detour { maxNodes = 4000 };

        bool MoveTo(Vector3 dest, float speed, float dt)
        {
            if (anim3d != null) { if (anim3d.Rising) return false; if (anim3d.Recovering) anim3d.Stop(); }
            Vector3 p = transform.position;
            Vector3 to = dest - p;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.05f) return true;
            float step = speed * dt * SlowK;
            Vector3 np = Obstacles.Step(p, new Vector3(dest.x, p.y, dest.z), step, detour);   // 遇到物件會繞過去
            np.y = baseY;
            transform.position = np;
            Face(detour.side != 0 ? np + (np - p) * 10f : dest);
            movedThisFrame = true;
            return dist <= step;
        }

        void Face(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * Time.deltaTime));   // 依時間轉身，幀數不同轉速也一樣
        }

        static float FlatDist(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ───────── 動作模式：出手預兆、擊退 ─────────

        /// <summary>預兆時間：攻擊間隔越長的怪越久（0.45～0.9 秒），魔王再多 0.2 秒</summary>
        void StartWindup()
        {
            windupTotal = windup = Mathf.Clamp(data.attackDelay * 0.45f, 0.45f, 0.9f) + (data.isBoss ? 0.2f : 0f);
            windupTotal = windup /= SlowK;
            warn = AttackWarn.Show(transform, WarnRadius, windupTotal);
            PlayAttack(windupTotal + 0.4f, windupTotal);   // 動作的出手點剛好落在預兆結束時
        }

        /// <summary>紅圈半徑＝攻擊距離＋0.7 公尺；出手瞬間人在圈內才打得到</summary>
        float WarnRadius => data.attackRange + 0.7f;

        void UpdateWindup(float dt, PlayerController p, bool pAlive)
        {
            windup -= dt;
            if (pAlive && windup > windupTotal * 0.5f) Face(p.transform.position);   // 前半段還會轉向，後半段鎖定
            if (windup > 0f)
            {
                float k = 0.35f + 0.25f * Mathf.Sin(Time.time * 30f);                // 身體閃紅光
                for (int i = 0; i < rends.Length; i++) rends[i].material.color = Color.Lerp(baseColors[i], new Color(1f, 0.25f, 0.1f), k);
                return;
            }
            EndWindup();
            atkTimer = data.attackDelay;
            if (soft == null) attackAnim = 0.25f;   // 紙片怪物：往前衝一下（3D 的由 MonsterSoft 做）
            if (!pAlive) return;
            foreach (var q in PlayerController.Members.ToArray())   // 圈子裡的每個人都會被打到（第 31 批）
            {
                if (q == null || q.IsDead) continue;
                if (FlatDist(transform.position, q.transform.position) <= WarnRadius) Combat.MonsterActionHitPlayer(this, q);
                else q.NearMiss(transform.position, WarnRadius);
            }
        }

        void EndWindup()
        {
            windup = 0f;
            for (int i = 0; i < rends.Length; i++) rends[i].material.color = baseColors[i];
            if (warn != null) { Destroy(warn.gameObject); warn = null; }
        }

        /// <summary>
        /// 被打到（第 17 批）：普通的一刀只有身體往後折，腳站在原地，不會平移。
        /// heavy（最後一刀、重斬、大招）才會彈起來往後飛 dist 公尺再落地，並且打斷出手、硬直 0.6 秒。
        /// 魔王和訓練家只有身體反應，不會被推走、不會硬直
        /// </summary>
        public void Knockback(Vector3 dir, float dist, bool heavy)
        {
            if (IsDead) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
            bool rooted = data.isBoss || boss != null || brain != null;
            if (flinch != null) flinch.Hit(dir, rooted ? 0.4f : heavy ? 1f : 0.85f);
            if (brk != null && brk.On) { brk.Bump(heavy); return; }   // 破綻中：留在原地讓人打，浮空的再往上彈
            if (!rooted && !heavy && windup <= 0f)   // 普攻也會讓小怪頓一下（第 22 批）；正要出手的不會被打斷，不然小怪永遠打不到人
            {
                stagger = Mathf.Max(stagger, 0.24f);
                if (anim3d != null && daze == 0) { anim3d.Stop(); anim3d.Flinch(); }
                if (soft != null) soft.Hurt(transform.position - dir, false);
            }
            if (rooted || !heavy) return;
            if (dist > 0f)
            {
                kbDir = dir; kbDist = dist; kbT = 0f;
                kbLen = Mathf.Clamp(0.20f + 0.08f * dist, 0.24f, 0.42f);
                kbHigh = Mathf.Clamp(0.08f + 0.17f * dist, 0.14f, 0.50f);
            }
            if (windup > 0f) { EndWindup(); atkTimer = data.attackDelay * 0.5f; }
            stagger = Mathf.Max(stagger, 0.6f);
            if (anim3d != null && daze == 0) { anim3d.Stop(); anim3d.Flinch(); }
            if (soft != null) { soft.Cancel(); soft.Hurt(transform.position - dir, true); }
        }

        /// <summary>彈起來往後飛：一開始快、越來越慢，照拋物線落地（撞到東西就停在那裡落下）</summary>
        void KnockHop(float dt)
        {
            float a = 1f - kbT / kbLen;
            kbT = Mathf.Min(kbT + dt, kbLen);
            float u = kbT / kbLen, b = 1f - u;
            Slide(kbDir * (kbDist * (a * a - b * b)));
            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, baseY + 4f * kbHigh * u * b, p.z);
        }

        /// <summary>被大招的氣勢壓住：time 秒內不出手，紅圈收掉（魔王、訓練家不會）</summary>
        public void Hold(float time)
        {
            if (IsDead || data.isBoss || boss != null || brain != null) return;
            if (windup > 0f) { EndWindup(); atkTimer = data.attackDelay * 0.5f; if (anim3d != null) anim3d.Stop(); if (soft != null) soft.Cancel(); }
            stagger = Mathf.Max(stagger, time);
        }

        /// <summary>擊退時滑動；會撞到物件或地圖邊緣就停住</summary>
        void Slide(Vector3 delta)
        {
            Vector3 np = transform.position + delta;
            np.y = baseY;
            float half = WorldBuilder.MapHalf;
            if (Mathf.Abs(np.x) > half || Mathf.Abs(np.z) > half || Obstacles.Blocked(np)) return;
            transform.position = np;
        }

        public void TakeDamage(int dmg, bool crit)
        {
            if (IsDead) return;
            var hero = HitFrom.By != null ? HitFrom.By : PlayerController.Instance;   // 誰打的（第 31 批）
            if (HitFrom.By != null && Random.value < 0.35f) { prey = hero; preyLeft = 2.5f; }
            if (hero != null) { dmg = hero.CounterDamage(dmg); hero.HitSound(transform.position, crit); }   // 完美閃避後的第一擊 1.5 倍
            if (boss != null) dmg = boss.Hurt(dmg);     // 關卡魔王：弱點加倍、被保護時減少，還會累積暈眩條
            if (Guard != null) dmg = Guard(dmg);
            if (Weak != null) dmg = Weak.Hurt(dmg);     // 破綻：累積，或是加傷害（第 22 批）
            hp -= dmg;
            foe = null;                       // 改追玩家
            if (brain != null) brain.OnHurt();
            if (hero != null) hero.OnDealtDamage();
            Color dc = PlayerController.ActionMode ? new Color(0.86f, 0.70f, 1f) : Combat.DmgToMonster;   // 動作模式：淡紫色數字
            FloatingText.Spawn(HeadPos, dmg.ToString(), crit ? Combat.CritColor : dc, crit);
            Flash();
            if (soft != null && hero != null) soft.Hurt(hero.transform.position, crit);
            if (hp <= 0 && boss != null && boss.Revive()) hp = 1;   // 諾克斯：第一次被打倒會變身（第 21 批）
            if (hp <= 0) Die();
            else Aggro();
        }

        void Flash()
        {
            flashTimer = 0.12f;
            for (int i = 0; i < rends.Length; i++)
                rends[i].material.color = Color.Lerp(baseColors[i], Color.red, 0.6f);
        }

        void Die()
        {
            hp = 0;
            if (data.isBoss) { GameAudio.Sfx("roar"); GameAudio.Sfx("break"); }
            else GameAudio.SfxAt(data.model == MonsterModel.Puru ? "slime" : "die", transform.position);
            EndWindup();   // 收掉紅圈、紅光，躺在地上時恢復原本的顏色
            state = State.Dead;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (killer == null && PlayerController.Instance != null) PlayerController.Instance.OnMonsterKilled(this);
            if (MatchManager.Active) MatchManager.Instance.OnDown(this, killer);   // 競技場：掉能量球，不掉道具

            foreach (var drop in data.drops)
            {
                if (!MatchManager.Active && Random.value < drop.chance * PlayerController.Luck)   // 盜賊手套 ×1.3
                {
                    Vector3 off = new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.8f, 0.8f));
                    ItemDrop.Spawn(drop.itemId, 1, transform.position + off, transform.position + Vector3.up * Mathf.Min(1f, Height * 0.5f));
                }
            }
            if (data.isBoss)
                GameManager.Log("【首領】" + data.name + " 被擊倒了！", new Color(1f, 0.6f, 1f));

            if (spawner != null) spawner.NotifyDeath(this);
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            if (dragon != null) { yield return dragon.Die(); Destroy(gameObject); yield break; }   // 碎成星光
            if (soft != null)   // 倒下 → 躺一下 → 縮小、啵一聲不見（第 16 批）
            {
                soft.Die();
                if (rest != null) { rest.Down = true; anim3d.Stop(); anim3d.Loop("idle"); }
            float down = rest != null ? 0.95f : anim3d != null && anim3d.Has("dead") ? anim3d.Die() : 0.45f;
                float stay = down + (data.isBoss ? 1.4f : 0.45f);
                for (float w = 0f; w < stay; w += Time.deltaTime)
                {
                    Vector3 p = transform.position;   // 會飛的、跳到一半的掉到地上
                    if (p.y > 0f) transform.position = new Vector3(p.x, Mathf.MoveTowards(p.y, 0f, 7f * Time.deltaTime), p.z);
                    yield return null;
                }
                const float Pop = 0.3f;
                soft.Vanish(Pop);
                yield return new WaitForSeconds(Pop);
                SkillFx.Burst(transform.position + Vector3.up * (0.3f + Height * 0.15f), Color.Lerp(data.color, Color.white, 0.6f), data.isBoss ? 26 : 12, 2.6f, 0.28f, 0.45f);
                Destroy(gameObject);
                yield break;
            }
            if (customDs != null && customDs.set != null && customDs.set.Has("dead"))
            {
                customDs.action = "dead";
                yield return new WaitForSeconds(Mathf.Clamp(customDs.set.Duration("dead") + 0.3f, 0.8f, 4f));
                Destroy(gameObject);
                yield break;
            }
            if (customDs != null) customDs.enabled = false; // 素材沒有死亡動作：停在目前那格，用壓扁效果代替
            float t = 0f;
            Vector3 s = visual.localScale;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                visual.localScale = Vector3.Lerp(s, new Vector3(s.x * 1.4f, 0.01f, s.z * 1.4f), t / 0.5f);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Animate(float dt)
        {
            animT += dt;
            // 繞路、被擋住時會一幀走一幀停：停下超過 0.15 秒才算停，動作才不會一直重播
            moveHold = movedThisFrame ? 0.15f : moveHold - dt;
            bool moving = moveHold > 0f;
            moveBlend = Mathf.MoveTowards(moveBlend, moving ? 1f : 0f, dt * 4f);   // 約 0.25 秒過渡

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f)
                    for (int i = 0; i < rends.Length; i++) rends[i].material.color = baseColors[i];
            }

            if (anim3d != null)
            {
                bool fast = brain != null || state == State.Chase || state == State.Return;
                float sp = soft != null ? soft.Speed : data.moveSpeed;
                bool run = runPose != null || (fast && Mathf.Max(data.moveSpeed, sp) > (feet != null && feet.Trots ? Mathf.Max(runSpeed * 0.55f, walkSpeed * 3.9f) : runSpeed * (feet != null && feet.Scurries ? 0.1f : 0.55f)));   // 人形的一律跟主角一樣用跑的；腿長、走得慢的野獸用走的
                anim3d.Loop(moving ? (run ? "run" : "walk") : "idle");
                if (moving && walkSpeed > 0f && runSpeed > 0f)   // 腳步跟著真正的速度，才不會在地上滑
                {
                    float step = feet != null && runPose == null ? Mathf.Clamp(Mathf.Sqrt(sp / walkSpeed), 1f, 1.55f) : 1f;      // 走得快：步子也跨大一點（第 32 批）
                    if (feet != null) feet.Stride = run ? 1f : step;
                    anim3d.LoopRate("walk", Mathf.Clamp(sp / (walkSpeed * step), 0.7f * SlowK, 2.6f));
                    float rate = sp / runSpeed;
                    if (run && feet != null && feet.Scurries) { float beat = Mathf.Max(0.6f, Mathf.Sqrt(rate)); feet.Stride = Mathf.Clamp(rate / beat, 0.3f, 1f); rate = beat; }
                    if (runPose != null)   // 走得慢：節奏和步伐各慢一點、小一點，看起來才像在小跑，不像慢動作
                    {
                        runPose.Stride = Mathf.Clamp(Mathf.Sqrt(rate), 0.5f, 1f);
                        rate = Mathf.Min(rate / runPose.Stride, 1.45f);
                        if (rate < 0.6f) runPose.Stride = Mathf.Max(0.25f, runPose.Stride * rate / 0.6f);      // 很高大、走得很慢（霜巨人）：步子再小一點，腳才不會比身體快（第 32 批）
                    }
                    anim3d.LoopRate("run", Mathf.Clamp(rate, 0.6f * SlowK, 1.9f));
                }
                return;
            }
            if (soft != null || dragon != null) return;   // 沒有動畫的 3D 怪物：MonsterSoft 會做；魔龍自己會動

            if (customDs != null)
            {
                if (attackAnim > 0f)
                {
                    if (!customAttackStarted) { customDs.Play("attack", Mathf.Max(0.3f, data.attackDelay * 0.9f)); customAttackStarted = true; }
                    attackAnim -= dt;
                }
                else customAttackStarted = false;
                if (flashTimer > 0f && !customDs.PlayingOneShot) customDs.Play("hurt", 0.4f);
                customDs.action = moving ? "walk" : "idle";
                visual.localPosition = data.flying ? new Vector3(0f, Mathf.Sin(animT * 4f) * 0.2f, 0f) : Vector3.zero;
                return;
            }

            Vector3 pos = Vector3.zero;
            Vector3 scale = Vector3.one;
            float pitch = 0f, roll = 0f;
            bool bouncy = data.model == MonsterModel.Puru || data.model == MonsterModel.Angel || data.model == MonsterModel.Rabbit;

            if (bouncy)
            {
                // 噗嚕式彈跳：節奏累加、走路↔待機慢慢過渡（原本直接換速度，切換時會突然跳一下）
                phase += dt * Mathf.Lerp(3f, 8f, moveBlend);
                float s = Mathf.Abs(Mathf.Sin(phase));
                pos.y = s * Mathf.Lerp(0.06f, 0.3f, moveBlend) * data.scale;
                float squash = 1f - (1f - s) * Mathf.Lerp(0.08f, 0.18f, moveBlend);
                scale = new Vector3(2f - squash, squash, 2f - squash);
                pitch = Mathf.Cos(phase * 2f) * 6f * moveBlend;   // 跳起來時身體前後晃
            }
            else if (data.flying)
            {
                pos.y = Mathf.Sin(animT * 4f) * 0.2f;
                pitch = 12f * moveBlend;                          // 往前飛時前傾
                roll = Mathf.Sin(animT * 2.5f) * 5f;              // 左右輕晃
            }
            else
            {
                // 爬蟲、昆蟲：走路左右搖擺＋小跳，停下時輕輕呼吸
                phase += dt * Mathf.Lerp(2f, 11f, moveBlend);
                pos.y = Mathf.Abs(Mathf.Sin(phase)) * 0.1f * data.scale * moveBlend;
                roll = Mathf.Sin(phase) * 7f * moveBlend;
                scale = new Vector3(1f, 1f + Mathf.Sin(animT * 2f) * 0.025f * (1f - moveBlend), 1f);
            }

            if (attackAnim > 0f)
            {
                attackAnim -= dt;
                pos.z = Mathf.Sin(Mathf.Clamp01(attackAnim / 0.25f) * Mathf.PI) * 0.4f * data.scale;
            }

            visual.localPosition = pos;
            visual.localScale = scale;
            if (meshyVisual) visual.localRotation = Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
