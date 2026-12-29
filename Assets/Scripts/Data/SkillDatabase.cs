namespace AstralJourney
{
    public enum SkillId
    {
        HeavySlash = 0, FlameBurst = 1, Heal = 2, FireLance = 3, FrostLance = 4, StormCall = 5, WindCutter = 6,
        CrescentWave = 7, SkyRend = 8, BladeDance = 9, GoldenDragon = 10,          // 劍士新技能（馬上放出）
        GlacialSpike = 11, ChainLightning = 12, Meteor = 13, Nova = 14,            // 魔法師新魔法（要詠唱）
        BunshinKen = 15, HuangLongKen = 16, Omnislash = 17,                        // 大劍技（由弱到強）；加在最後面，舊存檔才不會錯位
        DoubleShot = 18, ArrowRain = 19, ImpactArrow = 20, FlameArrow = 21, StarfallArrows = 22,          // 弓箭手（第 2 批）
        ShadowStrike = 23, VenomFang = 24, SpinBlade = 25, FrostShuriken = 26, ThousandShadows = 27,      // 刺客
        WhirlAxe = 28, EarthCrush = 29, FlameAxe = 30, WarCry = 31, SkyfallAxe = 32,                      // 斧師
        HolyLight = 33, Sanctuary = 34, PurifyRain = 35, GuardLight = 36, Judgment = 37,                  // 白魔法師
        GaleSlash = 38, StarShield = 39, StarBurst = 40, TimeSlow = 41, Revive = 42, StarPrayer = 43,      // 新故事才有（第 33 批，HeroKits.cs）
    }

    public class SkillInfo
    {
        public string name;
        public string desc;
        public int maxLevel = 10;
        public string key = "";       // 熱鍵（顯示用）
        public string job = "共通";   // 職業名字（顯示用）；真正能不能用看 JobDatabase.Allows
        public string bar = "";       // 技能列上的兩個字
        // 以下只有魔法用
        public string element;        // Fire / Ice / Lightning / Wind / Arcane，決定顏色（前 4 種對應 Resources/Magic 的圖）
        public float castTime;        // 詠唱秒數（> 0 就是要詠唱的魔法）
        public float cooldown;        // 放出後的冷卻秒數
        public float radius;          // 範圍：雷擊、隕石、新星是半徑；旋風刃、劍氣波、冰河突刺是直線半寬；金龍是龍頭半徑；連鎖閃電是跳躍距離
        public float reach;           // 劍士技能找目標的距離（劍氣波、金龍也是飛行距離）
    }

    public static class SkillDatabase
    {
        public const int Count = 44;
        public const int StoryFrom = 38;          // 從這裡開始是新故事才有的招式
        public const int FirstMagic = 3;          // 3～6 是元素魔法（火、冰、雷、風）
        public const int MagicEnd = 7;            // 元素魔法到 6 為止（不含 7）
        public const float MagicRange = 9f;       // 施法距離（公尺）

        static readonly SkillInfo[] skills =
        {
            new SkillInfo { name = "重斬 (Heavy Slash)", desc = "對單一目標造成 (100+30×Lv)% 傷害，命中率提升", key = "F1", job = "劍士", bar = "重斬" },
            new SkillInfo { name = "炎爆斬 (Flame Burst)", desc = "對周圍 4 格內敵人造成 (100+20×Lv)% 火屬性傷害", key = "F2／9", job = "劍士", bar = "炎爆" },
            new SkillInfo { name = "療癒 (Mend)", desc = "恢復自身 HP，INT 越高恢復越多", key = "F3／0", bar = "療癒" },
            new SkillInfo { name = "火焰箭 (Fire Lance)", desc = "發射火球攻擊單一目標，造成 魔力×(100+40×Lv)% 火屬性傷害", key = "F6",
                job = "黑魔法師", bar = "火箭", element = "Fire", castTime = 0.5f, cooldown = 1.0f },
            new SkillInfo { name = "冰凍箭 (Frost Lance)", desc = "冰晶從目標腳下竄出，造成 魔力×(90+35×Lv)% 水屬性傷害，詠唱最快", key = "F7",
                job = "黑魔法師", bar = "冰箭", element = "Ice", castTime = 0.35f, cooldown = 0.8f },
            new SkillInfo { name = "雷擊 (Storm Call)", desc = "落雷打擊目標周圍 3 公尺內所有敵人，造成 魔力×(80+30×Lv)% 木屬性傷害", key = "F8",
                job = "黑魔法師", bar = "雷擊", element = "Lightning", castTime = 0.8f, cooldown = 2.0f, radius = 3f },
            new SkillInfo { name = "旋風刃 (Wind Cutter)", desc = "風刃直線穿過，打中路線上所有敵人，造成 魔力×(90+30×Lv)% 木屬性傷害", key = "F9",
                job = "黑魔法師", bar = "風刃", element = "Wind", castTime = 0.6f, cooldown = 1.5f, radius = 1.2f },

            // ── 劍士新技能 ──
            new SkillInfo { name = "劍氣波 (Sword Wave)", desc = "揮出兩道新月劍氣直線飛出 11 公尺，打中路線上所有敵人，造成 (150+30×Lv)% 傷害", key = "1",
                job = "劍士", bar = "劍氣", cooldown = 2.5f, radius = 1.4f, reach = 11f },
            new SkillInfo { name = "天裂斬 (Sky Rend)", desc = "躍向 7 公尺內的敵人，落地重劈讓大地裂開：周圍 3.5 公尺 (200+40×Lv)% 傷害並擊退、硬直", key = "2",
                job = "劍士", bar = "天裂", cooldown = 6f, radius = 3.5f, reach = 7f },
            new SkillInfo { name = "亂舞斬 (Blade Dance)", desc = "在 8 公尺內最多 5 名敵人之間瞬移連斬 7 刀，每刀 (80+15×Lv)%，最後 X 字斬再打周圍一次（兩倍）", key = "3",
                job = "劍士", bar = "亂舞", cooldown = 10f, reach = 8f },
            new SkillInfo { name = "金龍破天斬 (Golden Dragon)", desc = "集氣後放出金龍往前飛 16 公尺，撞到的敵人受到 (300+60×Lv)% 傷害並被打飛（劍士奧義）", key = "4",
                job = "劍士", bar = "金龍", maxLevel = 5, cooldown = 20f, radius = 2.4f, reach = 16f },

            // ── 魔法師新魔法 ──
            new SkillInfo { name = "冰河突刺 (Glacial Spike)", desc = "一整排冰刺從地面往目標竄出，打中路線上所有敵人，造成 魔力×(130+50×Lv)% 水屬性傷害", key = "5",
                job = "黑魔法師", bar = "冰河", element = "Ice", castTime = 0.6f, cooldown = 4f, radius = 1.4f },
            new SkillInfo { name = "連鎖閃電 (Chain Lightning)", desc = "閃電在敵人之間跳躍，最多 4+Lv/2 名，造成 魔力×(100+40×Lv)% 木屬性傷害（每跳少 10%）", key = "6",
                job = "黑魔法師", bar = "連鎖", element = "Lightning", castTime = 0.5f, cooldown = 4f, radius = 6f },
            new SkillInfo { name = "隕石召喚 (Meteor)", desc = "從天上召喚燃燒的隕石砸向目標，周圍 5 公尺造成 魔力×(400+120×Lv)% 火屬性傷害並擊飛", key = "7",
                job = "黑魔法師", bar = "隕石", element = "Fire", maxLevel = 5, castTime = 1.5f, cooldown = 12f, radius = 5f },
            new SkillInfo { name = "終焉新星 (Final Nova)", desc = "長詠唱的究極魔法：以自己為中心的光之新星，10 公尺內所有敵人受到 魔力×(350+290×Lv)% 傷害（黑魔法師奧義）", key = "8",
                job = "黑魔法師", bar = "新星", element = "Arcane", maxLevel = 5, castTime = 2.5f, cooldown = 30f, radius = 10f },

            // ── 大劍技：施放中無敵 ──
            new SkillInfo { name = "分身劍 (Shadow Blades)", desc = "分出 4 個分身圍住敵人，光劍圍住敵人，5 人輪流斬過去，再一起穿過，每刀 (100+16×Lv)%，最後一起重劈周圍 2.8 公尺（2.5 倍）", key = "Q／E",
                job = "劍士", bar = "分身", cooldown = 8f, radius = 2.8f, reach = 8f },
            new SkillInfo { name = "黃龍劍 (Yellow Dragon)", desc = "把力量集中在劍上，跳起來一劍劈下，盤龍紋章砸落、龍爪撕裂、一次爆發，對一名敵人造成 (810+216×Lv)% 傷害，周圍 3.5 公尺的敵人受 (300+80×Lv)% 傷害", key = "Q／E",
                job = "劍士", bar = "黃龍", cooldown = 14f, radius = 3.5f, reach = 9f },
            new SkillInfo { name = "超究武神斬 (Omnislash)", desc = "貼身連砍 14 刀，把敵人挑上天，每刀 (140+28×Lv)%，再從高空劈下最後一刀（6 倍，周圍 5 公尺）（劍士最強奧義）", key = "R",
                job = "劍士", bar = "超究", maxLevel = 5, cooldown = 25f, radius = 5f, reach = 8f },

            // ── 弓箭手（用 ATK；ATK 看 DEX）──
            new SkillInfo { name = "雙星箭 (Double Shot)", desc = "連射兩箭攻擊 11 公尺內的一名敵人，每箭 (90+15×Lv)% 傷害", key = "Q／E",
                job = "弓箭手", bar = "二連", cooldown = 2f, reach = 11f },
            new SkillInfo { name = "箭雨 (Arrow Rain)", desc = "朝天射箭，目標周圍 3.5 公尺降下 5 波箭雨，每波 (40+12×Lv)% 木屬性傷害", key = "Q／E",
                job = "弓箭手", bar = "箭雨", element = "Wind", cooldown = 6f, radius = 3.5f, reach = 11f },
            new SkillInfo { name = "衝擊箭 (Impact Arrow)", desc = "射出一支重箭，命中後爆開：周圍 2 公尺 (160+45×Lv)% 傷害並把敵人炸飛、硬直", key = "Q／E",
                job = "弓箭手", bar = "衝擊", cooldown = 5f, radius = 2f, reach = 11f },
            new SkillInfo { name = "烈焰穿透箭 (Flame Arrow)", desc = "燃燒的箭直線貫穿 14 公尺，路線上所有敵人受到 (300+80×Lv)% 火屬性傷害", key = "Q／E",
                job = "弓箭手", bar = "烈焰", element = "Fire", cooldown = 5f, radius = 1.2f, reach = 14f },
            new SkillInfo { name = "流星箭雨 (Starfall)", desc = "光之箭雨連降 3 波，周圍 6 公尺每波 (150+110×Lv)% 光屬性傷害，最後一波擊飛（弓箭手奧義）", key = "R",
                job = "弓箭手", bar = "流星", element = "Holy", maxLevel = 5, cooldown = 20f, radius = 6f, reach = 12f },

            // ── 刺客（用 ATK；爆擊 +10%）──
            new SkillInfo { name = "影襲 (Shadow Strike)", desc = "瞬間移動到 8 公尺內敵人的背後刺擊，(200+60×Lv)% 闇屬性傷害並硬直", key = "Q／E",
                job = "刺客", bar = "影襲", element = "Dark", cooldown = 3f, reach = 8f },
            new SkillInfo { name = "毒牙連擊 (Venom Fang)", desc = "往前方快速連刺 5 下，每下 (50+15×Lv)% 木屬性傷害", key = "Q／E",
                job = "刺客", bar = "毒牙", element = "Wind", cooldown = 4f, radius = 2.6f, reach = 4f },
            new SkillInfo { name = "迴旋刃 (Spin Blade)", desc = "雙刃旋轉兩圈，周圍 2.8 公尺每圈 (100+30×Lv)% 傷害", key = "Q／E",
                job = "刺客", bar = "迴旋", cooldown = 4f, radius = 2.8f },
            new SkillInfo { name = "冰影手裏劍 (Frost Shuriken)", desc = "扇形擲出 3 枚冰手裏劍，各自貫穿 10 公尺，每枚 (100+30×Lv)% 水屬性傷害", key = "Q／E",
                job = "刺客", bar = "手裏", element = "Ice", cooldown = 5f, radius = 0.8f, reach = 10f },
            new SkillInfo { name = "千影殺 (Thousand Shadows)", desc = "化成殘影在 6 公尺內的敵人之間連斬 12 刀，每刀 (40+32×Lv)% 闇屬性傷害，最後爆開打周圍一次（3 倍）（刺客奧義，施放中無敵）", key = "R",
                job = "刺客", bar = "千影", element = "Dark", maxLevel = 5, cooldown = 25f, radius = 6f, reach = 8f },

            // ── 斧師（用 ATK；最大 HP +20%）──
            new SkillInfo { name = "旋風斧 (Whirlwind Axe)", desc = "掄斧旋轉 3 圈捲起旋風，周圍 3.5 公尺每圈 (60+18×Lv)% 木屬性傷害", key = "Q／E",
                job = "斧師", bar = "旋風", element = "Wind", cooldown = 5f, radius = 3.5f },
            new SkillInfo { name = "大地粉碎 (Earth Crush)", desc = "跳起重砸地面，周圍 3.2 公尺 (300+90×Lv)% 傷害並硬直", key = "Q／E",
                job = "斧師", bar = "粉碎", cooldown = 8f, radius = 3.2f, reach = 4f },
            new SkillInfo { name = "烈焰斧 (Flame Axe)", desc = "燃燒的斧頭往前方大範圍劈下，前方 3.4 公尺、130 度內 (350+100×Lv)% 火屬性傷害", key = "Q／E",
                job = "斧師", bar = "烈斧", element = "Fire", cooldown = 5f, radius = 3.4f, reach = 4f },
            new SkillInfo { name = "戰吼 (War Cry)", desc = "怒吼 10 秒：ATK +30%、受到的傷害 −20%，周圍 4 公尺的敵人硬直", key = "Q／E",
                job = "斧師", bar = "戰吼", cooldown = 25f, radius = 4f },
            new SkillInfo { name = "天崩斧 (Skyfall Axe)", desc = "高高躍起往目標劈下，天崩地裂：周圍 6 公尺 (300+320×Lv)% 光屬性傷害並擊飛（斧師奧義）", key = "R",
                job = "斧師", bar = "天崩", element = "Holy", maxLevel = 5, cooldown = 20f, radius = 6f, reach = 9f },

            // ── 白魔法師（用魔力；受到的傷害 −10%）──
            new SkillInfo { name = "神聖之光 (Holy Light)", desc = "光柱打在目標身上，造成 魔力×(100+40×Lv)% 光屬性傷害", key = "Q／E",
                job = "白魔法師", bar = "聖光", element = "Holy", castTime = 0.4f, cooldown = 2.5f },
            new SkillInfo { name = "聖域 (Sanctuary)", desc = "腳下展開 3.5 公尺的光之領域 6 秒：每 0.5 秒對敵人造成 魔力×(25+7.5×Lv)% 光屬性傷害，自己站在裡面每次回復 2% HP", key = "Q／E",
                job = "白魔法師", bar = "聖域", element = "Holy", cooldown = 15f, radius = 3.5f },
            new SkillInfo { name = "淨化之雨 (Purifying Rain)", desc = "目標周圍 4 公尺降下 3 波聖水，每波 魔力×(70+20×Lv)% 水屬性傷害", key = "Q／E",
                job = "白魔法師", bar = "聖雨", element = "Ice", castTime = 0.9f, cooldown = 6f, radius = 4f },
            new SkillInfo { name = "守護之光 (Guardian Light)", desc = "光之護盾 15 秒：受到的傷害 −30%，馬上回復 10% HP", key = "Q／E",
                job = "白魔法師", bar = "守護", cooldown = 30f },
            new SkillInfo { name = "審判 (Judgment)", desc = "長詠唱：天降光之劍陣，目標周圍 7 公尺 魔力×(350+250×Lv)% 光屬性傷害（白魔法師奧義）", key = "R",
                job = "白魔法師", bar = "審判", element = "Holy", maxLevel = 5, castTime = 1.6f, cooldown = 30f, radius = 7f },

            // ── 新故事才有的（內容寫在 HeroKits.cs）──
            HeroKits.Told((int)SkillId.GaleSlash), HeroKits.Told((int)SkillId.StarShield), HeroKits.Told((int)SkillId.StarBurst),
            HeroKits.Told((int)SkillId.TimeSlow), HeroKits.Told((int)SkillId.Revive), HeroKits.Told((int)SkillId.StarPrayer),
        };

        public static SkillInfo Get(int i) { return skills[i]; }

        static SkillInfo[] plain;
        /// <summary>on = 換成新故事的名字、說明、冷卻、範圍（HeroKits.cs）；false = 換回原本的</summary>
        public static void StoryNames(bool on)
        {
            if (plain == null) plain = (SkillInfo[])skills.Clone();
            for (int i = 0; i < Count; i++) skills[i] = on ? HeroKits.Told(i) ?? plain[i] : plain[i];
        }
        /// <summary>要詠唱的魔法（元素魔法＋魔法師新魔法）</summary>
        public static bool IsMagic(int i) { return i >= 0 && i < Count && skills[i].castTime > 0f; }

        /// <summary>劍士新技能（馬上放出，用 ATK）</summary>
        public static bool IsSword(int i) { return (i >= (int)SkillId.CrescentWave && i <= (int)SkillId.GoldenDragon) || (i >= (int)SkillId.BunshinKen && i <= (int)SkillId.Omnislash); }

        /// <summary>新角色的技能等級：重斬、火焰箭、雙星箭、影襲、旋風斧、神聖之光（每個職業的第一招）先會 Lv1</summary>
        public static int[] DefaultLevels()
        {
            var r = new int[Count];
            r[(int)SkillId.HeavySlash] = 1;
            r[(int)SkillId.FireLance] = 1;
            r[(int)SkillId.DoubleShot] = 1;
            r[(int)SkillId.ShadowStrike] = 1;
            r[(int)SkillId.WhirlAxe] = 1;
            r[(int)SkillId.HolyLight] = 1;
            return r;
        }

        /// <summary>舊存檔的技能比較少：補上新技能（用預設等級），原本的等級不變</summary>
        public static int[] Upgrade(int[] old)
        {
            var r = DefaultLevels();
            if (old != null) for (int i = 0; i < old.Length && i < r.Length; i++) r[i] = old[i];
            return r;
        }

        public static int SpCost(int skill, int lv)
        {
            switch ((SkillId)skill)
            {
                case SkillId.HeavySlash: return lv <= 5 ? 8 : 15;
                case SkillId.FlameBurst: return 15;
                case SkillId.Heal: return 10 + lv * 3;
                case SkillId.FireLance: return 6 + lv * 2;
                case SkillId.FrostLance: return 5 + lv * 2;
                case SkillId.StormCall: return 12 + lv * 3;
                case SkillId.WindCutter: return 9 + lv * 2;
                case SkillId.CrescentWave: return 12 + lv;
                case SkillId.SkyRend: return 18 + lv * 2;
                case SkillId.BladeDance: return 26 + lv * 2;
                case SkillId.GoldenDragon: return 45 + lv * 4;
                case SkillId.GlacialSpike: return 14 + lv * 2;
                case SkillId.ChainLightning: return 16 + lv * 2;
                case SkillId.Meteor: return 35 + lv * 4;
                case SkillId.Nova: return 60 + lv * 5;
                case SkillId.BunshinKen: return 24 + lv * 2;
                case SkillId.HuangLongKen: return 34 + lv * 3;
                case SkillId.Omnislash: return 60 + lv * 6;
                case SkillId.DoubleShot: return 10 + lv;
                case SkillId.ArrowRain: return 18 + lv * 2;
                case SkillId.ImpactArrow: return 14 + lv;
                case SkillId.FlameArrow: return 20 + lv * 2;
                case SkillId.StarfallArrows: return 50 + lv * 5;
                case SkillId.ShadowStrike: return 12 + lv;
                case SkillId.VenomFang: return 16 + lv * 2;
                case SkillId.SpinBlade: return 14 + lv;
                case SkillId.FrostShuriken: return 15 + lv * 2;
                case SkillId.ThousandShadows: return 55 + lv * 5;
                case SkillId.WhirlAxe: return 16 + lv * 2;
                case SkillId.EarthCrush: return 20 + lv * 2;
                case SkillId.FlameAxe: return 18 + lv * 2;
                case SkillId.WarCry: return 30;
                case SkillId.SkyfallAxe: return 50 + lv * 5;
                case SkillId.HolyLight: return 6 + lv * 2;
                case SkillId.Sanctuary: return 30 + lv * 3;
                case SkillId.PurifyRain: return 18 + lv * 2;
                case SkillId.GuardLight: return 35;
                case SkillId.Judgment: return 60 + lv * 5;
            }
            return 0;
        }

        /// <summary>魔法傷害倍率（乘在魔力上）</summary>
        public static float MagicMultiplier(int skill, int lv)
        {
            float told = StoryMode.On ? HeroKits.Mult(skill, lv) : 0f;
            if (told > 0f) return told;
            switch ((SkillId)skill)
            {
                case SkillId.FireLance: return 1.0f + 0.4f * lv;
                case SkillId.FrostLance: return 0.9f + 0.35f * lv;
                case SkillId.StormCall: return 0.8f + 0.3f * lv;
                case SkillId.WindCutter: return 0.9f + 0.3f * lv;
                case SkillId.GlacialSpike: return 1.3f + 0.5f * lv;
                case SkillId.ChainLightning: return 1.0f + 0.4f * lv;
                case SkillId.Meteor: return 4.0f + 1.2f * lv;
                case SkillId.Nova: return 3.5f + 2.9f * lv;
                case SkillId.HolyLight: return 1.0f + 0.4f * lv;
                case SkillId.Sanctuary: return 0.25f + 0.075f * lv;     // 每一跳（6 秒共 12 跳）
                case SkillId.PurifyRain: return 0.7f + 0.2f * lv;     // 每一波（共 3 波）
                case SkillId.Judgment: return 3.5f + 2.5f * lv;
            }
            return 1f;
        }

        /// <summary>劍士新技能的傷害倍率（乘在 ATK 上）；亂舞斬是每一刀</summary>
        public static float SwordMultiplier(int skill, int lv)
        {
            float told = StoryMode.On ? HeroKits.Mult(skill, lv) : 0f;
            if (told > 0f) return told;
            switch ((SkillId)skill)
            {
                case SkillId.CrescentWave: return 1.5f + 0.3f * lv;
                case SkillId.SkyRend: return 2.0f + 0.4f * lv;
                case SkillId.BladeDance: return 0.8f + 0.15f * lv;
                case SkillId.GoldenDragon: return 3.0f + 0.6f * lv;
                case SkillId.BunshinKen: return 1.0f + 0.16f * lv;      // 每一刀
                case SkillId.HuangLongKen: return 6.0f + 1.6f * lv;     // 劍打到地上爆發（再加 HuangSlash 那一份，全部在同一下）
                case SkillId.Omnislash: return 1.4f + 0.28f * lv;       // 每一刀
                case SkillId.DoubleShot: return 0.9f + 0.15f * lv;       // 每一箭（共 2 箭）
                case SkillId.ArrowRain: return 0.4f + 0.12f * lv;       // 每一波（共 5 波）
                case SkillId.ImpactArrow: return 1.6f + 0.45f * lv;
                case SkillId.FlameArrow: return 3.0f + 0.8f * lv;
                case SkillId.StarfallArrows: return 1.5f + 1.1f * lv;  // 每一波（共 3 波）
                case SkillId.ShadowStrike: return 2.0f + 0.6f * lv;
                case SkillId.VenomFang: return 0.5f + 0.15f * lv;        // 每一下（共 5 下）
                case SkillId.SpinBlade: return 1.0f + 0.3f * lv;        // 每一圈（共 2 圈）
                case SkillId.FrostShuriken: return 1.0f + 0.3f * lv;    // 每一枚（共 3 枚）
                case SkillId.ThousandShadows: return 0.4f + 0.32f * lv; // 每一刀（12 刀＋最後 3 倍）
                case SkillId.WhirlAxe: return 0.6f + 0.18f * lv;        // 每一圈（共 3 圈）
                case SkillId.EarthCrush: return 3.0f + 0.9f * lv;
                case SkillId.FlameAxe: return 3.5f + 1.0f * lv;
                case SkillId.SkyfallAxe: return 3.0f + 3.2f * lv;
            }
            return 1f;
        }

        // 大劍技其他幾下是上面倍率的幾倍
        public const float BunshinFinal = 2.5f, HuangSlash = 0.35f, OmniFinal = 6f;
        public const int OmniStrikes = 14;

        /// <summary>大劍技全部打在同一隻怪身上的總倍率（強度：分身劍 < 黃龍劍 < 超究武神斬）</summary>
        public static float SwordTotal(int skill, int lv)
        {
            float m = SwordMultiplier(skill, lv);
            switch ((SkillId)skill)
            {
                case SkillId.BunshinKen: return m * (5f + BunshinFinal);
                case SkillId.HuangLongKen: return m * (1f + HuangSlash);
                case SkillId.Omnislash: return m * (OmniStrikes + OmniFinal);
            }
            return m;
        }
    }
}
