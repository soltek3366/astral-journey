using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 玩家：點擊移動、點怪自動追擊、撿東西、技能熱鍵、坐下回復、死亡/重生。
    /// </summary>
    public partial class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public CharacterStats stats = new CharacterStats();
        public Inventory inventory = new Inventory();
        public int[] skillLevels = SkillDatabase.DefaultLevels();

        public const float MoveSpeed = 6.4f;      // 每秒移動幾公尺（第 31 批：4.8 → 6.4，跑步動作會跟著變快，腳不會滑）
        float slowT;                              // 還要慢幾秒
        public bool Slowed { get { return slowT > 0f; } }
        float pace = 1f;
        /// <summary>走路放慢（走進新地圖的時候），動作跟著慢（第 32 批）</summary>
        public void Pace(float k) { pace = k; if (anim3d != null) anim3d.SetLoopSpeed("run", RunSpeed * k / RunAnimSpeed); }
        public bool Walking { get { return hasMoveDest; } }
        float WalkSpeed { get { return (Slowed ? RunSpeed * 0.5f : RunSpeed) * pace; } }   // RunSpeed：鞋子的移動加成算進去（PlayerEquip.cs）
        /// <summary>走路變慢 time 秒（翻滾不受影響）</summary>
        public void SlowDown(float time)
        {
            slowT = Mathf.Max(slowT, time);
            FloatingText.Spawn(HeadPos, "緩速!", new Color(0.8f, 0.9f, 1f));
        }
        const float RunAnimSpeed = 5.0f;          // 主角跑步動作本來的前進速度（每秒公尺，用著地那隻腳往後滑的速度量的）

        public bool IsDead { get; private set; }
        public bool Sitting { get; private set; }
        public Monster Target { get { return target; } }
        // 目前指向的怪物（滑鼠指向時會顯示血條）
        public Monster HoverMonster { get; private set; }
        public Vector3 HeadPos { get { return transform.position + Vector3.up * 2.9f; } }

        Monster target;
        ItemDrop pickupTarget;
        NpcShop npcTarget;
        Vector3 moveDest;
        bool hasMoveDest;
        int pendingSkill = -1;

        // 詠唱中的魔法（-1 = 沒有在詠唱）
        int castSkill = -1;
        float castTimer, castTotal;
        Monster castTarget;
        public bool Casting => castSkill >= 0;
        public float CastProgress => castTotal > 0f ? 1f - Mathf.Clamp01(castTimer / castTotal) : 0f;
        public string CastName => castSkill >= 0 ? SkillDatabase.Get(castSkill).name : "";

        float attackTimer, hpRegenTimer, spRegenTimer, holdTimer, attackAnim, walkAnim;
        readonly float[] skillCd = new float[SkillDatabase.Count];
        bool movedThisFrame;

        Transform visual;
        Transform weaponVis;
        Camera cam;

        void Awake()
        {
            Members.Add(this);
            if (!Party.Adding) Instance = this;   // 夥伴不會搶走操作權（第 31 批）
            BuildVisual();
        }

        void OnDestroy()
        {
            Members.Remove(this);
            if (Instance == this) Instance = null;
        }

        // ───────────────────────── 角色建立/存讀檔 ─────────────────────────

        public void NewCharacter()
        {
            stats = new CharacterStats();
            FixJob();   // 新角色是劍士（PlayerJob.cs）
            inventory = new Inventory();
            skillLevels = SkillDatabase.DefaultLevels();
            QuestManager.Reset();
            StageProgress.Reset();
            inventory.Add("red_potion", 10);
            inventory.Add("apple", 5);
            inventory.Add("knife", 1);
            inventory.Add("cotton_shirt", 1);
            Equip("knife");
            Equip("cotton_shirt");
            RecalcEquip();
            stats.hp = stats.MaxHP;
            stats.sp = stats.MaxSP;
            IsDead = false;
            Sitting = false;
            ClearActions();
            transform.position = GameManager.SpawnPoint;
            SetLying(false);
            outfitChosen = false;
            SetOutfit(DefaultOutfit());
        }

        /// <summary>改名字（最多 8 個字，空白的話用「旅人」）</summary>
        public void Rename(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length > 8) name = name.Substring(0, 8);
            stats.charName = name == "" ? CharacterStats.DefaultName : name;
        }

        public void ApplySave(SaveData d)
        {
            Party.Clear();   // 夥伴先離開，等一下照存檔帶回來（第 31 批）
            stats = d.stats;
            if (stats.charName == "Beginner") stats.charName = CharacterStats.DefaultName;   // 以前的存檔是英文的預設名字
            inventory = d.inventory ?? new Inventory();
            QuestManager.Import(d.quests);
            StageProgress.Import(d.stage);
            StoryMode.Import(d.story);   // 新故事走到哪裡（第 28 批）
            skillLevels = SkillDatabase.Upgrade(d.skillLevels);   // 舊存檔的技能比較少：補上新技能，原本的等級不變
            if (StoryMode.On) StorySkills.Import(d.story, this);  // 新故事：招式跟著劇情學（第 30 批）
            FixJob();                                             // 舊存檔沒有職業 = 劍士；技能欄換成這個職業的（PlayerJob.cs）
            JobDatabase.UnlockByStage(skillLevels);               // 闖關：已經打贏的關卡，新職業對應的技能也學會
            RecalcEquip();
            if (StoryMode.On) HeroWeapons.Fit(this);              // 新故事：只拿自己的武器（第 33 批）
            if (stats.hp <= 0) stats.hp = 1;
            IsDead = false;
            Sitting = false;
            ClearActions();
            transform.position = WorldBuilder.ClampToMap(new Vector3(d.px, 0f, d.pz));
            SetLying(false);
            outfitChosen = d.outfitChosen;
            SetOutfit(outfitChosen && !string.IsNullOrEmpty(d.outfit) ? d.outfit : DefaultOutfit());
            if (StoryMode.On) Party.Restore(d.story);
        }

        void ClearActions()
        {
            target = null;
            pickupTarget = null;
            npcTarget = null;
            hasMoveDest = false;
            pendingSkill = -1;
            castSkill = -1;   // 詠唱中斷（SP 還沒扣）
            comboStep = -1;   // 動作模式：連擊、翻滾也一起中斷
            comboQueued = false;
            dodgeT = -1f;
        }

        // ───────────────────────── 主迴圈 ─────────────────────────

        void Update() { acting = this; Tick(); acting = null; }   // acting：電腦控制的人不會讓畫面停頓（PlayerParty.cs，第 31 批）

        void Tick()
        {
            if (cam == null) cam = Camera.main;
            float dt = Time.deltaTime;
            attackTimer -= dt;
            slowT -= dt;
            if (superT > 0f) superT -= dt;
            for (int i = 0; i < skillCd.Length; i++) skillCd[i] -= dt * CdSpeed;   // 疾風之羽等：冷卻跑快一點（PlayerEquip.cs）
            UpdateJob(dt);   // 戰吼、守護之光倒數（PlayerJob.cs）
            KitTick(dt);     // 星魂覺醒、護盾、附魔倒數（PlayerKit.cs）
            movedThisFrame = walked = false; Vector3 was = transform.position;

            if (IsDead) return;
            if (StageManager.Frozen) { StopClick(); ClearActions(); AnimateVisual(dt); return; }   // 標題畫面、魔王登場、過關

            if (Mine && MapTravel.Leading) { }                        // 走出、走進地圖：自己走（第 32 批）
            else if (Mine && !Auto) { UpdateHover(); HandleInput(dt); } else Think(dt);
            if (castSkill >= 0) UpdateCast(dt);   // 詠唱中站著不動
            else if (!InSuper) UpdateAction(dt);
            if (walked) FaceWalk(was, dt);
            UpdateRegen(dt);
            AnimateVisual(dt);
            if (!Mine) return;

            questTimer -= dt;
            if (questTimer <= 0f) { questTimer = 0.25f; QuestManager.CheckReach(transform.position); }
        }

        float questTimer;

        void UpdateHover()
        {
            HoverMonster = null;
            if (GameUI.IsPointerOverUI()) return;
            Monster m; ItemDrop d; NpcShop n; Vector3 g; bool hg;
            if (Pick(out m, out d, out n, out g, out hg)) HoverMonster = m;
        }

        void HandleInput(float dt)
        {
            if (InSuper) return;   // 放大劍技時不能操作
            if (Members.Count > 1 && GameInput.KeyDown(GKey.Tab)) { Party.Next(); return; }   // 換人操作（第 31 批）
            if (GameInput.KeyDown(GKey.Insert)) ToggleSit();
            if (StoryMode.On)      // 新故事：1～3 直接換人、C 專屬能力；招式只從技能欄放（第 33 批）
            {
                for (int k = 0; k < Members.Count && k < 3; k++)
                    if (GameInput.KeyDown(BarKeys[k]) && !Members[k].Mine && !Members[k].IsDead) { Control(Members[k]); return; }
                if (GameInput.KeyDown(GKey.C)) UsePower();
                HandleActionInput(dt);
                return;
            }
            if (GameInput.KeyDown(GKey.F1)) UseSkill(0);
            if (GameInput.KeyDown(GKey.F2)) UseSkill(1);
            if (GameInput.KeyDown(GKey.F3)) UseSkill(2);
            if (GameInput.KeyDown(GKey.F4)) UseItem("red_potion");
            if (GameInput.KeyDown(GKey.F5)) UseItem("orange_potion");
            if (GameInput.KeyDown(GKey.F6)) UseSkill((int)SkillId.FireLance);
            if (GameInput.KeyDown(GKey.F7)) UseSkill((int)SkillId.FrostLance);
            if (GameInput.KeyDown(GKey.F8)) UseSkill((int)SkillId.StormCall);
            if (GameInput.KeyDown(GKey.F9)) UseSkill((int)SkillId.WindCutter);
            if (GameInput.KeyDown(GKey.F10) && !SaveSystem.Adventure) ToggleActionMode();   // 闖關只用動作操作
            HandleSkillBarKeys();   // 數字鍵 1～0：技能列（兩種模式都能用）
            if (ActionMode) { HandleActionInput(dt); return; }

            bool overUI = GameUI.IsPointerOverUI();
            if (overUI) return;

            if (GameInput.LeftDown)
            {
                ClickWorld(false);
                holdTimer = 0.3f;
            }
            else if (GameInput.LeftHeld && target == null && pickupTarget == null && npcTarget == null)
            {
                // 按住左鍵持續移動（拖曳走路）
                holdTimer -= dt;
                if (holdTimer <= 0f)
                {
                    holdTimer = 0.1f;
                    ClickWorld(true);
                }
            }
        }

        bool Pick(out Monster mon, out ItemDrop drop, out NpcShop npc, out Vector3 ground, out bool hasGround)
        {
            mon = null; drop = null; npc = null; ground = Vector3.zero; hasGround = false;
            return cam != null && Pick(cam.ScreenPointToRay(GameInput.MousePosition), out mon, out drop, out npc, out ground, out hasGround);
        }

        bool Pick(Ray ray, out Monster mon, out ItemDrop drop, out NpcShop npc, out Vector3 ground, out bool hasGround)
        {
            mon = null; drop = null; npc = null; ground = Vector3.zero; hasGround = false;
            Physics.SyncTransforms(); // 怪物是用 transform 移動的，查詢前先同步碰撞體位置
            RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                var m = h.collider.GetComponentInParent<Monster>();
                if (m != null)
                {
                    if (!m.IsDead && mon == null) mon = m;
                    continue;
                }
                var it = h.collider.GetComponentInParent<ItemDrop>();
                if (it != null) { if (drop == null) drop = it; continue; }
                var np = h.collider.GetComponentInParent<NpcShop>();
                if (np != null) { if (npc == null) npc = np; continue; }
                if (h.collider.GetComponent<Ground>() != null && !hasGround)
                {
                    ground = h.point;
                    hasGround = true;
                }
            }
            // 室內的地板沒有碰撞體：直接算滑鼠指到地板的哪裡（第 30 批）
            if (!hasGround && Rooms.Here(transform.position) && ray.direction.y < -0.01f)
            {
                ground = ray.GetPoint(-ray.origin.y / ray.direction.y);
                hasGround = true;
            }
            return hits.Length > 0 || hasGround;
        }

        void ClickWorld(bool holdMode)
        {
            Monster m; ItemDrop d; NpcShop n; Vector3 g; bool hg;
            if (!Pick(out m, out d, out n, out g, out hg)) return;

            if (!holdMode)
            {
                if (m != null) { StandUp(); ClearActions(); target = m; return; }
                if (d != null) { StandUp(); ClearActions(); pickupTarget = d; return; }
                if (n != null) { StandUp(); ClearActions(); npcTarget = n; return; }
            }
            if (hg)
            {
                MoveTo(g);
                if (!holdMode) ClickMarker.Show(g);
            }
        }

        public void MoveTo(Vector3 p)
        {
            StandUp();
            ClearActions();
            moveDest = WorldBuilder.ClampToMap(p);
            hasMoveDest = true;
        }

        void UpdateAction(float dt)
        {
            if (Sitting) return;

            if (target != null)
            {
                if (target.IsDead)
                {
                    target = null;
                    pendingSkill = -1;
                }
                else
                {
                    float range = 1.5f + target.data.scale * 0.5f;
                    float d = FlatDist(transform.position, target.transform.position);
                    if (d > range)
                    {
                        StepToward(target.transform.position, dt);
                    }
                    else
                    {
                        Face(target.transform.position);
                        if (attackTimer <= 0f)
                        {
                            if (pendingSkill == (int)SkillId.HeavySlash) DoHeavy();
                            else DoNormalAttack();
                            attackTimer = stats.AttackDelay;
                        }
                    }
                    return;
                }
            }

            if (pickupTarget != null)
            {
                if (FlatDist(transform.position, pickupTarget.transform.position) <= 1.3f)
                {
                    PickUp(pickupTarget);
                    pickupTarget = null;
                }
                else StepToward(pickupTarget.transform.position, dt);
                return;
            }

            if (npcTarget != null)
            {
                if (FlatDist(transform.position, npcTarget.transform.position) <= 2.8f)
                {
                    Face(npcTarget.transform.position);
                    GameUI.Instance.OpenNpc(npcTarget);
                    npcTarget = null;
                }
                else StepToward(npcTarget.transform.position, dt);
                return;
            }

            if (hasMoveDest)
            {
                if (FlatDist(transform.position, moveDest) < 0.05f) hasMoveDest = false;
                else StepToward(moveDest, dt);
            }
        }

        readonly Obstacles.Detour detour = new Obstacles.Detour();
        Vector3 stuckPos;
        float stuckTime, stuckSeen = -1f;

        void StepToward(Vector3 dest, float dt)
        {
            if (Planted) return;      // 出招的前 0.3 秒站穩，不會一邊揮一邊滑（第 31 批）
            Vector3 p = transform.position;
            Vector3 to = dest - p;
            to.y = 0f;
            float step = WalkSpeed * dt;
            Vector3 np = Obstacles.Step(p, new Vector3(dest.x, p.y, dest.z), step, detour);   // 遇到物件會繞過去
            np.y = 0f;
            transform.position = WorldBuilder.ClampToMap(np);
            movedThisFrame = walked = true;      // 臉看哪邊：FaceWalk（第 31 批）

            // 真的過不去（例如被物件圍住）：1.5 秒幾乎沒前進就停下來，不要一直原地踏步
            if (FlatDist(transform.position, stuckPos) > 0.5f || Time.time - stuckSeen > 0.3f) { stuckPos = transform.position; stuckTime = Time.time; }
            stuckSeen = Time.time;
            if (Time.time - stuckTime > 1.5f) { ClearActions(); StopClick(); stuckTime = Time.time; }
        }

        void Face(Vector3 worldPos)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-25f * Time.deltaTime));   // 依時間轉身（60 幀時跟原本一樣快）
        }

        static float FlatDist(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ───────────────────────── 戰鬥 ─────────────────────────

        void DoNormalAttack()
        {
            attackAnim = 0.25f;
            atkKind = HasWeapon ? "slash" : "punch";
            if (HasWeapon && target != null)   // 揮劍時一道淡藍白色的劍光，劃過怪物的位置
            {
                float r = Mathf.Clamp(FlatDist(transform.position, target.transform.position), 1.2f, 2.6f);
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -25f), r, 0.3f, 130f, new Color(0.8f, 0.9f, 1f, 0.75f), 0.25f);
            }
            HitFrom.Basic = true;
                Combat.PlayerHitMonster(this, target, 1f, 0, true, WeaponElement); HitFrom.Basic = false;   // 普攻帶武器的屬性
        }

        void DoHeavy()
        {
            pendingSkill = -1;
            int lv = skillLevels[(int)SkillId.HeavySlash];
            int cost = SkillDatabase.SpCost((int)SkillId.HeavySlash, lv);
            if (stats.sp < cost)
            {
                NotEnoughSp();
                DoNormalAttack();
                return;
            }
            stats.sp -= cost;
            attackAnim = 0.3f;
            atkKind = "heavy";
            // 重斬特效：金色交叉十字劍光，劃過怪物的位置，再加一團爆光
            float br = Mathf.Clamp(FlatDist(transform.position, target.transform.position), 1.2f, 2.6f) + 0.2f;
            SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, 40f), br, 0.55f, 150f, new Color(1f, 0.72f, 0.25f), 0.35f);
            SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -40f), br, 0.55f, 150f, new Color(1f, 0.85f, 0.4f), 0.42f);
            Vector3 hitAt = target.transform.position + Vector3.up * Mathf.Max(0.6f, target.Height * 0.5f);
            SpellVfx.Play(new[] { "Fire_02" }, hitAt, hitAt, 0.3f, 0.8f, 1.6f, new Color(1f, 0.9f, 0.6f), true);
            SkillFx.HeavyImpact(hitAt);
            FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, "重斬!!", new Color(1f, 0.7f, 0.3f));
            Combat.PlayerHitMonster(this, target, 1f + 0.3f * lv, 5 * lv, false);
        }

        public void UseSkill(int i)
        {
            if (IsDead || InSuper || StoryMode.Sheathed()) return;   // 村子裡不拔劍（第 28 批）
            if (!JobDatabase.Allows(stats.job, i))
            {
                GameManager.Log(SkillDatabase.Get(i).name.Split(' ')[0] + "是" + SkillDatabase.Get(i).job + "的技能（到城鎮的練武場換職業）", Color.gray);
                return;
            }
            int lv = skillLevels[i];
            if (lv <= 0) { GameManager.Log("尚未學習這個技能（按 " + (ActionMode ? "K" : "S") + " 開技能視窗配點）", Color.gray); return; }
            if (skillCd[i] > 0f) return;
            int cost = freeCast ? 0 : SkillDatabase.SpCost(i, lv);   // Q、E、R 技能欄不扣 SP（PlayerBattle.cs）
            if (stats.sp < cost) { NotEnoughSp(); return; }
            if (castSkill >= 0) return;                                  // 詠唱中不能用其他技能
            HitFrom.Begin(i);                                            // 這一招會打成哪一種破綻、打中什麼聲音（第 22 批）
            if (SkillDatabase.IsMagic(i)) { StartCast(i); return; }      // 元素魔法：先詠唱，放出時才扣 SP

            switch ((SkillId)i)
            {
                case SkillId.HeavySlash:
                {
                    if (ActionMode) { if (!ActionHeavy(lv, cost)) return; break; }   // 動作模式：馬上往前方重砍
                    Monster t = target != null ? target : HoverMonster;
                    if (t == null || t.IsDead) { GameManager.Log("請先點擊或指向一個目標", Color.gray); return; }
                    StandUp();
                    if (target != t) { ClearActions(); target = t; }
                    pendingSkill = i;
                    attackTimer = Mathf.Min(attackTimer, 0f); // 技能立即施放
                    break;
                }
                case SkillId.FlameBurst:
                {
                    StandUp();
                    stats.sp -= cost;
                    skillCd[i] = 2f;
                    attackAnim = 0.3f;
                    SkillFx.FlameBurst(transform.position);   // 兩圈火焰衝擊波、火星、閃光、震動
                    // 特效：旋轉攻擊動作＋繞身一圈的橘紅色旋風劍光；火焰是 PowerFx 的氣場，從腳下往外燒（範圍 4 公尺）
                    atkKind = "spin";
                    SlashVfx.Play(transform.position + Vector3.up * 0.9f, transform.rotation, 3.2f, 1.1f, 340f, new Color(1f, 0.5f, 0.15f), 0.45f);
                    var list = new List<Monster>(Monster.All);
                    foreach (var m in list)
                    {
                        if (m == null || m.IsDead) continue;
                        if (FlatDist(m.transform.position, transform.position) <= 4f)
                        {
                            if (Kit != null) Combat.PlayerActionHit(this, m, HeroKits.Mult(i, lv), Element.Fire);   // 新故事：燒得到就有傷害，不會落空
                            else Combat.PlayerHitMonster(this, m, 1f + 0.2f * lv, 20, false, Element.Fire);
                        }
                    }
                    if (Kit != null) Enchant(12f);      // 新故事：火留在劍上
                    break;
                }
                case SkillId.Heal:
                {
                    stats.sp -= cost;
                    skillCd[i] = 1f;
                    int amount = Mathf.FloorToInt((stats.baseLevel + stats.intel) / 8f + 1) * (4 + 8 * lv);
                    var who = Party.Weakest(this, 12f);         // 有夥伴的時候：治療傷得最重的那個人（第 31 批）
                    KitBegin(i);
                    if (Kit != null) Mend(who, amount); else who.HealHp(amount);
                    if (who != this) PowerFx.Bolt(ChestPos, who.ChestPos, 0.25f, PaleStar, 0.4f);
                    SkillFx.Heal(who.transform.position);   // 綠圈、往上飄的光點、柔和綠光
                    break;
                }
                default:
                    if (!UseSwordSkill(i, lv, cost)) return;   // 劍士新技能（PlayerSkills.cs）
                    break;
            }
            SkillSound.Cast(i);
            QuestManager.Notify("use", QuestManager.SkillKey(i));
        }

        void NotEnoughSp()
        {
            FloatingText.Spawn(HeadPos, "SP 不足", new Color(0.5f, 0.7f, 1f));
        }

        // ── 魔法詠唱 ──

        /// <summary>開始詠唱。目標：目前的目標 → 滑鼠指著的怪 → 施法距離內最近的怪</summary>
        void StartCast(int i)
        {
            Monster t = target != null && !target.IsDead ? target : HoverMonster;
            if (t == null || t.IsDead || (freeCast && FlatDist(t.transform.position, transform.position) > SkillDatabase.MagicRange)) t = NearestMonster(SkillDatabase.MagicRange);
            if (t == null) { if (Mine && !freeCast) GameManager.Log("施法距離內沒有目標", Color.gray); return; }
            if (FlatDist(t.transform.position, transform.position) > SkillDatabase.MagicRange)
            {
                GameManager.Log("距離太遠，請靠近到 " + SkillDatabase.MagicRange.ToString("0") + " 公尺內", Color.gray);
                return;
            }
            StandUp();
            ClearActions();
            castSkill = i;
            castFree = freeCast;
            castTarget = t;
            castTotal = castTimer = SkillDatabase.Get(i).castTime * CastTimeMult;   // 黑魔法師 −20%（PlayerJob.cs）
            Face(t.transform.position);
            Magic.BeginCast(this, i);
        }

        /// <summary>詠唱中：面向目標；時間到才扣 SP、開始冷卻、放出魔法</summary>
        void UpdateCast(float dt)
        {
            if (castTarget == null || castTarget.IsDead)
            {
                castSkill = -1;
                GameManager.Log("目標不見了，詠唱中斷", Color.gray);
                return;
            }
            Face(castTarget.transform.position);
            castTimer -= dt;
            if (castTimer > 0f) return;

            int i = castSkill, lv = skillLevels[i];
            castSkill = -1;
            int cost = castFree ? 0 : SkillDatabase.SpCost(i, lv);
            if (stats.sp < cost) { NotEnoughSp(); return; }   // 詠唱途中 SP 被用掉了
            stats.sp -= cost;
            skillCd[i] = castFree ? SlotCooldown(i) : SkillDatabase.Get(i).cooldown;
            if (castFree) SpendUlt(i);   // 魔法師奧義：詠唱完才用掉集氣
            attackAnim = 0.3f;
            SkillSound.Cast(i);
            HitFrom.Begin(i);
            KitBegin(i);
            Magic.Release(this, i, lv, castTarget);
            QuestManager.Notify("use", QuestManager.SkillKey(i));
        }

        Monster NearestMonster(float maxDist)
        {
            Monster best = null;
            float bestD = maxDist;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                float d = FlatDist(m.transform.position, transform.position);
                if (d <= bestD) { bestD = d; best = m; }
            }
            return best;
        }

        /// <summary>正在打玩家的電腦訓練家（打倒時才知道是誰）</summary>
        [System.NonSerialized] public Trainer lastTrainer;

        public void TakeDamage(int dmg)
        {
            if (IsDead) return;
            if (MatchManager.Active && !MatchManager.Instance.OnPlayerHurt()) return;   // 比賽結束後不再受傷
            if (StageManager.Active && !StageManager.Instance.OnPlayerHurt(ref dmg)) return;
            StandUp();
            dmg = JobDamageTaken(dmg);   // 白魔法師、守護之光、戰吼減傷（PlayerJob.cs）
            if (!Mine) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * Party.AllyHurt));   // 電腦控制的人比較耐打（第 31 批）
            dmg = Absorb(dmg);          // 護盾先擋（PlayerKit.cs）
            if (dmg <= 0) { GameAudio.SfxAt("sk_shieldhit", transform.position, 0.7f); return; }
            stats.hp -= dmg;
            HurtFeel(dmg);   // 震動、紅邊、聲音（PlayerFeel.cs）
            hurtTimer = 0.3f;
            if (UsingCustom && !customDs.PlayingOneShot) customDs.Play("hurt", 0.45f);
            if (anim3d != null && attackAnim <= 0f && walkHold <= 0f && !Dodging) anim3d.Flinch();   // 攻擊、跑步、翻滾中不打斷，只有上半身會往後折（HitFlinch）
            FloatingText.Spawn(HeadPos, dmg.ToString(), Combat.DmgToPlayer);
            if (stats.hp <= 0) Die();
        }

        void Die()
        {
            stats.hp = 0;
            IsDead = true;
            ClearActions();
            long loss = MatchManager.Active || StageManager.Active || StoryMode.On ? 0 : stats.ExpToNext / 100;   // 競技場、關卡裡倒下不扣經驗值
            if (MatchManager.Active) MatchManager.Instance.OnPlayerDown(lastTrainer);
            stats.baseExp = System.Math.Max(0, stats.baseExp - loss);
            SetLying(true);
            visual.localPosition = UsingCustom ? Vector3.zero : new Vector3(0.5f, 0.15f, 0f);
            if (UsingCustom) customDs.action = "dead";
            if (anim3d != null) anim3d.Die();
            Party.Down(this);   // 還有人站著就換成操作他（第 31 批）
            if (loss > 0) GameManager.Log("你已經死亡了……（損失 " + loss + " 經驗值）", new Color(1f, 0.4f, 0.4f));
        }

        public void Respawn()
        {
            IsDead = false;
            stats.hp = Mathf.Max(1, stats.MaxHP / 2);
            stats.sp = Mathf.Max(stats.sp, stats.MaxSP / 2);
            ClearActions();
            transform.position = StoryMode.HomeAt;
            SetLying(false);
            visual.localPosition = Vector3.zero;
            if (anim3d != null) anim3d.Restart();
            foreach (var o in Members) if (o != this && o.IsDead) o.GetUp(0.5f);   // 夥伴也一起醒來（第 31 批）
            Party.Gather();
            if (MatchManager.Active)   // 競技場：滿血回到自己的基地
            {
                stats.hp = stats.MaxHP;
                transform.position = MatchManager.BasePos(MatchManager.Blue);
                return;
            }
            GameManager.Log(StoryMode.On ? "有人把你揹回了旅店。" : "你在儲存點復活了。", new Color(0.6f, 1f, 0.6f));
            // 儲存點在微風湖畔（新故事：星落村的旅店門口）：在其他地圖復活時換回去
            if (MapRegistry.Current != null && MapRegistry.Current.id != StoryMode.Home)
                MapTravel.Go(StoryMode.Home, StoryMode.HomeAt);
        }

        public void OnMonsterKilled(Monster m)
        {
            if (target == m) { target = null; pendingSkill = -1; }
            OnBattleKill(m);
            if (Alen) GainSoul(5f);
            long exp = StoryPace.Scale(ExpBonus(m.data.exp));   // 學者眼鏡等：經驗加成（PlayerEquip.cs）；新故事照劇情進度調整
            StorySkills.Killed();
            GameManager.Log("擊敗了 " + m.data.name + "，獲得 " + exp + " 經驗值", new Color(0.7f, 0.9f, 1f));
            GainExp(exp);
            QuestManager.Notify("kill", m.data.id);
        }

        /// <summary>加經驗值，升級時顯示特效與訊息（打怪、任務獎勵共用）</summary>
        public void GainExp(long exp)
        {
            int lv = stats.AddExp(exp);
            Party.Sync(this);   // 夥伴的等級跟著一起升（第 31 批）
            if (lv > 0) foreach (var p in Members) HeroWeapons.Refresh(p);
            if (lv > 0)
            {
                FloatingText.Spawn(HeadPos + Vector3.up * 0.5f, "LEVEL UP!", CombatLevelColor, true);
                GameAudio.Sfx("levelup");
                Effect.Pulse(transform.position, CombatLevelColor, 2.5f, 0.8f, false);
                GameManager.Log("★ 等級提升！現在是 Lv " + stats.baseLevel + "（獲得能力點數與技能點數）", CombatLevelColor);
            }
        }

        static readonly Color CombatLevelColor = new Color(1f, 0.9f, 0.3f);

        // ───────────────────────── 道具/裝備 ─────────────────────────

        void PickUp(ItemDrop d)
        {
            var data = ItemDatabase.Get(d.itemId);
            inventory.Add(d.itemId, d.count);
            GameAudio.Sfx("pickup");
            GameManager.Log("獲得 " + (data != null ? data.name : d.itemId) + " x" + d.count, new Color(0.9f, 0.9f, 0.6f));
            Destroy(d.gameObject);
        }

        public void UseItem(string id)
        {
            if (IsDead) return;
            var d = ItemDatabase.Get(id);
            if (d == null || d.type != ItemType.Consumable) return;
            if (!inventory.Remove(id, 1))
            {
                GameManager.Log("沒有 " + d.name + " 了", Color.gray);
                return;
            }
            QuestManager.Notify("use", id);
            GameAudio.Sfx("potion");
            if (d.healHp > 0) HealHp(HealOf(d));
            if (d.healSp > 0)
            {
                stats.sp = Mathf.Min(stats.MaxSP, stats.sp + d.healSp);
                FloatingText.Spawn(HeadPos, "+" + d.healSp, new Color(0.5f, 0.7f, 1f));
            }
        }

        void HealHp(int amount)
        {
            stats.hp = Mathf.Min(stats.MaxHP, stats.hp + amount);
            FloatingText.Spawn(HeadPos, "+" + amount, Combat.HealColor);
        }

        /// <summary>裝上背包裡的裝備（武器、衣服、鞋子），原本那件放回背包；等級不夠、職業不對就裝不上</summary>
        public bool Equip(string id)
        {
            var d = ItemDatabase.Get(id);
            if (!EquipDatabase.IsEquip(d)) return false;
            string why = EquipDatabase.Why(d, stats);
            if (why != null)
            {
                GameManager.Log("不能裝備「" + d.name + "」：" + why, new Color(1f, 0.6f, 0.5f));
                return false;
            }
            GameAudio.Sfx("equip");
            return EquipAt(id, SlotFor(d));   // 飾品先放空的那格（PlayerEquip.cs）
        }

        public void Unequip(bool weapon) { Unequip(weapon ? ItemType.Weapon : ItemType.Armor); }

        /// <summary>卸下這一格，放回背包</summary>
        public void Unequip(ItemType type)
        {
            UnequipAt(SlotIndex(type));
        }

        public void RecalcEquip()
        {
            var w = ItemDatabase.Get(inventory.weaponId);
            ApplyEquipStats();   // 三格裝備的數值（PlayerEquip.cs）
            HeroWeapons.Refresh(this);      // 專屬武器的招式（第 33 批）
            stats.Clamp();
            if (weaponVis != null)
            {
                weaponVis.gameObject.SetActive(w != null && !UsingCustom && !Using3D);   // 3D 人物拿 3D 劍，不顯示 2D 武器圖
                if (w != null) weaponSprite.color = Color.Lerp(Color.white, w.color, 0.35f);
            }
            if (Using3D && bodySprite != null) SetOutfit3D(outfit);   // 換衣服可能要換模型（第 4 批）；SetOutfit3D 裡也會重放武器、重新染色
            else RefreshWeapon3D();
        }

        public void OnStatsChanged() { stats.Clamp(); }

        // ───────────────────────── 坐下/回復 ─────────────────────────

        // ── 給介面按鈕用 ──
        public float SkillCooldown(int i) { return skillCd[i]; }
        public void ToggleSitPublic() { if (!IsDead) ToggleSit(); }

        /// <summary>自動攻擊最近的怪物（介面上的「攻擊」大按鈕）</summary>
        public void AttackNearest()
        {
            if (IsDead) return;
            if (ActionMode) { ActionAttack(false); return; }
            if (target != null && !target.IsDead) return;
            Monster best = null;
            float bestD = 15f;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                float d = FlatDist(m.transform.position, transform.position);
                if (d < bestD) { bestD = d; best = m; }
            }
            if (best == null) { GameManager.Log("附近沒有可以攻擊的目標", Color.gray); return; }
            StandUp();
            ClearActions();
            target = best;
        }

        void ToggleSit()
        {
            if (Sitting) { StandUp(); return; }
            ClearActions();
            Sitting = true;
            visual.localScale = new Vector3(1f, 0.6f, 1f);
        }

        void StandUp()
        {
            if (!Sitting) return;
            Sitting = false;
            visual.localScale = Vector3.one;
        }

        void UpdateRegen(float dt)
        {
            float speed = Sitting ? 2f : 1f;
            hpRegenTimer += dt * speed;
            spRegenTimer += dt * speed;
            if (hpRegenTimer >= 6f)
            {
                hpRegenTimer = 0f;
                if (stats.hp < stats.MaxHP)
                    stats.hp = Mathf.Min(stats.MaxHP, stats.hp + Mathf.Max(1, stats.MaxHP / 100 + stats.vit / 5));
            }
            if (spRegenTimer >= 8f)
            {
                spRegenTimer = 0f;
                if (stats.sp < stats.MaxSP)
                    stats.sp = Mathf.Min(stats.MaxSP, stats.sp + 1 + stats.MaxSP / 100 + stats.intel / 6);
            }
        }

        // ───────────────────────── 外觀 ─────────────────────────

        // 2D 紙片人
        SpriteRenderer bodySprite, weaponSprite;
        Sprite[] frames;
        Billboard billboard;
        float weaponAngle = -35f;

        /// <summary>目前的職業外觀（純外觀，會存檔）</summary>
        public string outfit = "beginner";
        public bool outfitChosen;

        /// <summary>預設外觀：有內建/外部角色素材時用第一套素材，否則用見習旅人</summary>
        public static string DefaultOutfit()
        {
            ArtLibrary.Outfits(out var ids, out var names);
            // 預設用有連續動作的藍帽見習旅人；沒有的話用第一套素材角色，再沒有才用程式畫的見習旅人
            if (System.Array.IndexOf(ids, "custom:beginner_action") >= 0) return "custom:beginner_action";
            foreach (var id in ids) if (id.StartsWith("custom:")) return id;
            return "beginner";
        }

        // 外部素材（Art/Characters/資料夾）
        DirectionalSprite customDs;
        Transform flipT;
        float hurtTimer;
        bool customAttackStarted;
        float walkHold;
        bool UsingCustom => customDs != null && customDs.enabled;

        // Meshy 3D 人物（有模型時取代 2D 紙片人）
        Transform model3d;
        MonsterAnim anim3d;
        bool Using3D => model3d != null;
        Transform sword3d;            // 3D 人物手上的武器（弓在左手）
        /// <summary>目前的 3D 人物模型、名稱、手上的武器（測試用）</summary>
        public Transform Model3D => model3d;
        public string Model3DName => model3d != null ? model3d.name : null;
        public Transform Weapon3D => sword3d;
        Transform head3d;             // 3D 人物頭上的頭飾（第 5 批）
        public Transform Head3D => head3d;
        string atkKind = "punch";     // 這次攻擊要播的動作：punch 揮拳、slash 揮劍、heavy 重斬、spin 炎爆斬

        bool HasWeapon => ItemDatabase.Get(inventory.weaponId) != null;
        Vector3 ChestPos => transform.position + Vector3.up * (CharacterModels.Height * 0.42f);

        /// <summary>3D 人物手上的武器：有裝武器就放一把（模型、長度依武器，弓在左手），沒有就拿掉；然後重新染色、開關光暈</summary>
        void RefreshWeapon3D()
        {
            if (sword3d != null) { Destroy(sword3d.gameObject); sword3d = null; }
            if (head3d != null) { Destroy(head3d.gameObject); head3d = null; }
            if (model3d == null) { UltimateAura.Set(transform, false, null, 0f); WeaponFx.Set(this, null, null); return; }
            foreach (var grip in model3d.GetComponents<WeaponGrip>()) grip.Release();   // 先放開兩隻手；有武器的話 AttachWeapon 會再握住
            if (HasWeapon) sword3d = CharacterModels.AttachWeapon(model3d, inventory.weaponId);   // 第 4 批：每個職業都拿（弓、法杖、斧頭有模型了）
            head3d = HeadgearLook.Attach(model3d, OutfitLook.WeaponOnly ? null : inventory.headId);   // 第 5 批：頭飾戴在頭上；第 6 批：只有武器變裝時不顯示（給 null 會換回完整的頭）
            ApplyLook();
        }

        /// <summary>第 4 批：衣服的顏色染在人物上、武器淡淡染武器的顏色；身上有終極裝備加金色光暈（OutfitLook.cs、UltimateAura.cs）</summary>
        void ApplyLook()
        {
            OutfitLook.Tint(model3d, OutfitLook.WeaponOnly ? Color.white : OutfitLook.TintOf(inventory.armorId, OutfitLook.BodyTint));   // 第 6 批：衣服不染色
            if (sword3d != null) OutfitLook.Tint(sword3d, HeroWeapons.Get(inventory.weaponId) != null ? CharacterModels.Dye(inventory.weaponId) : OutfitLook.TintOf(inventory.weaponId, OutfitLook.WeaponTint));      // 專屬武器自己的顏色（第 33 批）
            if (head3d != null) OutfitLook.Tint(head3d, OutfitLook.TintOf(inventory.headId, OutfitLook.HeadTint));   // 一般頭飾 12 件共用一個模型，靠顏色分
            bool ultWeapon = sword3d != null && OutfitLook.IsUltimate(inventory.weaponId);
            bool ultBody = !OutfitLook.WeaponOnly && (ultWeapon || OutfitLook.IsUltimate(inventory.armorId) || OutfitLook.IsUltimate(inventory.shoesId) || OutfitLook.IsUltimate(inventory.headId));   // 第 6 批：身上沒有光暈，只有終極武器冒光點
            UltimateAura.Set(transform, ultBody, ultWeapon ? sword3d : null, CharacterModels.WeaponLength(inventory.weaponId));
            WeaponFx.Set(this, sword3d, inventory.weaponId);      // 專屬武器的特效（第 33 批）
        }

        /// <summary>模型有這個動作就播它，沒有就依序改用其他攻擊動作</summary>
        string AttackClip(string kind)
        {
            string[] order = kind == "punch" ? new[] { "punch", "slash", "cast", "shoot", "attack" }
                           : kind == "slash" ? new[] { "slash", "punch", "cast", "shoot", "attack" }
                           : new[] { kind, "slash", "punch", "cast", "shoot", "attack" };
            foreach (var k in order) if (anim3d.Has(k)) return k;
            return kind;
        }

        /// <summary>有這個外觀的 3D 模型就換成 3D（藏起紙片和武器圖），回傳 true；沒有就拆掉舊的 3D 模型、回傳 false</summary>
        bool SetOutfit3D(string id)
        {
            if (id == null || (!id.StartsWith("custom:") && System.Array.IndexOf(SpriteFactory.OutfitIds, id) < 0)) id = "beginner";
            string chr = OutfitLook.WeaponOnly
                ? CharacterModels.ForPlayer(outfitChosen ? id : JobDatabase.Outfits[stats.job])                    // 第 6 批：人物固定是職業的造型（自己在選單選過外觀就照選的）；第 7 批：Q 版新人物
                : OutfitLook.ArmorModel(inventory.armorId, stats.job) ?? CharacterModels.ForOutfit(id);           // 第 4 批：穿的衣服決定模型，沒穿維持原本的外觀
            if (model3d != null && model3d.name != chr) { Destroy(model3d.gameObject); model3d = null; anim3d = null; }
            if (chr != null && model3d == null)
            {
                model3d = CharacterModels.Spawn(chr, transform, CharacterModels.Height);
                anim3d = model3d != null ? model3d.GetComponent<MonsterAnim>() : null;
                TunePlayerAnim(chr);
                RunPose.Attach(model3d);   // 跑步時往前傾（第 14 批）
                TalkPose.Attach(model3d, memberId != null ? stats.charName : "旅人");   // 說話時的動作（第 19 批）
            }
            bodySprite.enabled = model3d == null;
            if (model3d == null) return false;
            outfit = id;
            customDs.enabled = false;
            weaponVis.gameObject.SetActive(false);
            RefreshWeapon3D();
            SetLying(false);
            if (IsDead && anim3d != null) anim3d.Die();
            return true;
        }

        /// <summary>
        /// 主角動作微調：跑步動作播放速度 ＝ 移動速度 ÷ 動作本來的前進速度（4.8 ÷ 5.0 ≈ 0.96 倍，每分鐘約 181 步，腳踩地不滑）；
        /// 待機只播安靜站著那段：改在 CharacterModels.Spawn 設，每個人物（劍士、各職業、NPC）都一樣（第 5 批）
        /// </summary>
        void TunePlayerAnim(string chr)
        {
            if (anim3d == null) return;
            anim3d.SetLoopSpeed("run", RunSpeed / RunAnimSpeed);   // 穿了加速的鞋子，跑步動作也跟著快
        }

        void Animate3D(float dt)
        {
            if (hurtTimer > 0f) hurtTimer -= dt;
            if (anim3d == null) return;
            model3d.localRotation = Quaternion.Euler(Dodging && !anim3d.Has("roll") ? 20f : 0f, 0f, 0f);   // 還沒有翻滾動作：翻滾時身體前傾
            if (attackAnim > 0f)
            {
                // 攻擊開始的那一幀：揮拳／揮劍／技能動作播一次（比攻擊間隔長就加快；技能最長 0.8 秒，比較有力）
                if (!customAttackStarted)
                {
                    bool skill = atkKind == "heavy" || atkKind == "spin";
                    float len = attackClipTime > 0f ? attackClipTime : skill ? 0.8f : Mathf.Max(0.3f, stats.AttackDelay * 0.95f);
                    attackClipTime = 0f;
                    string clip = AttackClip(atkKind);
                    Vector2[] warp = SwingWarp(atkKind);   // 大劍連擊：慢慢舉劍 → 一瞬間揮下 → 放慢收勢（SwordSwing.cs）
                    Vector2 seg = SwingRange(clip);   // 只播揮刀那一段（去掉前後很長的站姿），不用壓縮得那麼快
                    if (warp != null && anim3d.Has(clip)) anim3d.OnceWarp(clip, warp);
                    else if (seg.y > 0f) anim3d.OnceRange(clip, seg.x, seg.y, len);
                    else anim3d.Once(clip, len);
                    customAttackStarted = true; swingAt = Time.time;
                }
                attackAnim -= dt;
                if (walked && comboStep < 0) attackAnim = 0f;
            }
            else customAttackStarted = false;
            if (walked && comboStep < 0 && attackAnim <= 0f) anim3d.Stop();      // 開始走了就換成跑步的腳，不會維持收劍的姿勢滑出去（第 31 批）
            // 停下不到 0.12 秒仍算在跑：追怪時走走停停，跑步動作才不會一直重播
            walkHold = movedThisFrame ? 0.12f : walkHold - dt;
            if (!IsDead) anim3d.Loop(Sitting ? "sit" : walkHold > 0f ? "run" : "idle");
            UpdateSwordTrail();   // 揮劍時的刀光拖影（SwordSwing.cs）
            UpdateHop();          // 跳起來劈下（BladeCombo.cs）
        }

        void BuildVisual()
        {
            Transform flip;
            bodySprite = Billboard.Create(transform, null, out visual, out flip);
            billboard = visual.GetComponent<Billboard>();
            flipT = flip;
            customDs = bodySprite.gameObject.AddComponent<DirectionalSprite>();
            customDs.sr = bodySprite;
            customDs.owner = transform;
            customDs.enabled = false;

            var w = new GameObject("Weapon");
            w.transform.SetParent(flip, false);
            w.transform.localPosition = SpriteFactory.HandPos;
            weaponSprite = w.AddComponent<SpriteRenderer>();
            weaponSprite.sortingOrder = 1;
            weaponVis = w.transform;

            BlobShadow.Attach(transform, 1.1f);
            SetOutfit(outfit);
        }

        public void SetOutfit(string id)
        {
            if (SetOutfit3D(id)) return;   // 有 Meshy 3D 人物就用 3D
            // 自訂素材：Art/Characters/<資料夾>
            if (id != null && id.StartsWith("custom:"))
            {
                var set = ArtLibrary.Load("Characters", id.Substring(7));
                if (set != null)
                {
                    outfit = id;
                    customDs.set = set;
                    customDs.enabled = true;
                    billboard.flipRoot = null;
                    flipT.localScale = Vector3.one;
                    weaponVis.gameObject.SetActive(false);
                    SetLying(IsDead);
                    return;
                }
                id = "beginner";
            }
            customDs.enabled = false;
            bodySprite.flipX = false;
            billboard.flipRoot = flipT;
            weaponVis.gameObject.SetActive(ItemDatabase.Get(inventory.weaponId) != null);

            if (System.Array.IndexOf(SpriteFactory.OutfitIds, id) < 0) id = "beginner";
            outfit = id;
            var look = SpriteFactory.Outfit(id);
            frames = SpriteFactory.Human("player_" + id, look);
            bodySprite.sprite = frames[0];
            weaponSprite.sprite = SpriteFactory.Weapon(look.weapon);
            weaponAngle = SpriteFactory.WeaponAngle(look.weapon);
            weaponVis.localRotation = Quaternion.Euler(0f, 0f, weaponAngle);
        }

        void SetLying(bool lying)
        {
            // 自訂素材有自己的 dead 動作，不用把圖轉倒
            if (billboard != null) billboard.roll = lying && !UsingCustom ? 90f : 0f;
        }

        void AnimateVisual(float dt)
        {
            if (Using3D) { Animate3D(dt); return; }
            if (UsingCustom)
            {
                if (hurtTimer > 0f) hurtTimer -= dt;
                if (attackAnim > 0f)
                {
                    // 攻擊開始的那一幀：整段攻擊動作播一次（最長不超過攻擊間隔，攻速快時自動加快）
                    if (!customAttackStarted) { customDs.Play("attack", Mathf.Max(0.3f, stats.AttackDelay * 0.95f)); customAttackStarted = true; }
                    attackAnim -= dt;
                }
                else customAttackStarted = false;
                // 停下不到 0.12 秒仍算在走路：追怪時走走停停，走路動畫才不會一直從第一格重播
                walkHold = movedThisFrame ? 0.12f : walkHold - dt;
                customDs.action = IsDead ? "dead" : Sitting ? "sit" : walkHold > 0f ? "walk" : "idle";
                visual.localPosition = Vector3.zero;
                visual.localScale = Vector3.one;
                return;
            }
            if (IsDead) return;
            int dir = billboard != null && billboard.FacingAway ? 2 : 0;
            if (weaponSprite != null) weaponSprite.sortingOrder = dir == 2 ? -1 : 1;
            if (Sitting) { bodySprite.sprite = frames[dir]; return; }
            Vector3 pos = Vector3.zero;
            int frame = 0;
            if (movedThisFrame)
            {
                walkAnim += dt * 14f;
                pos.y = Mathf.Abs(Mathf.Sin(walkAnim)) * 0.1f;
                frame = Mathf.Sin(walkAnim) > 0f ? 1 : 0;
            }
            float swing = 0f;
            if (attackAnim > 0f)
            {
                attackAnim -= dt;
                float k = Mathf.Sin(Mathf.Clamp01(attackAnim / 0.25f) * Mathf.PI);
                pos.z = k * 0.35f;
                swing = k;
            }
            bodySprite.sprite = frames[dir + frame];
            if (weaponVis != null) weaponVis.localRotation = Quaternion.Euler(0f, 0f, weaponAngle - swing * 75f);
            visual.localPosition = pos;
        }
    }
}
