using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    using C = EquipClass;

    /// <summary>裝備的種類：武器 5 種、衣服 4 種、鞋子 4 種、頭飾 4 種，每種 12 件（第 3 批、第 5 批）。順序不要改。</summary>
    public enum EquipClass { None, Sword, Bow, Staff, Axe, Dagger, Plate, Cotton, Robe, Vest, LongBoots, ShortBoots, WarBoots, Shoes, Accessory, Helm, Hat, MageHat, Band }   // Accessory：飾品；Helm～Band：頭盔、帽子、魔法帽、頭巾（第 5 批）

    /// <summary>
    /// 156 件裝備的資料：每件有裝備等級、能用的職業、數值，武器有的帶屬性（普攻用武器的屬性）。
    /// 原本的 7 件（短劍、單手劍、大劍、護手短劍、棉襯衫、夾克、旅行者套裝）代號、價錢、數值都不變，排在各自的位置。
    /// 商店賣第 1～5 件（Lv20 以下），更好的要打關卡掉。
    /// </summary>
    public static partial class EquipDatabase   // 終極裝備、飾品、鐵匠打造在 EquipDatabaseEx.cs
    {
        public const int Tiers = 12;
        /// <summary>第 1～12 件的裝備等級</summary>
        public static readonly int[] Levels = { 1, 5, 10, 15, 20, 25, 30, 35, 40, 50, 60, 70 };
        /// <summary>商店賣到第幾件</summary>
        public const int ShopTiers = 5;

        public static readonly string[] ClassNames = { "", "劍", "弓", "法杖", "斧頭", "小刀", "鎧甲", "棉衣", "魔法衣", "背心", "長靴", "短靴", "戰靴", "鞋子", "飾品", "頭盔", "帽子", "魔法帽", "頭巾" };
        static readonly string[] Prefix = { "", "sword", "bow", "staff", "axe", "dagger", "plate", "cotton", "robe", "vest", "lboots", "sboots", "wboots", "shoes", "acc", "helm", "hat", "mhat", "band" };

        // 能用的職業（位元：1 劍士、2 弓箭手、4 黑魔法師、8 白魔法師、16 刺客、32 斧師）
        const int Sw = 1, Ar = 2, Bm = 4, Wm = 8, As = 16, Ax = 32, AnyJob = 63;
        static readonly int[] ClassJobs =
        {
            0,
            Sw, Ar, Bm | Wm, Ax | Sw, As | Ar | Sw | Bm,   // 劍、弓、法杖、斧頭、小刀
            Sw | Ax, AnyJob, Bm | Wm, As | Ar | Sw | Ax,       // 鎧甲、棉衣、魔法衣、背心
            Sw | Ar | Ax, As | Ar | Bm | Wm, Sw | Ax, AnyJob,  // 長靴、短靴、戰靴、鞋子
            AnyJob,                                            // 飾品（職業限定的另外寫在那一個上面）
            Sw | Ax, AnyJob, Bm | Wm, As | Ar | Sw | Ax,       // 頭盔、帽子、魔法帽、頭巾（第 5 批）
        };

        /// <summary>每個職業的主武器：轉職時手上、背包都沒有能用的武器，就送這種的第 1 件</summary>
        public static readonly EquipClass[] MainWeapon = { C.Sword, C.Bow, C.Staff, C.Staff, C.Dagger, C.Axe };

        static readonly List<ItemData> all = new List<ItemData>();

        public static ItemType SlotOf(EquipClass c) { return c <= C.Dagger ? ItemType.Weapon : c <= C.Vest ? ItemType.Armor : c <= C.Shoes ? ItemType.Shoes : c == C.Accessory ? ItemType.Accessory : ItemType.Head; }
        public static string Id(EquipClass c, int tier) { Ensure(); foreach (var d in all) if (d.cls == c && d.tier == tier) return d.id; return null; }
        public static List<ItemData> All { get { Ensure(); return all; } }

        public static bool IsEquip(ItemData d) { return d != null && d.cls != C.None; }
        public static bool JobCan(ItemData d, int job) { return d != null && (d.jobs & (1 << job)) != 0; }

        /// <summary>不能裝的原因（等級不夠、職業不對）；能裝回傳 null</summary>
        public static string Why(ItemData d, CharacterStats s)
        {
            if (!IsEquip(d)) return "不是裝備";
            var kit = HeroKits.OfJob(s.job);                                   // 新故事：每個人只用自己的武器（第 33 批）
            string own = kit != null ? HeroWeapons.Why(d, kit.id) : null;
            if (own != null) return own;
            if (!JobCan(d, s.job)) return JobText(d.jobs) + "才能裝";
            if (s.baseLevel < d.reqLevel) return "需要 Lv" + d.reqLevel;
            return null;
        }

        public static string JobText(int mask)
        {
            if (mask == AnyJob) return "全職業";
            var n = new List<string>();
            for (int j = 0; j < JobDatabase.Count; j++) if ((mask & (1 << j)) != 0) n.Add(JobDatabase.Names[j]);
            return string.Join("、", n.ToArray());
        }

        /// <summary>「Lv15　劍士、斧師」</summary>
        public static string Need(ItemData d) { return IsEquip(d) ? "Lv" + d.reqLevel + "　" + JobText(d.jobs) : ""; }

        /// <summary>自動換裝用的分數：魔法師看 MATK，其他看 ATK；衣服鞋子看防禦和加成</summary>
        public static int Score(ItemData d, int job)
        {
            if (!IsEquip(d)) return -1;
            bool mage = job == (int)Job.BlackMage || job == (int)Job.WhiteMage;
            if (d.type == ItemType.Weapon) return (mage ? d.matk * 2 + d.atk / 2 : d.atk) + d.crit;
            return d.def * 3 + d.hpPct + d.flee + d.crit + d.speed + d.sp / 5 + (mage ? d.matk : 0);
        }

        /// <summary>武器防具商人賣的：每種第 1～5 件，武器 → 衣服 → 鞋子</summary>
        public static List<string> ShopStock()
        {
            Ensure();
            var list = new List<string>();
            foreach (var d in all) if (d.cls == C.Accessory ? d.stage == 0 : d.tier <= ShopTiers) list.Add(d.id);   // 飾品：只賣商店那 9 個
            return list;
        }

        /// <summary>
        /// 打完關卡掉的裝備（沒掉回傳 null）：普通 6 成、困難 8 成、極限一定掉，討伐 5 成。
        /// 第幾件 ＝ 關卡 −1～＋0，困難 +2、極限 +4，S 評價再 +1（第 7 關極限拿 S，或第 8 關以後的極限，才有機會掉第 12 件）。
        /// 7 成是目前職業能用的種類。
        /// </summary>
        public static string StageDrop(int stage, int diff, bool hunt, int rank, int job, float luck = 1f)
        {
            Ensure();
            float chance = (hunt ? 0.5f : diff >= 2 ? 1f : diff == 1 ? 0.8f : 0.6f) * luck;   // luck：盜賊手套 ×1.3
            if (Random.value >= chance) return null;
            int tier = Mathf.Clamp(stage + Random.Range(-1, 1) + diff * 2 + (rank == 3 ? 1 : 0), 1, Tiers);
            var pick = new List<EquipClass>();
            bool mine = Random.value < 0.7f;
            for (int c = 1; c <= (int)C.Band; c++)   // 一般裝備＋頭飾（飾品另外掉）
                if (c != (int)C.Accessory && (!mine || (ClassJobs[c] & (1 << job)) != 0)) pick.Add((EquipClass)c);
            return Id(pick[Random.Range(0, pick.Count)], tier);
        }

        /// <summary>數值說明，例如「ATK +45」「DEF +9、HP +2%」</summary>
        public static string Describe(ItemData d)
        {
            var p = new List<string>();
            if (d.atk != 0) p.Add("ATK +" + d.atk);
            if (d.matk != 0) p.Add("MATK +" + d.matk);
            if (d.def != 0) p.Add("DEF +" + d.def);
            if (d.hpPct != 0) p.Add("HP +" + d.hpPct + "%");
            if (d.sp != 0) p.Add("SP +" + d.sp);
            if (d.flee != 0) p.Add("FLEE +" + d.flee);
            if (d.crit != 0) p.Add("CRIT +" + d.crit);
            if (d.critDmg != 0) p.Add("爆擊傷害 +" + d.critDmg + "%");
            if (d.aspd != 0) p.Add("攻速 +" + d.aspd + "%");
            if (d.speed != 0) p.Add("移動 +" + d.speed + "%");
            if (d.element != Element.None) p.Add(Elements.Names[(int)d.element] + "屬性");
            string[] st = { "STR", "AGI", "VIT", "INT", "DEX", "LUK" };
            int[] sv = { d.str, d.agi, d.vit, d.intel, d.dex, d.luk };
            for (int i = 0; i < 6; i++) if (sv[i] != 0) p.Add(st[i] + " +" + sv[i]);
            if (d.atkPct != 0) p.Add("ATK +" + d.atkPct + "%");
            if (d.matkPct != 0) p.Add("MATK +" + d.matkPct + "%");
            if (d.resAll != 0) p.Add("全屬性傷害 −" + d.resAll + "%");
            if (d.resPct != 0) p.Add(Elements.Names[(int)d.resElem] + "屬性傷害 −" + d.resPct + "%");
            if (d.reduce != 0) p.Add("受傷 −" + d.reduce + "%");
            if (d.regenHp != 0) p.Add("每 5 秒回 " + d.regenHp + "% HP");
            if (d.regenSp != 0) p.Add("每 5 秒回 " + d.regenSp + "% SP");
            if (d.cdr != 0) p.Add("技能冷卻 −" + d.cdr + "%");
            if (d.cast != 0) p.Add("詠唱 −" + d.cast + "%");
            if (d.steal != 0) p.Add("物理攻擊吸血 " + d.steal + "%");
            if (d.expPct != 0) p.Add("經驗 +" + d.expPct + "%");
            if (d.dropPct != 0) p.Add("掉寶 +" + d.dropPct + "%");
            return p.Count > 0 ? string.Join("、", p.ToArray()) : "無加成";
        }

        /// <summary>把 156 件加進道具表（ItemDatabase 呼叫）</summary>
        public static void AddAll(System.Action<ItemData> add)
        {
            Ensure();
            foreach (var d in all) add(d);
        }

        static void E(EquipClass c, int tier, string id, string name, int price, float r, float g, float b,
                      int atk = 0, int matk = 0, int def = 0, int hp = 0, int sp = 0, int flee = 0, int crit = 0, int spd = 0, Element el = Element.None)
        {
            var d = new ItemData
            {
                id = id ?? Prefix[(int)c] + "_" + tier.ToString("00"), name = name, type = SlotOf(c),
                cls = c, tier = tier, reqLevel = Levels[tier - 1], jobs = ClassJobs[(int)c],
                atk = atk, matk = matk, def = def, hpPct = hp, sp = sp, flee = flee, crit = crit, speed = spd, element = el,
                buyPrice = price, sellPrice = price / 2, color = new Color(r, g, b),
            };
            d.desc = Describe(d);
            all.Add(d);
        }

        static void Ensure()
        {
            if (all.Count > 0) return;
            // ── 劍（劍士） ──
            E(C.Sword, 1, null, "銅劍", 50, 0.72f, 0.50f, 0.30f, atk: 22);
            E(C.Sword, 2, "cutter", "單手劍", 1250, 0.75f, 0.75f, 0.90f, atk: 30);
            E(C.Sword, 3, null, "火焰劍", 1800, 1.00f, 0.45f, 0.25f, atk: 38, el: Element.Fire);
            E(C.Sword, 4, "sword", "大劍", 2400, 0.70f, 0.75f, 0.95f, atk: 45);
            E(C.Sword, 5, null, "秘銀劍", 4000, 0.60f, 0.85f, 0.95f, atk: 54);
            E(C.Sword, 6, null, "寒冰大劍", 6500, 0.35f, 0.70f, 1.00f, atk: 63, el: Element.Water);
            E(C.Sword, 7, null, "騎士劍", 9500, 0.70f, 0.75f, 1.00f, atk: 73);
            E(C.Sword, 8, null, "符文大劍", 14000, 0.85f, 0.70f, 1.00f, atk: 85);
            E(C.Sword, 9, null, "翠風之劍", 20000, 0.45f, 0.90f, 0.35f, atk: 97, el: Element.Wood);
            E(C.Sword, 10, null, "守護者之劍", 28000, 1.00f, 0.85f, 0.40f, atk: 112);
            E(C.Sword, 11, null, "聖騎士之劍", 40000, 0.92f, 0.95f, 1.00f, atk: 130);
            E(C.Sword, 12, null, "光明聖劍", 60000, 1.00f, 0.92f, 0.50f, atk: 150, el: Element.Light);
            // ── 弓（弓箭手） ──
            E(C.Bow, 1, null, "短弓", 50, 0.72f, 0.50f, 0.30f, atk: 21);
            E(C.Bow, 2, null, "長弓", 1250, 0.70f, 0.70f, 0.75f, atk: 28);
            E(C.Bow, 3, null, "翠綠之弓", 1800, 0.45f, 0.90f, 0.35f, atk: 36, el: Element.Wood);
            E(C.Bow, 4, null, "獵人弓", 2400, 0.75f, 0.78f, 0.85f, atk: 43);
            E(C.Bow, 5, null, "複合弓", 4000, 0.60f, 0.85f, 0.95f, atk: 51);
            E(C.Bow, 6, null, "火焰弓", 6500, 1.00f, 0.45f, 0.25f, atk: 60, el: Element.Fire);
            E(C.Bow, 7, null, "精靈弓", 9500, 0.70f, 0.75f, 1.00f, atk: 69);
            E(C.Bow, 8, null, "銀弓", 14000, 0.85f, 0.70f, 1.00f, atk: 81);
            E(C.Bow, 9, null, "潮汐之弓", 20000, 0.35f, 0.70f, 1.00f, atk: 92, el: Element.Water);
            E(C.Bow, 10, null, "鷹眼弓", 28000, 1.00f, 0.85f, 0.40f, atk: 106);
            E(C.Bow, 11, null, "星辰弓", 40000, 0.92f, 0.95f, 1.00f, atk: 124);
            E(C.Bow, 12, null, "聖光弓", 60000, 1.00f, 0.92f, 0.50f, atk: 142, el: Element.Light);
            // ── 法杖（黑魔法師、白魔法師） ──
            E(C.Staff, 1, null, "木杖", 50, 0.72f, 0.50f, 0.30f, atk: 8, matk: 18);
            E(C.Staff, 2, null, "魔法杖", 1250, 0.70f, 0.70f, 0.75f, atk: 10, matk: 24);
            E(C.Staff, 3, null, "水晶杖", 1800, 0.35f, 0.70f, 1.00f, atk: 13, matk: 30, el: Element.Water);
            E(C.Staff, 4, null, "賢者之杖", 2400, 0.75f, 0.78f, 0.85f, atk: 16, matk: 36);
            E(C.Staff, 5, null, "秘銀杖", 4000, 0.60f, 0.85f, 0.95f, atk: 19, matk: 43);
            E(C.Staff, 6, null, "森羅之杖", 6500, 0.45f, 0.90f, 0.35f, atk: 22, matk: 50, el: Element.Wood);
            E(C.Staff, 7, null, "巫師長杖", 9500, 0.70f, 0.75f, 1.00f, atk: 26, matk: 58);
            E(C.Staff, 8, null, "祭司權杖", 14000, 0.85f, 0.70f, 1.00f, atk: 30, matk: 68);
            E(C.Staff, 9, null, "炎獄之杖", 20000, 1.00f, 0.45f, 0.25f, atk: 34, matk: 78, el: Element.Fire);
            E(C.Staff, 10, null, "大魔導杖", 28000, 1.00f, 0.85f, 0.40f, atk: 39, matk: 90);
            E(C.Staff, 11, null, "星辰權杖", 40000, 0.92f, 0.95f, 1.00f, atk: 46, matk: 104);
            E(C.Staff, 12, null, "聖光權杖", 60000, 1.00f, 0.92f, 0.50f, atk: 52, matk: 120, el: Element.Light);
            // ── 斧頭（斧師、劍士） ──
            E(C.Axe, 1, null, "手斧", 55, 0.72f, 0.50f, 0.30f, atk: 25);
            E(C.Axe, 2, null, "伐木斧", 1375, 0.70f, 0.70f, 0.75f, atk: 34);
            E(C.Axe, 3, null, "火紋戰斧", 1980, 1.00f, 0.45f, 0.25f, atk: 44, el: Element.Fire);
            E(C.Axe, 4, null, "鐵戰斧", 2640, 0.75f, 0.78f, 0.85f, atk: 52);
            E(C.Axe, 5, null, "雙刃斧", 4400, 0.60f, 0.85f, 0.95f, atk: 62);
            E(C.Axe, 6, null, "森林巨斧", 7150, 0.45f, 0.90f, 0.35f, atk: 72, el: Element.Wood);
            E(C.Axe, 7, null, "秘銀戰斧", 10450, 0.70f, 0.75f, 1.00f, atk: 84);
            E(C.Axe, 8, null, "狂戰士之斧", 15400, 0.85f, 0.70f, 1.00f, atk: 98);
            E(C.Axe, 9, null, "怒濤戰斧", 22000, 0.35f, 0.70f, 1.00f, atk: 112, el: Element.Water);
            E(C.Axe, 10, null, "泰坦巨斧", 30800, 1.00f, 0.85f, 0.40f, atk: 129);
            E(C.Axe, 11, null, "龍骨戰斧", 44000, 0.92f, 0.95f, 1.00f, atk: 150);
            E(C.Axe, 12, null, "冥府巨斧", 66000, 0.70f, 0.45f, 1.00f, atk: 172, el: Element.Dark);
            // ── 小刀（刺客、弓箭手、劍士、黑魔法師） ──
            E(C.Dagger, 1, "knife", "短劍", 50, 0.80f, 0.80f, 0.85f, atk: 17);
            E(C.Dagger, 2, null, "鐵小刀", 1000, 0.70f, 0.70f, 0.75f, atk: 23, crit: 2);
            E(C.Dagger, 3, null, "水紋小刀", 1440, 0.35f, 0.70f, 1.00f, atk: 29, crit: 3, el: Element.Water);
            E(C.Dagger, 4, null, "秘銀小刀", 1920, 0.75f, 0.78f, 0.85f, atk: 34, crit: 3);
            E(C.Dagger, 5, null, "盜賊匕首", 3200, 0.60f, 0.85f, 0.95f, atk: 41, crit: 4);
            E(C.Dagger, 6, null, "炎舌小刀", 5200, 1.00f, 0.45f, 0.25f, atk: 47, crit: 5, el: Element.Fire);
            E(C.Dagger, 7, null, "刺客短刃", 7600, 0.70f, 0.75f, 1.00f, atk: 55, crit: 5);
            E(C.Dagger, 8, "parry_dagger", "護手短劍", 6000, 0.90f, 0.85f, 0.50f, atk: 60, crit: 6);
            E(C.Dagger, 9, null, "毒藤小刀", 16000, 0.45f, 0.90f, 0.35f, atk: 73, crit: 7, el: Element.Wood);
            E(C.Dagger, 10, null, "影縫短刃", 22400, 1.00f, 0.85f, 0.40f, atk: 84, crit: 8);
            E(C.Dagger, 11, null, "月影匕首", 32000, 0.92f, 0.95f, 1.00f, atk: 98, crit: 9);
            E(C.Dagger, 12, null, "闇夜短刃", 48000, 0.70f, 0.45f, 1.00f, atk: 113, crit: 10, el: Element.Dark);
            // ── 鎧甲（劍士、斧師） ──
            E(C.Plate, 1, null, "皮甲", 40, 0.72f, 0.50f, 0.30f, def: 3);
            E(C.Plate, 2, null, "鎖子甲", 400, 0.70f, 0.70f, 0.75f, def: 5);
            E(C.Plate, 3, null, "青銅鎧", 1000, 0.80f, 0.80f, 0.80f, def: 7);
            E(C.Plate, 4, null, "鐵鎧", 1800, 0.75f, 0.78f, 0.85f, def: 9);
            E(C.Plate, 5, null, "鋼鎧", 3000, 0.60f, 0.85f, 0.95f, def: 11, hp: 2);
            E(C.Plate, 6, null, "秘銀鎧", 4800, 0.80f, 0.80f, 0.80f, def: 13, hp: 2);
            E(C.Plate, 7, null, "騎士鎧", 7000, 0.70f, 0.75f, 1.00f, def: 15, hp: 3);
            E(C.Plate, 8, null, "白金鎧", 10000, 0.85f, 0.70f, 1.00f, def: 18, hp: 3);
            E(C.Plate, 9, null, "龍鱗鎧", 14000, 0.80f, 0.80f, 0.80f, def: 21, hp: 4);
            E(C.Plate, 10, null, "巨人之鎧", 20000, 1.00f, 0.85f, 0.40f, def: 24, hp: 5);
            E(C.Plate, 11, null, "聖騎士鎧", 28000, 0.92f, 0.95f, 1.00f, def: 28, hp: 6);
            E(C.Plate, 12, null, "神聖之鎧", 40000, 0.80f, 0.80f, 0.80f, def: 32, hp: 8);
            // ── 棉衣（全職業） ──
            E(C.Cotton, 1, "cotton_shirt", "棉襯衫", 10, 0.95f, 0.95f, 0.90f, def: 1);
            E(C.Cotton, 2, "jacket", "夾克", 500, 0.40f, 0.30f, 0.20f, def: 3);
            E(C.Cotton, 3, "traveler_suit", "旅行者套裝", 1500, 0.30f, 0.50f, 0.30f, def: 5);
            E(C.Cotton, 4, null, "厚棉衣", 1080, 0.75f, 0.78f, 0.85f, def: 6, hp: 2);
            E(C.Cotton, 5, null, "旅人外套", 1800, 0.60f, 0.85f, 0.95f, def: 7, hp: 3);
            E(C.Cotton, 6, null, "絲綢衣", 2880, 0.80f, 0.80f, 0.80f, def: 8, hp: 4);
            E(C.Cotton, 7, null, "獵人服", 4200, 0.70f, 0.75f, 1.00f, def: 9, hp: 5);
            E(C.Cotton, 8, null, "精靈衣", 6000, 0.85f, 0.70f, 1.00f, def: 11, hp: 6);
            E(C.Cotton, 9, null, "武鬥服", 8400, 0.80f, 0.80f, 0.80f, def: 12, hp: 7);
            E(C.Cotton, 10, null, "王族之服", 12000, 1.00f, 0.85f, 0.40f, def: 14, hp: 8);
            E(C.Cotton, 11, null, "龍紋衣", 16800, 0.92f, 0.95f, 1.00f, def: 16, hp: 9);
            E(C.Cotton, 12, null, "光之衣", 24000, 0.80f, 0.80f, 0.80f, def: 18, hp: 10);
            // ── 魔法衣（黑魔法師、白魔法師） ──
            E(C.Robe, 1, null, "學徒長袍", 32, 0.72f, 0.50f, 0.30f, matk: 2, def: 1, sp: 5);
            E(C.Robe, 2, null, "魔法袍", 320, 0.70f, 0.70f, 0.75f, matk: 4, def: 2, sp: 10);
            E(C.Robe, 3, null, "法師袍", 800, 0.80f, 0.80f, 0.80f, matk: 6, def: 3, sp: 15);
            E(C.Robe, 4, null, "賢者之袍", 1440, 0.75f, 0.78f, 0.85f, matk: 8, def: 4, sp: 20);
            E(C.Robe, 5, null, "絲之袍", 2400, 0.60f, 0.85f, 0.95f, matk: 10, def: 5, sp: 25);
            E(C.Robe, 6, null, "秘銀袍", 3840, 0.80f, 0.80f, 0.80f, matk: 12, def: 6, sp: 30);
            E(C.Robe, 7, null, "白魔導袍", 5600, 0.70f, 0.75f, 1.00f, matk: 15, def: 7, sp: 35);
            E(C.Robe, 8, null, "黑魔導袍", 8000, 0.85f, 0.70f, 1.00f, matk: 18, def: 8, sp: 40);
            E(C.Robe, 9, null, "星之袍", 11200, 0.80f, 0.80f, 0.80f, matk: 21, def: 9, sp: 45);
            E(C.Robe, 10, null, "大賢者之袍", 16000, 1.00f, 0.85f, 0.40f, matk: 25, def: 11, sp: 50);
            E(C.Robe, 11, null, "女神之袍", 22400, 0.92f, 0.95f, 1.00f, matk: 30, def: 13, sp: 55);
            E(C.Robe, 12, null, "神秘之袍", 32000, 0.80f, 0.80f, 0.80f, matk: 35, def: 15, sp: 60);
            // ── 背心（刺客、弓箭手、劍士、斧師） ──
            E(C.Vest, 1, null, "皮背心", 32, 0.72f, 0.50f, 0.30f, def: 2, flee: 2);
            E(C.Vest, 2, null, "布背心", 320, 0.70f, 0.70f, 0.75f, def: 3, flee: 3);
            E(C.Vest, 3, null, "鍊甲背心", 800, 0.80f, 0.80f, 0.80f, def: 5, flee: 4);
            E(C.Vest, 4, null, "獵人背心", 1440, 0.75f, 0.78f, 0.85f, def: 6, flee: 5);
            E(C.Vest, 5, null, "盜賊背心", 2400, 0.60f, 0.85f, 0.95f, def: 7, flee: 6);
            E(C.Vest, 6, null, "忍者背心", 3840, 0.80f, 0.80f, 0.80f, def: 8, flee: 7);
            E(C.Vest, 7, null, "秘銀背心", 5600, 0.70f, 0.75f, 1.00f, def: 10, flee: 8);
            E(C.Vest, 8, null, "疾風背心", 8000, 0.85f, 0.70f, 1.00f, def: 12, flee: 9);
            E(C.Vest, 9, null, "暗影背心", 11200, 0.80f, 0.80f, 0.80f, def: 14, flee: 10);
            E(C.Vest, 10, null, "精靈背心", 16000, 1.00f, 0.85f, 0.40f, def: 16, flee: 11);
            E(C.Vest, 11, null, "龍皮背心", 22400, 0.92f, 0.95f, 1.00f, def: 18, flee: 12);
            E(C.Vest, 12, null, "夜王背心", 32000, 0.80f, 0.80f, 0.80f, def: 21, flee: 13);
            // ── 長靴（劍士、弓箭手、斧師） ──
            E(C.LongBoots, 1, null, "皮長靴", 24, 0.72f, 0.50f, 0.30f, def: 1, hp: 1);
            E(C.LongBoots, 2, null, "旅人長靴", 240, 0.70f, 0.70f, 0.75f, def: 2, hp: 1);
            E(C.LongBoots, 3, null, "硬皮長靴", 600, 0.80f, 0.80f, 0.80f, def: 2, hp: 2);
            E(C.LongBoots, 4, null, "鐵扣長靴", 1080, 0.75f, 0.78f, 0.85f, def: 3, hp: 2);
            E(C.LongBoots, 5, null, "獵人長靴", 1800, 0.60f, 0.85f, 0.95f, def: 4, hp: 3);
            E(C.LongBoots, 6, null, "騎兵長靴", 2880, 0.80f, 0.80f, 0.80f, def: 5, hp: 3);
            E(C.LongBoots, 7, null, "秘銀長靴", 4200, 0.70f, 0.75f, 1.00f, def: 5, hp: 4);
            E(C.LongBoots, 8, null, "精靈長靴", 6000, 0.85f, 0.70f, 1.00f, def: 6, hp: 4);
            E(C.LongBoots, 9, null, "白金長靴", 8400, 0.80f, 0.80f, 0.80f, def: 7, hp: 5);
            E(C.LongBoots, 10, null, "龍皮長靴", 12000, 1.00f, 0.85f, 0.40f, def: 8, hp: 5);
            E(C.LongBoots, 11, null, "英雄長靴", 16800, 0.92f, 0.95f, 1.00f, def: 10, hp: 6);
            E(C.LongBoots, 12, null, "天空長靴", 24000, 0.80f, 0.80f, 0.80f, def: 11, hp: 6);
            // ── 短靴（刺客、弓箭手、黑魔法師、白魔法師） ──
            E(C.ShortBoots, 1, null, "布短靴", 24, 0.72f, 0.50f, 0.30f, def: 1, flee: 1, spd: 1);
            E(C.ShortBoots, 2, null, "皮短靴", 240, 0.70f, 0.70f, 0.75f, def: 1, flee: 2, spd: 1);
            E(C.ShortBoots, 3, null, "輕便短靴", 600, 0.80f, 0.80f, 0.80f, def: 1, flee: 3, spd: 2);
            E(C.ShortBoots, 4, null, "盜賊短靴", 1080, 0.75f, 0.78f, 0.85f, def: 2, flee: 4, spd: 2);
            E(C.ShortBoots, 5, null, "疾行短靴", 1800, 0.60f, 0.85f, 0.95f, def: 2, flee: 5, spd: 3);
            E(C.ShortBoots, 6, null, "貓步短靴", 2880, 0.80f, 0.80f, 0.80f, def: 3, flee: 6, spd: 3);
            E(C.ShortBoots, 7, null, "秘銀短靴", 4200, 0.70f, 0.75f, 1.00f, def: 3, flee: 7, spd: 4);
            E(C.ShortBoots, 8, null, "精靈短靴", 6000, 0.85f, 0.70f, 1.00f, def: 4, flee: 8, spd: 5);
            E(C.ShortBoots, 9, null, "風之短靴", 8400, 0.80f, 0.80f, 0.80f, def: 4, flee: 9, spd: 5);
            E(C.ShortBoots, 10, null, "影行短靴", 12000, 1.00f, 0.85f, 0.40f, def: 5, flee: 10, spd: 6);
            E(C.ShortBoots, 11, null, "天馬短靴", 16800, 0.92f, 0.95f, 1.00f, def: 6, flee: 11, spd: 7);
            E(C.ShortBoots, 12, null, "神速短靴", 24000, 0.80f, 0.80f, 0.80f, def: 7, flee: 12, spd: 8);
            // ── 戰靴（劍士、斧師） ──
            E(C.WarBoots, 1, null, "皮戰靴", 26, 0.72f, 0.50f, 0.30f, def: 1);
            E(C.WarBoots, 2, null, "青銅戰靴", 264, 0.70f, 0.70f, 0.75f, def: 2);
            E(C.WarBoots, 3, null, "鐵戰靴", 660, 0.80f, 0.80f, 0.80f, def: 3);
            E(C.WarBoots, 4, null, "鋼戰靴", 1188, 0.75f, 0.78f, 0.85f, def: 4);
            E(C.WarBoots, 5, null, "重裝戰靴", 1980, 0.60f, 0.85f, 0.95f, def: 5);
            E(C.WarBoots, 6, null, "秘銀戰靴", 3168, 0.80f, 0.80f, 0.80f, def: 6);
            E(C.WarBoots, 7, null, "騎士戰靴", 4620, 0.70f, 0.75f, 1.00f, def: 7);
            E(C.WarBoots, 8, null, "白金戰靴", 6600, 0.85f, 0.70f, 1.00f, def: 8);
            E(C.WarBoots, 9, null, "龍鱗戰靴", 9240, 0.80f, 0.80f, 0.80f, def: 9);
            E(C.WarBoots, 10, null, "巨人戰靴", 13200, 1.00f, 0.85f, 0.40f, def: 11);
            E(C.WarBoots, 11, null, "聖騎士戰靴", 18480, 0.92f, 0.95f, 1.00f, def: 13);
            E(C.WarBoots, 12, null, "神聖戰靴", 26400, 0.80f, 0.80f, 0.80f, def: 15);
            // ── 鞋子（全職業） ──
            E(C.Shoes, 1, null, "涼鞋", 22, 0.72f, 0.50f, 0.30f, spd: 2);
            E(C.Shoes, 2, null, "布鞋", 216, 0.70f, 0.70f, 0.75f, def: 1, spd: 2);
            E(C.Shoes, 3, null, "皮鞋", 540, 0.80f, 0.80f, 0.80f, def: 1, spd: 3);
            E(C.Shoes, 4, null, "跑步鞋", 972, 0.75f, 0.78f, 0.85f, def: 1, spd: 4);
            E(C.Shoes, 5, null, "輕羽鞋", 1620, 0.60f, 0.85f, 0.95f, def: 2, spd: 4);
            E(C.Shoes, 6, null, "旅行鞋", 2592, 0.80f, 0.80f, 0.80f, def: 2, spd: 5);
            E(C.Shoes, 7, null, "舞鞋", 3780, 0.70f, 0.75f, 1.00f, def: 2, spd: 6);
            E(C.Shoes, 8, null, "精靈之鞋", 5400, 0.85f, 0.70f, 1.00f, def: 3, spd: 6);
            E(C.Shoes, 9, null, "疾風之鞋", 7560, 0.80f, 0.80f, 0.80f, def: 3, spd: 7);
            E(C.Shoes, 10, null, "流星之鞋", 10800, 1.00f, 0.85f, 0.40f, def: 4, spd: 8);
            E(C.Shoes, 11, null, "天使之鞋", 15120, 0.92f, 0.95f, 1.00f, def: 4, spd: 9);
            E(C.Shoes, 12, null, "神行之鞋", 21600, 0.80f, 0.80f, 0.80f, def: 5, spd: 10);
            AddHeadgear(); // 頭飾 48 件＋終極頭飾 4 件（EquipDatabaseHead.cs，第 5 批）
            AddExtras();   // 終極裝備 13 件、飾品 20 個（EquipDatabaseEx.cs）
        }
    }
}
