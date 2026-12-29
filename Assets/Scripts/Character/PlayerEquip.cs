using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 主角的裝備（第 3 批）：武器、衣服、鞋子三格；裝備等級和職業限制；
    /// 裝備的數值加到能力值；換職業時卸下不能用的、換上背包裡能用的最好的。
    /// </summary>
    public partial class PlayerController
    {
        public const int SlotCount = 6, Acc1 = 3, Acc2 = 4, Head = 5;   // 0 武器、1 衣服、2 鞋子、3 飾品第 1 格、4 飾品第 2 格、5 頭飾（第 5 批）
        static readonly ItemType[] SlotTypes = { ItemType.Weapon, ItemType.Armor, ItemType.Shoes, ItemType.Accessory, ItemType.Accessory, ItemType.Head };

        /// <summary>普攻的屬性 ＝ 武器的屬性（沒裝武器、武器沒屬性 ＝ 無屬性）</summary>
        public Element WeaponElement { get { var w = ItemDatabase.Get(inventory.weaponId); return w != null ? w.element : Element.None; } }

        /// <summary>這一格現在裝的東西的代號（沒裝 ＝ 空字串）</summary>
        public string SlotId(ItemType t) { return SlotAt(SlotIndex(t)); }

        /// <summary>這種裝備放第幾格（飾品 = 第 1 格）</summary>
        static int SlotIndex(ItemType t) { return t == ItemType.Weapon ? 0 : t == ItemType.Armor ? 1 : t == ItemType.Shoes ? 2 : t == ItemType.Accessory ? Acc1 : t == ItemType.Head ? Head : -1; }

        /// <summary>第 k 格現在裝的東西的代號（沒裝 ＝ 空字串）</summary>
        public string SlotAt(int k)
        {
            switch (k)
            {
                case 0: return inventory.weaponId;
                case 1: return inventory.armorId;
                case 2: return inventory.shoesId;
                case Acc1: return inventory.acc1Id ?? "";
                case Acc2: return inventory.acc2Id ?? "";
                case Head: return inventory.headId ?? "";
                default: return "";
            }
        }

        void SetSlotAt(int k, string id)
        {
            if (k == 0) inventory.weaponId = id;
            else if (k == 1) inventory.armorId = id;
            else if (k == 2) inventory.shoesId = id;
            else if (k == Acc1) inventory.acc1Id = id;
            else if (k == Acc2) inventory.acc2Id = id;
            else if (k == Head) inventory.headId = id;
        }

        /// <summary>身上穿戴著幾個這個（鐵匠視窗顯示持有數用）</summary>
        public int Wearing(string id) { int n = 0; for (int k = 0; k < SlotCount; k++) if (SlotAt(k) == id) n++; return n; }

        /// <summary>能裝、又比身上那件好（關卡獎勵用：好的就直接換上）</summary>
        public bool Better(string id)
        {
            var d = ItemDatabase.Get(id);
            if (EquipDatabase.Why(d, stats) != null || d.type == ItemType.Accessory) return false;   // 飾品讓玩家自己選
            return EquipDatabase.Score(d, stats.job) > EquipDatabase.Score(ItemDatabase.Get(SlotId(d.type)), stats.job);
        }

        /// <summary>三格裝備的數值加總到能力值（RecalcEquip 呼叫）</summary>
        void ApplyEquipStats()
        {
            var s = stats;
            s.equipAtk = s.equipMatk = s.equipDef = s.equipHpPct = s.equipSp = s.equipFlee = s.equipCrit = s.equipSpeed = 0;
            s.equipStr = s.equipAgi = s.equipVit = s.equipInt = s.equipDex = s.equipLuk = 0;
            s.equipAtkPct = s.equipMatkPct = s.equipResAll = s.equipReduce = s.equipRegenHp = s.equipRegenSp = s.equipCdr = s.equipCast = s.equipSteal = s.equipExp = s.equipDrop = s.equipAspd = s.equipCritDmg = 0;
            if (s.equipRes == null || s.equipRes.Length != 6) s.equipRes = new int[6];
            for (int i = 0; i < 6; i++) s.equipRes[i] = 0;
            for (int k = 0; k < SlotCount; k++)
            {
                var d = ItemDatabase.Get(SlotAt(k));
                if (d == null) continue;
                s.equipAtk += d.atk; s.equipMatk += d.matk; s.equipDef += d.def; s.equipHpPct += d.hpPct;
                s.equipSp += d.sp; s.equipFlee += d.flee; s.equipCrit += d.crit; s.equipSpeed += d.speed;
                s.equipStr += d.str; s.equipAgi += d.agi; s.equipVit += d.vit; s.equipInt += d.intel; s.equipDex += d.dex; s.equipLuk += d.luk;
                s.equipAtkPct += d.atkPct; s.equipMatkPct += d.matkPct; s.equipResAll += d.resAll; s.equipReduce += d.reduce;
                s.equipRegenHp += d.regenHp; s.equipRegenSp += d.regenSp; s.equipCdr += d.cdr; s.equipCast += d.cast;
                s.equipSteal += d.steal; s.equipExp += d.expPct; s.equipDrop += d.dropPct; s.equipAspd += d.aspd; s.equipCritDmg += d.critDmg;
                if (d.resPct != 0) s.equipRes[(int)d.resElem] += d.resPct;
            }
            if (anim3d != null) anim3d.SetLoopSpeed("run", RunSpeed / RunAnimSpeed);   // 鞋子加速時，跑步動作也跟著變快，腳才不會滑
        }

        /// <summary>沒有變慢時的跑步速度（鞋子的移動加成算進去）</summary>
        float RunSpeed { get { return MoveSpeed * (1f + stats.equipSpeed / 100f); } }

        /// <summary>
        /// 換職業以後：新職業不能用的裝備卸下放回背包；空著的格子換上背包裡能用的最好的；
        /// 還是沒有武器的話，轉職官送一把這個職業主武器的第 1 件。
        /// </summary>
        void FixEquipForJob()
        {
            Color c = new Color(1f, 0.85f, 0.5f);
            for (int k = 0; k < SlotCount; k++)
            {
                var cur = ItemDatabase.Get(SlotAt(k));
                if (cur != null && EquipDatabase.Why(cur, stats) != null)
                {
                    inventory.Add(cur.id, 1);
                    SetSlotAt(k, "");
                    GameManager.Log(JobDatabase.Names[stats.job] + "不能用「" + cur.name + "」，放回背包", c);
                }
                if (k == Acc1 || k == Acc2 || !string.IsNullOrEmpty(SlotAt(k))) continue;   // 飾品不自動戴
                string best = BestInBag(SlotTypes[k]);
                if (best == null) continue;
                inventory.Remove(best, 1);
                SetSlotAt(k, best);
                GameManager.Log("換上「" + ItemDatabase.Get(best).name + "」", c);
            }
            if (string.IsNullOrEmpty(inventory.weaponId))
            {
                string gift = EquipDatabase.Id(EquipDatabase.MainWeapon[stats.job], 1);
                inventory.weaponId = gift;
                GameManager.Log("席拉送你一把「" + ItemDatabase.Get(gift).name + "」", c);
            }
        }

        /// <summary>背包裡這一格能用的最好的裝備（沒有回傳 null）</summary>
        string BestInBag(ItemType t)
        {
            string best = null; int top = -1;
            foreach (var it in inventory.items)
            {
                var d = ItemDatabase.Get(it.id);
                if (d == null || d.type != t || EquipDatabase.Why(d, stats) != null) continue;
                int sc = EquipDatabase.Score(d, stats.job);
                if (sc > top) { top = sc; best = d.id; }
            }
            return best;
        }

        // ───────────────────────── 飾品格、特殊效果（追加） ─────────────────────────

        /// <summary>裝到第 k 格（飾品可以指定第 1 或第 2 格），原本那件放回背包；兩格不能戴一樣的飾品</summary>
        public bool EquipAt(string id, int k)
        {
            var d = ItemDatabase.Get(id);
            if (k < 0 || k >= SlotCount || d == null || SlotTypes[k] != d.type) return false;
            string why = EquipDatabase.Why(d, stats);
            if (why == null && d.type == ItemType.Accessory && SlotAt(k == Acc1 ? Acc2 : Acc1) == id) why = "另一格已經戴著一樣的";
            if (why != null)
            {
                GameManager.Log("不能裝備「" + d.name + "」：" + why, new Color(1f, 0.6f, 0.5f));
                return false;
            }
            if (!inventory.Remove(id, 1)) return false;
            string old = SlotAt(k);
            if (!string.IsNullOrEmpty(old)) inventory.Add(old, 1);
            SetSlotAt(k, id);
            RecalcEquip();
            return true;
        }

        /// <summary>按「裝備」時放哪一格：飾品先放空的那格，兩格都有就換第 1 格</summary>
        int SlotFor(ItemData d)
        {
            if (d.type != ItemType.Accessory) return SlotIndex(d.type);
            return string.IsNullOrEmpty(inventory.acc1Id) ? Acc1 : string.IsNullOrEmpty(inventory.acc2Id) ? Acc2 : Acc1;
        }

        /// <summary>卸下第 k 格，放回背包</summary>
        public void UnequipAt(int k)
        {
            string old = SlotAt(k);
            if (!string.IsNullOrEmpty(old))
            {
                inventory.Add(old, 1);
                SetSlotAt(k, "");
            }
            RecalcEquip();
        }

        float regenT;

        /// <summary>每幀（UpdateJob 呼叫）：再生之戒、天衣無縫等每 5 秒回 HP、SP</summary>
        void UpdateEquip(float dt)
        {
            if (IsDead || (stats.equipRegenHp <= 0 && stats.equipRegenSp <= 0)) return;
            regenT += dt;
            if (regenT < 5f) return;
            regenT = 0f;
            if (stats.equipRegenHp > 0 && stats.hp < stats.MaxHP)
            {
                int v = Mathf.Max(1, stats.MaxHP * stats.equipRegenHp / 100);
                stats.hp = Mathf.Min(stats.MaxHP, stats.hp + v);
                FloatingText.Spawn(HeadPos, "+" + v, Combat.HealColor);
            }
            if (stats.equipRegenSp > 0) stats.sp = Mathf.Min(stats.MaxSP, stats.sp + Mathf.Max(1, stats.MaxSP * stats.equipRegenSp / 100));
        }

        /// <summary>物理攻擊吸血：打出的傷害的 equipSteal% 變成自己的 HP（Combat 呼叫）</summary>
        public void LifeSteal(int dmg)
        {
            if (stats.equipSteal <= 0 || IsDead) return;
            int v = dmg * stats.equipSteal / 100;
            if (v > 0) stats.hp = Mathf.Min(stats.MaxHP, stats.hp + v);
        }

        /// <summary>被屬性 e 的魔物打到的傷害倍率（護符、不滅聖鎧；最低 ×0.2）</summary>
        public float ResistMult(Element e)
        {
            int r = stats.equipResAll + (e != Element.None && stats.equipRes != null ? stats.equipRes[(int)e] : 0);
            return Mathf.Max(0.2f, 1f - r / 100f);
        }

        /// <summary>掉寶機率的倍率（盜賊手套 ×1.3）</summary>
        public static float Luck { get { return Instance != null ? 1f + Instance.stats.equipDrop / 100f : 1f; } }

        /// <summary>技能冷卻跑多快（冷卻 −10% ＝ 快 1.11 倍）</summary>
        public float CdSpeed { get { return 1f / Mathf.Max(0.5f, 1f - (stats.equipCdr + KitCdr) / 100f); } }

        /// <summary>打怪經驗加成（學者眼鏡 +20%）</summary>
        public long ExpBonus(long exp) { return exp + exp * stats.equipExp / 100; }

        /// <summary>能力值視窗用：裝備的能力值加成和特殊效果</summary>
        public string EquipSummary()
        {
            var s = stats;
            var p = new List<string>();
            string[] st = { "STR", "AGI", "VIT", "INT", "DEX", "LUK" };
            int[] sv = { s.equipStr, s.equipAgi, s.equipVit, s.equipInt, s.equipDex, s.equipLuk };
            for (int i = 0; i < 6; i++) if (sv[i] != 0) p.Add(st[i] + "+" + sv[i]);
            if (s.equipAtkPct != 0) p.Add("ATK+" + s.equipAtkPct + "%");
            if (s.equipMatkPct != 0) p.Add("MATK+" + s.equipMatkPct + "%");
            if (s.equipResAll != 0) p.Add("全屬性−" + s.equipResAll + "%");
            for (int e = 1; e < 6; e++) if (s.equipRes[e] != 0) p.Add(Elements.Names[e] + "屬性−" + s.equipRes[e] + "%");
            if (s.equipReduce != 0) p.Add("受傷−" + s.equipReduce + "%");
            if (s.equipRegenHp != 0) p.Add("HP 回復 " + s.equipRegenHp + "%/5秒");
            if (s.equipRegenSp != 0) p.Add("SP 回復 " + s.equipRegenSp + "%/5秒");
            if (s.equipCdr != 0) p.Add("冷卻−" + s.equipCdr + "%");
            if (s.equipCast != 0) p.Add("詠唱−" + s.equipCast + "%");
            if (s.equipAspd != 0) p.Add("攻速+" + s.equipAspd + "%");
            if (s.equipCritDmg != 0) p.Add("爆擊傷害+" + s.equipCritDmg + "%");
            if (s.equipSteal != 0) p.Add("吸血 " + s.equipSteal + "%");
            if (s.equipExp != 0) p.Add("經驗+" + s.equipExp + "%");
            if (s.equipDrop != 0) p.Add("掉寶+" + s.equipDrop + "%");
            return "裝備效果：" + (p.Count > 0 ? string.Join("、", p.ToArray()) : "無");
        }
    }
}
