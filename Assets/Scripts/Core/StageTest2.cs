using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -stage2test～-stage10test）：用差不多等級的角色，從關卡地圖進去打完第 2～10 關，
    /// 並檢查魔王的機制（撞石頭暈眩、蛋保護、吐絲變慢、分身、喘氣、毒霧、打斷詠唱、暴風雪、羽毛護盾、打回流星）。全程不寫存檔。
    /// </summary>
    public class StageTest2 : MonoBehaviour
    {
        int pass, fail, no;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int n = 0;
            for (int i = 2; i <= 10; i++) if (System.Array.IndexOf(a, "-stage" + i + "test") >= 0) n = i;
            if (n == 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = true;   // 劇情由 TaskTest 檢查
            var go = new GameObject("[StageTest2]");
            DontDestroyOnLoad(go);
            go.AddComponent<StageTest2>().no = n;
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 第 " + no + " 關" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            // 前面的關卡打完時大約的等級、技能和武器
            int lv = new[] { 8, 11, 14, 17, 20, 23, 26, 28, 30 }[no - 2];
            while (P.stats.baseLevel < lv) P.stats.AddExp(P.stats.ExpToNext - P.stats.baseExp);
            P.skillLevels[(int)SkillId.CrescentWave] = new[] { 4, 7, 9, 10, 10, 10, 10, 10, 10 }[no - 2];
            if (no >= 5) { P.skillLevels[(int)SkillId.SkyRend] = new[] { 3, 5, 8, 10, 10, 10 }[no - 5]; P.inventory.Add("jacket", 1); P.Equip("jacket"); }
            P.stats.skillPoints = 0;
            int[] slot = { PlayerController.SlotSkill(0), PlayerController.SlotSkill(1), PlayerController.SlotSkill(2) };   // 測完放回去，才不會影響後面的測試
            PlayerController.SetSlot(0, (int)SkillId.CrescentWave);
            PlayerController.SetSlot(1, (int)SkillId.SkyRend);
            PlayerController.SetSlot(2, (int)SkillId.GoldenDragon);
            if (no >= 3) { string w = no >= 6 ? "sword" : "cutter"; P.inventory.Add(w, 1); P.Equip(w); }
            if (no >= 8)
                foreach (var c in new[] { EquipClass.Sword, EquipClass.Plate, EquipClass.LongBoots, EquipClass.Helm })
                {
                    ItemData best = null;
                    foreach (var d in EquipDatabase.All) if (d.cls == c && d.tier <= 7 && d.reqLevel <= lv && (best == null || d.tier > best.tier)) best = d;
                    if (best != null) { P.inventory.Add(best.id, 1); P.Equip(best.id); }
                }
            for (int i = 1; i < no; i++) StageProgress.Clear(i, 1, 300f);

            string map = "stage" + no;
            StageManager.Enter(no);
            yield return StageTest.WaitMap(map);
            yield return new WaitForSeconds(0.5f);
            Check(StageManager.Active && S.info.no == no && S.MobsLeft == S.info.areas[0].waves[0].Length, "打完前一關就進得來，第 1 區有 " + S.MobsLeft + " 隻魔物");

            bool elite = false;
            for (int tries = 0; tries < 8 && S.phase != StageManager.Phase.Rest; tries++)
            {
                yield return StageTest.Fight(() => { foreach (var q in S.mobs) if (q != null && q.data.elite) elite = true; return S.phase == StageManager.Phase.Area; }, 400f);
                yield return null; yield return null;
                if (S.phase != StageManager.Phase.Fail) continue;
                Debug.Log("[Test] 第 " + no + " 關　在第 " + (S.area + 1) + " 區第 " + (S.wave + 1) + " 波倒下，重來");
                StageManager.Retry();
                yield return StageTest.WaitMap(map);
                yield return null;
            }
            Check(elite && S.phase == StageManager.Phase.Rest, "打倒三區和小頭目，到補給點（" + StageManager.RunTime.ToString("0") + " 秒、等級 " + P.stats.baseLevel + "、倒下 " + StageManager.RunDeaths + " 次）");

            yield return ToBoss();
            Check(S.phase == StageManager.Phase.Boss && S.boss != null && S.boss.data.id == S.info.bossId, "魔王「" + S.info.boss + "」登場");
            yield return no == 2 ? BoarRules() : no == 3 ? QueenRules() : no == 4 ? ShadeRules() : no == 5 ? FangRules() : no == 6 ? WingRules() : no == 7 ? LeoRules() : no == 8 ? GiantRules() : no == 9 ? AngelRules() : NoxRules();

            float t0 = 0f;
            int tries2 = 0, hits0 = 0;
            while (tries2 < 5)
            {
                tries2++;
                if (!StageManager.Active || S.phase != StageManager.Phase.Boss || tries2 == 1)
                {
                    if (S.phase == StageManager.Phase.Boss) P.TakeDamage(99999);   // 機制檢查完，從補給點重新開始算
                    yield return null; yield return null;
                    StageManager.Retry();
                    yield return StageTest.WaitMap(map);
                    yield return ToBoss();
                }
                t0 = StageManager.RunTime; hits0 = StageManager.RunHits;
                yield return StageTest.Fight(() => S != null && (S.phase == StageManager.Phase.Boss || S.phase == StageManager.Phase.Change), no == 10 ? 420f : 260f);   // 第 10 關要打兩個型態（第 21 批）
                yield return null; yield return null;
                if (S.phase != StageManager.Phase.Fail) break;
                Debug.Log("[Test] 第 " + no + " 關　第 " + tries2 + " 次挑戰魔王失敗（" + (StageManager.RunTime - t0).ToString("0") + " 秒、魔王剩 " + S.boss.hp + "）");
            }
            if (S.phase == StageManager.Phase.Boss) Debug.Log("[Test] 第 " + no + " 關　時間到還沒打完，魔王剩 " + S.boss.hp);
            yield return StageTest.WaitFor(() => S.showResult, 6f);
            Check(S.phase == StageManager.Phase.Clear && S.showResult, "打贏魔王（第 " + tries2 + " 次、" + (StageManager.RunTime - t0).ToString("0") + " 秒、受傷 " + (StageManager.RunHits - hits0) + " 次、等級 " + P.stats.baseLevel + "）");
            bool got = true;
            foreach (int k in S.info.rewardSkills) got &= P.skillLevels[k] == 1;
            if (S.info.rewardItem != null) got &= P.inventory.weaponId == S.info.rewardItem || P.inventory.armorId == S.info.rewardItem;
            int open = Mathf.Min(no + 1, StageDatabase.Count);
            Check(S.firstClear && got && StageProgress.Unlocked == open, "獎勵：" + S.rewardText + "；開放到第 " + open + " 關");
            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            Check(!StageManager.Active && StageProgress.Unlocked == open, "回到城鎮");
            for (int k = 0; k < 3; k++) PlayerController.SetSlot(k, slot[k]);
            Debug.Log("[Test] 關卡測試完成：通過 " + pass + "、失敗 " + fail);
        }

        IEnumerator ToBoss()
        {
            P.ClickGround(new Vector3(S.info.restX, 0f, 0f));
            yield return StageTest.WaitFor(() => S.supplied, 15f);
            yield return new WaitForSeconds(1.1f);
            P.ClickGround(new Vector3(S.info.bossGateX + 6f, 0f, 0f));
            yield return StageTest.WaitFor(() => S.phase == StageManager.Phase.Boss, 20f);
        }

        IEnumerator BoarRules()
        {
            var b = S.boss.GetComponent<BossBoarKing>();
            int full = S.boss.hp;
            S.boss.TakeDamage(100, false);
            bool normal = full - S.boss.hp == 100;
            // 一直站在石頭後面，等牠衝過來撞上
            float t = 0f;
            for (; t < 40f && !b.Stunned && !P.IsDead; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                Vector3 far = BossBoarKing.Rocks[0];
                foreach (var r in BossBoarKing.Rocks) if (Mathf.Abs(Flat(r - S.boss.transform.position) - 7f) < Mathf.Abs(Flat(far - S.boss.transform.position) - 7f)) far = r;
                Vector3 away = far - S.boss.transform.position; away.y = 0f;
                P.transform.position = far + away.normalized * 3f;
                yield return null;
            }
            int hp = S.boss.hp;
            S.boss.TakeDamage(100, false);
            Check(normal && b.Stunned && hp - S.boss.hp == 200, "引牠撞上石頭會暈眩，這時傷害兩倍（等了 " + t.ToString("0.0") + " 秒）");
            yield return StageTest.WaitFor(() => !b.Stunned, 6f);
            Check(!b.Stunned, "暈眩一陣子後恢復");
        }

        IEnumerator Wait(System.Func<bool> ok, float max)   // 等的時候不會倒下
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        IEnumerator ShadeRules()
        {
            var boss = S.boss;
            var b = boss.GetComponent<BossNightShade>();
            yield return Wait(() => b.Hidden, 20f);
            bool gone = b.Hidden && !Monster.All.Contains(boss);
            yield return Wait(() => !b.Hidden, 3f);
            Check(gone && Monster.All.Contains(boss) && Flat(boss.transform.position - P.transform.position) < 4f, "夜影會消失，再出現在玩家旁邊");
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return Wait(() => b.Clones == 3, 20f);
            bool shadows = b.HasShadow;
            foreach (var c in b.CloneList) shadows &= c.GetComponentInChildren<BlobShadow>() == null;
            Check(b.Clones == 3 && shadows, "血量一半變出 3 個分身，只有真身有影子");
            int hp = boss.hp;
            b.CloneList[0].TakeDamage(100, false);
            yield return null; yield return null;
            Check(b.Clones == 2 && boss.hp == hp, "打錯分身，分身消失、魔王沒有受傷");
            boss.TakeDamage(100, false);
            Check(b.Clones == 0 && b.Exposed && hp - boss.hp == 150, "打中真身就識破，傷害 1.5 倍");
            yield return Wait(() => !b.Exposed, 6f);
            Check(!b.Exposed && !b.HasShadow, "一陣子後恢復");
        }

        IEnumerator FangRules()
        {
            var boss = S.boss;
            var b = boss.GetComponent<BossSilverFang>();
            yield return Wait(() => b.Tired, 20f);
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Tired && hp - boss.hp == 150, "銀牙連撲以後會喘氣，傷害 1.5 倍");
            yield return Wait(() => !b.Tired, 5f);
            hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(hp - boss.hp == 100, "喘完以後傷害恢復正常");
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return Wait(() => BossSilverFang.Pack() >= 2, 20f);
            Check(BossSilverFang.Pack() == 2, "血量一半會嚎叫，叫來 2 隻小狼");
        }

        IEnumerator WingRules()
        {
            var boss = S.boss;
            var b = boss.GetComponent<BossBlightWing>();
            yield return Wait(() => b.Down, 25f);
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Down && hp - boss.hp == 150, "蝕翼俯衝完會掉下來，傷害 1.5 倍");
            yield return Wait(() => b.FogOn, 25f);
            Vector3 z = b.Zone(0);
            P.transform.position = new Vector3(z.x, 0f, z.z);
            yield return null;
            int hits = StageManager.RunHits;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) yield return null;
            bool safe = StageManager.RunHits == hits;
            P.transform.position = new Vector3(S.info.bossGateX + 4f, 0f, 15f);
            P.stats.hp = P.stats.MaxHP;
            for (float t = 0f; t < 1f; t += Time.deltaTime) yield return null;
            Check(safe && StageManager.RunHits > hits, "毒霧時綠圈裡不會受傷，外面會中毒");
            yield return Wait(() => !b.FogOn, 12f);
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return Wait(() => b.FogOn, 20f);
            z = b.Zone(1);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { P.stats.hp = P.stats.MaxHP; yield return null; }
            Check(b.FogOn && Flat(b.Zone(1) - z) > 1f, "血量一半以後，綠圈會移動");
        }

        IEnumerator LeoRules()
        {
            var w = FindAnyObjectByType<StageWeather>();
            Check(w != null && w.Raining, "港口正在下雨");
            var boss = S.boss;
            var b = boss.GetComponent<BossLeo>();
            yield return Wait(() => b.Chanting, 30f);
            for (int i = 0; i < BossLeo.BreakHits; i++) boss.TakeDamage(10, false);
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Broken && hp - boss.hp == 150, "詠唱時打中 " + BossLeo.BreakHits + " 下就中斷，傷害 1.5 倍");
            yield return Wait(() => b.Chanting, 40f);
            yield return Wait(() => b.Storming, 8f);
            yield return Wait(() => FindObjectsByType<LightningStrike>(FindObjectsInactive.Exclude).Length >= 5, 3f);
            Check(b.Storming && FindObjectsByType<LightningStrike>(FindObjectsInactive.Exclude).Length >= 5, "沒打斷就會整場落雷");
            for (float t = 0f; t < 40f && !P.Slowed; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                yield return null;
            }
            Check(P.Slowed, "被冰刺打中會變慢");
        }

        IEnumerator GiantRules()
        {
            var boss = S.boss;
            var b = boss.GetComponent<BossFrostGiant>();
            yield return Wait(() => b.Gale, 40f);
            for (float t = 0f; t < 12f && b.Gale; t += Time.deltaTime)   // 躲好
            {
                P.stats.hp = P.stats.MaxHP;
                P.transform.position = b.Shelter(0);
                yield return null;
            }
            Check(S.Weak == 1 && b.Tired, "躲在冰柱後面，整場暴風雪都沒被吹到，算進額外目標");
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Tired && hp - boss.hp == 150, "吹完會喘氣，傷害 1.5 倍");
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return Wait(() => b.Blowing, 40f);
            int hits = StageManager.RunHits, blows = 0;
            P.transform.position = new Vector3(43f, 0f, 14f);
            bool was = true, slow = false;
            for (float t = 0f; t < 20f && !b.Tired; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                slow |= P.Slowed;
                if (was && !b.Blowing) blows++;
                was = b.Blowing;
                yield return null;
            }
            if (was) blows++;   // 第二次吹完就直接喘氣
            Check(StageManager.RunHits - hits >= 3 && slow, "沒躲好會一直受傷、變慢（" + (StageManager.RunHits - hits) + " 次）");
            Check(blows == 2, "血量一半以後，換一邊再吹一次（" + blows + "）");
        }

        IEnumerator AngelRules()
        {
            var boss = S.boss;
            var b = boss.GetComponent<BossFallenAngel>();
            yield return Wait(() => b.Shield, 30f);
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Shield && b.Feathers == 3 && hp - boss.hp == 25, "張開護盾，受傷只剩四分之一；場上有 3 根光之羽毛");
            for (float t = 0f; t < 10f && b.Shield; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                Vector3 f = b.FeatherAt(0);
                P.transform.position = new Vector3(f.x, 0f, f.z);
                yield return null;
            }
            hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Fallen && hp - boss.hp == 150 && S.Weak == 1, "撿完羽毛護盾就破，摔下來傷害 1.5 倍");
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return Wait(() => b.Shield, 40f);
            Vector3 a = b.Feathers > 0 ? b.FeatherAt(b.Feathers - 1) : Vector3.zero;
            P.transform.position = new Vector3(S.info.bossGateX + 4f, 0f, 16f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { P.stats.hp = P.stats.MaxHP; yield return null; }
            Check(b.Feathers > 0 && Flat(b.FeatherAt(b.Feathers - 1) - a) > 0.5f, "血量一半以後，羽毛會飄走");
        }

        IEnumerator NoxRules()
        {
            Check(StarCore.Now != null && StageSky.Now != null, "城裡掛著破掉的星核");
            var boss = S.boss;
            var b = boss.GetComponent<BossNox>();
            yield return Wait(() => b.CometNow != null, 40f);
            var c = b.CometNow;
            if (c != null) c.GetComponent<Monster>().TakeDamage(100, false);
            bool back = c != null && c.Returning;
            yield return Wait(() => b.Staggered, 8f);
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(back && b.Staggered && hp - boss.hp == 150 && S.Weak == 1, "打中大流星會飛回去，諾克斯站不穩，傷害 1.5 倍");
            P.stats.sp = 1;
            boss.TakeDamage(boss.hp - boss.MaxHP / 2, false);
            yield return StageTest.WaitFor(() => b.Helped, 8f);
            Check(b.Helped && P.stats.sp > P.stats.MaxSP / 2, "血量一半時水晶發光，補滿 HP 和 SP");
            yield return Wait(() => b.Night, 30f);
            Check(b.Night, "血量一半以後會下起一圈一圈的星星");
            yield return Wait(() => b.CometNow != null, 40f);
            int times = 0;
            for (float t = 0f; t < 20f && b.CometNow != null; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                if (!b.CometNow.Returning) { b.CometNow.GetComponent<Monster>().TakeDamage(100, false); times++; }
                yield return null;
            }
            Check(times == 2 && S.Weak == 2, "血量一半以後，流星要打回去兩次");
        }

        IEnumerator QueenRules()
        {
            var boss = S.boss;
            yield return StageTest.WaitFor(() => BossBugQueen.Brood() >= 3, 12f);
            int eggs = BossBugQueen.Brood(), hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(eggs == 3 && hp - boss.hp == 30, "母后產下 3 個蛋；有蛋時受到的傷害只剩三成");
            for (float t = 0f; t < BugEgg.HatchTime + 1.5f; t += Time.deltaTime) { P.stats.hp = P.stats.MaxHP; yield return null; }
            int born = 0;
            foreach (var m in Monster.All) if (m.data.id == "bug_mini") born++;
            Check(born >= 3, "沒打破的蛋孵出 " + born + " 隻小蟲");
            foreach (var m in Monster.All.ToArray()) if (m.data.id == "bug_mini" || m.data.id == "bug_egg") m.TakeDamage(99999, false);
            hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(hp - boss.hp == 100, "清掉以後，母后受到正常傷害");
            for (float t = 0f; t < 25f && !P.Slowed; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                if (BossBugQueen.Brood() == 0) P.transform.position = new Vector3(S.info.bossX - 6f, 0f, 6f);
                yield return null;
            }
            Check(P.Slowed, "被絲打中會變慢");
        }
    }
}
