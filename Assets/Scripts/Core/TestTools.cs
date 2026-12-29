using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用，只有加啟動參數才會執行，不影響一般遊玩：
    ///   -shot 檔案.png [-yaw 角度] [-zoom 距離]   幾秒後把鏡頭畫面存成圖片（可搭配 -batchmode，不開視窗）
    ///   -walktest                                 隨機走很多趟，檢查會不會走進物件或卡住
    ///   -questtest                                用新角色跑一遍任務 1～3，檢查狀態、進度、獎勵、存讀檔
    ///   -maptest                                  走進傳送點來回換地圖、在草原復活，檢查角色資料和位置
    ///   -map 地圖代號                             直接從某張地圖開始（例如 -map east_field，可搭配 -shot）
    ///   -magictest [-shotdir 資料夾]               施放 4 種元素魔法，檢查詠唱、扣 SP、傷害、中斷（搭配 -map east_field）
    ///   -skilltest [-shotdir 資料夾]               施放 8 個新技能（劍士 4、魔法師 4），檢查扣 SP、冷卻、打中怪物並截圖（搭配 -map east_field）
    ///   -swingtest [-weapon 武器代號] [-shotdir 資料夾]  裝上武器（預設 sword 大劍）連打兩輪三段連擊＋重斬，可開視窗錄影（搭配 -map east_field）
    /// 有任何測試參數時都會停用存檔，測試不會改到真正的存檔。
    /// </summary>
    public class TestTools : MonoBehaviour
    {
        string shot;
        float yaw, zoom = 30f;
        bool walk, quest, mapTest, magic, arpg, fx, skills, swing, battle, match;
        string shotDir;
        string weapon = "sword";   // -swingtest 要裝的武器

        public static void Init(GameObject host, string[] args)
        {
            TestTools t = null;
            for (int i = 0; i < args.Length; i++)
            {
                bool hasNext = i + 1 < args.Length;
                if (args[i] == "-shot" && hasNext) { t = t ?? host.AddComponent<TestTools>(); t.shot = args[i + 1]; }
                if (args[i] == "-walktest") { t = t ?? host.AddComponent<TestTools>(); t.walk = true; }
                if (args[i] == "-questtest") { t = t ?? host.AddComponent<TestTools>(); t.quest = true; }
                if (args[i] == "-magictest") { t = t ?? host.AddComponent<TestTools>(); t.magic = true; }
                if (args[i] == "-arpgtest") { t = t ?? host.AddComponent<TestTools>(); t.arpg = true; }
                if (args[i] == "-fxtest") { t = t ?? host.AddComponent<TestTools>(); t.fx = true; }
                if (args[i] == "-skilltest") { t = t ?? host.AddComponent<TestTools>(); t.skills = true; }
                if (args[i] == "-swingtest") { t = t ?? host.AddComponent<TestTools>(); t.swing = true; }
                if (args[i] == "-battletest") { t = t ?? host.AddComponent<TestTools>(); t.battle = true; }
                if (args[i] == "-matchtest") { t = t ?? host.AddComponent<TestTools>(); t.match = true; }
                if (args[i] == "-maptest")
                {
                    var mt = new GameObject("[MapTest]");   // 換地圖時不會被清掉
                    DontDestroyOnLoad(mt);
                    mt.AddComponent<TestTools>().mapTest = true;
                    SaveSystem.Disabled = true;
                }
            }
            if (t == null) return;
            SaveSystem.Disabled = true;   // 測試期間不寫入、不刪除存檔
            JobDatabase.AnyJob = true;    // 舊測試會放所有職業的技能
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-yaw") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out t.yaw);
                if (args[i] == "-zoom") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out t.zoom);
                if (args[i] == "-shotdir") t.shotDir = args[i + 1];
                if (args[i] == "-weapon") t.weapon = args[i + 1];
            }
        }

        IEnumerator Start()
        {
            if (mapTest) { yield return MapTest(); yield break; }
            if (magic) { yield return MagicTest(); yield break; }
            if (arpg) { yield return ArpgTest(); yield break; }
            if (fx) { yield return FxTest(); yield break; }
            if (skills) { yield return SkillTest(); yield break; }
            if (swing) { yield return SwingTest(); yield break; }
            if (battle) { yield return BattleTest(); yield break; }
            if (match) { yield return MatchTest(); yield break; }
            if (quest) QuestTest();
            if (walk) WalkTest();
            if (string.IsNullOrEmpty(shot)) yield break;
            var cc = CameraController.Instance;
            if (cc != null) { cc.yaw = yaw; cc.distance = zoom; cc.SnapToTarget(); }
            yield return new WaitForSecondsRealtime(2.5f);
            Capture(shot);
        }

        /// <summary>把鏡頭畫面存成 1280×720 的圖片（不含介面）</summary>
        static void Capture(string file)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.Destroy(rt);
            Object.Destroy(tex);
            Debug.Log("[Test] 已存圖 " + file + " 位置=" + PlayerController.Instance.transform.position);
        }

        /// <summary>對戰測試（-matchtest，搭配 -map arena）：撿能量、得分、擊破、草叢、倒下復活、存檔位置，再用 8 倍速跑完整場</summary>
        IEnumerator MatchTest()
        {
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 對戰" + (ok ? "　通過：" : "　失敗：") + what);
            };
            yield return new WaitForSeconds(0.5f);
            var p = PlayerController.Instance;
            var m = MatchManager.Instance;
            check(m != null && MatchManager.InArena, "對戰競技場蓋好了");
            if (m == null) { Debug.Log("[Test] 對戰測試完成：通過 " + pass + "、失敗 " + fail); yield break; }
            p.NewCharacter();
            p.stats.baseLevel = 20;
            p.stats.hp = p.stats.MaxHP;
            int bad = 0;
            foreach (var g in m.goals) if (Obstacles.Blocked(g.transform.position)) bad++;
            foreach (var g in m.grass) if (Obstacles.Blocked(g.transform.position)) bad++;
            check(m.goals.Count == 6 && m.grass.Count == 10 && bad == 0, "6 個得分區、10 個草叢，都沒有被樹石擋住");
            check(Trainer.All.Count == 5, "2 個隊友、3 個對手");
            int foes = 0;
            foreach (var mo in Monster.All) if (mo.brain != null) foes++;
            check(foes == 3, "只有對手打得到，隊友不會被鎖定");
            var sv = SaveSystem.Capture(p);
            check(sv.map == MatchManager.ReturnMap && sv.map != MatchManager.ArenaId, "競技場裡存檔，記的是進場前的地方");

            float until = Time.time + 6f;
            while (!m.Playing && Time.time < until) yield return null;
            check(m.Playing, "倒數 3 秒後開始");

            // 電腦先定住（開局的 timeScale 不變，只把他們關掉），一項一項測規則
            foreach (var t in Trainer.All) t.GetComponent<Monster>().enabled = false;
            Vector3 quiet = new Vector3(0f, 0f, 34f);
            p.transform.position = quiet;
            m.Drop(quiet, 20);
            check(m.orbs.Count == 4, "20 能量分成 4 顆球");
            yield return new WaitForSeconds(0.3f);
            check(m.energy == 20 && m.orbs.Count == 0, "走過去就撿起來（" + m.energy + "）");
            m.ToggleScore();
            check(!m.Scoring, "不在得分區裡不能得分");
            var main = m.goals[5];
            p.transform.position = main.transform.position;
            m.ToggleScore();
            check(!m.Scoring && !m.IsOpen(main), "主得分區還沒打開");
            var outer = m.goals[3];
            p.transform.position = outer.transform.position;
            yield return null; yield return null;
            m.ToggleScore();
            check(m.Scoring, "站在橘隊外圍得分區，開始得分");
            p.TakeDamage(1);
            check(!m.Scoring && m.energy == 20, "被打到會中斷，能量還在");
            m.ToggleScore();
            yield return new WaitForSeconds(MatchManager.ScoreTime(20) + 0.3f);
            check(m.score[0] == 20 && m.energy == 0 && outer.filled == 20, "得 20 分");
            m.Score(0, outer, 45, "測試", outer.transform.position);
            check(outer.Broken && m.IsOpen(main), "裝滿 60 就擊破，主得分區打開");
            check(m.GoalAt(0, outer.transform.position) == null, "擊破的得分區不能再得分");

            p.transform.position = m.grass[2].transform.position;
            yield return new WaitForSeconds(1.8f);
            check(m.PlayerHidden, "站進高草叢就躲起來");
            p.OnDealtDamage();
            yield return null; yield return null;
            check(!m.PlayerHidden, "攻擊會現身");

            Trainer rival = null;
            foreach (var t in Trainer.All) if (t.slot.team == 1) { rival = t; break; }
            var slot = rival.slot;
            rival.energy = 10;
            var rb = rival.GetComponent<Monster>();
            rb.enabled = true;
            rival.transform.position = quiet;
            p.transform.position = quiet + new Vector3(0f, 0f, -2f);
            int hp0 = rb.hp;
            p.transform.rotation = Quaternion.identity;
            p.ActionAttack(false);
            yield return new WaitForSeconds(0.6f);
            check(rb.hp < hp0, "玩家打得到對手");
            p.transform.position = new Vector3(0f, 0f, -34f);
            int orbs0 = m.orbs.Count;
            rb.TakeDamage(99999, false);
            check(m.playerKos == 1 && slot.trainer == null && m.orbs.Count > orbs0, "打倒對手：記 1 次擊倒，掉能量球");
            slot.respawn = 0.2f;
            yield return new WaitForSeconds(0.5f);
            check(slot.trainer != null && slot.trainer.Hp > 0.99f, "對手幾秒後重新出場");

            long exp0 = p.stats.baseExp;
            m.energy = 20;
            p.TakeDamage(99999);
            check(p.IsDead && m.energy == 10 && p.stats.baseExp == exp0, "玩家倒下：掉一半能量，不扣經驗值");
            m.playerRespawn = 0.2f;
            yield return new WaitForSeconds(0.5f);
            check(!p.IsDead && MatchManager.Flat(p.transform.position - MatchManager.BasePos(0)) < 1f, "在自己的基地復活");

            // 8 倍速跑完整場：玩家站在基地不動，看電腦會不會自己打怪、得分、互打
            foreach (var t in Trainer.All) t.GetComponent<Monster>().enabled = true;
            m.energy = 0;
            int errors = 0;
            Application.LogCallback onLog = (msg, st, type) => { if (type == LogType.Exception || type == LogType.Error) errors++; };
            Application.logMessageReceived += onLog;
            Time.timeScale = 8f;
            bool bossSeen = false;
            float wall = Time.realtimeSinceStartup;
            while (m.phase != MatchManager.Phase.Over && Time.realtimeSinceStartup - wall < 80f)
            {
                if (m.boss != null) bossSeen = true;
                yield return null;
            }
            Time.timeScale = 1f;
            Application.logMessageReceived -= onLog;
            int ally = 0, enemy = 0, kos = 0;
            foreach (var s in m.slots)
            {
                if (s.team == 0) ally += s.scored; else enemy += s.scored;
                kos += s.kos;
                Debug.Log("[Test] 　" + (s.team == 0 ? "藍 " : "橘 ") + s.name + " 得分 " + s.scored + " 擊倒 " + s.kos);
            }
            check(m.phase == MatchManager.Phase.Over, "5 分鐘到，比賽結束");
            check(bossSeen, "剩 2 分 30 秒時中央頭目出現");
            check(ally > 0 && enemy > 0, "兩隊的電腦都會自己得分（隊友 " + ally + "、對手 " + enemy + "）");
            check(kos > 0, "兩隊會互打（電腦共擊倒 " + kos + " 次）");
            check(errors == 0, "整場沒有錯誤訊息");
            Debug.Log("[Test] 最後比分：藍 " + m.score[0] + "、橘 " + m.score[1]);
            hp0 = p.stats.hp;
            p.TakeDamage(50);
            check(p.stats.hp == hp0, "比賽結束後不會再受傷");
            Debug.Log("[Test] 對戰測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>戰鬥測試（-battletest，搭配 -map east_field）：技能欄、奧義集氣、瞄準、連續擊倒、回城</summary>
        IEnumerator BattleTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 戰鬥" + (ok ? "　通過：" : "　失敗：") + what);
            };
            p.NewCharacter();   // 存檔已停用
            int[] old = { PlayerController.SlotSkill(0), PlayerController.SlotSkill(1), PlayerController.SlotSkill(2) };   // 測完放回去
            int wave = (int)SkillId.CrescentWave, spike = (int)SkillId.GlacialSpike, dragon = (int)SkillId.GoldenDragon, nova = (int)SkillId.Nova;
            PlayerController.SetSlot(0, wave);
            PlayerController.SetSlot(1, spike);
            PlayerController.SetSlot(2, dragon);
            PlayerController.SetSlot(0, dragon);
            check(PlayerController.SlotSkill(0) == wave, "奧義不能放進 Q");
            PlayerController.SetSlot(0, spike);
            check(PlayerController.SlotSkill(0) == spike && PlayerController.SlotSkill(1) == wave, "放進已經在另一格的技能 = 兩格對調");
            PlayerController.SetSlot(0, wave);

            check(!p.UseSlot(0, Vector3.zero), "還沒學的技能不能用");
            bool all = true;
            for (int i = 0; i < SkillDatabase.StoryFrom; i++) all &= PlayerController.CanSlot(PlayerController.IsUltimate(i) ? 2 : 1, i);
            check(all, "" + SkillDatabase.StoryFrom + " 個技能都可以放進技能欄");
            check(!p.LevelUpSkill(wave), "沒有技能點數不能升級");
            p.stats.skillPoints = 1;
            check(p.LevelUpSkill(wave) && p.skillLevels[wave] == 1 && p.stats.skillPoints == 0, "按「＋」花 1 點學會技能");

            p.stats.baseLevel = 30;
            p.stats.str = 30;
            p.stats.intel = 30;
            p.skillLevels[wave] = p.skillLevels[spike] = p.skillLevels[dragon] = p.skillLevels[nova] = 5;
            p.stats.hp = p.stats.MaxHP;
            p.stats.sp = 0;   // SP 歸零也要放得出來
            PlayerController.UltCharge = 0f;

            System.Func<float, Monster> near = dist =>   // 站到最近的怪旁邊
            {
                var mm = NearestMonster(p.transform.position);
                if (mm == null) return null;
                Vector3 mp = mm.transform.position; mp.y = 0f;
                p.transform.position = WorldBuilder.ClampToMap(mp + new Vector3(0f, 0f, -dist));
                p.stats.hp = p.stats.MaxHP;
                return NearestMonster(p.transform.position);   // 搬過去後可能有別隻更近：技能會打最近的，所以檢查那一隻
            };
            var m = near(3f);
            check(m != null, "地圖上有怪物");
            if (m == null) { Debug.Log("[Test] 戰鬥測試完成：通過 " + pass + "、失敗 " + fail); yield break; }
            int hp0 = m.hp;
            check(p.UseSlot(0, Vector3.zero) && p.SkillCooldown(wave) > 0f, "Q 劍氣波：SP 是 0 也放得出來，開始冷卻");
            check(!p.UseSlot(0, Vector3.zero), "冷卻中不能再放");
            yield return new WaitForSeconds(0.8f);
            check(m == null || m.IsDead || m.hp < hp0, "劍氣波自動瞄準，打中最近的敵人");
            check(PlayerController.UltCharge > 0.02f, "打中敵人，奧義集氣 " + Mathf.FloorToInt(PlayerController.UltCharge * 100f) + "%");

            m = near(5f);
            check(p.UseSlot(1, Vector3.zero) && p.Casting, "E 冰河突刺：開始詠唱");
            yield return new WaitForSeconds(SkillDatabase.Get(spike).castTime + 0.3f);
            check(p.SkillCooldown(spike) > 0f, "詠唱完放出，SP 是 0 也可以");

            PlayerController.UltCharge = 0.5f;
            check(!p.UseSlot(2, Vector3.zero), "奧義沒集滿不能放");
            m = near(4f);
            PlayerController.UltCharge = 1f;
            check(p.UseSlot(2, Vector3.zero) && PlayerController.UltCharge < 0.1f, "奧義集滿，放出金龍並用掉集氣");
            yield return new WaitForSeconds(1.6f);

            // 瞄準：往沒有怪的方向放，人要轉過去
            Vector3 right = Vector3.right;
            p.transform.position = WorldBuilder.ClampToMap(MapRegistry.Current.start);
            yield return new WaitForSeconds(1.6f);
            check(p.UseSlot(0, right) && Vector3.Angle(p.transform.forward, right) < 26f, "按住瞄準：朝指定的方向放");
            yield return new WaitForSeconds(0.6f);

            // 魔法師奧義：詠唱完才用掉集氣
            PlayerController.SetSlot(2, nova);
            m = near(5f);
            PlayerController.UltCharge = 1f;
            check(p.UseSlot(2, Vector3.zero) && p.Casting && PlayerController.UltCharge >= 1f, "終焉新星：詠唱中還沒用掉集氣");
            float until = Time.time + SkillDatabase.Get(nova).castTime + 1f;
            while (p.Casting && Time.time < until) yield return null;
            check(PlayerController.UltCharge < 0.9f || p.SkillCooldown(nova) <= 0f, "終焉新星：放出才用掉集氣");

            p.transform.position = WorldBuilder.ClampToMap(MapRegistry.Current.start);
            yield return new WaitForSeconds(0.5f);
            p.stats.hp = p.stats.MaxHP;
            p.ToggleRecall();
            check(p.Recalling, "B 回城：開始倒數");
            p.Dodge(Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            check(!p.Recalling, "回城途中翻滾會中斷");

            // 原本的 7 個技能也能放進 Q：放得出來、不扣 SP、會冷卻
            p.stats.baseLevel = 60;   // 等前面的怪打完也不會倒
            for (int i = 0; i < (int)SkillId.CrescentWave; i++)
            {
                p.skillLevels[i] = 5;
                PlayerController.SetSlot(0, i);
                yield return new WaitForSeconds(0.9f);
                near(3f);
                p.stats.sp = 0;
                bool used = p.UseSlot(0, Vector3.zero);
                float end = Time.time + 1.5f;
                while (p.Casting && Time.time < end) yield return null;
                check(used && p.SkillCooldown(i) > PlayerController.SlotCooldown(i) - 0.5f, SkillDatabase.Get(i).name.Split(' ')[0] + "：放在 Q 放得出來，冷卻 " + PlayerController.SlotCooldown(i) + " 秒");
            }
            int bk = (int)SkillId.BunshinKen, cl = (int)SkillId.ChainLightning;
            PlayerController.SetSlot(0, bk);
            p.skillLevels[bk] = 0;
            p.skillLevels[cl] = 1;
            check(p.AutoSlot(cl) == 0 && PlayerController.SlotSkill(0) == cl && p.AutoSlot((int)SkillId.HeavySlash) == -1, "學到新技能：自動放進沒學會的那一格，都滿了就不動");
            for (int k = 0; k < 3; k++) PlayerController.SetSlot(k, old[k]);
            check(Resources.LoadAll<Texture2D>("Hud").Length >= 27, "27 張按鈕圖示都讀得到");
            Debug.Log("[Test] 戰鬥測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>魔法測試：在有怪物的地圖（-map east_field）把 4 種魔法各放一次</summary>
        IEnumerator MagicTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 魔法" + (ok ? "　通過：" : "　失敗：") + what);
            };

            int frames = SpellVfx.LoadedCount(Magic.AllFrames);
            check(frames == Magic.AllFrames.Length, "20 張元素特效圖都讀得到（" + frames + " 張）");
            p.NewCharacter();   // 存檔已停用，不會影響真正的存檔
            check(p.skillLevels.Length == SkillDatabase.Count && p.skillLevels[(int)SkillId.FireLance] == 1 && p.skillLevels[(int)SkillId.FrostLance] == 0,
                "新角色會火焰箭 Lv1，其他魔法還沒學");
            var up = SkillDatabase.Upgrade(new[] { 3, 2, 1 });
            check(up.Length == SkillDatabase.Count && up[0] == 3 && up[1] == 2 && up[2] == 1 && up[(int)SkillId.FireLance] == 1,
                "舊存檔的 3 個技能等級不變，補上新魔法");
            check(QuestManager.SkillKey((int)SkillId.WindCutter) == "wind_cutter", "任務可以用魔法的代號");

            // 練到 30 級、INT 30，HP 夠多不會被怪打死
            p.stats.baseLevel = 30;
            p.stats.intel = 30;
            for (int i = SkillDatabase.FirstMagic; i < SkillDatabase.MagicEnd; i++) p.skillLevels[i] = 5;
            p.stats.hp = p.stats.MaxHP;

            string[] files = { "fire", "ice", "lightning", "wind" };
            for (int i = SkillDatabase.FirstMagic; i < SkillDatabase.MagicEnd; i++)
            {
                var info = SkillDatabase.Get(i);
                string nm = info.name.Split(' ')[0];
                var m = NearestMonster(p.transform.position);
                if (m == null) { check(false, nm + "：地圖上沒有怪物（要加 -map east_field）"); break; }
                p.transform.position = WorldBuilder.ClampToMap(m.transform.position + new Vector3(0f, 0f, -5f));   // 站到怪物前方 5 公尺
                var cc = CameraController.Instance;
                if (cc != null) { cc.distance = 22f; cc.SnapToTarget(); }
                p.stats.sp = p.stats.MaxSP;
                int sp0 = p.stats.sp, cost = SkillDatabase.SpCost(i, 5);
                var hp0 = new System.Collections.Generic.Dictionary<Monster, int>();
                foreach (var x in Monster.All) if (x != null && !x.IsDead) hp0[x] = x.hp;

                p.UseSkill(i);
                check(p.Casting && p.stats.sp == sp0, nm + "：開始詠唱，還沒扣 SP");
                yield return new WaitForSeconds(info.castTime + 0.25f);
                if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "magic_" + files[i - SkillDatabase.FirstMagic] + ".png"));
                yield return new WaitForSeconds(0.9f);

                int regen = 1 + p.stats.MaxSP / 100 + p.stats.intel / 6;   // 等待時可能剛好自然回一次 SP
                int used = sp0 - p.stats.sp;
                check(!p.Casting && (used == cost || used == cost - regen), nm + "：放出後扣 " + cost + " SP（實際 " + used + "）");
                int hits = 0;
                foreach (var kv in hp0) if (kv.Key == null || kv.Key.IsDead || kv.Key.hp < kv.Value) hits++;
                check(hits > 0, nm + "：打中 " + hits + " 隻怪物");
            }

            yield return new WaitForSeconds(1.2f);   // 等冷卻結束
            p.stats.sp = 0;
            p.UseSkill((int)SkillId.FireLance);
            check(!p.Casting && p.stats.sp == 0, "SP 不夠時不會開始詠唱");

            var m2 = NearestMonster(p.transform.position);
            if (m2 != null) p.transform.position = WorldBuilder.ClampToMap(m2.transform.position + new Vector3(0f, 0f, -5f));
            p.stats.sp = p.stats.MaxSP;
            p.UseSkill((int)SkillId.StormCall);   // 詠唱 0.8 秒，比較來得及打斷
            bool started = p.Casting;
            p.MoveTo(p.transform.position + new Vector3(2f, 0f, 0f));
            yield return new WaitForSeconds(1.2f);
            check(started && !p.Casting && p.stats.sp == p.stats.MaxSP, "移動會中斷詠唱，SP 不會被扣");

            Debug.Log("[Test] 魔法測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>動作戰鬥測試（搭配 -map east_field）：連擊、擊退、翻滾無敵、怪物預兆</summary>
        IEnumerator ArpgTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 動作" + (ok ? "　通過：" : "　失敗：") + what);
            };
            p.NewCharacter();               // 存檔已停用；1 級短劍打不死怪，比較好看擊退
            p.stats.baseLevel = 30;         // 只是讓 HP 多一點，不會被打死
            p.stats.hp = p.stats.MaxHP;
            check(PlayerController.ActionMode, "預設是動作操作");

            var m = NearestMonster(p.transform.position);
            if (m == null) { check(false, "地圖上沒有怪物（要加 -map east_field）"); Debug.Log("[Test] 動作測試完成：通過 " + pass + "、失敗 " + fail); yield break; }
            p.transform.position = WorldBuilder.ClampToMap(m.transform.position + new Vector3(0f, 0f, -1.6f));
            var cc = CameraController.Instance;
            if (cc != null) { cc.distance = 18f; cc.SnapToTarget(); }

            // 三段連擊：0 秒按第一下，0.32 秒、0.62 秒各再按一下（揮刀中按 = 接下一段）；
            // 第三段 0.9 秒開始、1.38 秒打中，所以在 0.92 秒記位置、1.57 秒看擊退
            int hp0 = m.hp;
            p.ActionAttack(false);
            yield return new WaitForSeconds(0.32f);
            check(m.IsDead || m.hp < hp0, "第一下打中怪物（HP " + hp0 + " → " + m.hp + "）");
            p.ActionAttack(false);
            yield return new WaitForSeconds(0.3f);
            p.ActionAttack(false);
            yield return new WaitForSeconds(0.3f);
            Vector3 before = m != null ? m.transform.position : Vector3.zero;
            if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "arpg_combo.png"));
            yield return new WaitForSeconds(0.65f);
            if (m != null && !m.IsDead)
                check(Flat(m.transform.position - before) > 0.8f, "第三段把怪物擊退 " + Flat(m.transform.position - before).ToString("0.0") + " 公尺");
            else check(true, "第三段打倒了怪物（不測擊退）");

            // 翻滾：開始時無敵，被打不扣血；滾完會移動、恢復會被打
            yield return new WaitForSeconds(0.6f);
            var hitter = NearestMonster(p.transform.position);
            Vector3 p0 = p.transform.position;
            p.Dodge(Vector3.right);
            check(p.Invulnerable, "翻滾開始時無敵");
            int php = p.stats.hp;
            if (hitter != null) Combat.MonsterActionHitPlayer(hitter, p);
            check(p.stats.hp == php, "無敵時怪物打不到（閃避）");
            yield return new WaitForSeconds(0.5f);
            check(!p.Dodging && Flat(p.transform.position - p0) > 2.5f, "翻滾移動了 " + Flat(p.transform.position - p0).ToString("0.0") + " 公尺");
            php = p.stats.hp;
            if (hitter != null) Combat.MonsterActionHitPlayer(hitter, p);
            check(p.stats.hp < php, "翻滾結束後會被打到");

            // 怪物預兆：站著不動，怪物會先出紅圈，紅圈消失時人在圈內就扣血
            p.stats.hp = p.stats.MaxHP;
            var w = NearestMonster(p.transform.position);
            bool sawWarn = false, hurt = false;
            if (w != null)
            {
                w.Aggro();
                p.transform.position = WorldBuilder.ClampToMap(w.transform.position + new Vector3(0f, 0f, -1.2f));
                float t = 0f;
                while (t < 6f && !sawWarn) { sawWarn = w != null && w.WindingUp && Object.FindAnyObjectByType<AttackWarn>() != null; t += Time.deltaTime; yield return null; }
                if (sawWarn && !string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "arpg_warn.png"));
                int hpW = p.stats.hp;
                t = 0f;
                while (t < 2f && w != null && w.WindingUp) { t += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(0.1f);
                hurt = p.stats.hp < hpW;
            }
            check(sawWarn, "怪物出手前會出現紅圈預兆");
            check(hurt, "預兆結束時站在圈內會被打到");

            // 滑鼠點擊：點地面走過去、點怪物跑過去打到倒、揮刀中點地面會等揮完再走
            foreach (var q in new System.Collections.Generic.List<Monster>(Monster.All)) if (q != null) q.enabled = false;   // 其他怪先不要動（會從 Monster.All 拿掉）
            p.stats.hp = p.stats.MaxHP;
            p.transform.position = WorldBuilder.ClampToMap(new Vector3(0f, 0f, 2f));
            if (Obstacles.Blocked(p.transform.position)) p.transform.position = Obstacles.PushOut(p.transform.position);
            Vector3 goal = WorldBuilder.ClampToMap(p.transform.position + new Vector3(6f, 0f, 0f));
            if (Obstacles.Blocked(goal)) goal = Obstacles.PushOut(goal);
            StartCoroutine(RunPoseCheck(p, check));
            p.ClickGround(goal);
            yield return new WaitForSeconds(3f);
            check(Flat(p.transform.position - goal) < 0.3f, "滑鼠點地面：走到點的位置（差 " + Flat(p.transform.position - goal).ToString("0.00") + " 公尺）");

            if (m == null || m.IsDead) foreach (var q in Object.FindObjectsByType<Monster>(FindObjectsInactive.Exclude)) if (!q.IsDead) { m = q; break; }
            m.enabled = true;
            Vector3 mp = p.transform.position + new Vector3(-7f, 0f, 0f);
            if (Obstacles.Blocked(mp)) mp = Obstacles.PushOut(mp);
            m.transform.position = mp;
            p.stats.baseLevel = 99; p.stats.str = 99; p.stats.dex = 99;
            p.ClickMonster(m);
            float ct = 0f;
            while (ct < 10f && m != null && !m.IsDead) { p.stats.hp = p.stats.MaxHP; ct += Time.deltaTime; yield return null; }
            check(m == null || m.IsDead, "滑鼠點怪物：跑過去打到倒（" + ct.ToString("0.0") + " 秒）");
            yield return new WaitForSeconds(1f);
            Vector3 stay = p.transform.position;
            yield return new WaitForSeconds(0.5f);
            check(Flat(p.transform.position - stay) < 0.05f, "打倒後停下來，不會自己亂走");

            p.ActionAttack(false);
            Vector3 back = p.transform.position + new Vector3(0f, 0f, -3f);
            if (Obstacles.Blocked(back)) back = Obstacles.PushOut(back);
            p.ClickGround(back);
            check(p.Busy, "揮刀中點地面：先把這一刀揮完");
            yield return new WaitForSeconds(2.5f);
            check(Flat(p.transform.position - back) < 0.3f, "揮完後自動走過去");

            Debug.Log("[Test] 動作測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>跑起來 0.4 秒後量一次：身體往前傾 15 度以上（原本約 10 度）、頭沒有往後仰（原本約 -5 度）</summary>
        IEnumerator RunPoseCheck(PlayerController p, System.Action<bool, string> check)
        {
            for (float t = 0f; t < 2f && !p.Model3D.GetComponent<MonsterAnim>().Looping("run"); t += Time.deltaTime) yield return null;   // 剛被打到，要等一下才會開始跑
            yield return new WaitForSeconds(0.4f);
            yield return new WaitForEndOfFrame();
            Transform hips = null, neck = null, head = null, top = null;
            foreach (var t in p.Model3D.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("Hips")) hips = t;
                else if (t.name.EndsWith("Neck")) neck = t;
                else if (t.name.EndsWith("Head")) head = t;
                else if (t.name.EndsWith("HeadTop_End")) top = t;
            }
            var pose = p.Model3D.GetComponent<RunPose>();
            if (pose == null || hips == null || neck == null || head == null || top == null) { check(false, "跑步姿勢：找不到骨頭"); yield break; }
            System.Func<Vector3, float> pitch = v => Mathf.Atan2(Vector3.Dot(v, p.Model3D.forward), v.y) * Mathf.Rad2Deg;
            float body = pitch(neck.position - hips.position), face = pitch(top.position - head.position);
            check(pose.Weight > 0.9f && body > 15f && face > 0f, "跑步時身體往前傾 " + body.ToString("0") + " 度、頭往前 " + face.ToString("0") + " 度");
        }

        /// <summary>技能特效測試（搭配 -map east_field -shotdir）：15 個技能各放一次，確認有產生特效並截圖</summary>
        IEnumerator FxTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 特效" + (ok ? "　通過：" : "　失敗：") + what);
            };
            check(SkillFx.Rune != null && SkillFx.Rune.width == 256 && SkillFx.Dot != null && SkillFx.Ring != null && SkillFx.Beam != null, "程式畫的特效圖都做得出來");
            p.NewCharacter();   // 存檔已停用
            p.stats.baseLevel = 30;
            p.stats.intel = 30;
            for (int i = 0; i < SkillDatabase.Count; i++) p.skillLevels[i] = 5;
            var cc = CameraController.Instance;
            string[] names = { "heavy", "flameburst", "heal", "fire", "ice", "thunder", "wind",
                               "wave", "skyrend", "dance", "dragon", "spike", "chain", "meteor", "nova", "bunshin", "huanglong", "omnislash" };
            for (int i = 0; i < names.Length; i++)   // 原本的 18 招（新職業的技能在 -jobtest 測）
            {
                var m = NearestMonster(p.transform.position);
                if (m == null) { check(false, "地圖上沒有怪物（要加 -map east_field）"); break; }
                Vector3 mp = m.transform.position; mp.y = 0f;
                p.transform.position = WorldBuilder.ClampToMap(mp + new Vector3(0f, 0f, FxOffset(i)));   // 武器技能貼著怪，劍士新技能離 3 公尺，魔法離 5 公尺
                if (cc != null) { cc.distance = 18f; cc.SnapToTarget(); }
                p.stats.hp = p.stats.MaxHP;
                p.stats.sp = p.stats.MaxSP;
                yield return new WaitForSeconds(1.5f);   // 等上一個特效消失、冷卻結束
                if (m == null || m.IsDead) m = NearestMonster(p.transform.position);
                if (m != null)
                {
                    // 怪物這 1.5 秒可能走開了：依牠現在的位置重新站好、面向牠（重斬是往面向砍）
                    mp = m.transform.position; mp.y = 0f;
                    p.transform.position = WorldBuilder.ClampToMap(mp + new Vector3(0f, 0f, FxOffset(i)));
                    Vector3 face = mp - p.transform.position; face.y = 0f;
                    if (face.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(face);
                    if (cc != null) cc.SnapToTarget();
                }
                p.UseSkill(i);
                if (SkillDatabase.IsMagic(i))
                {
                    float cast = SkillDatabase.Get(i).castTime;
                    yield return new WaitForSeconds(cast * 0.6f);
                    if (i == (int)SkillId.StormCall)
                    {
                        check(Object.FindAnyObjectByType<FxQuad>() != null, "詠唱時腳下有魔法陣");
                        if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "fx_cast.png"));
                    }
                    yield return new WaitForSeconds(cast * 0.4f + (i == (int)SkillId.FireLance || i == (int)SkillId.WindCutter ? 0.4f : 0.12f));   // 火球、風刃要等飛到
                }
                else yield return new WaitForSeconds(0.6f);   // 重斬 0.5 秒才揮到
                bool has = SkillFxCount() > 0;
                check(has, names[i] + "：有產生技能特效");
                if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "fx_" + names[i] + ".png"));
            }
            yield return new WaitForSeconds(4f);   // 大招（隕石、新星）的特效比較久
            int left = SkillFxCount();
            check(left == 0, "特效都會自己消失（不會越積越多）" + (left > 0 ? "，還剩 " + left + " 個" : ""));
            Debug.Log("[Test] 特效測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>場上技能特效的數量（不算地圖的環境粒子：灰塵、落葉、水花、煙，那些名稱不是 Fx 開頭）</summary>
        static int SkillFxCount()
        {
            int n = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
                if (ps.gameObject.name.StartsWith("Fx")) n++;
            n += Object.FindObjectsByType<FxQuad>(FindObjectsInactive.Exclude).Length;
            n += Object.FindObjectsByType<FxLight>(FindObjectsInactive.Exclude).Length;
            n += Object.FindObjectsByType<FxBolt>(FindObjectsInactive.Exclude).Length;
            n += SkillFxEx.Alive;   // 新技能的特效物件（劍氣、光柱、冰刺、金龍、隕石…）
            return n;
        }

        /// <summary>特效測試時站在怪物前方幾公尺：武器技能貼著怪，劍士新技能 3 公尺，魔法 5 公尺</summary>
        static float FxOffset(int i) { return i <= 2 ? -1.6f : SkillDatabase.IsSword(i) ? -3f : -5f; }

        /// <summary>新技能測試（搭配 -map east_field [-shotdir]）：8 個新技能各放一次，檢查扣 SP、冷卻、打中怪物，在最華麗的時候截圖</summary>
        IEnumerator SkillTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 新技能" + (ok ? "　通過：" : "　失敗：") + what);
            };
            p.NewCharacter();   // 存檔已停用
            check(p.skillLevels.Length == SkillDatabase.Count && p.skillLevels[(int)SkillId.CrescentWave] == 0 && p.skillLevels[(int)SkillId.Nova] == 0,
                "新角色還不會新技能（共 " + SkillDatabase.Count + " 個技能）");
            var up = SkillDatabase.Upgrade(new[] { 3, 2, 1, 1, 0, 0, 0 });
            check(up.Length == SkillDatabase.Count && up[0] == 3 && up[1] == 2 && up[3] == 1 && up[(int)SkillId.Meteor] == 0,
                "舊存檔（7 個技能）等級不變，補上 8 個新技能");
            check(PlayerController.SkillBar.Length == 10, "技能列有 10 格（數字鍵 1～0）");
            int bk = (int)SkillId.BunshinKen, hl = (int)SkillId.HuangLongKen, om = (int)SkillId.Omnislash;
            bool order = SkillDatabase.SwordTotal(om, 1) > SkillDatabase.SwordTotal(hl, 10);   // 超究 1 級也比黃龍滿級強
            for (int lv = 1; lv <= 10; lv++) order &= SkillDatabase.SwordTotal(bk, lv) < SkillDatabase.SwordTotal(hl, lv);
            check(order, "大劍技強度：分身劍 < 黃龍劍 < 超究武神斬");
            check(PlayerController.CanSlot(0, bk) && PlayerController.CanSlot(1, hl) && PlayerController.CanSlot(2, om) && !PlayerController.CanSlot(0, om), "分身劍、黃龍劍放 Q／E，超究武神斬放 R");
            check(QuestManager.SkillKey((int)SkillId.Meteor) == "meteor", "任務可以用新技能的代號");
            int sp0 = p.stats.sp;
            p.UseSkill((int)SkillId.CrescentWave);
            check(p.stats.sp == sp0, "還沒學的技能不能用，不扣 SP");

            // 練到 30 級、STR／INT 30，新技能都 Lv5
            p.stats.baseLevel = 30;
            p.stats.str = 30;
            p.stats.intel = 30;
            for (int i = (int)SkillId.CrescentWave; i < SkillDatabase.Count; i++) p.skillLevels[i] = 5;
            string[] files = { "wave", "skyrend", "dance", "dragon", "spike", "chain", "meteor", "nova", "bunshin", "huanglong", "omnislash" };
            float[] shotAt = { 0.25f, 0.45f, 0.7f, 0.9f, 0.35f, 0.3f, 1.25f, 0.5f, 0.7f, 1.35f, 1.5f };   // 放出後幾秒最華麗
            var cc = CameraController.Instance;
            for (int k = 0; k < files.Length; k++)
            {
                int i = (int)SkillId.CrescentWave + k;
                var info = SkillDatabase.Get(i);
                string nm = info.name.Split(' ')[0];
                var m = NearestMonster(p.transform.position);
                if (m == null) { check(false, nm + "：地圖上沒有怪物（要加 -map east_field）"); break; }
                Vector3 mp = m.transform.position; mp.y = 0f;
                p.transform.position = WorldBuilder.ClampToMap(mp + new Vector3(0f, 0f, SkillDatabase.IsSword(i) ? -3f : -5f));
                Vector3 face = mp - p.transform.position; face.y = 0f;
                if (face.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(face);
                bool big = i == (int)SkillId.GoldenDragon || i == (int)SkillId.Meteor || i == (int)SkillId.Nova;
                if (cc != null) { cc.distance = big ? 26f : 20f; cc.SnapToTarget(); }
                p.stats.hp = p.stats.MaxHP;
                p.stats.sp = p.stats.MaxSP;
                var hp0 = new System.Collections.Generic.Dictionary<Monster, int>();
                foreach (var x in Monster.All) if (x != null && !x.IsDead) hp0[x] = x.hp;
                int before = p.stats.sp, cost = SkillDatabase.SpCost(i, 5);

                p.UseSkill(i);
                if (SkillDatabase.IsMagic(i))
                {
                    check(p.Casting, nm + "：開始詠唱");
                    yield return new WaitForSeconds(info.castTime + 0.05f);
                }
                int swings = 0, dashes = 0;   // 過程中同時最多有幾片刀光、幾道衝刺的光
                for (float w = 0f; w < shotAt[k]; w += Time.deltaTime)
                {
                    swings = Mathf.Max(swings, Object.FindObjectsByType<FxBladeSwing>(FindObjectsInactive.Exclude).Length);
                    dashes = Mathf.Max(dashes, Object.FindObjectsByType<FxBladeDash>(FindObjectsInactive.Exclude).Length);
                    yield return null;
                }
                if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "skill_" + files[k] + ".png"));
                if (i == (int)SkillId.BunshinKen || i == (int)SkillId.Omnislash)
                    check(swings > 0 && dashes > 0, nm + "：刀光、衝刺的光都有出來（同時最多 " + swings + " 片刀光）");
                if (i == (int)SkillId.HuangLongKen)
                    check(Object.FindAnyObjectByType<FxDragonSeal>() != null && Object.FindAnyObjectByType<FxDragonClaw>() != null
                        && Object.FindAnyObjectByType<FxDragonPearls>() != null && (Object.FindAnyObjectByType<FxGoldSkin>() != null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null), nm + "：紋章、爪痕、龍珠、金色敵人都有出來");
                yield return new WaitForSeconds(Mathf.Max(0f, 1.6f - shotAt[k]));

                int regen = 1 + p.stats.MaxSP / 100 + p.stats.intel / 6;   // 等待時可能剛好自然回一次 SP
                int used = before - p.stats.sp;
                check(!p.Casting && used <= cost && used >= cost - regen, nm + "：扣 " + cost + " SP（實際 " + used + "）");
                check(p.SkillCooldown(i) > 0f, nm + "：放完開始冷卻（還剩 " + p.SkillCooldown(i).ToString("0.0") + " 秒）");
                int hits = 0;
                foreach (var kv in hp0) if (kv.Key == null || kv.Key.IsDead || kv.Key.hp < kv.Value) hits++;
                check(hits > 0, nm + "：打中 " + hits + " 隻怪物");
                float sup = 0f;
                while (p.InSuper && sup < 9f) { sup += Time.deltaTime; yield return null; }   // 等整招放完
                if (i == (int)SkillId.BunshinKen || i == (int)SkillId.Omnislash) check(!p.InSuper && p.transform.position.y < 0.05f, nm + "：放完人回到地面");
                yield return new WaitForSeconds(0.6f);
            }
            yield return new WaitForSeconds(3f);
            check(SkillFxEx.Alive == 0, "新特效物件都會自己消失" + (SkillFxEx.Alive > 0 ? "，還剩 " + SkillFxEx.Alive + " 個" : ""));
            Debug.Log("[Test] 新技能測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>
        /// 揮劍測試（搭配 -map east_field [-weapon 代號] [-shotdir]）：新角色裝上武器（預設 sword 大劍），
        /// 連打兩輪「三段連擊＋重斬」，每輪中間停一下（開視窗錄影時好分段），檢查武器模型、刀光、打中、擊退
        /// </summary>
        IEnumerator SwingTest()
        {
            yield return new WaitForSeconds(2f);   // 等怪物生出來
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 揮劍" + (ok ? "　通過：" : "　失敗：") + what);
            };
            p.NewCharacter();   // 存檔已停用
            p.stats.baseLevel = 30;   // 只是讓 HP、SP 多一點，不會被打死
            var wd = ItemDatabase.Get(weapon);
            string wn = wd != null ? wd.name : weapon;
            p.inventory.Add(weapon, 1);
            p.Equip(weapon);
            check(p.inventory.weaponId == weapon, "裝上 " + wn + "（" + weapon + "）");
            check(PlayerController.ActionMode, "動作操作模式（連擊要用動作模式）");
            yield return null;   // 等一幀：刀光元件在第一次更新動畫時才掛上
            yield return null;
            check(Object.FindAnyObjectByType<SwordTrail>() != null, "手上有武器模型，也掛好刀光");
            bool inks = Resources.Load<Shader>("InkSlash") != null, same = false;
            foreach (InkKind k in System.Enum.GetValues(typeof(InkKind))) inks &= Ink.Tex(k) != null;
            for (int n = 0; n < 40; n++) same |= Ink.ForSwing("slash") == Ink.ForSwing("slash");
            check(inks && !same, "六種手繪刀光的圖和著色器都在，同一招連續兩刀造型不一樣");
            var grip = p.GetComponentInChildren<WeaponGrip>();
            check(grip != null && grip.enabled, "右手握住武器（手指彎起來）");
            if (weapon == "sword") check(p.GreatswordCombo, "大劍用四段大劍動作（斜劈、橫掃、上挑、重錘下砸）");

            var cc = CameraController.Instance;
            for (int round = 1; round <= 2; round++)
            {
                var m = NearestMonster(p.transform.position);
                if (m == null) { check(false, "地圖上沒有怪物（要加 -map east_field）"); break; }
                Vector3 mp = m.transform.position; mp.y = 0f;
                p.transform.position = WorldBuilder.ClampToMap(mp + new Vector3(0f, 0f, -1.8f));
                Vector3 face = mp - p.transform.position; face.y = 0f;
                if (face.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(face);
                if (cc != null) { cc.distance = 12f; cc.SnapToTarget(); }   // 拉近一點，看得到揮劍
                p.stats.hp = p.stats.MaxHP;
                p.stats.sp = p.stats.MaxSP;
                yield return new WaitForSeconds(0.5f);

                // 三段連擊（時間跟動作測試一樣）：第一下 0.25 秒打中，第三段 0.9 秒開始、1.38 秒打中
                int hp0 = m.hp;
                p.ActionAttack(false);
                yield return new WaitForSeconds(0.32f);
                check(m.IsDead || m.hp < hp0, "第 " + round + " 輪：第一下打中（HP " + hp0 + " → " + m.hp + "）");
                p.ActionAttack(false);
                yield return new WaitForSeconds(0.3f);
                p.ActionAttack(false);
                yield return new WaitForSeconds(0.3f);
                Vector3 before = m != null ? m.transform.position : Vector3.zero;
                yield return new WaitForSeconds(0.47f);   // 1.39 秒：第三段剛揮到
                if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "swing_" + weapon + "_combo" + round + ".png"));
                yield return new WaitForSeconds(0.18f);
                if (m != null && !m.IsDead) check(Flat(m.transform.position - before) > 0.8f, "第 " + round + " 輪：第三段擊退 " + Flat(m.transform.position - before).ToString("0.0") + " 公尺");
                else check(true, "第 " + round + " 輪：第三段打倒了怪物（不測擊退）");

                // 重斬（動作模式：往前重砍，0.5 秒揮到）
                yield return new WaitForSeconds(0.5f);
                var b = NearestMonster(p.transform.position);
                if (b != null)
                {
                    Vector3 bp = b.transform.position; bp.y = 0f;
                    Vector3 bf = bp - p.transform.position; bf.y = 0f;
                    if (bf.magnitude > 2f) { p.transform.position = WorldBuilder.ClampToMap(bp - bf.normalized * 1.6f); bf = bp - p.transform.position; bf.y = 0f; }
                    if (bf.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(bf);
                    if (cc != null) cc.SnapToTarget();
                    int bhp = b.hp;
                    p.UseSkill((int)SkillId.HeavySlash);
                    yield return new WaitForSeconds(p.GreatswordCombo ? 0.36f : 0.52f);
                    if (!string.IsNullOrEmpty(shotDir)) Capture(Path.Combine(shotDir, "swing_" + weapon + "_heavy" + round + ".png"));
                    yield return new WaitForSeconds(p.GreatswordCombo ? 0.26f : 0.1f);
                    check(b.IsDead || b.hp < bhp, "第 " + round + " 輪：重斬打中（HP " + bhp + " → " + b.hp + "）");
                }
                yield return new WaitForSeconds(1.5f);   // 停一下，錄影時好分段
            }
            var cuts = new System.Collections.Generic.List<string>();   // 按著一直打：一輪 6 刀
            int lights = 0;   // 看到刀光的幀數
            for (float t = 0f; t < 5f && cuts.Count < 6; t += Time.deltaTime)
            {
                if (Object.FindAnyObjectByType<FxBladeSwing>() != null) lights++;
                p.ActionAttack(false);
                if (p.CutKind != null && (cuts.Count == 0 || cuts[cuts.Count - 1] != p.CutKind)) cuts.Add(p.CutKind);
                yield return null;
            }
            check(cuts.Count == 6 && new System.Collections.Generic.HashSet<string>(cuts).Count == 6, "連著揮 6 刀，每一刀都不一樣（" + string.Join("、", cuts.ToArray()) + "）");
            check(lights > 0, "揮的時候有照劍路線畫的刀光");
            Debug.Log("[Test] 揮劍測試完成：通過 " + pass + "、失敗 " + fail);
        }

        static Monster NearestMonster(Vector3 from)
        {
            Monster best = null;
            float bestD = float.MaxValue;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                float d = Flat(m.transform.position - from);
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        static void QuestTest()
        {
            var p = PlayerController.Instance;
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 任務" + (ok ? "　通過：" : "　失敗：") + what);
            };
            p.NewCharacter();   // 存檔已停用，不會影響真正的存檔
            var q1 = QuestManager.Get("q_first_step");
            var q2 = QuestManager.Get("q_meadow_cleanup");
            var q3 = QuestManager.Get("q_lucky_clover");
            check(QuestManager.All.Count == 8 && q1 != null && q2 != null && q3 != null, "載入 8 個任務");
            var q6 = QuestManager.Get("q_east_field");
            check(q6 != null && q6.objectives[0].map == "east_field" && QuestManager.GetState(q6) == QuestState.Locked, "「東方的草原」要在東方草原到達，一開始還沒開放");
            if (q1 == null || q2 == null || q3 == null) { Debug.Log("[Test] 任務測試完成：通過 " + pass + "、失敗 " + fail); return; }

            check(QuestManager.GetState(q1) == QuestState.Available, "任務 1 可以接");
            check(QuestManager.GetState(q2) == QuestState.Locked, "任務 2 還沒開放");
            check(QuestManager.ForNpc("guide").Contains(q1), "星語嚮導有任務 1");
            QuestManager.Accept(q1);
            QuestManager.Notify("talk", "item_merchant");
            check(QuestManager.GetState(q1) == QuestState.Active, "只和一位商人說話時還不能回報");
            QuestManager.Notify("talk", "weapon_merchant");
            check(QuestManager.GetState(q1) == QuestState.ReadyToTurnIn, "和兩位商人說話後可以回報");
            int potions = p.inventory.Count("red_potion");
            QuestManager.TurnIn(q1);
            check(QuestManager.GetState(q1) == QuestState.Done, "任務 1 完成");
            check(p.inventory.Count("red_potion") == potions + 5, "獲得紅色藥水 x5");
            check(p.stats.baseLevel == 2, "獲得經驗後升到 Lv 2");
            check(QuestManager.GetState(q2) == QuestState.Available, "任務 2 開放");

            QuestManager.Accept(q2);
            for (int i = 0; i < 3; i++) QuestManager.Notify("kill", "puru");
            QuestManager.Notify("kill", "meadow_rabbit");
            check(QuestManager.Progress(q2, 0) == 3, "打倒 3 隻噗嚕，打其他怪不算");
            var json = JsonUtility.ToJson(new SaveData { quests = QuestManager.Export() });
            QuestManager.Reset();
            QuestManager.Import(JsonUtility.FromJson<SaveData>(json).quests);
            check(QuestManager.GetState(q1) == QuestState.Done && QuestManager.Progress(q2, 0) == 3, "存檔後讀回，進度不變");
            for (int i = 0; i < 5; i++) QuestManager.Notify("kill", "puru");
            check(QuestManager.Progress(q2, 0) == 5, "進度最多到 5");
            int coins = p.stats.coins;
            QuestManager.TurnIn(q2);
            check(p.stats.coins == coins + 150, "獲得 150 金幣");

            QuestManager.Accept(q3);
            check(QuestManager.GetState(q3) == QuestState.Active, "任務 3 進行中");
            p.inventory.Add("clover", 3);
            check(QuestManager.GetState(q3) == QuestState.ReadyToTurnIn, "背包有 3 片幸運草就可以回報");
            QuestManager.TurnIn(q3);
            check(p.inventory.Count("clover") == 0, "回報時扣掉幸運草");
            check(!QuestManager.TurnIn(q3), "已完成的任務不能重複回報");

            Debug.Log("[Test] 任務測試完成：通過 " + pass + "、失敗 " + fail);
        }

        IEnumerator MapTest()
        {
            int pass = 0, fail = 0;
            System.Action<bool, string> check = (ok, what) =>
            {
                if (ok) pass++; else fail++;
                Debug.Log("[Test] 換地圖" + (ok ? "　通過：" : "　失敗：") + what);
            };
            yield return null;   // 等傳送點開始運作
            var p = PlayerController.Instance;
            check(MapRegistry.Current.id == MapRegistry.Town && MapPortal.All.Count == 4, "從微風湖畔開始，有 4 個傳送點（東門、西門、北門、南門）");
            int lv = p.stats.baseLevel, coins = p.stats.coins, potions = p.inventory.Count("red_potion");

            // 「到達」任務：直接設成進行中（存檔已停用），站到城鎮的 (0, 0) 附近不應該完成
            var qf = QuestManager.Get("q_east_field");
            if (qf != null) QuestManager.Import(new[] { new QuestSave { id = qf.id, state = QuestState.Active, progress = new int[qf.objectives.Length] } });
            p.transform.position = WorldBuilder.ClampToMap(Vector3.zero);
            yield return new WaitForSecondsRealtime(0.6f);
            check(qf != null && QuestManager.Progress(qf, 0) == 0, "「到達」任務在城鎮的同一個座標不會完成");

            // 1. 走進東門外的傳送點 → 東方草原
            p.transform.position = MapRegistry.PortalPos(MapRegistry.Current, 0);
            yield return WaitMap("east_field");
            p = PlayerController.Instance;
            var field = MapRegistry.Current;
            check(field.id == "east_field" && p != null, "走進傳送點後來到東方草原");
            check(Flat(p.transform.position - MapRegistry.ArrivalPos(field, 0)) < 1f, "出現在草原傳送點旁邊");
            check(p.stats.baseLevel == lv && p.stats.coins == coins && p.inventory.Count("red_potion") == potions, "等級、金幣、道具都帶過來");
            check(NpcShop.All.Count == 0 && TownBuilder.Footprints.Count == 0 && !TownLayout.Enabled, "草原沒有城鎮和 NPC");
            check(!Obstacles.Blocked(MapRegistry.ArrivalPos(field, 0)), "到達的位置沒有被物件擋住");
            yield return new WaitForSecondsRealtime(1f);
            check(Monster.All.Count > 0, "草原有怪物（" + Monster.All.Count + " 隻）");
            check(!Obstacles.Blocked(MapRegistry.PortalPos(field, 0)), "草原傳送點沒有被物件擋住");
            p.transform.position = WorldBuilder.ClampToMap(Vector3.zero);
            yield return new WaitForSecondsRealtime(0.6f);
            check(qf != null && QuestManager.Progress(qf, 0) == 1, "走到東方草原中央，「到達」目標完成");

            // 2. 走進草原西邊的傳送點 → 回到微風湖畔
            p.transform.position = MapRegistry.PortalPos(field, 0);
            yield return WaitMap(MapRegistry.Town);
            p = PlayerController.Instance;
            var town = MapRegistry.Current;
            check(town.id == MapRegistry.Town && p != null, "走回傳送點後回到微風湖畔");
            check(Flat(p.transform.position - MapRegistry.ArrivalPos(town, 0)) < 1f, "出現在東門外傳送點旁邊");
            check(NpcShop.All.Count == 5 && TownLayout.Enabled, "城鎮和 5 位 NPC 都在");

            // 3. 在草原復活 → 回到城鎮的儲存點
            MapTravel.Go("east_field", 0);
            yield return WaitMap("east_field");
            PlayerController.Instance.Respawn();
            yield return WaitMap(MapRegistry.Town);
            p = PlayerController.Instance;
            check(MapRegistry.Current.id == MapRegistry.Town && Flat(p.transform.position - GameManager.SpawnPoint) < 1f, "在草原復活會回到城鎮的儲存點");

            // 4. 走進城鎮西門外的傳送點 → 燈塔港，再從南邊路口的傳送點走回來
            p.transform.position = MapRegistry.PortalPos(MapRegistry.Current, 1);
            yield return WaitMap(HarborScene.Id);
            p = PlayerController.Instance;
            var harbor = MapRegistry.Current;
            check(harbor.id == HarborScene.Id && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(harbor, 0)) < 1f, "走進西門外的傳送點後來到燈塔港，出現在傳送點旁邊");
            check(!Obstacles.Blocked(MapRegistry.ArrivalPos(harbor, 0)) && !Obstacles.Blocked(MapRegistry.PortalPos(harbor, 0)), "燈塔港的到達位置和傳送點沒有被物件擋住");
            check(Obstacles.Blocked(new Vector3(0f, 0f, 50f)) && !Obstacles.Blocked(new Vector3(9f, 0f, 50f)), "海上不能走、木棧橋上可以走");
            p.transform.position = MapRegistry.PortalPos(harbor, 0);
            yield return WaitMap(MapRegistry.Town);
            p = PlayerController.Instance;
            check(MapRegistry.Current.id == MapRegistry.Town && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(MapRegistry.Current, 1)) < 1f, "從燈塔港走回城鎮，出現在西門外傳送點旁邊");

            // 5. 走進城鎮北門外的傳送點 → 森林樹屋村，再從南邊路口的傳送點走回來
            p.transform.position = MapRegistry.PortalPos(MapRegistry.Current, 2);
            yield return WaitMap(ForestScene.Id);
            p = PlayerController.Instance;
            var forest = MapRegistry.Current;
            check(forest.id == ForestScene.Id && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(forest, 0)) < 1f, "走進北門外的傳送點後來到森林樹屋村，出現在傳送點旁邊");
            check(!Obstacles.Blocked(MapRegistry.ArrivalPos(forest, 0)) && !Obstacles.Blocked(MapRegistry.PortalPos(forest, 0)), "森林的到達位置和傳送點沒有被物件擋住");
            check(Obstacles.Blocked(new Vector3(-3f, 0f, 8f)) && !Obstacles.Blocked(new Vector3(-3f, 0f, 2f)), "營火不能走、營火旁邊的空地可以走");
            p.transform.position = MapRegistry.PortalPos(forest, 0);
            yield return WaitMap(MapRegistry.Town);
            p = PlayerController.Instance;
            check(MapRegistry.Current.id == MapRegistry.Town && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(MapRegistry.Current, 2)) < 1f, "從森林走回城鎮，出現在北門外傳送點旁邊");

            // 6. 走進城鎮南門外的傳送點 → 山上石屋村，再從南邊路口的傳送點走回來
            p.transform.position = MapRegistry.PortalPos(MapRegistry.Current, 3);
            yield return WaitMap(MountainScene.Id);
            p = PlayerController.Instance;
            var mountain = MapRegistry.Current;
            check(mountain.id == MountainScene.Id && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(mountain, 0)) < 1f, "走進南門外的傳送點後來到山上石屋村，出現在傳送點旁邊");
            check(!Obstacles.Blocked(MapRegistry.ArrivalPos(mountain, 0)) && !Obstacles.Blocked(MapRegistry.PortalPos(mountain, 0)), "山上石屋村的到達位置和傳送點沒有被物件擋住");
            check(Obstacles.Blocked(new Vector3(-8f, 0f, 30f)) && !Obstacles.Blocked(new Vector3(-8f, 0f, 10f)), "梯田上不能走、下層廣場可以走");
            p.transform.position = MapRegistry.PortalPos(mountain, 0);
            yield return WaitMap(MapRegistry.Town);
            p = PlayerController.Instance;
            check(MapRegistry.Current.id == MapRegistry.Town && p != null && Flat(p.transform.position - MapRegistry.ArrivalPos(MapRegistry.Current, 3)) < 1f, "從山上石屋村走回城鎮，出現在南門外傳送點旁邊");

            Debug.Log("[Test] 換地圖測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>等換地圖完成（最多 20 秒）</summary>
        static IEnumerator WaitMap(string id)
        {
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 20f &&
                   (MapTravel.Busy || MapRegistry.Current == null || MapRegistry.Current.id != id || PlayerController.Instance == null))
                yield return null;
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        static void WalkTest()
        {
            var rng = new System.Random(2024);
            System.Func<float, Vector3> rnd = h => WorldBuilder.ClampToMap(new Vector3((float)(rng.NextDouble() * 2 - 1) * h, 0f, (float)(rng.NextDouble() * 2 - 1) * h));
            const float step = 0.1f;
            Obstacles.Blocked(Vector3.zero);   // 先建好格子，計時才準
            var watch = new System.Diagnostics.Stopwatch();
            foreach (float half in new[] { 24f, WorldBuilder.MapHalf })   // 城鎮、整張地圖
            {
                double total = 0, worst = 0;
                int ok = 0, okOld = 0, overlap = 0, badStart = 0, logged = 0;
                const int trips = 300;
                for (int i = 0; i < trips; i++)
                {
                    Vector3 a = rnd(half), b = rnd(half), p = a;
                    if (Obstacles.Blocked(a, Obstacles.Margin - 0.01f) || Obstacles.Blocked(b, Obstacles.Margin - 0.01f)) badStart++;
                    var d = new Obstacles.Detour();
                    bool arrived = false;
                    for (int n = 0; n < 4000 && !arrived; n++)
                    {
                        if (n == 0) watch.Restart();
                        p = WorldBuilder.ClampToMap(Obstacles.Step(p, b, step, d));
                        if (n == 0) { double ms = watch.Elapsed.TotalMilliseconds; total += ms; worst = System.Math.Max(worst, ms); }
                        if (Obstacles.Blocked(p, Obstacles.Margin - 0.01f)) overlap++;
                        arrived = (p - b).sqrMagnitude < 0.04f;
                    }
                    if (arrived) ok++;
                    else if (logged++ < 8) Debug.Log("[Test] 走不到：" + a + " → " + b + "，停在 " + p);

                    // 對照：不會繞路的走法
                    p = a;
                    for (int n = 0; n < 4000; n++)
                    {
                        Vector3 to = b - p;
                        if (to.sqrMagnitude < 0.04f) { okOld++; break; }
                        p = WorldBuilder.ClampToMap(p + to.normalized * step);
                    }
                }
                Debug.Log("[Test] 範圍 ±" + half + "：會繞路 " + ok + "/" + trips + " 走到，走進物件 " + overlap + " 次，起終點在物件裡 " + badStart + " 個；不會繞路的走法 " + okOld + "/" + trips + "；算路平均 " + (total / trips).ToString("0.00") + " ms、最久 " + worst.ToString("0.0") + " ms");
            }
            Debug.Log("[Test] 走路測試完成");
        }
    }
}
