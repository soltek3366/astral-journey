using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>測試用（第 33 批）：每個人的專屬武器和專屬技能（kit）、跟著劇情學新招和存檔（learn）。全程不寫存檔</summary>
    public partial class VillageTest
    {
        static readonly SkillId[] Hurts = { SkillId.HeavySlash, SkillId.GaleSlash, SkillId.BladeDance, SkillId.CrescentWave, SkillId.FlameBurst, SkillId.SkyRend, SkillId.HuangLongKen, SkillId.BunshinKen, SkillId.Omnislash, SkillId.StarBurst, SkillId.HolyLight, SkillId.PurifyRain, SkillId.Meteor, SkillId.TimeSlow, SkillId.Sanctuary, SkillId.Judgment };

        static Monster Doll(Vector3 at)
        {
            var m = new GameObject("M").AddComponent<Monster>(); m.Init(MonsterDatabase.Get("wolf"), null, at); m.hp = 9999999; m.Hold(999f); return m;
        }

        IEnumerator KitPart()
        {
            // ── 資料 ──
            StoryMode.Now = StoryMode.Step.Evening; yield return Hush(); string bad = "";
            foreach (var id in new[] { null, "liya" })
            {
                var k = HeroKits.Of(id); if (k.actives.Length < 8 || k.ultimates.Length != 2 || k.passives.Length != 6 || k.weapons.Length != 5) bad += k.title + "數量 ";
                foreach (int i in k.All) { if (HeroKits.Told(i) == null) bad += i + "沒說明 "; if (!JobDatabase.Allows(k.job, i)) bad += i + "不能用 "; if (GameAudio.ClipsOf("sk_" + i.ToString("00")).Length == 0) bad += i + "沒音效 "; }
                foreach (var w in k.weapons) { var d = ItemDatabase.Get(w); if (d == null || !MeshyProps.Has(CharacterModels.WeaponModel(w)) || !k.Has((int)HeroWeapons.Get(w).teaches)) bad += w + " "; }
            }
            var seen = new HashSet<Color>(); foreach (var id in new[] { null, "liya" }) foreach (var w in HeroKits.Of(id).weapons) if (WeaponFx.Main(w) != Color.white) seen.Add(WeaponFx.Main(w));
            Check(seen.Count == 10 && Resources.Load<Shader>("WeaponFx") != null, "十把專屬武器都有自己的特效顏色");
            Check(bad == "", "艾倫、莉雅各有 8 招以上主動、2 招終極、6 個被動、5 把武器 " + bad);
            Check(PlayerController.IsUltimate((int)SkillId.Omnislash) && !PlayerController.IsUltimate((int)SkillId.HuangLongKen) && !PlayerController.IsUltimate((int)SkillId.BunshinKen), "超究武神斬是終極技能；黃龍劍、分身劍是主動技能");
            Check(PlayerController.SkillSlots == 5 && PlayerController.SlotName(PlayerController.SlotR) == "V", "四個主動 Q、E、R、T，終極 V");
            Check(PlayerController.CanSlot(4, (int)SkillId.HuangLongKen) && !PlayerController.CanSlot(4, (int)SkillId.Omnislash) && PlayerController.CanSlot(2, (int)SkillId.Omnislash) && !PlayerController.CanSlot(2, (int)SkillId.BunshinKen) && !PlayerController.CanSlot(0, (int)SkillId.FireLance), "終極只能放 V，別人的技能放不進來");

            // ── 武器 ──
            var hero = P; while (hero.stats.baseLevel < 6) hero.stats.AddExp(hero.stats.ExpToNext - hero.stats.baseExp);
            Party.Join("liya"); yield return new WaitForSeconds(0.4f); var liya = Party.Body("liya");
            foreach (var id in new[] { "sword_01", "axe_01", "al_sword_1", "al_sword_2", "li_staff_2" }) hero.inventory.Add(id, 1);
            Check(!hero.Equip("sword_01") && !hero.Equip("axe_01") && !hero.Equip("li_staff_2") && hero.Equip("al_sword_1"), "艾倫只能拿自己的劍");
            Check(!liya.Equip("al_sword_1") && liya.inventory.weaponId == "li_staff_1" && liya.Equip("li_staff_2"), "莉雅只能拿自己的法杖");
            int gale = (int)SkillId.GaleSlash, spin = (int)SkillId.BladeDance;
            Check(hero.skillLevels[gale] == 1 && HeroWeapons.Lent(gale), "旅人之劍裡有疾風斬"); hero.Equip("al_sword_2");
            Check(hero.skillLevels[gale] == 0 && hero.skillLevels[spin] == 1, "換成蒼風之刃：疾風斬不見了，換成旋風劍舞");
            hero.Equip("al_sword_1"); for (int i = 0; i < 60; i++) HeroWeapons.Hit(hero); Check(HeroWeapons.Mastery("al_sword_1") >= 1f && !HeroWeapons.Lent(gale), "打中 60 下：旅人之劍完全熟練");
            hero.Equip("al_sword_2"); Check(hero.skillLevels[gale] == 1 && hero.skillLevels[spin] == 1, "換了武器，疾風斬還在");
            string json = JsonUtility.ToJson(SaveSystem.Capture(P)); hero.ApplySave(JsonUtility.FromJson<SaveData>(json)); yield return new WaitForSeconds(0.4f); hero = Party.Hero; liya = Party.Body("liya");
            Check(hero.inventory.weaponId == "al_sword_2" && HeroWeapons.Mastery("al_sword_1") >= 1f && HeroWeapons.Lent(spin) && !HeroWeapons.Lent(gale) && liya.inventory.weaponId == "li_staff_2", "存檔記得武器、熟練度、哪一招是借的");

            // ── 打鬥 ──
            yield return KitReady(); hero = Party.Hero; liya = Party.Body("liya"); Vector3 c = new Vector3(-22f, 0f, 2f);
            string none = "", odd = "";
            foreach (var me in new[] { hero, liya })
            {
                PlayerController.Control(me, true); var other = me == hero ? liya : hero; other.enabled = false; other.transform.position = new Vector3(20f, 0f, 20f);
                foreach (int i in me.Kit.All)
                {
                    if (System.Array.IndexOf(Hurts, (SkillId)i) < 0) continue;
                    var m = Doll(c + Vector3.right * 2.6f); var m2 = Doll(c + new Vector3(4.4f, 0f, 1.6f)); me.transform.position = c; me.transform.rotation = Quaternion.LookRotation(Vector3.right); me.stats.hp = me.stats.MaxHP; me.stats.sp = 9999; me.ResetCooldown(i); PlayerController.UltCharge = 1f; yield return null;
                    int h0 = m.hp + m2.hp; me.UseSkill(i); float t = 0f; while (t < 6f && (t < 1.2f || me.Busy || Sup(me))) { t += Time.deltaTime; yield return null; } yield return new WaitForSeconds(1.2f);
                    if (m.hp + m2.hp >= h0) Debug.Log("[Kit] 沒打到 " + (SkillId)i + " cd " + me.SkillCooldown(i) + " me " + me.transform.position + " m " + m.transform.position + " frozen " + StageManager.Frozen + " t " + t); if (m.hp + m2.hp >= h0) none += SkillDatabase.Get(i).name + " "; if (t >= 6f) odd += SkillDatabase.Get(i).name + " "; if (me.transform.position.y > 0.3f) odd += SkillDatabase.Get(i).name + "浮在空中 ";
                    if (i == (int)SkillId.HeavySlash) Check(MonsterStatus.On(m) != null && m.Def < m.data.def, "破甲重擊：防禦下降（" + m.data.def + " → " + m.Def + "）");
                    if (i == (int)SkillId.TimeSlow) Check(m.SlowK < 0.9f, "時間緩速：動作變慢（" + m.SlowK.ToString("0.00") + "）");
                    Destroy(m.gameObject); Destroy(m2.gameObject); yield return null;
                }
                other.enabled = true;
            }
            Check(none == "", "每一招都打得到怪物 " + none); Check(odd == "", "每一招都會結束，人會站回地上 " + odd);

        }

        /// <summary>去小徑、清空魔物、兩個人都 20 等、每一招 3 級</summary>
        IEnumerator KitReady()
        {
            StoryMode.Now = StoryMode.Step.Evening; yield return Hush(); if (Party.Body("liya") == null) Party.Join("liya"); yield return new WaitForSeconds(0.4f);
            if (P.inventory.weaponId != "al_sword_1") { P.inventory.Add("al_sword_1", 1); while (P.stats.baseLevel < 6) P.stats.AddExp(P.stats.ExpToNext - P.stats.baseExp); P.Equip("al_sword_1"); }
            MapTravel.Go(StoryScene.Trail, new Vector3(-50f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return Hush(); StoryMode.Now = StoryMode.Step.Road; StoryGuide.Played.Add("road");
            foreach (var m in new List<Monster>(Monster.All)) if (m != null) Destroy(m.gameObject); yield return null;
            foreach (var p in PlayerController.Members) { while (p.stats.baseLevel < 20) p.stats.AddExp(p.stats.ExpToNext - p.stats.baseExp); foreach (int i in p.Kit.All) { p.skillLevels[i] = 3; HeroWeapons.Own(i); } p.RecalcEquip(); }
            yield return new WaitForSeconds(0.5f); yield return Hush();
        }

        IEnumerator KitTwoPart()
        {
            yield return KitReady(); var hero = Party.Hero; var liya = Party.Body("liya"); Vector3 c = new Vector3(-22f, 0f, 2f);
            // ── 星魂、護盾 ──
            PlayerController.Control(hero, true); hero.transform.position = c; hero.stats.hp = hero.stats.MaxHP; PlayerController.Soul = 0f; var d1 = Doll(c + Vector3.right * 1.8f); yield return null;
            HitFrom.Hit(hero, d1, 5, false); Check(PlayerController.Soul > 0f, "打中敵人會累積星魂（" + PlayerController.Soul.ToString("0.#") + "）");
            float s0 = hero.AtkSpeed; hero.UsePower(); Check(hero.AwakeLeft <= 0f, "星魂沒滿不能覺醒"); PlayerController.Soul = 100f; hero.UsePower(); yield return new WaitForSeconds(0.2f); Check(hero.AwakeLeft > 14f && hero.AtkSpeed > s0 + 0.2f, "星魂滿了按 C：覺醒 15 秒，攻擊變快");
            PlayerController.Soul = 30f; hero.ResetCooldown((int)SkillId.StarShield); hero.UseSkill((int)SkillId.StarShield); yield return new WaitForSeconds(0.3f); float part0 = hero.ShieldPart; int hp0 = hero.stats.hp; hero.TakeDamage(5); Check(part0 > 0.2f && hero.stats.hp == hp0 && hero.ShieldPart < part0, "星魂護盾擋得住攻擊，HP 沒有少（擋 " + (part0 * 100f).ToString("0") + "%）");
            Destroy(d1.gameObject);

            // ── 莉雅：白星、黑星、治療、復活 ──
            PlayerController.Control(liya, true); hero.enabled = false; liya.transform.position = c; hero.transform.position = c + Vector3.back * 2f; if (liya.DarkStar) { yield return new WaitForSeconds(1.5f); liya.UsePower(); yield return new WaitForSeconds(1.5f); }
            bool star = liya.DarkStar; yield return new WaitForSeconds(1.3f); liya.UsePower(); Check(liya.DarkStar != star, "按 C 換成黑星"); yield return new WaitForSeconds(1.5f); liya.UsePower(); Check(liya.DarkStar == star, "再按一次換回白星");
            foreach (var h in new[] { SkillId.Heal, SkillId.Sanctuary, SkillId.PurifyRain })
            {
                var m = Doll(c + Vector3.right * 4f); hero.stats.hp = hero.stats.MaxHP / 4; liya.stats.hp = liya.stats.MaxHP; int b0 = hero.stats.hp; liya.stats.sp = 9999; liya.ResetCooldown((int)h); liya.UseSkill((int)h); yield return new WaitForSeconds(2.4f); Check(hero.stats.hp > b0, SkillDatabase.Get((int)h).name + "治得到夥伴（+" + (hero.stats.hp - b0) + "）"); Destroy(m.gameObject);
            }
            hero.enabled = true; liya.ResetCooldown((int)SkillId.GuardLight); liya.UseSkill((int)SkillId.GuardLight); yield return new WaitForSeconds(0.5f); Check(hero.ShieldPart > 0f && liya.ShieldPart > 0f, "月光屏障：大家都有護盾");
            for (int n = 0; n < 2; n++)
            {
                hero.DropShieldForTest(); hero.TakeDamage(999999); yield return new WaitForSeconds(0.4f); bool down = hero.IsDead; int i = (int)(n == 0 ? SkillId.Revive : SkillId.StarPrayer); liya.stats.sp = 9999; liya.ResetCooldown(i); PlayerController.UltCharge = 1f; liya.UseSkill(i); yield return new WaitForSeconds(2.2f);
                Check(down && !hero.IsDead && hero.stats.hp > hero.stats.MaxHP / 3, SkillDatabase.Get(i).name + "：倒下的艾倫站起來了（" + hero.stats.hp + "／" + hero.stats.MaxHP + "）");
            }

            // ── 夥伴自己打：會用自己的招式 ──
            PlayerController.Control(hero, true); hero.transform.position = c; liya.transform.position = c + Vector3.back * 2f; foreach (int i in liya.Kit.All) liya.ResetCooldown(i); hero.stats.hp = hero.stats.MaxHP / 3; var foe = Doll(c + Vector3.right * 5f); foe.Aggro(); var used = new HashSet<int>(); float u = 0f;
            while (u < 14f) { u += Time.deltaTime; if (u < 5f) hero.stats.hp = Mathf.Min(hero.stats.hp, hero.stats.MaxHP / 3); liya.stats.sp = 9999; foreach (int i in liya.Kit.All) if (liya.SkillCooldown(i) > 0f) used.Add(i); yield return null; }
            string how = ""; foreach (int i in used) how += SkillDatabase.Get(i).name + " "; Check(used.Count >= 3 && used.Contains((int)SkillId.Heal), "莉雅自己打的時候會治療也會攻擊：" + how); if (foe != null) Destroy(foe.gameObject);
        }

        static bool Sup(PlayerController p) { return p.InSuper; }

        IEnumerator LearnPart()
        {
            // 走到「路」以前，等級夠也學不到
            Ready(8); StoryMode.Now = StoryMode.Step.Bridge; while (P.stats.baseLevel < 16) P.stats.AddExp(P.stats.ExpToNext - P.stats.baseExp); Party.Join("liya"); yield return new WaitForSeconds(0.3f); yield return Hush();
            Check(StorySkills.Due(LearnAt.Sleep) == null && StorySkills.Due(LearnAt.Fire) == null && StorySkills.Due(LearnAt.Fight) == null, "手上還沒有印記：16 等也想不起後面的招式");
            StoryMode.Now = StoryMode.Step.Road; foreach (var k in new[] { "road", "mark", "bridge", "fallen", "moons", "lantern" }) StoryGuide.Played.Add(k); yield return Hush(); P.stats.baseLevel = 8;
            Check(StorySkills.Due(LearnAt.Sleep) == null, "劇情到了，等級不夠也不行"); P.stats.baseLevel = 9; Check(StorySkills.Due(LearnAt.Sleep) != null && StorySkills.Due(LearnAt.Sleep).skill == SkillId.HuangLongKen, "9 等：睡覺會夢到黃龍劍");
            StoryTown.Now.StartCoroutine(StoryTown.Now.Sleep()); yield return new WaitForSecondsRealtime(1.6f); yield return Hush(); yield return new WaitForSecondsRealtime(1.2f); yield return Hush(); Check(Lv(SkillId.HuangLongKen) == 1 && Lv(SkillId.Omnislash) == 0, "夢裡學會黃龍劍，超究武神斬還沒有");
            P.stats.baseLevel = 10; Check(StorySkills.Due(LearnAt.Fight) != null && StorySkills.Due(LearnAt.Fight).skill == SkillId.BunshinKen, "10 等：打鬥以後想起分身劍"); P.skillLevels[(int)SkillId.BunshinKen] = 1;
            P.stats.baseLevel = 11; Check(StoryPace.Target >= 11 && StorySkills.Due(LearnAt.Sleep) != null && StorySkills.Due(LearnAt.Sleep).skill == SkillId.Omnislash, "11 等：夢到超究武神斬；跟著劇情走就到得了，不用刷怪"); P.skillLevels[(int)SkillId.Omnislash] = 1;
            P.stats.baseLevel = 15; Check(StorySkills.Due(LearnAt.Fire) != null && StorySkills.Due(LearnAt.Fire).skill == SkillId.StarBurst, "15 等：營火旁邊想起終焉星爆");
            // 莉雅自己想起來
            var liya = Party.Body("liya"); liya.stats.baseLevel = 6; int n0 = Count(liya); yield return new WaitForSeconds(1f); Check(Count(liya) == n0, "莉雅等級不夠的時候不會想起新招"); liya.stats.baseLevel = 7; float t = 0f; while (Count(liya) == n0 && t < 40f) { t += Time.unscaledDeltaTime; yield return null; } Check(Count(liya) == n0 + 1 && liya.skillLevels[(int)SkillId.PurifyRain] == 1, "7 等：莉雅想起神聖淨化，一次只想起一招");

            // 商店：故事走到哪裡才拿得出來，買過就沒有
            StoryMode.Now = StoryMode.Step.Morning; Check(StoryShop.Stock("bern").Length == 0, "傍晚以前伯恩還沒把劍拿出來"); StoryMode.Now = StoryMode.Step.Evening; Check(StoryShop.Stock("bern").Length == 2, "傍晚：艾倫和莉雅各一把"); StoryMode.Now = StoryMode.Step.Road; Check(StoryShop.Stock("bern").Length == 4, "印記以後又多兩把");
            P.stats.coins = 5000; var d = ItemDatabase.Get("al_sword_2"); Check(StoryShop.TryBuy(d, P) && System.Array.IndexOf(StoryShop.Stock("bern"), "al_sword_2") < 0 && StoryShop.Sell(d) == 0, "買了就不會再賣第二把，專屬武器也不能賣掉");

            // 舊存檔：以前的劍換成自己的劍，療癒換成星魂護盾
            var old = SaveSystem.Capture(P); old = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(old)); old.stats.baseLevel = 30; old.inventory.weaponId = "sword_09"; old.inventory.items.RemoveAll(x => x.id.StartsWith("al_")); old.story.masterId = null; old.story.masterHit = null; old.story.lent = null; old.skillLevels[(int)SkillId.Heal] = 2; old.skillLevels[(int)SkillId.StarShield] = 0; System.Array.Resize(ref old.skillLevels, 38);
            P.ApplySave(old); yield return new WaitForSeconds(0.4f); Check(P.inventory.weaponId.StartsWith("al_sword") && Lv(SkillId.Heal) == 0 && Lv(SkillId.StarShield) == 2, "以前的存檔：手上換成" + ItemDatabase.Get(P.inventory.weaponId).name + "，療癒變成星魂護盾");
            Check(P.inventory.Count("sword_09") >= 1, "以前的劍收進背包，可以賣掉");
        }

        static int Count(PlayerController p) { int n = 0; foreach (int i in p.Kit.All) if (p.skillLevels[i] > 0) n++; return n; }
    }
}
