using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -stagetest）：從新的闖關角色開始，走完第 1 關：
    /// 城鎮的關卡之門 → 兩區小怪 → 補給 → 魔王 → 故意倒下重來 → 打贏 → 獎勵和進度 → 回城鎮。全程不寫存檔。
    /// </summary>
    public class StageTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-stagetest") < 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = true;   // 劇情由 TaskTest 檢查
            var go = new GameObject("[StageTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<StageTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 闖關" + (ok ? "　通過：" : "　失敗：") + what);
        }

        public static IEnumerator WaitMap(string id)
        {
            float t0 = Time.realtimeSinceStartup;
            yield return null;
            while (Time.realtimeSinceStartup - t0 < 30f && (MapTravel.Busy || MapRegistry.Current == null || MapRegistry.Current.id != id || P == null)) yield return null;
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return WaitMap(MapRegistry.Town);
            yield return null;
            NpcShop door = null;
            foreach (var n in NpcShop.All) if (n.kind == NpcKind.Stage) door = n;
            Check(SaveSystem.Adventure && P.stats.baseLevel == 1 && StageProgress.Unlocked == 1, "新的冒險：1 級、只開放第 1 關");
            Check(door != null && MapPortal.All.Count == 0, "城鎮有關卡之門，沒有通往其他地圖的傳送點");
            Check(SaveSystem.FilePath.EndsWith("stage_save.json"), "闖關用自己的存檔，不會動到原本的角色");
            int wave = (int)SkillId.CrescentWave;
            P.stats.skillPoints = 1;
            Check(!P.LevelUpSkill(wave) && P.LevelUpSkill((int)SkillId.HeavySlash), "還沒拿到的技能不能用點數學，已學會的可以升級");
            PlayerController.SetSlot(0, (int)SkillId.BunshinKen);   // 上一個角色留下來的格子（這個角色還沒學會）
            PlayerController.SetSlot(1, (int)SkillId.SkyRend);
            PlayerController.SetSlot(2, (int)SkillId.GoldenDragon);
            StageManager.Enter(2);
            Check(!MapTravel.Busy, "還沒開放的關卡進不去");

            P.ClickGround(new Vector3(door.transform.position.x, 0f, door.transform.position.z + 2f));
            yield return new WaitForSeconds(2.5f);
            Check(P.InteractHint != null && P.InteractHint.Contains("星之門"), "走得到關卡之門旁邊");

            StageManager.Enter(1);
            yield return WaitMap("stage1");
            yield return new WaitForSeconds(0.5f);
            Check(StageManager.Active && S.phase == StageManager.Phase.Area && S.MobsLeft == 5, "進入第 1 關，第 1 區第 1 波有 5 隻魔物");
            var cap = SaveSystem.Capture(P);
            Check(cap.map == MapRegistry.Town, "在關卡裡存檔，記的是城鎮");
            P.transform.position = new Vector3(20f, 0f, 40f);
            yield return null; yield return null;
            Check(P.transform.position.x <= -25.9f && P.transform.position.z <= 21.1f, "結界和路線邊界擋得住");
            P.transform.position = new Vector3(-48f, 0f, 0f);

            Time.timeScale = 1f;
            yield return Fight(() => S.phase == StageManager.Phase.Area && S.area == 0, 240f);
            Check(S.area == 1 && S.wave == 0 && S.MobsLeft == 5, "打倒第 1 區全部三波，第 2 區出現 5 隻（用了 " + StageManager.RunTime.ToString("0") + " 秒、等級 " + P.stats.baseLevel + "）");
            P.TakeDamage(99999);
            yield return null; yield return null;
            StageManager.Retry();
            yield return WaitMap("stage1");
            yield return null;
            Check(S.area == 1 && S.phase == StageManager.Phase.Area && P.transform.position.x > -25f && !P.IsDead, "在第 2 區倒下，從第 2 區重來");
            bool elite = false;
            for (int tries = 0; tries < 6 && S.phase != StageManager.Phase.Rest; tries++)
            {
                yield return Fight(() => { foreach (var q in S.mobs) if (q != null && q.data.elite) elite = true; return S.phase == StageManager.Phase.Area; }, 400f);
                yield return null; yield return null;
                if (S.phase != StageManager.Phase.Fail) continue;
                Debug.Log("[Test] 闖關　在第 " + (S.area + 1) + " 區第 " + (S.wave + 1) + " 波倒下，重來");
                StageManager.Retry();
                yield return WaitMap("stage1");
                yield return null;
            }
            Check(elite, "第 3 區最後一波有小頭目");
            Check(S.phase == StageManager.Phase.Rest, "打倒全部三區，到補給點（" + StageManager.RunTime.ToString("0") + " 秒、等級 " + P.stats.baseLevel + "、倒下 " + StageManager.RunDeaths + " 次）");

            P.stats.hp = 10;
            P.inventory.Remove("red_potion", P.inventory.Count("red_potion"));
            P.ClickGround(new Vector3(S.info.restX, 0f, 0f));
            yield return WaitFor(() => S.supplied, 15f);
            Check(S.supplied && P.stats.hp == P.stats.MaxHP && P.inventory.Count("red_potion") == 5, "補給點補滿 HP、藥水補到 5 瓶");
            yield return new WaitForSeconds(1.2f);
            P.ClickGround(new Vector3(S.info.bossGateX + 6f, 0f, 0f));
            yield return WaitFor(() => S.phase == StageManager.Phase.Intro, 15f);
            Check(S.phase == StageManager.Phase.Intro && StageManager.Frozen, "走進魔王場，播放登場");
            yield return WaitFor(() => S.phase == StageManager.Phase.Boss, 8f);
            Check(S.phase == StageManager.Phase.Boss && S.boss != null && Monster.All.Contains(S.boss), "魔王登場完開始戰鬥");

            int lv = P.stats.baseLevel;
            P.TakeDamage(99999);
            yield return null; yield return null;
            Check(P.IsDead && S.phase == StageManager.Phase.Fail && StageManager.RunDeaths >= 1, "倒下會顯示失敗畫面");
            int deaths = StageManager.RunDeaths;
            StageManager.Retry();
            yield return WaitMap("stage1");
            yield return new WaitForSeconds(0.3f);
            Check(S.phase == StageManager.Phase.Rest && S.MobsLeft == 0 && !P.IsDead && P.stats.hp == P.stats.MaxHP && P.stats.baseLevel == lv, "重來從補給點開始，滿血、等級不變、小怪不用重打");

            yield return WaitFor(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            int bossTries = 0, hits0 = StageManager.RunHits;
            float t0 = StageManager.RunTime;
            while (bossTries < 5)
            {
                bossTries++;
                P.ClickGround(new Vector3(S.info.bossGateX + 6f, 0f, 0f));
                yield return WaitFor(() => S.phase == StageManager.Phase.Boss, 20f);
                hits0 = StageManager.RunHits; t0 = StageManager.RunTime;
                yield return Fight(() => S != null && S.phase == StageManager.Phase.Boss, 260f);
                yield return null; yield return null;
                if (S.phase != StageManager.Phase.Fail) break;
                Debug.Log("[Test] 闖關　第 " + bossTries + " 次挑戰魔王失敗（" + (StageManager.RunTime - t0).ToString("0") + " 秒、魔王剩 " + S.boss.hp + "）");
                StageManager.Retry();
                yield return WaitMap("stage1");
                yield return WaitFor(() => S.supplied, 5f);
                yield return new WaitForSeconds(1f);
            }
            yield return WaitFor(() => S.showResult, 6f);
            Check(S.phase == StageManager.Phase.Clear && S.showResult, "打贏魔王（第 " + bossTries + " 次、" + (StageManager.RunTime - t0).ToString("0") + " 秒、受傷 " + (StageManager.RunHits - hits0) + " 次、等級 " + P.stats.baseLevel + "）");
            Check(PlayerController.SlotSkill(0) == wave && S.rewardHint.EndsWith("按 Q"), "劍氣波自動放進空的 Q（" + S.rewardHint + "）");
            Check(S.firstClear && P.skillLevels[wave] == 1 && StageProgress.Unlocked == 2 && S.rank == 1, "拿到劍氣波、開放第 2 關、倒下過所以評價是 B");
            int hp = P.stats.hp;
            P.TakeDamage(50);
            Check(P.stats.hp == hp && StageManager.Frozen, "過關後不會再受傷");

            string json = JsonUtility.ToJson(SaveSystem.Capture(P));
            StageProgress.Reset();
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);
            Check(StageProgress.Unlocked == 2 && StageProgress.Rank[0] == 1 && StageProgress.BestTime[0] > 0f, "進度寫進存檔再讀回來，內容一樣");
            StageProgress.Import(JsonUtility.FromJson<SaveData>("{}").stage);
            Check(StageProgress.Unlocked == 1, "沒有闖關欄位的舊存檔也讀得進來");
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);

            StageManager.Leave();
            yield return WaitMap(MapRegistry.Town);
            yield return null;
            Check(!StageManager.Active && !StageManager.Frozen && P.skillLevels[wave] == 1 && StageProgress.Unlocked == 2, "回到城鎮，技能和進度都在");
            TitleScreen.Return();
            yield return WaitMap(MapRegistry.Town);
            yield return null;
            Check(TitleScreen.Active && StageManager.Frozen, "可以從選單回到標題畫面");
            Debug.Log("[Test] 闖關測試完成：通過 " + pass + "、失敗 " + fail);
        }

        public static IEnumerator WaitFor(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null;
        }

        /// <summary>自動打：紅圈快滿就翻滾離開，其他時間點最近的敵人；HP 低於四成喝藥水</summary>
        public static IEnumerator Fight(System.Func<bool> going, float max)
        {
            float think = 0f;
            for (float t = 0f; t < max && P != null && !P.IsDead && going(); t += Time.deltaTime)
            {
                yield return null;
                if (P == null || P.IsDead || !going()) yield break;
                while (P.stats.str < 99 && P.stats.statPoints >= CharacterStats.StatCost(P.stats.str)) { P.stats.statPoints -= CharacterStats.StatCost(P.stats.str); P.stats.str++; }   // 跟一般玩家一樣把點數加在力量
                if (P.stats.hp < P.stats.MaxHP * 0.4f && P.inventory.Count("red_potion") > 0) P.UseItem("red_potion");
                foreach (var w in FindObjectsByType<AttackWarn>(FindObjectsInactive.Exclude))
                {
                    Vector3 d = P.transform.position - w.transform.position; d.y = 0f;
                    if (w.Left > 0.35f || w.Left < 0.05f || d.magnitude > w.Radius + 0.3f) continue;
                    P.Dodge(d.sqrMagnitude > 0.05f ? d : Vector3.forward);
                    think = 0.4f;
                }
                foreach (var w in FindObjectsByType<LineWarn>(FindObjectsInactive.Exclude))
                {
                    if (w.Left > 0.3f || w.Left < 0f || !w.Contains(P.transform.position, 0.6f)) continue;
                    Vector3 side = Vector3.Cross(Vector3.up, w.Dir);
                    P.Dodge(Vector3.Dot(P.transform.position - w.transform.position, side) >= 0f ? side : -side);
                    think = 0.5f;
                }
                think -= Time.deltaTime;
                if (think > 0f || P.Dodging) continue;
                if (BossBlightWing.NeedSafe(P.transform.position, out Vector3 zone)) { P.ClickGround(zone); think = 0.25f; continue; }   // 毒霧：先跑進綠圈
                if (BossFrostGiant.NeedSafe(P.transform.position, out zone) || BossFallenAngel.NeedFeather(P.transform.position, out zone)) { P.ClickGround(zone); think = 0.2f; continue; }   // 躲到冰柱後面、撿光之羽毛
                think = 0.5f;
                Monster best = null;
                foreach (var m in Monster.All)
                    if (!m.IsDead && (best == null || Flat(m.transform.position - P.transform.position) < Flat(best.transform.position - P.transform.position))) best = m;
                if (best != null && Flat(best.transform.position - P.transform.position) < 6f && (P.UseSlot(PlayerController.SlotQ, Vector3.zero) || (P.skillLevels[(int)SkillId.SkyRend] > 0 && P.UseSlot(PlayerController.SlotE, Vector3.zero)))) continue;   // 技能好了就用
                if (best != null) P.ClickMonster(best);
            }
        }
    }
}
