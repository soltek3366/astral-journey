using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 4 批「變裝」：穿的衣服決定 3D 人物模型（鎧甲＝騎士、魔法衣＝法師袍、背心＝輕裝；棉衣或沒穿＝職業的制服），
    /// 每件衣服自己的顏色淡淡染在模型上，同一種衣服 12 件看起來都不同；終極裝備染成金色。
    /// </summary>
    public static class OutfitLook
    {
        /// <summary>只有武器會改變外觀（第 6 批）：衣服、鞋子、頭飾只加數值，人物固定是職業的造型。false = 第 4、5 批的全身變裝</summary>
        public static bool WeaponOnly = true;
        /// <summary>衣服顏色染上去的比例（0 = 原本的樣子，1 = 整件變成衣服的顏色）</summary>
        public const float BodyTint = 0.4f;
        /// <summary>武器只淡淡染一點（武器模型本身的顏色已經很好看）</summary>
        public const float WeaponTint = 0.15f;
        /// <summary>頭飾的染色比例：一般頭飾 12 件共用一個模型，染深一點才分得出來（第 5 批）</summary>
        public const float HeadTint = 0.35f;
        /// <summary>終極裝備的金色（染色、光暈共用）</summary>
        public static readonly Color Gold = new Color(1f, 0.82f, 0.35f);

        /// <summary>
        /// 穿這件衣服時用的 3D 模型：鎧甲＝騎士、魔法衣＝法師袍、背心＝輕裝、棉衣＝這個職業的制服。
        /// 沒穿、舊的衣服（布衣、夾克、冒險者服裝）回傳 null：維持原本的外觀（新角色是見習旅人，轉職後是職業的樣子）
        /// </summary>
        public static string ArmorModel(string armorId, int job)
        {
            var d = ItemDatabase.Get(armorId);
            if (d == null) return null;
            string n;
            switch (d.cls)
            {
                case EquipClass.Plate: n = "chr_swordsman"; break;   // 鎧甲：騎士（劍士模型）
                case EquipClass.Robe: n = "chr_mage"; break;         // 魔法衣：法師袍
                case EquipClass.Vest: n = "chr_thief"; break;        // 背心：輕裝（盜賊模型）
                case EquipClass.Cotton:                              // 棉衣：職業的制服
                    return job >= 0 && job < JobDatabase.Outfits.Length ? CharacterModels.ForOutfit(JobDatabase.Outfits[job]) : null;
                default: return null;
            }
            return MeshyProps.Has(n) ? n : null;
        }

        /// <summary>是不是終極裝備（第 13 件）</summary>
        public static bool IsUltimate(string id)
        {
            var d = ItemDatabase.Get(id);
            return d != null && d.cls != EquipClass.None && d.tier >= 13;
        }

        /// <summary>這件裝備要染的顏色：染料色跟白色混 amount（終極裝備用金色）；沒有這件回傳白色（不染）</summary>
        public static Color TintOf(string id, float amount)
        {
            var d = ItemDatabase.Get(id);
            if (d == null) return Color.white;
            return Color.Lerp(Color.white, IsUltimate(id) ? Gold : DyeOf(d), amount);
        }

        /// <summary>
        /// 染料色：裝備圖示的顏色大多很淡、很多件都是灰色，直接染看不出差別。
        /// 所以只取它的色相，飽和度固定 0.6、亮度 1；灰色的裝備照第幾件分配色相（每件差 0.618 圈，相鄰兩件顏色差很多）
        /// </summary>
        public static Color DyeOf(ItemData d)
        {
            float h, s, v;
            Color.RGBToHSV(d.color, out h, out s, out v);
            if (s < 0.15f) h = (d.tier * 0.618034f) % 1f;
            return Color.HSVToRGB(h, 0.6f, 1f);
        }

        /// <summary>
        /// 把 root 底下所有模型乘上 color（白色 = 原本的樣子）。
        /// 用 MaterialPropertyBlock，只改這個人物，不會改到 NPC、冒險者共用的材質。
        /// </summary>
        public static void Tint(Transform root, Color color)
        {
            if (root == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;   // 光點、刀光不染
                r.GetPropertyBlock(block);
                block.SetColor("_Color", color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
