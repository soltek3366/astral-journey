using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -equiptest）：156 件裝備的資料、武器防具商人、裝備等級和職業限制、鞋子格、
    /// 裝備加成、換職業時自動整理裝備、存讀檔、關卡掉寶，以及關卡裡普攻真的帶武器屬性。全程不寫存檔。
    /// </summary>
    public class EquipTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-equiptest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[EquipTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<EquipTest>();
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 裝備" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Start()
        {
            // ── 資料表 ──
            var all = EquipDatabase.All;
            var ids = new HashSet<string>();
            var names = new HashSet<string>();
            bool twelve = true, levels = true, stronger = true, reg = true;
            for (int c = 1; c <= (int)EquipClass.Shoes; c++)
            {
                var list = all.FindAll(d => (int)d.cls == c && d.tier <= 12);   // 終極裝備（第 13 件）在 -geartest 測
                twelve &= list.Count == 12;
                for (int i = 0; i < list.Count; i++)
                {
                    var d = list[i];
                    levels &= d.tier == i + 1 && d.reqLevel == EquipDatabase.Levels[i] && d.type == EquipDatabase.SlotOf(d.cls);
                    reg &= ItemDatabase.Get(d.id) == d;
                    if (i == 0) continue;
                    var p = list[i - 1];
                    stronger &= d.cls == EquipClass.Staff ? d.matk > p.matk : d.type == ItemType.Weapon ? d.atk > p.atk : d.def >= p.def && EquipDatabase.Score(d, 0) + EquipDatabase.Score(d, 2) > EquipDatabase.Score(p, 0) + EquipDatabase.Score(p, 2);
                }
            }
            foreach (var d in all) if (d.cls <= EquipClass.Shoes && d.tier <= 12) { ids.Add(d.id); names.Add(d.name); }
            Check(twelve && ids.Count == 156 && names.Count == 156 && reg, "156 件：武器 5 種、衣服 4 種、鞋子 4 種，每種 12 件，代號和名字都不重複");
            Check(levels, "每種第 1～12 件的裝備等級是 1、5、10、15、20、25、30、35、40、50、60、70");
            Check(stronger, "同一種越後面越強（武器看 ATK，法杖看 MATK，衣服鞋子看防禦和加成）");

            var knife = ItemDatabase.Get("knife"); var cutter = ItemDatabase.Get("cutter"); var sword = ItemDatabase.Get("sword"); var mg = ItemDatabase.Get("parry_dagger");
            var shirt = ItemDatabase.Get("cotton_shirt"); var jacket = ItemDatabase.Get("jacket"); var adv = ItemDatabase.Get("traveler_suit");
            Check(knife.atk == 17 && knife.buyPrice == 50 && cutter.atk == 30 && cutter.buyPrice == 1250 && sword.atk == 45 && sword.buyPrice == 2400 && mg.atk == 60 && mg.buyPrice == 6000
                && shirt.def == 1 && shirt.buyPrice == 10 && jacket.def == 3 && jacket.buyPrice == 500 && adv.def == 5 && adv.buyPrice == 1500 && knife.crit == 0,
                "原本的 7 件代號、數值、價錢不變（短劍、單手劍、大劍、護手短劍、棉襯衫、夾克、旅行者套裝）");

            bool everyJob = true;
            for (int j = 0; j < JobDatabase.Count; j++)
                for (int t = 1; t <= 12; t++)
                    foreach (var slot in new[] { ItemType.Weapon, ItemType.Armor, ItemType.Shoes })
                        everyJob &= all.Exists(d => d.tier == t && d.type == slot && EquipDatabase.JobCan(d, j));
            Check(everyJob, "每個職業每個等級的武器、衣服、鞋子都有能穿的");
            int elem = all.FindAll(d => d.element != Element.None && d.tier <= 12).Count;
            Check(elem == 20 && all.TrueForAll(d => d.element == Element.None || d.type == ItemType.Weapon), "屬性武器 20 把（每種武器第 3、6、9、12 件），衣服鞋子沒有屬性");
            Check(CharacterModels.IsGreatsword("sword") && CharacterModels.IsGreatsword("sword_09") && !CharacterModels.IsGreatsword("cutter") && !CharacterModels.IsGreatsword("axe_03") && !CharacterModels.IsGreatsword("knife"),
                "劍用大劍模型（大劍連段），單手劍、斧頭、小刀不是");

            // ── 掉寶 ──
            int got = 0, lo = 99, hi = 0, mine = 0; bool top = false;
            for (int k = 0; k < 3000; k++)
            {
                string id = EquipDatabase.StageDrop(7, 2, false, 3, (int)Job.Archer);
                var d = ItemDatabase.Get(id);
                if (d == null) continue;
                got++; lo = Mathf.Min(lo, d.tier); hi = Mathf.Max(hi, d.tier); top |= d.tier == 12;
                if (EquipDatabase.JobCan(d, (int)Job.Archer)) mine++;
            }
            Check(got == 3000 && lo == 11 && hi == 12 && top && mine > 2000, "第 7 關極限拿 S：一定掉，第 11～12 件，七成以上弓箭手能用（" + mine + "/3000）");
            int g1 = 0, t1 = 0;
            for (int k = 0; k < 3000; k++) { var d = ItemDatabase.Get(EquipDatabase.StageDrop(1, 0, false, 2, 0)); if (d == null) continue; g1++; t1 = Mathf.Max(t1, d.tier); }
            Check(g1 > 1600 && g1 < 2000 && t1 == 1, "第 1 關普通：約六成會掉（" + g1 + "/3000），都是第 1 件");

            // ── 城鎮 ──
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            NpcShop shop = null;
            foreach (var n in NpcShop.All) if (n.npcId == "weapon_merchant") shop = n;
            bool shopOk = shop != null && shop.stock.Length == 65 + 9 + 20;   // 加上 9 個飾品（-geartest 測）、20 件頭飾（-headtest 測）
            if (shopOk) foreach (var id in shop.stock) shopOk &= ItemDatabase.Get(id).tier <= 5;
            if (shopOk) foreach (var id in new[] { "knife", "cutter", "sword", "cotton_shirt", "jacket", "traveler_suit" }) shopOk &= System.Array.IndexOf(shop.stock, id) >= 0;
            Check(shopOk, "武器防具商人賣 65 件（13 種的第 1～5 件），原本賣的 6 件都還在");

            var P = PlayerController.Instance;
            var inv = P.inventory;
            var s = P.stats;
            Check(inv.weaponId == "knife" && inv.armorId == "cotton_shirt" && inv.shoesId == "" && s.baseLevel == 1, "新角色：短劍、棉襯衫，沒穿鞋");

            // 等級限制
            inv.Add("sword", 1);
            Check(!P.Equip("sword") && inv.Count("sword") == 1 && inv.weaponId == "knife", "Lv1 裝不上大劍（需要 Lv15），大劍還在背包");
            s.baseLevel = 15;
            Check(P.Equip("sword") && inv.weaponId == "sword" && inv.Count("knife") == 1 && s.equipAtk == 45, "Lv15 裝上大劍：ATK +45，短劍放回背包");

            // 職業限制
            inv.Add("bow_01", 1);
            string why = EquipDatabase.Why(ItemDatabase.Get("bow_01"), s);
            Check(!P.Equip("bow_01") && why != null && why.Contains("弓箭手") && inv.weaponId == "sword", "劍士裝不上短弓（" + why + "）");

            // 衣服、鞋子、小刀的加成
            s.baseLevel = 25;
            int hp0 = s.MaxHP;
            inv.Add("plate_05", 1);
            Check(P.Equip("plate_05") && inv.armorId == "plate_05" && inv.Count("cotton_shirt") == 1 && s.equipDef == 11 && s.MaxHP > hp0, "穿上鋼鎧：DEF +11、最大 HP +2%（" + hp0 + " → " + s.MaxHP + "）");
            inv.Add("shoes_05", 1);
            Check(P.Equip("shoes_05") && inv.shoesId == "shoes_05" && s.equipSpeed == 4 && s.equipDef == 13, "穿上輕羽鞋：鞋子格、移動 +4%、DEF 一起算（13）");
            inv.Add("wboots_06", 1);
            Check(P.Equip("wboots_06") && inv.shoesId == "wboots_06" && inv.Count("shoes_05") == 1 && s.equipSpeed == 0, "換穿秘銀戰靴，輕羽鞋放回背包");
            int c0 = s.Crit;
            inv.Add("dagger_05", 1);
            Check(P.Equip("dagger_05") && s.Crit == c0 + 4, "劍士也能拿小刀：盜賊匕首 CRIT +4");
            P.Equip("sword");
            Check(P.Better("sword_05") && !P.Better("cutter") && !P.Better("bow_05"), "關卡獎勵：秘銀劍比大劍好會直接換上，單手劍、短弓不會");

            // 換職業：不能用的放回背包，換上背包裡能用的
            P.ChangeJob((int)Job.Archer);
            Check(inv.weaponId == "dagger_05" && inv.armorId == "cotton_shirt" && inv.shoesId == "shoes_05" && inv.Count("sword") == 1 && inv.Count("plate_05") == 1 && inv.Count("wboots_06") == 1,
                "換成弓箭手：大劍、鋼鎧、戰靴放回背包，換上背包裡能用的（盜賊匕首、棉襯衫、輕羽鞋）");
            P.ChangeJob((int)Job.WhiteMage);
            Check(inv.weaponId == "staff_01" && s.equipMatk == 18 && inv.Count("dagger_05") == 1, "白魔法師不能用小刀、背包沒有法杖：轉職官送一把木杖（MATK +18）");
            int sp0 = s.MaxSP;
            inv.Add("robe_05", 1);
            Check(P.Equip("robe_05") && s.equipMatk == 28 && s.MaxSP == sp0 + 25, "白魔法師穿絲之袍：MATK +10、SP +25");
            inv.Remove("dagger_05", 1);
            P.ChangeJob((int)Job.Swordsman);
            Check(inv.weaponId == "sword" && inv.armorId == "plate_05" && inv.shoesId == "shoes_05" && inv.Count("staff_01") == 1 && inv.Count("robe_05") == 1,
                "換回劍士：法杖、魔法衣放回背包，自動換上大劍、鋼鎧，輕羽鞋照穿");

            // 存讀檔
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            P.Unequip(ItemType.Shoes);
            P.ApplySave(data);
            Check(P.inventory.shoesId == "shoes_05" && P.stats.equipSpeed == 4 && P.inventory.weaponId == "sword", "存檔讀回來：鞋子還穿著，加成也在");
            var oldInv = JsonUtility.FromJson<Inventory>("{\"items\":[],\"weaponId\":\"knife\",\"armorId\":\"jacket\"}");
            Check(oldInv.shoesId == "" && oldInv.weaponId == "knife", "舊存檔沒有鞋子欄：當作沒穿鞋");

            // ── 關卡裡：普攻帶武器屬性 ──
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return null;
            if (StageStory.Active) StageStory.Skip();
            yield return new WaitForSeconds(0.5f);
            P = PlayerController.Instance;
            inv = P.inventory;
            Monster m = null;

            // 劍士打木屬性的蠻牙：無屬性的大劍（ATK 45）對火焰劍（ATK 38、火剋木）
            inv.Add("sword_03", 1);
            m = Fresh(m, P, "boar_king", 1.8f);
            float plain = 0f, fire = 0f;
            yield return Hits(P, m, 8, v => plain = v);
            P.Equip("sword_03");
            Check(P.WeaponElement == Element.Fire, "裝上火焰劍：普攻是火屬性");
            yield return Hits(P, m, 8, v => fire = v);
            Check(plain > 0f && fire / plain > 1.1f, "劍士普攻打木屬性魔物：火焰劍每下 " + fire.ToString("0") + "、大劍 " + plain.ToString("0") + "（ATK 少但屬性剋，倍率 " + (fire / plain).ToString("0.00") + "）");

            // 弓箭手打水屬性的噗嚕王：長弓（ATK 28）對翠綠之弓（ATK 36、木剋水）
            P.ChangeJob((int)Job.Archer);
            inv.Add("bow_02", 1); inv.Add("bow_03", 1);
            P.Equip("bow_02");
            if (m != null) Destroy(m.gameObject);
            m = Fresh(null, P, "puru_king", 6f);
            float bow = 0f, wood = 0f;
            yield return Hits(P, m, 6, v => bow = v);
            P.Equip("bow_03");
            yield return Hits(P, m, 6, v => wood = v);
            Check(bow > 0f && wood / bow > 1.6f, "弓箭手射水屬性魔物：翠綠之弓每下 " + wood.ToString("0") + "、長弓 " + bow.ToString("0") + "（倍率 " + (wood / bow).ToString("0.00") + "，沒屬性只會 1.29）");

            P.ChangeJob((int)Job.Swordsman);
            Debug.Log("[Test] 裝備測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>普攻 n 下（每下之間等 1.2 秒，連段重新開始），回傳每下平均傷害</summary>
        IEnumerator Hits(PlayerController P, Monster m, int n, System.Action<float> result)
        {
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                Fresh(m, P, m.data.id, JobDatabase.Attack(P.stats.job) != null && JobDatabase.Attack(P.stats.job).ranged ? 6f : 1.8f);
                int h0 = m.hp;
                P.ActionAttack(false);
                yield return new WaitForSeconds(1.2f);
                total += h0 - m.hp;
            }
            result(total / (float)n);
        }

        /// <summary>一隻打不死的魔物放在玩家面前 dist 公尺（只留這隻），玩家面向牠、補滿 HP</summary>
        static Monster Fresh(Monster m, PlayerController P, string id, float dist)
        {
            if (m == null || m.IsDead) m = StageManager.Instance.Spawn(id, P.transform.position + new Vector3(dist, 0f, 0f));
            m.hp = 9999999;
            foreach (var x in new List<Monster>(Monster.All)) if (x != m) x.gameObject.SetActive(false);
            Vector3 c = P.transform.position; c.y = 0f;
            Vector3 f = P.transform.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            Vector3 mp = WorldBuilder.ClampToMap(c + f.normalized * dist);
            m.transform.position = new Vector3(mp.x, m.transform.position.y, mp.z);
            P.transform.rotation = Quaternion.LookRotation(f.normalized);
            P.stats.hp = P.stats.MaxHP;
            return m;
        }
    }
}
