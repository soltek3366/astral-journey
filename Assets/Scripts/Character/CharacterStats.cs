using System;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 六圍與衍生數值（公式已簡化，方便之後調整）。
    /// </summary>
    [Serializable]
    public class CharacterStats
    {
        public const int MaxLevel = 99;

        public const string DefaultName = "旅人";
        public string charName = DefaultName;
        public string jobName = "見習旅人";
        public int baseLevel = 1;
        public long baseExp = 0;
        public int statPoints = 25;
        public int skillPoints = 0;
        public int coins = 300;

        public int str = 1, agi = 1, vit = 1, intel = 1, dex = 1, luk = 1;
        public int hp = 1, sp = 1;

        public int job;                               // 目前的職業（Job：0 劍士、1 弓箭手、2 黑魔法師、3 白魔法師、4 刺客、5 斧師；舊存檔 = 0）
        public JobBuild[] builds = new JobBuild[0];   // 每個職業自己的能力點、技能點（換職業時對調，PlayerJob.cs）

        [NonSerialized] public int equipAtk;
        [NonSerialized] public int equipDef;
        [NonSerialized] public int equipMatk, equipHpPct, equipSp, equipFlee, equipCrit, equipSpeed;   // 裝備的其他加成（PlayerEquip.cs 算）
        [NonSerialized] public int equipStr, equipAgi, equipVit, equipInt, equipDex, equipLuk;          // 飾品加的能力值
        [NonSerialized] public int equipAtkPct, equipMatkPct, equipResAll, equipReduce, equipRegenHp, equipRegenSp, equipCdr, equipCast, equipSteal, equipExp, equipDrop;
        [NonSerialized] public int equipAspd, equipCritDmg, kitCrit;                                    // 專屬武器的攻速、爆擊傷害；被動的爆擊（第 33 批）
        [NonSerialized] public int[] equipRes = new int[6];                                             // 各屬性的傷害減少 %

        /// <summary>算進裝備以後的能力值（能力點加的＋飾品加的）</summary>
        public int Str => str + equipStr;
        public int Agi => agi + equipAgi;
        public int Vit => vit + equipVit;
        public int Intel => intel + equipInt;
        public int Dex => dex + equipDex;
        public int Luk => luk + equipLuk;
        [NonSerialized] public float atkBuff = 1f;   // 戰吼中 1.3

        /// <summary>每個職業一格（舊存檔沒有就補上）</summary>
        public JobBuild[] EnsureBuilds()
        {
            if (builds == null || builds.Length < JobDatabase.Count)
            {
                var n = new JobBuild[JobDatabase.Count];
                for (int i = 0; i < n.Length; i++) n[i] = builds != null && i < builds.Length && builds[i] != null ? builds[i] : new JobBuild();
                builds = n;
            }
            return builds;
        }

        public int MaxHP => Mathf.FloorToInt((35 + baseLevel * 15) * (1f + Vit / 100f) * (job == (int)AstralJourney.Job.Axeman ? 1.2f : 1f) * (1f + equipHpPct / 100f));   // 斧師 +20%；鎧甲、棉衣、長靴加 %
        public int MaxSP => Mathf.FloorToInt((10 + baseLevel * 3) * (1f + Intel / 100f)) + equipSp;   // 魔法衣加 SP

        /// <summary>弓箭手的 ATK 看 DEX（DEX 和 STR 對調）</summary>
        public int StatusAtk => job == (int)AstralJourney.Job.Archer ? Dex + (Dex / 10) * (Dex / 10) + Str / 5 + Luk / 3
                                                               : Str + (Str / 10) * (Str / 10) + Dex / 5 + Luk / 3;
        public int Atk => Mathf.RoundToInt((StatusAtk + equipAtk) * (atkBuff > 0f ? atkBuff : 1f) * (1f + equipAtkPct / 100f));   // 劍聖徽章、終極武器加 %
        public int Matk => Mathf.RoundToInt((Intel + (Intel / 7) * (Intel / 7) + equipMatk) * (1f + equipMatkPct / 100f));   // 法杖、魔法衣加 MATK；大魔導師耳環加 %
        public int Def => Vit / 2 + equipDef;
        public int Hit => baseLevel + Dex;
        public int Flee => baseLevel + Agi + equipFlee;   // 背心、短靴加 FLEE
        public int Crit => 1 + Luk / 3 + (job == (int)AstralJourney.Job.Assassin ? 10 : 0) + equipCrit + kitCrit;   // 刺客 +10；小刀加 CRIT
        public int PerfectDodge => 1 + Luk / 10;

        /// <summary>兩次普攻之間的秒數</summary>
        public float AttackDelay => Mathf.Max(0.35f, 1.5f - Agi * 0.012f - Dex * 0.003f);
        /// <summary>顯示用的 ASPD（0~190）</summary>
        public int Aspd => Mathf.RoundToInt(200f - AttackDelay * 50f);

        public long ExpToNext => 15L * baseLevel * baseLevel + 35L * baseLevel;

        public static int StatCost(int current) { return 2 + (current - 1) / 10; }

        /// <summary>加經驗，回傳升了幾級</summary>
        public int AddExp(long amount)
        {
            if (baseLevel >= MaxLevel) return 0;
            int gained = 0;
            baseExp += amount;
            while (baseLevel < MaxLevel && baseExp >= ExpToNext)
            {
                baseExp -= ExpToNext;
                baseLevel++;
                gained++;
                statPoints += 3 + baseLevel / 5;
                skillPoints += 1;
            }
            if (baseLevel >= MaxLevel) baseExp = 0;
            if (gained > 0)
            {
                hp = MaxHP;
                sp = MaxSP;
            }
            return gained;
        }

        public void Clamp()
        {
            hp = Mathf.Clamp(hp, 0, MaxHP);
            sp = Mathf.Clamp(sp, 0, MaxSP);
        }
    }
}
