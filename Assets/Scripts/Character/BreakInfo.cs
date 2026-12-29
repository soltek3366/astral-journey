using UnityEngine;

namespace AstralJourney
{
    /// <summary>破綻的樣子（第 22 批）：倒地、浮空、重傷</summary>
    public enum BreakKind { None = 0, Down = 1, Air = 2, Wound = 3 }

    /// <summary>
    /// 破綻的規則（第 22 批）。打敵人會累積破綻條，技能累積得比普攻快很多；集滿就露出破綻，是哪一種看最後用的技能：
    /// 倒地 = 躺在地上，所有傷害 1.5 倍；浮空 = 飄在半空中，技能 1.75 倍、普攻 1.25 倍；重傷 = 跪著一直流血，傷害 1.25 倍。
    /// </summary>
    public static class BreakInfo
    {
        static readonly string[] names = { "", "倒地", "浮空", "重傷" };
        static readonly string[] tips = { "", "所有傷害 1.5 倍", "技能傷害 1.75 倍", "一直流血，傷害 1.25 倍" };
        static readonly Color[] colors = { Color.white, new Color(1f, 0.82f, 0.30f), new Color(0.45f, 0.88f, 1f), new Color(1f, 0.36f, 0.46f) };

        public static string Name(BreakKind k) { return names[(int)k]; }
        public static string Tip(BreakKind k) { return tips[(int)k]; }
        public static Color Col(BreakKind k) { return colors[(int)k]; }

        /// <summary>露出破綻時的傷害倍率</summary>
        public static float Mult(BreakKind k, bool skill)
        {
            switch (k)
            {
                case BreakKind.Down: return 1.5f;
                case BreakKind.Air: return skill ? 1.75f : 1.25f;
                case BreakKind.Wound: return 1.25f;
            }
            return 1f;
        }

        /// <summary>這個技能會把敵人打成哪一種破綻；不會打人的技能是 None</summary>
        public static BreakKind Of(int skill)
        {
            switch ((SkillId)skill)
            {
                case SkillId.Heal: case SkillId.WarCry: case SkillId.GuardLight:
                case SkillId.StarShield: case SkillId.TimeSlow: case SkillId.Revive: case SkillId.StarPrayer: return BreakKind.None;
                // 往上挑、往上竄、捲起來的：浮空
                case SkillId.CrescentWave: case SkillId.GoldenDragon: case SkillId.Omnislash:
                case SkillId.GlacialSpike: case SkillId.WindCutter: case SkillId.Nova:
                case SkillId.ArrowRain: case SkillId.StarfallArrows: case SkillId.SpinBlade: case SkillId.WhirlAxe:
                case SkillId.Sanctuary: case SkillId.PurifyRain: return BreakKind.Air;
                // 割開、刺穿、燒傷的：重傷
                case SkillId.BladeDance: case SkillId.BunshinKen: case SkillId.FlameBurst: case SkillId.FireLance: case SkillId.FrostLance:
                case SkillId.DoubleShot: case SkillId.FlameArrow: case SkillId.VenomFang: case SkillId.FrostShuriken: case SkillId.ThousandShadows:
                case SkillId.FlameAxe: case SkillId.GaleSlash: return BreakKind.Wound;
            }
            return BreakKind.Down;   // 重重砸下去的
        }
    }

    /// <summary>這一下是普攻還是技能（第 22 批）：普攻打的時候才標記，其他都算技能</summary>
    public static class HitFrom
    {
        /// <summary>正在算普攻的傷害</summary>
        public static bool Basic;
        /// <summary>正在算技能的傷害</summary>
        public static bool Skill;
        /// <summary>這一下會造成哪一種破綻</summary>
        public static BreakKind Kind = BreakKind.Down;
        /// <summary>這一招打中的聲音</summary>
        public static string Sound = "imp_blade";

        /// <summary>開始放第 i 招：記下破綻種類和打中的聲音</summary>
        public static void Begin(int skill) { Kind = BreakInfo.Of(skill); Sound = SkillSound.Impact(skill); }

        /// <summary>這一下是誰打的（第 31 批）；沒有標記就當作正在操作的人</summary>
        public static PlayerController By;

        /// <summary>隊伍裡的 p 打的：電腦控制的人傷害少一點</summary>
        public static void Hit(PlayerController p, Monster m, int dmg, bool crit)
        {
            By = p;
            dmg = p.KitDamage(m, dmg);          // 覺醒、黑星、被動（第 33 批）
            Hit(m, p.Mine ? dmg : Mathf.Max(1, Mathf.RoundToInt(dmg * Party.AllyPower)), crit);
            p.KitHit(m);                        // 星魂、熟練、燃燒、破甲
            By = null;
        }

        /// <summary>打一下：標記是普攻還是技能，打完恢復</summary>
        public static void Hit(Monster m, int dmg, bool crit)
        {
            Skill = !Basic;
            m.TakeDamage(dmg, crit);
            Skill = false;
        }
    }
}
