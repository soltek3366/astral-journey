using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 出招的聲音（第 22 批）。原本每一招施放都是同一個「skill」，奧義都是「ult」；現在每一招有自己的聲音（sk_00～sk_37，照 SkillId），
    /// 時間點照那一招打中的時刻做好。打中的聲音看屬性分八種（imp_…），普攻看武器分六種（bas_…），詠唱看屬性分六種（cast_…）。
    /// </summary>
    public static class SkillSound
    {
        static float underUntil = -99f;

        /// <summary>放出第 i 招</summary>
        public static void Cast(int i)
        {
            GameAudio.Sfx("sk_" + i.ToString("00"));
            underUntil = Time.time + 2f;
        }

        /// <summary>分成兩段的招式：收尾那一下</summary>
        public static void Finish(SkillId i, Vector3 at) { GameAudio.SfxAt("sk_" + ((int)i).ToString("00") + "b", at, 1f, 0.3f); }

        /// <summary>特效本身附的共用音效（爆炸、砸地…）：剛放完招的時候小聲一點，才聽得出每一招不同</summary>
        public static float Under(string name)
        {
            if (Time.time > underUntil) return 1f;
            switch (name) { case "slam": case "boom": case "fire": case "ice": case "thunder": case "wind": case "heal": return 0.4f; }
            return 1f;
        }

        /// <summary>這一招打中的聲音</summary>
        public static string Impact(int skill)
        {
            if (StoryMode.On && skill == (int)SkillId.Meteor) return "imp_holy";
            switch ((SkillId)skill)
            {
                case SkillId.FlameBurst: case SkillId.FireLance: case SkillId.Meteor: case SkillId.FlameArrow: case SkillId.FlameAxe: return "imp_fire";
                case SkillId.FrostLance: case SkillId.GlacialSpike: case SkillId.FrostShuriken: return "imp_ice";
                case SkillId.StormCall: case SkillId.ChainLightning: return "imp_thunder";
                case SkillId.WindCutter: case SkillId.CrescentWave: case SkillId.SpinBlade: case SkillId.WhirlAxe: case SkillId.ArrowRain: case SkillId.GaleSlash: return "imp_wind";
                case SkillId.StarBurst: case SkillId.TimeSlow:
                case SkillId.StarfallArrows: case SkillId.HolyLight: case SkillId.Sanctuary: case SkillId.PurifyRain: case SkillId.Judgment: case SkillId.Nova: return "imp_holy";
                case SkillId.ShadowStrike: case SkillId.ThousandShadows: case SkillId.BunshinKen: return "imp_dark";
                case SkillId.SkyRend: case SkillId.EarthCrush: case SkillId.SkyfallAxe: case SkillId.ImpactArrow: case SkillId.HuangLongKen: case SkillId.GoldenDragon: return "imp_earth";
            }
            return "imp_blade";
        }

        /// <summary>詠唱的聚氣聲</summary>
        public static string Chant(string element)
        {
            switch (element)
            {
                case "Fire": return "cast_fire";
                case "Ice": return "cast_ice";
                case "Lightning": return "cast_thunder";
                case "Wind": return "cast_wind";
                case "Holy": return "cast_holy";
            }
            return "cast_arcane";
        }

        /// <summary>普攻揮出去：弓、法杖、匕首、斧頭、大劍各一種；最後一刀比較重。null = 用一般的揮劍聲</summary>
        public static string Swing(JobAttack a, bool great, bool last)
        {
            if (a != null && a.ranged) return a.magic ? "bas_magic" : "bas_bow";
            if (last) return "bas_last";
            if (a != null) return a.time.Length == 4 ? "bas_dagger" : "bas_axe";
            return great ? "bas_great" : null;
        }
    }
}
