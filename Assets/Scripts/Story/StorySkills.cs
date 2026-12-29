using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>在哪裡學會：讀書、打鬥之後、睡著的夢裡、營火旁邊</summary>
    public enum LearnAt { Book, Fight, Sleep, Fire, Story }

    /// <summary>一個招式怎麼學會：劇情要走到（ready）而且等級要夠（level），兩個都成立才行</summary>
    public class StoryLesson
    {
        public SkillId skill;
        public LearnAt at;
        public string book;         // 技能書的道具代號（at = Book 才有）
        public int level;
        public Func<bool> ready;    // 劇情走到了沒
        public string[] say;        // 讀書、回憶的那一段
        public string note, hint;   // 日記；還沒學會時技能視窗下面的提示
    }

    /// <summary>
    /// 新故事的招式跟著劇情一個一個學（第 30 批）：有的是別人給的書，有的是走到那一段劇情、等級也夠了，手自己想起來。
    /// 沒學會的招式不會出現在畫面上，也不能用技能點買。
    /// </summary>
    public static class StorySkills
    {
        const int FightKills = 3;      // 打倒幾隻以後才會想起來

        public static readonly StoryLesson[] All =
        {
            new StoryLesson
            {
                skill = SkillId.HeavySlash, at = LearnAt.Book, book = "book_bern", level = 1, ready = () => StoryMode.Has(1),
                hint = "武器店的伯恩，好像有東西要給我。",
                note = "伯恩的劍譜，第一頁。我還沒看完，手就自己舉起來了。",
                say = new[] { "旁白|《伯恩的劍譜》。第一頁畫著一個人，兩隻手舉著劍，用力往下砍。", "旁白|旁邊寫著：「不要想。重重地砍下去。」", "艾倫|……伯恩寫的東西，怎麼跟他講話一模一樣。", "旁白|還沒翻到第二頁，艾倫的手就自己舉了起來。姿勢跟畫上的人一模一樣。", "艾倫|奇怪。這一頁，我好像早就看過了。" },
            },
            new StoryLesson
            {
                skill = SkillId.StarShield, at = LearnAt.Book, book = "book_martha", level = 3, ready = () => StoryMode.Now >= StoryMode.Step.Evening,
                hint = "把大家的東西拿回去給瑪莎婆婆。",
                note = "婆婆的手記最後一頁被撕掉了。撕得很整齊，像是早就想好的。",
                say = new[] { "旁白|《月見草手記》。每一頁都夾著一片壓平的花瓣，聞起來是婆婆家的味道。", "旁白|「手放在心口，慢慢吐氣。想著你想保護的那個人。」", "艾倫|想保護的那個人……", "旁白|指尖亮了一下。淡淡的光像一層薄薄的殼，輕輕包住了艾倫。", "旁白|他想起了一張臉，可是怎麼看都看不清楚。", "旁白|手記的最後一頁被撕掉了。撕得很整齊，像是早就想好的。" },
            },
            new StoryLesson
            {
                skill = SkillId.CrescentWave, at = LearnAt.Fight, level = 4, ready = () => StoryMode.Now >= StoryMode.Step.Evening && StoryMode.Met.Contains("shepherd"),
                hint = "村外小徑的牧羊少年，好像很擔心他的羊。",
                note = "有個聲音教我怎麼揮劍。我不認得那個聲音，可是我的手認得。",
                say = new[] { "旁白|草不再動了。艾倫還舉著劍，喘著氣。", "艾倫|……剛剛那一下，劍明明沒有碰到牠。", "？？？|手腕放鬆一點。不是用力氣，是用想到的地方。……對，就是那樣。", "艾倫|誰？", "旁白|路上沒有人。可是握劍的手自己換了一個位置，像是被同一個人教過很多次。" },
            },
            new StoryLesson
            {
                skill = SkillId.SkyRend, at = LearnAt.Sleep, level = 5, ready = () => StoryMode.Greeted >= StoryFolk.All.Length,
                hint = "跟村裡的每個人都說過話以後，在旅店睡一覺。也許又會做夢。",
                note = "夢裡有一座很高的塔，有人在下面喊：「每一次都接住了吧？」",
                say = new[] { "旁白|這一次，夢裡沒有花。只有一座很高很高的塔，風從下面吹上來。", "？？？|跳下來！我會接住你！", "艾倫|真的接得住嗎！", "？？？|每一次都接住了吧？", "旁白|艾倫跳了下去。劍先碰到地面，整片大地跟著裂開。", "旁白|醒來的時候，手裡緊緊抓著的是枕頭。" },
            },
            new StoryLesson
            {
                skill = SkillId.FlameBurst, at = LearnAt.Fire, level = 6, ready = () => StoryMode.Now >= StoryMode.Step.Evening,
                hint = "小徑的營火燒得很旺。去旁邊坐一下吧。",
                note = "火繞著我畫了一個圈，一點都不燙。我以前轉給誰看過呢。",
                say = new[] { "旁白|柴火啪地爆開，一點火星落在劍上。沒有熄掉。", "艾倫|……不燙？", "旁白|火沿著劍刃慢慢往上爬，像是認得路。艾倫輕輕一轉，火就繞著他畫了一個圈。", "？？？|好漂亮。……欸，再一次。再轉一次給我看。", "艾倫|……我以前，轉給誰看過呢。" },
            },
            new StoryLesson
            {
                skill = SkillId.BladeDance, at = LearnAt.Story, level = 1, ready = () => false,      // 演到那一段才會學（StoryShow.Practice，第 31 批）
                hint = "薇拉在橋外等我。她說要看看我怎麼用劍。",
                note = "最後那幾下，我沒有在想。手自己一直往前。",
                say = new[] { "旁白|草叢安靜下來了。薇拉沒有放下弓，她在看艾倫的手。", "薇拉|剛剛最後那幾下。誰教你的？", "艾倫|……我不知道。我沒有在想，手就自己一直往前。", "薇拉|那不是打獵的劍，也不是村子裡的劍。", "旁白|艾倫又揮了一次。一下、兩下、三下，劍尖畫出來的光，像一朵一朵打開的花。" },
            },
            // ── 手上出現印記以後（第 33 批）──
            new StoryLesson
            {
                skill = SkillId.HuangLongKen, at = LearnAt.Sleep, level = 9, ready = () => StoryMode.Now >= StoryMode.Step.Road,
                hint = "回旅店睡一覺吧。最近的夢，越來越遠了。",
                note = "夢裡我叫那個人師父。醒來以後，連他的聲音是高是低都想不起來。",
                say = new[] { "旁白|夢裡在下雨。一個看不清楚臉的人站在很大的石門前面，背對著艾倫。", "？？？|把力氣收起來。不是丟出去，是收起來。收到劍變得很重很重為止。", "艾倫|收到什麼時候？", "？？？|收到你捨不得放為止。", "旁白|劍舉起來的那一刻，雲裡有什麼東西翻了一個身。金色的，好長好長。", "艾倫|……師父？", "旁白|那個人的肩膀動了一下。可是夢先醒了。" },
            },
            new StoryLesson
            {
                skill = SkillId.BunshinKen, at = LearnAt.Fight, level = 10, ready = () => StoryMode.Now >= StoryMode.Step.Road,
                hint = "打鬥的時候，手上的印記會發燙。那是什麼意思？",
                note = "打完架，我的影子有五個。只有一下子。",
                say = new[] { "旁白|最後一隻也跑掉了。艾倫低頭看地上的影子。", "旁白|影子有五個。", "艾倫|……咦？", "旁白|眨了眨眼，又只剩下一個。", "？？？|一個人打不過的時候，就多叫幾個自己來幫忙嘛。", "艾倫|這句話，是誰說的……", "旁白|手上的印記，輕輕燙了一下。" },
            },
            new StoryLesson
            {
                skill = SkillId.Omnislash, at = LearnAt.Sleep, level = 11, ready = () => StoryMode.Now >= StoryMode.Step.Road,
                hint = "有一個夢，艾倫好像一直在躲。",
                note = "夢裡我揮了十四下。對面的人沒有還手，還對我笑。這件事，我不敢跟莉雅說。",
                say = new[] { "旁白|這一次的夢沒有聲音。到處都是火，旗子一面一面倒下來。", "旁白|艾倫看見自己的手。比現在大，一次又一次地揮劍。十四下。他數得很清楚。", "旁白|對面站著的那個人，沒有還手。", "艾倫|（……為什麼不還手？）", "旁白|最後一劍落下去之前，那個人抬起頭，笑了一下。", "旁白|醒來的時候，枕頭是濕的。" },
            },
            new StoryLesson
            {
                skill = SkillId.StarBurst, at = LearnAt.Fire, level = 15, ready = () => StoryMode.Now >= StoryMode.Step.Road,
                hint = "小徑的營火還在燒。去那裡坐一下，閉上眼睛。",
                note = "星星聽得懂我說話。我還沒有告訴任何人。",
                say = new[] { "旁白|火快要熄了。艾倫閉上眼睛，卻看見滿滿的星星，低得像伸手就碰得到。", "艾倫|如果叫你們下來，你們會聽嗎？", "旁白|手上的印記亮了。最近的那一顆星星，也跟著亮了一下。", "旁白|然後是第二顆、第三顆。像是等這句話，等了好久。", "艾倫|……我沒有真的要你們下來喔。", "旁白|沒有人回答。可是睜開眼睛的時候，火堆上面還飄著一點一點的星光。" },
            },
        };

        /// <summary>夥伴的招式：故事走到了、等級也夠了，安靜的時候自己想起來（第 33 批）</summary>
        class MateLesson { public string who; public SkillId skill; public int level; public StoryMode.Step step; public string say; public MateLesson(string w, SkillId k, int l, StoryMode.Step s, string t) { who = w; skill = k; level = l; step = s; say = t; } }
        static readonly MateLesson[] mates =
        {
            new MateLesson("liya", SkillId.PurifyRain, 7, StoryMode.Step.Bridge, "莉雅小聲哼了一段歌，草上的露水跟著亮了起來。"),
            new MateLesson("liya", SkillId.StarPrayer, 8, StoryMode.Step.Mark, "莉雅看著艾倫手上的印記，兩隻手不知不覺握在一起，像在許願。"),
            new MateLesson("liya", SkillId.Sanctuary, 9, StoryMode.Step.Mark, "莉雅站過的地方，過了好久還留著一圈光。"),
            new MateLesson("liya", SkillId.TimeSlow, 10, StoryMode.Step.Road, "莉雅伸出手，一片落葉停在半空中，好一會兒才掉下來。"),
            new MateLesson("liya", SkillId.Meteor, 13, StoryMode.Step.Road, "莉雅抬頭看了一眼。天上那顆星星，好像認得她。"),
            new MateLesson("liya", SkillId.Revive, 14, StoryMode.Step.Road, "莉雅把一朵枯掉的花放在手心。再打開的時候，花開了。"),
            new MateLesson("liya", SkillId.Judgment, 16, StoryMode.Step.Road, "莉雅在睡夢裡，用沒有人聽過的語言，唸出了一整片星空的名字。"),
        };
        static float mateAt;

        /// <summary>夥伴想起一招（一次一招，隔一陣子才有下一招）</summary>
        static void MateTick()
        {
            if (Time.unscaledTime - mateAt < 25f) return;
            foreach (var l in mates)
            {
                var b = Party.Body(l.who);
                if (b == null || b.IsDead || StoryMode.Now < l.step || b.stats.baseLevel < l.level) continue;
                int i = (int)l.skill;
                if (b.skillLevels[i] > 0 && !HeroWeapons.Lent(i)) continue;
                mateAt = Time.unscaledTime;
                b.skillLevels[i] = Mathf.Max(1, b.skillLevels[i]); HeroWeapons.Own(i);
                if (b.Mine) b.AutoSlot(i);
                GameUI.Whisper(l.say + "（" + b.stats.charName + "想起了「" + SkillDatabase.Get(i).name + "」）");
                GameAudio.Sfx("levelup", 0.7f);
                KitFx.StarTurn(b.transform, false);
                return;
            }
        }

        /// <summary>已經拿到手的書</summary>
        public static readonly HashSet<string> Books = new HashSet<string>();
        static int kills;
        static bool told, giving;      // 說過「看得懂了」；正在拿書

        /// <summary>正在拿書，或有一段回憶馬上要出現</summary>
        public static bool Busy { get { return giving; } }

        public static void Reset() { Books.Clear(); kills = 0; told = giving = false; }

        static PlayerController P { get { return Party.Hero; } }      // 這些都是艾倫的招式（第 31 批）
        /// <summary>真的學會了；手上的武器借來的不算（第 33 批）</summary>
        static bool Knows(StoryLesson l) { return P.skillLevels[(int)l.skill] > 0 && !HeroWeapons.Lent((int)l.skill); }
        public static StoryLesson Of(string book) { return Array.Find(All, l => l.book != null && l.book == book); }

        /// <summary>這個地方現在會想起哪一招；沒有就是 null。回憶照順序來，一次只有一個</summary>
        public static StoryLesson Due(LearnAt at)
        {
            if (!StoryMode.On || P == null) return null;
            foreach (var l in All)
            {
                if (l.at == LearnAt.Book || Knows(l) || (l.at == LearnAt.Story && StoryMode.Now > StoryMode.Step.Practice)) continue;
                return l.at == at && l.ready() && P.stats.baseLevel >= l.level ? l : null;
            }
            return null;
        }

        /// <summary>背包裡看得懂、可是還沒學會的書</summary>
        public static StoryLesson Unread() { return Array.Find(All, l => l.book != null && Books.Contains(l.book) && !Knows(l) && P.stats.baseLevel >= l.level); }

        /// <summary>技能視窗最下面那一行：下一招要去哪裡、幾等</summary>
        public static string Hint()
        {
            foreach (var l in All)
                if (!Knows(l))
                {
                    string s = l.book != null && Books.Contains(l.book) ? "背包裡的《" + ItemDatabase.Get(l.book).name + "》還沒有學會。" : l.hint;
                    return s + (P.stats.baseLevel < l.level ? "（Lv " + l.level + " 才會懂）" : "");
                }
            return "剩下的招式，要等故事往下走才會想起來。";
        }

        /// <summary>學會一招：放進空的格子，寫進日記</summary>
        public static void Learn(StoryLesson l)
        {
            if (Knows(l)) return;
            if (!P.Mine) PlayerController.Control(P);      // 換回艾倫，才會放進他的 Q、E、R
            int i = (int)l.skill;
            P.skillLevels[i] = Mathf.Max(1, P.skillLevels[i]);
            HeroWeapons.Own(i);                            // 本來是武器借的，現在真的會了
            int k = P.AutoSlot(i);
            string name = SkillDatabase.Get(i).name.Split(' ')[0];
            Color c = l.skill == SkillId.HuangLongKen ? new Color(1f, 0.82f, 0.36f) : l.skill == SkillId.FlameBurst ? new Color(1f, 0.55f, 0.25f) : new Color(0.65f, 0.85f, 1f);
            Vector3 at = P.transform.position;
            SkillFx.Shockwave(at, c, 0.3f, 3.2f, 0.6f);
            SkillFx.Burst(at + Vector3.up, c, 34, 4f, 0.14f, 0.9f, -0.3f, true);
            SkillFx.Flash(at + Vector3.up * 1.6f, c, 6f, 4f, 0.5f);
            GameAudio.Sfx("levelup");
            GameUI.Whisper("學會了「" + name + "」。" + (k < 0 ? "打開技能視窗（K）就能放進技能欄。" : "按 " + PlayerController.SlotName(k) + " 使用。"));
            StoryMode.Note(l.note);
            StoryPace.Grow();
            SaveSystem.Save(P);
        }

        // ───────────────────────── 技能書 ─────────────────────────

        /// <summary>劇情走到了、書還沒拿到：拿到手，問要不要現在翻開</summary>
        static IEnumerator GiveBooks()
        {
            giving = true;
            foreach (var l in All)
            {
                if (l.book == null || Books.Contains(l.book) || !l.ready()) continue;
                Books.Add(l.book);
                P.inventory.Add(l.book, 1);
                GameAudio.Sfx("chest");
                yield return StageStory.Talk(new[] { "旁白|得到了《" + ItemDatabase.Get(l.book).name + "》。", "選擇|現在就翻開|先收進背包" });
                if (StageProgress.Choice == 1) yield return Reading(l);
            }
            giving = false;
        }

        /// <summary>背包裡按「翻開」</summary>
        public static void Read(string book)
        {
            var l = Of(book);
            if (l == null || StageStory.Active || GameUI.Instance == null) return;
            GameUI.Instance.StartCoroutine(Reading(l));
        }

        static IEnumerator Reading(StoryLesson l)
        {
            if (!Knows(l) && P.stats.baseLevel < l.level)
            {
                yield return StageStory.Talk(new[] { "旁白|字都看得懂，圖也看得懂。可是手一點反應都沒有。", "艾倫|……再走遠一點，也許就會懂了。（Lv " + l.level + " 才學得會）" });
                yield break;
            }
            yield return StageStory.Talk(l.say);
            Learn(l);
        }

        // ───────────────────────── 回憶 ─────────────────────────

        public static void Killed() { if (StoryMode.On) kills++; }

        /// <summary>每一幀看一次：打完了、旁邊也沒有怪物，就想起來</summary>
        public static void Tick()
        {
            if (P == null || P.IsDead || StageStory.Active || StoryGuide.Recap || MapTravel.Busy || Rooms.Busy || P.InFight) return;
            if (giving) return;
            if (Array.Exists(All, l => l.book != null && !Books.Contains(l.book) && l.ready())) { GameUI.Instance.StartCoroutine(GiveBooks()); return; }
            var b = Array.Find(All, l => l.book != null && Books.Contains(l.book) && !Knows(l));
            if (b != null && P.stats.baseLevel < b.level) told = true;
            else if (b != null && told) { told = false; GameUI.Whisper("現在應該看得懂《" + ItemDatabase.Get(b.book).name + "》了。"); }
            MateTick();
            if (kills < FightKills || StoryMode.Peaceful) return;
            var f = Due(LearnAt.Fight);
            if (f != null) { kills = 0; GameUI.Instance.StartCoroutine(Remember(f)); }
        }

        /// <summary>回憶的那一段，說完就學會</summary>
        public static IEnumerator Remember(StoryLesson l) { P.StopForDoor(); yield return StageStory.Talk(l.say); Learn(l); }

        // ───────────────────────── 存檔 ─────────────────────────

        public static void Import(StorySave d, PlayerController p)
        {
            Reset();
            if (d != null) foreach (var x in d.books ?? new string[0]) Books.Add(x);
            if (d == null || d.taught == 0) Forget(p);
            int heal = (int)SkillId.Heal, shield = (int)SkillId.StarShield;      // 第 33 批以前：婆婆的手記教的是療癒，現在是星魂護盾
            if (p.skillLevels[heal] > 0) { p.skillLevels[shield] = Mathf.Max(p.skillLevels[shield], p.skillLevels[heal]); p.skillLevels[heal] = 0; }
        }

        /// <summary>第 30 批以前的存檔、新的旅程：劍士的招式從頭學；用掉的技能點還給玩家</summary>
        public static void Forget(PlayerController p)
        {
            for (int i = 0; i < p.skillLevels.Length; i++)
            {
                if (!JobDatabase.Allows(0, i)) continue;
                p.stats.skillPoints += Mathf.Max(0, p.skillLevels[i] - 1);
                p.skillLevels[i] = 0;
            }
        }
    }

    /// <summary>
    /// 等級跟著故事走（第 30 批）：每一段劇情有一個適合的等級，走到了就升到那裡，不用停下來刷怪。
    /// 落後的時候打怪經驗比較多，超前以後很少，所以也不會一口氣練到太強。
    /// </summary>
    public static class StoryPace
    {
        /// <summary>故事走到現在，適合幾等</summary>
        public static int Target
        {
            get
            {
                if (StoryMode.Now <= StoryMode.Step.Morning) return 1;
                if (StoryMode.Now < StoryMode.Step.Evening) return 2;
                var p = Party.Hero;
                int t = 3;
                if (StoryMode.Greeted >= StoryFolk.All.Length) t++;
                if (p != null && p.skillLevels[(int)SkillId.CrescentWave] > 0) t++;
                if (p != null && p.skillLevels[(int)SkillId.SkyRend] > 0) t++;
                if (p != null && StoryMode.Now >= StoryMode.Step.Road)      // 印記以後又想起來的招式（第 33 批）
                    foreach (var k in new[] { SkillId.HuangLongKen, SkillId.BunshinKen, SkillId.Omnislash }) if (p.skillLevels[(int)k] > 0 && !HeroWeapons.Lent((int)k)) t++;
                if (StoryMode.Now >= StoryMode.Step.Lantern) t++;      // 祭典、石橋（第 31 批）
                if (StoryMode.Now >= StoryMode.Step.Bridge) t++;
                if (StoryMode.Now >= StoryMode.Step.Mark) t++;
                return t;
            }
        }

        /// <summary>打怪的經驗乘多少</summary>
        public static float Rate(int level) { int d = level - Target; return d < 0 ? 1.6f : d == 0 ? 1f : d == 1 ? 0.3f : 0.1f; }

        public static long Scale(long exp) { return !StoryMode.On || exp <= 0 ? exp : Math.Max(1L, (long)(exp * Rate(PlayerController.Instance.stats.baseLevel))); }

        /// <summary>劇情往前走了：不夠的等級補上來</summary>
        public static void Grow()
        {
            var p = PlayerController.Instance;
            if (!StoryMode.On || p == null) return;
            long need = 0;
            for (int l = p.stats.baseLevel; l < Target; l++) need += 15L * l * l + 35L * l;
            if (need > p.stats.baseExp) p.GainExp(need - p.stats.baseExp);
        }

        /// <summary>認識一個人：這一級的五分之一</summary>
        public static void Meet()
        {
            var p = PlayerController.Instance;
            if (StoryMode.On && p != null && p.stats.baseLevel < Target) p.GainExp(p.stats.ExpToNext / 5);
        }
    }
}
