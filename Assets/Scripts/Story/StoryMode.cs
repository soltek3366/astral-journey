using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>新故事的進度（存在 story_save.json 裡，舊版十關的存檔沒有這一段）</summary>
    [Serializable]
    public class StorySave
    {
        public int step;                        // 劇情走到哪裡（StoryMode.Step）
        public int errands;                     // 替瑪莎婆婆拿了哪幾樣（位元：1 釘子、2 彩布、4 燈籠紙）
        public string[] met = new string[0];    // 跟誰說過話
        public string[] diary = new string[0];  // 日記
        public string[] seen = new string[0];   // 走過的地圖
        public float hour = 8f;                 // 現在幾點
        public int taught;                      // 1 = 招式跟著劇情學（第 30 批）；舊存檔是 0
        public string[] books = new string[0];  // 拿到的技能書
        public string[] scenes = new string[0]; // 演過的接戲（StoryGuide）
        public MemberSave[] members = new MemberSave[0]; // 夥伴（Party.cs，第 31 批）
        public string lead = "";                // 正在操作哪個夥伴；空的 = 艾倫
        public int wish;                        // 燈籠上寫了什麼：1 世界的盡頭、2 自己是誰、3 明年也在一起
        public string[] masterId = new string[0];   // 專屬武器熟練了多少（HeroWeapons，第 33 批）
        public int[] masterHit = new int[0];
        public int[] lent = new int[0];             // 拿著武器才會的招式
    }

    /// <summary>
    /// 《星界旅程》新故事（第 28 批）。On = 正在玩新故事，存檔另外放，舊版十關完全不受影響。
    /// 沒有傳送門、沒有選關卡：走到路的盡頭就到下一張地圖。
    /// </summary>
    public static class StoryMode
    {
        /// <summary>劇情的步驟（順序不要改，存檔記的是編號）</summary>
        public enum Step { Dream, Morning, Errands, Return, Evening, Moons, Practice, Lantern, Fallen, Bridge, Mark, Road }

        static bool on;
        /// <summary>正在玩新故事。打開時主線冒險的介面（SaveSystem.Adventure）也一起用</summary>
        public static bool On { get { return on; } set { on = value; PlayerController.ResetSlots(); SkillDatabase.StoryNames(value); if (value) { SaveSystem.Adventure = true; PlayerController.ActionMode = true; } } }

        public const string Hero = "艾倫";

        public static Step Now;
        public static int Errands;
        /// <summary>燈籠上寫的願望（1～3，0 = 還沒寫），之後的故事會提到</summary>
        public static int Wish;
        public static readonly HashSet<string> Met = new HashSet<string>();
        public static readonly List<string> Diary = new List<string>();
        public static readonly HashSet<string> Seen = new HashSet<string>();
        /// <summary>換地圖後面向哪邊（度）；負的 = 不管</summary>
        public static float ArriveYaw = -1f;

        /// <summary>存檔點、倒下之後醒來的地方：新故事是旅店門口，舊版是微風湖畔</summary>
        public static string Home { get { return On ? StoryScene.Village : MapRegistry.Town; } }
        public static Vector3 HomeAt { get { return On ? StoryScene.InnDoor : GameManager.SpawnPoint; } }

        /// <summary>村子裡不能拔劍</summary>
        public static bool Peaceful { get { return On && MapRegistry.Current != null && MapRegistry.Current.id == StoryScene.Village; } }

        static float scold = -99f;
        /// <summary>在村子裡按了攻擊或技能：不出招，隔一陣子提醒一次。回傳 true = 擋下來了</summary>
        public static bool Sheathed()
        {
            if (!Peaceful) return false;
            if (Time.unscaledTime - scold > 7f) { scold = Time.unscaledTime; GameUI.Whisper("在村子裡，劍要好好收著。"); }
            return true;
        }

        public static void Reset() { Now = Step.Dream; Errands = Wish = 0; Met.Clear(); Diary.Clear(); Seen.Clear(); StorySkills.Reset(); StoryGuide.Reset(); HeroWeapons.Reset(); PlayerController.Soul = 0f; DayCycle.Hour = 7.5f; }

        public static StorySave Export()
        {
            if (!On) return null;
            var m = new string[Met.Count]; Met.CopyTo(m); var s = new string[Seen.Count]; Seen.CopyTo(s);
            var b = new string[StorySkills.Books.Count]; StorySkills.Books.CopyTo(b);
            var g = new string[StoryGuide.Played.Count]; StoryGuide.Played.CopyTo(g);
            var d = new StorySave { step = (int)Now, errands = Errands, met = m, diary = Diary.ToArray(), seen = s, hour = DayCycle.Hour, taught = 1, books = b, scenes = g, members = Party.Export(), lead = PlayerController.Instance != null ? PlayerController.Instance.memberId : null, wish = Wish };
            HeroWeapons.Export(d);
            return d;
        }

        public static void Import(StorySave d)
        {
            if (!On || d == null) return;
            Reset();
            Now = (Step)Mathf.Clamp(d.step, 0, (int)Step.Road); Errands = d.errands; Wish = d.wish;
            foreach (var x in d.met ?? new string[0]) Met.Add(x);
            foreach (var x in d.seen ?? new string[0]) Seen.Add(x);
            foreach (var x in d.scenes ?? new string[0]) StoryGuide.Played.Add(x);
            HeroWeapons.Import(d);
            Diary.AddRange(d.diary ?? new string[0]);
            DayCycle.Hour = d.hour;
        }

        /// <summary>寫進日記（同一句不會寫兩次）</summary>
        public static void Note(string text)
        {
            if (string.IsNullOrEmpty(text) || Diary.Contains(text)) return;
            Diary.Add(text);
            GameManager.Log("日記多了一行。", new Color(1f, 0.93f, 0.72f));
        }

        /// <summary>新的故事：艾倫，劍士，不能轉職</summary>
        public static void NewHero(PlayerController p)
        {
            p = Party.Clear() ?? p;             // 夥伴還沒遇到（第 31 批）
            p.NewCharacter();
            Reset();
            p.stats.charName = Hero;
            StorySkills.Forget(p);              // 招式跟著劇情一個一個學（第 30 批）
            PlayerController.ClearStorySlots();
            p.stats.coins = 200;
            p.inventory = new Inventory();
            p.inventory.Add("red_potion", 5); p.inventory.Add("apple", 3);
            p.inventory.Add("knife", 1); p.inventory.Add("cotton_shirt", 1);
            p.Equip("knife"); p.Equip("cotton_shirt");
            p.RecalcEquip();
            p.stats.hp = p.stats.MaxHP; p.stats.sp = p.stats.MaxSP;
        }

        /// <summary>左上那一行：現在要做什麼</summary>
        public static string Goal { get { return StoryGuide.Current.text; } }   // 第 30 批：搬到 StoryGuide.cs，跟畫面上的記號用同一份

        /// <summary>跟村裡的幾個人說過話了</summary>
        public static int Greeted { get { int n = 0; foreach (var f in StoryFolk.All) if (Met.Contains(f.id)) n++; return n; } }

        public static bool Has(int errand) { return (Errands & errand) != 0; }
        public static void Got(int errand, string what)
        {
            Errands |= errand;
            GameAudio.Sfx("chest"); GameUI.Whisper("拿到了" + what + "。");
            if (Errands == 7 && Now == Step.Errands) Now = Step.Return;
            StoryPace.Grow();
        }
    }
}
