using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    public enum ItemType { Consumable, Etc, Weapon, Armor, Material, Shoes, Accessory, Head, Book }   // Material：強化素材，商店不收；Shoes：鞋子（第 3 批）；Accessory：飾品；Head：頭飾（第 5 批）

    public class ItemData
    {
        public string id;
        public string name;
        public string desc;
        public ItemType type;
        public int healHp;
        public int healPct;        // 至少回最大 HP 的幾 %（等級高了，便宜的藥水還是有用）
        public int healSp;
        public int buyPrice;
        public int sellPrice;
        public int atk;
        public int def;
        public Color color = Color.white;

        // ── 裝備才有（第 3 批，EquipDatabase.cs） ──
        public EquipClass cls;     // 種類：劍、弓、法杖……（None = 不是裝備）
        public int tier;           // 這種裡的第幾件（1～12）
        public int reqLevel = 1;   // 裝備等級
        public int jobs;           // 能用的職業（位元）
        public int matk, hpPct, sp, flee, crit, speed;   // MATK、最大 HP %、最大 SP、FLEE、CRIT、移動速度 %
        public Element element;    // 武器的屬性（普攻用）

        // ── 終極裝備、飾品的特殊效果（追加） ──
        public int str, agi, vit, intel, dex, luk;   // 加能力值
        public int atkPct, matkPct;                  // ATK、MATK 加 %
        public Element resElem; public int resPct;   // 某個屬性的傷害減少 %
        public int resAll;                           // 全屬性傷害減少 %
        public int reduce;                           // 受到的傷害減少 %
        public int regenHp, regenSp;                 // 每 5 秒回復最大 HP、SP 的 %
        public int cdr, cast;                        // 技能冷卻、詠唱時間減少 %
        public int steal;                            // 物理攻擊吸血 %
        public int expPct, dropPct;                  // 打怪經驗、掉寶機率加 %
        public string hero;                          // 誰的專屬武器（"" = 艾倫、夥伴代號；null = 不是專屬的），第 33 批
        public int critDmg, aspd;                    // 爆擊傷害、攻擊速度加 %
        public int stage;                            // 第幾關會掉、打造要哪一關的魔王素材（0 = 商店賣）
    }

    /// <summary>道具資料表。之後可改成 ScriptableObject 或讀 JSON/CSV。</summary>
    public static class ItemDatabase
    {
        static Dictionary<string, ItemData> items;

        public static ItemData Get(string id)
        {
            Ensure();
            ItemData d;
            return id != null && items.TryGetValue(id, out d) ? d : null;
        }

        static void Add(ItemData d) { items[d.id] = d; }

        static void Ensure()
        {
            if (items != null) return;
            items = new Dictionary<string, ItemData>();

            // ── 消耗品 ──
            Add(new ItemData { id = "red_potion", name = "紅色藥水", desc = "恢復 45 HP（至少 20%）", type = ItemType.Consumable, healHp = 45, healPct = 20, buyPrice = 50, sellPrice = 25, color = new Color(0.9f, 0.15f, 0.15f) });
            Add(new ItemData { id = "orange_potion", name = "橙色藥水", desc = "恢復 105 HP（至少 30%）", type = ItemType.Consumable, healHp = 105, healPct = 30, buyPrice = 200, sellPrice = 100, color = new Color(1f, 0.55f, 0.1f) });
            Add(new ItemData { id = "yellow_potion", name = "黃色藥水", desc = "恢復 175 HP（至少 45%）", type = ItemType.Consumable, healHp = 175, healPct = 45, buyPrice = 550, sellPrice = 275, color = new Color(1f, 0.9f, 0.2f) });
            Add(new ItemData { id = "blue_potion", name = "藍色藥水", desc = "恢復 60 SP", type = ItemType.Consumable, healSp = 60, buyPrice = 800, sellPrice = 400, color = new Color(0.2f, 0.4f, 1f) });
            Add(new ItemData { id = "apple", name = "蘋果", desc = "恢復 16 HP", type = ItemType.Consumable, healHp = 16, buyPrice = 15, sellPrice = 7, color = new Color(0.85f, 0.1f, 0.1f) });
            Add(new ItemData { id = "carrot", name = "紅蘿蔔", desc = "恢復 18 HP", type = ItemType.Consumable, healHp = 18, buyPrice = 15, sellPrice = 7, color = new Color(1f, 0.5f, 0f) });
            Add(new ItemData { id = "pumpkin", name = "南瓜", desc = "恢復 32 HP。煮湯最好喝", type = ItemType.Consumable, healHp = 32, buyPrice = 40, sellPrice = 12, color = new Color(0.95f, 0.55f, 0.15f) });       // 新故事的料理材料（第 28 批）
            Add(new ItemData { id = "silver_leaf", name = "銀葉草", desc = "恢復 15 SP。瑪莎婆婆曬的藥草", type = ItemType.Consumable, healSp = 15, buyPrice = 60, sellPrice = 18, color = new Color(0.72f, 0.86f, 0.80f) });

            // ── 新故事的技能書（第 30 批）：讀了才會學會招式，不能賣 ──
            Add(new ItemData { id = "book_bern", name = "伯恩的劍譜", desc = "封面磨破的小冊子。字很醜，圖更醜", type = ItemType.Book, color = new Color(0.62f, 0.32f, 0.20f) });
            Add(new ItemData { id = "book_martha", name = "月見草手記", desc = "瑪莎婆婆的手記，每一頁都夾著花瓣", type = ItemType.Book, color = new Color(0.72f, 0.86f, 0.70f) });

            // ── 收集品 ──
            Add(new ItemData { id = "jelly_crystal", name = "果凍結晶", desc = "噗嚕身上掉落的小結晶", type = ItemType.Etc, sellPrice = 3, color = new Color(0.6f, 0.9f, 1f) });
            Add(new ItemData { id = "slime_goo", name = "黏黏凝膠", desc = "黏黏的液體", type = ItemType.Etc, sellPrice = 7, color = new Color(0.7f, 1f, 0.6f) });
            Add(new ItemData { id = "clover", name = "幸運草", desc = "三葉的幸運草", type = ItemType.Etc, sellPrice = 3, color = new Color(0.2f, 0.8f, 0.2f) });
            Add(new ItemData { id = "feather", name = "羽毛", desc = "柔軟的羽毛", type = ItemType.Etc, sellPrice = 4, color = new Color(0.95f, 0.95f, 0.95f) });
            Add(new ItemData { id = "fluff", name = "柔毛", desc = "毛茸茸的", type = ItemType.Etc, sellPrice = 4, color = new Color(1f, 1f, 0.85f) });
            Add(new ItemData { id = "shell", name = "甲殼", desc = "昆蟲的硬殼", type = ItemType.Etc, sellPrice = 7, color = new Color(0.3f, 0.25f, 0.2f) });
            Add(new ItemData { id = "grasshopper_leg", name = "蚱蜢的腿", desc = "蚱蜢的後腿", type = ItemType.Etc, sellPrice = 18, color = new Color(0.5f, 0.6f, 0.2f) });
            Add(new ItemData { id = "animal_skin", name = "動物的皮", desc = "粗糙的獸皮", type = ItemType.Etc, sellPrice = 15, color = new Color(0.55f, 0.35f, 0.2f) });
            Add(new ItemData { id = "wolf_claw", name = "狼爪", desc = "鋒利的狼爪", type = ItemType.Etc, sellPrice = 60, color = new Color(0.8f, 0.8f, 0.8f) });
            Add(new ItemData { id = "angel_feather", name = "天使的羽毛", desc = "閃耀著神聖光芒（高價收集品）", type = ItemType.Etc, sellPrice = 5000, color = new Color(1f, 1f, 0.7f) });

            // ── 強化素材（任務副本掉落，下一階段的鐵匠會用到） ──
            Add(new ItemData { id = "enhance_stone", name = "強化石", desc = "強化裝備一定會用到，所有任務都會拿到", type = ItemType.Material, color = new Color(0.55f, 0.8f, 1f) });
            Add(new ItemData { id = "dark_shard", name = "星核碎屑", desc = "困難和極限才有，強化到 +8 以上會用到", type = ItemType.Material, color = new Color(0.62f, 0.3f, 0.95f) });
            Add(new ItemData { id = "mat_puru", name = "噗嚕王的皇冠金", desc = "第 1 關魔王的素材", type = ItemType.Material, color = new Color(1f, 0.8f, 0.3f) });
            Add(new ItemData { id = "mat_boar", name = "蠻牙的獠牙", desc = "第 2 關魔王的素材", type = ItemType.Material, color = new Color(0.95f, 0.9f, 0.75f) });
            Add(new ItemData { id = "mat_queen", name = "母后的絲線", desc = "第 3 關魔王的素材", type = ItemType.Material, color = new Color(0.85f, 0.95f, 0.8f) });
            Add(new ItemData { id = "mat_shade", name = "夜影的暗布", desc = "第 4 關魔王的素材", type = ItemType.Material, color = new Color(0.4f, 0.35f, 0.6f) });
            Add(new ItemData { id = "mat_fang", name = "銀牙的銀毛", desc = "第 5 關魔王的素材", type = ItemType.Material, color = new Color(0.85f, 0.9f, 1f) });
            Add(new ItemData { id = "mat_wing", name = "蝕翼的鱗粉", desc = "第 6 關魔王的素材", type = ItemType.Material, color = new Color(0.6f, 0.9f, 0.3f) });
            Add(new ItemData { id = "mat_leo", name = "雷歐的魔導書頁", desc = "第 7 關魔王的素材", type = ItemType.Material, color = new Color(0.6f, 0.55f, 1f) });
            Add(new ItemData { id = "mat_frost", name = "巨人的霜牙", desc = "第 8 關魔王的素材", type = ItemType.Material, color = new Color(0.65f, 0.9f, 1f) });
            Add(new ItemData { id = "mat_feather", name = "折斷的光羽", desc = "第 9 關魔王的素材", type = ItemType.Material, color = new Color(1f, 0.9f, 0.6f) });
            Add(new ItemData { id = "mat_star", name = "諾克斯的星屑", desc = "第 10 關魔王的素材", type = ItemType.Material, color = new Color(0.7f, 0.75f, 1f) });

            // ── 裝備：武器、衣服、鞋子 156 件（原本的 7 件代號、數值、價錢不變，也在裡面） ──
            EquipDatabase.AddAll(Add);
            HeroWeapons.AddAll(Add);
        }
    }
}
