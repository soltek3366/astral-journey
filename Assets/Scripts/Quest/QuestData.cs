using System;

namespace AstralJourney
{
    public enum QuestState { Locked, Available, Active, ReadyToTurnIn, Done }

    /// <summary>一個任務目標</summary>
    [Serializable]
    public class QuestObjective
    {
        public string kind;               // kill / collect / talk / reach / use / level
        public string target;             // 怪物、道具、NPC、技能的代號
        public int count = 1;             // 數量；level 時是要達到的等級
        public float x, z, radius = 3f;   // reach 用：目的地與半徑（公尺）
        public string map;                // reach 用：在哪張地圖（不填 = 微風湖畔）
        public string label;              // 選填：自訂顯示文字
    }

    [Serializable]
    public class QuestItemReward
    {
        public string id;
        public int count = 1;
    }

    [Serializable]
    public class QuestReward
    {
        public int exp;
        public int coins;
        public int skillPoints;
        public QuestItemReward[] items = new QuestItemReward[0];
    }

    [Serializable]
    public class QuestDialog
    {
        public string offer;      // 可接取時
        public string progress;   // 進行中
        public string complete;   // 可回報、回報時
    }

    /// <summary>一個任務的設定（來自 Resources/Quests/quests.json）</summary>
    [Serializable]
    public class QuestData
    {
        public string id;
        public string type = "main";      // main / side / job / daily
        public string title;
        public string giver;              // 給任務的 NPC 代號
        public string turnIn;             // 回報的 NPC 代號
        public int levelReq = 1;
        public string[] prereq = new string[0];
        public QuestObjective[] objectives = new QuestObjective[0];
        public QuestDialog dialog = new QuestDialog();
        public QuestReward rewards = new QuestReward();
    }

    [Serializable]
    public class QuestFile
    {
        public QuestData[] quests = new QuestData[0];
    }

    /// <summary>存檔裡的一筆任務紀錄（只存進行中與已完成的任務）</summary>
    [Serializable]
    public class QuestSave
    {
        public string id;
        public QuestState state;
        public int[] progress = new int[0];   // 每個目標的進度（collect、level 不使用）
    }
}
