using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -geartest）：終極裝備 13 件、飾品 23 個、兩個飾品格、各種特殊效果、
    /// 極限魔王掉終極裝備、鐵匠打造、存讀檔。全程不寫存檔。
    /// </summary>
    public class GearTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-geartest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[GearTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<GearTest>();
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 終極與飾品" + (ok ? "　通過：" : "　失敗：") + what);
        }

        static bool Special(ItemData d)
        {
            // 加 % 的、吸血、冷卻、詠唱、回復、抗性、減傷、經驗、掉寶，或衣服鞋子上的 CRIT、12% 以上的移動速度
            return d.atkPct + d.matkPct + d.steal + d.cdr + d.cast + d.regenHp + d.regenSp + d.resAll + d.reduce + d.expPct + d.dropPct > 0
                || (d.crit > 0 && d.type != ItemType.Weapon) || d.speed >= 12;
        }

        IEnumerator Start()
        {
            // ── 資料 ──
            var all = EquipDatabase.All;
            var ult = all.FindAll(d => EquipDatabase.IsUltimate(d));
            bool oneEach = ult.Count == 17, stronger = true, special = true;   // 13 件＋終極頭飾 4 件（頭飾在 -headtest 測）
            var stages = new HashSet<int>();
            for (int c = 1; c <= (int)EquipClass.Shoes; c++)
            {
                var u = ult.Find(d => (int)d.cls == c);
                var top = all.Find(d => (int)d.cls == c && d.tier == 12);
                oneEach &= u != null && u.reqLevel == 75 && u.jobs == top.jobs;
                if (u == null) continue;
                stronger &= u.cls == EquipClass.Staff ? u.matk > top.matk : u.type == ItemType.Weapon ? u.atk > top.atk : u.def >= top.def;
                special &= Special(u);
                stages.Add(u.stage);
            }
            Check(oneEach, "終極裝備 13 件：每一種一件，Lv75，能用的職業跟那一種一樣");
            Check(stronger && special, "終極裝備都比第 12 件強，而且每件都有特殊效果");
            Check(stages.Count == 7 && stages.Contains(1) && stages.Contains(7), "第 1～7 關的極限魔王都有終極裝備可以掉");

            var acc = all.FindAll(d => d.cls == EquipClass.Accessory);
            int shopAcc = acc.FindAll(d => d.stage == 0).Count, limited = acc.FindAll(d => d.jobs != 63).Count;
            var an = new HashSet<string>(); foreach (var d in acc) an.Add(d.name);
            Check(acc.Count == 23 && shopAcc == 9 && limited == 3 && an.Count == 23 && acc.TrueForAll(d => d.type == ItemType.Accessory && ItemDatabase.Get(d.id) == d),
                "飾品 23 個：商店賣 9 個、關卡掉 14 個，其中 3 個是職業限定");
            Check(EquipDatabase.Craftable(true).Count == 17 && EquipDatabase.Craftable(false).Count == 14, "鐵匠能打造 17 件終極裝備（含頭飾 4 件）、14 個飾品");

            // ── 掉寶 ──
            int none = 0;
            for (int k = 0; k < 2000; k++) if (EquipDatabase.UltimateDrop(5, 1, 3) != null) none++;
            int got = 0; bool right = true;
            for (int k = 0; k < 3000; k++)
            {
                var d = ItemDatabase.Get(EquipDatabase.UltimateDrop(5, 2, 3));
                if (d == null) continue;
                got++; right &= EquipDatabase.IsUltimate(d) && d.stage == 5;
            }
            Check(none == 0 && got > 450 && got < 750 && right, "終極裝備只有極限魔王會掉：第 5 關極限拿 S 約兩成（" + got + "/3000），都是第 5 關的（終焉聖劍、流星短靴）");
            int ag = 0; bool ar = true;
            for (int k = 0; k < 3000; k++) { var d = ItemDatabase.Get(EquipDatabase.AccessoryDrop(4, 2)); if (d == null) continue; ag++; ar &= d.cls == EquipClass.Accessory && d.stage == 4; }
            Check(ag > 900 && ag < 1200 && ar, "第 4 關極限：約 35% 掉這一關的飾品（" + ag + "/3000）");

            // ── 城鎮 ──
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            NpcShop smith = null, shop = null;
            foreach (var n in NpcShop.All) { if (n.kind == NpcKind.Smith) smith = n; if (n.npcId == "weapon_merchant") shop = n; }
            Check(smith != null && smith.npcName == "老葛的鐵匠鋪", "城鎮有鐵匠");
            int sa = 0; if (shop != null) foreach (var id in shop.stock) if (ItemDatabase.Get(id).cls == EquipClass.Accessory) sa++;
            Check(sa == 9, "武器防具商人多賣 9 個飾品（四種手環以外還有護符）");

            var P = PlayerController.Instance;
            var inv = P.inventory;
            var s = P.stats;
            s.baseLevel = 75;

            // 兩個飾品格
            int atk0 = s.StatusAtk, hp0 = s.MaxHP;
            inv.Add("acc_str", 1); inv.Add("acc_vit", 2); inv.Add("acc_luk", 1);
            Check(P.Equip("acc_str") && P.Equip("acc_vit") && inv.acc1Id == "acc_str" && inv.acc2Id == "acc_vit", "兩個飾品格：力量手環、體力手環一起戴");
            Check(s.StatusAtk > atk0 && s.MaxHP > hp0 && s.Str == s.str + 3 && s.Vit == s.vit + 3, "STR +3、VIT +3 算進 ATK 和 HP（ATK " + atk0 + " → " + s.StatusAtk + "、HP " + hp0 + " → " + s.MaxHP + "）");
            Check(!P.EquipAt("acc_vit", PlayerController.Acc1) && inv.acc1Id == "acc_str", "兩格不能戴一樣的飾品");
            Check(P.EquipAt("acc_luk", PlayerController.Acc1) && inv.acc1Id == "acc_luk" && inv.Count("acc_str") == 1, "指定換第 1 格：幸運手環換掉力量手環");
            inv.Add("acc_sage", 1);
            Check(!P.Equip("acc_sage"), "劍士戴不上大魔導師耳環（魔法師限定）");

            // 特殊效果
            inv.Add("acc_fire", 1); P.EquipAt("acc_fire", PlayerController.Acc1);
            Check(Mathf.Abs(P.ResistMult(Element.Fire) - 0.7f) < 0.001f && Mathf.Abs(P.ResistMult(Element.Water) - 1f) < 0.001f, "火之護符：火屬性傷害 ×0.7，其他屬性不變");
            inv.Add("acc_wind", 1); P.EquipAt("acc_wind", PlayerController.Acc2);
            Check(Mathf.Abs(P.CdSpeed - 1f / 0.9f) < 0.001f, "疾風之羽：冷卻 −10%（冷卻時間跑快 1.11 倍）");
            inv.Add("acc_scholar", 1); P.EquipAt("acc_scholar", PlayerController.Acc2);
            Check(P.ExpBonus(100) == 120, "學者眼鏡：打怪經驗 +20%");
            inv.Add("acc_thief", 1); P.EquipAt("acc_thief", PlayerController.Acc2);
            Check(Mathf.Abs(PlayerController.Luck - 1.3f) < 0.001f, "盜賊手套：掉寶機率 ×1.3");

            // 終極武器
            inv.Add("sword_13", 1);
            Check(P.Equip("sword_13") && s.equipAtk == 185 && s.Atk == Mathf.RoundToInt((s.StatusAtk + 185) * 1.1f) && P.WeaponElement == Element.Light,
                "終焉聖劍：ATK +185、ATK +10%、光屬性（ATK " + s.Atk + "）");
            Check(CharacterModels.IsGreatsword("sword_13"), "終焉聖劍用大劍模型，大劍連段照常");

            // 鐵匠打造
            int z0 = 200000; s.coins = z0;
            var bow = ItemDatabase.Get("bow_13");
            Check(!EquipDatabase.CanCraft(bow, s, inv), "材料不夠不能打造");
            inv.Add(StageTask.Stone, 40); inv.Add(StageTask.Shard, 15); inv.Add(StageTask.Mat(3), 10);
            Check(EquipDatabase.Craft(bow, s, inv) && inv.Count("bow_13") == 1 && s.coins == z0 - 50000 && inv.Count(StageTask.Stone) == 0 && inv.Count(StageTask.Mat(3)) == 0,
                "打造天穹神弓：強化石 40、星核碎屑 15、母后的絲線 10、50,000 金幣");

            // 換職業：職業限定的飾品放回背包，全職業的照戴
            inv.Add("acc_blade", 1);
            Check(P.EquipAt("acc_blade", PlayerController.Acc1), "劍士戴上劍聖徽章");
            P.ChangeJob((int)Job.Archer);
            Check(inv.acc1Id == "" && inv.Count("acc_blade") == 1 && inv.acc2Id == "acc_thief" && inv.weaponId == "bow_13", "換成弓箭手：劍聖徽章放回背包、盜賊手套照戴，自動拿起天穹神弓");
            P.ChangeJob((int)Job.Swordsman);

            // 存讀檔
            P.EquipAt("acc_str", PlayerController.Acc1);
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            P.UnequipAt(PlayerController.Acc1); P.UnequipAt(PlayerController.Acc2);
            P.ApplySave(data);
            Check(P.inventory.acc1Id == "acc_str" && P.inventory.acc2Id == "acc_thief" && P.stats.equipStr == 3, "存檔讀回來：兩個飾品都還戴著，加成也在");
            var oldInv = JsonUtility.FromJson<Inventory>("{\"items\":[],\"weaponId\":\"knife\",\"armorId\":\"jacket\"}");
            Check(oldInv.acc1Id == "" && oldInv.acc2Id == "", "舊存檔沒有飾品欄：當作沒戴");
            Check(P.EquipSummary().Contains("STR+3") && P.EquipSummary().Contains("掉寶"), "能力值視窗會列出裝備的特殊效果（" + P.EquipSummary() + "）");

            // ── 關卡裡：抗性、吸血、回復真的有用 ──
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return null;
            if (StageStory.Active) StageStory.Skip();
            yield return new WaitForSeconds(0.5f);
            P = PlayerController.Instance; inv = P.inventory; s = P.stats;
            P.UnequipAt(1); P.UnequipAt(2); s.vit = 1; P.RecalcEquip();   // 不穿衣服鞋子、VIT 1：DEF 0，傷害才看得清楚
            var mage = StageManager.Instance.Spawn("mage_elite", P.transform.position + new Vector3(3f, 0f, 0f));
            mage.enabled = false;
            foreach (var x in new List<Monster>(Monster.All)) if (x != mage) x.gameObject.SetActive(false);
            P.UnequipAt(PlayerController.Acc1); P.UnequipAt(PlayerController.Acc2);
            float plain = Hurt(P, mage);
            P.EquipAt("acc_fire", PlayerController.Acc1);
            float fire = Hurt(P, mage);
            Check(plain > 0f && fire / plain > 0.6f && fire / plain < 0.8f, "火屬性魔物打過來：沒戴護符每下 " + plain.ToString("0") + "、戴火之護符 " + fire.ToString("0") + "（×" + (fire / plain).ToString("0.00") + "）");

            inv.Add("acc_vampire", 1);
            Check(P.EquipAt("acc_vampire", PlayerController.Acc2) && s.equipSteal == 8, "戴上吸血鬼之牙：吸血 5%＋終焉聖劍 3% ＝ 8%");
            mage.hp = 9999999;
            s.hp = s.MaxHP / 2;
            int h0 = s.hp, mh0 = mage.hp;
            for (int k = 0; k < 10; k++) Combat.PlayerActionHit(P, mage, 1f);
            int dealt = mh0 - mage.hp;
            Check(s.hp > h0 && Mathf.Abs((s.hp - h0) - dealt * 0.08f) < 12f, "物理攻擊吸血：打出 " + dealt + " 傷害，回了 " + (s.hp - h0) + " HP（約 8%）");

            inv.Add("acc_regen", 1); P.EquipAt("acc_regen", PlayerController.Acc2);
            s.hp = s.MaxHP / 2; h0 = s.hp;
            yield return new WaitForSeconds(5.5f);
            Check(s.hp >= h0 + s.MaxHP * 2 / 100, "再生之戒：5 秒回 2% HP（" + h0 + " → " + s.hp + "）");

            Debug.Log("[Test] 終極與飾品測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>魔物打玩家 60 下的平均傷害（每下補滿 HP，不會倒）</summary>
        static float Hurt(PlayerController P, Monster m)
        {
            int total = 0;
            for (int k = 0; k < 60; k++)
            {
                P.stats.hp = P.stats.MaxHP;
                int before = P.stats.hp;
                Combat.MonsterActionHitPlayer(m, P);
                total += before - P.stats.hp;
            }
            return total / 60f;
        }
    }
}
