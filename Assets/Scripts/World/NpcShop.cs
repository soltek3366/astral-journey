using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    public enum NpcKind { Shop, Guide, Stage, Job, Smith, Talk, Memory, Story }   // Smith：鐵匠（打造終極裝備、飾品）；Talk：聊天的居民；Memory：記憶之碑

    /// <summary>NPC：商店（買賣）或嚮導（存檔、恢復）。</summary>
    public class NpcShop : MonoBehaviour
    {
        public static readonly List<NpcShop> All = new List<NpcShop>();

        public string npcId;     // 任務用的代號，例如 guide、item_merchant（改名字時不用改）
        public string npcName;   // 顯示用的名字，例如 嚮導、道具商人（改名字時不用改）
        public NpcKind kind;     // 類型：商店或嚮導
        public string[] stock = new string[0];  // 商店販售的物品清單（itemId）

        // NPC 的頭部位置（用於對話框、特效等）
        public Vector3 HeadPos { get { return transform.position + Vector3.up * 3.0f; } }

        void OnEnable() { All.Add(this); }  // 這個 NPC 被啟用時加入清單
        void OnDisable() { All.Remove(this); }  // 這個 NPC 被停用時移除清單
    }
}
