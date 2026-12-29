using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -tasktest）：第 1 關的主線劇情、寶箱、素材、討伐任務和三種難度。
    /// 怪物直接打倒，只檢查流程和獎勵。全程不寫存檔。
    /// </summary>
    public class TaskTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tasktest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[TaskTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<TaskTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }
        static int Have(string id) { return P.inventory.Count(id); }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 任務" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Till(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        /// <summary>把劇情一句一句看完，回傳看了幾句</summary>
        IEnumerator Read(System.Action<int> done)
        {
            int n = 0;
            for (int guard = 0; guard < 100 && StageStory.Active; guard++)
            {
                if (StageStory.LineDone) n++;
                if (StageStory.Options != null) StageStory.Pick(1); else StageStory.Next();   // 第 24 批：有選擇
                yield return null;
            }
            done(n);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;

            StageManager.Enter(1, StageTask.Normal, true);
            bool a = MapTravel.Busy;
            StageManager.Enter(1, StageTask.Hard);
            Check(!a && !MapTravel.Busy, "還沒打贏主線，討伐和困難都進不去");

            // ── 主線：劇情、寶箱 ──
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return Till(() => StageStory.Active, 3f);
            Check(StageStory.Active && StageManager.Frozen && S.MobsLeft == 0, "第一次進關先播劇情，玩家不能動、怪物還沒出現");
            int n = 0;
            yield return Read(k => n = k);
            yield return null; yield return null;
            Check(n == StageStory.Get(1).open.Length && S.phase == StageManager.Phase.Area && ChapterMap.On && !StageManager.Frozen, "看完 " + n + " 句後可以自由走動（第 1 章的新地圖）");
            int opened = 0;
            for (int i = 0; i < 3; i++)
            {
                P.transform.position = ChapterOne.ChestAt[i] + new Vector3(i == 1 ? 3f : 2.4f, 0f, i == 2 ? 2.4f : -2.4f);
                yield return null;
                P.ClickGround(ChapterOne.ChestAt[i]);
                yield return Till(() => { if (StageStory.Active) StageStory.Skip(); return Chests() == i + 1; }, 8f);
                if (Chests() == i + 1) opened++;
            }
            Check(opened == 3, "三個地方各有一個寶箱，走過去就打開");
            yield return ToBoss(true);
            Check(StageStory.Active && S.boss != null, "魔王登場時有對話");
            StageStory.Skip();
            yield return Till(() => S.phase == StageManager.Phase.Boss, 5f);
            Check(S.phase == StageManager.Phase.Boss, "可以跳過劇情，直接開打");

            yield return Till(() => { foreach (var m in Monster.All) if (m.data.id == "puru_mini") { m.TakeDamage(9999, false); break; } return S.Weak >= 3; }, 60f);
            Check(S.Weak >= 3, "打倒吐出來的小噗嚕會算進額外目標");
            int stone = Have(StageTask.Stone), mat = Have("mat_puru");
            StageManager.RunHits = 0;
            S.boss.TakeDamage(99999, false);
            yield return Till(() => StageStory.Active, 5f);
            Check(StageStory.Active && !S.showResult, "打贏後魔王清醒，播放對話");
            yield return Read(k => n = k);
            yield return Till(() => S.showResult, 3f);
            int heard = 0;
            foreach (var l in StageStory.Lines(1, StageStory.After)) if (!l.StartsWith("B>")) heard++;
            Check(n == heard && StageProgress.Choice == 1 && S.showResult && StageStory.MemoryCount == 1, "看完 " + n + " 句（最後是找回的記憶）後顯示結算");
            int gs = Have(StageTask.Stone) - stone, gm = Have("mat_puru") - mat;
            Check(S.goals[0] && S.goals[1] && S.goals[2], "三個額外目標都達成");
            Check(gs == 4 + 3 + 6 && gm >= 2 && gm <= 3, "素材：基本 4 個＋目標 3 個＋寶箱 6 個強化石，魔王素材 " + gm + " 個（" + StageTask.Describe(S.loot) + "）");
            Check(S.firstClear && StageProgress.Top[0] == 1 && StageProgress.Unlocked == 2 && StageProgress.Open(1, StageTask.Hard) && !StageProgress.Open(1, StageTask.Extreme), "開放第 2 關、討伐和困難，極限還沒開放");

            string json = JsonUtility.ToJson(SaveSystem.Capture(P));
            StageProgress.Reset();
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);
            Check(StageProgress.Top[0] == 1 && StageProgress.Seen[0] == 7 && JsonUtility.FromJson<SaveData>(json).inventory.Count("mat_puru") == Have("mat_puru"), "難度、劇情和素材都寫進存檔");
            StageProgress.Import(new StageSave { unlocked = 7, rank = new[] { 2, 0, 0 } });
            Check(StageProgress.Unlocked == 7 && StageProgress.Top[0] == 1 && StageProgress.Open(1, StageTask.Hard) && !StageProgress.Open(2, StageTask.Hard), "以前的存檔：打過的關卡直接開放困難和討伐");
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);

            // ── 再打一次：不播劇情 ──
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.5f);
            Check(!StageStory.Active && ChapterMap.On && StageProgress.Chapter == 0, "第二次去不再播開場，從頭開始走");

            // ── 討伐（困難） ──
            StageManager.Enter(1, StageTask.Hard, true);
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.3f);
            Check(S.phase == StageManager.Phase.Rest && S.MobsLeft == 0 && FindAnyObjectByType<StageChest>() == null, "討伐從補給點開始，沒有小怪和寶箱");
            yield return ToBoss(false);
            var king = MonsterDatabase.Get("puru_king");
            Check(S.phase == StageManager.Phase.Boss && S.boss.MaxHP > king.hp * 5 && S.boss.data.atk > king.atk * 2 && king.hp == 3000, "困難的噗嚕王 HP " + S.boss.MaxHP + "、攻擊 " + S.boss.data.atk + "，普通的數值沒有變");
            yield return Till(() => S.boss.GetComponent<BossPuruKing>().Enraged, 2f);
            Check(S.boss.GetComponent<BossPuruKing>().Enraged, "困難的魔王一開始就用生氣後的招式");
            P.TakeDamage(999999);
            yield return null; yield return null;
            StageManager.Retry();
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.3f);
            Check(StageManager.Hunt && StageManager.Diff == StageTask.Hard && S.phase == StageManager.Phase.Rest, "討伐倒下重來，還是同一個任務");
            yield return ToBoss(false);
            int sh = Have(StageTask.Shard);
            stone = Have(StageTask.Stone);
            S.boss.TakeDamage(9999999, false);
            yield return Till(() => S.showResult, 6f);
            int got = 0;
            foreach (var g in S.goals) if (g) got++;
            Check(Have(StageTask.Stone) - stone == 4 + got && Have(StageTask.Shard) - sh == 1 && !S.firstClear, "困難討伐拿到 " + StageTask.Describe(S.loot));
            Check(StageProgress.Open(1, StageTask.Extreme) && StageProgress.Unlocked == 2 && StageProgress.RankOf(1, StageTask.Hard) == 0, "打贏困難就開放極限；討伐不記主線的評價");

            // ── 素材不會被賣掉 ──
            Check(ItemDatabase.Get(StageTask.Stone).type == ItemType.Material && ItemDatabase.Get("mat_leo").type == ItemType.Material && ItemDatabase.Get(StageTask.Shard).sellPrice == 0, "強化素材不會被「一鍵賣掉收集品」賣掉");
            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            Check(!StageManager.Active, "回到城鎮");
            Debug.Log("[Test] 任務副本測試完成：通過 " + pass + "、失敗 " + fail);
        }

        static void Kill() { foreach (var m in S.mobs.ToArray()) if (m != null && !m.IsDead) m.TakeDamage(999999, false); }
        static int Chests() { int n = 0; for (int i = 0; i < 3; i++) if ((StageManager.RunChests & (1 << i)) != 0) n++; return n; }

        IEnumerator ToBoss(bool story)
        {
            if (ChapterMap.On) { ChapterMap.BridgeUp = ChapterMap.ArenaOpen = true; StageProgress.Chapter = 0x1FFFF; S.Supply(); }   // 第 1 章：直接到營火之後
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return Till(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => story ? StageStory.Active : S.phase == StageManager.Phase.Boss, 10f);
        }
    }
}
