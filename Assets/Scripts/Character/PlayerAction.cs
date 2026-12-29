using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// ARPG 動作操作：WASD 或左鍵點地面移動、左鍵點怪物／G 三段連擊、空白鍵翻滾（翻滾瞬間無敵）、F 互動、走過掉落物自動撿。
    /// F10 切換回原本的點擊操作（設定存在 PlayerPrefs，不寫進存檔）。
    /// </summary>
    public partial class PlayerController
    {
        // ── 操作模式 ──
        static int actionModeFlag = -1;
        public static bool ActionMode
        {
            get { if (actionModeFlag < 0) actionModeFlag = PlayerPrefs.GetInt("ARPGMode", 1); return actionModeFlag == 1; }
            set { actionModeFlag = value ? 1 : 0; PlayerPrefs.SetInt("ARPGMode", actionModeFlag); PlayerPrefs.Save(); }
        }

        // ── 連擊：0、1、2 = 三段普攻，3 = 重斬 ──
        static readonly float[] ComboTime = { 0.45f, 0.45f, 0.70f, 0.72f };    // 每一下的總時間（放慢，揮刀看得清楚）
        static readonly float[] ComboHitAt = { 0.25f, 0.25f, 0.48f, 0.50f };   // 揮到第幾秒時判定打中（對準動作裡劍揮最快的那一刻）
        static readonly float[] ComboMult = { 1.0f, 1.1f, 1.8f, 1f };          // 傷害倍率（重斬依技能等級另外算）
        static readonly float[] ComboPush = { 0.25f, 0.25f, 1.6f, 1.4f };      // 擊退距離（公尺）
        const float ComboReach = 2.3f;    // 攻擊距離（再加上怪物體型）
        const float ComboArc = 65f;       // 前方左右各幾度內打得到
        const float ComboChain = 0.45f;   // 揮完後幾秒內再按，會接下一段
        const float LungeSpeed = 2.6f;    // 揮刀時往前踏步的速度（揮刀變慢，踏的距離跟原本差不多）

        // ── 大劍連擊（裝雙手大劍時）：0 右手斜劈、1 收割橫掃、2 蓄力上挑、3 重斬＝重錘下砸 ──
        static readonly float[] GsTime = { 0.47f, 0.54f, 0.62f, 0.64f };    // 跟 SwordSwing.SwingWarp 折線的總長一樣
        static readonly float[] GsHitAt = { 0.18f, 0.26f, 0.27f, 0.31f };   // 折線裡劍揮最快（第四段是砸到地）的那一刻
        static readonly float[] GsStop = { 0.06f, 0.08f, 0.11f, 0.14f };    // 打中停頓，越後段越重
        static readonly string[] GsKind = { "gs_slash", "gs_sweep", "gs_rise", "gs_slam" };
        bool comboGs;   // 這一下是大劍連擊
        const float Quick = 0.85f;   // 第 22 批：每一刀的時間縮成 85%，連起來更爽快
        float ComboHitTime(int s) { return Quick / AtkSpeed * (comboJob != null ? comboJob.hitAt[s] : comboGs ? GsHitAt[s] : ComboHitAt[s]); }   // comboJob：其他職業的普攻（PlayerJob.cs）
        float ComboTotal(int s) { return Quick / AtkSpeed * (comboJob != null ? comboJob.time[s] : comboGs ? GsTime[s] : ComboTime[s]); }

        // ── 翻滾 ──
        const float DodgeDist = 4.5f, DodgeTime = 0.32f, DodgeInvuln = 0.28f, DodgeCd = 0.5f;

        int comboStep = -1, comboNext, heavyLv;
        float comboT, comboIdle = 9f, attackClipTime;
        bool comboQueued, comboHitDone;
        Monster comboTarget;   // 這一下鎖定的敵人
        float dodgeT = -1f, dodgeCdT;
        Vector3 dodgeDir;
        NpcShop nearNpc;
        ItemDrop nearItem;

        /// <summary>翻滾中的無敵時間；放大劍技時全程無敵</summary>
        public bool Invulnerable => InSuper || (dodgeT >= 0f && dodgeT < DodgeInvuln);
        public bool Dodging => dodgeT >= 0f;
        /// <summary>附近可以互動的東西（畫面上顯示「F 對話」）；沒有就是 null</summary>
        public string InteractHint { get; private set; }
        public Vector3 InteractPos { get; private set; }

        void ToggleActionMode()
        {
            ActionMode = !ActionMode;
            ClearActions();
            InteractHint = null;
            GameManager.Log(ActionMode ? "切換成動作操作：WASD 或左鍵點地面移動、左鍵點怪物攻擊、空白鍵翻滾、F 互動（F10 切回點擊操作）"
                                       : "切換成點擊操作：左鍵移動／攻擊（F10 切回動作操作）", new Color(0.8f, 0.9f, 1f));
        }

        /// <summary>每幀的動作操作（HandleInput 在動作模式時呼叫）</summary>
        void HandleActionInput(float dt)
        {
            if (dodgeCdT > 0f) dodgeCdT -= dt;
            Vector3 move = ReadMove();
            UpdateInteract();
            if (GameInput.KeyDown(GKey.F)) Interact();
            HandleBattle(dt, move);   // Q、E、R、H、B（PlayerBattle.cs）
            if (GameInput.KeyDown(GKey.Space)) StartDodge(move);

            ReadClick(dt);
            if (GameInput.KeyDown(GKey.G)) ActionAttack(false);
            UpdateKept();      // 剛才按了、還不能做的動作（PlayerFeel.cs）
            UpdatePush(dt);    // 被重擊往後跳一小步

            if (Dodging) { UpdateDodge(dt); return; }
            if (comboStep >= 0) { UpdateCombo(dt); return; }
            comboIdle += dt;

            if (move.sqrMagnitude > 0.01f)
            {
                StopClick();      // 鍵盤、搖桿優先：取消滑鼠移動
                StandUp();
                ClearActions();   // 也會中斷詠唱
                Walk(move, WalkSpeed * dt);
            }
            else UpdateClickAttack(dt);
        }

        // ───────────────────────── 滑鼠點擊：走路、打怪、對話、撿東西 ─────────────────────────

        Monster clickMon;                 // 點到的怪物：跑過去打到倒
        bool clickWaiting, clickWalk;     // 揮刀、翻滾中點的地面，等做完再走；按住左鍵持續走
        Vector3 clickPos;

        /// <summary>滑鼠點的事情還在進行（走路、追怪、找 NPC、撿東西）</summary>
        bool ClickMoving => clickMon != null || hasMoveDest || npcTarget != null || pickupTarget != null;

        Rooms.Door goDoor;                // 點到的門或房子：走到門口就進去（第 30 批）
        bool goOut;                       // 點到室內的門口：走過去就出來

        /// <summary>滑鼠點了室內別的地方，走過去的路上剛好經過門口</summary>
        public bool PassingDoor { get { return hasMoveDest && !Rooms.ClickedExit(moveDest); } }

        void StopClick() { clickMon = null; clickWaiting = false; clickWalk = false; goDoor = null; goOut = false; }

        void ReadClick(float dt)
        {
            if (!GameInput.LeftHeld) clickWalk = false;
            bool free = !Dodging && comboStep < 0;
            if (GameInput.LeftDown && !GameUI.IsPointerOverUI())
            {
                if (cam != null) ClickRay(cam.ScreenPointToRay(GameInput.MousePosition));
            }
            else if (clickWalk && free && !Casting && !GameUI.IsPointerOverUI())
            {
                holdTimer -= dt;
                if (holdTimer <= 0f) { holdTimer = 0.1f; ClickWorld(true); }   // 按住左鍵：跟著滑鼠走
            }
            if (clickWaiting && free) { clickWaiting = false; MoveTo(clickPos); }
            if (goOut && Rooms.AtExit(transform.position)) { goOut = false; Rooms.Leave(); }
            else if (goDoor != null && FlatDist(goDoor.at, transform.position) < 0.9f) { var d = goDoor; goDoor = null; Rooms.Arrive(d); }
        }

        /// <summary>滑鼠點了一下：打怪、撿東西、說話、進門、出門，都不是就走過去</summary>
        public void ClickRay(Ray ray)
        {
            bool free = !Dodging && comboStep < 0;
            Monster m; ItemDrop d; NpcShop n; Vector3 g; bool hg;
            Pick(ray, out m, out d, out n, out g, out hg);
            StopClick();
            if (m != null && Monster.All.Contains(m)) { ClickMonster(m); return; }   // 隊友、躲在草叢的對手不在 Monster.All 裡，當作點地面
            if (d != null && free) { StandUp(); ClearActions(); pickupTarget = d; return; }
            if (n != null && free) { StandUp(); ClearActions(); npcTarget = n; return; }
            bool inside = Rooms.Here(transform.position);
            Rooms.Door door = inside || InFight ? null : Rooms.Clicked(ray, hg ? Vector3.Distance(ray.origin, g) : 500f, transform.position);
            if (door != null) { ClickGround(door.at); ClickMarker.Show(door.at); goDoor = door; return; }
            if (!hg) return;
            goOut = inside && Rooms.ClickedExit(g);
            if (goOut) g = Rooms.ExitAt;
            ClickGround(g);
            ClickMarker.Show(g);
            clickWalk = GameInput.LeftHeld && !goOut;
            holdTimer = 0.3f;
        }

        /// <summary>點地面：走過去（揮刀、翻滾中就等做完再走）</summary>
        public void ClickGround(Vector3 g)
        {
            clickMon = null;
            if (Dodging || comboStep >= 0) { clickPos = g; clickWaiting = true; comboQueued = false; }
            else MoveTo(g);
        }

        /// <summary>點怪物：跑過去連打，直到打倒或改做別的事</summary>
        public void ClickMonster(Monster m)
        {
            StandUp();
            if (!Dodging && comboStep < 0) ClearActions();
            clickMon = m;
        }

        bool ClickMonInReach(float extra)
        {
            return clickMon != null && !clickMon.IsDead && FlatDist(transform.position, clickMon.transform.position) <= AttackReach + clickMon.data.scale * 0.5f + extra;   // 遠距離職業站在射程內就打
        }

        void UpdateClickAttack(float dt)
        {
            if (clickMon == null) return;
            if (clickMon.IsDead || !Monster.All.Contains(clickMon) || FlatDist(transform.position, clickMon.transform.position) > 30f) { clickMon = null; return; }
            if (Casting) return;
            if (ClickMonInReach(0.3f)) ActionAttack(false);
            else StepToward(clickMon.transform.position, dt);
        }

        /// <summary>WASD／方向鍵，換算成跟著鏡頭方向的移動方向（沒按就是 0）</summary>
        Vector3 ReadMove()
        {
            if (!Mine) return Vector3.zero;   // 電腦控制的人不看鍵盤（第 31 批）
            Vector2 k = KeyMove();
            if (k == Vector2.zero && GameUI.Stick.magnitude > 0.2f) k = GameUI.Stick;   // 沒按鍵盤就看畫面左下的搖桿
            if (k == Vector2.zero) return Vector3.zero;
            float yaw = CameraController.Instance != null ? CameraController.Instance.yaw : 0f;
            return Quaternion.Euler(0f, yaw, 0f) * new Vector3(k.x, 0f, k.y).normalized;
        }

        /// <summary>鍵盤方向（x 右、y 上，各 -1～1）</summary>
        public static Vector2 KeyMove()
        {
            float x = (GameInput.KeyHeld(GKey.D) || GameInput.KeyHeld(GKey.Right) ? 1f : 0f) - (GameInput.KeyHeld(GKey.A) || GameInput.KeyHeld(GKey.Left) ? 1f : 0f);
            float y = (GameInput.KeyHeld(GKey.W) || GameInput.KeyHeld(GKey.Up) ? 1f : 0f) - (GameInput.KeyHeld(GKey.S) || GameInput.KeyHeld(GKey.Down) ? 1f : 0f);
            return new Vector2(x, y);
        }

        /// <summary>按住攻擊（G、畫面上的攻擊鈕），或正在打滑鼠點的怪物：一下接一下自動連打</summary>
        bool HoldingAttack()
        {
            return Mine && (GameUI.AttackHeld || GameInput.KeyHeld(GKey.G)) || ClickMonInReach(1f);
        }

        bool walked;            // 這一幀是自己在走路（不是衝刺、翻滾、被推開）
        float swingAt = -9f;    // 上一次開始出招的時間
        /// <summary>剛出招（連擊以外的招式）：站穩一下，招式才看得清楚</summary>
        bool Planted { get { return attackAnim > 0f && comboStep < 0 && (!customAttackStarted || Time.time - swingAt < 0.3f); } }

        /// <summary>用走的：會播跑步動作，臉看著真正前進的方向</summary>
        bool Walk(Vector3 dir, float dist)
        {
            if (Planted) return false;
            bool ok = MoveFree(dir, dist);
            if (ok) walked = true;
            return ok;
        }

        /// <summary>沿著東西滑開、繞路的時候，臉也轉到真正前進的方向，不會側著身體飄（第 31 批）</summary>
        void FaceWalk(Vector3 was, float dt)
        {
            Vector3 d = Flat(transform.position - was);
            if (d.magnitude > WalkSpeed * dt * 0.2f) Face(transform.position + d.normalized);
        }

        /// <summary>往 dir 走 dist 公尺；正面被擋住就沿著物件滑過去（最多偏 80 度），真的走不動回傳 false</summary>
        bool MoveFree(Vector3 dir, float dist)
        {
            if (dist <= 0f) return false;
            Vector3 p = transform.position;
            if (Obstacles.Blocked(p)) p = Obstacles.PushOut(p);
            float half = WorldBuilder.MapHalf;
            for (int deg = 0; deg <= 80; deg += 20)
                for (int s = deg == 0 ? 1 : -1; s <= 1; s += 2)
                {
                    Vector3 d = Quaternion.Euler(0f, deg * s, 0f) * dir;
                    Vector3 np = p + d * (dist * Mathf.Cos(deg * Mathf.Deg2Rad));
                    np.y = 0f;
                    if (Villager.All.Count > 0) np = Villager.Bump(np);   // 不會穿過走動的村民（第 28 批）
                    if (!Rooms.Here(np) && (Mathf.Abs(np.x) > half || Mathf.Abs(np.z) > half) || Obstacles.Blocked(np)) continue;
                    transform.position = np;
                    movedThisFrame = true;
                    return true;
                }
            return false;
        }

        // ───────────────────────── 連擊 ─────────────────────────

        /// <summary>普攻（滑鼠點怪物、G、畫面上的「攻擊」鈕）。揮刀中再按 = 接下一段</summary>
        public void ActionAttack(bool aimMouse)
        {
            if (IsDead || Casting || InSuper || StoryMode.Sheathed()) return;   // 村子裡不拔劍（第 28 批）
            if (Dodging) { Keep(Kept.Attack, 0, Vector3.zero); return; }   // 翻完馬上打
            StandUp();
            if (comboStep >= 0) { comboQueued = true; return; }
            StartComboStep(comboIdle <= ComboChain ? comboNext : 0, aimMouse);
        }

        /// <summary>重斬（動作模式）：馬上往前方重砍一刀。SP 已經在 UseSkill 檢查過</summary>
        bool ActionHeavy(int lv, int cost)
        {
            if (Dodging) return false;
            stats.sp -= cost;
            skillCd[(int)SkillId.HeavySlash] = 0.8f;
            heavyLv = lv;
            StartComboStep(3, false);
            finisher = false;      // 這是技能，不是連打的第四下
            FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, SkillDatabase.Get((int)SkillId.HeavySlash).name.Split(' ')[0] + "!!", new Color(1f, 0.7f, 0.3f));
            return true;
        }

        void StartComboStep(int step, bool aimMouse)
        {
            ClearActions();
            if (step == 0) flowRound = comboIdle <= ComboChain ? 1 - flowRound : 0;   // 連著打：兩輪三刀輪流（BladeCombo.cs）
            comboStep = step;
            finisher = Kit != null;
            comboT = 0f;
            comboHitDone = false;
            comboQueued = false;

            // 方向：滑鼠指的地方 → 正在按的方向鍵 → 面向；再自動對準前方最近的怪
            Vector3 dir = transform.forward;
            Vector3 g;
            if (aimMouse && MouseGround(out g)) { Vector3 d = g - transform.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) dir = d.normalized; }
            else { Vector3 mv = ReadMove(); if (mv.sqrMagnitude > 0.01f) dir = mv; }
            dir.y = 0f;
            var lockOn = ClickMonInReach(2.5f) ? clickMon : SoftLock(dir);   // 滑鼠點的怪物優先
            if (lockOn == null && !aimMouse && ReadMove() == Vector3.zero) lockOn = NearestMonster(8f);   // 沒指定方向：8 公尺內的敵人（跟準星一樣），不管在哪一側都會轉過去
            if (lockOn == null && JobRanged) lockOn = RangedLock(dir);   // 弓箭手、魔法師：射程內的敵人
            comboTarget = lockOn;
            if (lockOn != null) { Vector3 d = lockOn.transform.position - transform.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) dir = d.normalized; }
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);

            comboJob = JobAtk;   // 劍士是 null（照原本的連擊）
            if (comboJob != null) step = comboStep = Mathf.Clamp(step, 0, comboJob.time.Length - 1);
            comboGs = comboJob == null && GreatswordCombo;
            atkKind = comboJob != null ? comboJob.kind[step] : comboGs ? GsKind[step] : step >= 2 ? "heavy" : !HasWeapon ? "punch" : step == 1 ? "slash2" : "slash";
            attackAnim = ComboTotal(step);
            attackClipTime = ComboTotal(step) + 0.05f;
            customAttackStarted = false;   // 上一下的動作還沒播完也要重播
            if (comboGs)
            {
                // 大劍動作會把骨盆前後帶動最多 0.8 公尺：揮劍中固定骨盆的前後左右（跟翻滾一樣），人才不會飄出去
                var h = FindHips();
                if (h != null) { hipsPin = h.localPosition; hipsPinT = ComboTotal(step) + 0.25f; }
            }
            float far = lockOn != null && !JobRanged ? FlatDist(lockOn.transform.position, transform.position) - 1.5f - lockOn.data.scale * 0.5f : 0f;
            dashHop = far / Mathf.Max(0.05f, ComboHitTime(step)) > 4.5f ? Mathf.Clamp(far * 0.13f, 0.2f, 0.55f) : 0f;      // 敵人比較遠：跳過去砍，不是貼著地滑（第 31 批）
            BeginCut(step);   // 揮劍的職業：一刀接一刀的動作（BladeCombo.cs）
        }

        void UpdateCombo(float dt)
        {
            int s = comboStep;
            float swing = Mathf.Max(0.01f, ComboHitTime(s) - 0.1f);
            if (comboT < swing && comboT + dt >= swing) SwingSound(s);   // 咻一聲，接著剛好打中
            comboT += dt;
            UpdateCut();
            if (comboT < ComboHitTime(s) && !JobRanged && !EnemyAhead(1.3f))   // 揮刀時往前踏一小步（貼著怪就不踏；遠距離職業不踏）；鎖定的敵人比較遠就衝快一點，打中前剛好到他面前
            {
                float lunge = LungeSpeed;
                if (comboTarget != null && !comboTarget.IsDead)
                {
                    float gap = FlatDist(comboTarget.transform.position, transform.position) - 1.5f - comboTarget.data.scale * 0.5f;
                    lunge = Mathf.Clamp(gap / Mathf.Max(0.05f, ComboHitTime(s) - comboT + dt), LungeSpeed, 12f);
                }
                MoveFree(transform.forward, lunge * dt);
            }
            if (!comboHitDone && comboT >= ComboHitTime(s)) { comboHitDone = true; HitFrom.Basic = s < 3 || finisher || comboJob != null; sunder = Kit != null && !HitFrom.Basic; ComboHit(s); HitFrom.Basic = sunder = false; StarWaves(); }   // 重斬算技能（第 22 批：破綻條）
            if (comboT < ComboTotal(s)) return;

            comboStep = -1;
            comboIdle = 0f;
            comboNext = comboJob != null ? (s + 1) % comboJob.time.Length : s == 0 ? 1 : s == 1 ? 2 : s == 2 && Alen ? 3 : 0;   // 艾倫（新故事）的第四下是重擊；刺客 4 段、斧師 3 段、弓和魔法 1 段
            if (comboQueued || HoldingAttack()) StartComboStep(comboNext, false);
        }

        void ComboHit(int s)
        {
            if (comboJob != null) { JobComboHit(s); return; }   // 其他職業的普攻（PlayerJob.cs）
            if (comboGs) { GreatswordHit(s); return; }
            Vector3 f = transform.forward;
            // 劍光：第一下由右往左、第二下反手、第三下和重斬是金色十字
            if (cut != null) { }   // 刀光已經照劍的路線畫了（BladeCombo.cs）
            else if (s >= 2)
            {
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, 40f), 2.6f, 0.55f, 150f, new Color(1f, 0.72f, 0.25f), 0.35f);
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -40f), 2.6f, 0.55f, 150f, new Color(1f, 0.85f, 0.4f), 0.42f);
            }
            else if (HasWeapon)
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, s == 0 ? -25f : 155f), 2.2f, 0.3f, 130f, new Color(0.8f, 0.9f, 1f, 0.75f), 0.25f);

            float mult = s == 3 ? HeavyMult : ComboMult[s];
            bool any = false;
            foreach (var m in new List<Monster>(Monster.All))
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = m.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > ComboReach + m.data.scale * 0.5f) continue;
                if (d > 0.6f && Vector3.Angle(f, to) > ComboArc) continue;
                Vector3 at = m.transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f);
                Combat.PlayerActionHit(this, m, mult, WeaponElement);   // 普攻帶武器的屬性
                if (!m.IsDead) m.Knockback(d > 0.01f ? to / d : f, ComboPush[s], s >= 2);
                SkillFx.HitSpark(at, s >= 2);
                if (!any) CutMark(at, m.data.scale);
                if (!any && s == 3) SkillFx.HeavyImpact(at);   // 重斬：第一隻打中的怪身上再爆一次金光
                any = true;
            }
            if (any) HitStop.Freeze(s >= 2 ? 0.09f : 0.05f);   // 打中的瞬間停頓一下，比較有打擊感
        }

        /// <summary>大劍連擊打中：每段劍光形狀不同，越後段越重（停頓、震動、金光）；重斬的重錘下砸不管有沒有打到都會砸出地裂</summary>
        void GreatswordHit(int s)
        {
            Vector3 f = transform.forward;
            Color ice = new Color(0.75f, 0.9f, 1f, 0.85f), gold = new Color(1f, 0.75f, 0.3f);
            float arc = ComboArc, reach = ComboReach;
            switch (s)
            {
                case 0:   // 右手斜劈：一道斜的淡藍月牙
                    if (cut == null) SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -30f), 2.4f, 0.4f, 140f, ice, 0.28f);
                    break;
                case 1:   // 收割橫掃：又寬又平的大弧線＋白色外圈，範圍比較廣
                    if (cut == null)
                    {
                        SlashVfx.Play(ChestPos + Vector3.down * 0.2f, transform.rotation * Quaternion.Euler(0f, 0f, 175f), 3.0f, 0.6f, 210f, ice, 0.32f);
                        SlashVfx.Play(ChestPos + Vector3.down * 0.2f, transform.rotation * Quaternion.Euler(0f, 0f, 175f), 3.3f, 0.25f, 200f, new Color(1f, 1f, 1f, 0.7f), 0.22f);
                    }
                    arc = 100f; reach = ComboReach + 0.3f;
                    SkillFx.Shake(0.08f, 0.1f);
                    break;
                case 2:   // 蓄力上挑：直立的金色月牙兩道
                    if (cut == null)
                    {
                        SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, 90f), 2.6f, 0.6f, 160f, gold, 0.35f);
                        SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, 90f), 2.9f, 0.22f, 150f, new Color(1f, 0.95f, 0.75f), 0.25f);
                    }
                    SkillFx.Shake(0.12f, 0.14f);
                    break;
                default:  // 重錘下砸：直劈金光＋前方地裂、碎石、光柱、大震動
                    if (cut == null) SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -90f), 2.6f, 0.7f, 150f, gold, 0.35f);
                    SkillFxEx.SkySlam(transform.position + f * 1.6f, 1.0f);
                    arc = 80f;
                    break;
            }

            float mult = s == 3 ? HeavyMult : ComboMult[s];
            bool any = false;
            foreach (var m in new List<Monster>(Monster.All))
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = m.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > reach + m.data.scale * 0.5f) continue;
                if (d > 0.6f && Vector3.Angle(f, to) > arc) continue;
                Vector3 at = m.transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f);
                Combat.PlayerActionHit(this, m, mult, WeaponElement);   // 大劍連段也帶武器的屬性
                if (!m.IsDead) m.Knockback(d > 0.01f ? to / d : f, ComboPush[s], s >= 2);
                SkillFx.HitSpark(at, s >= 1);
                if (!any) CutMark(at, m.data.scale);
                if (!any && s >= 2) SkillFx.HeavyImpact(at);   // 第三段、重斬：第一隻打中的怪身上再爆一次金光
                any = true;
            }
            if (any) HitStop.Freeze(GsStop[s]);
        }

        /// <summary>自動對準：dir 左右 60 度、4 公尺內最近的怪</summary>
        Monster SoftLock(Vector3 dir)
        {
            Monster best = null;
            float bestScore = float.MaxValue;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = m.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > 4f + m.data.scale * 0.5f) continue;
                float a = d > 0.01f ? Vector3.Angle(dir, to) : 0f;
                if (a > 60f && d > 1f) continue;
                float score = d + a * 0.03f;
                if (score < bestScore) { bestScore = score; best = m; }
            }
            return best;
        }

        bool EnemyAhead(float r)
        {
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = m.transform.position - transform.position; to.y = 0f;
                if (to.magnitude <= r + m.data.scale * 0.5f && Vector3.Angle(transform.forward, to) < 70f) return true;
            }
            return false;
        }

        /// <summary>滑鼠指著的地面（指著怪物時用怪物的位置）</summary>
        bool MouseGround(out Vector3 g)
        {
            Monster m; ItemDrop d; NpcShop n; bool hg;
            Pick(out m, out d, out n, out g, out hg);
            if (m != null) { g = m.transform.position; return true; }
            return hg;
        }

        // ───────────────────────── 翻滾 ─────────────────────────

        /// <summary>往 dir 翻滾（測試用；沒給方向就往面向翻）</summary>
        public void Dodge(Vector3 dir) { StartDodge(dir); }

        void StartDodge(Vector3 move)
        {
            if (IsDead || InSuper) return;
            if (Dodging || dodgeCdT > 0f) { Keep(Kept.Dodge, 0, move); return; }   // 冷卻好了馬上翻
            dodgeFrom = transform.position;
            GameAudio.Sfx("roll");
            StopClick();
            StandUp();
            ClearActions();   // 翻滾可以取消攻擊和詠唱
            dodgeDir = move.sqrMagnitude > 0.01f ? move.normalized : transform.forward;
            dodgeDir.y = 0f;
            transform.rotation = Quaternion.LookRotation(dodgeDir);
            dodgeT = 0f;
            attackAnim = 0f;
            if (anim3d != null)
            {
                if (anim3d.Has("roll")) anim3d.OnceRange("roll", 0.4f, 99f, DodgeTime + 0.05f);   // 去掉前面 0.4 秒的蹲下準備
                else anim3d.Once("run", DodgeTime + 0.05f);
            }
            var h = FindHips();
            if (h != null) { hipsPin = h.localPosition; hipsPinT = DodgeTime + 0.35f; }
        }

        // 翻滾動作本身會把骨盆往前帶 3.6 公尺，但角色已經由程式移動：
        // 翻滾中和翻完淡回待機的 0.35 秒內，把骨盆的前後左右固定住，只留上下
        Transform hips, hipsOf;
        Vector3 hipsPin;
        float hipsPinT;

        Transform FindHips()
        {
            if (model3d == null) return null;
            if (hipsOf != model3d)
            {
                hipsOf = model3d;
                hips = null;
                foreach (var t in model3d.GetComponentsInChildren<Transform>()) if (t.name.EndsWith("Hips")) { hips = t; break; }
            }
            return hips;
        }

        void LateUpdate()   // 在動畫算完之後才改骨盆
        {
            if (hipsPinT <= 0f) return;
            hipsPinT -= Time.deltaTime;
            if (anim3d == null || !anim3d.Has("roll")) return;
            var h = FindHips();
            if (h != null) h.localPosition = new Vector3(hipsPin.x, h.localPosition.y, hipsPin.z);
        }

        void UpdateDodge(float dt)
        {
            // 先快後慢：走過的比例 = 1 - (1 - t)²
            float k0 = Mathf.Clamp01(dodgeT / DodgeTime);
            dodgeT += dt;
            float k1 = Mathf.Clamp01(dodgeT / DodgeTime);
            float s0 = 1f - (1f - k0) * (1f - k0), s1 = 1f - (1f - k1) * (1f - k1);
            MoveFree(dodgeDir, DodgeDist * (s1 - s0));
            if (dodgeT >= DodgeTime) { dodgeT = -1f; dodgeCdT = DodgeCd; }
        }

        // ───────────────────────── 互動 ─────────────────────────

        void UpdateInteract()
        {
            nearNpc = null; nearItem = null; InteractHint = null;
            Vector3 p = transform.position;
            float bestN = 3f, bestI = 2f;
            foreach (var n in NpcShop.All)
            {
                if (n == null) continue;
                float d = FlatDist(p, n.transform.position) + (n.kind == NpcKind.Talk ? 1.2f : 0f);   // 居民 1.8 公尺內才算
                if (d < bestN) { bestN = d; nearNpc = n; }
            }
            foreach (var it in ItemDrop.All)
            {
                if (it == null || !it.Landed) continue;   // 還在空中：等落地才撿，才看得到掉了什麼
                float d = FlatDist(p, it.transform.position);
                if (d < bestI) { bestI = d; nearItem = it; }
            }
            if (nearItem != null && bestI <= 1f) { PickUp(nearItem); nearItem = null; }   // 走過去就自動撿

            if (nearNpc != null && nearNpc.kind == NpcKind.Story) { InteractHint = "F　" + nearNpc.GetComponent<ChapterSpot>().hint; InteractPos = nearNpc.HeadPos; }   // 第 1 章的人和機關（第 24 批）
            else if (nearNpc != null) { InteractHint = nearNpc.kind == NpcKind.Memory ? "F　查看" + nearNpc.npcName : nearNpc.kind == NpcKind.Shop || nearNpc.kind == NpcKind.Job || nearNpc.kind == NpcKind.Smith || nearNpc.kind == NpcKind.Stage ? "F　看看" + nearNpc.npcName : "F　與" + nearNpc.npcName + "對話"; InteractPos = nearNpc.HeadPos; }
            else if (nearItem != null) { InteractHint = "F　撿起 " + nearItem.DisplayName; InteractPos = nearItem.transform.position + Vector3.up * 0.9f; }
            else { Vector3 at; InteractHint = Rooms.HintAt(p, out at); InteractPos = at; }   // 門（第 27 批）
        }

        /// <summary>旁邊有敵人正在追（走過門口不會自動進去）</summary>
        public bool InFight
        {
            get
            {
                if (comboStep >= 0 || Dodging || Casting) return true;
                foreach (var m in Monster.All) if (m != null && !m.IsDead && m.Chasing && FlatDist(m.transform.position, transform.position) < 12f) return true;
                return false;
            }
        }

        /// <summary>進出門：停下手上的動作</summary>
        public void StopForDoor() { StandUp(); ClearActions(); StopClick(); }

        void Interact()
        {
            if (nearNpc != null)
            {
                StandUp();
                ClearActions();
                Vector3 d = nearNpc.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
                GameUI.Instance.OpenNpc(nearNpc);
            }
            else if (nearItem != null) { PickUp(nearItem); nearItem = null; }
            else Rooms.Use(transform.position);
        }
    }
}
