using UnityEngine;

namespace AstralJourney
{
    /// <summary>裝備的介面（第 3 批）：武器防具商人的分頁和「只看我能裝的」、裝備的說明文字。</summary>
    public partial class GameUI
    {
        int shopTab;            // 0 武器、1 衣服、2 鞋子
        bool shopMine = true;   // 只看目前職業能裝的
        static readonly string[] ShopTabNames = { "武器", "衣服", "鞋子", "飾品", "頭飾" };
        static readonly Color CantColor = new Color(1f, 0.55f, 0.5f);

        /// <summary>這個商人有賣裝備嗎（道具商人沒有，不顯示分頁）</summary>
        bool SellsEquip()
        {
            foreach (var id in activeNpc.stock) if (EquipDatabase.IsEquip(ItemDatabase.Get(id))) return true;
            return false;
        }

        /// <summary>武器防具商人：武器／衣服／鞋子分頁＋只看我能裝的</summary>
        void ShopTabs()
        {
            if (!SellsEquip()) return;
            GUILayout.BeginHorizontal();
            shopTab = GUILayout.Toolbar(shopTab, ShopTabNames, GUILayout.Width(310));
            shopMine = GUILayout.Toggle(shopMine, " 只看" + JobDatabase.Names[P.stats.job] + "能裝的");
            GUILayout.EndHorizontal();
        }

        /// <summary>這件要不要列在購買清單（不是裝備的都列）</summary>
        bool ShopShows(ItemData d)
        {
            if (!EquipDatabase.IsEquip(d)) return true;
            if (d.type != EquipSlots[shopTab]) return false;
            return !shopMine || EquipDatabase.JobCan(d, P.stats.job);
        }

        static readonly ItemType[] EquipSlots = { ItemType.Weapon, ItemType.Armor, ItemType.Shoes, ItemType.Accessory, ItemType.Head };

        /// <summary>裝備的第二行：「Lv15　劍士、斧師」，現在穿不了就變紅</summary>
        void NeedLine(ItemData d)
        {
            if (!EquipDatabase.IsEquip(d)) return;
            Color old = GUI.color;
            if (EquipDatabase.Why(d, P.stats) != null) GUI.color = CantColor;
            GUILayout.Label("　" + EquipDatabase.Need(d), small);
            GUI.color = old;
        }
    }
}
