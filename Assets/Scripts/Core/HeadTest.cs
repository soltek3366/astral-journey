using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -headtest，可加 -headshots 資料夾 截圖）：第 5 批頭飾和待機動作。
    /// 頭飾 48＋4 件的資料、商店有賣、頭飾格（裝、卸、換職業自動整理、存讀檔）、戴在頭上的模型和終極光暈；
    /// 每個人物的待機只播安靜站著那段。全程不寫存檔。
    /// </summary>
    public class HeadTest : MonoBehaviour
    {
        int pass, fail;
        string shots;
        PlayerController P;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-headtest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[HeadTest]");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<HeadTest>();
            int k = System.Array.IndexOf(args, "-headshots");
            if (k >= 0 && k + 1 < args.Length) t.shots = args[k + 1];
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 頭飾" + (ok ? "　通過：" : "　失敗：") + what);
        }

        void Shot(string name)
        {
            if (string.IsNullOrEmpty(shots)) return;
            System.IO.Directory.CreateDirectory(shots);
            var main = Camera.main;
            if (main == null) return;
            // 臨時相機：從人物前方稍微偏一邊、比頭高一點，對準頭拍特寫（頭飾看得清楚）
            var cam = Instantiate(main);
            foreach (var l in cam.GetComponents<AudioListener>()) Destroy(l);
            Vector3 headPt = P.transform.position + Vector3.up * (CharacterModels.Height * 0.85f);
            Vector3 eye = headPt + (Quaternion.Euler(0f, -20f, 0f) * P.transform.forward) * 3.2f + Vector3.up * 0.6f;
            cam.transform.position = eye;
            cam.transform.LookAt(headPt + Vector3.down * 0.15f);
            var ray = new Ray(eye, (headPt - eye).normalized);
            float dist = Vector3.Distance(eye, headPt);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                float hit;
                if (r.enabled && !r.transform.IsChildOf(P.transform) && r.bounds.IntersectRay(ray, out hit) && hit < dist - 1f) r.enabled = false;
            }
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, name + ".png"), tex.EncodeToPNG());
            Destroy(rt);
            Destroy(tex);
            Destroy(cam.gameObject);
        }

        /// <summary>直接換上衣服和頭飾（不管限制），等兩幀，人物轉向鏡頭（稍微側一點）</summary>
        IEnumerator Wear(string armor, string head)
        {
            P.inventory.armorId = armor ?? "";
            P.inventory.headId = head ?? "";
            P.RecalcEquip();
            yield return null;
            yield return null;
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 f = -cam.transform.forward; f.y = 0f;
                if (f.sqrMagnitude > 0.01f) P.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 25f, 0f) * f.normalized);
            }
            yield return null;
        }

        /// <summary>頭飾戴得對不對：模型名稱、掛在頭的骨頭底下、蓋住頭頂（頭飾頂端比頭頂高、底部比頭頂低）</summary>
        bool OnHead(string model, out string info)
        {
            info = "沒有頭飾";
            var h = P.Head3D;
            if (h == null) return false;
            var rs = h.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return false;
            Bounds hb = rs[0].bounds; foreach (var r in rs) hb.Encapsulate(r.bounds);
            float top = 0f;
            foreach (var sk in P.Model3D.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh(); sk.BakeMesh(m, true);
                foreach (var v in m.vertices) top = Mathf.Max(top, sk.transform.TransformPoint(v).y);
                Destroy(m);
            }
            float baseY = P.transform.position.y;
            info = h.name + " 掛在 " + h.parent.name + "，頭飾 " + (hb.min.y - baseY).ToString("0.00") + "～" + (hb.max.y - baseY).ToString("0.00") + " 寬 " + hb.size.x.ToString("0.00") + "，人物頭頂 " + (top - baseY).ToString("0.00");
            Debug.Log("[Head] " + P.Model3DName + " " + info);
            return h.name == model && h.parent.name.ToLowerInvariant().EndsWith("head") && hb.min.y < top && hb.max.y > top - 0.3f;
        }

        IEnumerator Start()
        {
            // ── 資料 ──
            var all = EquipDatabase.All;
            var names = new HashSet<string>();
            foreach (var d in all) names.Add(d.name);
            EquipClass[] cls = { EquipClass.Helm, EquipClass.Hat, EquipClass.MageHat, EquipClass.Band };
            int[] jobs = { 1 | 32, 63, 4 | 8, 16 | 2 | 1 | 32 };
            bool twelve = true, levels = true, stronger = true, jobOk = true, ultOk = true;
            for (int c = 0; c < cls.Length; c++)
            {
                var list = all.FindAll(d => d.cls == cls[c] && d.tier <= 12);
                twelve &= list.Count == 12;
                for (int i = 0; i < list.Count; i++)
                {
                    var d = list[i];
                    levels &= d.tier == i + 1 && d.reqLevel == EquipDatabase.Levels[i] && d.type == ItemType.Head && ItemDatabase.Get(d.id) == d;
                    jobOk &= d.jobs == jobs[c];
                    if (i > 0) stronger &= d.def >= list[i - 1].def && EquipDatabase.Score(d, 0) + EquipDatabase.Score(d, 2) > EquipDatabase.Score(list[i - 1], 0) + EquipDatabase.Score(list[i - 1], 2);
                }
                var u = all.Find(d => d.cls == cls[c] && d.tier == EquipDatabase.UltTier);
                ultOk &= u != null && u.reqLevel == 75 && u.jobs == jobs[c] && u.stage >= 1 && u.stage <= 7 && u.def > list[11].def && EquipDatabase.IsUltimate(u) && u.desc.Length > 0;
            }
            Check(twelve && levels, "頭飾 4 種（頭盔、帽子、魔法帽、頭巾）各 12 件，裝備等級 1～70，放頭飾格");
            Check(jobOk, "能用的職業：頭盔＝劍士斧師、帽子＝全職業、魔法帽＝黑白魔法師、頭巾＝刺客弓箭手劍士斧師");
            Check(stronger, "同一種越後面越強");
            Check(ultOk && EquipDatabase.Craftable(true).Count == 17, "終極頭飾 4 件：Lv75、比第 12 件強、極限魔王會掉、鐵匠能打造（終極一共 17 件）");
            Check(names.Count == all.Count, "所有裝備的名字都不重複（" + all.Count + " 件）");
            bool everyJob = true;
            for (int j = 0; j < JobDatabase.Count; j++)
                for (int t = 1; t <= 12; t++)
                    everyJob &= all.Exists(d => d.tier == t && d.type == ItemType.Head && EquipDatabase.JobCan(d, j));
            Check(everyJob, "每個職業每個等級都有能戴的頭飾");
            int headDrop = 0;
            for (int k = 0; k < 3000; k++) { var d = ItemDatabase.Get(EquipDatabase.StageDrop(4, 2, false, 2, 0)); if (d != null && d.type == ItemType.Head) headDrop++; }
            Check(headDrop > 200, "打關卡也會掉頭飾（" + headDrop + "/3000）");

            // ── 城鎮：商店、頭飾格 ──
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            P = PlayerController.Instance;
            var inv = P.inventory;
            var s = P.stats;
            NpcShop shop = null;
            foreach (var n in NpcShop.All) if (n.npcId == "weapon_merchant") shop = n;
            int sold = 0; if (shop != null) foreach (var id in shop.stock) if (ItemDatabase.Get(id).type == ItemType.Head) sold++;
            Check(sold == 20, "武器防具商人賣頭飾 20 件（4 種的第 1～5 件）");
            Check(inv.headId == "", "新角色沒戴頭飾");

            s.baseLevel = 99;
            int def0 = s.equipDef;
            inv.Add("helm_05", 1);
            Check(P.Equip("helm_05") && inv.headId == "helm_05" && inv.Count("helm_05") == 0 && s.equipDef == def0 + 5, "戴上重裝頭盔：頭飾格、DEF +5");
            inv.Add("band_08", 1);
            Check(P.Equip("band_08") && inv.headId == "band_08" && inv.Count("helm_05") == 1 && s.equipCrit >= 4, "換戴忍者頭巾：重裝頭盔放回背包、CRIT 加上去");
            inv.Add("mhat_06", 1);
            Check(!P.Equip("mhat_06") && inv.headId == "band_08", "劍士不能戴魔法帽");
            P.ChangeJob((int)Job.BlackMage);
            yield return null;
            Check(inv.headId == "mhat_06" && inv.Count("band_08") == 1, "換成黑魔法師：頭巾放回背包、自動戴上背包裡的秘法帽");
            P.UnequipAt(PlayerController.Head);
            Check(inv.headId == "" && inv.Count("mhat_06") == 1, "卸下頭飾放回背包");
            P.ChangeJob((int)Job.Swordsman);
            yield return null;

            // 存讀檔
            inv.headId = "hat_07"; P.RecalcEquip();
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            inv.headId = ""; P.RecalcEquip();
            P.ApplySave(data);
            yield return null;
            Check(P.inventory.headId == "hat_07", "存檔讀回來：頭飾還戴著");
            var oldInv = JsonUtility.FromJson<Inventory>("{\"items\":[],\"weaponId\":\"knife\",\"armorId\":\"jacket\"}");
            Check(oldInv.headId == "", "舊存檔沒有頭飾欄：當作沒戴");

            // ── 第 6 批：只有武器變裝時，頭飾不顯示 ──
            yield return Wear("plate_05", "helm_05");
            Check(OutfitLook.WeaponOnly && P.Head3D == null && P.stats.equipDef > 0, "只有武器變裝：頭飾有加數值、頭上不顯示");
            OutfitLook.WeaponOnly = false;
            // ── 外觀：戴在頭上 ──
            var cc = CameraController.Instance;
            if (cc != null) { cc.minDistance = 4f; cc.distance = 5f; cc.SnapToTarget(); }
            string info;
            yield return Wear("plate_05", "helm_05");
            Check(OnHead("hd_helm_1", out info), "劍士（騎士）戴頭盔：" + info);
            Shot("01_騎士_頭盔");
            yield return Wear("plate_05", "helm_13");
            Check(OnHead("hd_helm_2", out info) && UltimateAura.BodyOn(P.transform), "終極頭盔：換終極模型、身上有金色光暈");
            Shot("02_騎士_終極頭盔");
            yield return Wear("plate_05", "");
            Check(P.Head3D == null && !UltimateAura.BodyOn(P.transform), "卸下頭飾：頭上沒東西、光暈消失");

            // 每個職業的模型都戴得上（有帽子的模型要把原本的帽子包住）
            int[] jobOrder = { (int)Job.Archer, (int)Job.BlackMage, (int)Job.WhiteMage, (int)Job.Assassin, (int)Job.Axeman };
            string[] heads = { "band_05", "mhat_05", "hat_05", "band_13", "hat_13" };
            string[] model = { "hd_band_1", "hd_mhat_1", "hd_hat_1", "hd_band_2", "hd_hat_2" };
            for (int i = 0; i < jobOrder.Length; i++)
            {
                P.ChangeJob(jobOrder[i]);
                yield return Wear("cotton_05", heads[i]);
                Check(OnHead(model[i], out info), JobDatabase.Names[jobOrder[i]] + "戴「" + ItemDatabase.Get(heads[i]).name + "」：" + info);
                Shot("03_" + JobDatabase.Names[jobOrder[i]] + "_" + ItemDatabase.Get(heads[i]).name);
            }
            P.ChangeJob((int)Job.BlackMage);
            yield return Wear("cotton_05", "mhat_13");
            Check(OnHead("hd_mhat_2", out info), "黑魔法師戴終極魔法帽：" + info);
            Shot("04_黑魔法師_終極魔法帽");
            Check(HeadCut.IsCut(P.Model3D), "法師戴魔法帽：原本的大尖帽切掉了（不會戴兩頂）");
            yield return Wear("cotton_05", "hat_13");
            Check(!HeadCut.IsCut(P.Model3D) && OnHead("hd_hat_2", out info), "法師戴王冠：不蓋頭頂的不切，王冠戴在原本的帽子外面");
            Shot("04_黑魔法師_王冠");
            yield return Wear("cotton_05", "");
            Check(!HeadCut.IsCut(P.Model3D) && P.Head3D == null, "法師卸下頭飾：換回原本完整的樣子（大尖帽回來）");
            Shot("04_黑魔法師_沒戴");
            P.ChangeJob((int)Job.Swordsman);
            yield return Wear("", "hat_05");
            Check(OnHead("hd_hat_1", out info), "劍士沒穿衣服戴帽子：" + info);
            Shot("05_劍士沒穿衣服_帽子");
            yield return Wear("plate_05", "hat_13");
            Shot("06_騎士_光輝王冠");

            // ── 待機只播安靜那段 ──
            var a = P.Model3D != null ? P.Model3D.GetComponent<MonsterAnim>() : null;
            Check(a != null && a.Ranged("idle"), "玩家的待機只播安靜站著那段（不會整個人轉來轉去）");
            int npcs = 0, ranged = 0;
            foreach (var m in FindObjectsByType<MonsterAnim>(FindObjectsSortMode.None))
            {
                if (!m.name.StartsWith("chr_") || m.transform.IsChildOf(P.transform)) continue;
                npcs++; if (m.Ranged("idle")) ranged++;
            }
            Check(npcs > 0 && ranged == npcs, "城鎮 NPC、冒險者的待機也一樣（" + ranged + "/" + npcs + "）");
            // 第 21 批：站著的時候手要很穩（原本每秒最快移動 80～130 公分，看起來像在發抖）
            Transform rh = null;
            foreach (var x in P.Model3D.GetComponentsInChildren<Transform>()) if (x.name.EndsWith("RightHand")) rh = x;
            yield return new WaitForSeconds(0.8f);
            Vector3 old = rh.position, home = old; float fast = 0f, far = 0f;
            for (float left = 5f; left > 0f; left -= Time.deltaTime)
            {
                yield return new WaitForEndOfFrame();
                if (Time.deltaTime > 0f) fast = Mathf.Max(fast, (rh.position - old).magnitude / Mathf.Max(Time.deltaTime, 1f / 60f));
                far = Mathf.Max(far, (rh.position - home).magnitude); old = rh.position;
            }
            Check(fast < 0.35f && far > 0.005f && far < 0.16f, "玩家站著時手很穩、只有呼吸（最快每秒 " + (fast * 100f).ToString("0") + " 公分、最多離開 " + (far * 100f).ToString("0.0") + " 公分）");

            Debug.Log("[Test] 頭飾測試完成：通過 " + pass + "、失敗 " + fail);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
