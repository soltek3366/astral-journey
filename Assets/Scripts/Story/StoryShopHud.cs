using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>四間店賣什麼、賣多少錢（第 28 批）</summary>
    public static class StoryShop
    {
        /// <summary>伯恩替每個人留著的武器：故事走到哪裡才拿得出來；買走了就沒有了（第 33 批）</summary>
        static readonly string[] early = { "al_sword_2", "li_staff_2" }, late = { "al_sword_3", "li_staff_3" };
        static string[] Weapons()
        {
            var l = new List<string>();
            if (StoryMode.Now >= StoryMode.Step.Evening) l.AddRange(early);
            if (StoryMode.Now >= StoryMode.Step.Mark) l.AddRange(late);
            l.RemoveAll(id => HeroWeapons.Owned(id) || Party.WhoCan(ItemDatabase.Get(id)) == null);
            return l.ToArray();
        }
        static readonly string[] armor = { "plate_01", "jacket", "traveler_suit", "shoes_01", "lboots_01", "shoes_02", "helm_01", "hat_01", "band_01" };
        static readonly string[] item = { "red_potion", "orange_potion", "apple", "carrot", "pumpkin", "silver_leaf" };

        public static string[] Stock(string id) { return id == "bern" ? Weapons() : id == "shira" ? armor : id == "amo" ? item : null; }
        /// <summary>這個人是老闆（旅店也算）</summary>
        public static bool Sells(string id) { return id == "ada" || Stock(id) != null; }

        /// <summary>新故事的裝備比舊版便宜：打完一趟小徑大約買得起一件</summary>
        public static int Buy(ItemData d) { return EquipDatabase.IsEquip(d) ? Mathf.Max(20, Mathf.RoundToInt(d.buyPrice * 0.2f / 10f) * 10) : Mathf.Max(5, Mathf.RoundToInt(d.buyPrice * 0.4f / 5f) * 5); }
        /// <summary>賣掉的價錢一定比買的便宜</summary>
        public static int Sell(ItemData d)
        {
            if (d.sellPrice <= 0) return 0;
            if (d.buyPrice > 0) return Mathf.Max(1, Mathf.Min(d.sellPrice, Buy(d) / 3));
            return d.sellPrice * 2;      // 撿到的東西：阿茉給得比較大方
        }

        /// <summary>換上去以後差多少：「攻擊 +8　防禦 -2」；現在身上就是這件回傳「穿在身上」</summary>
        public static string Compare(ItemData d, PlayerController p, out int sign)
        {
            sign = 0;
            var inv = p.inventory;
            string on = d.type == ItemType.Weapon ? inv.weaponId : d.type == ItemType.Armor ? inv.armorId : d.type == ItemType.Shoes ? inv.shoesId : inv.headId;
            if (on == d.id) return "穿在身上";
            var c = ItemDatabase.Get(on) ?? new ItemData();
            var l = new List<string>();
            int sum = 0;
            sum += Part(l, "攻擊", d.atk - c.atk, 1); sum += Part(l, "魔攻", d.matk - c.matk, 1); sum += Part(l, "防禦", d.def - c.def, 2);
            sum += Part(l, "血量", d.hpPct - c.hpPct, 1, "%"); sum += Part(l, "魔力", d.sp - c.sp, 0); sum += Part(l, "閃避", d.flee - c.flee, 1); sum += Part(l, "爆擊", d.crit - c.crit, 1); sum += Part(l, "爆傷", d.critDmg - c.critDmg, 1, "%"); sum += Part(l, "攻速", d.aspd - c.aspd, 1, "%"); sum += Part(l, "移動", d.speed - c.speed, 1, "%");
            if (d.element != c.element && d.element != Element.None) l.Add(Elements.Names[(int)d.element] + "屬性");
            sign = sum > 0 ? 1 : sum < 0 ? -1 : 0;
            return l.Count > 0 ? string.Join("　", l.ToArray()) : "跟現在的一樣";
        }

        static int Part(List<string> l, string name, int v, int weight, string unit = "") { if (v != 0) l.Add(name + " " + (v > 0 ? "+" : "−") + Mathf.Abs(v) + unit); return v * weight; }

        public static bool TryBuy(ItemData d, PlayerController p)
        {
            int cost = Buy(d);
            if (p.stats.coins < cost) return false;
            p.stats.coins -= cost;
            p.inventory.Add(d.id, 1);
            GameAudio.Sfx("coin");
            return true;
        }

        public static bool TrySell(ItemData d, PlayerController p, int n)
        {
            int one = Sell(d);
            if (one <= 0 || !p.inventory.Remove(d.id, n)) return false;
            p.stats.coins += one * n;
            GameAudio.Sfx("coin");
            return true;
        }
    }

    /// <summary>新故事的介面：商店、世界地圖、日記、進新地方時的地名、村民頭上的小泡泡（第 28 批）</summary>
    public partial class GameUI
    {
        static readonly Color Brick = new Color(0.70f, 0.28f, 0.18f), Better = new Color(0.27f, 0.48f, 0.24f), Card = new Color(0.99f, 0.95f, 0.84f);

        static StoryFolk shopFolk;
        static Vector3 shopAt;
        static bool shopSell;
        static int shopPick, shopPage;
        static string shopSay;
        bool showWorld, showDiary;
        int diaryPage;
        static string placeName;
        static float placeAt = -99f;

        /// <summary>左上角浮出地名</summary>
        public static void Place(string name) { placeName = name; placeAt = Time.unscaledTime; }
        public static string PlaceShown { get { return Time.unscaledTime - placeAt < 4f ? placeName : null; } }

        public static bool StoryShopOpen { get { return shopFolk != null; } }
        /// <summary>打開世界地圖（1）、日記（2）、全部關掉（0）：自動測試用</summary>
        public void ShowForTest(int what) { shopFolk = null; showWorld = what == 1; showDiary = what == 2; diaryPage = 99; }

        public static void OpenStoryShop(StoryFolk f)
        {
            shopFolk = f; shopSell = false; shopPick = 0; shopPage = 0;
            shopAt = P.transform.position;
            shopSay = f.id == "bern" ? "拿起來揮揮看，不用客氣。" : f.id == "shira" ? "先看鞋子。鞋子最重要。" : "今天的蘋果很甜喔！";
        }

        /// <summary>新故事的按鍵：M 世界地圖、N 日記、Esc 先關掉開著的視窗。回傳 true = 這一幀的按鍵處理完了</summary>
        bool StoryKeys()
        {
            if (shopFolk != null)
            {
                if (GameInput.KeyDown(GKey.Escape)) { shopFolk = null; return true; }
                if (Flat(shopAt) > 2.5f) shopFolk = null;      // 走開就關掉
                return shopFolk != null;
            }
            if (GameInput.KeyDown(GKey.M)) { showWorld = !showWorld; showDiary = showParty = false; }
            if (GameInput.KeyDown(GKey.N)) { showDiary = !showDiary; showWorld = showParty = false; diaryPage = 99; }
            if (Party.Roster.Count > 0 && GameInput.KeyDown(GKey.P)) { showParty = !showParty; showWorld = showDiary = false; }   // 隊伍（第 31 批）
            if ((showWorld || showDiary || showParty) && GameInput.KeyDown(GKey.Escape)) { showWorld = showDiary = showParty = false; return true; }
            return false;
        }

        void DrawStoryHud(float W, float H)
        {
            if (Event.current.type == EventType.Repaint)
            {
                float t = Time.unscaledTime - placeAt;
                if (t < 4f && placeName != null)
                {
                    float a = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((4f - t) / 0.9f), x = 40f - 14f * (1f - Mathf.Clamp01(t / 0.7f));
                    ShadowLabel(new Rect(x, 138f + MateRows, 420f, 46f), placeName, new Color(1f, 0.97f, 0.88f, a), shadowLeft, 32);
                    Fill(new Rect(x, 186f + MateRows, 190f * Mathf.Clamp01(t / 1.0f), 2f), new Color(1f, 0.86f, 0.50f, a * 0.9f));
                }
                var cam = Camera.main;
                if (cam != null && shopFolk == null && !showWorld && !showDiary && !showParty)
                    foreach (var v in Villager.All)
                    {
                        Vector2 g;
                        if (v.Inside || v.BubbleLeft <= 0f || string.IsNullOrEmpty(v.Bubble) || Flat(v.transform.position) > 17f || !WorldToGUI(cam, v.HeadPos, out g)) continue;
                        MiniTalk(g, v.Bubble, Mathf.Clamp01(v.BubbleLeft / 0.4f));
                    }
            }
            if (showWorld) DrawWorldMap(W, H);
            else if (showDiary) DrawDiary(W, H);
            else if (showParty && Party.Roster.Count > 0) DrawParty(W, H);
            if (shopFolk != null) DrawStoryShop(W, H);
        }

        /// <summary>一張舊紙（跟旅程地圖同一種）</summary>
        static void PaperSheet(Rect r, float W, float H)
        {
            Fill(new Rect(0f, 0f, W, H), new Color(0.04f, 0.03f, 0.08f, 0.50f));
            Fill(new Rect(r.x + 7f, r.y + 9f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
            Fill(r, new Color(0.55f, 0.40f, 0.24f)); Fill(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), Sheet);
            for (int i = 0; i < 40; i++)
            {
                float a = Mathf.Repeat(i * 0.618f, 1f), b = Mathf.Repeat(i * 0.377f + 0.2f, 1f);
                UIArt.DrawCircle(new Vector2(r.x + 40f + a * (r.width - 80f), r.y + 40f + b * (r.height - 80f)), 8f + i % 5 * 9f, new Color(0.72f, 0.54f, 0.32f, 0.05f), UIArt.Glow);
            }
        }

        /// <summary>紙上的按鈕</summary>
        bool Tab(Rect r, string text, bool on, bool can = true)
        {
            bool over = can && r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(r, on ? Brick : over ? new Color(0.86f, 0.72f, 0.48f) : new Color(0.80f, 0.66f, 0.44f, can ? 1f : 0.4f));
                PlainLabel(r, text, on ? Color.white : can ? Ink : InkSoft, 15, false);
            }
            return can && GUI.Button(r, "", GUIStyle.none);
        }

        // ───────────────────────── 商店 ─────────────────────────

        const int ShopRows = 7;

        static List<ItemData> ShopList()
        {
            var l = new List<ItemData>();
            if (!shopSell) { foreach (var id in StoryShop.Stock(shopFolk.id)) { var d = ItemDatabase.Get(id); if (d != null) l.Add(d); } return l; }
            foreach (var it in P.inventory.items)
            {
                var d = ItemDatabase.Get(it.id);
                if (d == null || StoryShop.Sell(d) <= 0) continue;
                bool gear = EquipDatabase.IsEquip(d), arm = d.type == ItemType.Weapon;
                if (shopFolk.id == "amo" ? !gear : gear && arm == (shopFolk.id == "bern")) l.Add(d);      // 每間店只收自己那一行的東西
            }
            return l;
        }

        void DrawStoryShop(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 400f, H * 0.5f - 235f, 800f, 470f));
            bool paint = Event.current.type == EventType.Repaint;
            var list = ShopList();
            int pages = Mathf.Max(1, (list.Count + ShopRows - 1) / ShopRows);
            shopPage = Mathf.Clamp(shopPage, 0, pages - 1);
            shopPick = Mathf.Clamp(shopPick, 0, Mathf.Max(0, list.Count - 1));
            if (paint)
            {
                PaperSheet(r, W, H);
                DrawFace(new Vector2(r.x + 66f, r.y + 58f), 42f, shopFolk.face, Gold);
                string t = shopFolk.id == "bern" ? "鐵鎚與星" : shopFolk.id == "shira" ? "厚皮防具" : "小瓶子雜貨";
                PlainLabel(new Rect(r.x + 124f, r.y + 18f, 300f, 32f), t, Ink, 24, true);
                PlainLabel(new Rect(r.x + 124f, r.y + 52f, 400f, 24f), shopFolk.name + "：「" + shopSay + "」", InkSoft, 15, true);
                PlainLabel(new Rect(r.xMax - 210f, r.y + 20f, 180f, 28f), "金幣　" + P.stats.coins.ToString("N0"), Brick, 18, false);
                Fill(new Rect(r.x + 28f, r.y + 104f, r.width - 56f, 1.5f), InkSoft);
            }
            if (Tab(new Rect(r.xMax - 206f, r.y + 58f, 84f, 30f), "買", !shopSell)) { shopSell = false; shopPick = shopPage = 0; }
            if (Tab(new Rect(r.xMax - 114f, r.y + 58f, 84f, 30f), "賣", shopSell)) { shopSell = true; shopPick = shopPage = 0; }

            if (list.Count == 0 && paint) PlainLabel(new Rect(r.x + 28f, r.y + 200f, 430f, 30f), shopSell ? "沒有可以賣給" + shopFolk.name + "的東西。" : StoryMode.Now < StoryMode.Step.Evening ? "「好劍要等對的時候。晚一點再來看看。」" : "「你們的武器，都已經在手上了。」", InkSoft, 16, false);
            for (int k = 0; k < ShopRows && shopPage * ShopRows + k < list.Count; k++)
            {
                int i = shopPage * ShopRows + k;
                var d = list[i];
                Rect q = new Rect(r.x + 28f, r.y + 116f + k * 41f, 430f, 37f);
                int cost = shopSell ? StoryShop.Sell(d) : StoryShop.Buy(d);
                bool rich = shopSell || P.stats.coins >= cost;
                if (paint)
                {
                    if (i == shopPick) Fill(q, new Color(0.94f, 0.76f, 0.44f, 0.75f)); else if (q.Contains(Event.current.mousePosition)) Fill(q, new Color(0.94f, 0.80f, 0.54f, 0.4f));
                    UIArt.DrawCircle(new Vector2(q.x + 21f, q.center.y), 11f, Ink, UIArt.CircleFlat); UIArt.DrawCircle(new Vector2(q.x + 21f, q.center.y), 9f, d.color, UIArt.CircleFlat);
                    TalkArt(); TalkStar(new Vector2(q.x + 21f, q.center.y), 6f, new Color(1f, 1f, 1f, 0.75f));
                    int have = P.inventory.Count(d.id);
                    PlainLabel(new Rect(q.x + 42f, q.y, 250f, q.height), d.name + (have > 0 ? "　×" + have : ""), HeroWeapons.Tone(d, true, rich ? Ink : InkSoft), 17, true);
                    var user = EquipDatabase.IsEquip(d) ? Party.WhoCan(d) : null;      // 隊伍裡誰能用（第 31 批）
                    if (!shopSell && user != null)
                    {
                        int sign; string c = StoryShop.Compare(d, user, out sign);
                        PlainLabel(new Rect(q.x + 236f, q.y, 100f, q.height), c == "穿在身上" ? c : sign > 0 ? "▲ 變強" : sign < 0 ? "▼ 變弱" : "", sign > 0 ? Better : InkSoft, 14, true);
                    }
                    PlainLabel(new Rect(q.xMax - 90f, q.y, 80f, q.height), cost.ToString("N0"), rich ? Ink : Brick, 17, false);
                }
                if (GUI.Button(q, "", GUIStyle.none)) { shopPick = i; GameAudio.Sfx("click"); }
            }
            if (pages > 1)
            {
                if (Tab(new Rect(r.x + 28f, r.yMax - 46f, 70f, 28f), "上一頁", false, shopPage > 0)) { shopPage--; shopPick = shopPage * ShopRows; }
                if (Tab(new Rect(r.x + 106f, r.yMax - 46f, 70f, 28f), "下一頁", false, shopPage < pages - 1)) { shopPage++; shopPick = shopPage * ShopRows; }
            }

            // ── 右邊：這件東西的說明、換上去差多少 ──
            Rect b = new Rect(r.x + 476f, r.y + 116f, 296f, 284f);
            if (paint) { Fill(b, new Color(0.62f, 0.47f, 0.30f)); Fill(new Rect(b.x + 3f, b.y + 3f, b.width - 6f, b.height - 6f), Card); }
            if (list.Count > 0)
            {
                var d = list[shopPick];
                bool gear = EquipDatabase.IsEquip(d);
                if (paint)
                {
                    PlainLabel(new Rect(b.x + 18f, b.y + 14f, b.width - 36f, 28f), d.name, HeroWeapons.Tone(d, true, Ink), 21, true);
                    PlainLabel(new Rect(b.x + 18f, b.y + 46f, b.width - 36f, 60f), d.desc, InkSoft, 14, true, true);
                    if (gear)
                    {
                        var user = Party.WhoCan(d); bool can = user != null; var us = can ? user.stats : P.stats;
                        PlainLabel(new Rect(b.x + 18f, b.y + 104f, b.width - 36f, 22f), can ? us.charName + (us.baseLevel < d.reqLevel ? "　Lv " + d.reqLevel + " 才拿得動" : "　可以用") : "現在沒有人會用", can && us.baseLevel >= d.reqLevel ? Better : Brick, 15, true);
                        if (can && !shopSell)
                        {
                            int sign; string c = StoryShop.Compare(d, user, out sign);
                            PlainLabel(new Rect(b.x + 18f, b.y + 134f, b.width - 36f, 20f), "換上去以後", InkSoft, 13, true);
                            PlainLabel(new Rect(b.x + 18f, b.y + 154f, b.width - 36f, 50f), c, sign > 0 ? Better : sign < 0 ? Brick : Ink, 17, true, true);
                        }
                    }
                }
                Rect go = new Rect(b.x + 18f, b.yMax - 56f, 126f, 40f), more = new Rect(b.xMax - 144f, b.yMax - 56f, 126f, 40f);
                if (!shopSell)
                {
                    bool rich = P.stats.coins >= StoryShop.Buy(d);
                    if (Tab(go, rich ? "買一個" : "錢不夠", false, rich) && StoryShop.TryBuy(d, P)) shopSay = gear ? "好眼光。" : "謝謝！還要別的嗎？";
                    var wear = gear ? Party.WhoCan(d) : null;
                    if (wear != null && P.inventory.Count(d.id) > 0 && EquipDatabase.Why(d, wear.stats) == null && Tab(more, wear.Mine ? "換上去" : "給" + wear.stats.charName + "穿", false)) { if (wear.Equip(d.id)) shopSay = "很適合你。"; }
                }
                else
                {
                    int have = P.inventory.Count(d.id);
                    if (Tab(go, "賣一個", false)) { StoryShop.TrySell(d, P, 1); shopSay = "好，我收下了。"; }
                    if (have > 1 && Tab(more, "全部賣掉", false)) { StoryShop.TrySell(d, P, have); shopSay = "這麼多！謝啦。"; }
                }
            }
            if (Tab(new Rect(r.xMax - 158f, r.yMax - 52f, 130f, 34f), "離開（Esc）", false)) shopFolk = null;
        }

        // ───────────────────────── 世界地圖 ─────────────────────────

        class Spot { public string id, name; public float x, y; public Spot(string id, string name, float x, float y) { this.id = id; this.name = name; this.x = x; this.y = y; } }
        static readonly Spot[] spots =
        {
            new Spot(StoryScene.Village, "星落村", 0.15f, 0.62f), new Spot(StoryScene.Trail, "村外小徑", 0.33f, 0.70f), new Spot("mist_forest", "迷霧森林", 0.49f, 0.52f), new Spot("ruins", "古代遺跡", 0.60f, 0.70f), new Spot("spring", "聖獸之泉", 0.71f, 0.46f), new Spot("wind_hill", "望風坡", 0.86f, 0.58f),
        };

        /// <summary>西方大陸：只看得到走過的地方，不能點了就過去</summary>
        void DrawWorldMap(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 400f, H * 0.5f - 235f, 800f, 470f));
            if (Event.current.type == EventType.Repaint)
            {
                PaperSheet(r, W, H);
                var chart = Pic("worldchart");       // 淡淡的手繪地圖底
                if (chart != null) { GUI.color = new Color(1f, 1f, 1f, 0.55f); GUI.DrawTexture(new Rect(r.x + 14f, r.y + 14f, r.width - 28f, r.height - 28f), chart, ScaleMode.ScaleAndCrop); GUI.color = Color.white; }
                PlainLabel(new Rect(r.x, r.y + 16f, r.width, 34f), "西方大陸", Ink, 25, false);
                PlainLabel(new Rect(r.x, r.y + 50f, r.width, 20f), "走過的地方，會自己長出顏色", InkSoft, 13, false);
                for (int i = 0; i + 1 < spots.Length; i++)
                {
                    Vector2 a = At(r, spots[i]), b = At(r, spots[i + 1]);
                    bool seen = StoryMode.Seen.Contains(spots[i + 1].id), next = StoryMode.Seen.Contains(spots[i].id);
                    if (!next) break;
                    int n = Mathf.RoundToInt((b - a).magnitude / 13f);
                    for (int k = 4; k < n - 3; k++) UIArt.DrawCircle(Vector2.Lerp(a, b, k / (float)n) + new Vector2(0f, Mathf.Sin(k * 0.55f) * 5f), 2.6f, seen ? new Color(0.70f, 0.28f, 0.18f, 0.9f) : new Color(0.45f, 0.34f, 0.22f, 0.35f), UIArt.CircleFlat);
                }
                for (int i = 0; i < spots.Length; i++)
                {
                    var s = spots[i];
                    Vector2 c = At(r, s);
                    bool seen = StoryMode.Seen.Contains(s.id), here = MapRegistry.Current.id == s.id;
                    const float R = 45f;
                    if (seen)
                    {
                        UIArt.DrawCircle(c + new Vector2(2f, 4f), R + 4f, new Color(0f, 0f, 0f, 0.28f), UIArt.CircleFlat);
                        UIArt.DrawCircle(c, R + 4f, here ? Brick : Ink, UIArt.CircleFlat);
                        var pic = Pic("place_" + s.id);
                        if (pic != null) GUI.DrawTexture(new Rect(c.x - R, c.y - R, R * 2f, R * 2f), pic); else UIArt.DrawCircle(c, R, new Color(0.48f, 0.58f, 0.36f), UIArt.CircleFlat);
                        PlainLabel(new Rect(c.x - 80f, c.y + R + 6f, 160f, 22f), s.name, Ink, 16, false);
                        if (here) DrawFace(c + new Vector2(-34f, -38f + Mathf.Sin(Time.unscaledTime * 2.4f) * 2.5f), 20f, PlayerFace, Brick);
                    }
                    else if (i > 0 && StoryMode.Seen.Contains(spots[i - 1].id))      // 下一個地方：只看得到一團霧
                    {
                        for (int k = 0; k < 5; k++) UIArt.DrawCircle(c + new Vector2(Mathf.Cos(k * 1.7f + i) * 20f, Mathf.Sin(k * 2.1f + i) * 13f), 30f, new Color(1f, 0.98f, 0.92f, 0.65f), UIArt.Glow);
                        PlainLabel(new Rect(c.x - 80f, c.y - 12f, 160f, 24f), "？", InkSoft, 20, false);
                    }
                }
            }
            if (Tab(new Rect(r.center.x - 65f, r.yMax - 48f, 130f, 32f), "收起來（M）", false)) showWorld = false;
        }

        static Vector2 At(Rect r, Spot s) { return new Vector2(r.x + r.width * s.x, r.y + 30f + (r.height - 60f) * s.y - 10f); }

        // ───────────────────────── 日記 ─────────────────────────

        void DrawDiary(float W, float H)
        {
            const int Rows = 6;
            Rect r = Reg(new Rect(W * 0.5f - 330f, H * 0.5f - 245f, 660f, 490f));
            int pages = Mathf.Max(1, (StoryMode.Diary.Count + Rows - 1) / Rows);
            diaryPage = Mathf.Clamp(diaryPage, 0, pages - 1);
            if (Event.current.type == EventType.Repaint)
            {
                PaperSheet(r, W, H);
                PlainLabel(new Rect(r.x, r.y + 18f, r.width, 34f), StoryMode.Hero + "的日記", Ink, 25, false);
                PlainLabel(new Rect(r.x, r.y + 53f, r.width, 22f), "現在：" + StoryGuide.Current.text, Brick, 14, false);   // 第 30 批
                if (StoryMode.Diary.Count == 0) PlainLabel(new Rect(r.x, r.center.y - 20f, r.width, 30f), "還沒有寫東西。", InkSoft, 16, false);
                for (int k = 0; k < Rows && diaryPage * Rows + k < StoryMode.Diary.Count; k++)
                {
                    float y = r.y + 88f + k * 56f;
                    TalkArt(); TalkStar(new Vector2(r.x + 52f, y + 13f), 9f, TalkGold);
                    PlainLabel(new Rect(r.x + 74f, y, r.width - 126f, 50f), StoryMode.Diary[diaryPage * Rows + k], Ink, 16, true, true);
                    Fill(new Rect(r.x + 74f, y + 49f, r.width - 126f, 1f), new Color(0.30f, 0.20f, 0.12f, 0.15f));
                }
                PlainLabel(new Rect(r.x + 30f, r.yMax - 46f, 100f, 28f), (diaryPage + 1) + "／" + pages, InkSoft, 14, false);
            }
            if (Tab(new Rect(r.x + 140f, r.yMax - 48f, 90f, 32f), "上一頁", false, diaryPage > 0)) diaryPage--;
            if (Tab(new Rect(r.x + 240f, r.yMax - 48f, 90f, 32f), "下一頁", false, diaryPage < pages - 1)) diaryPage++;
            if (Tab(new Rect(r.xMax - 170f, r.yMax - 48f, 130f, 32f), "收起來（N）", false)) showDiary = false;
        }
    }
}
