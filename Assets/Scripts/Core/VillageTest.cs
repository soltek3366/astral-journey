using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（第 28 批新故事）：-villagetest 後面接要測哪一段，配合 -map starfall。全程不寫存檔。
    /// map = 地圖、門、路口；folk = 村民整天走動；story = 跑腿、商店、存檔；skill = 招式、等級、引導（第 30 批）；dream = 開場的夢；party = 夥伴隊伍、fest = 星辰祭到石橋（第 31 批，FestTest.cs）
    /// </summary>
    public partial class VillageTest : MonoBehaviour
    {
        static string part;
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-villagetest");
            if (i < 0) return;
            part = i + 1 < a.Length ? a[i + 1] : "map";
            SaveSystem.Disabled = true;
            StageStory.Off = part != "dream";
            var go = new GameObject("[VillageTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<VillageTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 星落村" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(2f);
            PlayerController.ClearStorySlots();
            Check(StoryMode.On && MapRegistry.Current.id == StoryScene.Village, "新故事從星落村開始");
            if (part == "map") yield return MapPart();
            else if (part == "folk") yield return FolkPart();
            else if (part == "story") yield return StoryPart();
            else if (part == "skill") yield return SkillPart();
            else if (part == "party") yield return PartyPart();
            else if (part == "kit") yield return KitPart();
            else if (part == "kit2") yield return KitTwoPart();
            else if (part == "learn") yield return LearnPart();
            else if (part == "fest1") yield return FestOne();
            else if (part == "fest2") yield return FestTwo();
            else if (part == "fest3") yield return FestThree(7);
            else if (part == "fest4") yield return FestThree(30);
            else yield return DreamPart();
            Debug.Log("[Test] 測試完成（" + part + "）：通過 " + pass + "、失敗 " + fail);
        }

        // ───────────────────────── 地圖 ─────────────────────────

        /// <summary>從 from 開始走得到哪些格子（每格 0.5 公尺）</summary>
        static HashSet<Vector2Int> Reach(Vector3 from)
        {
            var seen = new HashSet<Vector2Int>(); var q = new Queue<Vector2Int>();
            var s = Cell(from); seen.Add(s); q.Enqueue(s);
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = new Vector2Int(c.x + dx[i], c.y + dz[i]);
                    if (seen.Contains(n) || Mathf.Abs(n.x) > 118 || Mathf.Abs(n.y) > 118 || Obstacles.Blocked(new Vector3(n.x * 0.5f, 0f, n.y * 0.5f))) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
            return seen;
        }

        static Vector2Int Cell(Vector3 p) { return new Vector2Int(Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.z * 2f)); }
        static bool Can(HashSet<Vector2Int> r, float x, float z)
        {
            var c = Cell(new Vector3(x, 0f, z));
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (r.Contains(new Vector2Int(c.x + i, c.y + k))) return true;
            return false;
        }

        void CheckMap()
        {
            string m = MapRegistry.Current.name;
            var r = Reach(P.transform.position);
            string bad = "";
            foreach (var d in Rooms.Doors) if (!Can(r, d.at.x, d.at.z)) bad += d.name + d.at + " ";
            Check(bad == "", m + "：每一扇門都走得到（" + Rooms.Doors.Count + " 扇）" + bad);
            bad = "";
            foreach (var e in StoryScene.Edges) if (e.map == MapRegistry.Current.id && !Can(r, e.at.x - Mathf.Sign(e.at.x) * 2.5f, e.at.z)) bad += e.sign + " ";
            Check(bad == "", m + "：每一個路口都走得到" + bad);
            bad = "";
            foreach (var v in Villager.All)
                foreach (DayPart part in System.Enum.GetValues(typeof(DayPart)))
                {
                    var plan = v.who.Plan(part); if (plan == null) continue;
                    foreach (var a in plan)
                    {
                        if (Obstacles.Blocked(new Vector3(a.x, 0f, a.z), 0.35f)) bad += v.who.name + "站的地方被擋住 " + part + "(" + a.x + "," + a.z + ") ";
                        else if (!Can(r, a.x, a.z)) bad += v.who.name + "走不到 " + part + "(" + a.x + "," + a.z + ") ";
                    }
                }
            Check(bad == "", m + "：村民要去的每個地方都走得到" + bad);
            bad = "";
            foreach (var s in FindObjectsByType<ChapterSpot>()) if (s.GetComponent<Villager>() == null) { bool ok = false; for (float a = 0f; a < 6.3f; a += 0.5f) if (Can(r, s.transform.position.x + Mathf.Cos(a) * 1.6f, s.transform.position.z + Mathf.Sin(a) * 1.6f)) ok = true; if (!ok) bad += s.hint + " "; }
            Check(bad == "", m + "：路牌、小祠、營火旁邊都站得到" + bad);
            Check(FindObjectsByType<MapPortal>().Length == 0, m + "：沒有傳送門");
        }

        IEnumerator MapPart()
        {
            CheckMap();
            Check(Monster.All.Count == 0, "村子裡沒有怪物（" + Monster.All.Count + "）");
            // 每一扇門都進得去、出得來，回到同一個門口
            var kinds = new HashSet<string>();
            foreach (var d in new List<Rooms.Door>(Rooms.Doors))
            {
                P.transform.position = d.at; yield return null;
                Rooms.Enter(d); while (Rooms.Busy) yield return null;
                bool inside = Rooms.Here(P.transform.position), stand = !Rooms.Blocked(P.transform.position, 0.3f);
                yield return new WaitForSeconds(0.2f);
                Rooms.Leave(); while (Rooms.Busy) yield return null;
                Check(inside && stand && Flat(P.transform.position - d.at) < 7f && !Obstacles.Blocked(P.transform.position), "進出「" + d.name + "」");
                if (d.kind != null) kinds.Add(d.kind);
            }
            foreach (var k in new[] { "weapon", "armor", "item", "inn", "chief", "home" }) Check(kinds.Contains(k), "有這種房子：" + k);
            yield return new WaitForSeconds(0.5f);
            // 走到東邊的路口 → 小徑；再走回來
            var e = StoryScene.Edges[0];
            P.transform.position = e.at + new Vector3(-9f, 0f, 0f); yield return new WaitForSeconds(0.4f);
            Check(MapRegistry.Current.id == StoryScene.Village && !MapTravel.Busy, "離路口還遠的時候不會換地圖");
            P.transform.position = e.at + new Vector3(-3f, 0f, 0f); yield return WaitMap(StoryScene.Trail);
            Check(MapRegistry.Current.id == StoryScene.Trail && Flat(P.transform.position - e.arrive) < 1.5f, "走到村口就到了村外小徑 " + P.transform.position);
            Check(Vector3.Dot(P.transform.forward, Vector3.right) > 0.9f, "到了以後面向東邊");
            CheckMap();
            Check(Monster.All.Count > 0, "小徑上有怪物（" + Monster.All.Count + "）");
            int near = 0; foreach (var m in Monster.All) if (Flat(m.transform.position - P.transform.position) < 9f) near++;
            Check(near == 0, "剛到小徑的時候旁邊沒有怪物");
            Check(Villager.Of("shepherd") != null || Villager.All.Count == 1, "小徑上有牧羊少年");
            P.transform.position = StoryScene.Edges[2].at + new Vector3(-3f, 0f, 0f); yield return new WaitForSeconds(1.5f);
            Check(MapRegistry.Current.id == StoryScene.Trail && !MapTravel.Busy, "迷霧森林還不能進去");
            P.transform.position = StoryScene.Edges[1].at + new Vector3(3f, 0f, 0f); yield return WaitMap(StoryScene.Village);
            Check(MapRegistry.Current.id == StoryScene.Village && Flat(P.transform.position - StoryScene.Edges[1].arrive) < 1.5f, "走回來就是星落村 " + P.transform.position);
        }

        static IEnumerator WaitMap(string id)
        {
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 20f && (MapRegistry.Current.id != id || MapTravel.Busy)) yield return null;
            yield return new WaitForSeconds(0.6f);
        }

        // ───────────────────────── 村民 ─────────────────────────

        IEnumerator FolkPart()
        {
            Check(Villager.All.Count == StoryFolk.All.Length && StoryFolk.All.Length >= 12, "村民有 " + Villager.All.Count + " 個");
            P.transform.position = new Vector3(48f, 0f, 30f);      // 站遠一點，不打擾他們
            foreach (var hour in new[] { 10f, 17.5f, 21f })
            {
                DayCycle.Hour = hour; yield return null; yield return null;
                var from = new Dictionary<Villager, float>(); var hit = new HashSet<string>(); var touch = new HashSet<string>(); float best = 0f;
                foreach (var v in Villager.All) from[v] = v.Walked;
                Time.timeScale = 4f; int movers = 0;
                for (float t = 0f; t < 60f; t += Time.deltaTime)
                {
                    DayCycle.Hour = hour; int now = 0;
                    foreach (var v in Villager.All)
                    {
                        if (v.Inside) continue;
                        if (v.Moving) now++;
                        if (Obstacles.Blocked(v.transform.position, 0.25f)) hit.Add(v.who.name + v.transform.position);
                        foreach (var o in Villager.All) if (o != v && !o.Inside && Flat(o.transform.position - v.transform.position) < 0.45f) touch.Add(v.who.name + "和" + o.who.name);
                    }
                    movers = Mathf.Max(movers, now);
                    yield return null;
                }
                Time.timeScale = 1f;
                string part = StoryTown.Part + "：", still = ""; int outside = 0;
                foreach (var v in Villager.All) { var plan = v.who.Plan(StoryTown.Part); if (plan == null || v.Inside) continue; outside++; float w = v.Walked - from[v]; best = Mathf.Max(best, w); float need = 0f; for (int i = 0; i + 1 < plan.Length; i++) need += Mathf.Abs(plan[i].x - plan[i + 1].x) + Mathf.Abs(plan[i].z - plan[i + 1].z); if (need > 1.5f && w < 1f) still += v.who.name + " "; }
                Check(still == "", part + "外面 " + outside + " 個人都有走動，最多走 " + best.ToString("0") + " 公尺 " + still);
                Check(outside >= 6 && movers >= 2, part + "同時有 " + movers + " 個人在走");
                Check(hit.Count == 0, part + "沒有人走進房子、攤位裡 " + string.Join(" ", new List<string>(hit).ToArray()));
                Check(touch.Count == 0, part + "沒有人疊在一起 " + string.Join(" ", new List<string>(touch).ToArray()));
            }
            // 深夜：大家回家
            DayCycle.Hour = 1f; yield return null; yield return null; int home = 0; foreach (var v in Villager.All) if (v.Inside) home++;
            Check(home >= Villager.All.Count - 2, "深夜大部分的人都回家了（" + home + "）");
            DayCycle.Hour = 10f; yield return null; yield return null;
            // 走近會停下來看你，你也走不進他身體裡
            var kid = Villager.Of("mugi"); if (kid == null || kid.Inside) foreach (var v in Villager.All) if (!v.Inside) kid = v;
            P.transform.position = kid.transform.position + new Vector3(0f, 0f, -1.5f); P.transform.rotation = Quaternion.identity;
            float w0 = kid.Walked;
            for (int i = 0; i < 90; i++) { P.transform.rotation = Quaternion.LookRotation(kid.transform.position - P.transform.position); yield return null; }
            Check(kid.Walked - w0 < 0.6f && Vector3.Dot(kid.transform.forward, (P.transform.position - kid.transform.position).normalized) > 0.8f, kid.who.name + "會停下來看你");
            Check(Flat(Villager.Bump(kid.transform.position + new Vector3(0.1f, 0f, 0f)) - kid.transform.position) > 0.8f, "不會跟村民疊在一起");
        }

        // ───────────────────────── 劇情、商店、存檔 ─────────────────────────

        /// <summary>跟這個人說話，一路按到說完；pick = 有選項的時候選第幾個</summary>
        IEnumerator Chat(string id, int pick = 1)
        {
            StoryTown.TalkTo(StoryFolk.Get(id), Villager.Of(id));
            yield return null; yield return null;
            float t = Time.realtimeSinceStartup;
            while (StageStory.Active && Time.realtimeSinceStartup - t < 30f)
            {
                if (StageStory.Options != null) StageStory.Pick(pick); else StageStory.Next();
                yield return null;
            }
            yield return Hush(pick);
        }

        /// <summary>後面接著的對話（拿到書、回憶、接戲）也按完，安靜 0.4 秒才算結束</summary>
        IEnumerator Hush(int pick = 1)
        {
            float quiet = 0f, t = Time.realtimeSinceStartup;
            while (quiet < 0.4f && Time.realtimeSinceStartup - t < 30f)
            {
                if (!StageStory.Active) quiet = StoryGuide.Pending ? 0f : quiet + Time.unscaledDeltaTime;
                else { quiet = 0f; if (StageStory.Options != null) StageStory.Pick(pick); else StageStory.Next(); }
                yield return null;
            }
        }

        // ───────────────────────── 招式跟著劇情學、等級跟著劇情、引導（第 30 批） ─────────────────────────

        static int Lv(SkillId s) { return P.skillLevels[(int)s]; }
        static int Known { get { int n = 0; for (int i = 0; i < P.skillLevels.Length; i++) if (JobDatabase.Allows(0, i) && P.skillLevels[i] > 0 && !HeroWeapons.Lent(i)) n++; return n; } }

        /// <summary>引導指的地方對不對：離 to 不超過 r 公尺</summary>
        void Guide(string words, Vector3 to, float r, string what)
        {
            Vector3 at; string label; var t = StoryGuide.Current; bool ok = StoryGuide.Where(t, out at, out label);
            Check(ok && t.text.Contains(words) && Flat(at - to) < r, "引導：" + what + "　「" + t.text + "」→ " + label + " " + at.ToString("0"));
        }

        static Vector3 Spot(string id) { var v = Villager.Of(id); return v.Inside ? v.who.door : v.transform.position; }

        IEnumerator SkillPart()
        {
            DayCycle.Hour = 9f;
            Check(Known == 0 && P.stats.baseLevel == 1, "一開始什麼招式都不會，1 等");
            Check(!P.UseSlot(0, Vector3.zero) && !P.LevelUpSkill((int)SkillId.HeavySlash), "沒學會的招式放不出來，也不能用技能點買");
            Guide("瑪莎", Spot("martha"), 1f, "先去找瑪莎婆婆");
            yield return Chat("martha");
            Check(P.stats.baseLevel == 2, "劇情往前走就升等，沒有打怪也 2 等（" + P.stats.baseLevel + "）");
            Guide("0／3", Spot(StoryGuide.Current.who), 1f, "三間店先指最近的那一間");
            Rooms.Door shop = null; foreach (var d in Rooms.Doors) if (d.kind == "inn") shop = d;
            Rooms.Enter(shop); yield return null; while (Rooms.Busy) yield return null;
            Guide("0／3", Rooms.ExitAt, 1f, "走錯房子的時候指出口"); Rooms.Leave(); yield return null; while (Rooms.Busy) yield return null;

            // 書：拿到就翻開
            yield return Chat("bern");
            Check(Lv(SkillId.HeavySlash) == 1 && Known == 1 && PlayerController.SlotSkill(0) == (int)SkillId.HeavySlash && P.inventory.Count("book_bern") == 1, "讀伯恩的劍譜學會破甲重擊，自動放進 Q，只學會這一招");
            Check(P.inventory.weaponId == "al_sword_1" && Lv(SkillId.GaleSlash) == 1 && HeroWeapons.Lent((int)SkillId.GaleSlash) && PlayerController.SlotSkill(1) == (int)SkillId.GaleSlash, "拿著旅人之劍就能用疾風斬，放在 E");
            yield return Chat("shira"); yield return Chat("amo");
            Check(P.stats.baseLevel == 2 && P.inventory.Count("book_martha") == 0, "手記還沒拿到");
            // 書：先收進背包
            yield return Chat("martha", 2);
            Check(P.inventory.Count("book_martha") == 1 && Lv(SkillId.StarShield) == 0 && P.stats.baseLevel == 3, "把東西交回去：3 等，拿到手記先收著");
            Check(StoryGuide.Current.text.Contains("月見草手記"), "引導：提醒翻開手記");
            P.stats.baseLevel = 2; StorySkills.Read("book_martha"); yield return Hush(); Check(Lv(SkillId.StarShield) == 0, "等級不夠讀不懂");
            P.stats.baseLevel = 3; StorySkills.Read("book_martha"); yield return Hush(); Check(Lv(SkillId.StarShield) == 1 && PlayerController.SlotSkill(3) == (int)SkillId.StarShield, "3 等讀懂了，星魂護盾放進 R");
            StorySkills.Read("book_martha"); yield return Hush(); Check(Lv(SkillId.StarShield) == 1, "再讀一次只是再看一次");

            // 打鬥之後的回憶：劇情沒到不會出現
            P.stats.baseLevel = 30; for (int i = 0; i < 5; i++) StorySkills.Killed(); yield return new WaitForSeconds(0.5f);
            Check(StorySkills.Due(LearnAt.Fight) == null && StorySkills.Due(LearnAt.Sleep) == null && StorySkills.Due(LearnAt.Fire) == null && Known == 2, "30 等也不會一次學完：劇情還沒走到");
            P.stats.baseLevel = 3; P.stats.baseExp = 0;
            Guide("問問大家", Spot(StoryGuide.Current.who), 1f, "去問還沒說過話的人"); yield return Hush();
            Check(StoryGuide.Played.Contains("talk") && !StoryGuide.Pending, "引導：走到新的一段，接一小段戲說出要做什麼，只演一次");
            string next = StoryFolk.Get(StoryGuide.Current.who).name, rumor = StoryGuide.Rumor(StoryFolk.Get("bern"));
            Check(rumor != null && rumor.StartsWith("伯恩|") && rumor.Contains(next) && StoryGuide.Rumor(StoryFolk.Get(StoryGuide.Current.who)) == null, "引導：再跟村民說話會提到「" + rumor + "」；正要找的人不說");
            string heard = ""; StoryTown.TalkTo(StoryFolk.Get("bern"), Villager.Of("bern")); yield return null; float until = Time.realtimeSinceStartup + 15f;
            while (StageStory.Active && Time.realtimeSinceStartup < until) { heard += StageStory.Full + " "; if (StageStory.Options != null) StageStory.Pick(2); else StageStory.Next(); yield return null; }
            Check(heard.Contains(next), "引導：跟伯恩說話真的聽得到這一句"); yield return Hush();
            for (int i = 0; i < 14 && StoryMode.Greeted < StoryFolk.All.Length; i++) yield return Chat(StoryGuide.Current.who);
            Check(StoryMode.Greeted == StoryFolk.All.Length && P.stats.baseLevel == 4, "跟著引導跟 12 個人都說過話：4 等（" + P.stats.baseLevel + "）");
            Guide("小徑", new Vector3(58f, 0f, 2f), 2f, "指東邊的村口");

            MapTravel.Go(StoryScene.Trail, new Vector3(-50f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return new WaitForSeconds(0.5f);
            Guide("小徑", Spot("shepherd"), 1f, "到了小徑指牧羊少年");
            yield return Chat("shepherd");
            Vector3 foe; string name; Check(StoryGuide.Where(StoryGuide.Current, out foe, out name) && name.Contains("魔物"), "引導：指最近的魔物");
            long exp = P.stats.baseExp; Monster one = null; foreach (var m in Monster.All) if (m != null && m.data.id == "meadow_rabbit") one = m;
            P.OnMonsterKilled(one); Check(P.stats.baseExp - exp == one.data.exp, "等級剛好的時候經驗照原本（" + (P.stats.baseExp - exp) + "）");
            P.OnMonsterKilled(one); P.OnMonsterKilled(one);
            foreach (var m in new List<Monster>(Monster.All)) if (m != null) Destroy(m.gameObject);
            yield return new WaitForSeconds(0.5f); yield return Hush();
            Check(Lv(SkillId.CrescentWave) == 1 && Known == 3 && P.stats.baseLevel == 5, "打倒 3 隻以後想起劍氣波，5 等（" + P.stats.baseLevel + "）");
            StoryTown.Rest(); yield return Hush(); Check(Lv(SkillId.FlameBurst) == 0, "順序還沒到，營火旁邊不會想起來");

            MapTravel.Go(StoryScene.Village, new Vector3(50f, 0f, 2f)); yield return WaitMap(StoryScene.Village); yield return new WaitForSeconds(0.5f);
            Guide("旅店", StoryScene.InnDoor, 3f, "回旅店");
            StoryTown.Now.StartCoroutine(StoryTown.Now.Sleep()); yield return new WaitForSecondsRealtime(1.6f); yield return Hush(); yield return new WaitForSecondsRealtime(1.2f); yield return Hush();
            Check(Lv(SkillId.SkyRend) == 1 && Known == 4 && P.stats.baseLevel == 6 && !StoryTown.Dark, "在夢裡想起天裂斬，6 等（" + P.stats.baseLevel + "）");
            Guide("營火", new Vector3(58f, 0f, 2f), 2f, "營火在小徑，先指村口");
            MapTravel.Go(StoryScene.Trail, new Vector3(-50f, 0f, 2f)); yield return WaitMap(StoryScene.Trail); yield return new WaitForSeconds(0.5f);
            Guide("營火", new Vector3(13f, 0f, -2.8f), 1f, "指營火"); StoryTown.Rest(); yield return null; yield return Hush();
            Check(Lv(SkillId.FlameBurst) == 1 && Known == 5, "在營火旁邊想起炎爆斬，現在會 5 招");
            Check(StoryPace.Rate(StoryPace.Target - 1) > 1f && StoryPace.Rate(StoryPace.Target) == 1f && StoryPace.Rate(StoryPace.Target + 1) < 0.5f && StoryPace.Rate(StoryPace.Target + 5) <= 0.1f, "落後時經驗多，超前後很少：刷怪練不上去");

            // 存檔再讀；第 30 批以前的存檔
            string json = JsonUtility.ToJson(SaveSystem.Capture(P)); StoryMode.NewHero(P); Check(Known == 0 && StorySkills.Books.Count == 0, "開新的旅程，招式和書都重來");
            P.ApplySave(JsonUtility.FromJson<SaveData>(json)); yield return new WaitForSeconds(0.4f); Check(Known == 5 && StorySkills.Books.Count == 2 && !StageStory.Active, "讀檔以後招式和書都在，不會再拿一次");
            Check(StoryGuide.Played.Contains("talk") && StoryGuide.Played.Contains("trail") && StoryGuide.Played.Contains("inn") && StoryGuide.Played.Contains("fire") && !StoryGuide.Pending, "讀檔以後，演過的接戲不會再演（" + StoryGuide.Played.Count + " 段）");
            var far = StoryGuide.SoFar(); Check(far.Count == 4 && far[3].Contains("營火"), "前情提要寫最近的四件事，最後一件是營火"); Check(!StoryGuide.Recap, "走到別張地圖不會跳出前情提要");
            StoryGuide.ShowRecap(); Check(StoryGuide.Recap, "讀檔會先看前情提要"); StoryGuide.Recap = false;
            var old = JsonUtility.FromJson<SaveData>(json); old.story.taught = 0; old.story.books = null; old.skillLevels[0] = 4; old.stats.skillPoints = 2; old.inventory.Remove("book_bern", 1); old.inventory.Remove("book_martha", 1);
            P.ApplySave(old); Check(Known == 0 && P.stats.skillPoints == 5, "舊存檔：招式從頭學，用掉的技能點還給你");
            yield return new WaitForSeconds(0.3f); yield return Hush(); Check(Known == 2 && P.inventory.Count("book_bern") == 1 && P.inventory.Count("book_martha") == 1, "舊存檔：錯過的兩本書會補給你（" + Known + "）");
        }

        IEnumerator StoryPart()
        {
            DayCycle.Hour = 9f;
            Check(P.stats.charName == StoryMode.Hero && P.stats.coins == 200 && P.PotionCount == 5, "艾倫：200 金幣、5 瓶紅色藥水");
            Check(StoryMode.Now == StoryMode.Step.Morning && StoryMode.Goal.Contains("瑪莎"), "一開始要去找瑪莎婆婆");
            // 每個人每個時段都有話說，頭像也都在
            string bad = "";
            foreach (var f in StoryFolk.All)
            {
                if (Resources.Load<Texture2D>("Portraits/" + f.face) == null) bad += f.name + "沒有頭像 ";
                foreach (DayPart d in System.Enum.GetValues(typeof(DayPart))) if (f.Lines(d) == null || f.Lines(d).Length == 0) bad += f.name + "沒有話 " + d + " ";
                if (string.IsNullOrEmpty(f.note)) bad += f.name + "沒有日記 ";
            }
            Check(bad == "", "每個村民都有頭像、台詞、日記 " + bad);
            yield return Chat("martha"); Check(StoryMode.Now == StoryMode.Step.Errands, "瑪莎婆婆請你去拿三樣東西");
            yield return Chat("bern"); Check(StoryMode.Has(1) && P.inventory.weaponId == "al_sword_1" && !GameUI.StoryShopOpen, "伯恩給了釘子和旅人之劍，直接拿在手上");
            yield return Chat("shira"); Check(StoryMode.Has(2), "防具店拿到彩布");
            yield return Chat("amo"); Check(StoryMode.Has(4) && StoryMode.Now == StoryMode.Step.Return, "道具店拿到燈籠紙，三樣齊了");
            yield return Chat("martha"); Check(StoryMode.Now == StoryMode.Step.Evening, "拿回去給婆婆");
            int diary = StoryMode.Diary.Count; yield return Chat("martha"); Check(StoryMode.Diary.Count == diary, "同一件事不會在日記裡寫兩次");

            // ── 商店 ──
            yield return Chat("bern", 1); Check(GameUI.StoryShopOpen, "再跟伯恩說話，選「看看東西」就打開武器店");
            GameUI.Instance.ShowForTest(0); yield return null;
            foreach (var id in new[] { "bern", "shira", "amo" })
            {
                var stock = StoryShop.Stock(id); bad = "";
                foreach (var it in stock) { var d = ItemDatabase.Get(it); if (d == null) bad += it + " "; else if (StoryShop.Sell(d) >= StoryShop.Buy(d)) bad += d.name + "賣比買貴 "; }
                Check(stock.Length >= (id == "bern" ? 1 : 5) && bad == "", StoryFolk.Get(id).name + "的店賣 " + stock.Length + " 樣 " + bad);
            }
            P.stats.coins = 100; var red = ItemDatabase.Get("red_potion"); int n = P.inventory.Count("red_potion"), cost = StoryShop.Buy(red);
            Check(StoryShop.TryBuy(red, P) && P.stats.coins == 100 - cost && P.inventory.Count("red_potion") == n + 1, "買一瓶紅色藥水花 " + cost);
            Check(StoryShop.TrySell(red, P, 1) && P.inventory.Count("red_potion") == n && P.stats.coins == 100 - cost + StoryShop.Sell(red), "賣掉一瓶");
            P.stats.coins = 0; Check(!StoryShop.TryBuy(red, P) && P.inventory.Count("red_potion") == n && P.stats.coins == 0, "沒有錢就買不到");

            // ── 村子裡不能拔劍 ──
            float sp = P.stats.sp; P.UseSkill(PlayerController.SlotQ); yield return new WaitForSeconds(0.4f); Check(P.stats.sp == sp && StoryMode.Sheathed(), "村子裡不會放出技能");

            // ── 旅店 ──
            P.stats.hp = 1; yield return Chat("ada", 1); yield return Chat("ada", 1); yield return new WaitForSecondsRealtime(4f);
            Check(P.stats.hp == P.stats.MaxHP && StoryTown.Part == DayPart.Dusk, "在旅店睡到傍晚，體力補滿（" + DayCycle.Hour.ToString("0.0") + " 點）");

            // ── 存檔再讀回來 ──
            P.stats.coins = 777; StoryMode.Seen.Add(StoryScene.Trail);
            string json = JsonUtility.ToJson(SaveSystem.Capture(P)); int met = StoryMode.Met.Count, notes = StoryMode.Diary.Count;
            StoryMode.NewHero(P); Check(StoryMode.Now == StoryMode.Step.Dream && StoryMode.Diary.Count == 0, "開新的旅程會全部重來");
            P.ApplySave(JsonUtility.FromJson<SaveData>(json));
            Check(StoryMode.Now == StoryMode.Step.Evening && StoryMode.Errands == 7 && StoryMode.Met.Count == met && StoryMode.Diary.Count == notes && StoryMode.Seen.Contains(StoryScene.Trail) && P.stats.coins == 777, "讀檔以後進度、日記、走過的地方、錢都在");
            Check(SaveSystem.FilePath == SaveSystem.StoryPath && SaveSystem.StoryPath != SaveSystem.PathOf(true) && SaveSystem.StoryPath != SaveSystem.PathOf(false), "新故事的存檔跟舊版分開");

            // ── 倒下 ──
            MapTravel.Go(StoryScene.Trail, new Vector3(-26f, 0f, -9f)); yield return WaitMap(StoryScene.Trail);
            long exp = P.stats.baseExp; P.TakeDamage(99999); yield return new WaitForSeconds(0.5f); Check(P.IsDead, "在小徑被打倒");
            P.Respawn(); yield return WaitMap(StoryScene.Village);
            Check(!P.IsDead && MapRegistry.Current.id == StoryScene.Village && Flat(P.transform.position - StoryScene.InnDoor) < 4f && P.stats.baseExp == exp, "醒來在旅店門口，經驗沒有少 " + P.transform.position);
        }

        IEnumerator DreamPart()
        {
            float t = Time.realtimeSinceStartup; bool dark = false, bed = false; var said = new List<string>();
            while (StoryMode.Now == StoryMode.Step.Dream && Time.realtimeSinceStartup - t < 60f)
            {
                if (StoryTown.Dark) dark = true;
                if (Rooms.Here(P.transform.position)) bed = true;
                if (StageStory.Active) { if (!said.Contains(StageStory.Full)) said.Add(StageStory.Full); StageStory.Next(); }
                yield return new WaitForSeconds(0.1f);
            }
            Check(dark, "開場是全黑的夢"); Check(bed, "醒在自己家的床邊");
            Check(said.Exists(x => x.Contains("請不要再拯救我")), "夢裡有那句話"); Check(StoryMode.Now == StoryMode.Step.Morning && !StoryTown.Dark, "醒來以後可以自己走");
            Check(StoryMode.Diary.Count == 1, "日記記下第一件事");
            yield return new WaitForSeconds(1f); P.transform.position = Rooms.ExitAt; Rooms.Leave(); while (Rooms.Busy) yield return null; yield return new WaitForSeconds(0.5f);
            Check(!Rooms.Here(P.transform.position) && Flat(P.transform.position - StoryScene.HomeDoor) < 5f, "從家門走出去就是村子 " + P.transform.position);
        }
    }
}
