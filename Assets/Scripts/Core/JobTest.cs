using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -jobtest，可加 -jobshots 資料夾 截圖）：六個職業的資料、轉職官、換職業時能力點和技能點對調、存讀檔、
    /// 各職業的普攻和每一招技能真的打得到、被動和增益。全程不寫存檔。
    /// </summary>
    public class JobTest : MonoBehaviour
    {
        int pass, fail;
        string shots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-jobtest") < 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = true;   // 不播劇情：走近布丁會說話，打斷攻擊（第 24 批）
            var go = new GameObject("[JobTest]");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<JobTest>();
            int k = System.Array.IndexOf(args, "-jobshots");
            if (k >= 0 && k + 1 < args.Length) t.shots = args[k + 1];
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 職業" + (ok ? "　通過：" : "　失敗：") + what);
        }

        void Shot(string name)
        {
            if (string.IsNullOrEmpty(shots)) return;
            System.IO.Directory.CreateDirectory(shots);
            var cam = Camera.main;   // 鏡頭畫面存成 1280×720（不含介面），跟 TestTools 一樣
            if (cam == null) return;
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

        IEnumerator Start()
        {
            // ── 資料表 ──
            bool own = true, five = true;
            var seen = new HashSet<int>();
            for (int j = 0; j < JobDatabase.Count; j++)
            {
                var sk = JobDatabase.Skills(j);
                if (j != (int)Job.Swordsman && j != (int)Job.BlackMage) five &= sk.Length == 5 && PlayerController.IsUltimate(sk[4]);
                foreach (int sid in sk) own &= seen.Add(sid);
            }
            Check(own && five && seen.Count == SkillDatabase.StoryFrom - 1 && JobDatabase.JobOf((int)SkillId.Heal) < 0,
                "6 個職業、" + SkillDatabase.StoryFrom + " 個技能：每招只屬於一個職業，新職業各 4 招＋1 招奧義，療癒共通");
            bool slotOk = true;
            for (int j = 0; j < JobDatabase.Count; j++)
            {
                var d = JobDatabase.DefaultSlots(j);
                slotOk &= JobDatabase.Allows(j, d[0]) && JobDatabase.Allows(j, d[1]) && JobDatabase.Allows(j, d[2]) && PlayerController.IsUltimate(d[2]) && !PlayerController.IsUltimate(d[0]);
            }
            Check(slotOk, "每個職業的預設 Q、E、R 都是自己的技能，R 是奧義");
            var def = SkillDatabase.DefaultLevels();
            Check(def.Length == SkillDatabase.Count && def[(int)SkillId.DoubleShot] == 1 && def[(int)SkillId.ShadowStrike] == 1 && def[(int)SkillId.WhirlAxe] == 1 && def[(int)SkillId.HolyLight] == 1
                && SkillDatabase.Upgrade(new int[18])[(int)SkillId.HolyLight] == 1, "新職業的第一招一開始就會（舊存檔也補上）");

            // ── 城鎮：轉職官 ──
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            NpcShop master = null;
            foreach (var n in NpcShop.All) if (n.kind == NpcKind.Job) master = n;
            Check(master != null && master.npcName == "席拉的練武場", "城鎮有轉職官");

            var P = PlayerController.Instance;
            Check(P.stats.job == 0 && P.stats.jobName == "劍士", "新角色是劍士");
            P.stats.baseLevel = 40;
            P.stats.statPoints = 250;
            P.stats.skillPoints = 39;
            P.stats.str = 30;
            int budget = P.StatBudget();
            int sp0 = P.stats.skillPoints;

            // 劍士 → 弓箭手：第一次當，自動配點
            Check(P.ChangeJob((int)Job.Archer), "換成弓箭手");
            var s = P.stats;
            Check(s.jobName == "弓箭手" && P.outfit == "archer", "名字、外觀換成弓箭手（" + P.outfit + "）");
            Check(P.StatBudget() == budget && s.dex > s.agi && s.agi > s.vit && s.str == 1 && s.intel == 1,
                "能力點一樣多（" + budget + "），照比例配：DEX " + s.dex + "、AGI " + s.agi + "、VIT " + s.vit + "、LUK " + s.luk + "，剩 " + s.statPoints);
            Check(s.skillPoints == 39 && P.skillLevels[(int)SkillId.DoubleShot] == 1, "弓箭手有自己的 39 點技能點");
            Check(PlayerController.SlotSkill(0) == (int)SkillId.DoubleShot && PlayerController.SlotSkill(2) == (int)SkillId.StarfallArrows, "技能欄換成弓箭手的");
            Check(!PlayerController.CanSlot(0, (int)SkillId.CrescentWave) && PlayerController.CanSlot(0, (int)SkillId.Heal), "不能放劍士的技能，療癒可以");
            P.skillLevels[(int)SkillId.CrescentWave] = 1;
            int spBefore = s.sp;
            P.UseSkill((int)SkillId.CrescentWave);
            Check(s.sp == spBefore && P.SkillCooldown((int)SkillId.CrescentWave) <= 0f, "弓箭手用不出劍氣波");
            int atkDex = s.StatusAtk;
            s.skillPoints = 10;   // 弓箭手花掉一些技能點

            // 換回劍士：點數都在
            Check(P.ChangeJob((int)Job.Swordsman) && P.stats.str == 30 && P.stats.statPoints == 250 && P.stats.skillPoints == sp0, "換回劍士：STR 30、能力點 250、技能點 " + sp0 + " 都還在");
            Check(PlayerController.SlotSkill(0) == (int)SkillId.CrescentWave, "劍士的技能欄回來了");
            Check(atkDex > P.stats.StatusAtk, "弓箭手的 ATK 看 DEX（弓箭手 " + atkDex + "、劍士 " + P.stats.StatusAtk + "）");

            // 劍士升到 45 級再換回弓箭手：補發這 5 級的點數
            P.stats.baseLevel = 45;
            P.ChangeJob((int)Job.Archer);
            int extra = 0; for (int L = 41; L <= 45; L++) extra += 3 + L / 5;
            Check(P.stats.skillPoints == 15 && P.StatBudget() == budget + extra, "離開時升的 5 級：補發技能點 5、能力點 " + extra);

            // 存讀檔
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveSystem.Capture(P)));
            P.ChangeJob((int)Job.Axeman);
            P.ApplySave(data);
            Check(P.stats.job == (int)Job.Archer && P.stats.jobName == "弓箭手" && P.outfit == "archer" && P.stats.builds.Length == JobDatabase.Count && P.stats.builds[0].str == 30,
                "存檔讀回來：還是弓箭手，劍士的配點也存著");

            // 被動
            P.ChangeJob((int)Job.Swordsman);
            P.ChangeJob((int)Job.Axeman);
            float hpRate = (float)P.stats.MaxHP / Mathf.FloorToInt((35 + P.stats.baseLevel * 15) * (1f + P.stats.vit / 100f));
            Check(Mathf.Abs(hpRate - 1.2f) < 0.02f, "斧師最大 HP +20%（" + P.stats.MaxHP + "）");
            P.ChangeJob((int)Job.Assassin);
            Check(P.stats.Crit == 1 + P.stats.luk / 3 + 10, "刺客爆擊 +10（" + P.stats.Crit + "）");
            P.ChangeJob((int)Job.WhiteMage);
            Check(Mathf.Abs(P.DamageTakenMult - 0.9f) < 0.001f, "白魔法師受到的傷害 −10%");

            // ── 關卡裡實戰：每個職業的普攻和每一招 ──
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return null;
            if (StageStory.Active) StageStory.Skip();
            yield return new WaitForSeconds(0.5f);
            P = PlayerController.Instance;
            var cc = CameraController.Instance;
            Monster m = null;
            for (int j = 1; j < JobDatabase.Count; j++)
            {
                P.ChangeJob(j);
                foreach (int k in JobDatabase.Skills(j)) P.skillLevels[k] = SkillDatabase.Get(k).maxLevel;
                string jn = JobDatabase.Names[j];
                var atk = JobDatabase.Attack(j);

                // 普攻：遠距離職業站在 6 公尺外，近戰站在 1.8 公尺
                m = Fresh(m, P, atk.ranged ? 6f : 1.8f);
                int h0 = m.hp;
                Vector3 p0 = P.transform.position;
                P.ActionAttack(false);
                yield return new WaitForSeconds(atk.time[0] + 0.5f);
                Check(m.hp < h0 && (!atk.ranged || FlatDist(P.transform.position, p0) < 0.5f),
                    jn + "普攻打中（" + (h0 - m.hp) + "）" + (atk.ranged ? "，站著射不往前衝" : ""));

                foreach (int k in JobDatabase.Skills(j))
                {
                    var info = SkillDatabase.Get(k);
                    string nm = info.name.Split(' ')[0];
                    m = Fresh(m, P, info.castTime > 0f ? 5f : k == (int)SkillId.ShadowStrike || k == (int)SkillId.ThousandShadows ? 4f : 2.5f);
                    if (cc != null) { cc.distance = PlayerController.IsUltimate(k) ? 24f : 18f; cc.SnapToTarget(); }
                    h0 = m.hp;
                    int spb = P.stats.sp;
                        P.UseSkill(k);
                    bool casting = P.Casting;
                    float shotAt = info.castTime * (j == (int)Job.BlackMage ? 0.8f : 1f) + (PlayerController.IsUltimate(k) ? 0.9f : 0.35f);
                    yield return new WaitForSeconds(shotAt);
                    Shot(jn + "_" + nm);
                    yield return new WaitForSeconds(2.2f);
                    bool cost = P.stats.sp < spb;
                    if (k == (int)SkillId.WarCry) Check(cost && P.WarCryOn && P.stats.atkBuff > 1.2f && P.DamageTakenMult < 0.85f, jn + "「" + nm + "」：ATK ×1.3、受傷 −20%");
                    else if (k == (int)SkillId.GuardLight) Check(cost && P.GuardOn && P.DamageTakenMult < 0.65f, jn + "「" + nm + "」：受傷 −30%（白魔法師被動一起算 ×" + P.DamageTakenMult.ToString("0.00") + "）");
                    else Check(cost && m != null && m.hp < h0 && !P.InSuper, jn + "「" + nm + "」打中（" + (m != null ? h0 - m.hp : 0) + "）" + (casting ? "，有詠唱" : ""));
                }
            }

            // 黑魔法師：詠唱 −20%
            P.ChangeJob((int)Job.BlackMage);
            P.skillLevels[(int)SkillId.FireLance] = 5;
            m = Fresh(m, P, 5f);
            P.UseSkill((int)SkillId.FireLance);
            bool started = P.Casting;
            yield return new WaitForSeconds(0.45f);   // 火焰箭本來 0.5 秒
            Check(started && !P.Casting, "黑魔法師詠唱 −20%：火焰箭 0.4 秒就放出");

            P.ChangeJob((int)Job.Swordsman);
            Check(P.stats.job == 0 && PlayerController.SlotSkill(2) == (int)SkillId.GoldenDragon, "最後換回劍士");
            Debug.Log("[Test] 職業測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>一隻打不死的魔王放在玩家面前 dist 公尺，玩家面向牠、補滿 HP、SP，冷卻歸零</summary>
        static Monster Fresh(Monster m, PlayerController P, float dist)
        {
            if (m == null || m.IsDead) m = StageManager.Instance.Spawn("puru_king", P.transform.position + new Vector3(dist, 0f, 0f));
            m.hp = 9999999;
            foreach (var x in new List<Monster>(Monster.All)) if (x != m) x.gameObject.SetActive(false);   // 只留這隻，技能才會找牠當目標
            Vector3 c = P.transform.position; c.y = 0f;
            Vector3 f = P.transform.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            Vector3 mp = WorldBuilder.ClampToMap(c + f.normalized * dist);
            m.transform.position = new Vector3(mp.x, m.transform.position.y, mp.z);
            P.transform.rotation = Quaternion.LookRotation(f.normalized);
            P.stats.hp = P.stats.MaxHP;
            P.stats.sp = P.stats.MaxSP;
            for (int i = 0; i < SkillDatabase.Count; i++) P.ResetCooldown(i);
            return m;
        }

        static float FlatDist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
