using System;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>關卡裡的一區：怪物分好幾波出現在 centerX 附近，全部打倒後 gateX 的黑晶石結界才會打開</summary>
    public class StageArea
    {
        public float centerX, gateX;
        public string[][] waves;

        /// <summary>每一波寫成 "puru*5 meadow_rabbit*2"（怪物 id * 數量）</summary>
        public StageArea(float centerX, float gateX, params string[] waves)
        {
            this.centerX = centerX;
            this.gateX = gateX;
            this.waves = new string[waves.Length][];
            for (int i = 0; i < waves.Length; i++)
            {
                var list = new System.Collections.Generic.List<string>();
                foreach (var part in waves[i].Split(' '))
                {
                    var kv = part.Split('*');
                    for (int n = kv.Length > 1 ? int.Parse(kv[1]) : 1; n > 0; n--) list.Add(kv[0]);
                }
                this.waves[i] = list.ToArray();
            }
        }
    }

    /// <summary>一個關卡的設定。mapId = null 表示還在製作</summary>
    public class StageInfo
    {
        public int no;
        public string place, boss, hint;
        public string mapId, bossId;
        public StageArea[] areas = new StageArea[0];
        public float restX, bossGateX, bossX;      // 補給點、魔王場入口、魔王場中央
        public float north = 21f;                  // 路線北邊到哪裡（第 4、7 關北邊是海）
        public float parTime = 360f;               // 幾秒內打完才有 S
        // 第一次過關的獎勵：技能（可以好幾個）、裝備、金幣
        public int[] rewardSkills = new int[0];
        public string rewardItem;
        public int rewardCoins;
        public bool Ready { get { return mapId != null; } }
    }

    public static class StageDatabase
    {
        public const int Count = 10;

        static readonly StageInfo[] stages =
        {
            new StageInfo
            {
                no = 1, place = "風車村", boss = "噗嚕王", hint = "看到紅圈就離開，或用空白鍵翻滾",
                mapId = "stage1", bossId = "puru_king",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "puru*5", "puru*4 green_worm*3", "green_worm*4 puru*4"),
                    new StageArea(-14f, -3f, "meadow_rabbit*5", "orange_puru*4 green_worm*3", "meadow_rabbit*4 orange_puru*4", "orange_puru*5 meadow_rabbit*4"),
                    new StageArea(8f, 19f, "big_fly*5", "orange_puru*4 big_fly*3", "meadow_rabbit*4 big_fly*4", "boar_elite puru*4"),   // 最後一波有小頭目
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 600f,
                rewardSkills = new[] { (int)SkillId.CrescentWave }, rewardCoins = 300,
            },
            new StageInfo
            {
                no = 2, place = "東方草原", boss = "蠻牙", hint = "躲在大石頭後面，引牠撞上去",
                mapId = "stage2", bossId = "boar_king",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "meadow_rabbit*6", "boar_cub*3 meadow_rabbit*4", "boar_cub*6"),
                    new StageArea(-14f, -3f, "grasshopper*5", "big_fly*5 boar_cub*3", "grasshopper*4 boar_cub*3", "boar_cub*4 grasshopper*4"),
                    new StageArea(8f, 19f, "big_fly*8", "grasshopper*6", "boar_cub*4 grasshopper*4", "grasshopper_elite grasshopper*4"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 600f,
                rewardSkills = new[] { (int)SkillId.FlameBurst }, rewardItem = "cutter", rewardCoins = 500,
            },
            new StageInfo
            {
                no = 3, place = "森林樹屋村", boss = "巨蟲母后", hint = "先打破蛋、清掉小蟲，再打母后",
                mapId = "stage3", bossId = "bug_queen",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "moss_worm*5", "big_fly*5 moss_worm*3", "moss_worm*4 venom_fly*3"),
                    new StageArea(-14f, -3f, "venom_fly*5", "grasshopper*4 moss_worm*3", "venom_fly*4 moss_worm*4", "grasshopper*4 venom_fly*4"),
                    new StageArea(8f, 19f, "moss_worm*7", "venom_fly*6", "grasshopper*4 moss_worm*4", "worm_elite venom_fly*4"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 660f,
                rewardSkills = new[] { (int)SkillId.Heal, (int)SkillId.WindCutter }, rewardCoins = 700,
            },
            new StageInfo
            {
                no = 4, place = "黃昏的燈塔港", boss = "夜影", hint = "分身沒有影子，腳下有影子的才是真身",
                mapId = "stage4", bossId = "night_shade", north = 11.5f,
                areas = new[]
                {
                    new StageArea(-37f, -25f, "sea_puru*6", "bandit*3 sea_puru*3", "bandit*5"),
                    new StageArea(-14f, -3f, "venom_fly*6", "bandit*4 sea_puru*3", "bandit*3 venom_fly*2 echo_thief", "sea_puru*4 bandit*4"),
                    new StageArea(8f, 19f, "bandit*6", "sea_puru*4 venom_fly*4", "bandit*4 venom_fly*2 echo_thief", "bandit_elite bandit*4"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 660f,
                rewardSkills = new[] { (int)SkillId.SkyRend, (int)SkillId.BunshinKen }, rewardItem = "jacket", rewardCoins = 900,
            },
            new StageInfo
            {
                no = 5, place = "山上石屋村", boss = "銀牙", hint = "連撲三次後會喘氣，那時再打",
                mapId = "stage5", bossId = "silver_fang",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "mountain_boar*5", "cliff_hopper*4 mountain_boar*3", "wolf_gray*5"),
                    new StageArea(-14f, -3f, "cliff_hopper*6", "wolf_gray*4 cliff_hopper*3", "mountain_boar*4 wolf_gray*3", "wolf_gray*4 echo_axe"),
                    new StageArea(8f, 19f, "mountain_boar*6", "cliff_hopper*4 wolf_gray*4", "wolf_gray*3 mountain_boar*3 echo_axe", "wolf_elite wolf_gray*4"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 660f,
                rewardSkills = new[] { (int)SkillId.GoldenDragon }, rewardItem = "sword", rewardCoins = 1200,
            },
            new StageInfo
            {
                no = 6, place = "深夜的森林", boss = "蝕翼", hint = "毒霧來的時候，待在綠色圈圈裡",
                mapId = "stage6", bossId = "blight_wing",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "glow_worm*6", "dark_rabbit*4 glow_worm*3", "dark_rabbit*6"),
                    new StageArea(-14f, -3f, "mist_fly*6", "dark_rabbit*4 mist_fly*3", "glow_worm*3 mist_fly*3 echo_archer", "dark_rabbit*5 mist_fly*3"),
                    new StageArea(8f, 19f, "glow_worm*7", "mist_fly*7", "dark_rabbit*4 glow_worm*3 echo_archer", "fly_elite mist_fly*4"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 660f,
                rewardSkills = new[] { (int)SkillId.BladeDance, (int)SkillId.FrostLance }, rewardCoins = 1500,
            },
            new StageInfo
            {
                no = 7, place = "暴風雨的港口", boss = "雷歐", hint = "他詠唱時，趕快打他 8 下來中斷",
                mapId = "stage7", bossId = "leo", north = 11.5f,
                areas = new[]
                {
                    new StageArea(-37f, -25f, "storm_puru*6", "pirate*3 storm_puru*3", "apprentice*3 storm_puru*3"),
                    new StageArea(-14f, -3f, "pirate*5", "apprentice*4 storm_puru*2", "pirate*4 apprentice*2", "storm_puru*4 apprentice*2 echo_mage"),
                    new StageArea(8f, 19f, "pirate*6", "apprentice*5", "storm_puru*3 pirate*3 echo_mage", "mage_elite pirate*3 apprentice*1"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 720f,
                rewardSkills = new[] { (int)SkillId.HuangLongKen, (int)SkillId.StormCall, (int)SkillId.ChainLightning }, rewardCoins = 1800,
            },
            new StageInfo
            {
                no = 8, place = "雪山山頂", boss = "霜牙巨人", hint = "暴風雪來的時候，躲到冰柱後面",
                mapId = "stage8", bossId = "frost_giant",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "ice_puru*6", "snow_hare*4 ice_puru*3", "snow_wolf*5"),
                    new StageArea(-14f, -3f, "snow_hare*6", "snow_wolf*4 snow_hare*3", "ice_puru*4 snow_wolf*3", "snow_hare*3 snow_wolf*3 echo_sword"),
                    new StageArea(8f, 19f, "snow_wolf*6", "ice_puru*5 snow_hare*4", "snow_wolf*3 snow_hare*3 echo_sword", "ice_mane snow_wolf*3 ice_puru*2"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 720f,
                rewardSkills = new[] { (int)SkillId.GlacialSpike }, rewardCoins = 2000,
            },
            new StageInfo
            {
                no = 9, place = "天空祭壇", boss = "墮天使噗嚕", hint = "撿起三根光之羽毛，打破牠的護盾",
                mapId = "stage9", bossId = "fallen_angel",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "cloud_puru*6", "halo_fly*4 cloud_puru*3", "stray_priest*3 cloud_puru*3"),
                    new StageArea(-14f, -3f, "halo_fly*6", "stray_priest*3 halo_fly*3", "cloud_puru*5 halo_fly*3", "stray_priest*3 cloud_puru*2 echo_priest"),
                    new StageArea(8f, 19f, "halo_fly*7", "stray_priest*4 halo_fly*3", "cloud_puru*4 stray_priest*2 echo_priest", "altar_guard stray_priest*2 halo_fly*3"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 780f,
                rewardSkills = new[] { (int)SkillId.Meteor }, rewardCoins = 2200,
            },
            new StageInfo
            {
                no = 10, place = "魔王城", boss = "諾克斯", hint = "打中大流星，把它打回去給他",
                mapId = "stage10", bossId = "nox",
                areas = new[]
                {
                    new StageArea(-37f, -25f, "void_puru*6", "shade_knight*3 void_puru*3", "shade_mage*3 void_puru*3"),
                    new StageArea(-14f, -3f, "shade_knight*5", "shade_mage*3 shade_knight*3", "void_puru*5 shade_mage*3", "shade_knight*2 shade_mage*2 echo_sword_x echo_axe_x"),
                    new StageArea(8f, 19f, "shade_knight*6", "shade_mage*5 void_puru*2", "echo_sword_x echo_archer_x echo_mage_x echo_priest_x echo_thief_x echo_axe_x", "shade_general shade_knight*3 shade_mage*2"),
                },
                restX = 24.5f, bossGateX = 30f, bossX = 43f, parTime = 930f,
                rewardSkills = new[] { (int)SkillId.Omnislash, (int)SkillId.Nova }, rewardCoins = 3000,
            },
        };

        public static StageInfo Get(int no) { return no >= 1 && no <= Count ? stages[no - 1] : null; }
    }

    /// <summary>闖關進度（寫在闖關存檔裡）</summary>
    [Serializable]
    public class StageSave
    {
        public int unlocked;        // 開放到第幾關（舊存檔是 0，當作 1）
        public int[] rank;          // 每關最好的評價：0 沒過、1 = B、2 = A、3 = S
        public float[] bestTime;    // 每關最快秒數
        public int[] top;           // 每關打贏的最高難度：0 沒過、1 普通、2 困難、3 極限
        public int[] rankMore;      // 困難、極限主線的評價：每關兩格
        public int[] seen;          // 看過的劇情：1 進關、2 魔王登場、4 打贏以後、8 道別、16 尾聲（後兩個只有第 10 關）
        public int story;           // 看過的是第幾版劇情（以前的存檔是 0）
        public int chapter, packs;  // 第 1 章做到哪裡、打完的怪物（ChapterOne.cs，第 24 批）
        public int stars, choice;   // 撿到的紙星星、那一夜的選擇（0 還沒選、1 還給他、2 讓它睡著）
    }

    public static class StageProgress
    {
        public static int Unlocked = 1;
        public static readonly int[] Rank = new int[StageDatabase.Count];
        public static readonly float[] BestTime = new float[StageDatabase.Count];
        public static readonly int[] Top = new int[StageDatabase.Count];
        public static readonly int[] RankMore = new int[StageDatabase.Count * 2];
        public static readonly int[] Seen = new int[StageDatabase.Count];
        public static readonly string[] RankName = { "", "B", "A", "S" };
        public static int Chapter, Packs, Stars, Choice;   // 第 1 章（第 24 批）

        public static void Reset()
        {
            Unlocked = 1;
            Array.Clear(Rank, 0, Rank.Length);
            Array.Clear(BestTime, 0, BestTime.Length);
            Array.Clear(Top, 0, Top.Length);
            Array.Clear(RankMore, 0, RankMore.Length);
            Array.Clear(Seen, 0, Seen.Length);
            Chapter = Packs = Stars = Choice = 0;
        }

        /// <summary>第 1 章從頭開始（打贏了、選了重看劇情）；紙星星和選擇留著</summary>
        public static void RestartChapter() { Chapter = Packs = 0; }

        public static StageSave Export()
        {
            return new StageSave { unlocked = Unlocked, rank = (int[])Rank.Clone(), bestTime = (float[])BestTime.Clone(), top = (int[])Top.Clone(), rankMore = (int[])RankMore.Clone(), seen = (int[])Seen.Clone(), story = StageStory.Version, chapter = Chapter, packs = Packs, stars = Stars, choice = Choice };
        }

        public static void Import(StageSave s)
        {
            Reset();
            if (s == null) return;
            Unlocked = Mathf.Clamp(s.unlocked, 1, StageDatabase.Count);
            if (s.rank != null) for (int i = 0; i < Rank.Length && i < s.rank.Length; i++) Rank[i] = Mathf.Clamp(s.rank[i], 0, 3);
            if (s.bestTime != null) for (int i = 0; i < BestTime.Length && i < s.bestTime.Length; i++) BestTime[i] = s.bestTime[i];
            if (s.top != null) for (int i = 0; i < Top.Length && i < s.top.Length; i++) Top[i] = Mathf.Clamp(s.top[i], 0, 3);
            if (s.rankMore != null) for (int i = 0; i < RankMore.Length && i < s.rankMore.Length; i++) RankMore[i] = Mathf.Clamp(s.rankMore[i], 0, 3);
            if (s.seen != null && s.story >= StageStory.Version) for (int i = 0; i < Seen.Length && i < s.seen.Length; i++) Seen[i] = s.seen[i];   // 劇情改版了：舊的不算看過
            Chapter = s.chapter; Packs = s.packs; Stars = s.stars; Choice = Mathf.Clamp(s.choice, 0, 2);
            for (int i = 0; i < Top.Length; i++) if (Rank[i] > 0) Top[i] = Mathf.Max(Top[i], 1);   // 以前的存檔：打過就算普通過關
        }

        /// <summary>記錄過關，回傳是不是第一次過這關</summary>
        public static bool Clear(int no, int rank, float time)
        {
            int i = no - 1;
            bool first = Rank[i] == 0;
            Rank[i] = Mathf.Max(Rank[i], rank);
            if (first || time < BestTime[i]) BestTime[i] = time;
            Unlocked = Mathf.Clamp(Mathf.Max(Unlocked, no + 1), 1, StageDatabase.Count);
            Top[i] = Mathf.Max(Top[i], 1);
            return first;
        }

        /// <summary>這個難度能不能打：普通看關卡有沒有開放，困難和極限要先打贏前一個難度</summary>
        public static bool Open(int no, int diff) { return no >= 1 && no <= Unlocked && (diff == 0 || Top[no - 1] >= diff); }

        /// <summary>主線在這個難度的評價，0 = 還沒過</summary>
        public static int RankOf(int no, int diff) { return diff == 0 ? Rank[no - 1] : RankMore[(no - 1) * 2 + diff - 1]; }

        /// <summary>記錄困難、極限和討伐過關，回傳是不是第一次打贏這個難度</summary>
        public static bool ClearMore(int no, int diff, int rank, bool hunt)
        {
            int k = (no - 1) * 2 + diff - 1;
            if (!hunt && diff > 0) RankMore[k] = Mathf.Max(RankMore[k], rank);
            if (Top[no - 1] > diff) return false;
            Top[no - 1] = diff + 1;
            return true;
        }

        /// <summary>技能點能不能升這個技能：闖關時還沒學會的技能要打贏魔王才拿得到</summary>
        public static bool CanLearn(int level) { return !SaveSystem.Adventure || level > 0; }
    }
}
