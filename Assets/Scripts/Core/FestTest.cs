using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>測試用（第 31 批）：夥伴隊伍、星辰祭到石橋的劇情。全程不寫存檔</summary>
    public partial class VillageTest
    {
        static Monster Nearest(string not = null)
        {
            Monster best = null; float d = 1e9f;
            foreach (var m in Monster.All) if (m != null && !m.IsDead && m.data.id != not && Flat(m.transform.position - P.transform.position) < d) { d = Flat(m.transform.position - P.transform.position); best = m; }
            return best;
        }

        IEnumerator Until(System.Func<bool> ok, float max)
        {
            float t = 0f;
            while (!ok() && t < max) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator PartyPart()
        {
            DayCycle.Hour = 9f; StoryMode.Now = StoryMode.Step.Evening; yield return new WaitForSeconds(0.5f); yield return Hush();
            var hero = P;
            Check(PlayerController.Members.Count == 1 && Party.Hero == hero && !Party.InField, "還沒遇到夥伴：只有艾倫一個人");
            Party.Next(); Check(P == hero, "只有一個人的時候按 Tab 沒有反應");

            // ── 加入、跟著走 ──
            hero.stats.baseLevel = 6;
            Party.Join("liya"); yield return new WaitForSeconds(0.5f);
            var liya = Party.Body("liya");
            Check(liya != null && P == hero && PlayerController.Members.Count == 2, "莉雅加入隊伍，還是操作艾倫");
            Check(liya.stats.charName == "莉雅" && liya.stats.job == (int)Job.WhiteMage && liya.stats.baseLevel == 6 && liya.stats.intel > 5 && liya.Model3DName == "hero_priest", "莉雅：白魔法師的身體、跟艾倫一樣 6 等、能力點自動分好（智力 " + liya.stats.intel + "）");
            Check(GameUI.SpeakerFace("莉雅") != null && Resources.Load<Texture2D>("Portraits/" + GameUI.SpeakerFace("莉雅")) != null, "莉雅有頭像");
            Vector3 body; Check(GameUI.Instance.TalkFinds("莉雅", out body) && Flat(body - liya.transform.position) < 0.1f && GameUI.Instance.TalkFinds("艾倫", out body) && Flat(body - hero.transform.position) < 0.1f, "對話泡泡會指著莉雅、艾倫");
            P.transform.position = new Vector3(0f, 0f, 2f); yield return Until(() => Flat(liya.transform.position - P.transform.position) < 3.2f, 8f);
            Check(Flat(liya.transform.position - P.transform.position) < 3.2f && !Obstacles.Blocked(liya.transform.position, 0.2f), "走遠了她會跟上來（" + Flat(liya.transform.position - P.transform.position).ToString("0.0") + " 公尺）");
            liya.transform.position = P.transform.position; yield return new WaitForSeconds(1f); Check(Flat(liya.transform.position - P.transform.position) > 0.7f, "不會跟你疊在一起");
            var door = Rooms.Doors.Find(d => d.kind == "inn"); P.transform.position = door.at; yield return new WaitForSeconds(0.2f);
            Rooms.Enter(door); while (Rooms.Busy) yield return null; yield return new WaitForSeconds(0.3f);
            Check(Rooms.Here(liya.transform.position) && !Rooms.Blocked(liya.transform.position, 0.2f), "進屋子她也一起進來");
            Rooms.Leave(); while (Rooms.Busy) yield return null; yield return new WaitForSeconds(0.3f); Check(!Rooms.Here(liya.transform.position) && Flat(liya.transform.position - P.transform.position) < 6f, "出來也一起");

            // ── 換人操作 ──
            hero.stats.coins = 321; Party.Next(); yield return new WaitForSeconds(0.3f);
            Check(P == liya && CameraController.Instance.target == liya.transform && P.stats.coins == 321, "Tab：換成操作莉雅，鏡頭跟著她，錢是同一份");
            Check(PlayerController.SlotSkill(0) == (int)SkillId.HolyLight && PlayerController.SlotSkill(1) == (int)SkillId.Heal && SkillDatabase.Get((int)SkillId.HolyLight).name.StartsWith("星辰飛彈"), "莉雅的 Q、E 是星辰飛彈和星光治癒");
            liya.stats.coins = 300; Party.Next(); yield return null; Check(P == hero && hero.stats.coins == 300, "再按一次換回艾倫，她花掉的錢也算進來");
            Check(liya.inventory.items == hero.inventory.items && liya.inventory.weaponId == "li_staff_1", "背包一起用，身上的裝備各穿各的");
            hero.inventory.Add("li_staff_2", 1); hero.stats.baseLevel = 12; Party.Sync(hero); Party.Next(); yield return null; Check(P.Equip("li_staff_2") && liya.inventory.weaponId == "li_staff_2" && hero.inventory.weaponId != "li_staff_2" && hero.inventory.Count("li_staff_1") == 1, "操作莉雅的時候換裝備，是換在莉雅身上"); Party.Next(); yield return null;

            // ── 打鬥 ──
            MapTravel.Go(StoryScene.Trail, new Vector3(-50f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return Hush();
            hero = Party.Hero; liya = Party.Body("liya");
            Check(liya != null && Party.Roster.Count == 1 && Flat(liya.transform.position - P.transform.position) < 4f && liya.inventory.weaponId == "li_staff_2" && liya.inventory.items == hero.inventory.items && P == hero, "換地圖她一起來，裝備還在");
            hero.stats.str = hero.stats.vit = 25; hero.RecalcEquip(); hero.stats.hp = hero.stats.MaxHP; liya.stats.hp = liya.stats.MaxHP;
            var foe = Nearest(); P.transform.position = foe.transform.position + new Vector3(-8.5f, 0f, 0f); yield return new WaitForSeconds(1.2f);
            bool peace = !foe.Chasing && liya.Foe == null; Check(peace, "還沒惹到怪物的時候，她不會自己跑去打");
            float hp0 = foe.hp; foe.Aggro(); yield return Until(() => foe == null || foe.IsDead || foe.hp < hp0, 8f);
            Check(foe == null || foe.IsDead || foe.hp < hp0, "怪物追過來，她會自己打（少了 " + (foe != null ? hp0 - foe.hp : hp0) + " 血）");
            foreach (var m in new List<Monster>(Monster.All)) if (m != null) Destroy(m.gameObject);
            yield return new WaitForSeconds(0.5f); P.transform.position = new Vector3(-26f, 0f, 2f); yield return new WaitForSeconds(1.5f);

            // 治療、守護
            hero.stats.hp = hero.stats.MaxHP / 4; yield return Until(() => hero.stats.hp > hero.stats.MaxHP * 0.4f, 12f); Check(hero.stats.hp > hero.stats.MaxHP * 0.4f, "艾倫血少，她會幫忙治療（" + hero.stats.hp + "／" + hero.stats.MaxHP + "）");
            // 紅圈
            int safe = 0; float time = Time.timeScale;
            for (int i = 0; i < 5; i++)
            {
                var spot = new GameObject("Spot"); spot.transform.position = liya.transform.position + new Vector3(0.3f, 0f, 0.2f); AttackWarn.Show(spot.transform, 2.2f, 1.0f);
                yield return new WaitForSeconds(0.95f); if (Flat(liya.transform.position - spot.transform.position) > 2.2f) safe++; Destroy(spot, 0.3f); yield return new WaitForSeconds(0.8f);
            }
            Check(safe >= 4, "看到紅圈會走開（5 次躲掉 " + safe + " 次）");
            Check(Time.timeScale == time && hero.stats.hp > 0, "她的動作不會讓畫面停頓");

            // ── 倒下、扶起來 ──
            liya.TakeDamage(99999); yield return new WaitForSeconds(0.3f); Check(liya.IsDead && !hero.IsDead && P == hero, "莉雅倒下，艾倫還站著");
            P.transform.position = liya.transform.position + new Vector3(1f, 0f, 0f); yield return new WaitForSeconds(1f); Check(Party.Lifting == liya && Party.LiftK > 0.2f, "站到旁邊開始扶她");
            yield return Until(() => !liya.IsDead, 4f); Check(!liya.IsDead && liya.stats.hp > 1 && liya.stats.hp < liya.stats.MaxHP, "扶起來以後有一部分的血（" + liya.stats.hp + "／" + liya.stats.MaxHP + "）");
            liya.stats.hp = liya.stats.MaxHP; hero.TakeDamage(99999); yield return new WaitForSeconds(0.3f); Check(hero.IsDead && P == liya, "艾倫倒下就自動換成操作莉雅");
            P.transform.position = hero.transform.position + new Vector3(9f, 0f, 0f); yield return Until(() => !hero.IsDead, 8f); Check(!hero.IsDead, "沒有敵人的時候，過一下子會自己站起來");
            PlayerController.Control(hero); yield return null;
            // 換電腦去扶
            PlayerController.Control(liya); hero.TakeDamage(99999); PlayerController.Control(hero); Check(P == liya, "倒下的人不能操作"); P.transform.position = hero.transform.position + new Vector3(1f, 0f, 0f); yield return Until(() => !hero.IsDead, 5f); PlayerController.Control(hero);

            // ── 三個夥伴、後備 ──
            Party.Known.Add(new MemberDef { id = "t1", name = "甲", face = "hero_axe", title = "測試", about = "", job = Job.Axeman, weapon = "axe_01", armor = "plate_01", knows = new[] { SkillId.WhirlAxe }, slots = new[] { (int)SkillId.WhirlAxe, -1, -1 } });
            Party.Known.Add(new MemberDef { id = "t2", name = "乙", face = "hero_archer", title = "測試", about = "", job = Job.Archer, weapon = "bow_01", armor = "jacket", knows = new[] { SkillId.DoubleShot }, slots = new[] { (int)SkillId.DoubleShot, -1, -1 } });
            Party.Known.Add(new MemberDef { id = "t3", name = "丙", face = "hero_mage", title = "測試", about = "", job = Job.BlackMage, weapon = "staff_01", armor = "cotton_shirt", knows = new[] { SkillId.FireLance }, slots = new[] { (int)SkillId.FireLance, -1, -1 } });
            Party.Join("t1"); Party.Join("t2"); Party.Join("t3"); yield return new WaitForSeconds(0.5f);
            Check(PlayerController.Members.Count == 4 && Party.Fielded == 3 && !Party.Get("t3").field && Party.Body("t3") == null, "最多三個夥伴上場，第四個在後備");
            Check(!Party.Swap("t3", null) && Party.Swap("t3", "t1") && Party.Body("t3") != null && Party.Body("t1") == null && Party.Fielded == 3, "後備可以跟場上的人交換");
            Party.Next(); Party.Next(); Party.Next(); Check(P != hero, "Tab 輪著換"); Party.Next(); Check(P == hero, "輪完一圈回到艾倫");
            P.transform.position = new Vector3(-10f, 0f, 1f); yield return new WaitForSeconds(4f); string near = ""; for (int i = 0; i < 4; i++) for (int k = i + 1; k < 4; k++) if (Flat(PlayerController.Members[i].transform.position - PlayerController.Members[k].transform.position) < 0.6f) near += PlayerController.Members[i].stats.charName + "和" + PlayerController.Members[k].stats.charName + " ";
            Check(near == "", "四個人走在一起不會疊在一起 " + near);

            // ── 存檔 ──
            PlayerController.Control(Party.Body("t2")); P.stats.coins = 888; var at = P.transform.position; long exp = hero.stats.baseExp;
            string json = JsonUtility.ToJson(SaveSystem.Capture(P)); var d0 = JsonUtility.FromJson<SaveData>(json);
            Check(d0.stats.charName == StoryMode.Hero && d0.stats.coins == 888 && d0.story.members.Length == 4 && d0.story.lead == "t2" && Flat(new Vector3(d0.px, 0f, d0.pz) - at) < 0.1f, "存檔：主角永遠是艾倫，夥伴另外存，記得在操作誰");
            StoryMode.NewHero(P); yield return null; Check(PlayerController.Members.Count == 1 && Party.Roster.Count == 0 && P == hero && P.memberId == null, "開新的旅程就只有艾倫");
            hero.ApplySave(d0); yield return new WaitForSeconds(0.3f); Check(PlayerController.Members.Count == 4 && Party.Roster.Count == 4 && P.memberId == "t2" && P.stats.coins == 888 && !Party.Get("t1").field && Party.Body("liya").inventory.weaponId == "li_staff_2", "讀檔：大家都在，操作的人也一樣");
            // 操作夥伴打倒怪物，經驗大家一起；艾倫的劇情經驗也是
            long e0 = Party.Hero.stats.baseExp; P.GainExp(10); Check(Party.Hero.stats.baseExp == e0 + 10 && Party.Get("t1").stats.baseExp == e0 + 10, "經驗大家一起拿，後備也有");
            Party.Hero.GainExp(5); Check(P.stats.baseExp == e0 + 15, "劇情給艾倫的經驗也一樣");
            // 全部倒下
            foreach (var p in PlayerController.Members.ToArray()) p.TakeDamage(999999); yield return new WaitForSeconds(0.3f); bool all = true; foreach (var p in PlayerController.Members) if (!p.IsDead) all = false; Check(all && P.IsDead, "全部倒下才算輸");
            P.Respawn(); yield return WaitMap(StoryScene.Village); bool up = true; foreach (var p in PlayerController.Members) if (p.IsDead) up = false; Check(up && PlayerController.Members.Count == 4 && Flat(P.transform.position - StoryScene.InnDoor) < 4f, "大家一起在旅店門口醒來");
            GameUI.Instance.ShowPartyForTest(true); yield return new WaitForSeconds(0.3f); GameUI.Instance.ShowPartyForTest(false);
        }

        // ───────────────────────── 星辰祭到石橋 ─────────────────────────

        readonly List<string> heard = new List<string>();
        /// <summary>一路按下去，直到 done；選項選第 pick 個</summary>
        IEnumerator Drive(System.Func<bool> done, float max, int pick = 1)
        {
            float t = Time.realtimeSinceStartup;
            while (!done() && Time.realtimeSinceStartup - t < max)
            {
                if (StageStory.Active) { if (StageStory.Options != null) StageStory.Pick(Mathf.Min(pick, StageStory.Options.Length)); else { string q = StageStory.Speaker + "|" + StageStory.Full; if (heard.Count == 0 || heard[heard.Count - 1] != q) heard.Add(q); StageStory.Next(); } }
                yield return null;
            }
        }
        bool Heard(string s) { return heard.Exists(h => h.Contains(s)); }

        /// <summary>故事走到傍晚，前面學的都會了</summary>
        void Ready(int level)
        {
            StoryMode.Errands = 7; StoryMode.Now = StoryMode.Step.Evening; foreach (var f in StoryFolk.All) StoryMode.Met.Add(f.id); StoryMode.Met.Add("shepherd");
            foreach (var b in new[] { "book_bern", "book_martha" }) { StorySkills.Books.Add(b); P.inventory.Add(b, 1); }
            foreach (var l in StorySkills.All) if (l.skill != SkillId.BladeDance && l.level <= 6) { P.skillLevels[(int)l.skill] = 1; P.AutoSlot((int)l.skill); }
            foreach (var k in new[] { "talk", "trail", "inn", "fire" }) StoryGuide.Played.Add(k);
            while (P.stats.baseLevel < level) P.stats.AddExp(P.stats.ExpToNext - P.stats.baseExp);
            P.inventory.Add("al_sword_1", 1); P.Equip("al_sword_1"); P.stats.str = 12; P.stats.vit = 10; P.stats.agi = 9; P.RecalcEquip(); P.stats.hp = P.stats.MaxHP;
        }

        IEnumerator FestOne()
        {
            Ready(6); DayCycle.Hour = 9f; P.transform.position = new Vector3(20f, 0f, 2f); yield return null;
            Check(StoryGuide.Current.key == "moons" && StoryGuide.Current.text.Contains("演戲"), "引導：回廣場看孩子們演戲（" + StoryGuide.Current.text + "）");
            yield return Drive(() => StoryGuide.Played.Contains("moons") && !StageStory.Active, 20f); Check(StoryMode.Now == StoryMode.Step.Evening && !StoryShow.Busy, "還沒走到廣場就不會開演");
            P.transform.position = new Vector3(0f, 0f, -11f); yield return Until(() => StoryShow.Busy, 3f); Check(StoryShow.Busy && StageManager.Frozen, "走進廣場就開演，這時候不能動");
            yield return Drive(() => StoryMode.Now == StoryMode.Step.Practice && !StoryShow.Busy, 60f);
            Check(StoryMode.Now == StoryMode.Step.Practice && Heard("那我去接") && Heard("會被壓扁啦"), "兩顆月亮演完了"); Check(StoryTown.Part == DayPart.Dusk && !StoryTown.Dark, "演完是黃昏，畫面有亮回來");
            bool stuck = false; foreach (var v in Villager.All) if (v.Acting) stuck = true; Check(!stuck && !CameraController.Instance.InShot, "村民回到平常的作息，鏡頭還給玩家");
            yield return Drive(() => !StoryGuide.Pending && !StageStory.Active, 20f); Check(Heard("天黑以前"), "接戲：薇拉找艾倫去橋外");
            MapTravel.Go(StoryScene.Trail, new Vector3(-50.5f, 0f, 2f)); yield return WaitMap(StoryScene.Trail);
            var vera = Villager.Of("vera"); Check(vera != null && Flat(vera.transform.position - StoryGuide.Current.at) < 1f, "薇拉在小徑等，記號指著她"); CheckMap();
            PlayerController.Auto = true; P.transform.position = new Vector3(-45f, 0f, 2f);
            yield return Drive(() => StoryShow.Fight, 25f); int reds = 0; foreach (var m in Monster.All) if (m.data.id == "boar_red") reds++; Check(StoryShow.Fight && reds == 3, "三隻紅眼睛的小野豬跑出來");
            var old = P.transform.position; P.transform.position = new Vector3(-55.5f, 0f, 2f); yield return new WaitForSeconds(0.4f); Check(!MapTravel.Busy && MapRegistry.Current.id == StoryScene.Trail, "打到一半不能走出地圖"); P.transform.position = old;
            float t0 = Time.time; yield return Until(() => !StoryShow.Fight, 60f); Debug.Log("[Test] 練習打了 " + (Time.time - t0).ToString("0") + " 秒，剩 " + P.stats.hp + "／" + P.stats.MaxHP); Check(!P.IsDead, "練習不會太難");
            yield return Drive(() => StoryMode.Now == StoryMode.Step.Lantern && !StoryShow.Busy, 60f); PlayerController.Auto = false;
            Check(StoryMode.Now == StoryMode.Step.Lantern && Heard("從森林裡逃出來") && Lv(SkillId.BladeDance) == 1, "動物逃出來那一段演完，學會亂舞斬"); bool left = false; foreach (var m in Monster.All) if (m.RunTo != null) left = true; Check(!left && Villager.Of("vera") == null, "跑掉的動物和薇拉都離開了");
            yield return Drive(() => !StoryGuide.Pending && !StageStory.Active, 20f);
            MapTravel.Go(StoryScene.Village, new Vector3(50.5f, 0f, 2f)); yield return WaitMap(StoryScene.Village); Check(Villager.Of("vera") != null, "薇拉回到村子裡");
            P.transform.position = new Vector3(0f, 0f, -11f); yield return Until(() => StoryShow.Busy, 4f); Check(GameAudio.Want() == "festival", "廣場放的是祭典的音樂");
            int three = 0; float t = Time.realtimeSinceStartup; bool crack = false, lanterns = false;
            while (StoryMode.Now == StoryMode.Step.Lantern && Time.realtimeSinceStartup - t < 90f)
            {
                if (FindAnyObjectByType<SkyCrack>() != null) crack = true; if (FindObjectsByType<FloatUp>().Length > 30) lanterns = true;
                if (StageStory.Active) { if (StageStory.Options != null) { three = Mathf.Max(three, StageStory.Options.Length); StageStory.Pick(StageStory.Options.Length > 2 ? 3 : 2); } else { heard.Add(StageStory.Full); StageStory.Next(); } }
                yield return null;
            }
            yield return Drive(() => !StoryShow.Busy, 10f);
            Check(three == 3 && StoryMode.Wish == 3 && Heard("明年也跟大家一起") && !Heard("世界的盡頭。……"), "燈籠上寫什麼有三個選擇，選了第三個，只聽到那一段"); Check(Heard("不要太痛"), "偷看得到婆婆的燈籠"); Check(lanterns && crack, "燈籠飛上天，天空裂開");
            Check(StoryMode.Now == StoryMode.Step.Fallen && !StoryTown.Dark && !CameraController.Instance.InShot && StoryTown.Part == DayPart.Night, "流星掉下來，接著要去小徑（" + StoryGuide.Current.text + "）");
            string json = JsonUtility.ToJson(SaveSystem.Capture(P)); P.ApplySave(JsonUtility.FromJson<SaveData>(json)); Check(StoryMode.Now == StoryMode.Step.Fallen && StoryMode.Wish == 3, "存檔記得走到哪裡、寫了什麼願望");
        }

        IEnumerator FestTwo()
        {
            Ready(7); P.skillLevels[(int)SkillId.BladeDance] = 1; StoryMode.Now = StoryMode.Step.Fallen; StoryGuide.Played.Add("fallen"); DayCycle.Hour = 20.5f;
            StoryTown.Now.StartCoroutine(StoryTown.Now.Sleep()); yield return new WaitForSecondsRealtime(3f); Check(StoryTown.Part == DayPart.Night, "這一晚還沒過完，去旅店也睡不到天亮");
            MapTravel.Go(StoryScene.Trail, new Vector3(-50.5f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return new WaitForSeconds(0.3f);
            Check(GameObject.Find("Crater") != null && StoryTown.Part == DayPart.Night && !StoryShow.Busy, "小徑盡頭有隕石坑"); CheckMap();
            P.transform.position = new Vector3(38.6f, 0f, 3f); yield return Until(() => StoryShow.Busy, 3f);
            yield return Drive(() => StoryMode.Now == StoryMode.Step.Bridge && !StoryShow.Busy, 60f);
            Check(Heard("又找到你了") && Heard("你是誰") && Party.Has("liya") && Party.Body("liya") != null && !StoryTown.Dark, "莉雅醒來，加入隊伍"); Check(P == Party.Hero && Party.Body("liya").stats.baseLevel == P.stats.baseLevel, "還是操作艾倫，莉雅跟艾倫一樣 " + P.stats.baseLevel + " 等");
            Vector3 at; string label; StoryGuide.Where(StoryGuide.Current, out at, out label); Check(at.x < -35f, "引導：回村口");
            // 第一次故意輸：醒來在村子，再走過去會重來
            PlayerController.Auto = true; P.transform.position = new Vector3(-34.5f, 0f, 2f); Party.Gather(); yield return Drive(() => StoryShow.Busy, 1f); P.transform.position = new Vector3(-36.5f, 0f, 2f);
            yield return Drive(() => StoryShow.Fight, 60f); Check(StoryShow.Boss != null && StoryShow.Fight && GameAudio.Want() == "boss_05", "格拉姆出現（血量 " + (StoryShow.Boss != null ? StoryShow.Boss.MaxHP : 0) + "）");
            foreach (var p in PlayerController.Members.ToArray()) p.TakeDamage(999999); yield return new WaitForSeconds(0.4f); P.Respawn(); yield return WaitMap(StoryScene.Village);
            Check(StoryMode.Now == StoryMode.Step.Bridge && !StoryShow.Busy && !StoryShow.Fight && PlayerController.Members.Count == 2, "輸了就在旅店門口醒來，還沒打過");
            MapTravel.Go(StoryScene.Trail, new Vector3(-50.5f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); heard.Clear();
            yield return Drive(() => StoryShow.Fight, 30f); Check(StoryShow.Fight && !Heard("你的手在抖"), "再來一次，前面的對話不用再看"); PlayerController.Auto = false;
        }

        IEnumerator FestThree(int level)
        {
            Ready(level); if (level > 20) { P.stats.str = 40; P.stats.vit = 25; P.Equip("sword_05"); P.RecalcEquip(); P.stats.hp = P.stats.MaxHP; }
            P.skillLevels[(int)SkillId.BladeDance] = 1; StoryMode.Now = StoryMode.Step.Bridge; Party.Join("liya"); PlayerController.Auto = true;
            MapTravel.Go(StoryScene.Trail, new Vector3(-50.5f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return Drive(() => StoryShow.Fight, 40f); Check(StoryShow.Fight && Heard("知道怎麼做"), "莉雅拿起法杖，開始打");
            var boss = StoryShow.Boss; int downs = 0; bool fog = false, cubs = false, ice = false; var was = new Dictionary<PlayerController, bool>(); float t0 = Time.time, lowBoss = 1f; string trace = "";
            while (StoryShow.Fight && Time.time - t0 < 200f)
            {
                var g = boss != null ? boss.boss as BossGram : null; if (g != null) { if (g.Hidden) fog = true; if (BossGram.Pack() > 0) cubs = true; if (GameObject.Find("Shards") != null) ice = true; }
                foreach (var p in PlayerController.Members) { bool d; was.TryGetValue(p, out d); if (p.IsDead && !d) downs++; was[p] = p.IsDead; }
                if (boss != null && boss.hp / (float)boss.MaxHP < lowBoss - 0.2f) { lowBoss = boss.hp / (float)boss.MaxHP; trace += (Time.time - t0).ToString("0") + "秒剩" + (lowBoss * 100f).ToString("0") + "% "; }
                if (P.IsDead) break;
                if (boss != null && Time.time - t0 > 44f && boss.hp > boss.MaxHP / 12) { trace += "（44 秒時剩 " + (100 * boss.hp / boss.MaxHP) + "%，後面加快）"; boss.hp = boss.MaxHP / 12; }     // 測試不用打到完
                yield return null;
            }
            Debug.Log("[Test] 格拉姆打了 " + (Time.time - t0).ToString("0") + " 秒，倒下 " + downs + " 次　" + trace + "　艾倫攻擊 " + P.stats.Atk + " 體力 " + P.stats.hp + "／" + P.stats.MaxHP);
            Check(!StoryShow.Fight && !P.IsDead, "兩個人打得贏格拉姆"); Check(fog && cubs && ice, "黑霧、叫小狼、黑水晶都有出現（" + fog + cubs + ice + "）");
            yield return Drive(() => StoryMode.Now == StoryMode.Step.Mark, 60f); PlayerController.Auto = false; Check(Heard("四副碗筷") && Heard("不是狼的記憶"), "看到不是狼的記憶");
            float s0 = Time.realtimeSinceStartup; bool title = false; while (StoryMode.Now != StoryMode.Step.Road && Time.realtimeSinceStartup - s0 < 70f) { if (StoryShow.Titled > 0f) title = true; if (StageStory.Active) { heard.Add(StageStory.Full); StageStory.Next(); } yield return null; }
            Check(title && Heard("印記") && Heard("又開始了"), "手上出現印記，水晶裂開，片名出現"); yield return WaitMap(StoryScene.Village);
            yield return Drive(() => StoryGuide.Played.Contains("road") && !StoryShow.Busy, 30f); Check(StoryMode.Now == StoryMode.Step.Road && StoryTown.Part == DayPart.Day && MapRegistry.Current.id == StoryScene.Village && Party.Body("liya") != null && !StoryTown.Dark && Heard("妳要一起去嗎"), "第二天早上，兩個人準備去迷霧森林（" + StoryGuide.Current.text + "）");
            Check(FindAnyObjectByType<SkyCrack>() == null, "白天看不到裂縫"); var far = StoryGuide.SoFar(); Check(far.Count == 4 && far[3].Contains("印記"), "前情提要寫到印記"); Check(P.stats.baseLevel >= 8, "等級跟上劇情（" + P.stats.baseLevel + "）");
        }    }
}
