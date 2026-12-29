using UnityEngine;

namespace AstralJourney
{
    using C = EquipClass;

    /// <summary>
    /// 第 5 批「頭飾」：頭盔、帽子、魔法帽、頭巾 4 種，每種 12 件（裝備等級、價錢跟戰靴一樣），再加每種 1 件終極（Lv75）。
    /// 頭盔＝防禦和最大 HP、帽子＝全職業加 SP、魔法帽＝魔攻和 SP、頭巾＝爆擊和閃避。
    /// </summary>
    public static partial class EquipDatabase
    {
        static readonly int[] HeadPrice = { 26, 264, 660, 1188, 1980, 3168, 4620, 6600, 9240, 13200, 18480, 26400 };
        static readonly float[,] HeadColor =
        {
            { 0.72f, 0.50f, 0.30f }, { 0.70f, 0.70f, 0.75f }, { 0.80f, 0.80f, 0.80f }, { 0.75f, 0.78f, 0.85f },
            { 0.60f, 0.85f, 0.95f }, { 0.80f, 0.80f, 0.80f }, { 0.70f, 0.75f, 1.00f }, { 0.85f, 0.70f, 1.00f },
            { 0.80f, 0.80f, 0.80f }, { 1.00f, 0.85f, 0.40f }, { 0.92f, 0.95f, 1.00f }, { 0.80f, 0.80f, 0.80f },
        };

        static void AddHeadgear()
        {
            // ── 頭盔（劍士、斧師） ──
            string[] helm = { "皮盔", "青銅盔", "鐵盔", "鋼盔", "重裝頭盔", "秘銀頭盔", "騎士頭盔", "白金頭盔", "龍鱗頭盔", "巨人頭盔", "聖騎士頭盔", "神聖頭盔" };
            int[] helmDef = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 13, 15 };
            int[] helmHp = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 5 };
            for (int i = 0; i < Tiers; i++) Head(C.Helm, i, helm[i], def: helmDef[i], hp: helmHp[i]);
            // ── 帽子（全職業） ──
            string[] hat = { "草帽", "布帽", "皮帽", "旅人帽", "羽毛帽", "冒險家帽", "紳士帽", "精靈帽", "獵人帽", "星光帽", "天使帽", "神祕之帽" };
            int[] hatDef = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 5 };
            for (int i = 0; i < Tiers; i++) Head(C.Hat, i, hat[i], def: hatDef[i], sp: (i + 1) * 5);
            // ── 魔法帽（黑魔法師、白魔法師） ──
            string[] mhat = { "學徒帽", "見習法師帽", "法師帽", "咒術師帽", "元素帽", "秘法帽", "賢者帽", "月光法帽", "星辰法帽", "大法師帽", "魔導帽", "神祕魔導帽" };
            int[] mhatDef = { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4 };
            for (int i = 0; i < Tiers; i++) Head(C.MageHat, i, mhat[i], def: mhatDef[i], matk: (i + 1) * 3, sp: (i + 1) * 4);
            // ── 頭巾（刺客、弓箭手、劍士、斧師） ──
            string[] band = { "布頭巾", "麻頭巾", "皮頭帶", "迅捷頭巾", "獵人頭巾", "影頭巾", "疾風頭帶", "忍者頭巾", "刺客頭巾", "夜行頭巾", "幻影頭巾", "神速頭巾" };
            int[] bandDef = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6 };
            int[] bandCrit = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7 };
            int[] bandFlee = { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6 };
            for (int i = 0; i < Tiers; i++) Head(C.Band, i, band[i], def: bandDef[i], crit: bandCrit[i], flee: bandFlee[i]);

            // ── 終極頭飾（極限魔王掉、鐵匠打造；說明文字在 AddExtras 最後一起寫） ──
            var u = U(C.Helm, "熾天使聖盔", 6, Element.None, 1f, 0.9f, 0.55f); u.def = 20; u.hpPct = 10; u.reduce = 5;
            u = U(C.Hat, "光輝王冠", 2, Element.None, 1f, 0.95f, 0.6f); u.def = 8; u.sp = 80; u.expPct = 15; u.dropPct = 15;
            u = U(C.MageHat, "月輪魔導帽", 5, Element.None, 0.55f, 0.4f, 1f); u.def = 7; u.matk = 45; u.matkPct = 8; u.cast = 15;
            u = U(C.Band, "虛影頭環", 3, Element.None, 0.7f, 0.5f, 1f); u.def = 10; u.crit = 12; u.flee = 12; u.atkPct = 5;
        }

        /// <summary>第 i+1 件頭飾：裝備等級、價錢、顏色照表，數值由呼叫的地方給</summary>
        static void Head(EquipClass c, int i, string name, int matk = 0, int def = 0, int hp = 0, int sp = 0, int flee = 0, int crit = 0)
        {
            E(c, i + 1, null, name, HeadPrice[i], HeadColor[i, 0], HeadColor[i, 1], HeadColor[i, 2], matk: matk, def: def, hp: hp, sp: sp, flee: flee, crit: crit);
        }
    }
}
