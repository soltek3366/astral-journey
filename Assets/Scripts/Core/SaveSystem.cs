using System;
using System.IO;
using UnityEngine;

namespace AstralJourney
{
    [Serializable]
    public class SaveData
    {
        public CharacterStats stats;
        public Inventory inventory;
        public int[] skillLevels;
        public float px, pz;
        public string outfit;
        public bool outfitChosen;   // 玩家自己在選單選過外觀
        public QuestSave[] quests;  // 任務進度（舊存檔沒有這個欄位時是 null，會從第一個任務開始）
        public string map;          // 目前在哪張地圖（舊存檔沒有這個欄位時是 null = 微風湖畔）
        public StageSave stage;     // 闖關進度（原本的存檔沒有這個欄位）
        public StorySave story;     // 新故事的進度（只有 story_save.json 有，第 28 批）
    }

    public static class SaveSystem
    {
        /// <summary>true = 闖關（stage_save.json）；false = 原本的自由探索（free_save.json）。兩份存檔互不影響</summary>
        public static bool Adventure;

        public static string FilePath => StoryMode.On ? StoryPath : PathOf(Adventure);
        /// <summary>新故事的存檔（第 28 批）：跟舊版十關分開放</summary>
        public static string StoryPath { get { return Path.Combine(Application.persistentDataPath, "story_save.json"); } }
        public static string PathOf(bool adventure) { return Path.Combine(Application.persistentDataPath, adventure ? "stage_save.json" : "free_save.json"); }

        /// <summary>標題畫面用：有沒有闖關（或自由探索）的存檔</summary>
        public static bool HasSaveFile(bool adventure) { return File.Exists(PathOf(adventure)); }

        /// <summary>重新開始之前，把目前的存檔另存一份 .bak</summary>
        public static void Backup()
        {
            if (Disabled) return;
            try { if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true); }
            catch (Exception e) { GameManager.Log("備份存檔失敗：" + e.Message, Color.red); }
        }

        /// <summary>測試模式時設成 true：不會寫入或刪除存檔</summary>
        public static bool Disabled;

        public static bool HasSave { get { return File.Exists(FilePath); } }

        /// <summary>記下角色目前的資料（還沒寫入檔案）</summary>
        public static SaveData Capture(PlayerController p)
        {
            var at = p;                          // 位置記正在操作的人，角色資料永遠是艾倫的（第 31 批）
            p = Party.Hero ?? p;
            if (at != p) p.stats.coins = at.stats.coins;
            bool arena = MatchManager.InArena;   // 競技場裡存檔：記進場前的地圖和位置
            bool stage = StageManager.InStage;   // 關卡裡存檔：記城鎮
            return new SaveData
            {
                stats = p.stats,
                inventory = p.inventory,
                skillLevels = p.skillLevels,
                px = stage ? GameManager.SpawnPoint.x : arena ? MatchManager.ReturnPos.x : Rooms.Outside(at.transform.position).x,
                pz = stage ? GameManager.SpawnPoint.z : arena ? MatchManager.ReturnPos.z : Rooms.Outside(at.transform.position).z,   // 在室內就記門口
                outfit = p.outfit,
                outfitChosen = p.outfitChosen,
                quests = QuestManager.Export(),
                stage = StageProgress.Export(),
                story = StoryMode.Export(),
                map = stage ? MapRegistry.Town : arena ? MatchManager.ReturnMap : MapRegistry.Current != null ? MapRegistry.Current.id : MapRegistry.Town
            };
        }

        public static void Save(PlayerController p)
        {
            Write(Capture(p));
        }

        /// <summary>把資料寫入存檔（測試模式不會寫）</summary>
        public static void Write(SaveData data)
        {
            if (Disabled) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
                GameManager.Log("遊戲已儲存。", new Color(0.6f, 1f, 0.6f));
            }
            catch (Exception e)
            {
                GameManager.Log("存檔失敗：" + e.Message, Color.red);
            }
        }

        /// <summary>只讀出存檔、不套用到角色（沒有存檔或讀不出來時回傳 null）</summary>
        public static SaveData Peek()
        {
            if (!HasSave) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.stats != null ? data : null;
            }
            catch (Exception e)
            {
                GameManager.Log("讀檔失敗：" + e.Message, Color.red);
                return null;
            }
        }

        public static void Delete()
        {
            if (Disabled) return;
            if (HasSave) File.Delete(FilePath);
        }
    }
}
