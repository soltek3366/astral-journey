using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 隊伍裡的每一個人都是一個完整的 PlayerController（第 31 批）：Instance = 正在操作的那一個，其他人走這裡的電腦控制。
    /// 會跟著走、打正在追過來的敵人、躲開紅圈、幫血少的人治療、把倒下的人扶起來。
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>場上的所有人（舊版十關只有一個）；第一個是艾倫</summary>
        public static readonly List<PlayerController> Members = new List<PlayerController>();
        /// <summary>夥伴的代號；null = 艾倫</summary>
        [System.NonSerialized] public string memberId;
        /// <summary>現在是玩家在操作</summary>
        public bool Mine { get { return Instance == this; } }

        /// <summary>自動測試用：正在操作的人也交給電腦</summary>
        public static bool Auto;

        static PlayerController acting;
        /// <summary>這一幀正在算電腦控制的人：畫面不停頓、不震動</summary>
        public static bool Quiet { get { return acting != null && !acting.Mine; } }

        /// <summary>莉雅的魔法是藍白色的星光，其他人是金色的光</summary>
        public bool StarLight { get { return memberId == "liya"; } }
        public static readonly Color Star = new Color(0.55f, 0.80f, 1f), PaleStar = new Color(0.90f, 0.97f, 1f);

        // ───────────────────────── 換人 ─────────────────────────

        /// <summary>改成操作 p。forced = 就算倒下了也換（讀檔用）</summary>
        public static void Control(PlayerController p, bool forced = false)
        {
            var old = Instance;
            if (p == null || p == old || (p.IsDead && !forced)) return;
            if (old != null)
            {
                old.InteractHint = null; old.HoverMonster = null; old.BattleTarget = null;
                old.aimSlot = -1; old.kept = Kept.None; old.recallT = -1f; old.comboQueued = false;
                old.StopClick(); old.hasMoveDest = false;
                if (old.guide != null) { old.guide.HideAim(); old.guide.Lock(null); old.guide.Recall(-1f); }
                p.stats.coins = old.stats.coins;           // 錢只有一份，跟著操作的人
            }
            Instance = p;
            p.StopClick(); p.StandUp(); p.comboQueued = false; p.hasMoveDest = false;
            ResetSlots();
            var cam = CameraController.Instance;
            if (cam != null) cam.target = p.transform;
        }

        /// <summary>演出用：馬上轉過去（第 31 批）</summary>
        public void Turn(Vector3 to) { FaceNow(to); }
        /// <summary>演出用：揮一下劍，i = 第幾下</summary>
        public void ShowSwing(int i)
        {
            if (anim3d != null) anim3d.Once(i % 2 == 1 && anim3d.Has("slash2") ? "slash2" : "attack", 0.55f);
            Vector3 at = transform.position + Vector3.up * 1.15f + transform.forward * 0.5f;
            SlashVfx.Play(at, transform.rotation * Quaternion.Euler(i == 2 ? 70f : 14f, 0f, i % 2 == 0 ? 28f : -152f), 2.0f, 0.62f, 200f, new Color(1f, 0.80f, 0.38f), 0.34f);
            SkillFx.Burst(at + transform.forward * 1.1f, i == 1 ? new Color(1f, 0.62f, 0.78f) : new Color(1f, 0.86f, 0.52f), 26, 3.2f, 0.16f, 1.1f, 0.1f, true);
            GameAudio.Sfx("swing", 0.8f);
        }

        /// <summary>變成這個夥伴</summary>
        public void BeMember(MemberDef d, MemberSave s)
        {
            memberId = d.id;
            stats = s.stats; inventory = s.inventory; skillLevels = s.skillLevels;
            stats.EnsureBuilds();
            stats.job = (int)d.job; stats.jobName = d.title; stats.charName = d.name;
            HeroWeapons.Fit(this);          // 只拿自己的武器（第 33 批）
            RecalcEquip();
            outfitChosen = false;
            SetOutfit(JobDatabase.Outfits[stats.job]);
        }

        /// <summary>能力點照職業建議的比例分配</summary>
        public static void Spread(CharacterStats s, int budget)
        {
            var b = new JobBuild();
            Best(b, budget, s.job);
            s.str = b.str; s.agi = b.agi; s.vit = b.vit; s.intel = b.intel; s.dex = b.dex; s.luk = b.luk; s.statPoints = b.statPoints;
            s.hp = Mathf.Min(s.hp, s.MaxHP);
        }

        /// <summary>站起來，血量剩 part</summary>
        public void GetUp(float part)
        {
            if (!IsDead) return;
            IsDead = false;
            stats.hp = Mathf.Max(1, Mathf.RoundToInt(stats.MaxHP * part));
            ClearActions(); StopClick();
            SetLying(false);
            visual.localPosition = Vector3.zero;
            if (anim3d != null) anim3d.Restart();
            SkillFx.Heal(transform.position);
            FloatingText.Spawn(HeadPos, "站起來了", Combat.HealColor);
        }

        // ───────────────────────── 電腦控制 ─────────────────────────

        Monster enemy;
        float thinkT, castGap, kiteT, kiteWait;
        bool following;
        /// <summary>電腦控制的時候正在打誰（測試用）</summary>
        public Monster Foe { get { return enemy; } }

        /// <summary>電腦控制的人每一幀（代替 HandleInput）</summary>
        void Think(float dt)
        {
            if (dodgeCdT > 0f) dodgeCdT -= dt;
            AddUlt(UltPerSecond * dt);
            UpdatePush(dt);
            thinkT -= dt; castGap -= dt; kiteT -= dt; kiteWait -= dt;
            if (InSuper) return;
            if (Dodging) { UpdateDodge(dt); return; }

            var lead = Instance;
            if (lead == null) return;
            Vector3 me = transform.position, at = lead.transform.position;
            float far = FlatDist(me, at);
            if (Rooms.Here(me) != Rooms.Here(at) || far > 24f) { ClearActions(); Party.Beside(this); return; }

            Vector3 away;
            if (Danger(out away)) { Escape(away, dt); return; }
            if (comboStep < 0 && !Casting && AtEdge()) { if (enemy != null && !enemy.IsDead) Face(enemy.transform.position); return; }      // 剛逃出來：站在圈外等它過去
            if (comboStep >= 0) { clickMon = null; UpdateCombo(dt); return; }      // 打完這一下就停：重新想一次要不要治療、放招式，不會一直普攻（第 33 批）
            comboIdle += dt;
            if (Casting) return;

            bool calm = StoryMode.Peaceful || Rooms.Here(me);
            if (thinkT <= 0f) { thinkT = 0.3f; enemy = calm ? null : PickFoe(lead); KitThink(); }
            if (enemy != null && (enemy.IsDead || !Monster.All.Contains(enemy))) enemy = null;

            if (!calm && Care(dt)) return;
            if (enemy != null && far < 14f && Fight(dt)) return;
            clickMon = null;
            Follow(lead, far, dt);
        }

        /// <summary>要打誰：操作的人正在打的優先，其次是已經追過來的裡面最近的；沒有惹到的不會主動去打</summary>
        Monster PickFoe(PlayerController lead)
        {
            Monster best = null; float bestD = 1e9f;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead || (!m.Chasing && m.boss == null) || FlatDist(m.transform.position, lead.transform.position) > 15f) continue;
                float d = FlatDist(m.transform.position, transform.position) - (m == lead.comboTarget ? 4f : 0f) - (m == enemy ? 1.5f : 0f);
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        /// <summary>站在紅圈裡，而且已經亮了一下子（反應時間）：回傳往哪邊跑</summary>
        bool Danger(out Vector3 away)
        {
            away = Vector3.zero;
            foreach (var w in AttackWarn.All)
            {
                if (w == null || w.Left < -0.02f || w.Shown < 0.22f) continue;
                Vector3 d = Flat(transform.position - w.transform.position);
                if (d.magnitude > w.Radius + 0.35f) continue;
                // 站在正中間：選好一個方向就一直往那邊跑（每一幀重選會來回抖）
                away = d.sqrMagnitude > 0.04f ? d.normalized : Time.time - fleeAt < 0.3f ? fleeDir : -transform.forward;
                fleeDir = away; fleeAt = Time.time;
                dangerLeft = w.Left; dangerOut = w.Radius + 0.4f - d.magnitude;
                return true;
            }
            return false;
        }
        /// <summary>剛從紅圈逃出來、圈還在旁邊：不要馬上走回去，不然會在邊緣來回抖</summary>
        bool AtEdge()
        {
            if (Time.time - fleeAt > 1.2f) return false;
            foreach (var w in AttackWarn.All)
                if (w != null && w.Left >= -0.02f && Flat(transform.position - w.transform.position).magnitude < w.Radius + 1.1f) return true;
            return false;
        }
        float dangerLeft, dangerOut, fleeAt = -9f; Vector3 fleeDir;

        void Escape(Vector3 away, float dt)
        {
            if (comboStep >= 0 || Casting) ClearActions();
            clickMon = null;
            if (dangerOut > dangerLeft * WalkSpeed && dangerLeft < 0.3f && dodgeCdT <= 0f) { StartDodge(away); return; }     // 走不出去了才翻滾
            Walk(away, WalkSpeed * dt);
        }

        /// <summary>照顧大家：血少的治療，倒下的去扶。有事做就回傳 true</summary>
        bool Care(float dt)
        {
            if (Ready(SkillId.Heal))
            {
                var w = Party.Weakest(this, 12f);
                if (Party.Ratio(w) < 0.55f && Cast(SkillId.Heal, null)) return true;
            }
            if (enemy != null && Ready(SkillId.GuardLight))
            {
                var w = Party.Weakest(this, 8f);
                if (Party.Ratio(w) < 0.8f && Cast(SkillId.GuardLight, null)) return true;
            }
            if (Ready(SkillId.Revive) && Fallen(12f) != null && Cast(SkillId.Revive, null)) return true;
            if (enemy != null && Ready(SkillId.StarShield) && Party.Ratio(this) < 0.6f && Cast(SkillId.StarShield, null)) return true;
            foreach (var p in Members)
            {
                if (p == null || !p.IsDead) continue;
                float d = FlatDist(p.transform.position, transform.position);
                if (d > 16f) continue;
                if (d > 1.4f) StepToward(p.transform.position, dt); else Face(p.transform.position);
                return true;
            }
            return false;
        }

        bool Ready(SkillId s) { return skillLevels[(int)s] > 0 && skillCd[(int)s] <= 0f && JobDatabase.Allows(stats.job, (int)s); }

        /// <summary>不花 SP 放一招（跟按 Q、E 一樣的冷卻）</summary>
        bool Cast(SkillId s, Monster at)
        {
            int i = (int)s;
            if (at != null) FaceNow(at.transform.position);
            target = at;
            freeCast = true;
            UseSkill(i);
            freeCast = false;
            target = null;
            bool done = skillCd[i] > 0f;
            if (done) skillCd[i] = SlotCooldown(i);
            if (done || castSkill == i) { castGap = 2.6f; return true; }
            return false;
        }

        /// <summary>打架：遠距離的人保持距離；技能好了就用（奧義留給玩家自己放）</summary>
        bool Fight(float dt)
        {
            float d = FlatDist(enemy.transform.position, transform.position), body = enemy.data.scale * 0.5f;
            if (JobRanged)
            {
                var near = NearestMonster(3.2f);
                if (near != null && near.Chasing && kiteWait <= 0f) { kiteT = 0.7f; kiteWait = 2.4f; }
                if (kiteT > 0f && near != null)
                {
                    Vector3 back = Flat(transform.position - near.transform.position).normalized;
                    if (back.sqrMagnitude > 0.1f && (Planted || Walk(back, WalkSpeed * dt))) return true;
                    kiteT = 0f;
                }
            }
            if (castGap <= 0f)
                foreach (int i in JobDatabase.Skills(stats.job))
                {
                    var s = (SkillId)i;
                    if (IsUltimate(i) || Support(s) || !Ready(s)) continue;
                    if (d > SlotRange(SkillDatabase.Get(i)) + body - 0.4f) continue;
                    if (Cast(s, enemy)) return true;
                }
            clickMon = enemy;
            if (ClickMonInReach(0.3f)) ActionAttack(false);
            else StepToward(enemy.transform.position, dt);
            return true;
        }

        /// <summary>跟著走：太遠才動，走到旁邊就停；不會站在同一個位置，擋到人會讓開</summary>
        void Follow(PlayerController lead, float far, float dt)
        {
            if (far > 3.1f) following = true; else if (far < 2.1f) following = false;
            if (following)
            {
                int k = Mathf.Max(1, Members.IndexOf(this));
                Vector3 side = lead.transform.rotation * new Vector3(k % 2 == 0 ? 1.3f : -1.3f, 0f, -1.0f - (k - 1) / 2 * 1.2f);
                Vector3 to = lead.transform.position + side;
                if (Obstacles.Blocked(to, 0.35f) || (Rooms.Here(to) != Rooms.Here(lead.transform.position))) to = lead.transform.position;
                StepToward(to, dt);
                return;
            }
            Vector3 push = Vector3.zero;
            foreach (var o in Members)
            {
                if (o == null || o == this || o.IsDead) continue;
                Vector3 d = Flat(transform.position - o.transform.position);
                if (d.magnitude < 0.95f) push += d.sqrMagnitude > 0.01f ? d.normalized : transform.right;
            }
            if (push.sqrMagnitude > 0.01f) Walk(push.normalized, WalkSpeed * 0.7f * dt);
        }
    }
}
