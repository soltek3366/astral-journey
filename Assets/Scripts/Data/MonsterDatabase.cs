using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    public enum MonsterModel { Puru, Rabbit, Larva, Bug, Insect, Pig, Wolf, Angel }

    public struct DropEntry
    {
        public string itemId;
        public float chance; // 0~1

        public DropEntry(string id, float c)
        {
            itemId = id;
            chance = c;
        }
    }

    public class MonsterData
    {
        public string id;
        public string name;
        public int level;
        public int hp;
        public int atk;
        public int def;
        public int flee;
        public int hit;
        public int exp;
        public float moveSpeed = 2.5f;
        public float attackRange = 1.6f;
        public float attackDelay = 1.8f;
        public bool aggressive;
        public bool flying;
        public bool isBoss;
        public string character;       // 用 3D 人物模型（電腦訓練家），null = 一般怪物
        public string weapon;          // 人物手上拿的武器（道具 id），null = 空手
        public string look;            // 借用哪一隻怪物的 3D 模型，null = 用自己的 id
        public bool elite;             // 關卡的小頭目
        public int caster;             // 會丟火球的小怪：一次幾顆，0 = 不會
        public bool echo;              // 星影：旅人的影子，身上有屬性的光（第 19 批）
        public Color tint = Color.white;   // 3D 模型染色
        public MonsterModel model;
        public Color color = Color.white;
        public float scale = 1f;
        public DropEntry[] drops = new DropEntry[0];

        /// <summary>複製一份來改數值，原本的不會變</summary>
        public MonsterData Copy() { return (MonsterData)MemberwiseClone(); }
    }

    /// <summary>怪物資料表（簡化的數值）。</summary>
    public static class MonsterDatabase
    {
        static Dictionary<string, MonsterData> mobs;

        public static MonsterData Get(string id)
        {
            Ensure();
            MonsterData d;
            return mobs.TryGetValue(id, out d) ? d : null;
        }

        /// <summary>所有怪物的代號</summary>
        public static IEnumerable<string> Ids { get { Ensure(); return mobs.Keys; } }

        static void Add(MonsterData d) { mobs[d.id] = d; }

        // ───────────────────────── 星影（第 19 批） ─────────────────────────
        // 碎片記住了旅人們的樣子，變成影子站在路上：六個職業的新人物當敵人，身上有屬性的光（EchoAura.cs）。
        // 每一種先在一關出現，第 10 關六個一起來（代號後面加 _x，比較強）。

        static void Echo(string job, string name, Color tint, float speed, float range, float delay, int caster, string weapon, int lv, int hp, int atk, int def, int exp)
        {
            AddEcho("echo_" + job, "hero_" + job, name, tint, speed, range, delay, caster, weapon, lv, hp, atk, def, exp);
            AddEcho("echo_" + job + "_x", "hero_" + job, name, tint, speed, range, delay, caster, weapon.Substring(0, weapon.Length - 2) + "11", 33, job == "axe" || job == "sword" ? 1950 : 1500, job == "axe" ? 64 : 60, job == "axe" ? 12 : 9, 640);
        }

        static void AddEcho(string id, string model, string name, Color tint, float speed, float range, float delay, int caster, string weapon, int lv, int hp, int atk, int def, int exp)
        {
            Add(new MonsterData
            {
                id = id, name = name, level = lv, hp = hp, atk = atk, def = def, flee = 14 + lv, hit = 18 + lv * 2, exp = exp,
                moveSpeed = speed, attackRange = range, attackDelay = delay, aggressive = true, caster = caster, echo = true,
                character = model, weapon = weapon, tint = tint, color = tint, scale = model == "hero_axe" ? 1.04f : 0.96f,
                drops = new[] { new DropEntry("yellow_potion", 0.12f), new DropEntry("blue_potion", 0.10f) }
            });
        }

        static void Ensure()
        {
            if (mobs != null) return;
            mobs = new Dictionary<string, MonsterData>();

            Echo("thief", "星影・霧隱行者", new Color(0.72f, 0.88f, 1.06f), 4.1f, 1.9f, 1.4f, 0, "dagger_04", 15, 800, 37, 5, 250);     // 第 4 關
            Echo("axe", "星影・熔岩鍛衛", new Color(1.05f, 0.80f, 0.74f), 3.1f, 2.3f, 2.0f, 0, "axe_05", 18, 1200, 44, 9, 340);           // 第 5 關
            Echo("archer", "星影・風羽獵手", new Color(0.82f, 1.00f, 0.86f), 3.4f, 1.6f, 1.8f, 1, "bow_06", 21, 1050, 45, 6, 420);        // 第 6 關
            Echo("mage", "星影・蝕月術士", new Color(0.86f, 0.78f, 1.05f), 3.0f, 1.6f, 1.8f, 2, "staff_07", 24, 1200, 49, 6, 500);        // 第 7 關
            Echo("sword", "星影・晨星騎士", new Color(0.84f, 0.90f, 1.08f), 3.8f, 2.2f, 1.6f, 0, "sword_08", 27, 1650, 55, 10, 620);     // 第 8 關
            Echo("priest", "星影・花庭祈者", new Color(1.05f, 0.92f, 0.96f), 3.0f, 1.6f, 1.8f, 1, "staff_09", 30, 1600, 56, 8, 700);      // 第 9 關

            Add(new MonsterData
            {
                id = "puru", name = "噗嚕", level = 1, hp = 50, atk = 7, def = 0, flee = 6, hit = 10, exp = 27,
                moveSpeed = 2.2f, model = MonsterModel.Puru, color = new Color(1f, 0.55f, 0.7f), scale = 0.9f,
                drops = new[] { new DropEntry("jelly_crystal", 0.7f), new DropEntry("apple", 0.15f), new DropEntry("slime_goo", 0.05f), new DropEntry("knife", 0.01f) }
            });
            Add(new MonsterData
            {
                id = "puru_king", name = "噗嚕王", level = 5, hp = 3000, atk = 17, def = 2, flee = 5, hit = 40, exp = 420,
                moveSpeed = 2f, isBoss = true, look = "puru", model = MonsterModel.Puru, color = new Color(1f, 0.45f, 0.65f), scale = 3f
            });
            Add(new MonsterData
            {
                id = "boar_elite", name = "大野豬", level = 6, hp = 420, atk = 18, def = 3, flee = 10, hit = 30, exp = 160,
                moveSpeed = 2.8f, attackRange = 2.2f, aggressive = true, elite = true, look = "boar_cub", model = MonsterModel.Pig, color = new Color(0.6f, 0.4f, 0.25f), scale = 1.7f
            });
            // ── 第 1 章的新怪物（第 24 批）：特別動作在 ComboMob.cs ──
            Add(new MonsterData
            {
                id = "pudding", name = "布丁", level = 1, hp = 50, atk = 1, def = 0, flee = 6, hit = 10, exp = 0,
                moveSpeed = 4f, model = MonsterModel.Puru, color = new Color(1f, 0.82f, 0.45f), scale = 0.86f   // 跟著旅人走的夥伴，不是敵人（Buddy.cs）
            });
            Add(new MonsterData
            {
                id = "shroom_puru", name = "蘑菇噗嚕", level = 4, hp = 120, atk = 11, def = 1, flee = 7, hit = 18, exp = 62,
                moveSpeed = 1.9f, model = MonsterModel.Puru, color = new Color(0.62f, 0.95f, 0.86f), scale = 0.9f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("red_potion", 0.18f) }
            });
            Add(new MonsterData
            {
                id = "shroom_elite", name = "老蘑菇噗嚕", level = 6, hp = 620, atk = 17, def = 3, flee = 8, hit = 28, exp = 190,
                moveSpeed = 1.8f, attackRange = 2.4f, aggressive = true, elite = true, look = "shroom_puru", model = MonsterModel.Puru, color = new Color(0.62f, 0.95f, 0.86f), tint = new Color(0.92f, 0.84f, 1f), scale = 1.9f
            });
            Add(new MonsterData
            {
                id = "flower_rabbit", name = "花叢兔", level = 4, hp = 105, atk = 12, def = 1, flee = 14, hit = 20, exp = 60,
                moveSpeed = 3.4f, model = MonsterModel.Rabbit, color = new Color(1f, 0.72f, 0.82f), scale = 0.92f,
                drops = new[] { new DropEntry("apple", 0.3f), new DropEntry("red_potion", 0.12f) }
            });
            Add(new MonsterData
            {
                id = "rock_boar", name = "岩背野豬", level = 5, hp = 260, atk = 15, def = 3, flee = 8, hit = 24, exp = 110,
                moveSpeed = 2.6f, attackRange = 2f, attackDelay = 2.1f, aggressive = true, model = MonsterModel.Pig, color = new Color(0.62f, 0.56f, 0.48f), scale = 1.05f,
                drops = new[] { new DropEntry("orange_potion", 0.2f) }
            });
            // ── 第 2 關 ──
            Add(new MonsterData
            {
                id = "boar_king", name = "蠻牙", level = 12, hp = 8500, atk = 34, def = 5, flee = 10, hit = 60, exp = 1500,
                moveSpeed = 3.2f, isBoss = true, look = "boar_cub", model = MonsterModel.Pig, color = new Color(0.5f, 0.3f, 0.2f), tint = new Color(0.95f, 0.72f, 0.62f), scale = 2.7f
            });
            Add(new MonsterData
            {
                id = "grasshopper_elite", name = "大蚱蜢", level = 12, hp = 900, atk = 30, def = 5, flee = 25, hit = 45, exp = 350,
                moveSpeed = 3f, attackRange = 2.2f, aggressive = true, elite = true, look = "grasshopper", model = MonsterModel.Insect, color = new Color(0.55f, 0.6f, 0.25f), scale = 1.7f
            });
            // ── 第 3 關 ──
            Add(new MonsterData
            {
                id = "bug_queen", name = "巨蟲母后", level = 15, hp = 6000, atk = 40, def = 6, flee = 10, hit = 70, exp = 2400,
                moveSpeed = 1.8f, isBoss = true, look = "green_worm", model = MonsterModel.Larva, color = new Color(0.6f, 0.4f, 0.8f), tint = new Color(0.82f, 0.62f, 1f), scale = 3.4f
            });
            Add(new MonsterData
            {
                id = "bug_egg", name = "蟲卵", level = 10, hp = 110, atk = 1, def = 0, flee = 0, hit = 1, exp = 5,
                moveSpeed = 0f, look = "egg", model = MonsterModel.Larva, color = new Color(0.80f, 0.92f, 0.62f), scale = 1f
            });
            Add(new MonsterData
            {
                id = "bug_mini", name = "小蟲", level = 10, hp = 140, atk = 20, def = 0, flee = 8, hit = 30, exp = 10,
                moveSpeed = 3f, aggressive = true, look = "green_worm", model = MonsterModel.Larva, color = new Color(0.7f, 0.5f, 0.9f), tint = new Color(0.85f, 0.70f, 1f), scale = 0.9f
            });
            Add(new MonsterData
            {
                id = "worm_elite", name = "大綠蟲", level = 14, hp = 1300, atk = 36, def = 5, flee = 10, hit = 50, exp = 500,
                moveSpeed = 2.4f, attackRange = 2.3f, aggressive = true, elite = true, look = "green_worm", model = MonsterModel.Larva, color = new Color(0.55f, 0.85f, 0.3f), scale = 2f
            });
            Add(new MonsterData
            {
                id = "moss_worm", name = "苔蘚蟲", level = 10, hp = 320, atk = 26, def = 3, flee = 10, hit = 35, exp = 110,
                moveSpeed = 2.4f, look = "green_worm", model = MonsterModel.Larva, color = new Color(0.4f, 0.7f, 0.5f), tint = new Color(0.62f, 0.92f, 0.85f), scale = 1.1f,
                drops = new[] { new DropEntry("fluff", 0.5f), new DropEntry("clover", 0.2f), new DropEntry("orange_potion", 0.06f) }
            });
            Add(new MonsterData
            {
                id = "venom_fly", name = "毒蠅", level = 11, hp = 290, atk = 28, def = 2, flee = 25, hit = 38, exp = 120,
                moveSpeed = 3.3f, look = "big_fly", model = MonsterModel.Bug, flying = true, color = new Color(0.5f, 0.3f, 0.6f), tint = new Color(0.80f, 0.62f, 1f), scale = 0.9f,
                drops = new[] { new DropEntry("shell", 0.5f), new DropEntry("feather", 0.2f), new DropEntry("orange_potion", 0.06f) }
            });
            // ── 第 4 關 ──
            Add(new MonsterData
            {
                id = "night_shade", name = "夜影", level = 18, hp = 14500, atk = 50, def = 7, flee = 30, hit = 80, exp = 3400,
                moveSpeed = 4.2f, isBoss = true, character = "chr_thief", weapon = "parry_dagger", tint = new Color(0.62f, 0.55f, 0.85f), scale = 1.25f
            });
            Add(new MonsterData
            {
                id = "shade_clone", name = "夜影", level = 18, hp = 14500, atk = 50, def = 7, flee = 30, hit = 80, exp = 0,
                moveSpeed = 0f, isBoss = true, character = "chr_thief", weapon = "parry_dagger", tint = new Color(0.62f, 0.55f, 0.85f), scale = 1.25f
            });
            Add(new MonsterData
            {
                id = "bandit_elite", name = "盜賊隊長", level = 17, hp = 2100, atk = 46, def = 6, flee = 25, hit = 60, exp = 700,
                moveSpeed = 3.4f, attackRange = 2.4f, aggressive = true, elite = true, character = "chr_thief", weapon = "cutter", tint = new Color(1f, 0.72f, 0.62f), scale = 1.15f
            });
            Add(new MonsterData
            {
                id = "bandit", name = "盜賊", level = 14, hp = 440, atk = 35, def = 4, flee = 22, hit = 45, exp = 150,
                moveSpeed = 3.1f, attackRange = 1.9f, attackDelay = 1.7f, aggressive = true, character = "chr_thief", weapon = "knife", scale = 0.85f,
                drops = new[] { new DropEntry("shell", 0.3f), new DropEntry("orange_potion", 0.08f), new DropEntry("red_potion", 0.1f) }
            });
            Add(new MonsterData
            {
                id = "sea_puru", name = "海噗嚕", level = 13, hp = 400, atk = 32, def = 3, flee = 12, hit = 40, exp = 130,
                moveSpeed = 2.8f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(0.45f, 0.65f, 1f), tint = new Color(0.40f, 1.35f, 1.9f), scale = 1.05f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("slime_goo", 0.2f), new DropEntry("orange_potion", 0.06f) }
            });
            // ── 第 5 關 ──
            Add(new MonsterData
            {
                id = "silver_fang", name = "銀牙", level = 21, hp = 20000, atk = 56, def = 9, flee = 35, hit = 90, exp = 4600,
                moveSpeed = 4.4f, isBoss = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.85f, 0.9f, 1f), tint = new Color(1.15f, 1.25f, 1.45f), scale = 2.2f
            });
            // ── 新故事・序章（第 31 批） ──
            Add(new MonsterData
            {
                id = "gram", name = "深淵魔狼　格拉姆", level = 8, hp = 7200, atk = 24, def = 3, flee = 14, hit = 40, exp = 0,
                moveSpeed = 4.0f, isBoss = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.3f, 0.35f, 0.6f), tint = new Color(0.34f, 0.38f, 0.62f), scale = 2.3f
            });
            Add(new MonsterData
            {
                id = "gram_cub", name = "霧狼", level = 6, hp = 130, atk = 12, def = 1, flee = 12, hit = 28, exp = 20,
                moveSpeed = 3.6f, attackDelay = 1.8f, aggressive = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.3f, 0.35f, 0.6f), tint = new Color(0.46f, 0.50f, 0.78f), scale = 0.75f
            });
            Add(new MonsterData
            {
                id = "gray_wolf", name = "灰狼", level = 5, hp = 200, atk = 1, def = 1, flee = 12, hit = 20, exp = 0,
                moveSpeed = 3.6f, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.55f, 0.55f, 0.6f), scale = 0.95f
            });
            Add(new MonsterData
            {
                id = "boar_red", name = "紅眼小野豬", level = 5, hp = 130, atk = 13, def = 1, flee = 10, hit = 26, exp = 45,
                moveSpeed = 2.9f, aggressive = true, look = "boar_cub", model = MonsterModel.Pig, color = new Color(0.6f, 0.3f, 0.25f), tint = new Color(1.05f, 0.72f, 0.70f), scale = 0.9f
            });
            Add(new MonsterData
            {
                id = "wolf_mini", name = "小狼", level = 16, hp = 320, atk = 30, def = 4, flee = 30, hit = 45, exp = 20,
                moveSpeed = 3.8f, attackDelay = 1.6f, aggressive = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.7f, 0.75f, 0.85f), scale = 0.75f
            });
            Add(new MonsterData
            {
                id = "wolf_elite", name = "大灰狼", level = 20, hp = 2800, atk = 52, def = 8, flee = 40, hit = 70, exp = 950,
                moveSpeed = 3.8f, attackRange = 2.5f, attackDelay = 1.5f, aggressive = true, elite = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.45f, 0.45f, 0.5f), tint = new Color(0.72f, 0.72f, 0.80f), scale = 1.75f
            });
            Add(new MonsterData
            {
                id = "wolf_gray", name = "灰狼", level = 17, hp = 540, atk = 40, def = 6, flee = 35, hit = 52, exp = 205,
                moveSpeed = 3.6f, attackDelay = 1.6f, aggressive = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.55f, 0.55f, 0.6f), scale = 0.95f,
                drops = new[] { new DropEntry("wolf_claw", 0.3f), new DropEntry("animal_skin", 0.3f), new DropEntry("yellow_potion", 0.04f) }
            });
            Add(new MonsterData
            {
                id = "mountain_boar", name = "山豬", level = 16, hp = 600, atk = 42, def = 7, flee = 18, hit = 48, exp = 200,
                moveSpeed = 2.8f, attackRange = 1.8f, aggressive = true, look = "boar_cub", model = MonsterModel.Pig, color = new Color(0.5f, 0.5f, 0.55f), tint = new Color(0.72f, 0.80f, 0.95f), scale = 1.15f,
                drops = new[] { new DropEntry("animal_skin", 0.5f), new DropEntry("orange_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "cliff_hopper", name = "岩蚱蜢", level = 16, hp = 480, atk = 38, def = 8, flee = 28, hit = 50, exp = 185,
                moveSpeed = 3.1f, aggressive = true, look = "grasshopper", model = MonsterModel.Insect, color = new Color(0.6f, 0.6f, 0.65f), tint = new Color(0.80f, 0.80f, 1f), scale = 1.1f,
                drops = new[] { new DropEntry("grasshopper_leg", 0.5f), new DropEntry("orange_potion", 0.06f) }
            });
            // ── 第 6 關 ──
            Add(new MonsterData
            {
                id = "blight_wing", name = "蝕翼", level = 24, hp = 26000, atk = 48, def = 9, flee = 35, hit = 95, exp = 5600,
                moveSpeed = 4f, isBoss = true, flying = true, look = "big_fly", model = MonsterModel.Bug, color = new Color(0.45f, 0.6f, 0.2f), tint = new Color(1.9f, 2.6f, 0.95f), scale = 2.5f
            });
            Add(new MonsterData
            {
                id = "fly_elite", name = "大霧蠅", level = 23, hp = 3600, atk = 56, def = 8, flee = 35, hit = 75, exp = 1150,
                moveSpeed = 3.5f, attackRange = 2.5f, aggressive = true, elite = true, flying = true, look = "big_fly", model = MonsterModel.Bug, color = new Color(0.4f, 0.6f, 0.6f), tint = new Color(1.5f, 2.3f, 2.5f), scale = 1.7f
            });
            Add(new MonsterData
            {
                id = "mist_fly", name = "霧蠅", level = 20, hp = 620, atk = 44, def = 6, flee = 32, hit = 56, exp = 250,
                moveSpeed = 3.5f, attackDelay = 1.6f, aggressive = true, flying = true, look = "big_fly", model = MonsterModel.Bug, color = new Color(0.5f, 0.7f, 0.7f), tint = new Color(1.7f, 2.5f, 2.6f), scale = 0.95f,
                drops = new[] { new DropEntry("shell", 0.5f), new DropEntry("feather", 0.2f), new DropEntry("yellow_potion", 0.05f) }
            });
            Add(new MonsterData
            {
                id = "glow_worm", name = "螢光蟲", level = 19, hp = 720, atk = 43, def = 7, flee = 15, hit = 54, exp = 240,
                moveSpeed = 2.7f, attackRange = 1.8f, aggressive = true, look = "green_worm", model = MonsterModel.Larva, color = new Color(0.4f, 0.9f, 1f), tint = new Color(0.75f, 1.55f, 1.85f), scale = 1.25f,
                drops = new[] { new DropEntry("fluff", 0.5f), new DropEntry("clover", 0.2f), new DropEntry("orange_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "dark_rabbit", name = "暗影兔", level = 20, hp = 640, atk = 46, def = 6, flee = 38, hit = 58, exp = 255,
                moveSpeed = 3.8f, attackDelay = 1.5f, aggressive = true, look = "meadow_rabbit", model = MonsterModel.Rabbit, color = new Color(0.4f, 0.3f, 0.55f), tint = new Color(0.80f, 0.62f, 1.20f), scale = 1.05f,
                drops = new[] { new DropEntry("clover", 0.5f), new DropEntry("carrot", 0.2f), new DropEntry("yellow_potion", 0.04f) }
            });
            // ── 第 7 關 ──
            Add(new MonsterData
            {
                id = "leo", name = "雷歐", level = 27, hp = 42000, atk = 74, def = 8, flee = 35, hit = 100, exp = 7000,
                moveSpeed = 3.8f, isBoss = true, character = "chr_mage", tint = new Color(0.70f, 0.66f, 1.05f), scale = 1.25f
            });
            Add(new MonsterData
            {
                id = "mage_elite", name = "首席弟子", level = 26, hp = 3800, atk = 58, def = 7, flee = 30, hit = 80, exp = 1400,
                moveSpeed = 3.2f, aggressive = true, elite = true, caster = 3, character = "chr_female_mage", tint = new Color(1f, 0.72f, 0.85f), scale = 1.1f
            });
            Add(new MonsterData
            {
                id = "apprentice", name = "見習法師", level = 22, hp = 680, atk = 48, def = 5, flee = 25, hit = 60, exp = 310,
                moveSpeed = 2.9f, aggressive = true, caster = 1, character = "chr_female_mage", scale = 0.85f,
                drops = new[] { new DropEntry("orange_potion", 0.10f), new DropEntry("blue_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "pirate", name = "海盜", level = 23, hp = 820, atk = 50, def = 8, flee = 30, hit = 62, exp = 300,
                moveSpeed = 3.4f, attackRange = 2f, attackDelay = 1.6f, aggressive = true, character = "chr_thief", weapon = "cutter", tint = new Color(0.62f, 0.82f, 1.10f), scale = 0.92f,
                drops = new[] { new DropEntry("shell", 0.3f), new DropEntry("yellow_potion", 0.06f) }
            });
            Add(new MonsterData
            {
                id = "storm_puru", name = "雷噗嚕", level = 22, hp = 760, atk = 47, def = 7, flee = 20, hit = 60, exp = 285,
                moveSpeed = 3.2f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(1f, 0.9f, 0.35f), tint = new Color(1.35f, 1.75f, 0.45f), scale = 1.15f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("slime_goo", 0.2f), new DropEntry("orange_potion", 0.08f) }
            });
            // ── 第 8 關 ──
            Add(new MonsterData
            {
                id = "frost_giant", name = "霜牙巨人", level = 30, hp = 34000, atk = 72, def = 10, flee = 25, hit = 105, exp = 8500,
                moveSpeed = 3f, isBoss = true, character = "chr_frost_giant", scale = 1.9f
            });
            Add(new MonsterData
            {
                id = "ice_mane", name = "冰鬃獸", level = 28, hp = 4400, atk = 62, def = 9, flee = 28, hit = 84, exp = 1600,
                moveSpeed = 3.6f, attackRange = 2.6f, aggressive = true, elite = true, look = "boar_cub", model = MonsterModel.Pig, color = new Color(0.6f, 0.85f, 1f), tint = new Color(0.95f, 1.55f, 2.4f), scale = 1.75f
            });
            Add(new MonsterData
            {
                id = "ice_puru", name = "冰噗嚕", level = 25, hp = 900, atk = 51, def = 9, flee = 22, hit = 66, exp = 340,
                moveSpeed = 3.1f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(0.6f, 0.9f, 1f), tint = new Color(0.40f, 1.25f, 1.75f), scale = 1.2f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("slime_goo", 0.2f), new DropEntry("orange_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "snow_wolf", name = "雪狼", level = 26, hp = 960, atk = 54, def = 8, flee = 34, hit = 70, exp = 370,
                moveSpeed = 4.2f, attackRange = 2f, attackDelay = 1.6f, aggressive = true, look = "wolf", model = MonsterModel.Wolf, color = new Color(0.9f, 0.95f, 1f), tint = new Color(1.55f, 1.8f, 2.2f), scale = 1.1f,
                drops = new[] { new DropEntry("wolf_claw", 0.3f), new DropEntry("animal_skin", 0.3f), new DropEntry("yellow_potion", 0.06f) }
            });
            Add(new MonsterData
            {
                id = "snow_hare", name = "雪兔", level = 25, hp = 820, atk = 52, def = 7, flee = 40, hit = 68, exp = 345,
                moveSpeed = 4f, attackDelay = 1.5f, aggressive = true, look = "meadow_rabbit", model = MonsterModel.Rabbit, color = Color.white, tint = new Color(1.25f, 1.4f, 1.6f), scale = 1.1f,
                drops = new[] { new DropEntry("clover", 0.5f), new DropEntry("carrot", 0.2f), new DropEntry("yellow_potion", 0.05f) }
            });
            // ── 第 9 關 ──
            Add(new MonsterData
            {
                id = "fallen_angel", name = "墮天使噗嚕", level = 33, hp = 46000, atk = 76, def = 9, flee = 30, hit = 110, exp = 10000,
                moveSpeed = 3.6f, isBoss = true, flying = true, look = "angel_puru", model = MonsterModel.Angel, color = new Color(0.45f, 0.3f, 0.65f), tint = new Color(0.52f, 0.40f, 0.80f), scale = 2.4f
            });
            Add(new MonsterData
            {
                id = "altar_guard", name = "祭壇守衛", level = 31, hp = 4900, atk = 66, def = 11, flee = 30, hit = 88, exp = 1850,
                moveSpeed = 3.4f, attackRange = 2.6f, aggressive = true, elite = true, character = "chr_swordsman", weapon = "sword", tint = new Color(1.25f, 1.12f, 0.75f), scale = 1.25f
            });
            Add(new MonsterData
            {
                id = "cloud_puru", name = "雲噗嚕", level = 28, hp = 1000, atk = 55, def = 8, flee = 26, hit = 72, exp = 395,
                moveSpeed = 3.3f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = Color.white, tint = new Color(1.25f, 1.75f, 1.75f), scale = 1.2f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("feather", 0.2f), new DropEntry("orange_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "halo_fly", name = "光環蠅", level = 29, hp = 940, atk = 57, def = 7, flee = 38, hit = 74, exp = 410,
                moveSpeed = 3.8f, attackDelay = 1.6f, aggressive = true, flying = true, look = "big_fly", model = MonsterModel.Bug, color = new Color(1f, 0.9f, 0.5f), tint = new Color(3.6f, 1.9f, 0.5f), scale = 1f,
                drops = new[] { new DropEntry("shell", 0.4f), new DropEntry("feather", 0.3f), new DropEntry("yellow_potion", 0.06f) }
            });
            Add(new MonsterData
            {
                id = "stray_priest", name = "迷途祭司", level = 29, hp = 880, atk = 56, def = 7, flee = 28, hit = 74, exp = 430,
                moveSpeed = 2.9f, aggressive = true, caster = 1, character = "chr_priest", tint = new Color(1f, 0.95f, 0.80f), scale = 0.88f,
                drops = new[] { new DropEntry("orange_potion", 0.12f), new DropEntry("blue_potion", 0.10f) }
            });
            // ── 第 10 關 ──
            Add(new MonsterData
            {
                id = "nox", name = "諾克斯", level = 36, hp = 36000, atk = 78, def = 10, flee = 35, hit = 115, exp = 13000,   // 第一型態；打倒以後變成 nox_dragon
                moveSpeed = 3.8f, isBoss = true, character = "chr_nox", tint = new Color(1.7f, 1.6f, 1.8f), scale = 1.15f
            });
            Add(new MonsterData
            {
                id = "nox_dragon", name = "噬星魔龍　諾克斯", level = 38, hp = 32000, atk = 82, def = 10, flee = 30, hit = 118, exp = 13000,   // 第二型態（第 21 批）
                moveSpeed = 4.5f, isBoss = true, color = new Color(0.5f, 0.35f, 0.9f), scale = 4.4f
            });
            Add(new MonsterData
            {
                id = "nox_comet", name = "大流星", level = 36, hp = 9999, atk = 82, def = 0, flee = 0, hit = 200, exp = 0,
                moveSpeed = 4f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(0.6f, 0.8f, 1f), scale = 1.6f
            });
            Add(new MonsterData
            {
                id = "shade_general", name = "闇影將軍", level = 34, hp = 5600, atk = 72, def = 12, flee = 32, hit = 94, exp = 2200,
                moveSpeed = 3.5f, attackRange = 2.7f, aggressive = true, elite = true, character = "chr_swordsman", weapon = "sword", tint = new Color(0.50f, 0.36f, 0.75f), scale = 1.3f
            });
            Add(new MonsterData
            {
                id = "void_puru", name = "虛空噗嚕", level = 31, hp = 1100, atk = 59, def = 9, flee = 28, hit = 78, exp = 450,
                moveSpeed = 3.4f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(0.4f, 0.3f, 0.6f), tint = new Color(0.50f, 0.42f, 1.15f), scale = 1.25f,
                drops = new[] { new DropEntry("jelly_crystal", 0.5f), new DropEntry("slime_goo", 0.3f), new DropEntry("yellow_potion", 0.06f) }
            });
            Add(new MonsterData
            {
                id = "shade_knight", name = "闇影騎士", level = 32, hp = 1180, atk = 61, def = 10, flee = 30, hit = 80, exp = 480,
                moveSpeed = 3.5f, attackRange = 2f, attackDelay = 1.6f, aggressive = true, character = "chr_swordsman", weapon = "cutter", tint = new Color(0.55f, 0.48f, 0.85f), scale = 0.95f,
                drops = new[] { new DropEntry("shell", 0.3f), new DropEntry("yellow_potion", 0.08f) }
            });
            Add(new MonsterData
            {
                id = "shade_mage", name = "闇影法師", level = 32, hp = 980, atk = 60, def = 7, flee = 28, hit = 80, exp = 495,
                moveSpeed = 2.9f, aggressive = true, caster = 2, character = "chr_female_mage", tint = new Color(0.58f, 0.46f, 0.90f), scale = 0.9f,
                drops = new[] { new DropEntry("orange_potion", 0.12f), new DropEntry("blue_potion", 0.10f) }
            });
            Add(new MonsterData
            {
                id = "puru_mini", name = "小噗嚕", level = 1, hp = 24, atk = 5, def = 0, flee = 5, hit = 10, exp = 2,
                moveSpeed = 2.8f, aggressive = true, look = "puru", model = MonsterModel.Puru, color = new Color(1f, 0.6f, 0.75f), scale = 0.6f
            });
            Add(new MonsterData
            {
                id = "meadow_rabbit", name = "草原兔", level = 4, hp = 60, atk = 9, def = 0, flee = 12, hit = 15, exp = 36,
                moveSpeed = 3f, model = MonsterModel.Rabbit, color = new Color(0.97f, 0.97f, 0.97f), scale = 0.8f,
                drops = new[] { new DropEntry("clover", 0.65f), new DropEntry("feather", 0.15f), new DropEntry("carrot", 0.2f) }
            });
            Add(new MonsterData
            {
                id = "green_worm", name = "綠毛蟲", level = 2, hp = 63, atk = 8, def = 0, flee = 5, hit = 12, exp = 30,
                moveSpeed = 1.8f, model = MonsterModel.Larva, color = new Color(0.55f, 0.85f, 0.3f), scale = 0.8f,
                drops = new[] { new DropEntry("fluff", 0.65f), new DropEntry("clover", 0.2f), new DropEntry("apple", 0.1f) }
            });
            Add(new MonsterData
            {
                id = "big_fly", name = "大眼蠅", level = 4, hp = 67, atk = 11, def = 2, flee = 20, hit = 18, exp = 44,
                moveSpeed = 3.2f, model = MonsterModel.Bug, flying = true, color = new Color(0.25f, 0.25f, 0.25f), scale = 0.7f,
                drops = new[] { new DropEntry("shell", 0.55f), new DropEntry("jelly_crystal", 0.2f), new DropEntry("feather", 0.1f) }
            });
            Add(new MonsterData
            {
                id = "orange_puru", name = "橘噗嚕", level = 3, hp = 55, atk = 10, def = 0, flee = 8, hit = 16, exp = 38,
                moveSpeed = 2.4f, aggressive = true, model = MonsterModel.Puru, color = new Color(1f, 0.6f, 0.15f), scale = 0.9f,
                drops = new[] { new DropEntry("jelly_crystal", 0.6f), new DropEntry("orange_potion", 0.08f), new DropEntry("slime_goo", 0.1f) }
            });
            Add(new MonsterData
            {
                id = "boar_cub", name = "小野豬", level = 7, hp = 182, atk = 20, def = 3, flee = 15, hit = 25, exp = 72,
                moveSpeed = 2.6f, model = MonsterModel.Pig, color = new Color(0.6f, 0.4f, 0.25f), scale = 0.9f,
                drops = new[] { new DropEntry("animal_skin", 0.6f), new DropEntry("apple", 0.2f), new DropEntry("jacket", 0.02f) }
            });
            Add(new MonsterData
            {
                id = "grasshopper", name = "蚱蜢", level = 9, hp = 198, atk = 24, def = 5, flee = 22, hit = 30, exp = 90,
                moveSpeed = 2.8f, model = MonsterModel.Insect, color = new Color(0.55f, 0.6f, 0.25f), scale = 1f,
                drops = new[] { new DropEntry("grasshopper_leg", 0.7f), new DropEntry("feather", 0.15f), new DropEntry("cutter", 0.02f) }
            });
            Add(new MonsterData
            {
                id = "wolf", name = "野狼", level = 20, hp = 650, atk = 42, def = 8, flee = 45, hit = 55, exp = 380,
                moveSpeed = 3.8f, aggressive = true, attackDelay = 1.4f, model = MonsterModel.Wolf, color = new Color(0.55f, 0.55f, 0.6f), scale = 1.1f,
                drops = new[] { new DropEntry("wolf_claw", 0.6f), new DropEntry("animal_skin", 0.3f), new DropEntry("yellow_potion", 0.08f), new DropEntry("traveler_suit", 0.02f) }
            });
            Add(new MonsterData
            {
                id = "angel_puru", name = "天使噗嚕", level = 25, hp = 3500, atk = 60, def = 12, flee = 40, hit = 70, exp = 2800,
                moveSpeed = 2.6f, attackDelay = 1.3f, isBoss = true, model = MonsterModel.Angel, color = new Color(1f, 0.98f, 0.95f), scale = 2f,
                attackRange = 2.4f,
                drops = new[] { new DropEntry("angel_feather", 0.6f), new DropEntry("parry_dagger", 0.3f), new DropEntry("yellow_potion", 1f), new DropEntry("blue_potion", 0.5f) }
            });
        }
    }
}
