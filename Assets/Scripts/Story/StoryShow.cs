using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 序章後半的演出（第 31 批）：兩顆月亮、橋外的練習、燈籠和流星雨、隕石坑、石橋前的格拉姆、手上的印記。
    /// 走到該去的地方就自己開始（StoryGuide 的目標代號 = 要演哪一段）；演完才會往下一步，中途離開或倒下就重來那一段。
    /// </summary>
    public static class StoryShow
    {
        /// <summary>正在演出：玩家不能動、介面收起來</summary>
        public static bool Busy { get; private set; }
        /// <summary>這一段的打鬥還沒結束：不能走出地圖</summary>
        public static bool Fight { get; private set; }
        public static Monster Boss { get; private set; }
        /// <summary>這時候要放哪一首；null = 照平常的</summary>
        public static string Music { get; private set; }

        static readonly Vector3 Plaza = new Vector3(0f, 0f, -7f), Meet = new Vector3(-42.5f, 0f, 2f), Gate = new Vector3(-45f, 0f, 2f);
        static readonly List<Monster> foes = new List<Monster>();
        static GameObject crater; static SkyCrack crack; static Villager vera; static GameObject sleeper;
        static float edgeSaid;

        static PlayerController P { get { return PlayerController.Instance; } }
        static CameraController Cam { get { return CameraController.Instance; } }
        static StoryTown Town { get { return StoryTown.Now; } }
        static bool InTrail { get { return MapRegistry.Current.id == StoryScene.Trail; } }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        /// <summary>換了一張地圖：上一張的東西都不在了</summary>
        public static void Enter() { Busy = Fight = false; Boss = null; Music = null; foes.Clear(); crater = null; crack = null; vera = null; sleeper = null; if (Cam != null) Cam.EndShot(true); }

        /// <summary>每一幀：看場景該有什麼、該演哪一段</summary>
        public static void Tick()
        {
            if (P == null || Town == null || MapRegistry.Current == null) return;
            var now = StoryMode.Now;
            Stage(now);
            if (Busy || Fight || StageManager.Frozen || MapTravel.Busy || Rooms.Busy || StoryGuide.Pending || StoryGuide.Recap || StorySkills.Busy || P.IsDead || P.Dodging) return;
            string key = StoryGuide.Current.key; Vector3 at = P.transform.position;
            if (key == "moons" && !InTrail && Flat(at, Plaza) < 6f) Run(Moons());
            else if (key == "practice" && InTrail && vera != null && Flat(at, vera.transform.position) < 4f) Run(Practice());
            else if (key == "lantern" && !InTrail && Flat(at, Plaza) < 6f) Run(Lanterns());
            else if (key == "fallen" && InTrail && Flat(at, StorySky.CraterAt) < 8f) Run(Fallen());
            else if (key == "bridge" && InTrail && at.x < -35.5f) Run(Bridge());
            else if (key == "mark" && InTrail) Run(Mark());
            else if (key == "road" && !InTrail && !StoryGuide.Played.Contains("road")) Run(Morning());
        }

        /// <summary>這張地圖現在該有的東西：等在小徑的薇拉、隕石坑、天空的裂縫、晚上</summary>
        static void Stage(StoryMode.Step now)
        {
            bool night = now >= StoryMode.Step.Fallen && now <= StoryMode.Step.Mark;
            if (night && StoryTown.Part != DayPart.Night && StoryTown.Part != DayPart.Late) DayCycle.Hour = 20.5f;
            if (InTrail && now == StoryMode.Step.Practice && vera == null) { vera = Villager.Create(Town.transform.parent, StoryFolk.Get("vera"), StoryTown.Part); vera.Act(Meet, 270f); }
            if (!InTrail && now == StoryMode.Step.Practice) { var v = Villager.Of("vera"); if (v != null) v.gameObject.SetActive(false); }
            if (InTrail && now >= StoryMode.Step.Fallen && crater == null) { crater = StorySky.Crater(); crater.transform.SetParent(Town.transform, true); }
            if (InTrail && now == StoryMode.Step.Fallen && sleeper == null && !Busy) sleeper = Asleep();
            if (night && crack == null) { crack = StorySky.Crack(InTrail ? new Vector3(150f, 70f, 40f) : new Vector3(60f, 62f, 150f), InTrail ? new Vector3(0.25f, 0f, -0.97f) : new Vector3(0.93f, 0f, -0.37f), 24f); crack.still = true; crack.transform.SetParent(Town.transform, true); }
            else if (!night && crack != null && !Busy) { Object.Destroy(crack.gameObject); crack = null; }
        }

        /// <summary>躺在隕石坑正中間的莉雅</summary>
        static GameObject Asleep()
        {
            var root = new GameObject("LiyaAsleep").transform; root.SetParent(Town.transform, false); root.position = StorySky.CraterAt + new Vector3(-1.3f, 0.02f, 0f); root.rotation = Quaternion.Euler(0f, 90f, 0f);
            var body = CharacterModels.Spawn("hero_priest", root, CharacterModels.Height);
            if (body == null) return root.gameObject;
            var anim = body.GetComponentInChildren<MonsterAnim>(); if (anim != null) anim.Die();
            TalkPose.Attach(body, "莉雅");
            return root.gameObject;
        }

        /// <summary>打鬥中走到路口</summary>
        public static bool HoldEdge()
        {
            if (!Fight) return false;
            if (Time.unscaledTime - edgeSaid > 5f) { edgeSaid = Time.unscaledTime; GameUI.Whisper(Boss != null ? "不能讓牠過去。後面就是村子。" : "現在不能走開。"); }
            return true;
        }

        /// <summary>叫一隻怪物出來</summary>
        public static Monster Call(string id, Vector3 at, System.Action<MonsterData> tune = null)
        {
            var d = MonsterDatabase.Get(id).Copy();
            if (tune != null) tune(d);
            var go = new GameObject(d.name); go.transform.SetParent(Town.transform.parent, true);
            var m = go.AddComponent<Monster>();
            m.Init(d, null, WorldBuilder.ClampToMap(at));
            return m;
        }

        // ───────────────────────── 演出的工具 ─────────────────────────

        static void Run(IEnumerator e) { Town.StartCoroutine(Wrap(e)); }
        static IEnumerator Wrap(IEnumerator e)
        {
            Busy = true; P.StopForDoor();
            yield return e;
            if (Cam != null) Cam.EndShot();
            Busy = false;
        }

        static WaitForSeconds Sec(float t) { return new WaitForSeconds(t); }
        static IEnumerator Say(params string[] l) { yield return StageStory.Talk(l); }
        static IEnumerator Black(float to, float sec = 0.5f) { yield return Town.Curtain(to, sec); }

        /// <summary>主角和夥伴站到戲裡的位置（畫面黑著的時候）</summary>
        static void Put(PlayerController p, Vector3 at, float yaw) { if (p == null) return; p.StopForDoor(); p.transform.position = at; p.transform.rotation = Quaternion.Euler(0f, yaw, 0f); }
        static void Act(string id, float x, float z, float yaw) { var v = Villager.Of(id); if (v != null) v.Act(new Vector3(x, 0f, z), yaw); }
        static void EndActs() { foreach (var v in Villager.All) if (v.Acting) v.ActEnd(true); }
        static void Hour(float h) { DayCycle.Hour = h; foreach (var v in Villager.All) v.Snap(StoryTown.Part); }

        static void Go(StoryMode.Step to, string note)
        {
            StoryMode.Now = to; StoryMode.Note(note); StoryPace.Grow();
            SaveSystem.Save(P);
        }

        // ───────────────────────── 2　兩顆月亮 ─────────────────────────

        static IEnumerator Moons()
        {
            Music = "festival";
            yield return Black(1f);
            Hour(17.6f);
            Put(Party.Hero, new Vector3(-2.0f, 0f, -9.3f), 40f);
            Act("mugi", -1.35f, -7.0f, 160f); Act("miko", 1.35f, -7.0f, 200f); Act("toto", -5.2f, -8.0f, 80f); Act("mira", 5.0f, -8.0f, 280f); Act("martha", 2.7f, -9.2f, 315f); Act("amo", -4.0f, -9.6f, 50f); Act("sain", 6.0f, -7.4f, 265f);
            var yellow = StorySky.PaperMoon(new Vector3(-0.72f, 0.75f, -7.15f), new Color(1f, 0.86f, 0.46f)); var blue = StorySky.PaperMoon(new Vector3(0.72f, 0.75f, -7.15f), new Color(0.50f, 0.74f, 1f));
            Cam.Shot(new Vector3(0f, 2.4f, -7.9f), 15f, 11f, 0f, 0.1f, true);
            yield return Black(0f, 0.8f); yield return Sec(0.5f);
            Cam.Shot(new Vector3(0f, 2.3f, -7.6f), 11.5f, 9f, 0f, 4f);
            yield return Say("旁白|廣場中間，兩個孩子舉著紙做的月亮。一個黃色，一個藍色。", "小麥|從前從前！天上有兩顆月亮！", "米可|一顆照白天，一顆照晚上！", "小麥|不對啦！兩顆都照晚上！", "米可|……兩顆都照晚上。她們是最好的朋友。", "米可|有一天，藍色的那一顆，掉下來了。");
            var ball = blue.Find("Moon"); Vector3 a = ball.position, b = new Vector3(-1.1f, 0.44f, -8.7f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 1.15f)
            {
                float f = k < 0.5f ? k * k * 4f : 1f, roll = Mathf.Clamp01((k - 0.35f) / 0.65f);
                ball.position = new Vector3(Mathf.Lerp(a.x, b.x, roll), Mathf.Lerp(a.y, b.y, f) + Mathf.Abs(Mathf.Sin(roll * Mathf.PI * 2f)) * 0.32f * (1f - roll), Mathf.Lerp(a.z, b.z, roll));
                ball.rotation = Quaternion.Euler(-roll * 420f, 0f, 0f); yield return null;
            }
            GameAudio.Sfx("roll", 0.5f); yield return Sec(0.3f);
            yield return Say("旁白|紙月亮滾過石板，停在艾倫的腳邊。", "小麥|艾倫哥哥！月亮掉下來的時候，有沒有人去接它？", "艾倫|那我去接。", "米可|會被壓扁啦。");
            Cam.Shot(new Vector3(0.6f, 2.2f, -8.6f), 11f, 8f, -12f, 2.6f);
            yield return Say("旁白|大家都笑了。艾倫把紙月亮撿起來，拍掉上面的灰。", "艾倫|……", "旁白|不知道為什麼，它比看起來還要重。", "旁白|只有瑪莎婆婆沒有笑。她看著那顆藍色的月亮，看了很久。");
            yield return Black(1f);
            Object.Destroy(yellow.gameObject); Object.Destroy(blue.gameObject); EndActs(); Cam.EndShot(true); Music = null;
            Go(StoryMode.Step.Practice, "小麥和米可演了「兩顆月亮」。藍色的那顆掉下來了。我說，那我去接。");
            yield return Black(0f, 0.7f);
        }

        // ───────────────────────── 3　橋外的練習 ─────────────────────────

        static IEnumerator Practice()
        {
            Vector3 v = vera.transform.position;
            Cam.Shot(v + new Vector3(-0.6f, 2.2f, 0f), 13f, 13f, 0f, 1.6f);
            P.Turn(v); vera.transform.rotation = Quaternion.LookRotation(P.transform.position - v);
            yield return Sec(0.4f);
            yield return Say("薇拉|來得正好。把劍拔出來，我看看伯恩那把劍在你手上像不像樣。", "艾倫|現在？在這裡？", "薇拉|記住一件事就好。地上亮起紅圈，就是牠要撲過來了。按空白鍵滾開，不要站在那裡想。", "旁白|前面的草叢動了一下。");
            foes.Clear();
            for (int i = 0; i < 3; i++) { var m = Call("boar_red", new Vector3(-28f + i * 1.5f, 0f, 1.4f + (i - 1) * 3.2f)); m.transform.rotation = Quaternion.Euler(0f, 268f, 0f); foes.Add(m); for (int e = -1; e <= 1; e += 2) StorySky.Halo(m.transform, new Vector3(e * m.Height * 0.13f, m.Height * 0.60f, m.Height * 0.78f), m.Height * 0.26f, new Color(1f, 0.14f, 0.10f, 1f)); }
            Cam.Shot(new Vector3(-27.4f, 0.9f, 1.4f), 7.5f, 12f, 62f, 0.1f, true); GameAudio.Sfx("roar", 0.35f); yield return Sec(1.5f);
            yield return Say("艾倫|牠們的眼睛……", "薇拉|又是紅的。小心，牠們過來了！");
            vera.ActGo(v + new Vector3(-3.4f, 0f, 4.2f), 4.5f);
            Cam.EndShot(); Busy = false; Fight = true;
            foreach (var m in foes) if (m != null) m.Aggro();
            float said = 3f; int line = 0; string[] tips = { "紅圈！滾開！", "滾開以後，馬上砍回去！", "很好，不要停！" };
            while (Alive() > 0)
            {
                said -= Time.deltaTime;
                if (said <= 0f && line < tips.Length) { vera.Say(tips[line++], 2.6f); said = 5f; }
                foreach (var m in foes) if (m != null && !m.IsDead && !m.Chasing) m.Aggro();
                yield return null;
            }
            yield return Sec(1.1f);
            while (P.IsDead) yield return null;
            Fight = false; Busy = true; P.StopForDoor();
            // 打完：手自己記得的連砍
            var l = System.Array.Find(StorySkills.All, x => x.skill == SkillId.BladeDance);
            yield return Black(1f, 0.35f);
            Put(Party.Hero, new Vector3(-42.4f, 0f, 1.6f), 150f); vera.Act(new Vector3(-44.5f, 0f, 2.3f), 110f);
            Cam.Shot(new Vector3(-43.3f, 2.2f, 1.7f), 11.5f, 10f, 0f, 0.1f, true); yield return Black(0f, 0.35f);
            yield return Say(l.say); for (int i = 0; i < 3; i++) { Party.Hero.ShowSwing(i); yield return Sec(0.42f); } StorySkills.Learn(l); yield return Sec(1.9f);
            // 森林那邊的動物全部跑過來
            Vector3 h = Party.Hero.transform.position; string[] who = { "meadow_rabbit", "meadow_rabbit", "puru", "boar_cub", "meadow_rabbit", "puru", "meadow_rabbit", "boar_cub", "meadow_rabbit", "meadow_rabbit", "puru", "boar_cub", "meadow_rabbit", "puru", "meadow_rabbit", "boar_cub", "meadow_rabbit", "puru" };
            for (int i = 0; i < who.Length; i++)
            {
                float z = 2f + (i % 3 - 1) * 2.7f + (i % 2) * 0.8f; if (Mathf.Abs(z - h.z) < 1.4f) z += z > h.z ? 1.5f : -1.5f;
                Call(who[i], new Vector3(h.x + 13f + i * 1.15f, 0f, z)).RunTo = new Vector3(-57f, 0f, Mathf.Lerp(z, 2f, 0.6f));
            }
            Party.Hero.Turn(h + Vector3.right * 5f); vera.Act(vera.transform.position, 90f); Cam.Shot(h + new Vector3(2.4f, 1.6f, 0.6f), 14f, 15f, 0f, 1.6f); SkillFx.Shake(0.10f, 2.6f); GameAudio.Sfx("slam", 0.35f); yield return Sec(2.0f);
            yield return Say("旁白|地面在震。兔子、噗嚕、野豬，全部從森林那邊跑過來。", "旁白|牠們看都不看兩個人一眼。", "艾倫|牠們……往村子的方向跑？", "薇拉|不是往村子跑。是從森林裡逃出來。", "薇拉|兔子跟野豬跑在一起，我打獵二十年只看過一次。", "薇拉|九年前。撿到你的前一天晚上。", "艾倫|……", "薇拉|先回去，別跟孩子們說。今天是星辰祭。");
            yield return Black(1f);
            foreach (var m in Monster.All.ToArray()) if (m != null && m.RunTo != null) Object.Destroy(m.gameObject);
            if (vera != null) { Object.Destroy(vera.gameObject); vera = null; }
            Cam.EndShot(true); DayCycle.Hour = 19.0f;
            Go(StoryMode.Step.Lantern, "動物從迷霧森林裡逃出來，兔子跟野豬跑在一起。薇拉說，上一次看到，是撿到我的前一天晚上。");
            yield return Black(0f, 0.7f);
        }

        static int Alive() { int n = 0; foreach (var m in foes) if (m != null && !m.IsDead) n++; return n; }

        // ───────────────────────── 4　燈籠 ─────────────────────────

        static IEnumerator Lanterns()
        {
            Music = "festival";
            yield return Black(1f);
            Hour(20.3f);
            Put(Party.Hero, new Vector3(-0.8f, 0f, -9.6f), 20f);
            Act("martha", 0.9f, -9.0f, 250f); Act("mugi", -3.6f, -7.4f, 170f); Act("miko", -4.9f, -8.4f, 140f); Act("bern", 5.6f, -7.0f, 230f); Act("shira", 6.8f, -8.6f, 260f); Act("toto", -6.6f, -10.4f, 60f); Act("mira", 4.2f, -11.4f, 330f); Act("amo", -3.4f, -11.6f, 25f); Act("rock", 7.6f, -11.0f, 300f); Act("sain", -7.2f, -7.2f, 110f); Act("ada", 2.8f, -6.2f, 200f);
            Vector3 mineAt = new Vector3(-0.5f, 1.35f, -8.95f), grannyAt = new Vector3(1.5f, 1.15f, -8.6f);
            var mine = StorySky.Lantern(null, mineAt, 0.95f); var hers = StorySky.Lantern(null, grannyAt, 0.95f);
            Cam.Shot(new Vector3(0f, 2.6f, -9.0f), 14f, 10f, 0f, 0.1f, true);
            yield return Black(0f, 0.9f); yield return Sec(0.4f);
            yield return Say("瑪莎婆婆|來，這盞是你的。把願望寫上去，星星才看得懂。", "旁白|燈籠紙，就是下午從阿茉那裡拿來的那一疊。", "艾倫|願望啊……", "選擇|想去看世界的盡頭|想知道自己是誰|希望明年也跟大家一起",
                "A>艾倫|我想去看世界的盡頭。……寫得好像很了不起，其實連村外的森林都沒去過。", "A>瑪莎婆婆|走得再遠，飯還是要按時吃。",
                "B>艾倫|我想知道自己是誰。……寫出來，好像就沒那麼可怕了。", "B>瑪莎婆婆|……知道了以後，也要記得回來吃飯。",
                "C>艾倫|希望明年也跟大家一起。……嗯，這樣就好。", "C>瑪莎婆婆|那就說好了。明年的燈籠，婆婆先幫你留著。");
            StoryMode.Wish = Mathf.Clamp(StageProgress.Choice, 1, 3);
            Object.Destroy(mine.gameObject); Object.Destroy(hers.gameObject);
            var all = StorySky.Release(new Vector3(0f, 0f, -4f), mineAt, grannyAt, 38);
            Cam.Shot(new Vector3(0f, 4.6f, -8f), 13f, -4f, 0f, 3.5f); GameAudio.Sfx("levelup", 0.35f); yield return Sec(4.2f);
            yield return Say("旁白|一盞、兩盞、三盞。燈籠慢慢離開大家的手。", "選擇|找自己的燈籠|偷看婆婆的燈籠");
            if (StageProgress.Choice == 2 && all[1] != null)
            {
                all[1].enabled = false; Cam.Shot(all[1].transform.position + Vector3.up * 0.3f, 7f, 2f, 0f, 2.2f); yield return Sec(1.4f);
                yield return Say("旁白|婆婆的燈籠飛得最低。上面的字很小，可是看得很清楚。", "旁白|「希望那孩子想起來的那天，不要太痛。」", "艾倫|……婆婆？", "瑪莎婆婆|人老了，眼睛花，寫錯字了。別看。");
                all[1].enabled = true; StoryMode.Note("婆婆的燈籠上寫著：「希望那孩子想起來的那天，不要太痛。」");
            }
            else if (all[0] != null)
            {
                Cam.Shot(all[0].transform.position + Vector3.up * 0.8f, 9f, -8f, 0f, 2.2f); yield return Sec(1.2f);
                yield return Say("旁白|艾倫的燈籠飛得很慢。飛到一半停了一下，像是在等誰。");
            }
            // 流星雨
            Vector3 sky = new Vector3(6f, 13f, 6f);
            Cam.Shot(sky, 26f, -19f, 8f, 2.6f); yield return Sec(1.6f);
            var rng = new System.Random(9);
            Town.StartCoroutine(Shower(rng));
            yield return Sec(1.2f);
            yield return Say("小麥|流星！", "米可|好多！它們全部都在許願嗎？", "賽恩|……不對。", "賽恩|流星不會全部往同一個地方掉。");
            Music = "";
            crack = StorySky.Crack(new Vector3(44f, 66f, 150f), new Vector3(0.96f, 0f, -0.28f), 25f); crack.transform.SetParent(Town.transform, true);
            GameAudio.Sfx("nox_crack"); SkillFx.Shake(0.45f, 0.9f); yield return Sec(1.9f);
            yield return Say("旁白|天空裂開了一道縫。很細，很亮，像有人從另一邊用指甲劃過去。", "？？？|……艾倫。", "艾倫|！");
            Vector3 fall = new Vector3(150f, 4f, 92f);
            var star = StorySky.Fall(new Vector3(48f, 72f, 148f), fall, 2.3f, StorySky.Blue, 4.2f); GameAudio.Sfx("nox_dive1", 0.8f);
            Cam.Shot(new Vector3(34f, 21f, 24f), 20f, -7f, 44f, 1.7f);
            while (star != null && !star.Landed) yield return null;
            StorySky.Halo(Town.transform, fall, 90f, new Color(0.55f, 0.82f, 1f, 0.9f)).gameObject.AddComponent<FadeOut>().time = 1.6f;
            GameAudio.Sfx("boom"); GameAudio.Sfx("slam", 0.8f); SkillFx.Shake(0.6f, 1.0f); yield return Sec(1.8f);
            Cam.Shot(new Vector3(0.2f, 2.5f, -9.2f), 12.5f, 9f, 0f, 0.1f, true); yield return Sec(0.8f);
            yield return Say("洛克|……掉在小徑那邊。", "艾倫|有人在叫我。", "瑪莎婆婆|艾倫。", "旁白|婆婆抓住他的袖子。過了一會兒，又慢慢放開。", "瑪莎婆婆|……去吧。路上小心。", "艾倫|嗯。我馬上回來。");
            yield return Black(1f);
            foreach (var f in Object.FindObjectsByType<FloatUp>()) Object.Destroy(f.gameObject);
            EndActs(); Cam.EndShot(true); crack.still = true; Music = null;
            Go(StoryMode.Step.Fallen, "我在燈籠上寫：「" + (StoryMode.Wish == 1 ? "想去看世界的盡頭" : StoryMode.Wish == 2 ? "想知道自己是誰" : "希望明年也跟大家一起") + "」。然後天空裂開了，藍色的星星掉了下來。");
            yield return Black(0f, 0.7f);
        }

        static IEnumerator Shower(System.Random rng)
        {
            for (int i = 0; i < 46; i++)
            {
                float x = -80f + (float)rng.NextDouble() * 190f, y = 62f + (float)rng.NextDouble() * 40f;
                Vector3 a = new Vector3(x, y, 150f); Vector3 b = a + new Vector3(34f + (float)rng.NextDouble() * 12f, -30f - (float)rng.NextDouble() * 12f, 0f);
                bool far = i % 4 != 0; StorySky.Fall(a, b, 0.9f + (float)rng.NextDouble() * 0.5f, i % 5 == 0 ? new Color(1f, 0.88f, 0.62f) : new Color(0.66f, 0.84f, 1f), far ? 0.8f : 1.5f);
                yield return new WaitForSeconds(0.10f + (float)rng.NextDouble() * 0.22f);
            }
        }

        // ───────────────────────── 5　隕石坑 ─────────────────────────

        static IEnumerator Fallen()
        {
            Vector3 c = StorySky.CraterAt; var hero = Party.Hero;
            Cam.Shot(c + Vector3.up * 0.8f, 12f, 34f, 0f, 1.4f); yield return Sec(1.6f);
            yield return Say("旁白|坑裡的石頭還在冒煙。可是坑的正中間，草是綠的。", "旁白|一個女孩躺在那裡。她身邊的草，一根都沒有燒到。");
            yield return Black(1f, 0.35f); Put(hero, c + new Vector3(0.5f, 0f, 1.5f), 175f); yield return null;
            Cam.Shot(c + new Vector3(-0.3f, 1.5f, 0f), 11f, 18f, 0f, 0.1f, true); yield return Black(0f, 0.35f);
            yield return Say("艾倫|喂！妳沒事吧？", "莉雅|艾倫……", "艾倫|等等，妳怎麼知道我的名字？", "莉雅|我終於……又找到你了。", "旁白|她笑了一下，眼睛又閉上了。手裡還緊緊抓著一根法杖。");
            yield return Black(1f, 0.9f);
            if (sleeper != null) Object.Destroy(sleeper); sleeper = null;
            Party.Join("liya"); var liya = Party.Body("liya");
            if (liya != null) Put(liya, c + new Vector3(0.75f, 0f, 0f), 250f); Put(hero, c + new Vector3(-1.05f, 0f, 0.1f), 110f);
            if (hero != P) PlayerController.Control(hero, true);
            yield return Sec(0.7f); Cam.Shot(c + new Vector3(-0.4f, 2.3f, 0f), 11.5f, 11f, 0f, 0.1f, true); yield return Black(0f, 0.9f);
            yield return Say("莉雅|……你是誰？這裡是哪裡？", "艾倫|妳剛剛叫了我的名字。", "莉雅|我？……對不起。我什麼都想不起來。", "莉雅|只記得一個名字。莉雅。……應該，是我的吧。", "旁白|艾倫想起九年前的村口。那個時候，也有一個孩子只說得出自己的名字。", "艾倫|我叫艾倫。", "莉雅|艾倫。", "莉雅|……好奇怪。這兩個字，我好像說過很多很多次。");
            GameAudio.Sfx("roar", 0.8f); SkillFx.Shake(0.15f, 0.8f); yield return Sec(0.8f);
            yield return Say("旁白|村子的方向傳來狼嚎。很低，很長，不像這裡的狼。", "艾倫|……村子！", "莉雅|我也去。", "莉雅|……別把我一個人留在這裡。");
            Go(StoryMode.Step.Bridge, "隕石坑裡有一個女孩。她叫我的名字，說終於又找到我了。可是醒來以後，她只記得自己叫莉雅。");
            GameUI.Whisper("莉雅加入了。按 Tab 換成操作她，按 P 看隊伍。");
        }

        // ───────────────────────── 6　石橋前 ─────────────────────────

        static IEnumerator Bridge()
        {
            bool again = StoryGuide.Played.Contains("gram"); var hero = Party.Hero; var liya = Party.Body("liya");
            Music = "";
            yield return Black(1f, 0.35f);
            foreach (var x in Monster.All.ToArray()) if (x != null && x.transform.position.x < -18f) Object.Destroy(x.gameObject);
            Party.HealAll();
            Put(hero, new Vector3(-39.5f, 0f, 2.2f), 270f); Put(liya, new Vector3(-38.2f, 0f, 0.4f), 275f); foreach (var p in PlayerController.Members) if (p != hero && p != liya) Party.Beside(p);
            float power = Mathf.Max(1f, hero.stats.Atk / 32f), tough = Mathf.Max(1f, hero.stats.MaxHP / 210f);
            var m = Call("gram", new Vector3(-53f, 0f, 2f), d => { d.hp = Mathf.RoundToInt(d.hp * power); d.atk = Mathf.RoundToInt(d.atk * tough); d.def = Mathf.RoundToInt(d.def * Mathf.Min(power, 4f)); });
            m.boss = m.gameObject.AddComponent<BossGram>(); m.boss.Setup(m, null); var gram = (BossGram)m.boss; gram.Arena(Gate, 9.5f, 9.5f);
            m.transform.rotation = Quaternion.Euler(0f, 270f, 0f); yield return null;
            Cam.Shot(new Vector3(-53.6f, 1.9f, 2f), 11f, 11f, -26f, 0.1f, true); yield return Black(0f, 0.7f);
            if (!again)
            {
                yield return Say("旁白|村口的燈一閃一閃，像在發抖。黑色的霧，從地上的裂縫流出來。", "旁白|霧裡站著一頭狼。牠的背上長滿了藍黑色的水晶。", "旁白|再往前一步，就是村子。");
                Cam.Shot(new Vector3(-39f, 2.1f, 1.2f), 10.5f, 9f, 46f, 0.1f, true); yield return Sec(0.4f);
                yield return Say("艾倫|喂！看這邊！");
            }
            m.transform.rotation = Quaternion.Euler(0f, 90f, 0f); m.Channel(1.2f); GameAudio.Sfx("roar"); SkillFx.Shake(0.35f, 0.7f);
            Cam.Shot(new Vector3(-52f, 1.9f, 2f), 9f, 7f, -48f, 0.1f, true); yield return Sec(1.4f);
            if (!again)
            {
                Cam.Shot(new Vector3(-38.8f, 2.1f, 1.1f), 10f, 8f, 40f, 0.1f, true); yield return Sec(0.4f);
                yield return Say("莉雅|艾倫。你的手在抖。", "艾倫|……妳的也是。", "旁白|莉雅低下頭。法杖的前端，亮起了一點藍白色的光。");
                if (liya != null) { SkillFx.Flash(liya.HeadPos, StorySky.Blue, 6f, 3f, 0.8f); SkillFx.Shockwave(liya.transform.position, StorySky.Blue, 0.3f, 3f, 0.7f); GameAudio.Sfx("cast_holy", 0.7f); }
                yield return Say("莉雅|我的手……知道怎麼做。");
                StoryGuide.Played.Add("gram");
            }
            Boss = m; Music = "boss_05"; Cam.EndShot(); Busy = false; Fight = true; m.Aggro();
            GameUI.Chapter("深淵魔狼", "格拉姆");
            while (!gram.Beaten) { if (m == null) yield break; yield return null; }
            // 倒下來：艾倫伸手
            Music = ""; HitStop.Slow(0.25f, 0.6f); GameAudio.Sfx("break"); foreach (var x in Monster.All.ToArray()) if (x != null && x != m) x.TakeDamage(999999, false);
            yield return Sec(1.6f);
            Fight = false; Busy = true; Boss = null; P.StopForDoor();
            yield return Black(1f, 0.5f);
            Party.HealAll(); Vector3 g = new Vector3(-46f, 0f, 3.4f); m.transform.position = g;      // 移到空地中間，不會被路燈和樹擋到
            if (hero != P) PlayerController.Control(hero, true);
            Vector3 side = new Vector3(2.9f, 0f, -1.7f); m.transform.rotation = Quaternion.Euler(0f, 75f, 0f);      // 狼躺在後面，兩個人站在前面
            Put(hero, g + side, Quaternion.LookRotation(-side).eulerAngles.y); Put(liya, g + side + new Vector3(1.4f, 0f, 0.3f), Quaternion.LookRotation(-side).eulerAngles.y);
            Vector3 look = g + new Vector3(1.9f, 0.9f, -0.6f); Cam.Shot(look + Vector3.up * 0.6f, 13.5f, 17f, 16f, 0.1f, true); yield return Black(0f, 0.6f);
            yield return Say("旁白|格拉姆倒在地上，喘著氣。背上的水晶一閃一閃，像在求救。", "旁白|艾倫伸出手，碰了一下。");
            SkillFx.Flash(g + Vector3.up, StorySky.Pale, 14f, 7f, 0.9f); SkillFx.Shockwave(g, StorySky.Blue, 0.4f, 9f, 0.9f); GameAudio.Sfx("imp_holy", 0.9f); yield return Black(1f, 0.35f);
            yield return Say("記憶|一張餐桌。四副碗筷。", "記憶|湯已經涼了，沒有人先動。", "記憶|門外有腳步聲。大家一起抬起頭，看著門。");
            yield return Black(0f, 0.6f);
            yield return Say("艾倫|……這不是狼的記憶。");
            // 水晶碎掉，變回普通的灰狼
            for (int i = 0; i < 3; i++) SkillFx.Burst(g + Vector3.up * (0.8f + i * 0.4f), i == 1 ? StorySky.Pale : StorySky.Blue, 40, 5.5f, 0.2f, 1.4f, -0.2f, true);
            GameAudio.Sfx("ice"); GameAudio.Sfx("break", 0.6f); Object.Destroy(m.gameObject);
            var wolf = Call("gray_wolf", g); wolf.transform.rotation = Quaternion.LookRotation(new Vector3(side.x, 0f, side.z)); yield return Sec(1.1f);
            yield return Say("旁白|水晶裂開，變成光飄走了。剩下一頭普通的灰狼。", "旁白|牠看了艾倫一眼，夾著尾巴跑進草叢裡。");
            wolf.RunTo = new Vector3(g.x + 16f, 0f, 14f); yield return Sec(1.4f);
            yield return Say("莉雅|牠也……在等誰回家嗎？", "艾倫|不知道。", "艾倫|……可是剛剛那張桌子，我好像坐過。");
            Go(StoryMode.Step.Mark, "打倒格拉姆的時候，我看到一張餐桌，四副碗筷，有人在等誰回家。那不是狼的記憶。");
            Music = null;
        }

        // ───────────────────────── 7　印記 ─────────────────────────

        static IEnumerator Mark()
        {
            Music = "title"; var hero = Party.Hero; var liya = Party.Body("liya");
            yield return Black(1f, 0.35f);
            Vector3 h = hero.transform.position; h.x = Mathf.Clamp(h.x, -52f, -38f); h.z = Mathf.Clamp(h.z, -5f, 8f);
            Put(hero, h, 160f); Put(liya, h + new Vector3(1.5f, 0f, 0.1f), 205f);
            Cam.Shot(h + new Vector3(0.7f, 2.2f, 0f), 10.5f, 7f, 0f, 0.1f, true); yield return Black(0f, 0.5f);
            var hand = StorySky.StarMark(hero.transform); GameAudio.Sfx("ready", 0.7f); yield return Sec(0.9f);
            yield return Say("艾倫|好燙……", "旁白|左手背上，有一顆星星的印記，正在慢慢亮起來。");
            if (liya != null) { Object.Destroy(StorySky.StarMark(liya.transform).gameObject, 30f); GameAudio.Sfx("ready", 0.5f); yield return Sec(0.8f); }
            yield return Say("莉雅|……我也有。");
            yield return Black(1f, 1.2f); yield return Sec(0.5f);
            // 很遠的地方：第一顆水晶
            var far = new GameObject("FirstCrystal").transform; far.SetParent(Town.transform, false); far.position = new Vector3(0f, 420f, 0f);
            var gem = StorySky.Shards(far, Vector3.zero, 2.6f, 9, 3, new Color(0.30f, 0.62f, 1f)); StorySky.Halo(far, new Vector3(0f, 1.6f, 0.6f), 9f, new Color(0.35f, 0.65f, 1f, 0.75f)); gem.gameObject.AddComponent<SlowTurn>();
            var li = new GameObject("L").AddComponent<Light>(); li.transform.SetParent(far, false); li.transform.localPosition = new Vector3(-2.4f, 3f, -4f); li.type = LightType.Point; li.range = 16f; li.intensity = 3.2f; li.color = new Color(0.75f, 0.88f, 1f);
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(back.GetComponent<Collider>()); back.transform.SetParent(far, false); back.transform.localPosition = new Vector3(0f, 1.5f, 6f); back.transform.localScale = Vector3.one * 60f; back.GetComponent<Renderer>().sharedMaterial = SkillFx.Mat(Texture2D.whiteTexture, false); var bm = back.GetComponent<MeshFilter>().mesh; Color deep = new Color(0.015f, 0.02f, 0.06f, 1f), up = new Color(0.05f, 0.07f, 0.17f, 1f); bm.colors = new[] { deep, deep, up, up };
            Cam.Shot(far.position + Vector3.up * 1.5f, 10f, 4f, 0f, 0.1f, true); yield return Black(0f, 1.2f);
            yield return Say("旁白|很遠很遠的地方。一顆沒有人記得的水晶，在黑暗裡亮著。");
            var split = StorySky.Crack(far.position + new Vector3(0.1f, 1.7f, -1.25f), Vector3.right, 1.3f); split.transform.SetParent(far, true); GameAudio.Sfx("ice"); GameAudio.Sfx("nox_crack", 0.5f); SkillFx.Shake(0.12f, 0.4f); yield return Sec(1.4f);
            yield return Say("旁白|喀。", "旁白|只有一聲。可是那一晚，全世界睡著的人，都在同一秒翻了個身。", "？？？|……又開始了。");
            yield return Black(1f, 1.4f); Object.Destroy(far.gameObject); Object.Destroy(hand.gameObject);
            Titled = Time.unscaledTime; yield return new WaitForSecondsRealtime(5.2f); Titled = -99f;
            DayCycle.Hour = 7.5f; Cam.EndShot(true); Party.HealAll(); Music = null;
            Go(StoryMode.Step.Road, "左手背上多了一顆星星的印記。莉雅也有一樣的。她說，她好像認識我很久了。");
            StoryMode.ArriveYaw = 180f; MapTravel.Go(StoryScene.Village, StoryScene.InnDoor + new Vector3(0f, 0f, -2.2f));
        }

        // ───────────────────────── 第二天早上 ─────────────────────────

        static IEnumerator Morning()
        {
            StoryGuide.Played.Add("road"); var hero = Party.Hero; var liya = Party.Body("liya"); Vector3 d = StoryScene.InnDoor;
            yield return Black(1f, 0.1f);
            Put(hero, d + new Vector3(-0.9f, 0f, -3.0f), 120f); Put(liya, d + new Vector3(0.9f, 0f, -3.1f), 215f); Act("ada", d.x + 2.6f, d.z - 2.2f, 230f); Act("martha", d.x - 2.7f, d.z - 3.4f, 80f);
            Cam.Shot(d + new Vector3(0f, 2.3f, -3f), 12f, 9f, 0f, 0.1f, true); yield return Black(0f, 0.9f);
            yield return Say(RoadLines); SaveSystem.Save(P);
            yield return Black(1f, 0.5f); EndActs(); Cam.EndShot(true); yield return Black(0f, 0.5f);
        }

        static readonly string[] RoadLines =
        {
            "旁白|第二天早上。艾達煮了三個人的早餐，因為莉雅一個人吃了兩份。", "莉雅|好好吃……。我是不是很久很久沒有吃東西了？", "艾達|慢慢吃，鍋子裡還有。……這孩子，跟艾倫剛來的那一天一模一樣。", "旁白|她笑起來的樣子，艾倫總覺得在哪裡看過。", "瑪莎婆婆|手伸出來，我看看。……", "旁白|婆婆看著兩個人手背上的星星，很久沒有說話。", "瑪莎婆婆|那顆星星掉下來的地方，再過去就是迷霧森林。森林裡的老人家，也許認得這個。", "艾倫|婆婆，妳以前看過這個嗎？", "瑪莎婆婆|……路上小心。飯要按時吃。", "艾倫|莉雅。妳要一起去嗎？", "莉雅|嗯。", "莉雅|……好奇怪。我覺得這句話，我等了很久很久。",
        };

        /// <summary>片名是什麼時候開始出現的</summary>
        public static float Titled = -99f;
    }

    /// <summary>慢慢淡掉的光</summary>
    public class FadeOut : MonoBehaviour
    {
        public float time = 1f; float t, a = -1f; SpriteRenderer r;
        void Update() { if (r == null) { r = GetComponent<SpriteRenderer>(); a = r.color.a; } t += Time.deltaTime; var c = r.color; c.a = a * Mathf.Clamp01(1f - t / time); r.color = c; if (t >= time) Destroy(gameObject); }
    }

    /// <summary>像心跳一樣慢慢亮起來的光（手背上的印記）</summary>
    public class Beat : MonoBehaviour
    {
        public float size = 1f; float t, k0;
        void Update() { if (k0 == 0f) k0 = transform.localScale.x; t += Time.deltaTime; transform.localScale = Vector3.one * k0 / 0.2f * size * Mathf.Clamp01(t / 1.6f) * (0.82f + 0.18f * Mathf.Sin(t * 3.4f)); }
    }

    /// <summary>慢慢自己轉</summary>
    public class SlowTurn : MonoBehaviour { void Update() { transform.Rotate(0f, 9f * Time.deltaTime, 0f); } }

    public partial class GameUI
    {
        /// <summary>演出中：上下兩條黑邊；最後的片名</summary>
        void DrawShow(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - StoryShow.Titled;
            if (t >= 0f && t < 5.2f)
            {
                float a = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((5.2f - t) / 1.0f), w = 420f * Mathf.Clamp01(t / 2f);
                ShadowLabel(new Rect(0f, H * 0.40f - 46f, W, 28f), "序章　星星墜落的夜晚　完", new Color(1f, 0.88f, 0.55f, a), shadowStyle, 18);
                Fill(new Rect(W * 0.5f - w * 0.5f, H * 0.40f - 6f, w, 1.5f), new Color(1f, 0.88f, 0.55f, a * 0.8f));
                Num(new Rect(0f, H * 0.40f + 4f, W, 84f), "星之旅詩", new Color(1f, 1f, 1f, a), 64);
                Mark(new Vector2(W * 0.5f, H * 0.40f + 128f), 70f, a);
                return;
            }
            Fill(new Rect(0f, 0f, W, H * 0.075f), Color.black); Fill(new Rect(0f, H * 0.925f, W, H * 0.075f), Color.black);
        }
    }
}
