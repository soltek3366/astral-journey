using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 職業：城鎮轉職官換職業（等級共用；能力點、技能點每個職業各一份）、各職業的普攻（弓箭、魔法彈、刺客四連擊、斧師三連擊）、
    /// 被動和增益（戰吼、守護之光）。職業資料在 JobDatabase.cs。
    /// </summary>
    public partial class PlayerController
    {
        float warCryT, guardT;   // 戰吼、守護之光還剩幾秒
        JobAttack comboJob;      // 這一下用職業的普攻（null = 劍士原本的連擊）

        public bool WarCryOn => warCryT > 0f;
        public bool GuardOn => guardT > 0f;

        /// <summary>目前的職業（技能欄要看；還沒有玩家時當劍士）</summary>
        static int CurJob => Instance != null && Instance.stats != null ? Instance.stats.job : 0;

        JobAttack JobAtk => JobDatabase.Attack(stats.job);
        bool JobRanged { get { var a = JobAtk; return a != null && a.ranged; } }

        /// <summary>點怪物時要走到多近才開打：近戰 1.5 公尺，遠距離職業站在射程內就打</summary>
        float AttackReach { get { var a = JobAtk; return a != null && a.ranged ? a.reach - 1f : 1.5f; } }

        // ───────────────────────── 換職業 ─────────────────────────

        /// <summary>換職業：存下目前職業的點數，換上新職業的（第一次當就照建議比例自動配點），換外觀和技能欄</summary>
        public bool ChangeJob(int job)
        {
            if (job < 0 || job >= JobDatabase.Count || job == stats.job || IsDead || InSuper) return false;
            var b = stats.EnsureBuilds();
            SaveBuild(b[stats.job]);
            int budget = StatBudget();
            stats.job = job;
            var nb = b[job];
            if (!nb.used) NewBuild(nb, budget, job);
            else CatchUp(nb);
            LoadBuild(nb);
            stats.jobName = JobDatabase.Names[job];

            ClearActions();
            StopClick();
            for (int i = 0; i < skillCd.Length; i++) skillCd[i] = 0f;
            warCryT = guardT = 0f;
            slots = null;   // 技能欄換成這個職業的（PlayerBattle.cs）
            FixEquipForJob();   // 不能用的裝備放回背包，換上能用的；沒武器就送一把（PlayerEquip.cs）
            RecalcEquip();
            stats.hp = stats.MaxHP;
            stats.sp = stats.MaxSP;
            outfitChosen = true;
            SetOutfit(JobDatabase.Outfits[job]);

            Color c = JobDatabase.Colors[job];
            SkillFx.Shockwave(transform.position, c, 0.4f, 5f, 0.6f);
            FxPillar.Spawn(transform.position, c, 1.6f, 10f, 0.7f);
            SkillFx.Burst(transform.position + Vector3.up, c, 50, 6f, 0.2f, 0.8f, -0.4f, true);
            SkillFx.Flash(transform.position + Vector3.up * 2f, c, 10f, 5f, 0.5f);
            GameUI.Banner("轉職", JobDatabase.Names[job], c);
            GameManager.Log("轉職成「" + JobDatabase.Names[job] + "」：" + JobDatabase.Roles[job], c);
            return true;
        }

        /// <summary>舊存檔、新角色：職業編號放進範圍內，名字跟著職業</summary>
        void FixJob()
        {
            stats.job = Mathf.Clamp(stats.job, 0, JobDatabase.Count - 1);
            stats.jobName = JobDatabase.Names[stats.job];
            warCryT = guardT = 0f;
            slots = null;
        }

        /// <summary>升 1 點到 v 一共花多少能力點</summary>
        static int Spent(int v)
        {
            int s = 0;
            for (int c = 1; c < v; c++) s += CharacterStats.StatCost(c);
            return s;
        }

        /// <summary>目前職業全部的能力點（還沒用的＋已經加在六圍上的）</summary>
        public int StatBudget()
        {
            var s = stats;
            return s.statPoints + Spent(s.str) + Spent(s.agi) + Spent(s.vit) + Spent(s.intel) + Spent(s.dex) + Spent(s.luk);
        }

        void SaveBuild(JobBuild b)
        {
            b.used = true;
            b.level = stats.baseLevel;
            b.str = stats.str; b.agi = stats.agi; b.vit = stats.vit; b.intel = stats.intel; b.dex = stats.dex; b.luk = stats.luk;
            b.statPoints = stats.statPoints;
            b.skillPoints = stats.skillPoints;
        }

        void LoadBuild(JobBuild b)
        {
            stats.str = b.str; stats.agi = b.agi; stats.vit = b.vit; stats.intel = b.intel; stats.dex = b.dex; stats.luk = b.luk;
            stats.statPoints = b.statPoints;
            stats.skillPoints = b.skillPoints;
        }

        /// <summary>離開這個職業之後升的級：補發能力點、技能點（跟 CharacterStats.AddExp 一樣）</summary>
        void CatchUp(JobBuild b)
        {
            for (int L = b.level + 1; L <= stats.baseLevel; L++)
            {
                b.statPoints += 3 + L / 5;
                b.skillPoints += 1;
            }
            b.level = stats.baseLevel;
        }

        /// <summary>第一次當這個職業：同樣多的能力點照建議比例自動配；技能點 = 等級 − 1 − 這個職業已經學的等級</summary>
        void NewBuild(JobBuild b, int budget, int job)
        {
            Best(b, budget, job);
            int[] def = SkillDatabase.DefaultLevels();
            int learned = 0;
            foreach (int s in JobDatabase.Skills(job)) learned += Mathf.Max(0, skillLevels[s] - def[s]);
            b.skillPoints = Mathf.Max(0, stats.baseLevel - 1 - learned);
            b.used = true;
            b.level = stats.baseLevel;
        }

        /// <summary>budget 點能力點照這個職業的建議比例分配</summary>
        static void Best(JobBuild b, int budget, int job)
        {
            int[] v = { 1, 1, 1, 1, 1, 1 };
            int pts = budget;
            int[] w = JobDatabase.StatRatio[job];
            while (true)
            {
                int sum = 0;
                for (int k = 0; k < 6; k++) sum += v[k] - 1;
                int best = -1;
                float bestGap = float.MinValue;
                for (int k = 0; k < 6; k++)
                {
                    if (w[k] <= 0 || v[k] >= CharacterStats.MaxLevel || CharacterStats.StatCost(v[k]) > pts) continue;
                    float gap = w[k] / 100f - (sum > 0 ? (v[k] - 1) / (float)sum : 0f);   // 離建議比例差最多的先加
                    if (gap > bestGap) { bestGap = gap; best = k; }
                }
                if (best < 0) break;
                pts -= CharacterStats.StatCost(v[best]);
                v[best]++;
            }
            b.str = v[0]; b.agi = v[1]; b.vit = v[2]; b.intel = v[3]; b.dex = v[4]; b.luk = v[5];
            b.statPoints = pts;
        }

        // ───────────────────────── 被動、增益 ─────────────────────────

        /// <summary>每幀：戰吼、守護之光倒數；戰吼中 ATK ×1.3</summary>
        void UpdateJob(float dt)
        {
            if (warCryT > 0f) { warCryT -= dt; if (warCryT <= 0f) GameManager.Log("戰吼結束", Color.gray); }
            if (guardT > 0f) { guardT -= dt; if (guardT <= 0f) GameManager.Log("守護之光結束", Color.gray); }
            stats.atkBuff = (warCryT > 0f ? 1.3f : 1f) * KitAtk;
            UpdateEquip(dt);   // 裝備的 HP、SP 回復（PlayerEquip.cs）
        }

        /// <summary>受到的傷害倍率：白魔法師 −10%、守護之光 −30%、戰吼 −20%（可以疊）</summary>
        public float DamageTakenMult
        {
            get
            {
                float f = 1f;
                if (stats.job == (int)Job.WhiteMage) f *= 0.9f;
                if (guardT > 0f) f *= 0.7f;
                if (warCryT > 0f) f *= 0.8f;
                f *= 1f - stats.equipReduce / 100f;   // 泰坦戰靴 −5%
                return f;
            }
        }

        /// <summary>冷卻歸零（測試用）</summary>
        public void ResetCooldown(int i) { if (i >= 0 && i < skillCd.Length) skillCd[i] = 0f; }

        int JobDamageTaken(int dmg) { return Mathf.Max(1, Mathf.RoundToInt(dmg * DamageTakenMult)); }

        /// <summary>詠唱時間倍率：黑魔法師 −20%</summary>
        float CastTimeMult => (stats.job == (int)Job.BlackMage ? 0.8f : 1f) * (1f - Mathf.Min(70, stats.equipCast + KitCast) / 100f);   // 混沌權杖、大魔導師耳環再減

        // ───────────────────────── 職業普攻 ─────────────────────────

        /// <summary>遠距離職業的目標：射程內、前方左右 60 度內最近的怪；沒有就射程內最近的怪</summary>
        Monster RangedLock(Vector3 dir)
        {
            float range = JobAtk != null ? JobAtk.reach : 9f;
            Monster best = null;
            float bestD = float.MaxValue;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = Flat(m.transform.position - transform.position);
                float d = to.magnitude;
                if (d > range + m.data.scale * 0.5f || d >= bestD) continue;
                if (d > 1f && Vector3.Angle(dir, to) > 60f) continue;
                bestD = d; best = m;
            }
            return best != null ? best : NearestMonster(range);
        }

        Color JobCol(JobAttack a) { return StarLight ? Star : a.color; }   // 莉雅的光彈是藍白色的（第 31 批）

        /// <summary>職業普攻打出去（UpdateCombo 揮到打中的那一刻呼叫）</summary>
        void JobComboHit(int s)
        {
            var a = comboJob;
            Vector3 f = transform.forward;
            if (a.ranged)
            {
                Monster t = comboTarget != null && !comboTarget.IsDead && FlatDist(comboTarget.transform.position, transform.position) <= a.reach + 2f ? comboTarget : RangedLock(f);
                Vector3 from = ChestPos + f * 0.5f + Vector3.up * 0.2f;
                Vector3 to = t != null ? BodyPos(t) : transform.position + f * a.reach + Vector3.up * 1.2f;
                float fly = Mathf.Clamp(Vector3.Distance(from, to) / (a.magic ? 18f : 30f), 0.05f, 0.45f);
                if (a.magic)
                {
                    SkillFx.Glow(from, JobCol(a), 0.4f, 1.4f, 0.2f);
                    PowerFx.Bolt(from, to, fly, Kit != null && HeroWeapons.Get(inventory.weaponId) != null ? WeaponFx.Main(inventory.weaponId) : JobCol(a), 0.55f);      // 專屬法杖：光彈用自己的顏色（第 33 批）
                    SkillFx.Trail(from, to, fly, JobCol(a), 0.2f, 10f);
                }
                else
                {
                    PowerFx.Arrow(from, to, fly, JobCol(a), 1.5f);
                    SkillFx.Trail(from, to, fly, Color.white, 0.1f, 8f);
                }
                if (t == null) return;
                float mult = a.mult[s], push = a.push[s];
                bool magic = a.magic;
                Color col = JobCol(a);
                SpellVfx.After(fly, () =>
                {
                    if (this == null || IsDead || t == null || t.IsDead) return;
                    Vector3 at = BodyPos(t);
                    HitFrom.Basic = true;
                    if (magic) { SkillFx.Glow(at, col, 0.5f, 2f, 0.2f); SkillFx.Burst(at, col, 12, 5f, 0.14f, 0.35f, 0f, false, true); Combat.PlayerMagicHitMonster(this, t, mult, WeaponElement); }
                    else { SkillFx.HitSpark(at, false); Combat.PlayerActionHit(this, t, mult, WeaponElement); }
                    HitFrom.Basic = false;
                    if (!t.IsDead) t.Knockback(Flat(t.transform.position - transform.position), push, false);
                });
                return;
            }

            // 近戰：刀光（最後一下比較大）＋扇形範圍
            bool last = s == a.time.Length - 1;
            float arc = a.arc[s];
            if (arc >= 180f)
            {
                if (cut == null) SlashVfx.Play(ChestPos, transform.rotation, a.reach + 0.4f, 0.6f, 360f, JobCol(a), 0.4f);   // 斧師第三下：轉一圈
                SkillFx.Shockwave(transform.position, JobCol(a), 0.4f, a.reach * 1.8f, 0.35f);
            }
            else if (cut == null)
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, s % 2 == 0 ? -25f : 155f), a.reach, last ? 0.5f : 0.3f, arc * 2f, JobCol(a), last ? 0.35f : 0.22f);
            bool any = false;
            foreach (var m in new List<Monster>(Monster.All))
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = Flat(m.transform.position - transform.position);
                float d = to.magnitude;
                if (d > a.reach + m.data.scale * 0.5f) continue;
                if (d > 0.6f && Vector3.Angle(f, to) > arc) continue;
                Combat.PlayerActionHit(this, m, a.mult[s], WeaponElement);
                if (!m.IsDead) m.Knockback(d > 0.01f ? to / d : f, a.push[s], last);
                SkillFx.HitSpark(BodyPos(m), last);
                if (!any) CutMark(BodyPos(m), m.data.scale);
                any = true;
            }
            if (any) HitStop.Freeze(last ? 0.08f : 0.04f);
        }
    }
}
