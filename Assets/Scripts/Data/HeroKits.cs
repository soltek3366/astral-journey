using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>角色一直有效的能力：等級到了就有</summary>
    public class KitPassive
    {
        public string name, desc;
        public int level;
        public KitPassive(string name, int level, string desc) { this.name = name; this.level = level; this.desc = desc; }
    }

    /// <summary>一個角色固定的能力：主動技能、終極技能、專屬能力、被動、專屬武器（第 33 批）</summary>
    public class HeroKit
    {
        public string id;            // 夥伴代號；null = 艾倫
        public int job;              // 用哪一套動作和模型（JobDatabase 的編號）
        public string title;         // 視窗上的稱呼
        public string[] weapons;     // 專屬武器，由弱到強（HeroWeapons.cs）
        public string weaponWord;    // 「艾倫只用自己的劍」
        public SkillId[] actives, ultimates;
        public string power, powerDesc;   // 專屬能力（C）
        public KitPassive[] passives;

        public bool Has(int skill) { return System.Array.IndexOf(actives, (SkillId)skill) >= 0 || System.Array.IndexOf(ultimates, (SkillId)skill) >= 0; }
        public int[] All { get { var l = new List<int>(); foreach (var a in actives) l.Add((int)a); foreach (var u in ultimates) l.Add((int)u); return l.ToArray(); } }
    }

    /// <summary>
    /// 新故事裡每個人自己的技能表（第 33 批）：主動技能帶 4 招（Q、E、R、T），終極技能帶 1 招（V），專屬能力按 C。
    /// 舊版十關照原本的六個職業（JobDatabase.cs），不走這裡。
    /// </summary>
    public static class HeroKits
    {
        static readonly HeroKit alen = new HeroKit
        {
            id = null, job = 0, title = "魔劍士", weaponWord = "艾倫只用自己的劍",
            weapons = new[] { "al_sword_1", "al_sword_2", "al_sword_3", "al_sword_4", "al_sword_5" },
            actives = new[] { SkillId.GaleSlash, SkillId.BladeDance, SkillId.CrescentWave, SkillId.FlameBurst, SkillId.BunshinKen, SkillId.HeavySlash, SkillId.StarShield, SkillId.SkyRend, SkillId.HuangLongKen },
            ultimates = new[] { SkillId.Omnislash, SkillId.StarBurst },
            power = "星魂覺醒", powerDesc = "打中敵人、完美閃避會累積星魂。滿了按 C：15 秒內攻擊快 25%、技能傷害 +30%，每一劍多飛出一道星光劍氣",
            passives = new[]
            {
                new KitPassive("劍術精通", 1, "ATK +8%"),
                new KitPassive("連擊強化", 3, "連續打中 10 下以後，傷害 +10%"),
                new KitPassive("暴擊提升", 6, "爆擊 +8"),
                new KitPassive("星魂吸收", 9, "得到的星魂多 30%"),
                new KitPassive("完美閃避反擊", 12, "完美閃避以後的那一擊，傷害從 1.5 倍變 2 倍"),
                new KitPassive("瀕死爆發", 16, "HP 低於 30% 時，傷害 +25%"),
            },
        };

        static readonly HeroKit liya = new HeroKit
        {
            id = "liya", job = 3, title = "星詠魔法師", weaponWord = "莉雅只用自己的法杖",
            weapons = new[] { "li_staff_1", "li_staff_2", "li_staff_3", "li_staff_4", "li_staff_5" },
            actives = new[] { SkillId.HolyLight, SkillId.Heal, SkillId.GuardLight, SkillId.Sanctuary, SkillId.PurifyRain, SkillId.TimeSlow, SkillId.Meteor, SkillId.Revive },
            ultimates = new[] { SkillId.StarPrayer, SkillId.Judgment },
            power = "星辰循環", powerDesc = "按 C 換星：白星讓治療和護盾多 25%；黑星讓魔法傷害 +25%，打中的敵人防禦下降",
            passives = new[]
            {
                new KitPassive("治療精通", 1, "治療量 +20%"),
                new KitPassive("魔力再生", 4, "技能冷卻快 8%"),
                new KitPassive("星辰共鳴", 7, "換星以後的下一招，威力 +20%"),
                new KitPassive("護盾強化", 10, "護盾能擋的傷害 +30%"),
                new KitPassive("詠唱加速", 13, "詠唱快 20%"),
                new KitPassive("生命守護", 16, "夥伴 HP 低於 30% 時，自動回復 20%（每個人 60 秒一次）"),
            },
        };

        static readonly HeroKit[] all = { alen, liya };

        /// <summary>這個人的技能表；舊版十關、還沒有技能表的人是 null</summary>
        public static HeroKit Of(string id) { return StoryMode.On ? System.Array.Find(all, k => k.id == id) : null; }
        public static HeroKit OfJob(int job) { return StoryMode.On ? System.Array.Find(all, k => k.job == job) : null; }

        // ───────────────────────── 新故事用的名字、說明、冷卻 ─────────────────────────

        static SkillInfo S(string name, string bar, float cooldown, string desc, string element = null, float cast = 0f, float radius = 0f, float reach = 0f, int max = 10)
        {
            return new SkillInfo { name = name, bar = bar, desc = desc, cooldown = cooldown, element = element, castTime = cast, radius = radius, reach = reach, maxLevel = max };
        }

        static readonly Dictionary<SkillId, SkillInfo> told = new Dictionary<SkillId, SkillInfo>
        {
            // 艾倫
            { SkillId.GaleSlash, S("疾風斬", "疾風", 5f, "一口氣衝過 6 公尺，路上的敵人連中 3 劍，每劍 (70+14×Lv)%", "Wind", 0f, 1.5f, 6f) },
            { SkillId.BladeDance, S("旋風劍舞", "旋風", 8f, "帶著劍原地轉 6 圈，周圍 3.4 公尺的敵人每圈 (55+11×Lv)%，會被捲過來，最後一圈一起彈開（2 倍）", null, 0f, 3.4f) },
            { SkillId.CrescentWave, S("星辰劍氣", "劍氣", 6f, "兩道新月劍氣直線飛出 11 公尺，打中路線上所有敵人，(200+40×Lv)%", null, 0f, 1.4f, 11f) },
            { SkillId.FlameBurst, S("烈焰附魔", "附魔", 20f, "火繞著劍燒一圈，周圍 4 公尺 (150+30×Lv)%；接下來 12 秒普通攻擊都帶火，讓敵人燃燒", "Fire", 0f, 4f) },
            { SkillId.BunshinKen, S("分身劍", "分身", 12f, "五把光劍圍住敵人，四個分身和自己輪流斬過去，再一起穿過，每刀 (100+16×Lv)%，最後一起重劈周圍 2.8 公尺（2.5 倍）", null, 0f, 2.8f, 8f) },
            { SkillId.HeavySlash, S("破甲重擊", "破甲", 15f, "用全身的力氣劈下一劍，(220+45×Lv)%；打中的敵人 8 秒內防禦下降 30%", null, 0f, 0f, 3f) },
            { SkillId.StarShield, S("星魂護盾", "護盾", 18f, "最多用掉 30 點星魂，換成 10 秒的護盾：能擋掉最大 HP 的 15%，每 10 點星魂再多 5%", "Holy") },
            { SkillId.SkyRend, S("裂空斬", "裂空", 10f, "躍向 7 公尺內的敵人，落地重劈讓大地裂開：周圍 3.5 公尺 (250+50×Lv)%，擊退、硬直", null, 0f, 3.5f, 7f) },
            { SkillId.HuangLongKen, S("黃龍劍", "黃龍", 16f, "把力量集中在劍上，跳起來一劍劈下，盤龍紋章砸落、龍爪撕裂、一次爆發：一名敵人 (810+216×Lv)%，周圍 3.5 公尺 (300+80×Lv)%", null, 0f, 3.5f, 9f) },
            { SkillId.Omnislash, S("超究武神斬", "超究", 25f, "貼身連砍 14 刀把敵人挑上天，每刀 (140+28×Lv)%，再從高空劈下最後一刀（6 倍，周圍 5 公尺）", null, 0f, 5f, 8f, 5) },
            { SkillId.StarBurst, S("終焉星爆", "星爆", 25f, "升到半空，三輪星辰劍氣往四面八方飛出去，每輪 (200+120×Lv)%；最後所有的星星一起落下，周圍 9 公尺 (500+260×Lv)%", "Holy", 0f, 9f, 0f, 5) },
            // 莉雅
            { SkillId.HolyLight, S("星辰飛彈", "飛彈", 4f, "三顆星星自己追著敵人飛過去，一共 魔力×(100+40×Lv)%", "Holy", 0.3f) },
            { SkillId.Heal, S("星光治癒", "治癒", 5f, "讓受傷最重的夥伴回復 HP，INT 越高回復越多", "Holy") },
            { SkillId.GuardLight, S("月光屏障", "屏障", 20f, "身邊 12 公尺的夥伴都得到 12 秒的護盾，能擋掉最大 HP 的 (16+2×Lv)%", "Holy") },
            { SkillId.Sanctuary, S("聖光之雨", "光雨", 15f, "腳下 3.5 公尺落下光之雨 6 秒：夥伴每 0.5 秒回復 2% HP，敵人受到 魔力×(25+7.5×Lv)%", "Holy", 0f, 3.5f) },
            { SkillId.PurifyRain, S("神聖淨化", "淨化", 12f, "解除夥伴身上的異常、回復 8% HP；目標周圍 4 公尺落下 3 波聖水，每波 魔力×(40+10×Lv)%", "Ice", 0.6f, 4f) },
            { SkillId.TimeSlow, S("時間緩速", "緩速", 18f, "展開星之鐘，周圍 7 公尺的敵人 6 秒內動作慢一半（魔王慢四分之一），並受到 魔力×(60+15×Lv)%", "Arcane", 0f, 7f) },
            { SkillId.Meteor, S("流星墜落", "流星", 10f, "流星一顆接一顆落在目標身上，周圍 4.5 公尺，一共 魔力×(300+90×Lv)%，最後一顆會把敵人震飛", "Holy", 1.0f, 4.5f) },
            { SkillId.Revive, S("生命復甦", "復甦", 60f, "讓 14 公尺內倒下的一位夥伴站起來，回復 (40+5×Lv)% HP", "Holy") },
            { SkillId.StarPrayer, S("星辰祈願", "祈願", 25f, "向星星許願：倒下的夥伴全部站起來，所有人回復 (50+10×Lv)% HP，10 秒內受到的傷害 −30%", "Holy", 0f, 0f, 0f, 5) },
            { SkillId.Judgment, S("銀河審判", "審判", 25f, "長詠唱，巨大的星辰魔法陣：目標周圍 7 公尺 魔力×(350+250×Lv)%", "Holy", 1.4f, 7f, 0f, 5) },
        };

        /// <summary>新故事裡這一招的資料；沒有另外寫的回傳 null</summary>
        public static SkillInfo Told(int skill) { SkillInfo i; return told.TryGetValue((SkillId)skill, out i) ? i : null; }

        /// <summary>新故事裡不一樣的倍率；沒有另外寫的回傳 0（用原本的）</summary>
        public static float Mult(int skill, int lv)
        {
            switch ((SkillId)skill)
            {
                case SkillId.GaleSlash: return 0.70f + 0.14f * lv;        // 每一劍（共 3 劍）
                case SkillId.BladeDance: return 0.55f + 0.11f * lv;       // 每一圈（共 6 圈，最後一圈 2 倍）
                case SkillId.CrescentWave: return 2.0f + 0.4f * lv;
                case SkillId.FlameBurst: return 1.5f + 0.3f * lv;
                case SkillId.HeavySlash: return 2.2f + 0.45f * lv;
                case SkillId.SkyRend: return 2.5f + 0.5f * lv;
                case SkillId.StarBurst: return 2.0f + 1.2f * lv;          // 每一輪（共 3 輪）；最後落下的另外算
                case SkillId.PurifyRain: return 0.4f + 0.1f * lv;         // 每一波（共 3 波）
                case SkillId.TimeSlow: return 0.6f + 0.15f * lv;
                case SkillId.Meteor: return 3.0f + 0.9f * lv;             // 全部流星加起來
            }
            return 0f;
        }
        /// <summary>終焉星爆最後落下來那一下的倍率</summary>
        public static float StarFall(int lv) { return 5.0f + 2.6f * lv; }
    }
}
