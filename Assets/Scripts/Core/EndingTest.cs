using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -endtest）：第 12 批的結局。打贏諾克斯 → 他的記憶 → 道別 → 結算 → 回城鎮播尾聲 → 結束畫面 → 恢復正常。全程不寫存檔。
    /// </summary>
    public class EndingTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-endtest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[EndingTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<EndingTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 結局" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Till(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        static bool There(string who) { return GameObject.Find("Ending_" + who) != null; }

        /// <summary>一路打到諾克斯倒下（劇情都跳過）</summary>
        IEnumerator Beat()
        {
            yield return StageTest.WaitMap("stage10");
            for (float t = 0f; t < 90f && S != null && S.phase != StageManager.Phase.Rest; t += Time.deltaTime)
            {
                if (StageStory.Active) StageStory.Skip();
                foreach (var m in Monster.All.ToArray()) if (!m.IsDead) m.TakeDamage(99999, false);
                yield return null;
            }
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return Till(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => { if (StageStory.Active) StageStory.Skip(); return S.phase == StageManager.Phase.Boss; }, 15f);
            S.boss.TakeDamage(999999, false);
            yield return Till(() => S.boss != null && S.boss.Dragon != null && S.phase == StageManager.Phase.Boss, 25f);   // 變身成魔龍（第 21 批）
            S.boss.TakeDamage(999999, false);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            for (int i = 1; i <= 9; i++) StageProgress.Clear(i, 1, 300f);
            int[] slot = { PlayerController.SlotSkill(0), PlayerController.SlotSkill(1), PlayerController.SlotSkill(2) };   // 贏到的技能會自動放進技能欄，測完放回去
            Check(!StageEnding.WantsEpilogue && !StageEnding.Ended && TownTalk.Mood == 4, "打贏九關：還沒有結局");
            float far = CameraController.Instance.distance;

            StageManager.Enter(10);
            yield return Beat();
            yield return Till(() => StageStory.Active, 6f);
            Check(StageStory.Active && StageStory.Speaker == "諾克斯", "打贏後諾克斯清醒，先說話、再看他的記憶");
            bool mem = false, early = false;
            for (int g = 0; g < 80 && StageStory.Active; g++) { mem |= StageStory.Speaker == "記憶"; early |= There("莉娜") || There("哥哥"); StageStory.Next(); yield return null; }
            yield return null;
            yield return Till(() => StageStory.Active, 8f);
            Check(mem && !early && StageEnding.Busy && StageManager.Frozen && StarCore.Now != null && StarCore.Now.Mend >= 1f && !S.showResult, "星核拼回去，天亮起來，開始道別");
            int n = 0;
            bool lina = false, bro = false, right = true;
            for (int g = 0; g < 120 && StageStory.Active; g++)
            {
                if (StageStory.LineDone) n++;
                yield return null;
                if (There("莉娜") && !lina) { lina = true; right &= StageStory.Speaker == "莉娜"; }
                if (There("哥哥") && !bro) { bro = true; right &= lina && StageStory.Speaker == "旁白"; }
                StageStory.Next();
                yield return null;
            }
            Check(lina && bro && right, "莉娜先出現，哥哥再出現");
            yield return null;
            yield return null;
            Check(!There("莉娜") && !There("哥哥") && There("諾克斯"), "說完再見，兩個人回到天上，諾克斯留下來");
            Check(n == StageStory.Get(10).ending.Length, "道別 " + n + " 句都看得到");
            yield return Till(() => S.showResult, 6f);
            Check(S.showResult && !StageEnding.Busy && CameraController.Instance.target == P.transform && Mathf.Abs(CameraController.Instance.distance - far) < 0.01f, "道別後顯示結算，鏡頭恢復");
            Check(StageEnding.WantsEpilogue && StageProgress.Top[9] == 1 && P.skillLevels[(int)SkillId.Omnislash] == 1, "尾聲等著播，獎勵也拿到了");

            // ── 存檔再讀回來，還是會播尾聲 ──
            string json = JsonUtility.ToJson(SaveSystem.Capture(P));
            StageProgress.Reset();
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);
            Check(StageEnding.WantsEpilogue, "這時離開遊戲，下次進來還是會播尾聲");

            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return Till(() => StageStory.Active, 6f);
            Check(StageStory.Active && StageEnding.Busy && There("諾克斯") && There("雷歐") && !There("星語嚮導") && !MemoryStone.Now.Crystal, "回到城鎮就播尾聲，諾克斯和雷歐也在");
            n = 0;
            bool guide = false, stone = false;
            for (int g = 0; g < 80 && StageStory.Active; g++)
            {
                if (StageStory.LineDone) n++;
                StageStory.Next();
                yield return null;
                yield return null;
                guide |= There("星語嚮導");
                stone |= StageStory.Active && MemoryStone.Now.Crystal;
            }
            int say = 0;
            foreach (var l in StageStory.Get(10).epilogue) if (l[1] != '>' || l[0] == (StageProgress.Choice == 1 ? 'A' : StageProgress.Choice == 2 ? 'B' : ' ')) say++;   // 只有選了那一邊才播的不算（第 24 批）
            Check(n == say && guide && stone, "尾聲 " + n + " 句：嚮導送信來、水晶放上記憶之碑");
            yield return Till(() => StageEnding.Credits >= 0f, 4f);
            Check(StageEnding.Credits >= 0f && StageManager.Frozen, "播結束畫面");
            yield return Till(() => !StageEnding.Busy, StageEnding.PageTime * StageEnding.Pages + 3f);
            yield return null;
            Check(!StageEnding.Busy && !StageManager.Frozen && StageEnding.Ended && !There("雷歐") && CameraController.Instance.target == P.transform, "播完以後可以繼續玩");

            MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);
            yield return null;
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(1.5f);
            Check(!StageStory.Active && !StageEnding.Busy && MemoryStone.Now != null && MemoryStone.Now.Crystal && TownTalk.Mood == 5, "再回城鎮不會重播，水晶還在，居民說的話變了");

            StageManager.Enter(10, StageTask.Hard);
            yield return Beat();
            yield return Till(() => S.showResult, 8f);
            Check(S.showResult && !StageStory.Active && StageProgress.Top[9] == 2, "困難難度打贏，不會再播道別");
            for (int k = 0; k < 3; k++) PlayerController.SetSlot(k, slot[k]);
            Debug.Log("[Test] 結局測試完成：通過 " + pass + "、失敗 " + fail);
        }
    }
}
