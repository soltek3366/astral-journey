using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 星落村的室內（第 28 批）：四間店各有自己的樣子，老闆站在櫃台後面；住家照住的人擺東西。
    /// 牆、地板、家具用第 27 批的做法，這裡只決定放什麼。
    /// </summary>
    public static partial class RoomLook
    {
        /// <summary>艾倫的床旁邊（離房間中心）</summary>
        public static readonly Vector3 Bedside = new Vector3(-2.7f, 0f, 1.7f);

        /// <summary>自己做的小東西（招牌、瓶子……）：正面朝鏡頭</summary>
        static void Item(string name, float x, float z, float turn, float h, float hx = 0f, float hz = 0f, float y = 0f)
        {
            Put("prop_" + name, x, z, 180f + turn, h, 0f, y);
            if (hx > 0f) Rooms.Box(x, z, hx, hz);
        }

        /// <summary>站在屋裡的人：不在家（在外面走動）就不放</summary>
        static void Person(string id, float x, float z, float yaw)
        {
            var f = StoryFolk.Get(id);
            var out_ = Villager.Of(id);
            if (f == null || (out_ != null && !out_.Inside)) return;
            var go = new GameObject("Keeper_" + id);
            go.transform.SetParent(root, false);
            go.transform.position = Rooms.Origin + new Vector3(x, 0f, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var npc = go.AddComponent<NpcShop>(); npc.npcId = "folk_" + id; npc.npcName = f.name; npc.kind = NpcKind.Story;
            var spot = go.AddComponent<ChapterSpot>(); spot.hint = "跟" + f.name + "說話"; spot.use = () => StoryTown.TalkTo(f, null);
            var man = CharacterModels.Spawn(f.model, go.transform, f.height);
            if (man != null) { Villager.Dress(man, f); TalkPose.Attach(man, f.name); }
            BlobShadow.Attach(go.transform, f.height * 0.42f);
            Rooms.Round(x, z, 0.45f);
        }

        static void Look(float x, float z, string hint, params string[] say) { ChapterSpot.Create(root, Rooms.Origin + new Vector3(x, 0f, z), "", hint, () => StoryTown.Say(say)); }

        /// <summary>老闆不在：櫃台上的字條</summary>
        static void Closed(string id, float x, float z, string note)
        {
            var v = Villager.Of(id);
            if (v != null && !v.Inside) Look(x, z, "看看櫃台上的字條", "旁白|「" + note + "」");
        }

        static bool FurnishStory(string kind)
        {
            float w = st.w, d = st.d;
            Fit("post", -w + 0.12f, d - 0.12f, 0f, st.h, 0f, 0f); Fit("post", w - 0.12f, d - 0.12f, 0f, st.h, 0f, 0f);
            switch (kind)
            {
                case "weapon":      // 鐵鎚與星：左邊是打鐵的爐子，牆上掛滿劍
                    Fireplace(-3.9f); Item("anvil", -2.6f, 1.2f, 25f, 1.1f, 0.6f, 0.45f); Put("barrel", -5.2f, 0.6f, 0f, 1.1f, 0.48f); Put("crate", -5.1f, -0.9f, 12f, 0.95f, 0.55f);
                    Fit("counter", 1.9f, 0.7f, 0f, 1.44f, 1.3f, 0.45f); Person("bern", 1.9f, 2.0f, 180f); Closed("bern", 1.9f, 0.2f, "今晚喝酒。要買東西來廣場找我。伯恩");
                    Hang("wpn_sword_3", -0.9f, 2.9f, 1.7f, 28f); Hang("wpn_sword_4", 0.6f, 2.9f, 1.7f, 28f); Hang("wpn_staff_1", 2.1f, 2.9f, 1.7f, 28f); Hang("wpn_staff_3", 3.6f, 2.9f, 1.7f, 28f);
                    Fit("shelf", 4.9f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Item("sign_sword", 5.2f, 0.2f, 0f, 1.9f, 0.4f, 0.3f);
                    Rug(1.7f, -1.5f); Glow(new Vector3(1.9f, 2.5f, 0.3f), st.light, 6.5f, 1.4f);
                    break;
                case "armor":       // 厚皮防具：木架上的盔甲、成捲的布、牆上的帽子
                    Fit("counter", -1.7f, 0.7f, 0f, 1.44f, 1.3f, 0.45f); Person("shira", -1.7f, 2.0f, 180f); Closed("shira", -1.7f, 0.2f, "去看星星了。席拉");
                    Item("armorstand", 1.5f, 2.6f, 10f, 2.2f, 0.65f, 0.45f); Item("armorstand", 3.5f, 2.9f, -12f, 2.2f, 0.65f, 0.45f); Item("rolls", 4.7f, 0.5f, -70f, 1.7f, 0.5f, 1.0f);
                    Item("rolls", -4.4f, d - 0.75f, 0f, 1.75f, 1.0f, 0.5f); Hang("hd_hat_1", -2.6f, 3.0f, 0.8f, 0f); Hang("hd_mhat_1", -1.2f, 3.0f, 0.8f, 0f); Hang("hd_hat_2", 0.2f, 3.0f, 0.8f, 0f);
                    Window(2.4f); Put("crate", -5.0f, 0.4f, 8f, 1.0f, 0.6f); Lamp(5.1f, 2.9f); Rug(-1.5f, -1.5f); Glow(new Vector3(-1.7f, 2.5f, 0.3f), st.light, 6.5f, 1.4f);
                    break;
                case "item":        // 小瓶子雜貨：後面一整排瓶瓶罐罐
                    Item("bottles", -3.9f, d - 0.45f, 0f, 2.35f, 1.05f, 0.35f); Item("bottles", -1.6f, d - 0.45f, 0f, 2.35f, 1.05f, 0.35f); Fit("shelf", 0.6f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Item("bottles", 2.8f, d - 0.45f, 0f, 2.35f, 1.05f, 0.35f);
                    Fit("counter", -1.2f, 0.7f, 0f, 1.44f, 1.3f, 0.45f); Person("amo", -1.2f, 2.0f, 180f); Closed("amo", -1.2f, 0.2f, "發燈籠去了！錢放在桌上就好，我會記得。阿茉");
                    Item("herbrack", 4.4f, 1.0f, -80f, 1.7f, 0.5f, 1.15f); Fit("sacks", -5.0f, 0.9f, 0f, 1.3f, 0.75f, 0.6f); Put("barrel", -5.2f, -0.9f, 0f, 1.05f, 0.46f); Put("crate", 5.1f, -1.4f, 10f, 0.95f, 0.55f); Put("mushroom", 5.2f, d - 0.7f, 0f, 1.2f, 0.4f);
                    Rug(-1.0f, -1.5f); Lamp(5.2f, 2.6f); Glow(new Vector3(-1.2f, 2.5f, 0.3f), st.light, 6.5f, 1.4f);
                    break;
                case "inn":         // 晚安旅店：壁爐、三張床、餐桌
                    Fireplace(0.2f); Fit("counter", -4.6f, 0.9f, 0f, 1.44f, 1.3f, 0.45f); Person("ada", -4.6f, 2.2f, 180f); Fit("shelf", -5.4f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Item("bottles", -3.3f, d - 0.45f, 0f, 2.2f, 0.95f, 0.35f);
                    Fit("bed", 3.2f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Fit("bed", 6.1f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Window(4.65f);
                    Table(1.6f, -1.4f); Rug(1.6f, -1.5f); Table(5.2f, -1.6f); Put("barrel", -6.6f, -1.2f, 0f, 1.1f, 0.48f); Lamp(-1.9f, 2.9f);
                    ChapterSpot.Create(root, Rooms.Origin + new Vector3(3.4f, 0f, 1.6f), "", "在床上睡一下", () => StoryTown.Now.StartCoroutine(StoryTown.Now.Sleep()));
                    break;
                case "chief":       // 村長家：到處都是藥草
                    Fireplace(1.0f); Item("herbrack", -4.6f, d - 0.9f, 0f, 1.75f, 1.2f, 0.5f); Item("herbrack", -6.3f, 0.4f, 80f, 1.75f, 0.5f, 1.15f); Table(-1.6f, -0.6f); Rug(-1.6f, -0.7f);
                    Fit("bed", 5.9f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Fit("shelf", 3.7f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Window(-2.3f); Lamp(6.5f, 0.2f); Fit("sacks", 6.3f, -1.8f, 0f, 1.2f, 0.7f, 0.55f);
                    Person("martha", 2.6f, 0.6f, 180f);
                    Look(3.7f, 3.0f, "看看架子", "旁白|架子最上層有一個上鎖的小盒子。灰塵上有手指印，很新。", "艾倫|婆婆常常打開它嗎？……從來沒聽她說過。");
                    break;
                case "home":        // 艾倫的家
                    Fit("bed", -w + 1.25f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Window(-1.9f); Fit("shelf", 0.4f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Fireplace(3.6f); Table(1.6f, -0.5f); Rug(1.6f, -0.6f);
                    Hang("wpn_sword_1", 0.4f, 3.3f, 1.5f, 18f); Put("log_bench", -w + 0.9f, -1.0f, 90f, 0.7f, 0.7f); Put("crate", 5.1f, 0.2f, 10f, 0.95f, 0.55f);
                    Look(0.4f, 3.0f, "看看架子", "旁白|九根火柴排成一排。每年星辰祭，艾倫都會放一根上去。", "艾倫|今年是第九根。……在那之前，我是在哪裡過祭典的呢。");
                    break;
                case "farmer":
                    Fireplace(3.8f); Fit("bed", -w + 1.25f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Fit("sacks", -1.6f, d - 0.9f, 0f, 1.5f, 0.85f, 0.65f); Fit("sacks", 0.6f, d - 0.9f, 20f, 1.35f, 0.85f, 0.65f); Table(0.8f, -0.4f); Rug(0.8f, -0.5f);
                    Put("barrel", 5.2f, 0.4f, 0f, 1.1f, 0.48f); Put("crate", -5.0f, -0.8f, 10f, 1.0f, 0.6f); Glow(new Vector3(-3f, 2.4f, 1f), st.light, 6f, 1.2f);
                    Person("toto", -1.9f, 0.6f, 160f); Person("mugi", 3.2f, 0.9f, 200f);
                    Look(-0.4f, 2.6f, "看看桌邊", "旁白|桌上擺著兩個碗。其中一個每天都洗得乾乾淨淨，卻沒有人用。");
                    break;
                case "tailor":
                    Item("rolls", -2.0f, d - 0.75f, 0f, 1.8f, 1.0f, 0.5f); Item("rolls", 0.4f, d - 0.75f, 0f, 1.8f, 1.0f, 0.5f); Window(2.4f); Fit("bed", w - 1.25f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Fit("shelf", -4.6f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f);
                    Table(-1.0f, -0.4f); Rug(-1.0f, -0.5f); Lamp(-5.0f, 1.0f); Item("armorstand", 3.0f, 1.0f, -10f, 2.0f, 0.6f, 0.4f); Glow(new Vector3(0f, 2.6f, 1.2f), st.light, 7f, 1.3f);
                    Person("mira", 1.2f, 1.0f, 180f); Person("miko", -3.2f, 0.6f, 160f);
                    Look(-3.0f, 2.6f, "看看窗邊的燈籠", "旁白|一個做好的燈籠掛在窗邊，紙上一個字都沒有。看起來掛了很多年。");
                    break;
                case "hunter":
                    Fireplace(-3.8f); Fit("bed", w - 1.25f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Hang("wpn_bow_1", -0.6f, 2.8f, 1.7f, 0f); Hang("wpn_bow_3", 1.2f, 2.8f, 1.7f, 0f); Table(0.2f, -0.6f); Rug(0.2f, -0.7f);
                    Fit("shelf", 2.4f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Put("log_bench", -5.0f, 0.2f, 90f, 0.7f, 0.7f); Put("barrel", 5.2f, -0.6f, 0f, 1.1f, 0.48f); Glow(new Vector3(1.5f, 2.6f, 1.2f), st.light, 7f, 1.3f);
                    Person("vera", 1.8f, 1.2f, 180f);
                    Look(-0.4f, 2.8f, "看看牆上的弓", "旁白|少了一枝箭。箭筒旁邊刻著一個很小的字：「對不起」。");
                    break;
                default: return false;
            }
            Fit("rug", 0f, -d + 0.55f, 0f, 0.045f, 0f, 0f, 0.004f);   // 門墊：出口在這裡
            Glow(new Vector3(0f, 1.6f, -st.d + 0.2f), new Color(0.92f, 0.95f, 1f), 4.5f, 1.0f);
            return true;
        }
    }
}
