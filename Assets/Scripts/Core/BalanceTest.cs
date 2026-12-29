using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>測試用（啟動參數 -balancetest）：第 13 批的難度數值、藥水、暈眩條、超究武神斬換目標。全程不寫存檔。</summary>
    public class BalanceTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-balancetest") < 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = true;
            var go = new GameObject("[BalanceTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<BalanceTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 難度" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Till(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            Numbers();
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            Potions();

            var rank = new int[StageDatabase.Count]; var top = new int[StageDatabase.Count];
            for (int i = 0; i < rank.Length; i++) { rank[i] = 1; top[i] = 3; }
            StageProgress.Import(new StageSave { unlocked = StageDatabase.Count, rank = rank, top = top });
            float normal = 0f;
            for (int d = 0; d < 3; d++)
            {
                StageManager.Enter(1, d, true);
                yield return StageTest.WaitMap("stage1");
                yield return null;
                yield return ToBoss();
                var b = S.boss.boss;
                b.AddStun(0.5f);
                if (d == 0) normal = b.StunBar;
                Check(Mathf.Abs(b.StunBar * StageTask.StunNeed(d) - normal) < 0.01f && normal > 0.45f, StageTask.Names[d] + "：一樣的打法，暈眩條累積 " + (b.StunBar * 100f).ToString("0") + "%");
                if (d == 0) yield return Push();
                if (d == StageTask.Extreme) yield return Omni();
                StageManager.Leave();
                yield return StageTest.WaitMap(MapRegistry.Town);
                yield return null;
            }
            Debug.Log("[Test] 難度數值測試完成：通過 " + pass + "、失敗 " + fail);
        }

        IEnumerator ToBoss()
        {
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return Till(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => S.phase == StageManager.Phase.Boss, 12f);
        }

        void Numbers()
        {
            bool boss = true, mob = true, clone = true;
            string hp = "";
            for (int no = 1; no <= StageDatabase.Count; no++)
            {
                var s = StageDatabase.Get(no);
                var b = MonsterDatabase.Get(s.bossId);
                var h = StageTask.Scale(b, s, 1); var x = StageTask.Scale(b, s, 2);
                boss &= StageTask.Scale(b, s, 0) == b && b.hp < h.hp && h.hp < x.hp && b.atk < h.atk && h.atk < x.atk;
                hp += no + "：" + b.hp + "／" + h.hp + "／" + x.hp + "　";
                foreach (var a in s.areas) foreach (var w in a.waves) foreach (var id in w)
                {
                    var m = MonsterDatabase.Get(id);
                    var mh = StageTask.Scale(m, s, 1); var mx = StageTask.Scale(m, s, 2);
                    mob &= !m.isBoss && m.hp < mh.hp && mh.hp < mx.hp && m.atk < mh.atk && mh.atk < mx.atk && mx.hp < x.hp / 3;
                }
            }
            for (int d = 0; d < 3; d++)
            {
                var s = StageDatabase.Get(4);
                clone &= StageTask.Scale(MonsterDatabase.Get("shade_clone"), s, d).hp == StageTask.Scale(MonsterDatabase.Get("night_shade"), s, d).hp;
            }
            Check(boss, "十個魔王都是普通 < 困難 < 極限（血量 " + hp + "）");
            Check(mob, "小怪也是越難越強，而且比魔王弱很多");
            Check(clone, "夜影的分身血量跟本人一樣");
            var one = StageDatabase.Get(1);
            Check(StageTask.Par(one, true, 0) == 180f && StageTask.Par(one, true, 1) == 210f && StageTask.Par(one, true, 2) == 240f && StageTask.Par(one, false, 2) == one.parTime, "討伐的時間目標 3 分、3 分半、4 分；主線不變");
        }

        void Potions()
        {
            var s = P.stats;
            foreach (var id in new[] { "red_potion", "orange_potion", "yellow_potion" }) P.inventory.Remove(id, P.inventory.Count(id));
            Check(P.PotionCount == 0 && P.NextPotion() == null, "沒有藥水");
            s.hp = 1;
            P.DrinkPotion();
            Check(s.hp == 1, "沒有藥水時按 H 不會怎樣");
            int low = P.HealOf(ItemDatabase.Get("red_potion"));
            s.baseLevel = 40; s.vit = 30;
            int max = s.MaxHP, red = P.HealOf(ItemDatabase.Get("red_potion")), org = P.HealOf(ItemDatabase.Get("orange_potion")), yel = P.HealOf(ItemDatabase.Get("yellow_potion"));
            Check(low == 45 && red == Mathf.RoundToInt(max * 0.2f) && org > red && yel > org, "1 級喝紅水回 " + low + "；40 級（HP " + max + "）紅 " + red + "、橙 " + org + "、黃 " + yel);
            P.inventory.Add("red_potion", 1); P.inventory.Add("orange_potion", 1); P.inventory.Add("yellow_potion", 1);
            s.hp = max - red / 2;
            string a = P.NextPotion();
            s.hp = max - (red + org) / 2;
            string b = P.NextPotion();
            s.hp = 1;
            string c = P.NextPotion();
            Check(a == "red_potion" && b == "orange_potion" && c == "yellow_potion", "受小傷喝紅水、中傷喝橙水、重傷喝黃水");
            P.DrinkPotion();
            bool first = s.hp == 1 + yel && P.PotionCount == 2;
            P.DrinkPotion(); P.DrinkPotion();
            Check(first && P.PotionCount == 0 && s.hp == Mathf.Min(max, 1 + red + org + yel), "按三次喝完三瓶，HP " + s.hp);
            s.baseLevel = 1; s.vit = 1;
            s.hp = s.MaxHP;
        }

        /// <summary>魔王被推到門外：要馬上回到玩家走得到的地方</summary>
        IEnumerator Push()
        {
            float min = 99f;
            for (int i = 0; i < 60; i++)
            {
                S.boss.transform.position = new Vector3(S.info.bossGateX - 4f, 0f, 0f);   // 比擊退更狠：直接放到門外
                P.stats.hp = P.stats.MaxHP;
                yield return null;
                yield return null;
                min = Mathf.Min(min, S.boss.transform.position.x);
            }
            Check(min >= S.info.bossGateX + 3f && min < S.info.bossGateX + 8f, "魔王被推到門外會馬上回到魔王場（最左 " + min.ToString("0.0") + "，門在 " + S.info.bossGateX + "）");
        }

        /// <summary>超究武神斬砍到一半目標被刪掉（像夜影的分身）：要換下一個，整招做完</summary>
        IEnumerator Omni()
        {
            int om = (int)SkillId.Omnislash;
            int old = PlayerController.SlotSkill(PlayerController.SlotR);
            P.skillLevels[om] = 1;
            PlayerController.SetSlot(PlayerController.SlotR, om);
            var boss = S.boss;
            boss.transform.position = P.transform.position + new Vector3(5f, 0f, 0f);
            var bait = S.Spawn("puru_king", P.transform.position + new Vector3(1.5f, 0f, 0f));   // 比較近的先被鎖定
            yield return null;
            PlayerController.UltCharge = 1f;
            int hp = boss.hp, baitHp = bait.hp;
            bool used = P.UseSlot(PlayerController.SlotR, Vector3.zero);
            yield return Till(() => bait.hp < baitHp, 3f);
            bool hit = bait.hp < baitHp;
            Destroy(bait.gameObject);
            float t = 0f;
            while (P.InSuper && t < 8f) { t += Time.deltaTime; yield return null; }
            float dealt = (float)(hp - boss.hp) / Mathf.Max(1, P.stats.Atk);
            Check(used && hit && !P.InSuper && P.transform.position.y < 0.05f && dealt > SkillDatabase.SwordMultiplier(om, 1) * 10f, "超究武神斬砍到一半目標消失：換砍下一個，整招做完（" + dealt.ToString("0.0") + " 倍攻擊）");
            PlayerController.SetSlot(PlayerController.SlotR, old);
        }
    }
}
