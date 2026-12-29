using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    using C = EquipClass;

    /// <summary>
    /// 終極裝備 13 件（每種一件，Lv75，各有特殊效果）和飾品 23 個（兩格）。
    /// 終極裝備：極限難度的魔王會掉，也可以找鐵匠打造；飾品：9 個商店賣，14 個關卡掉或鐵匠打造。
    /// </summary>
    public static partial class EquipDatabase
    {
        public const int UltTier = 13, UltLevel = 75;

        public static bool IsUltimate(ItemData d) { return d != null && d.tier == UltTier && d.cls != C.Accessory; }

        /// <summary>終極裝備：基本數值＋特殊效果；stage ＝ 第幾關的極限魔王會掉、打造要哪一關的魔王素材</summary>
        static ItemData U(EquipClass c, string name, int stage, Element el, float r, float g, float b)
        {
            var d = new ItemData
            {
                id = Prefix[(int)c] + "_13", name = name, type = SlotOf(c), cls = c, tier = UltTier, reqLevel = UltLevel,
                jobs = ClassJobs[(int)c], stage = stage, element = el, buyPrice = 0, sellPrice = 30000, color = new Color(r, g, b),
            };
            all.Add(d);
            return d;
        }

        /// <summary>飾品：stage 0 ＝ 商店賣；1～10 ＝ 那一關會掉、打造要那一關的魔王素材</summary>
        static ItemData A(string id, string name, int lv, int jobs, int stage, int price, float r, float g, float b)
        {
            var d = new ItemData
            {
                id = "acc_" + id, name = name, type = ItemType.Accessory, cls = C.Accessory, tier = 1, reqLevel = lv,
                jobs = jobs, stage = stage, buyPrice = stage == 0 ? price : 0, sellPrice = price / 2, color = new Color(r, g, b),
            };
            all.Add(d);
            return d;
        }

        static void AddExtras()
        {
            // ── 終極武器 ──
            var u = U(C.Sword, "終焉聖劍", 5, Element.Light, 1f, 0.95f, 0.6f); u.atk = 185; u.atkPct = 10; u.steal = 3;
            u = U(C.Bow, "天穹神弓", 3, Element.Wood, 0.5f, 1f, 0.6f); u.atk = 176; u.crit = 10; u.cdr = 10;
            u = U(C.Staff, "混沌權杖", 7, Element.Dark, 0.75f, 0.4f, 1f); u.atk = 65; u.matk = 150; u.cast = 20; u.regenSp = 3;
            u = U(C.Axe, "破滅巨斧", 2, Element.Fire, 1f, 0.4f, 0.2f); u.atk = 213; u.atkPct = 10; u.hpPct = 10;
            u = U(C.Dagger, "虛空短刃", 4, Element.Water, 0.4f, 0.75f, 1f); u.atk = 140; u.crit = 15; u.steal = 5;
            // ── 終極衣服 ──
            u = U(C.Plate, "不滅聖鎧", 6, Element.None, 1f, 0.9f, 0.55f); u.def = 40; u.hpPct = 15; u.resAll = 10;
            u = U(C.Cotton, "天衣無縫", 1, Element.None, 0.95f, 0.95f, 1f); u.def = 22; u.hpPct = 12; u.regenHp = 1;
            u = U(C.Robe, "星海法袍", 7, Element.None, 0.45f, 0.5f, 1f); u.def = 18; u.matk = 45; u.sp = 80; u.cdr = 10;
            u = U(C.Vest, "幻影背心", 4, Element.None, 0.55f, 0.4f, 0.8f); u.def = 26; u.flee = 18; u.crit = 5;
            // ── 終極鞋子 ──
            u = U(C.LongBoots, "永恆長靴", 3, Element.None, 0.9f, 0.8f, 0.5f); u.def = 14; u.hpPct = 8; u.regenHp = 1;
            u = U(C.ShortBoots, "流星短靴", 5, Element.None, 0.6f, 0.85f, 1f); u.def = 9; u.flee = 15; u.speed = 12;
            u = U(C.WarBoots, "泰坦戰靴", 2, Element.None, 0.7f, 0.6f, 0.5f); u.def = 19; u.reduce = 5;
            u = U(C.Shoes, "天翔之鞋", 1, Element.None, 1f, 1f, 0.85f); u.def = 6; u.speed = 15; u.expPct = 10;

            // ── 飾品：商店賣的 9 個 ──
            const int Any = AnyJob;
            var a = A("str", "力量手環", 10, Any, 0, 3000, 1f, 0.45f, 0.35f); a.str = 3;
            a = A("agi", "迅捷手環", 10, Any, 0, 3000, 0.5f, 1f, 0.6f); a.agi = 3;
            a = A("vit", "體力手環", 10, Any, 0, 3000, 1f, 0.7f, 0.3f); a.vit = 3;
            a = A("int", "智慧手環", 10, Any, 0, 3000, 0.5f, 0.6f, 1f); a.intel = 3;
            a = A("dex", "靈巧手環", 10, Any, 0, 3000, 0.4f, 0.9f, 1f); a.dex = 3;
            a = A("luk", "幸運手環", 10, Any, 0, 3000, 1f, 0.9f, 0.4f); a.luk = 3;
            a = A("water", "水之護符", 15, Any, 0, 4000, 0.35f, 0.7f, 1f); a.resElem = Element.Water; a.resPct = 30;
            a = A("fire", "火之護符", 15, Any, 0, 4000, 1f, 0.45f, 0.25f); a.resElem = Element.Fire; a.resPct = 30;
            a = A("wood", "木之護符", 15, Any, 0, 4000, 0.45f, 0.9f, 0.35f); a.resElem = Element.Wood; a.resPct = 30;
            // ── 飾品：關卡掉、鐵匠打造的 14 個 ──
            a = A("light", "光之護符", 25, Any, 7, 6000, 1f, 0.92f, 0.5f); a.resElem = Element.Light; a.resPct = 30;
            a = A("dark", "闇之護符", 25, Any, 4, 6000, 0.7f, 0.45f, 1f); a.resElem = Element.Dark; a.resPct = 30;
            a = A("regen", "再生之戒", 25, Any, 1, 8000, 0.4f, 1f, 0.5f); a.regenHp = 2;
            a = A("medit", "冥想之戒", 25, Any, 3, 8000, 0.4f, 0.6f, 1f); a.regenSp = 3;
            a = A("wind", "疾風之羽", 30, Any, 6, 10000, 0.7f, 1f, 0.9f); a.cdr = 10;
            a = A("scholar", "學者眼鏡", 10, Any, 2, 6000, 0.85f, 0.8f, 0.6f); a.expPct = 20;
            a = A("thief", "盜賊手套", 20, Any, 3, 6000, 0.55f, 0.4f, 0.3f); a.dropPct = 30;
            a = A("vampire", "吸血鬼之牙", 35, Any, 4, 12000, 0.8f, 0.15f, 0.2f); a.steal = 5;
            a = A("blade", "劍聖徽章", 40, Sw | Ax, 5, 15000, 0.9f, 0.85f, 0.7f); a.atkPct = 10; a.str = 5;
            a = A("sage", "大魔導師耳環", 40, Bm | Wm, 7, 15000, 0.7f, 0.5f, 1f); a.matkPct = 10; a.cast = 15;
            a = A("hunter", "獵影披風", 40, Ar | As, 5, 15000, 0.3f, 0.5f, 0.35f); a.crit = 10; a.flee = 10;
            a = A("frost", "霜牙護符", 30, Any, 8, 15000, 0.6f, 0.9f, 1f); a.hpPct = 10; a.reduce = 5;
            a = A("halo", "折翼光環", 32, Any, 9, 15000, 1f, 0.9f, 0.6f); a.regenHp = 2; a.regenSp = 2; a.resAll = 5;
            a = A("star", "星核之心", 35, Any, 10, 20000, 0.7f, 0.8f, 1f); a.atkPct = 7; a.matkPct = 7; a.cdr = 7;

            foreach (var d in all) if (d.tier == UltTier || d.cls == C.Accessory) d.desc = Describe(d);
        }

        /// <summary>極限難度打完第 stage 關：12% 掉這一關的終極裝備（S 評價 20%），第 8 關以後任何一件都可能；其他難度不掉</summary>
        public static string UltimateDrop(int stage, int diff, int rank, float luck = 1f)
        {
            Ensure();
            if (diff < 2 || Random.value >= (rank == 3 ? 0.2f : 0.12f) * luck) return null;
            var pick = all.FindAll(d => IsUltimate(d) && (stage >= 8 || d.stage == stage));
            return pick.Count > 0 ? pick[Random.Range(0, pick.Count)].id : null;
        }

        /// <summary>打完第 stage 關：這一關的飾品，普通 15%、困難 25%、極限 35%</summary>
        public static string AccessoryDrop(int stage, int diff, float luck = 1f)
        {
            Ensure();
            if (Random.value >= (diff >= 2 ? 0.35f : diff == 1 ? 0.25f : 0.15f) * luck) return null;
            var pick = all.FindAll(d => d.cls == C.Accessory && d.stage == stage);
            return pick.Count > 0 ? pick[Random.Range(0, pick.Count)].id : null;
        }

        // ───────────────────────── 鐵匠打造 ─────────────────────────

        /// <summary>鐵匠能打造的：終極裝備 13 件，或關卡掉的飾品 14 個</summary>
        public static List<ItemData> Craftable(bool ultimate)
        {
            Ensure();
            return all.FindAll(d => ultimate ? IsUltimate(d) : d.cls == C.Accessory && d.stage > 0);
        }

        /// <summary>材料：終極裝備 強化石 40＋黑晶石碎片 15＋魔王素材 10；飾品 強化石 12＋魔王素材 4</summary>
        public static InvItem[] Recipe(ItemData d)
        {
            string mat = StageTask.Mat(d.stage);
            return IsUltimate(d)
                ? new[] { new InvItem(StageTask.Stone, 40), new InvItem(StageTask.Shard, 15), new InvItem(mat, 10) }
                : new[] { new InvItem(StageTask.Stone, 12), new InvItem(mat, 4) };
        }

        public static int RecipeCoins(ItemData d) { return IsUltimate(d) ? 50000 : 8000; }

        public static bool CanCraft(ItemData d, CharacterStats s, Inventory inv)
        {
            if (d == null || d.stage <= 0 || s.coins < RecipeCoins(d)) return false;
            foreach (var m in Recipe(d)) if (inv.Count(m.id) < m.count) return false;
            return true;
        }

        /// <summary>扣材料和金幣，做好的放進背包</summary>
        public static bool Craft(ItemData d, CharacterStats s, Inventory inv)
        {
            if (!CanCraft(d, s, inv)) return false;
            foreach (var m in Recipe(d)) inv.Remove(m.id, m.count);
            s.coins -= RecipeCoins(d);
            inv.Add(d.id, 1);
            return true;
        }
    }
}
