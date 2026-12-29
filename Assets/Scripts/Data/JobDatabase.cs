using System;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>六個職業（順序固定，存檔存的是編號；舊存檔 = 0 劍士）</summary>
    public enum Job { Swordsman = 0, Archer = 1, BlackMage = 2, WhiteMage = 3, Assassin = 4, Axeman = 5 }

    /// <summary>某個職業自己的能力點和技能點（換職業時對調，存在 CharacterStats.builds）</summary>
    [Serializable]
    public class JobBuild
    {
        public bool used;          // 當過這個職業
        public int level;          // 離開這個職業時是幾級（之後升的級，換回來時補發點數）
        public int str = 1, agi = 1, vit = 1, intel = 1, dex = 1, luk = 1;
        public int statPoints, skillPoints;
    }

    /// <summary>職業的普攻：每一下的時間、打中的時間、倍率、擊退、角度、動作；遠距離職業的射程</summary>
    public class JobAttack
    {
        public float[] time, hitAt, mult, push, arc;
        public string[] kind;
        public float reach = 2.3f;     // 近戰攻擊距離；遠距離職業是射程
        public bool ranged, magic;     // ranged = 射箭或魔法彈；magic = 用魔力算傷害
        public Color color = Color.white;
    }

    /// <summary>
    /// 職業資料：名字、外觀、被動、各職業的技能、建議配點、普攻（參考最終幻想的職業）。
    /// 等級共用；能力點和技能點每個職業各自一份（PlayerJob.cs 換職業時對調）。
    /// </summary>
    public static class JobDatabase
    {
        public const int Count = 6;
        public static readonly string[] Names = { "劍士", "弓箭手", "黑魔法師", "白魔法師", "刺客", "斧師" };
        /// <summary>3D 外觀（SpriteFactory.OutfitIds 裡的代號）</summary>
        public static readonly string[] Outfits = { "swordsman", "archer", "mage", "priest", "thief", "merchant" };
        public static readonly string[] Roles =
        {
            "近戰：大劍連擊、劍氣、大劍技，攻守平均",
            "遠距離：射程 11 公尺，ATK 看 DEX（不看 STR）",
            "遠距離魔法：火、冰、雷、風，範圍大、詠唱",
            "遠距離魔法：光屬性攻擊、回復、減傷",
            "近戰：攻擊最快、會爆擊、瞬移到敵人背後",
            "近戰：攻擊慢但重、範圍大、最耐打",
        };
        public static readonly string[] Passives =
        {
            "無（攻守平均）",
            "ATK 看 DEX",
            "詠唱時間 −20%",
            "受到的傷害 −10%",
            "爆擊率 +10%",
            "最大 HP +20%",
        };
        public static readonly Color[] Colors =
        {
            new Color(0.6f, 0.85f, 1f), new Color(0.55f, 0.95f, 0.5f), new Color(0.65f, 0.45f, 1f),
            new Color(1f, 0.9f, 0.55f), new Color(0.75f, 0.4f, 0.9f), new Color(1f, 0.55f, 0.3f),
        };

        /// <summary>測試用：所有職業的技能都能用（TestTools 的舊測試會用到全部技能）</summary>
        public static bool AnyJob;

        // 各職業的技能：第一招新角色就會 Lv1；最後一招是奧義（療癒是共通技能，不在這裡）
        static readonly int[][] skills =
        {
            new[] { (int)SkillId.HeavySlash, (int)SkillId.FlameBurst, (int)SkillId.CrescentWave, (int)SkillId.SkyRend, (int)SkillId.BladeDance,
                    (int)SkillId.BunshinKen, (int)SkillId.HuangLongKen, (int)SkillId.GoldenDragon, (int)SkillId.Omnislash },
            new[] { (int)SkillId.DoubleShot, (int)SkillId.ArrowRain, (int)SkillId.ImpactArrow, (int)SkillId.FlameArrow, (int)SkillId.StarfallArrows },
            new[] { (int)SkillId.FireLance, (int)SkillId.FrostLance, (int)SkillId.StormCall, (int)SkillId.WindCutter,
                    (int)SkillId.GlacialSpike, (int)SkillId.ChainLightning, (int)SkillId.Meteor, (int)SkillId.Nova },
            new[] { (int)SkillId.HolyLight, (int)SkillId.Sanctuary, (int)SkillId.PurifyRain, (int)SkillId.GuardLight, (int)SkillId.Judgment },
            new[] { (int)SkillId.ShadowStrike, (int)SkillId.VenomFang, (int)SkillId.SpinBlade, (int)SkillId.FrostShuriken, (int)SkillId.ThousandShadows },
            new[] { (int)SkillId.WhirlAxe, (int)SkillId.EarthCrush, (int)SkillId.FlameAxe, (int)SkillId.WarCry, (int)SkillId.SkyfallAxe },
        };

        // 動作模式 Q、E、R 的預設技能
        static readonly int[][] slots =
        {
            new[] { (int)SkillId.CrescentWave, (int)SkillId.SkyRend, (int)SkillId.GoldenDragon },
            new[] { (int)SkillId.DoubleShot, (int)SkillId.ArrowRain, (int)SkillId.StarfallArrows },
            new[] { (int)SkillId.FireLance, (int)SkillId.StormCall, (int)SkillId.Nova },
            new[] { (int)SkillId.HolyLight, (int)SkillId.Sanctuary, (int)SkillId.Judgment },
            new[] { (int)SkillId.ShadowStrike, (int)SkillId.SpinBlade, (int)SkillId.ThousandShadows },
            new[] { (int)SkillId.WhirlAxe, (int)SkillId.FlameAxe, (int)SkillId.SkyfallAxe },
        };

        /// <summary>第一次當這個職業時，自動配點的比例（STR、AGI、VIT、INT、DEX、LUK，加起來 100）</summary>
        public static readonly int[][] StatRatio =
        {
            new[] { 45, 15, 20, 0, 15, 5 },
            new[] { 0, 20, 10, 0, 55, 15 },
            new[] { 0, 0, 15, 60, 25, 0 },
            new[] { 0, 0, 25, 50, 25, 0 },
            new[] { 35, 30, 0, 0, 15, 20 },
            new[] { 50, 0, 30, 0, 15, 5 },
        };

        /// <summary>新職業的 5 招要先打贏第幾關才學得到（闖關模式；0 = 一開始就會）</summary>
        static readonly int[] unlockStage = { 0, 2, 4, 6, 5 };

        static int Clamp(int job) { return Mathf.Clamp(job, 0, Count - 1); }

        /// <summary>這個職業的技能；新故事裡是那個人自己的技能表（第 33 批）</summary>
        public static int[] Skills(int job) { var k = HeroKits.OfJob(job); return k != null ? k.All : skills[Clamp(job)]; }
        public static int[] DefaultSlots(int job) { return slots[Clamp(job)]; }

        /// <summary>技能屬於哪個職業；-1 = 共通（療癒）</summary>
        public static int JobOf(int skill)
        {
            for (int j = 0; j < Count; j++)
                if (Array.IndexOf(skills[j], skill) >= 0) return j;
            return -1;
        }

        /// <summary>這個職業能不能用這個技能（自己的技能＋共通技能）</summary>
        public static bool Allows(int job, int skill)
        {
            if (AnyJob) return true;
            var k = HeroKits.OfJob(job);
            if (k != null) return k.Has(skill);
            if (skill >= SkillDatabase.StoryFrom) return false;
            int j = JobOf(skill);
            return j < 0 || j == Clamp(job);
        }

        /// <summary>一定要有目標的新技能（瞬移到敵人身邊的招式）</summary>
        public static bool NeedsTarget(int skill)
        {
            return skill == (int)SkillId.ShadowStrike || skill == (int)SkillId.ThousandShadows;
        }


        static readonly JobAttack[] attacks =
        {
            null,   // 劍士：照原本的三段連擊／大劍連擊（PlayerAction.cs）
            new JobAttack { time = new[] { 0.55f }, hitAt = new[] { 0.22f }, mult = new[] { 1.0f }, push = new[] { 0.3f }, arc = new[] { 0f },
                            kind = new[] { "shoot" }, reach = 11f, ranged = true, color = new Color(0.85f, 1f, 0.75f) },
            new JobAttack { time = new[] { 0.7f }, hitAt = new[] { 0.3f }, mult = new[] { 0.9f }, push = new[] { 0.2f }, arc = new[] { 0f },
                            kind = new[] { "cast" }, reach = 9f, ranged = true, magic = true, color = new Color(0.7f, 0.5f, 1f) },
            new JobAttack { time = new[] { 0.7f }, hitAt = new[] { 0.3f }, mult = new[] { 0.75f }, push = new[] { 0.2f }, arc = new[] { 0f },
                            kind = new[] { "cast" }, reach = 9f, ranged = true, magic = true, color = new Color(1f, 0.9f, 0.55f) },
            new JobAttack { time = new[] { 0.32f, 0.32f, 0.34f, 0.46f }, hitAt = new[] { 0.14f, 0.14f, 0.16f, 0.24f },
                            mult = new[] { 0.6f, 0.6f, 0.7f, 1.0f }, push = new[] { 0.15f, 0.15f, 0.2f, 1.0f }, arc = new[] { 65f, 65f, 65f, 90f },
                            kind = new[] { "slash", "slash2", "slash", "spin" }, reach = 2.1f, color = new Color(0.8f, 0.55f, 1f) },
            new JobAttack { time = new[] { 0.62f, 0.66f, 0.92f }, hitAt = new[] { 0.36f, 0.38f, 0.56f },
                            mult = new[] { 1.3f, 1.4f, 2.5f }, push = new[] { 0.4f, 0.5f, 1.8f }, arc = new[] { 70f, 70f, 180f },
                            kind = new[] { "slash", "heavy", "spin" }, reach = 2.6f, color = new Color(1f, 0.6f, 0.3f) },
        };

        /// <summary>職業的普攻；劍士回傳 null（用原本的連擊）</summary>
        public static JobAttack Attack(int job) { return attacks[Clamp(job)]; }

        /// <summary>闖關模式：依已經打贏的關卡，學會新職業（弓箭手、白魔法師、刺客、斧師）對應的技能（Lv1）。回傳新學會幾招</summary>
        public static int UnlockByStage(int[] levels)
        {
            int cleared = 0;
            for (int i = 0; i < StageProgress.Rank.Length; i++) if (StageProgress.Rank[i] > 0) cleared = i + 1;
            int got = 0;
            int[] jobs = { (int)Job.Archer, (int)Job.WhiteMage, (int)Job.Assassin, (int)Job.Axeman };
            foreach (int j in jobs)
                for (int k = 0; k < skills[j].Length && k < unlockStage.Length; k++)
                {
                    int s = skills[j][k];
                    if (s < levels.Length && levels[s] <= 0 && cleared >= unlockStage[k] && unlockStage[k] > 0) { levels[s] = 1; got++; }
                }
            return got;
        }
    }
}
