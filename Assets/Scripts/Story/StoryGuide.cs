using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新故事的引導（第 30 批）：讓故事自己帶著玩家往下走。
    /// 1. 每走完一段就接一小段戲，說出為什麼要去、往哪裡去；2. 再跟村民說話，他們會提到現在該做的事；
    /// 3. 讀檔時有「前情提要」，日記最上面寫著現在要做的事；4. 畫面上的水晶記號只是輔助；5. 太久沒前進，艾倫會自言自語。
    /// </summary>
    public static class StoryGuide
    {
        /// <summary>現在要做的一件事</summary>
        public class Task
        {
            public string key;          // 這一段的代號：接戲只演一次，存檔會記
            public string text;         // 左上角那一行
            public string mutter;       // 太久沒前進時的自言自語
            public string rumor;        // 村民會提到的線索
            public string[] scene;      // 剛走到這一段時接的一小段戲
            public string who;          // 要找的人
            public string door;         // 要去的房子（門的 kind）
            public string label;        // 記號旁邊的字
            public string map = StoryScene.Village;
            public Vector3 at;          // 固定的地點
            public bool place, foe;     // place = 用 at；foe = 最近的魔物
        }

        static readonly Vector3 Fire = new Vector3(13f, 0f, -2.8f), Bed = new Vector3(3.4f, 0f, 1.6f);
        const float Patience = 75f;     // 幾秒沒前進就提醒

        // ───────────────────────── 每一段接的戲 ─────────────────────────

        static readonly string[] TalkScene =
        {
            "旁白|離天黑還有一段時間。廣場上的人都停下手邊的事，看著艾倫走過去。", "艾倫|……伯恩、席拉姊、阿茉。每個人都記得九年前的我。", "艾倫|只有我自己不記得。趁祭典還沒開始，去問問其他人吧。",
        };
        static readonly string[] TrailScene =
        {
            "艾倫|少了一顆星星。從草原中間開始的腳印。沒有人教過的劍。", "艾倫|……大家說的都是同一個人嗎？", "旁白|風從東邊吹過來，帶著羊的叫聲。一聲比一聲急。", "艾倫|是小徑那邊的羊圈。薇拉說過，動物都在躲什麼東西。去看看。",
        };
        static readonly string[] InnScene =
        {
            "旁白|魔物都跑進草叢裡了。艾倫低頭看自己的手，還在微微發抖。", "艾倫|剛剛那個聲音……跟夢裡的是同一個。", "艾倫|如果再睡一次，會不會又聽到？……回艾達的旅店吧。",
        };
        static readonly string[] FireScene =
        {
            "艾倫|那座塔，我從來沒有去過。可是我知道風是從哪一邊吹來的。", "旁白|窗外，東邊的小徑上飄著一縷煙。", "艾倫|那堆營火還沒有熄。……是誰點的？",
        };
        static readonly string[] NightScene =
        {
            "旁白|風裡開始有烤餅的味道。村子那邊，有人試著敲了兩下鼓。", "艾倫|祭典快要開始了。", "艾倫|小麥說傍晚要在廣場演戲，還一直叫我不能遲到。……回去吧。",
        };
        // ── 第 31 批：星辰祭到石橋 ──
        static readonly string[] PracticeScene =
        {
            "旁白|人群外面，薇拉靠在牆邊，朝艾倫勾了勾手指。", "薇拉|戲很好看。……你帶著劍吧？", "薇拉|天黑以前，陪我到橋外走一趟。有件事，我想讓你親眼看看。",
        };
        static readonly string[] LanternScene =
        {
            "旁白|太陽沉到風車後面去了。村子裡，第一盞燈籠亮了起來。", "艾倫|……從森林裡逃出來。牠們到底看到了什麼？", "艾倫|先回廣場吧。大家都在等。",
        };
        static readonly string[] FallenScene =
        {
            "旁白|石橋那一頭，東邊的天空還是藍色的。沒有人敢說話。", "艾倫|那個聲音……跟夢裡的是同一個人。", "艾倫|她在叫我。",
        };

        static string pick, last;
        static float changed, spoke;
        /// <summary>演過的戲（存檔會記）</summary>
        public static readonly HashSet<string> Played = new HashSet<string>();
        /// <summary>剛讀檔：先看前情提要</summary>
        public static bool Recap;
        /// <summary>目標換了多久（秒）：剛換的時候左上角會亮一下</summary>
        public static float Age { get { return Time.unscaledTime - changed; } }

        static PlayerController P { get { return PlayerController.Instance; } }

        static Task Person(string key, string id, string text, string mutter, string rumor, string[] scene = null, string map = StoryScene.Village)
        {
            var f = StoryFolk.Get(id);
            return new Task { key = key, text = text, mutter = mutter, rumor = rumor, scene = scene, who = id, label = f != null ? f.name : "牧羊少年", map = map };
        }

        /// <summary>還要找好幾個人的時候，指最近的那一個（選定了就不換，才不會一直跳）</summary>
        static string Nearest(List<string> ids)
        {
            if (pick != null && ids.Contains(pick)) return pick;
            float best = 1e9f;
            foreach (var id in ids)
            {
                var v = Villager.Of(id); var f = StoryFolk.Get(id);
                float d = (((v != null ? v.transform.position : f.door) - Rooms.Outside(P.transform.position))).sqrMagnitude;
                if (d < best) { best = d; pick = id; }
            }
            return pick;
        }

        /// <summary>照故事的順序，找出現在該做的那一件</summary>
        public static Task Current
        {
            get
            {
                var left = new List<string>();
                switch (StoryMode.Now)
                {
                    case StoryMode.Step.Dream: case StoryMode.Step.Morning:
                        return Person("morning", "martha", "去村長家前面找瑪莎婆婆", "婆婆說今天要早點過去。她應該在家門口曬藥草。", "瑪莎婆婆在找你喔。她在家門口曬藥草，那棟紅色長屋頂的。");
                    case StoryMode.Step.Errands:
                        if (!StoryMode.Has(1)) left.Add("bern"); if (!StoryMode.Has(2)) left.Add("shira"); if (!StoryMode.Has(4)) left.Add("amo");
                        string e = Nearest(left);
                        string what = e == "bern" ? "武器店的釘子" : e == "shira" ? "防具店的彩布" : "道具店的燈籠紙";
                        return Person("errand" + left.Count, e, "替婆婆拿祭典的東西：" + what + "　" + (3 - left.Count) + "／3", "還差" + what + "。" + (e == "amo" ? "阿茉的店在廣場東邊。" : e == "bern" ? "伯恩的店在廣場西邊，門口掛著劍的招牌。" : "席拉姊的店在伯恩那間的南邊。"), "祭典要用的東西？釘子在伯恩那裡，彩布找席拉，燈籠紙是阿茉在管。");
                    case StoryMode.Step.Return:
                        return Person("return", "martha", "把東西拿給瑪莎婆婆", "東西都拿齊了。拿回去給婆婆吧。", "東西都拿齊啦？快拿給瑪莎婆婆吧，她等著掛燈籠呢。");
                }
                var book = StorySkills.Unread();
                if (book != null) return new Task { key = book.book, text = "打開背包（I），翻開《" + ItemDatabase.Get(book.book).name + "》", mutter = "背包裡那本書，還沒看呢。" };
                foreach (var f in StoryFolk.All) if (!StoryMode.Met.Contains(f.id)) left.Add(f.id);
                if (left.Count > 0)
                {
                    string n = Nearest(left), name = StoryFolk.Get(n).name;
                    return Person("talk", n, "祭典開始以前，問問大家記得的那一天　" + StoryMode.Greeted + "／" + StoryFolk.All.Length, name + "還沒有打過招呼。", "你有沒有跟" + name + "聊過？那個人好像也記得一些事。", TalkScene);
                }
                if (!StoryMode.Met.Contains("shepherd")) return Person("trail", "shepherd", "村外小徑的羊叫得很急，去看看", "羊的聲音是從東邊的村口傳來的。", "你有沒有聽到羊在叫？從東邊的村口出去，就是小徑了。", TrailScene, StoryScene.Trail);
                if (!Knows(SkillId.CrescentWave)) return new Task { key = "foe", text = "趕走小徑上紅眼睛的魔物", mutter = "牠們的眼睛是紅的……不能放著不管。", rumor = "小徑那邊有魔物在跑來跑去。帶著劍的人只有你了，小心一點。", map = StoryScene.Trail, foe = true, label = "紅眼睛的魔物" };
                if (!Knows(SkillId.SkyRend)) return new Task { key = "inn", text = "回艾達的旅店睡一覺", mutter = "手好痠。回艾達那裡睡一下吧。", rumor = "你臉色好差。去艾達的旅店躺一下吧。", scene = InnScene, door = "inn", label = "晚安旅店", at = Bed };
                if (!Knows(SkillId.FlameBurst)) return new Task { key = "fire", text = "去看看小徑上那堆沒有熄的營火", mutter = "小徑上那堆火，不知道熄了沒有。", rumor = "東邊的小徑上有煙。奇怪，今天應該沒有人在那裡過夜啊。", scene = FireScene, map = StoryScene.Trail, place = true, at = Fire, label = "營火" };
switch (StoryMode.Now)      // 第 31 批：走到了就會自己演下去（StoryShow.cs）
                {
                    case StoryMode.Step.Practice: return new Task { key = "practice", text = StoryShow.Fight ? "空白鍵滾開紅圈，趕走紅眼小野豬" : "薇拉在村外的小徑等你", mutter = "薇拉說天黑以前要去橋外。她好像很在意什麼。", rumor = "薇拉？剛剛往東邊的村口去了，走得很急呢。", scene = PracticeScene, map = StoryScene.Trail, place = true, at = new Vector3(-42.5f, 0f, 2f), label = "薇拉" };
                    case StoryMode.Step.Lantern: return new Task { key = "lantern", text = "回廣場去，大家要放燈籠了", mutter = "燈籠要放了。大家都在廣場等。", rumor = "還沒寫燈籠嗎？快去廣場，婆婆幫你留了一盞。", scene = LanternScene, place = true, at = new Vector3(0f, 0f, -7f), label = "廣場" };
                    case StoryMode.Step.Fallen: return new Task { key = "fallen", text = "藍色的星星掉在小徑的盡頭", mutter = "東邊的天空還亮著。……她還在那裡嗎？", rumor = "那顆星星掉在東邊，小徑的最裡面。……你真的要去嗎？", scene = FallenScene, map = StoryScene.Trail, place = true, at = StorySky.CraterAt, label = "藍色的光" };
                    case StoryMode.Step.Bridge: return new Task { key = "bridge", text = StoryShow.Fight ? "擋住格拉姆，後面就是村子" : "回村子去，狼嚎是從村口傳來的", mutter = "大家還在廣場。要快一點。", rumor = "剛剛那是什麼聲音？好像就在村口外面……", map = StoryScene.Trail, place = true, at = new Vector3(-40f, 0f, 2f), label = "村口" };
                    case StoryMode.Step.Mark: return new Task { key = "mark", text = "左手背好燙", map = StoryScene.Trail, place = true, at = new Vector3(-40f, 0f, 2f), label = "村口" };
                    case StoryMode.Step.Road: return new Task { key = "road", text = "跟莉雅一起去迷霧森林（後面的故事製作中）", mutter = "迷霧森林就在小徑的東邊。", rumor = "你們要去森林？……早點回來，明年的燈籠我們還要一起放。" };
                }
                return new Task { key = "moons", text = "回廣場看孩子們演戲", mutter = "小麥說傍晚要在廣場演戲。遲到的話，他會生氣一整年。", rumor = "孩子們在廣場準備演戲呢，今年是「兩顆月亮」。快去看看。", scene = NightScene, place = true, at = new Vector3(0f, 0f, -7f), label = "廣場" };
            }
        }

        static bool Knows(SkillId s) { return Party.Hero.skillLevels[(int)s] > 0 && !HeroWeapons.Lent((int)s); }      // 武器借來的不算（第 33 批）

        /// <summary>前情提要、日記第一頁：故事到現在發生了什麼（最近的幾件）</summary>
        public static List<string> SoFar()
        {
            var l = new List<string> { "九年前的星辰祭，艾倫一個人站在星落村口，什麼都不記得。" };
            if (StoryMode.Now >= StoryMode.Step.Errands) l.Add("今天又是星辰祭。瑪莎婆婆請艾倫去三間店，拿祭典要用的東西。");
            if (StoryMode.Now >= StoryMode.Step.Evening) l.Add("店裡的人說起九年前的他。每個人說的都不一樣，可是每一件都很奇怪。");
            if (StoryMode.Greeted >= StoryFolk.All.Length) l.Add("少了一顆的星星、從草原中間開始的腳印。沒有人知道他從哪裡來。");
            if (StoryMode.Met.Contains("shepherd")) l.Add("村外的動物都在躲著東邊的迷霧森林。兔子的眼睛變成紅色的。");
            if (Knows(SkillId.CrescentWave)) l.Add("打鬥的時候，有個不認識的聲音教他怎麼揮劍。");
            if (Knows(SkillId.SkyRend)) l.Add("夢裡有一座很高的塔。有人在下面說，每一次都會接住他。");
            if (Knows(SkillId.FlameBurst)) l.Add("營火繞著他轉了一圈，一點都不燙。他好像轉給誰看過。");
            if (StoryMode.Now >= StoryMode.Step.Practice) l.Add("孩子們演了「兩顆月亮」。藍色的那顆掉下來的時候，艾倫說：「那我去接。」");
            if (StoryMode.Now >= StoryMode.Step.Lantern) l.Add("動物從迷霧森林裡逃出來。薇拉只看過一次這種事，就在撿到艾倫的前一天晚上。");
            if (StoryMode.Now >= StoryMode.Step.Fallen) l.Add("放燈籠的時候，天空裂開了一道縫。藍色的星星掉進東邊，有人在叫他的名字。");
            if (StoryMode.Now >= StoryMode.Step.Bridge) l.Add("隕石坑裡有一個叫莉雅的女孩。她說「又找到你了」，醒來以後卻什麼都不記得。");
            if (StoryMode.Now >= StoryMode.Step.Mark) l.Add("兩個人在村口擋下了格拉姆。那頭狼的身體裡，有一段別人的記憶。");
            if (StoryMode.Now >= StoryMode.Step.Road) l.Add("艾倫和莉雅的左手背上，多了一樣的星星印記。");
            while (l.Count > 4) l.RemoveAt(0);
            return l;
        }

        /// <summary>再跟村民說話的時候，多說的那一句；正要找的就是這個人，就不說</summary>
        public static string Rumor(StoryFolk f)
        {
            var t = Current;
            if (t.rumor == null || t.who == f.id || (t.door == "inn" && f.id == "ada") || (f.id == "martha" && StoryMode.Now < StoryMode.Step.Evening)) return null;
            return f.name + "|" + t.rumor;
        }

        /// <summary>記號要放在哪裡；false = 這件事不用去特別的地方。在屋子裡就先指門口，在別的地圖就指路口</summary>
        public static bool Where(Task t, out Vector3 at, out string label)
        {
            at = Vector3.zero; label = t.label;
            if (P == null || MapRegistry.Current == null || (t.who == null && t.door == null && !t.place && !t.foe)) return false;
            bool inside = Rooms.Here(P.transform.position);
            if (MapRegistry.Current.id != t.map)
            {
                if (inside) { at = Rooms.ExitAt; label = "出口"; return true; }
                foreach (var e in StoryScene.Edges) if (e.map == MapRegistry.Current.id && e.to == t.map) { at = e.at; label = e.sign; return true; }
                return false;
            }
            if (t.who != null)
            {
                var v = Villager.Of(t.who);
                if (inside)
                {
                    foreach (var n in NpcShop.All) if (n != null && n.npcId == "folk_" + t.who && Rooms.Here(n.transform.position)) { at = n.transform.position; return true; }
                    at = Rooms.ExitAt; label = "出口"; return true;
                }
                if (v == null) return false;
                at = v.Inside ? v.who.door : v.transform.position;
                return true;
            }
            if (t.door != null)
            {
                if (inside && Rooms.Now != null && Rooms.Now.kind == t.door) { at = Rooms.Origin + t.at; label = "床"; return true; }
                if (inside) { at = Rooms.ExitAt; label = "出口"; return true; }
                foreach (var d in Rooms.Doors) if (d.kind == t.door) { at = d.at; return true; }
                return false;
            }
            if (inside) { at = Rooms.ExitAt; label = "出口"; return true; }
            if (t.place) { at = t.at; return true; }
            float near = 1e9f;
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                float d = (m.transform.position - P.transform.position).sqrMagnitude;
                if (d < near) { near = d; at = m.transform.position; }
            }
            return near < 1e9f;
        }

        /// <summary>讀檔以後先看前情提要；故事還沒開始就不用</summary>
        public static void ShowRecap() { if (StoryMode.On && StoryMode.Now > StoryMode.Step.Morning) Recap = true; }

        /// <summary>有一段接戲還沒演</summary>
        public static bool Pending { get { if (P == null || !StoryMode.On) return false; var t = Current; return t.scene != null && !Played.Contains(t.key); } }

        public static void Reset() { pick = last = null; Played.Clear(); Recap = false; changed = spoke = Time.unscaledTime; }

        /// <summary>每一幀看一次：走到新的一段就接戲，太久沒換就提醒</summary>
        public static void Tick()
        {
            if (P == null || P.IsDead || StageStory.Active || MapTravel.Busy || Rooms.Busy || Recap) { spoke = Mathf.Max(spoke, Time.unscaledTime - Patience * 0.6f); return; }
            var t = Current;
            if (t.text != last)
            {
                bool first = last == null;
                last = t.text; changed = spoke = Time.unscaledTime;
                if (!first) GameAudio.Sfx("ready", 0.45f);
            }
            if (t.scene != null && !Played.Contains(t.key))
            {
                if (P.InFight || StorySkills.Busy || Time.unscaledTime - changed < 1.2f) return;      // 先讓上一件事的字看完
                Played.Add(t.key);
                P.StopForDoor();
                GameUI.Instance.StartCoroutine(StageStory.Talk(t.scene));
                return;
            }
            if (t.mutter != null && Time.unscaledTime - spoke > Patience && !P.InFight) { spoke = Time.unscaledTime; GameUI.Whisper("艾倫：" + t.mutter); }
        }
    }

    /// <summary>引導的記號：畫面上、小地圖上（第 30 批）</summary>
    public partial class GameUI
    {
        static readonly Color GuideGold = new Color(1f, 0.84f, 0.36f);

        static Texture2D markStar, markArrow;

        /// <summary>引導的記號：藍色的水晶，小星星繞著它轉（Hud/guide_star：6×6 格，36 張），size = 多大</summary>
        static void Mark(Vector2 c, float size, float alpha = 1f)
        {
            if (markStar == null) { markStar = Resources.Load<Texture2D>("Hud/guide_star"); markArrow = Resources.Load<Texture2D>("Hud/guide_arrow"); }
            int i = (int)(Time.unscaledTime * 12f) % 36;                              // 三秒轉一圈
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), markStar, new Rect(i % 6 / 6f, (5 - i / 6) / 6f, 1f / 6f, 1f / 6f));
            GUI.color = old;
        }

        /// <summary>指方向的箭頭（圖是朝右的）</summary>
        static void MarkArrow(Vector2 c, float size, Vector2 dir)
        {
            var old = GUI.matrix;
            Spin(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, c);
            GUI.DrawTexture(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), markArrow);
            GUI.matrix = old;
        }

        /// <summary>要去的地方：看得到就浮在上面，看不到就在畫面邊上指方向</summary>
        void DrawGuide(float W, float H)
        {
            if (!StoryMode.On || Event.current.type != EventType.Repaint || StageStory.Active || StoryGuide.Recap || StoryTown.Dark || StoryShow.Fight || Camera.main == null) return;
            var task = StoryGuide.Current;
            Vector3 at; string label;
            if (!StoryGuide.Where(task, out at, out label)) return;
            float dist = Flat(at);
            if (dist < 3f) return;                       // 到了：換成「F　跟誰說話」的提示
            Vector2 g;
            bool front = WorldToGUI(Camera.main, at + Vector3.up * 3.7f, out g);
            float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 4f;
            if (front && g.x > 40f && g.x < W - 40f && g.y > 70f && g.y < H - 110f)
            {
                g.y += bob - 18f;
                Mark(g, 66f);
                if (dist > 14f) ShadowLabel(new Rect(g.x - 90f, g.y - 50f, 180f, 20f), label, new Color(1f, 0.95f, 0.78f), shadowStyle, 13);
                return;
            }
            // 看不到：從玩家的位置往那邊指
            float yaw = CameraController.Instance != null ? CameraController.Instance.yaw : 0f;
            Vector3 d = Quaternion.Euler(0f, -yaw, 0f) * (at - P.transform.position);
            Vector2 dir = new Vector2(d.x, -d.z).normalized;
            Vector2 c = new Vector2(W * 0.5f, H * 0.5f - 20f) + new Vector2(dir.x * W * 0.36f, dir.y * H * 0.31f);
            Mark(c, 66f);
            MarkArrow(c + dir * (42f + Mathf.Sin(Time.unscaledTime * 5f) * 3f), 24f, dir);
            ShadowLabel(new Rect(c.x - 90f, c.y + (dir.y < -0.5f ? 28f : -50f), 180f, 20f), label, new Color(1f, 0.95f, 0.78f), shadowStyle, 13);
        }

        float recapAt;

        /// <summary>剛讀檔：一張紙寫著前面發生的事和現在要做的事，按一下就收起來</summary>
        void DrawRecap(float W, float H)
        {
            if (!StoryMode.On || !StoryGuide.Recap || TitleScreen.Active || StoryTown.Dark || MapTravel.Busy) { recapAt = Time.unscaledTime; return; }
            Reg(new Rect(0f, 0f, W, H));                  // 按一下只是收起來，不會讓艾倫走過去
            Rect r = new Rect(W * 0.5f - 310f, H * 0.5f - 170f, 620f, 340f);
            if (Event.current.type == EventType.Repaint)
            {
                PaperSheet(r, W, H);
                PlainLabel(new Rect(r.x, r.y + 20f, r.width, 34f), "前情提要", Ink, 24, false);
                var l = StoryGuide.SoFar();
                float y = r.y + 74f;
                for (int i = 0; i < l.Count; i++, y += 40f)
                {
                    if (Time.unscaledTime - recapAt < 0.35f + i * 0.45f) break;                // 一行一行出現
                    PlainLabel(new Rect(r.x + 46f, y, r.width - 92f, 30f), l[i], Ink, 16, true);
                }
                Fill(new Rect(r.x + 46f, r.yMax - 98f, r.width - 92f, 1f), new Color(0.30f, 0.20f, 0.12f, 0.25f));
                Mark(new Vector2(r.x + 54f, r.yMax - 74f), 32f);
                PlainLabel(new Rect(r.x + 72f, r.yMax - 90f, r.width - 118f, 32f), StoryGuide.Current.text, Brick, 17, true);
                PlainLabel(new Rect(r.x, r.yMax - 46f, r.width, 24f), "按一下繼續", InkSoft, 13, false);
            }
            if (Time.unscaledTime - recapAt > 0.6f && (GameInput.LeftDown || GameInput.KeyDown(GKey.Space))) StoryGuide.Recap = false;
        }

        /// <summary>小地圖上的水晶記號：一圈一圈往外擴</summary>
        void GuideOnMap(Rect m)
        {
            if (!StoryMode.On) return;
            Vector3 at; string label;
            if (!StoryGuide.Where(StoryGuide.Current, out at, out label) || Rooms.Here(at)) return;
            Vector2 c = MapPos(m, at);
            c.x = Mathf.Clamp(c.x, m.x + 5f, m.xMax - 5f); c.y = Mathf.Clamp(c.y, m.y + 5f, m.yMax - 5f);
            float k = Mathf.Repeat(Time.unscaledTime * 0.8f, 1f);
            UIArt.DrawCircle(c, 5f + k * 7f, new Color(GuideGold.r, GuideGold.g, GuideGold.b, 0.8f * (1f - k)), UIArt.Ring);
            Mark(c, 24f);
        }
    }
}
