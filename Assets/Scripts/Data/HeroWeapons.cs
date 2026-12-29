using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 每個人自己的武器（第 33 批）。數值和效果是固定的，不會隨機；拿著它戰鬥會慢慢學會它的招式，
    /// 熟練到 100% 以後，換別把武器也能用。舊的武器留在背包，可以賣掉。
    /// </summary>
    public static class HeroWeapons
    {
        public class Weapon
        {
            public ItemData item;
            public int quality, need;    // 品質 0～5；打中幾下才會完全熟練
            public SkillId teaches;
            public int teachLevel;       // 幾等以後才用得出那一招
            public string effect;        // 特別的效果（給人看的字）
        }

        public static readonly string[] Quality = { "普通", "精良", "稀有", "史詩", "傳說", "神話" };
        static readonly Color[] bright = { Color.white, new Color(0.45f, 0.92f, 0.45f), new Color(0.40f, 0.72f, 1f), new Color(0.78f, 0.48f, 1f), new Color(1f, 0.66f, 0.22f), new Color(1f, 0.36f, 0.34f) };
        static readonly Color[] inked = { new Color(0.36f, 0.30f, 0.26f), new Color(0.16f, 0.48f, 0.20f), new Color(0.12f, 0.36f, 0.68f), new Color(0.46f, 0.20f, 0.66f), new Color(0.72f, 0.38f, 0.04f), new Color(0.74f, 0.12f, 0.12f) };

        static readonly Dictionary<string, Weapon> all = new Dictionary<string, Weapon>();

        /// <summary>品質的顏色。paper = 畫在紙上（深一點才看得清楚）</summary>
        public static Color Tone(ItemData d, bool paper, Color plain)
        {
            var w = d != null ? Get(d.id) : null;
            return w == null ? plain : (paper ? inked : bright)[w.quality];
        }

        public static Weapon Get(string id) { Ensure(); Weapon w; return id != null && all.TryGetValue(id, out w) ? w : null; }
        public static void AddAll(System.Action<ItemData> add) { Ensure(); foreach (var w in all.Values) add(w.item); }

        static void W(string id, string hero, int job, string name, int quality, int level, int price, Color color, SkillId teaches, int teachLevel, int need, string effect,
                      int atk = 0, int matk = 0, int crit = 0, int critDmg = 0, int aspd = 0, int cast = 0, int cdr = 0, Element el = Element.None)
        {
            var d = new ItemData
            {
                id = id, name = name, type = ItemType.Weapon, cls = job == 0 ? EquipClass.Sword : EquipClass.Staff, tier = 1 + quality * 2, reqLevel = level, jobs = 1 << job,
                atk = atk, matk = matk, crit = crit, critDmg = critDmg, aspd = aspd, cast = cast, cdr = cdr, element = el, hero = hero, buyPrice = price, sellPrice = 0, color = color,
            };
            d.desc = EquipDatabase.Describe(d) + (effect != null ? "。" + effect : "");
            all.Add(id, new Weapon { item = d, quality = quality, teaches = teaches, teachLevel = teachLevel, need = need, effect = effect });
        }

        static void Ensure()
        {
            if (all.Count > 0) return;
            // ── 艾倫的劍 ──
            W("al_sword_1", "", 0, "旅人之劍", 0, 1, 250, new Color(0.80f, 0.78f, 0.74f), SkillId.GaleSlash, 2, 60, null, atk: 22);
            W("al_sword_2", "", 0, "蒼風之刃", 2, 5, 2000, new Color(0.45f, 0.85f, 1f), SkillId.BladeDance, 5, 90, null, atk: 48, crit: 3, aspd: 12);
            W("al_sword_3", "", 0, "赤炎魔劍", 3, 12, 5000, new Color(1f, 0.48f, 0.25f), SkillId.FlameBurst, 12, 120, "普通攻擊會讓敵人燃燒", atk: 96, crit: 5, el: Element.Fire);
            W("al_sword_4", "", 0, "月影之劍", 4, 28, 60000, new Color(0.62f, 0.60f, 1f), SkillId.BunshinKen, 28, 150, "完美閃避的時候，會有一個分身替你還擊", atk: 185, crit: 10, critDmg: 15, aspd: 8);
            W("al_sword_5", "", 0, "星界聖劍", 5, 50, 0, new Color(1f, 0.95f, 0.75f), SkillId.Omnislash, 50, 200, "星魂共鳴：每次打中多得到星魂。星界解放：覺醒的時候，每一劍飛出兩道劍氣", atk: 350, matk: 120, crit: 15, critDmg: 35, aspd: 10, el: Element.Light);
            // ── 莉雅的法杖 ──
            W("li_staff_1", "liya", 3, "見習法杖", 0, 1, 250, new Color(0.82f, 0.74f, 0.62f), SkillId.HolyLight, 1, 60, null, atk: 8, matk: 20);
            W("li_staff_2", "liya", 3, "藍月法杖", 2, 5, 2000, new Color(0.45f, 0.75f, 1f), SkillId.Sanctuary, 5, 90, null, atk: 14, matk: 44, cast: 10);
            W("li_staff_3", "liya", 3, "星詠權杖", 3, 12, 5000, new Color(0.75f, 0.65f, 1f), SkillId.Meteor, 12, 120, "星辰飛彈多飛出一顆星星", atk: 24, matk: 88, cast: 10, cdr: 5, el: Element.Light);
            W("li_staff_4", "liya", 3, "永恆之杖", 4, 28, 60000, new Color(1f, 0.82f, 0.45f), SkillId.Revive, 28, 150, "放出治療以後，夥伴還會再慢慢回復 5 秒", atk: 40, matk: 170, cast: 15, cdr: 8, el: Element.Light);
            W("li_staff_5", "liya", 3, "天穹星杖", 5, 50, 0, new Color(0.85f, 0.95f, 1f), SkillId.Judgment, 50, 200, "換星以後的下一招，會同時治療夥伴和傷害敵人", atk: 90, matk: 320, crit: 10, cast: 20, cdr: 10, el: Element.Light);
        }

        // ───────────────────────── 誰能用 ─────────────────────────

        /// <summary>新故事：這個人不能裝這把武器的原因；可以裝回傳 null</summary>
        public static string Why(ItemData d, string who)
        {
            if (!StoryMode.On || d == null || d.type != ItemType.Weapon) return null;
            var kit = HeroKits.Of(who);
            if (kit == null) return null;
            if (d.id == "knife" && who == null) return null;      // 還沒拿到劍之前，家裡的小刀
            return d.hero == (who ?? "") ? null : kit.weaponWord;
        }

        /// <summary>手上、背包裡有沒有這一把</summary>
        public static bool Owned(string id)
        {
            foreach (var p in PlayerController.Members) if (p.inventory.weaponId == id || p.inventory.Count(id) > 0) return true;
            foreach (var m in Party.Roster) if (m.inventory != null && (m.inventory.weaponId == id || m.inventory.Count(id) > 0)) return true;
            return false;
        }

        /// <summary>讀檔、加入隊伍時：手上不是自己的武器就放回背包，換上自己最好的一把；一把都沒有就給適合等級的那一把</summary>
        public static void Fit(PlayerController p)
        {
            var kit = HeroKits.Of(p.memberId);
            if (kit == null || (p.memberId == null && !StoryMode.Has(1))) return;      // 還沒去過伯恩的店：照舊拿小刀
            var inv = p.inventory;
            var now = ItemDatabase.Get(inv.weaponId);
            if (now != null && now.hero == (p.memberId ?? "")) return;
            if (!string.IsNullOrEmpty(inv.weaponId)) inv.Add(inv.weaponId, 1);
            string best = null;
            foreach (var id in kit.weapons) if (inv.Count(id) > 0 && p.stats.baseLevel >= ItemDatabase.Get(id).reqLevel) best = id;
            if (best != null) inv.Remove(best, 1);
            else foreach (var id in kit.weapons) if (p.stats.baseLevel >= ItemDatabase.Get(id).reqLevel) best = id;
            inv.weaponId = best;
            p.RecalcEquip();
        }

        // ───────────────────────── 熟練 ─────────────────────────

        static readonly Dictionary<string, int> hits = new Dictionary<string, int>();
        /// <summary>拿著武器才用得出來的招式（還沒熟練）；收起武器就用不了</summary>
        static readonly HashSet<int> lent = new HashSet<int>();

        public static void Reset() { hits.Clear(); lent.Clear(); }
        public static float Mastery(string id) { var w = Get(id); int n; return w == null || !hits.TryGetValue(id, out n) ? 0f : Mathf.Clamp01(n / (float)w.need); }
        /// <summary>這一招是靠手上的武器借來的，還沒有真的學會</summary>
        public static bool Lent(int skill) { return lent.Contains(skill); }
        /// <summary>真的學會了（劇情、熟練）：收起武器也不會忘</summary>
        public static void Own(int skill) { lent.Remove(skill); }

        /// <summary>用這把武器打中一下</summary>
        public static void Hit(PlayerController p)
        {
            var w = Get(p.inventory.weaponId);
            if (w == null || p.stats.baseLevel < w.teachLevel) return;
            int n; hits.TryGetValue(w.item.id, out n);
            if (n >= w.need) return;
            hits[w.item.id] = ++n;
            if (n < w.need) return;
            Own((int)w.teaches);
            GameUI.Whisper("「" + w.item.name + "」完全熟練了。以後換別的武器，也能用「" + SkillDatabase.Get((int)w.teaches).name + "」。");
            GameAudio.Sfx("levelup", 0.7f);
        }

        /// <summary>換武器、升級以後：手上這把武器的招式現在能不能用</summary>
        public static void Refresh(PlayerController p)
        {
            var kit = HeroKits.Of(p.memberId);
            if (kit == null || p.skillLevels == null) return;
            foreach (var id in kit.weapons)
            {
                var w = Get(id);
                int i = (int)w.teaches;
                bool can = p.inventory.weaponId == id && p.stats.baseLevel >= w.teachLevel;
                if (can && p.skillLevels[i] <= 0)
                {
                    p.skillLevels[i] = 1;
                    lent.Add(i);
                    int k = p.Mine ? p.AutoSlot(i) : -1;
                    if (p.Mine && GameUI.Instance != null) GameUI.Whisper("握著「" + w.item.name + "」，手自己會了「" + SkillDatabase.Get(i).name + "」。" + (k >= 0 ? "按 " + PlayerController.SlotName(k) + " 使用。" : ""));
                }
                else if (!can && lent.Contains(i) && Mastery(id) < 1f)
                {
                    p.stats.skillPoints += Mathf.Max(0, p.skillLevels[i] - 1);
                    p.skillLevels[i] = 0;
                    lent.Remove(i);
                }
            }
        }

        // ───────────────────────── 存檔 ─────────────────────────

        public static void Export(StorySave d)
        {
            var a = new List<string>(); var b = new List<int>();
            foreach (var x in hits) { a.Add(x.Key); b.Add(x.Value); }
            d.masterId = a.ToArray(); d.masterHit = b.ToArray(); d.lent = new List<int>(lent).ToArray();
        }

        public static void Import(StorySave d)
        {
            Reset();
            if (d == null || d.masterId == null) return;
            for (int i = 0; i < d.masterId.Length && i < d.masterHit.Length; i++) hits[d.masterId[i]] = d.masterHit[i];
            foreach (int i in d.lent ?? new int[0]) lent.Add(i);
        }
    }
}
