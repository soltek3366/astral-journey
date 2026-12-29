using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>屬性。順序不要改（第 3 批的裝備會用到這個數字）。</summary>
    public enum Element { None, Water, Fire, Wood, Light, Dark }

    /// <summary>
    /// 屬性相剋：水剋火、火剋木、木剋水，光與闇互剋，無屬性不剋也不被剋。
    /// 打到被剋的屬性傷害 ×1.5，打到剋自己的屬性傷害 ×0.7，其他 ×1。
    /// 雷和風依五行歸到木。
    /// </summary>
    public static class Elements
    {
        public static readonly string[] Names = { "無", "水", "火", "木", "光", "闇" };
        public static readonly Color[] Colors =
        {
            new Color(0.85f, 0.85f, 0.85f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.45f, 0.25f),
            new Color(0.45f, 0.9f, 0.35f), new Color(1f, 0.92f, 0.5f), new Color(0.7f, 0.45f, 1f),
        };
        public const float Strong = 1.5f;   // 剋
        public const float Weak = 0.7f;     // 被剋

        /// <summary>a 剋不剋 d</summary>
        public static bool Beats(Element a, Element d)
        {
            return (a == Element.Water && d == Element.Fire) || (a == Element.Fire && d == Element.Wood) || (a == Element.Wood && d == Element.Water)
                || (a == Element.Light && d == Element.Dark) || (a == Element.Dark && d == Element.Light);
        }

        /// <summary>屬性 a 的攻擊打到屬性 d 的倍率（光闇互剋：先判斷剋，所以兩邊都是 ×1.5）</summary>
        public static float Mult(Element a, Element d)
        {
            if (Beats(a, d)) return Strong;
            if (Beats(d, a)) return Weak;
            return 1f;
        }

        /// <summary>名字旁邊的標籤，例如「【水】」；無屬性不顯示</summary>
        public static string Tag(Element e) { return e == Element.None ? "" : "【" + Names[(int)e] + "】"; }

        /// <summary>技能的屬性；沒列到的是無屬性（普通攻擊看武器的屬性，PlayerController.WeaponElement）</summary>
        public static Element OfSkill(int skill)
        {
            if (StoryMode.On && skill == (int)SkillId.Meteor) return Element.Light;      // 新故事是流星，不是隕石
            switch ((SkillId)skill)
            {
                case SkillId.FlameBurst: case SkillId.FireLance: case SkillId.Meteor:
                case SkillId.FlameArrow: case SkillId.FlameAxe: return Element.Fire;
                case SkillId.FrostLance: case SkillId.GlacialSpike:
                case SkillId.FrostShuriken: case SkillId.PurifyRain: return Element.Water;
                case SkillId.StormCall: case SkillId.WindCutter: case SkillId.ChainLightning:
                case SkillId.ArrowRain: case SkillId.VenomFang: case SkillId.WhirlAxe: return Element.Wood;
                case SkillId.Heal: case SkillId.Nova: case SkillId.GoldenDragon:
                case SkillId.StarfallArrows: case SkillId.SkyfallAxe: case SkillId.HolyLight: case SkillId.Sanctuary: case SkillId.Judgment:
                case SkillId.StarShield: case SkillId.StarBurst: case SkillId.Revive: case SkillId.StarPrayer: return Element.Light;
                case SkillId.GaleSlash: return Element.Wood;
                case SkillId.BunshinKen: case SkillId.ShadowStrike: case SkillId.ThousandShadows: return Element.Dark;
                default: return Element.None;
            }
        }

        static Dictionary<string, Element> mobs;

        static void Set(Element e, params string[] ids) { foreach (var id in ids) mobs[id] = e; }

        /// <summary>怪物的屬性（用怪物代號查，困難、極限的複製品代號一樣）；沒列到的是無屬性</summary>
        public static Element Of(MonsterData d)
        {
            if (d == null) return Element.None;
            if (mobs == null)
            {
                mobs = new Dictionary<string, Element>();
                Set(Element.Wood, "shroom_puru", "shroom_elite", "flower_rabbit", "rock_boar"); Set(Element.Light, "pudding");   // 第 24 批
                Set(Element.Water, "puru", "puru_mini", "sea_puru", "pirate", "wolf_mini", "wolf_elite", "puru_king", "silver_fang");
                Set(Element.Fire, "orange_puru", "apprentice", "mage_elite");
                Set(Element.Wood, "green_worm", "big_fly", "boar_cub", "grasshopper", "grasshopper_elite", "boar_elite", "mountain_boar", "cliff_hopper",
                    "moss_worm", "worm_elite", "bug_mini", "bug_egg", "storm_puru", "boar_king", "bug_queen");
                Set(Element.Light, "angel_puru", "glow_worm", "leo");
                Set(Element.Dark, "venom_fly", "bandit", "bandit_elite", "mist_fly", "fly_elite", "dark_rabbit", "night_shade", "shade_clone", "blight_wing");
                Set(Element.Water, "frost_giant", "ice_mane", "ice_puru", "snow_wolf", "snow_hare");                                    // 第 8 關
                Set(Element.Light, "altar_guard", "cloud_puru", "halo_fly", "stray_priest");                                            // 第 9 關的小怪
                Set(Element.Dark, "fallen_angel", "nox", "nox_dragon", "nox_comet", "shade_general", "void_puru", "shade_knight", "shade_mage");   // 第 9 關魔王、第 10 關
                Set(Element.Water, "echo_thief", "echo_thief_x"); Set(Element.Fire, "echo_axe", "echo_axe_x"); Set(Element.Wood, "echo_archer", "echo_archer_x");   // 星影（第 19 批）
                Set(Element.Dark, "echo_mage", "echo_mage_x"); Set(Element.Light, "echo_sword", "echo_sword_x", "echo_priest", "echo_priest_x");
            }
            Element e;
            return mobs.TryGetValue(d.id, out e) ? e : Element.None;
        }
    }
}
