using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// Meshy AI 做的 3D 人物（Assets/Resources/Meshy/chr_名稱/），綁好人形骨架、帶動畫片段。
    /// 玩家、NPC、廣場冒險者共用。找不到模型時回傳 null，呼叫的地方改用原本的 2D 紙片人。
    /// </summary>
    public static class CharacterModels
    {
        /// <summary>3D 人物的高度（公尺）：跟原本的紙片人差不多（玩家頭頂 2.9）</summary>
        public const float Height = 2.75f;

        /// <summary>外觀 id（beginner、mage、custom:chibi_archer…）對應的 3D 模型名稱；沒有模型回傳 null</summary>
        public static string ForOutfit(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string k = id.ToLowerInvariant();
            string name;
            if (k.Contains("female_mage")) name = "chr_female_mage";
            else if (k.Contains("mage")) name = "chr_mage";
            else if (k.Contains("archer")) name = "chr_archer";
            else if (k.Contains("thief")) name = "chr_thief";
            else if (k.Contains("priest")) name = "chr_priest";
            else if (k.Contains("merchant")) name = "chr_merchant";
            else if (k.Contains("swordsman") && MeshyProps.Has("chr_swordsman")) name = "chr_swordsman";   // 劍士：自己的模型（第 4 批）
            else name = "chr_player";   // 見習旅人
            return MeshyProps.Has(name) ? name : null;
        }

        /// <summary>玩家的人物（第 7 批）：6 個職業用 Q 版新模型 hero_；沒有新模型、見習旅人和自訂外觀用原本的。NPC、怪物不走這裡，維持舊人物</summary>
        public static string ForPlayer(string id)
        {
            string name = null;
            switch (id)
            {
                case "swordsman": name = "hero_sword"; break;    // 晨星騎士
                case "archer": name = "hero_archer"; break;      // 風羽獵手
                case "mage": name = "hero_mage"; break;          // 蝕月術士
                case "priest": name = "hero_priest"; break;      // 花庭祈者
                case "thief": name = "hero_thief"; break;        // 霧隱行者
                case "merchant": name = "hero_axe"; break;       // 熔岩鍛衛
            }
            return name != null && MeshyProps.Has(name) ? name : ForOutfit(id);
        }

        /// <summary>
        /// 在 parent 腳下放一個 3D 人物（面向 parent 的前方 +z），等比例縮放到 height 高。
        /// 有動畫片段就掛 MonsterAnim（一開始播待機）。回傳模型外層物件（名稱 = 模型名稱），找不到回傳 null。
        /// </summary>
        public static Transform Spawn(string name, Transform parent, float height)
        {
            if (string.IsNullOrEmpty(name) || !MeshyProps.Has(name)) return null;
            var go = MeshyProps.Spawn(name, parent, parent.position, 0f, new Vector3(0f, height, 0f), false);
            if (go == null) return null;
            go.transform.localPosition = Vector3.zero;          // Spawn 設的是世界座標，改回貼著腳下
            go.transform.localRotation = Quaternion.identity;   // 跟著角色本體轉向
            FaceShape.Attach(go.transform, name);       // 臉的比例（第 32 批）
            WeaponGrip.Capture(go.transform, false);   // 趁還沒播動畫，記下右手的原始姿勢
            WeaponGrip.Capture(go.transform, true);    // 左手（拿弓，第 4 批）
            var clips = Resources.LoadAll<AnimationClip>("Meshy/" + name + "/" + name);
            if (clips.Length == 0) clips = Resources.LoadAll<AnimationClip>("Meshy/" + name);   // 磨坊奶奶、小孩：動作另外存成 .anim（第 24 批）
            if (name == "chr_swordsman")
            {
                // 劍士模型只有 7 個基本動作（待機、走、跑、揮劍、受傷、倒下、坐下）；
                // 翻滾、大劍連擊、技能的動作借主角的（同樣是 Meshy 綁的骨架），自己有的動作優先
                var more = Resources.LoadAll<AnimationClip>("Meshy/chr_player/chr_player");
                var all = new AnimationClip[clips.Length + more.Length];
                clips.CopyTo(all, 0);
                more.CopyTo(all, clips.Length);
                clips = all;
            }
            var animator = go.GetComponentInChildren<Animator>();
            // Meshy 模型匯入時沒有 Animator（匯入設定是「沒有 Avatar」），自己加在模型最外層，動畫才播得出來
            if (animator == null && clips.Length > 0 && go.transform.childCount > 0)
                animator = go.transform.GetChild(0).gameObject.AddComponent<Animator>();
            if (clips.Length > 0 && animator != null)
            {
                var anim = go.AddComponent<MonsterAnim>();
                anim.Setup(animator, clips);
                // 待機原本是 4 秒的左右張望（身體轉約 95 度、頭轉到背後），只取站得最穩的 3.6～3.97 秒很慢地來回播；
                // 第 21 批：原本取 3.2～4.3 秒，手每 1.4 秒來回甩 10～30 公分，看起來像在發抖。呼吸另外由 IdlePose 加
                if (anim.Length("idle") >= 3.9f) { anim.SetLoopRange("idle", 3.6f, 3.97f, 0.16f); IdlePose.Attach(go.transform); }
                FootPlant.Attach(go.transform, name, height);   // 腳貼地（第 16 批）
                HitFlinch.Attach(go.transform);                 // 被打到往後折（第 17 批）
            }
            return go.transform;
        }

        /// <summary>
        /// 每種武器用的模型。舊的 4 把用免費素材（KayKit Adventurers，CC0）；
        /// 第 3 批的新武器分「普通（1～6 件）、高級（7～12 件）、終極（第 13 件）」三種樣子（第 4 批，Meshy 做的），
        /// 劍和小刀的普通沿用原本的大劍、匕首模型
        /// </summary>
        public static string WeaponModel(string id)
        {
            switch (id)
            {
                case "knife": return "wpn_dagger";           // 短劍 → 匕首
                case "cutter": return "wpn_sword_1h";        // 小刀 → 單手劍
                case "sword": return "wpn_sword_2h";         // 劍 → 雙手劍
                case "parry_dagger": return "wpn_sword_gold"; // 護手短劍（金色）→ 金色護手的劍
            }
            var d = ItemDatabase.Get(id);
            if (d == null) return "wpn_sword_1h";
            switch (id)      // 專屬武器（第 33 批）
            {
                case "al_sword_1": return "wpn_sword_1h";                     // 旅人之劍
                case "al_sword_2": case "al_sword_4": return "wpn_sword_3";   // 蒼風之刃、月影之劍
                case "al_sword_3": return "wpn_sword_gold";                   // 赤炎魔劍
                case "al_sword_5": return "wpn_sword_4";                      // 星界聖劍
                case "li_staff_1": return "wpn_staff_1";
                case "li_staff_2": case "li_staff_3": return "wpn_staff_2";
                case "li_staff_4": case "li_staff_5": return "wpn_staff_3";
            }
            int g = d.tier >= 13 ? 3 : d.tier >= 7 ? 2 : 1;   // 1 普通、2 高級、3 終極
            switch (d.cls)
            {
                case EquipClass.Sword: return g == 3 ? "wpn_sword_4" : g == 2 ? "wpn_sword_3" : "wpn_sword_2h";    // 高級：騎士長劍、終極：聖光巨劍
                case EquipClass.Dagger: return g == 3 ? "wpn_dagger_3" : g == 2 ? "wpn_dagger_2" : "wpn_dagger";   // 高級：刺客匕首、終極：虛空匕首
                case EquipClass.Bow: return "wpn_bow_" + g;       // 反曲木弓、精靈弓、天界弓
                case EquipClass.Staff: return "wpn_staff_" + g;   // 木杖、紫晶銀杖、混沌法杖
                case EquipClass.Axe: return "wpn_axe_" + g;       // 鐵斧、符文雙刃斧、熔岩巨斧
            }
            return "";
        }

        /// <summary>大劍（大劍連段）：舊的「劍」和所有新的劍</summary>
        public static bool IsGreatsword(string id)
        {
            if (string.IsNullOrEmpty(id) || HeroWeapons.Get(id) != null) return false;      // 艾倫用單手劍，每把劍的動作都一樣（第 33 批）
            string m = WeaponModel(id);
            return m == "wpn_sword_2h" || m == "wpn_sword_3" || m == "wpn_sword_4";
        }

        /// <summary>揮動的武器（劍、小刀、斧頭）才畫刀光；弓、法杖不畫</summary>
        public static bool Swings(string id)
        {
            string m = WeaponModel(id);
            return !m.StartsWith("wpn_bow") && !m.StartsWith("wpn_staff");
        }

        /// <summary>每種武器的長度（公尺）；同一種越後面的越長一點</summary>
        public static float WeaponLength(string id)
        {
            switch (id)
            {
                case "knife": return 0.85f;        // 短劍
                case "cutter": return 1.0f;        // 小刀
                case "parry_dagger": return 1.15f;  // 護手短劍
                case "sword": return 2.2f;         // 劍＝雙手大劍（大劍約身高 6 成才看得出是大劍）
            }
            var d = ItemDatabase.Get(id);
            if (d == null) return 1.15f;
            switch (id)      // 艾倫的單手劍：越後面的越長一點（第 33 批）
            {
                case "al_sword_1": return 1.55f;
                case "al_sword_2": return 1.75f;
                case "al_sword_3": return 1.80f;
                case "al_sword_4": return 1.90f;
                case "al_sword_5": return 2.05f;
            }
            switch (d.cls)
            {
                case EquipClass.Sword: return 1.9f + d.tier * 0.04f;    // 1.94～2.42
                case EquipClass.Dagger: return 0.8f + d.tier * 0.03f;   // 0.83～1.19
                case EquipClass.Bow: return 1.6f + d.tier * 0.02f;      // 1.62～1.86
                case EquipClass.Staff: return 2.0f + d.tier * 0.03f;    // 2.03～2.39
                case EquipClass.Axe: return 1.4f + d.tier * 0.04f;      // 1.44～1.92
            }
            return 1.15f;
        }

        /// <summary>
        /// 握把的位置（都是佔全長的比例，量模型頂點得到的）：
        /// x = 握把中間離底端多遠、y = 握把半徑、z = 握把偏離模型中線多少（斧頭的握把不在正中間，刃那邊比較重）、
        /// w = 1 表示模型上下顛倒（握把在上面，要轉 180 度）
        /// </summary>
        static Vector4 GripOf(string weaponId, string model)
        {
            if (weaponId == "knife") return new Vector4(0.19f, 0.025f, 0f, 0f);
            if (weaponId == "parry_dagger" || weaponId == "al_sword_3") return new Vector4(0.16f, 0.023f, 0f, 0f);
            switch (model)
            {
                case "wpn_sword_2h": return new Vector4(0.16f, 0.021f, 0f, 0f);
                case "wpn_sword_3": return new Vector4(0.12f, 0.030f, 0f, 0f);       // 握把 0～20%、護手 25～35%
                case "wpn_sword_4": return new Vector4(0.91f, 0.030f, 0f, 1f);       // 顛倒：劍尖在底端、握把在 82～100%
                case "wpn_dagger_2": return new Vector4(0.13f, 0.045f, 0f, 0f);      // 握把 0～25%
                case "wpn_dagger_3": return new Vector4(0.13f, 0.050f, 0f, 0f);
                case "wpn_axe_1": return new Vector4(0.22f, 0.050f, -0.10f, 0f);     // 握把 0～50%，偏到 x = -0.10
                case "wpn_axe_2": return new Vector4(0.18f, 0.035f, 0f, 0f);         // 雙刃，握把在正中間
                case "wpn_axe_3": return new Vector4(0.12f, 0.055f, -0.115f, 0f);    // 握把 0～25%，偏到 x = -0.115
                case "wpn_staff_1": return new Vector4(0.38f, 0.025f, 0f, 1f);       // 法杖轉 180 度：杖頭朝上（不轉的話垂手時杖頭朝下，像拐杖）
                case "wpn_staff_2": return new Vector4(0.38f, 0.020f, 0f, 1f);
                case "wpn_staff_3": return new Vector4(0.38f, 0.030f, 0f, 1f);
                case "wpn_bow_1": case "wpn_bow_2": case "wpn_bow_3": return new Vector4(0.50f, 0.025f, 0f, 0f);   // 握在弓的正中間
            }
            return new Vector4(0.20f, 0.030f, 0f, 0f);
        }

        /// <summary>同一個模型的專屬武器，用顏色分開（第 33 批）</summary>
        public static Color Dye(string id)
        {
            switch (id)
            {
                case "al_sword_3": return new Color(1f, 0.52f, 0.36f);      // 赤炎：燒紅的劍
                case "al_sword_4": return new Color(0.66f, 0.52f, 1f);      // 月影：夜裡的紫色
                case "li_staff_2": return new Color(0.50f, 0.86f, 1f);      // 藍月
                case "li_staff_4": return new Color(1f, 0.86f, 0.50f);      // 永恆：舊金色
            }
            return Color.white;
        }

        /// <summary>
        /// 把武器放到 3D 人物的手上（弓在左手，其他在右手）：劍身朝大拇指那一側、握把貼著手心、手指握住（WeaponGrip），
        /// 掛在手的骨頭底下跟著動畫動。找不到武器的模型或手的骨頭時回傳 null（不顯示）。
        /// </summary>
        public static Transform AttachWeapon(Transform model, string weaponId)
        {
            if (model == null || string.IsNullOrEmpty(weaponId)) return null;
            string wm = WeaponModel(weaponId);
            if (string.IsNullOrEmpty(wm) || !MeshyProps.Has(wm)) return null;   // 沒有模型的武器不顯示
            var grip = WeaponGrip.Of(model, wm.StartsWith("wpn_bow"));   // 弓拿在左手
            if (grip == null) return null;
            float len = WeaponLength(weaponId);
            var go = MeshyProps.Spawn(wm, grip.Hand, grip.Hand.position, 0f, new Vector3(0f, len, 0f), false);
            if (go == null) return null;
            if (wm == "wpn_sword_2h")
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(1.5f, 1f, 0.9f));   // 大劍：劍身加寬（x），厚度（z）不加，劍柄才握得住
            Vector4 g = GripOf(weaponId, wm);
            bool flip = g.w > 0.5f && !(grip.Mitten && wm.StartsWith("wpn_staff"));   // 第 7 批：補手指骨頭的手，大拇指朝前上方，法杖不用轉
            grip.Hold(go.transform, (flip ? -g.x : g.x) * len, g.y * len);
            if (flip) go.transform.rotation *= Quaternion.AngleAxis(180f, Vector3.forward);   // 顛倒的模型轉正：握把那一點剛好轉回手心
            if (g.z != 0f) go.transform.position -= go.transform.right * (g.z * len);        // 握把不在中線：整把移過去，讓握把對準手心
            return go.transform;
        }
    }
}
