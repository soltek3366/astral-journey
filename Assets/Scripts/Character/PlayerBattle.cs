using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 戰鬥系統（動作模式）：兩個技能＋一個奧義，只看冷卻、不扣 SP。
    /// Q、E、R 點一下 = 自動瞄準；按住 = 顯示範圍，用滑鼠選方向，放開才施放（空白鍵取消）。
    /// 奧義要集滿 100%（時間、打中、擊倒都會增加）。B 回城（3 秒，走動或受傷會中斷）。按住攻擊會自動連打。
    /// </summary>
    public partial class PlayerController
    {
        public const int SlotQ = 0, SlotE = 1, SlotR = 2;
        static readonly GKey[] oldKeys = { GKey.Q, GKey.E, GKey.R }, storyKeys = { GKey.Q, GKey.E, GKey.V, GKey.R, GKey.T };
        static GKey[] SlotKeys { get { return StoryMode.On ? storyKeys : oldKeys; } }
        /// <summary>有幾格：新故事裡每個人 5 格（主動 Q、E、R、T，終極 V），舊版十關 3 格（第 33 批）</summary>
        public static int SkillSlots { get { return HeroKits.Of(Who) != null ? 5 : 3; } }
        /// <summary>這一格是哪個鍵</summary>
        public static string SlotName(int k) { return StoryMode.On ? "QEVRT".Substring(k, 1) : "QER".Substring(k, 1); }
        static int[] slots;   // 目前這個人（職業）的技能欄（換人、換職業時清掉重讀）

        /// <summary>技能欄存在 PlayerPrefs 的名字：劍士照舊（BattleSlot0～2），其他職業各一組</summary>
        static string SlotKey(int k) { return StoryMode.On ? "StorySlot" + (Who != null ? Who + "_" : "") + k : CurJob == 0 ? "BattleSlot" + k : "BattleSlotJ" + CurJob + "_" + k; }

        static readonly int[] storySlots = { (int)SkillId.HeavySlash, (int)SkillId.GaleSlash, (int)SkillId.Omnislash, (int)SkillId.StarShield, (int)SkillId.BladeDance };   // 新故事：還沒學會之前畫面上是空的
        /// <summary>正在操作的夥伴（null = 艾倫）：每個人有自己的 Q、E、R（第 31 批）</summary>
        static string Who { get { return Instance != null ? Instance.memberId : null; } }
        public static void ResetSlots() { slots = null; }
        public static void ClearStorySlots()
        {
            for (int k = 0; k < 5; k++) { PlayerPrefs.DeleteKey("StorySlot" + k); foreach (var d in Party.Known) PlayerPrefs.DeleteKey("StorySlot" + d.id + "_" + k); }
            slots = null;
        }

        public const float RecallTime = 3f;
        const float HoldToAim = 0.18f;      // 按住超過幾秒才進入瞄準（更短就當作點一下）
        const float UltPerSecond = 0.01f, UltPerHit = 0.02f, UltPerKill = 0.08f;

        static readonly Dictionary<string, float> ults = new Dictionary<string, float>();
        /// <summary>奧義集了多少（0～1）；換地圖不會歸零，不寫進存檔。每個人各集各的，這裡是正在操作的人（第 31 批）</summary>
        public static float UltCharge { get { return UltOf(Who); } set { ults[Who ?? ""] = value; } }
        public static float UltOf(string id) { float v; return ults.TryGetValue(id ?? "", out v) ? v : 0f; }

        int aimSlot = -1, streak, recallHp;
        float aimT, lastKill = -99f, recallT = -1f;
        bool freeCast, castFree, aimFree;
        AimGuide guide;

        /// <summary>最近的敵人（腳下有橘色準星）</summary>
        public Monster BattleTarget { get; private set; }
        public bool Recalling => recallT >= 0f;
        public float RecallLeft => Mathf.Max(0f, RecallTime - recallT);
        public float DodgeCooldown => Mathf.Max(0f, dodgeCdT);
        public bool Aiming => aimSlot >= 0 && aimT > HoldToAim;
        /// <summary>正在走動、攻擊、翻滾或詠唱（對戰時會中斷得分）</summary>
        public bool Busy => movedThisFrame || comboStep >= 0 || Dodging || Casting;

        // ───────────────────────── 技能欄 ─────────────────────────

        public static bool IsUltimate(int i)
        {
            switch ((SkillId)i)
            {
                case SkillId.GoldenDragon: case SkillId.Nova: case SkillId.Omnislash:
                case SkillId.StarfallArrows: case SkillId.ThousandShadows: case SkillId.SkyfallAxe: case SkillId.Judgment:
                case SkillId.StarBurst: case SkillId.StarPrayer: return true;
            }
            return false;
        }

        /// <summary>這一格可不可以放這個技能：只能放目前職業的技能（和療癒）；R 只放奧義，其他技能放 Q、E</summary>
        public static bool CanSlot(int slot, int i)
        {
            if (i < 0 || i >= SkillDatabase.Count || !JobDatabase.Allows(CurJob, i)) return false;
            return IsUltimate(i) == (slot == SlotR);
        }

        /// <summary>剛學會的技能：如果有一格放的是還沒學會的技能，就自動放進去。回傳放在哪一格，-1 = 沒有空格</summary>
        public int AutoSlot(int skill)
        {
            for (int k = 0; k < SkillSlots; k++) if (SlotSkill(k) == skill) return k;
            for (int k = 0; k < SkillSlots; k++)
                if (CanSlot(k, skill) && skillLevels[SlotSkill(k)] <= 0) { SetSlot(k, skill); return k; }
            return -1;
        }

        /// <summary>從技能欄放出後的冷卻秒數：技能欄不扣 SP，所以原本的 7 個技能冷卻比較長</summary>
        public static float SlotCooldown(int i)
        {
            if (StoryMode.On) return SkillDatabase.Get(i).cooldown;   // 新故事的冷卻寫在 HeroKits.cs
            switch ((SkillId)i)
            {
                case SkillId.HeavySlash: return 3f;
                case SkillId.FlameBurst: return 5f;
                case SkillId.Heal: return 12f;
                case SkillId.FireLance: return 2.5f;
                case SkillId.FrostLance: return 2.5f;
                case SkillId.StormCall: return 4f;
                case SkillId.WindCutter: return 3f;
            }
            return SkillDatabase.Get(i).cooldown;
        }

        /// <summary>技能欄第 slot 格放的技能（存在 PlayerPrefs，不寫進存檔）</summary>
        public static int SlotSkill(int slot)
        {
            if (slots == null)
            {
                int[] def = !StoryMode.On ? JobDatabase.DefaultSlots(CurJob) : Who != null ? Party.Def(Who).slots : storySlots;
                slots = new int[SkillSlots];
                bool twice = false;
                for (int k = 0; k < slots.Length; k++)
                {
                    int v = PlayerPrefs.GetInt(SlotKey(k), def[k]);
                    v = CanSlot(k, v) ? v : def[k];
                    twice |= k > 0 && System.Array.IndexOf(slots, v, 0, k) >= 0;
                    slots[k] = v;
                }
                if (twice) System.Array.Copy(def, slots, slots.Length);      // 同一招放了兩格：換回預設
            }
            return slots[slot];
        }

        /// <summary>把技能放進某一格；如果它已經在另一格，兩格對調</summary>
        public static void SetSlot(int slot, int skill)
        {
            if (!CanSlot(slot, skill)) return;
            int old = SlotSkill(slot);
            for (int k = 0; k < slots.Length; k++) if (k != slot && slots[k] == skill) slots[k] = old;
            slots[slot] = skill;
            for (int k = 0; k < slots.Length; k++) PlayerPrefs.SetInt(SlotKey(k), slots[k]);
            PlayerPrefs.Save();
        }

        static readonly string[] Potions = { "red_potion", "orange_potion", "yellow_potion" };   // 由弱到強

        /// <summary>背包裡三種補血藥水一共幾瓶</summary>
        public int PotionCount { get { int n = 0; foreach (var id in Potions) n += inventory.Count(id); return n; } }

        /// <summary>這瓶藥水會回多少 HP：固定的數字和最大 HP 的比例，取比較多的</summary>
        public int HealOf(ItemData d) { return Mathf.Max(d.healHp, Mathf.RoundToInt(stats.MaxHP * d.healPct / 100f)); }

        /// <summary>按 H 會喝哪一種：夠補滿的裡面挑最便宜的，都不夠就喝最強的；沒有藥水回傳 null</summary>
        public string NextPotion()
        {
            string best = null;
            int need = stats.MaxHP - stats.hp;
            foreach (var id in Potions)
            {
                if (inventory.Count(id) <= 0) continue;
                best = id;
                if (HealOf(ItemDatabase.Get(id)) >= need) break;
            }
            return best;
        }

        /// <summary>喝藥水（H、畫面下面的藥水鈕）</summary>
        public void DrinkPotion() { UseItem(NextPotion() ?? "red_potion"); }   // 都沒有：顯示「沒有紅色藥水了」

        static float SlotRange(SkillInfo info)
        {
            return info.reach > 0f ? info.reach : info.castTime > 0f ? Mathf.Max(info.radius, SkillDatabase.MagicRange) : Mathf.Max(4f, info.radius);   // 重斬、炎爆斬、治癒：身邊 4 公尺
        }

        /// <summary>用技能點數升級（介面上的「＋」）</summary>
        public bool LevelUpSkill(int i)
        {
            if (stats.skillPoints <= 0 || skillLevels[i] >= SkillDatabase.Get(i).maxLevel || !StageProgress.CanLearn(skillLevels[i])) return false;
            stats.skillPoints--;
            skillLevels[i]++;
            return true;
        }

        /// <summary>施放技能欄的技能。aim = 瞄準方向；Vector3.zero = 自動瞄準最近的敵人</summary>
        public bool UseSlot(int slot, Vector3 aim)
        {
            int i = SlotSkill(slot);
            if (IsDead || InSuper || StoryMode.Sheathed()) return false;   // 村子裡不拔劍（第 28 批）
            if (Dodging || Casting) { Keep(Kept.Slot, slot, aim); return false; }   // 動作做完馬上放（PlayerFeel.cs）
            if (skillLevels[i] <= 0 && StoryMode.On) return false;   // 新故事：空的格子
            if (skillLevels[i] <= 0)
            {
                GameManager.Log("還沒學會" + SkillDatabase.Get(i).name.Split(' ')[0] + (SaveSystem.Adventure ? "：打贏關卡的魔王就會學到" : "：點技能鈕旁邊的「＋」學習"), Color.gray);
                return false;
            }
            if (slot == SlotR)
            {
                if (UltCharge < 1f) { FloatingText.Spawn(HeadPos, UltWord + " " + Mathf.FloorToInt(UltCharge * 100f) + "%", new Color(0.8f, 0.6f, 1f)); return false; }
                skillCd[i] = 0f;   // 奧義只看集氣，不看冷卻
            }
            else if (skillCd[i] > 0f)
            {
                if (skillCd[i] <= KeepTime) Keep(Kept.Slot, slot, aim);
                return false;
            }

            comboStep = -1;
            comboQueued = false;
            recallT = -1f;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(aim);
                target = AimedMonster(aim.normalized, SlotRange(SkillDatabase.Get(i)));
                aimFree = target == null;      // 瞄準的方向沒有敵人：照方向空放
            }
            freeCast = true;
            UseSkill(i);
            freeCast = false;
            aimFree = false;
            target = null;                     // 動作模式不能留著目標，不然會自己走過去
            bool done = skillCd[i] > 0f;
            if (done) skillCd[i] = SlotCooldown(i);
            if (done) SpendUlt(i);             // 劍士奧義馬上放出；魔法要等詠唱完（UpdateCast）
            return done || castSkill == i;
        }

        /// <summary>瞄準方向左右 25 度內，角度最接近的敵人</summary>
        Monster AimedMonster(Vector3 dir, float range)
        {
            Monster best = null;
            float bestA = 25f;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = Flat(m.transform.position - transform.position);
                if (to.magnitude > range) continue;
                float a = Vector3.Angle(dir, to);
                if (a < bestA) { bestA = a; best = m; }
            }
            return best;
        }

        // ───────────────────────── 奧義、擊倒 ─────────────────────────

        /// <summary>新故事叫終極技能，舊版叫奧義</summary>
        public static string UltWord { get { return StoryMode.On ? "終極技能" : "奧義"; } }

        void AddUlt(float v)
        {
            float old = UltOf(memberId), now = Mathf.Clamp01(old + v);
            ults[memberId ?? ""] = now;
            if (Mine && old < 1f && now >= 1f) { GameUI.Banner(UltWord + "準備完成", "按 " + SlotName(SlotR) + " 施放", new Color(1f, 0.78f, 0.2f)); GameAudio.Sfx("ready"); }
        }

        void SpendUlt(int i)
        {
            if (!IsUltimate(i)) return;
            ults[memberId ?? ""] = 0f;
            Vector3 p = transform.position;
            Color purple = new Color(0.65f, 0.35f, 1f);
            SkillFx.Shockwave(p, purple, 0.5f, 6f, 0.6f);
            SkillFx.Shockwave(p, new Color(1f, 0.85f, 0.35f), 0.3f, 4f, 0.45f);
            SkillFx.Flash(p + Vector3.up * 1.5f, purple, 10f, 4f, 0.4f);
            SkillFx.Shake(0.2f, 0.25f);
            GameUI.Banner(UltWord, SkillDatabase.Get(i).name.Split(' ')[0], purple);
        }

        /// <summary>連續打中幾下；HitKeep 秒沒打到就重算（第 22 批）</summary>
        public static int HitCount { get; private set; }
        public static float HitAt = -99f;
        public const float HitKeep = 2.5f;

        /// <summary>打中敵人（Monster.TakeDamage 呼叫）：奧義集氣、連擊數</summary>
        public void OnDealtDamage()
        {
            if (ActionMode) AddUlt(UltPerHit);
            if (ActionMode && Mine) { HitCount = Time.unscaledTime - HitAt <= HitKeep ? HitCount + 1 : 1; HitAt = Time.unscaledTime; }   // 連擊數（第 22 批）
            if (MatchManager.Active) MatchManager.Instance.RevealPlayer();   // 攻擊會從草叢現身
        }

        void OnBattleKill(Monster m)
        {
            if (!ActionMode) return;
            AddUlt(UltPerKill);
            streak = Time.time - lastKill <= 6f ? streak + 1 : 1;   // 6 秒內接著擊倒 = 連續擊倒
            lastKill = Time.time;
            GameUI.Banner(streak > 1 ? streak + " 連續擊倒！" : "擊倒", m.data.name, streak > 1 ? new Color(1f, 0.5f, 0.15f) : new Color(0.45f, 0.3f, 0.95f));
        }

        // ───────────────────────── 每幀 ─────────────────────────

        void HandleBattle(float dt, Vector3 move)
        {
            AddUlt(UltPerSecond * dt);
            BattleTarget = NearestMonster(8f);
            if (GameInput.KeyDown(GKey.H)) DrinkPotion();
            if (!GameUI.Solo && GameInput.KeyDown(GKey.B)) ToggleRecall();   // 單機冒險沒有回城（第 24 批）
            if (GameInput.KeyDown(GKey.T) && MatchManager.Active) MatchManager.Instance.ToggleScore();

            for (int k = 0; k < SkillSlots; k++)
                if (GameInput.KeyDown(SlotKeys[k]))
                {
                    if (Dodging) UseSlot(k, Vector3.zero);   // 翻滾中按的：記住，翻完放出來
                    else { aimSlot = k; aimT = 0f; }
                }
            if (aimSlot >= 0)
            {
                aimT += dt;
                Vector3 aim = Vector3.zero, g;
                if (Aiming && MouseGround(out g)) aim = Flat(g - transform.position);
                if (Dodging || GameInput.KeyDown(GKey.Space)) aimSlot = -1;   // 翻滾 = 取消瞄準
                else if (!GameInput.KeyHeld(SlotKeys[aimSlot])) { int k = aimSlot; aimSlot = -1; UseSlot(k, aim); }
                else if (Aiming) ShowGuide(aim);
            }
            if (!Aiming && guide != null) guide.HideAim();

            if (guide == null) guide = AimGuide.Create(transform);
            guide.Lock(BattleTarget);
            UpdateRecall(dt, move);
        }

        void ShowGuide(Vector3 aim)
        {
            if (guide == null) guide = AimGuide.Create(transform);
            var info = SkillDatabase.Get(SlotSkill(aimSlot));
            guide.Aim(SlotRange(info), aim.sqrMagnitude > 0.01f ? aim.normalized : transform.forward, Mathf.Clamp(info.radius, 0.8f, 2.4f));
        }

        // ───────────────────────── 回城 ─────────────────────────

        public void ToggleRecall()
        {
            if (Recalling) { recallT = -1f; return; }
            if (IsDead || Casting || Dodging || InSuper || MapTravel.Busy) return;
            StandUp();
            ClearActions();
            StopClick();
            recallT = 0f;
            recallHp = stats.hp;
        }

        void UpdateRecall(float dt, Vector3 move)
        {
            if (guide != null) guide.Recall(Recalling ? recallT / RecallTime : -1f);
            if (!Recalling) return;
            if (move.sqrMagnitude > 0.01f || ClickMoving || comboStep >= 0 || Dodging || Casting || stats.hp < recallHp)
            {
                recallT = -1f;
                GameManager.Log("回城中斷", Color.gray);
                return;
            }
            recallHp = stats.hp;
            recallT += dt;
            if (recallT < RecallTime) return;
            recallT = -1f;
            SkillFx.Shockwave(transform.position, new Color(0.4f, 0.75f, 1f), 0.3f, 3f, 0.5f);
            if (MatchManager.Active) transform.position = MatchManager.BasePos(MatchManager.Blue);   // 對戰中：回自己的基地
            else if (MapRegistry.Current != null && MapRegistry.Current.id != MapRegistry.Town) MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);
            else transform.position = GameManager.SpawnPoint;
        }
    }
}
