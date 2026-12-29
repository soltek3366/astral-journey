using System;
using System.Collections.Generic;

namespace AstralJourney
{
    [Serializable]
    public class InvItem
    {
        public string id;
        public int count;

        public InvItem() { }

        public InvItem(string id, int count)
        {
            this.id = id;
            this.count = count;
        }
    }

    [Serializable]
    public class Inventory
    {
        public List<InvItem> items = new List<InvItem>();
        public string weaponId = "";
        public string armorId = "";
        public string shoesId = "";   // 鞋子（第 3 批；舊存檔沒有這欄 = 沒穿）
        public string acc1Id = "";    // 飾品第 1 格
        public string acc2Id = "";    // 飾品第 2 格
        public string headId = "";    // 頭飾（第 5 批；舊存檔沒有這欄 = 沒戴）

        public int Count(string id)
        {
            foreach (var it in items)
                if (it.id == id) return it.count;
            return 0;
        }

        public void Add(string id, int count)
        {
            foreach (var it in items)
            {
                if (it.id == id)
                {
                    it.count += count;
                    return;
                }
            }
            items.Add(new InvItem(id, count));
        }

        public bool Remove(string id, int count)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].id != id) continue;
                if (items[i].count < count) return false;
                items[i].count -= count;
                if (items[i].count <= 0) items.RemoveAt(i);
                return true;
            }
            return false;
        }
    }
}
