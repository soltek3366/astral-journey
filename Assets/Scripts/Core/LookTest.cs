using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -looktest，可加 -lookshots 資料夾 截圖）：第 4 批變裝。
    /// 每種衣服換對模型、染上衣服的顏色；棉衣、沒穿用職業的制服；每種武器的普通、高級、終極拿對模型，弓在左手；
    /// 終極裝備有光暈；劍士模型借主角的翻滾、大劍連擊動作；存讀檔後外觀一樣。全程不寫存檔。
    /// </summary>
    public class LookTest : MonoBehaviour
    {
        int pass, fail;
        string shots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-looktest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[LookTest]");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<LookTest>();
            int k = System.Array.IndexOf(args, "-lookshots");
            if (k >= 0 && k + 1 < args.Length) t.shots = args[k + 1];
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 變裝" + (ok ? "　通過：" : "　失敗：") + what);
        }

        void Shot(string name)
        {
            if (string.IsNullOrEmpty(shots)) return;
            System.IO.Directory.CreateDirectory(shots);
            var cam = Camera.main;   // 鏡頭畫面存成 1280×720（不含介面），跟 JobTest 一樣
            if (cam == null) return;
            // 鏡頭和人物中間擋住的東西先藏起來（只有截圖用）
            Vector3 eye = cam.transform.position, body = P.transform.position + Vector3.up;
            var ray = new Ray(eye, (body - eye).normalized);
            float dist = Vector3.Distance(eye, body);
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
        }

        PlayerController P;

        /// <summary>直接換上衣服和武器（不管職業、等級限制），重算外觀，等兩幀讓動畫和光點跑起來</summary>
        IEnumerator Wear(string armor, string weapon, string shoes = "")
        {
            P.inventory.armorId = armor ?? "";
            P.inventory.weaponId = weapon ?? "";
            P.inventory.shoesId = shoes ?? "";
            P.RecalcEquip();
            yield return null;
            yield return null;
            Face();
        }

        /// <summary>人物轉成面向鏡頭（稍微側一點，看得到拿武器的手）</summary>
        void Face()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 f = -cam.transform.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.01f) return;
            P.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 30f, 0f) * f.normalized);
        }

        Color BodyColor()
        {
            var m = P.Model3D;
            if (m == null) return Color.clear;
            var r = m.GetComponentInChildren<SkinnedMeshRenderer>();
            if (r == null) return Color.clear;
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            return b.GetColor("_Color");
        }

        /// <summary>
        /// 量武器的形狀（模型可以讀頂點時才量）：沿著長度分 20 段，記每段在武器座標 x、z 的範圍。
        /// 最細的那段 = 握把；x 很寬的那段 = 斧頭的刃、弓臂往哪邊彎。
        /// </summary>
        static void Profile(Transform w)
        {
            var mfs = w.GetComponentsInChildren<MeshFilter>();
            var sb = new System.Text.StringBuilder("[Prof] " + w.name);
            const int N = 20;
            var lo = new Vector2[N]; var hi = new Vector2[N];
            for (int i = 0; i < N; i++) { lo[i] = new Vector2(9f, 9f); hi[i] = new Vector2(-9f, -9f); }
            float top = 0f;
            var pts = new System.Collections.Generic.List<Vector3>();
            foreach (var mf in mfs)
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) { Debug.Log(sb + " 頂點不能讀"); return; }
                foreach (var v in mesh.vertices) { var p = w.InverseTransformPoint(mf.transform.TransformPoint(v)); pts.Add(p); top = Mathf.Max(top, p.y); }
            }
            if (top <= 0f) return;
            foreach (var p in pts)
            {
                int i = Mathf.Clamp((int)(p.y / top * N), 0, N - 1);
                lo[i] = Vector2.Min(lo[i], new Vector2(p.x, p.z));
                hi[i] = Vector2.Max(hi[i], new Vector2(p.x, p.z));
            }
            for (int i = 0; i < N; i++)
                sb.Append(" | " + (i * 5) + "% x " + (lo[i].x / top).ToString("0.00") + "~" + (hi[i].x / top).ToString("0.00") + " z " + (lo[i].y / top).ToString("0.00") + "~" + (hi[i].y / top).ToString("0.00"));
            Debug.Log(sb.ToString());
        }

        static bool Near(Color a, Color b) { return Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f; }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            P = PlayerController.Instance;
            P.stats.baseLevel = 99;
            var cc = CameraController.Instance;
            if (cc != null) { cc.minDistance = 5f; cc.distance = 7f; cc.SnapToTarget(); }

            // ── 只有武器變裝（第 6 批，遊戲預設） ──
            Check(OutfitLook.WeaponOnly, "預設只有武器變裝");
            string[] jobModel = { "hero_sword", "hero_archer", "hero_mage", "hero_priest", "hero_thief", "hero_axe" };   // 第 7 批：Q 版新人物
            string[] jobAct = { "slash", "shoot", "cast", "cast", "slash", "spin" };
            string[] jobWeapon = { "sword_13", "bow_13", "staff_13", "staff_13", "dagger_13", "axe_13" };
            string[] jobWpnModel = { "wpn_sword_4", "wpn_bow_3", "wpn_staff_3", "wpn_staff_3", "wpn_dagger_3", "wpn_axe_3" };
            for (int j = 0; j < JobDatabase.Count; j++)
            {
                if (j > 0) P.ChangeJob(j);
                bool same = true;
                foreach (string a in new[] { null, "plate_05", "robe_05", "vest_05", "cotton_05", "plate_13" })
                {
                    P.inventory.headId = a == null ? "" : "hat_05";
                    yield return Wear(a, null, a == null ? null : "shoes_13");
                    same &= P.Model3DName == jobModel[j] && P.Head3D == null && Near(BodyColor(), Color.white) && !UltimateAura.BodyOn(P.transform) && !HeadCut.IsCut(P.Model3D);
                }
                Check(same, JobDatabase.Names[j] + "換 6 種衣服、頭飾、終極鞋子：人物都不變（" + P.Model3DName + "）");
                yield return Wear("plate_13", jobWeapon[j]);
                Check(P.Model3DName == jobModel[j] && P.Weapon3D != null && P.Weapon3D.name == jobWpnModel[j] && UltimateAura.WeaponOn(P.transform) && !UltimateAura.BodyOn(P.transform),
                    JobDatabase.Names[j] + "換終極武器：武器換模型、只有武器冒光點（" + (P.Weapon3D != null ? P.Weapon3D.name : "沒有") + "）");
                P.transform.rotation *= Quaternion.Euler(0f, -75f, 0f);   // 轉到看得到右手的武器
                yield return null;
                Shot("00_只有武器_" + JobDatabase.Names[j]);
                // 第 7 批：新人物自己的動作齊全；跑步、攻擊各截一張（看有沒有破面、武器有沒有拿好）
                var anim = P.Model3D.GetComponent<MonsterAnim>();
                string miss = "";
                foreach (string k in new[] { "idle", "walk", "run", "hurt", "dead", "sit", "roll", "punch", "slash", "slash2", "heavy", "spin", jobAct[j] })
                    if (anim == null || !anim.Has(k)) miss += k + " ";
                Check(miss == "" && (j != 0 || P.GreatswordCombo), JobDatabase.Names[j] + "的動作齊全" + (miss == "" ? "" : "，缺 " + miss));
                Check(P.Model3D.GetComponent<RunPose>() != null, JobDatabase.Names[j] + "裝了跑步姿勢");
                foreach (string k in new[] { "run", jobAct[j] })
                {
                    if (anim == null) break;
                    anim.Once(k);
                    yield return new WaitForSeconds(k == "run" ? 0.3f : 0.7f);
                    Shot("00_動作_" + JobDatabase.Names[j] + "_" + k);
                    anim.Restart();
                }
            }
            int oldNpc = 0, newNpc = 0;   // 第 7 批只換玩家：場上其他人還是舊人物
            foreach (var m in FindObjectsByType<MonsterAnim>(FindObjectsSortMode.None))
            {
                if (m.transform.IsChildOf(P.transform)) continue;
                if (m.name.StartsWith("chr_")) oldNpc++;
                if (m.name.StartsWith("hero_")) newNpc++;
            }
            Check(oldNpc > 0 && newNpc == 0, "NPC 和冒險者維持原本的人物（" + oldNpc + " 個）");
            P.inventory.headId = "";
            P.ChangeJob((int)Job.Swordsman);
            P.outfitChosen = true;
            P.SetOutfit("beginner");
            yield return Wear("plate_05", null);
            Check(P.Model3DName == "chr_player", "自己在選單選見習旅人外觀：照選的（" + P.Model3DName + "）");
            var keep = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            keep.outfitChosen = false;
            P.ApplySave(keep);
            yield return null;
            Check(P.Model3DName == "hero_sword", "沒選過外觀的存檔讀回來：劍士的造型（" + P.Model3DName + "）");

            // ── 保留的全身變裝（WeaponOnly = false） ──
            OutfitLook.WeaponOnly = false;
            // ── 衣服決定模型 ──
            Check(P.stats.job == (int)Job.Swordsman, "新角色是劍士");
            yield return Wear(null, null);
            string start = CharacterModels.ForOutfit(P.outfit);
            Check(P.Model3DName == start, "新角色沒穿衣服：維持原本的樣子（" + P.Model3DName + "）");
            Check(Near(BodyColor(), Color.white), "沒穿衣服不染色");
            Shot("01_新角色_沒穿");
            yield return Wear("cotton_shirt", null);
            Check(P.Model3DName == "chr_swordsman", "一開始的棉襯衫也是棉衣：劍士的制服（" + P.Model3DName + "）");

            string[] armors = { "plate_05", "robe_05", "vest_05", "cotton_05" };
            string[] want = { "chr_swordsman", "chr_mage", "chr_thief", "chr_swordsman" };
            string[] label = { "鎧甲", "魔法衣", "背心", "棉衣" };
            for (int i = 0; i < armors.Length; i++)
            {
                yield return Wear(armors[i], null);
                var d = ItemDatabase.Get(armors[i]);
                Color c = Color.Lerp(Color.white, OutfitLook.DyeOf(d), OutfitLook.BodyTint);
                Check(P.Model3DName == want[i] && Near(BodyColor(), c),
                    "劍士穿" + label[i] + "「" + d.name + "」：" + P.Model3DName + "，染成衣服的顏色");
                Shot("02_劍士_" + label[i] + "_" + d.name);
            }
            // 同一種衣服不同件，顏色不同
            yield return Wear("plate_02", null);
            Color c2 = BodyColor();
            Shot("03_鎧甲_" + ItemDatabase.Get("plate_02").name);
            yield return Wear("plate_08", null);
            Shot("03_鎧甲_" + ItemDatabase.Get("plate_08").name);
            Check(P.Model3DName == "chr_swordsman" && !Near(c2, BodyColor()), "鎧甲第 2 件和第 8 件顏色不一樣");

            // 棉衣 = 職業的制服
            string[] uniform = { "chr_swordsman", "chr_archer", "chr_mage", "chr_priest", "chr_thief", "chr_merchant" };
            for (int j = 1; j < JobDatabase.Count; j++)
            {
                P.ChangeJob(j);
                yield return Wear("cotton_05", null);
                Check(P.Model3DName == uniform[j], JobDatabase.Names[j] + "穿棉衣：職業的制服（" + P.Model3DName + "）");
                Shot("04_棉衣_" + JobDatabase.Names[j]);
                yield return Wear("plate_05", null);
                Check(P.Model3DName == "chr_swordsman", JobDatabase.Names[j] + "穿鎧甲：騎士");
                yield return Wear(null, null);
                Check(P.Model3DName == uniform[j], JobDatabase.Names[j] + "脫掉：回到職業外觀");
            }
            P.ChangeJob((int)Job.Swordsman);

            // ── 武器 ──
            if (cc != null) { cc.distance = 6f; cc.SnapToTarget(); }
            string[] cls = { "sword", "dagger", "bow", "staff", "axe" };
            string[] job = { "劍", "小刀", "弓", "法杖", "斧頭" };
            int[] tiers = { 3, 9, 13 };
            for (int i = 0; i < cls.Length; i++)
            {
                foreach (int t in tiers)
                {
                    string id = cls[i] + "_" + t.ToString("00");
                    var d = ItemDatabase.Get(id);
                    if (d == null) { Check(false, "找不到武器 " + id); continue; }
                    yield return Wear("cotton_05", id);
                    var w = P.Weapon3D;
                    string g = t >= 13 ? "終極" : t >= 7 ? "高級" : "普通";
                    string expect = cls[i] == "sword" ? (t >= 13 ? "wpn_sword_4" : t >= 7 ? "wpn_sword_3" : "wpn_sword_2h")
                                  : cls[i] == "dagger" ? (t >= 13 ? "wpn_dagger_3" : t >= 7 ? "wpn_dagger_2" : "wpn_dagger")
                                  : "wpn_" + cls[i] + "_" + (t >= 13 ? 3 : t >= 7 ? 2 : 1);
                    bool left = cls[i] == "bow";
                    bool hand = w != null && w.parent != null && w.parent.name.EndsWith(left ? "LeftHand" : "RightHand");
                    Check(w != null && w.name == expect && hand,
                        job[i] + "（" + g + "）「" + d.name + "」：" + (w != null ? w.name : "沒有模型") + (left ? "，拿在左手" : "，拿在右手"));
                    if (w != null)
                    {
                        var rs = w.GetComponentsInChildren<Renderer>();
                        var b = rs.Length > 0 ? rs[0].bounds : new Bounds();
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        Debug.Log("[Look] " + id + " " + w.name + " 世界大小 " + b.size.ToString("0.00") + " 長度 " + CharacterModels.WeaponLength(id).ToString("0.00"));
                        Profile(w);
                    }
                    Shot("05_" + job[i] + "_" + g + "_" + d.name);
                }
            }

            // ── 終極裝備的光暈 ──
            if (cc != null) { cc.distance = 8f; cc.SnapToTarget(); }
            yield return Wear("plate_05", "sword_05");
            Check(P.Model3DName == "chr_swordsman" && !UltimateAura.BodyOn(P.transform), "沒有終極裝備：沒有光暈");
            yield return Wear("plate_13", "sword_05");
            Check(UltimateAura.BodyOn(P.transform) && !UltimateAura.WeaponOn(P.transform) && Near(BodyColor(), Color.Lerp(Color.white, OutfitLook.Gold, OutfitLook.BodyTint)),
                "終極鎧甲「" + ItemDatabase.Get("plate_13").name + "」：金色、身上有光暈");
            yield return new WaitForSeconds(0.8f);
            Shot("06_終極鎧甲");
            yield return Wear("cotton_05", "sword_13");
            Check(UltimateAura.BodyOn(P.transform) && UltimateAura.WeaponOn(P.transform), "終極武器「" + ItemDatabase.Get("sword_13").name + "」：身上和武器都有光點");
            yield return new WaitForSeconds(0.8f);
            Shot("06_終極武器");
            yield return Wear("cotton_05", "sword_05", "shoes_13");
            Check(UltimateAura.BodyOn(P.transform) && !UltimateAura.WeaponOn(P.transform), "終極鞋子：身上有光暈");
            yield return Wear("plate_13", "sword_13", "shoes_13");
            yield return new WaitForSeconds(0.8f);
            Shot("06_全身終極");
            yield return Wear("cotton_05", "sword_05");
            Check(!UltimateAura.BodyOn(P.transform) && !UltimateAura.WeaponOn(P.transform), "脫掉終極裝備：光暈消失");

            // ── 劍士模型借主角的動作 ──
            Check(P.Model3DName == "chr_swordsman" && P.GreatswordCombo, "劍士模型有大劍連擊的動作（借主角的）");

            // ── 存讀檔 ──
            yield return Wear("robe_07", "staff_08");
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            yield return Wear(null, null);
            P.ApplySave(data);
            yield return null;
            Check(P.Model3DName == "chr_mage" && P.Weapon3D != null && P.Weapon3D.name == "wpn_staff_2", "存檔讀回來：魔法衣＋法杖的樣子一樣");

            Debug.Log("[Test] 變裝測試完成：通過 " + pass + "、失敗 " + fail);
        }
    }
}
