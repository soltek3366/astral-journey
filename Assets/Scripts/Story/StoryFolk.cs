using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>一天的時段：村民照時段換地方、換話說</summary>
    public enum DayPart { Day, Dusk, Night, Late }

    /// <summary>
    /// 星落村的 12 個村民和路上的牧羊少年：名字、模型、作息、台詞（第 28 批）。
    /// 每個人都記得九年前的同一個晚上，可是每個人看到的奇怪地方都不一樣，合起來才看得出來。
    /// </summary>
    public class StoryFolk
    {
        /// <summary>走到 (x, z)，面向 yaw，停 wait 秒；say = 停下來時自言自語的話（頭上的小泡泡）</summary>
        public class Act { public float x, z, yaw, wait; public string say; public Act(float x, float z, float yaw, float wait, string say = null) { this.x = x; this.z = z; this.yaw = yaw; this.wait = wait; this.say = say; } }

        public string id, name, model, face, skin;   // skin：換一張貼圖（米可）
        public float speed = 1.5f;
        public Vector3 door;                         // 進屋時走到哪裡
        public Act[] day, dusk, night, late;         // null = 在屋子裡
        public string note;                          // 第一次說完話，日記記下的事
        public string[] first, atDay, atDusk, atNight;
        public string map = StoryScene.Village;
        public float height = CharacterModels.Height;

        public Act[] Plan(DayPart p) { return p == DayPart.Day ? day : p == DayPart.Dusk ? dusk : p == DayPart.Night ? night : late; }

        static Act A(float x, float z, float yaw, float wait, string say = null) { return new Act(x, z, yaw, wait, say); }

        static Act[] Ring(float r, float from, string say)      // 繞著噴水池跑
        {
            var l = new Act[10];
            for (int i = 0; i < l.Length; i++) { float a = (from + i * 36f) * Mathf.Deg2Rad; l[i] = A(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 180f, i == 6 ? 1.6f : 0f, i == 6 ? say : null); }
            return l;
        }

        public static StoryFolk Get(string id) { foreach (var f in All) if (f.id == id) return f; return id == Shepherd.id ? Shepherd : null; }

        /// <summary>頭像（Resources/Portraits/）；不是新故事的人就回傳 null</summary>
        public static string FaceOf(string who)
        {
            if (who == StoryMode.Hero) return "hero_sword";
            foreach (var f in All) if (f.name == who) return f.face;
            foreach (var d in Party.Known) if (d.name == who) return d.face;      // 夥伴（第 31 批）
            return who == Shepherd.name ? Shepherd.face : null;
        }

        public static readonly StoryFolk[] All =
        {
            new StoryFolk
            {
                id = "martha", name = "瑪莎婆婆", model = "chr_granny", face = "chr_granny", speed = 1.0f, height = 2.2f, door = new Vector3(0f, 0f, 27.8f),
                day = new[] { A(6.4f, 25.9f, 0f, 11f, "這一把再曬半天就好……"), A(1.8f, 25.2f, 180f, 6f), A(8.4f, 23.2f, 330f, 7f, "月見草、銀葉、甘菊……") },
                dusk = new[] { A(-3.4f, 8.6f, 180f, 7f, "燈籠掛低一點，孩子們才看得到。"), A(5.6f, -6.8f, 0f, 7f), A(-7.0f, -4.4f, 60f, 6f, "今年也平平安安的。") },
                night = new[] { A(0f, 7.6f, 180f, 20f), A(1.8f, 8.4f, 180f, 14f, "……九年了啊。") },
                note = "瑪莎婆婆說，九年前的星辰祭，我一個人站在村口，什麼都不記得。",
            },
            new StoryFolk
            {
                id = "bern", name = "伯恩", model = "chr_weapon_merchant", face = "chr_weapon_merchant", door = new Vector3(-21f, 0f, 6.4f),
                night = new[] { A(8.2f, -3.4f, 300f, 16f, "來！敬今年的星星！"), A(6.4f, -5.6f, 330f, 12f) },
                note = "伯恩說，我十歲的手上，就已經有握劍的繭。",
                first = new[] { "伯恩|喲，艾倫！終於來了。祭典要用的釘子對吧？早就幫你挑好了，一根都沒有歪。", "伯恩|還有這個。拿去。", "旁白|伯恩從櫃台下面拿出一把旅人用的長劍。舊是舊了，劍柄上的皮卻是新纏的。", "艾倫|咦，給我的？可是今天又不是我生日。", "伯恩|你哪有生日啊。所以我自己挑了一天。", "伯恩|……九年前你站在村口的時候，瘦得跟柴一樣。我抓你的手想帶你進來，嚇了一跳。", "伯恩|你的手上全是繭。握劍的繭。十歲的小孩，要握多少年才會有那種手？", "艾倫|……我不記得了。", "伯恩|我知道。所以我才想，總有一天要把劍還給你。", "旁白|伯恩又從抽屜裡摸出一本封面磨破的小冊子。", "伯恩|順便拿去。我年輕的時候照著抄的，字很醜，圖更醜。先把第一頁看懂就好。" },
                atDay = new[] { "伯恩|劍要常擦。你不照顧它，它也不會照顧你。", "伯恩|站著幹嘛，挑一把啊。看到喜歡的，手會先知道。" },
                atNight = new[] { "伯恩|今天店裡不做生意！鐵匠也是會看星星的。", "伯恩|……欸艾倫。要是有一天你真的要走，先來找我。我不攔你，我只是想把劍再磨一次。" },
            },
            new StoryFolk
            {
                id = "shira", name = "席拉", model = "chr_mage", face = "chr_mage", door = new Vector3(-21f, 0f, -11.6f),
                night = new[] { A(-7.6f, -5.4f, 40f, 15f), A(-5.2f, -7.4f, 20f, 13f, "今晚的風是暖的。") },
                note = "席拉說，那天之前下了三天的雨，我的鞋底卻一點泥都沒有。",
                first = new[] { "席拉|彩布在這裡。藍的掛高，紅的掛低，別弄反了。", "艾倫|席拉姊每年都講一樣的話。", "席拉|因為你每年都弄反。", "席拉|……你現在穿的那雙鞋，也該換了吧。鞋子會說話的，你知道嗎？", "席拉|走過哪裡、走了多遠，看鞋底就知道。所以九年前我第一眼看的，是你的鞋。", "席拉|那之前下了三天的雨，路上全是爛泥。可是你的鞋底是乾淨的。一點泥都沒有。", "艾倫|……那我是怎麼走到村口的？", "席拉|我也想知道。所以才一直沒有說。" },
                atDay = new[] { "席拉|皮要軟，縫線要密。人也差不多是這樣。", "席拉|來，手伸出來。……又長高了。袖子要放一點。" },
                atNight = new[] { "席拉|平常只看得到你們的鞋子，今天終於可以看臉了。", "席拉|藍的在高處，紅的在低處。今年你沒有弄反呢。" },
            },
            new StoryFolk
            {
                id = "amo", name = "阿茉", model = "chr_item_merchant", face = "chr_item_merchant", door = new Vector3(21f, 0f, 6.4f), speed = 1.8f,
                night = new[] { A(3.4f, 9.4f, 200f, 5f, "一人一個，不要搶！"), A(-3.4f, 9.4f, 160f, 5f), A(-4.4f, -8.2f, 20f, 5f, "還有誰沒有燈籠？"), A(4.4f, -8.2f, 340f, 5f) },
                note = "阿茉第一次給我糖的時候，我說：「上次也是這個味道。」",
                first = new[] { "阿茉|燈籠紙！有！等我一下，我記得放在……第三層……不對，第四層……", "旁白|瓶子叮叮噹噹響了一陣。", "阿茉|找到了！給你，十二張，一人一張。我數過三遍。", "艾倫|謝啦。你那個橘子糖還有嗎？", "阿茉|有是有。……說到這個，我可以問一件很奇怪的事嗎？", "阿茉|九年前你剛來，誰跟你講話都不回答。我就塞了一顆橘子糖給你。那是我那天早上才第一次做出來的。", "阿茉|你吃了一口，然後說：「上次也是這個味道。」", "艾倫|……上次？", "阿茉|對啊，哪來的上次啊。我一直想問，又怕你覺得我在怪你。" },
                atDay = new[] { "阿茉|紅的補體力，藍的補精神，橘色的是糖果，不要搞混喔！", "阿茉|路上撿到什麼奇怪的東西都可以拿來，我都收。我就是喜歡奇怪的東西。" },
                atNight = new[] { "阿茉|燈籠紙一人一張。你的我幫你留著最平的那一張。", "阿茉|想好要寫什麼了嗎？不可以說出來喔，說出來就不靈了。" },
            },
            new StoryFolk
            {
                id = "ada", name = "艾達", model = "chr_guide", face = "guide", door = new Vector3(21f, 0f, -12.0f),
                day = new[] { A(23.6f, -13.8f, 150f, 9f, "祭典前一定要掃乾淨。"), A(18.8f, -14.2f, 200f, 9f), A(21.4f, -14.6f, 0f, 6f, "窗戶也擦一下好了。") },
                note = "艾達說，我剛來的時候睡了三天，一直說同一句夢話：「這次換我。」",
                first = new[] { "艾達|早安，艾倫。又做惡夢了？你的眼睛好紅。", "艾倫|……看得出來喔。", "艾達|開旅店的人，看眼睛就知道昨晚睡得好不好。", "艾達|你啊，從第一天就睡不好。九年前瑪莎婆婆先把你抱來我這裡，你整整睡了三天。", "艾達|一直在說夢話，而且都是同一句。", "艾倫|我說什麼？", "艾達|「這次換我。」", "艾達|……我那時候想，這麼小的孩子，到底答應了誰什麼事啊。" },
                atDay = new[] { "艾達|累了就進來睡一下。你的床單我都另外洗的，有太陽的味道。" },
                atDusk = new[] { "艾達|湯在煮了，今天放了南瓜。聞得到嗎？", "艾達|祭典那天晚上，旅店的門不關。不管誰來，都有地方睡。" },
                atNight = new[] { "艾達|外面很熱鬧呢。……我？我在這裡聽就好，總要有人留一盞燈。" },
            },
            new StoryFolk
            {
                id = "toto", name = "老鐸", model = "chr_merchant", face = "chr_merchant", speed = 1.3f, door = new Vector3(-34f, 0f, -31.6f),
                day = new[] { A(-38.2f, 9.0f, 270f, 5f), A(-45.0f, 9.0f, 0f, 8f, "嗯，這一片可以收了。"), A(-51.2f, 9.0f, 180f, 7f), A(-43.0f, 8.8f, 180f, 6f, "彎腰、站直、彎腰、站直……唉喲。") },
                dusk = new[] { A(-35.8f, 3.0f, 90f, 3f, "收工囉——"), A(-14.0f, 2.0f, 90f, 1f), A(-1.8f, -20.0f, 180f, 2f), A(-20.0f, -34.4f, 270f, 1f), A(-31.6f, -33.2f, 0f, 30f, "吃飽再去看星星。"), A(-18.0f, -34.2f, 90f, 2f), A(0.6f, -18.0f, 0f, 2f) },
                night = new[] { A(-9.0f, -1.6f, 90f, 18f, "年輕的時候，我一次可以吃五串。"), A(-8.2f, 2.6f, 110f, 14f) },
                note = "「艾倫」這個名字，是我自己說的。我說，有人這樣叫我。",
                first = new[] { "老鐸|喔，是艾倫啊。你看今年的麥子，好不好看？", "艾倫|好看。跟去年一樣好看。", "老鐸|去年？去年下大雨，全倒光啦。你記錯了吧。", "艾倫|……是嗎。", "老鐸|不過啊，這讓我想起你剛來的那晚。你那時候連名字都不知道。", "艾倫|那「艾倫」是誰取的？", "老鐸|……你自己說的啊。你說，有人這樣叫你。", "艾倫|誰？", "老鐸|我們也問了啊。你想了好久，後來就哭了。" },
                atDay = new[] { "老鐸|種田的人不太抬頭。抬頭的時候，通常都是要下雨了。", "老鐸|不過昨天晚上沒有雲，北邊那顆星星卻一直閃。閃得我心裡毛毛的。" },
                atDusk = new[] { "老鐸|餓了餓了。我家老太婆在世的時候，祭典這天一定煮玉米湯。", "老鐸|現在換我煮。煮得比較難喝，但是她不能抱怨了。" },
                atNight = new[] { "老鐸|願望啊？我每年都寫一樣的。「明年也讓我寫一張」。", "老鐸|簡單吧。可是越老越覺得，這個願望好貪心啊。" },
            },
            new StoryFolk
            {
                id = "mugi", name = "小麥", model = "chr_child", face = "chr_child", speed = 3.3f, height = 1.75f, door = new Vector3(-34f, 0f, -31.6f),
                day = Ring(7.0f, 0f, "快來追我啊——"),
                dusk = new[] { A(-1.5f, -6.6f, 100f, 6f, "從前從前！天上有兩顆月亮！"), A(-0.4f, -5.8f, 100f, 4f, "啊——有一顆掉下來了！") },
                night = new[] { A(2.6f, -7.6f, 0f, 5f, "飛高一點！再高一點！"), A(-2.6f, -8.4f, 30f, 4f), A(0.4f, -9.4f, 0f, 4f) },
                note = "小麥問，月亮掉下來的時候，有沒有人去接它。",
                first = new[] { "小麥|艾倫哥！你擋到路了！米可要抓到我了！", "艾倫|抱歉抱歉。你們在玩什麼？", "小麥|演戲的練習！傍晚要演給大家看的，〈兩顆月亮〉！", "小麥|我演掉下來的那一顆。米可演留在天上的那一顆。", "艾倫|掉下來的比較難演吧？", "小麥|才不會。掉下來一下子就好了。米可要一直站著，站到最後。" },
                atDay = new[] { "小麥|呼、呼……我還可以再跑一百圈！", "小麥|艾倫哥，長大以後腳會變快嗎？還是只會變長？" },
                atDusk = new[] { "小麥|艾倫哥，月亮掉下來的時候，有沒有人去接它？", "艾倫|那我去接。", "米可|會被壓扁啦。", "小麥|不會啦！艾倫哥很大隻！" },
                atNight = new[] { "小麥|我寫了三個願望，字擠在一起，星星看得懂嗎？" },
            },
            new StoryFolk
            {
                id = "miko", name = "米可", model = "chr_child", skin = "tex_child_b", face = "chr_child_b", speed = 3.1f, height = 1.70f, door = new Vector3(-15f, 0f, -31.4f),
                day = Ring(6.6f, -62f, "等、等一下啦……"),
                dusk = new[] { A(1.5f, -6.6f, 260f, 6f, "我、我是留在天上的月亮……"), A(1.2f, -5.6f, 250f, 5f, "……你在下面，會冷嗎？") },
                night = new[] { A(-0.6f, -7.8f, 0f, 6f), A(3.4f, -9.0f, 340f, 5f, "掉到樹上了啦！") },
                note = "米可不喜歡那齣戲。留在天上的那顆月亮，沒有人問它難不難過。",
                first = new[] { "米可|呼……艾倫哥，小麥都不等我。", "艾倫|你演留在天上的那顆月亮，對吧？", "米可|嗯。可是我不喜歡。", "艾倫|為什麼？", "米可|大家都在說掉下來的那顆好可憐。都沒有人問留下來的那顆，以後一個人要怎麼辦。", "艾倫|……", "米可|所以我偷偷加了一句台詞。你傍晚來聽。" },
                atDay = new[] { "米可|我的台詞只有三句，可是我練了一百遍。" },
                atDusk = new[] { "米可|「你在下面，會冷嗎？」", "米可|……這就是我加的那一句。很奇怪嗎？", "艾倫|不會。很好聽。" },
                atNight = new[] { "米可|我的燈籠寫：「希望掉下去的月亮，有人陪。」" },
            },
            new StoryFolk
            {
                id = "mira", name = "米拉", model = "chr_female_mage", face = "chr_female_mage", door = new Vector3(-15f, 0f, -31.4f),
                day = new[] { A(-15f, -32.2f, 180f, 8f, "線不夠了……還是跟席拉借好了。"), A(-3.4f, -34f, 90f, 0f), A(-0.4f, -20f, 0f, 0f), A(-8f, -13.6f, 270f, 0f), A(-19.4f, -13.4f, 0f, 9f, "席拉！紅線借我一卷！"), A(-6f, -13.8f, 90f, 0f), A(0.4f, -24f, 180f, 0f), A(-8.6f, -33.4f, 0f, 6f) },
                dusk = new[] { A(-6.6f, -9.0f, 180f, 8f, "左邊再高一點……好了。"), A(6.6f, -9.0f, 180f, 8f), A(6.6f, 10.0f, 0f, 8f), A(-6.6f, 10.0f, 0f, 8f, "彩帶要會飄才好看。") },
                night = new[] { A(-3.8f, 6.6f, 150f, 16f), A(-5.8f, 4.0f, 120f, 12f, "……他說過，看到燈籠就會回來。") },
                note = "米拉留著我那天穿的衣服。上面的縫法，她九年都學不會。",
                first = new[] { "米拉|別動！……好，你肩膀上有線頭。", "艾倫|米拉姊，妳連走路都在看別人的衣服。", "米拉|職業病嘛。……說到衣服，你小時候穿的那件，我還留著喔。", "艾倫|九年前那件？", "米拉|嗯。袖子裡面的縫線是用很細很細的銀線，縫成星星的形狀，一個疊一個。從外面完全看不到。", "米拉|我學了九年，還是縫不出來。我去王都問過，那邊的師傅說，這種縫法早就沒有人會了。", "艾倫|……是誰縫的呢。", "米拉|不知道。不過會把花樣藏在裡面的人，大概不是要給別人看，是要給穿的人安心用的。" },
                atDay = new[] { "米拉|祭典的衣服還差三件。三件！天黑以前一定要縫完。" },
                atDusk = new[] { "米拉|彩帶掛好了，燈籠也掛好了。還差什麼呢……啊，還差人。" },
                atNight = new[] { "米拉|我的燈籠？……沒寫字啦。寫了怕他看不到，沒寫又怕他以為我忘了。" },
            },
            new StoryFolk
            {
                id = "vera", name = "薇拉", model = "chr_archer", face = "chr_archer", speed = 1.7f, door = new Vector3(15f, 0f, -31.6f),
                day = new[] { A(31.0f, 0.6f, 90f, 8f), A(41.2f, 3.0f, 90f, 7f, "……今天的鳥，好安靜。"), A(43.4f, 0.6f, 60f, 9f), A(36.0f, 2.6f, 0f, 6f) },
                dusk = new[] { A(33.0f, 2.8f, 90f, 14f), A(41.4f, 1.0f, 90f, 14f, "又有一隻兔子跑進村子。") },
                night = new[] { A(41.6f, 2.6f, 90f, 22f), A(38.6f, 1.2f, 90f, 12f, "森林太安靜了。") },
                late = new[] { A(41.6f, 2.6f, 90f, 40f), A(33.0f, 2.2f, 90f, 20f) },
                note = "薇拉追過我的腳印。腳印從草原正中間開始，前面什麼都沒有。",
                first = new[] { "薇拉|要出村？今天別走太遠。", "艾倫|怎麼了？", "薇拉|小動物都在往村子跑，森林那邊一隻都沒有。牠們在躲東西。", "薇拉|我靠腳印吃飯，只有兩次看不懂。這是第二次。", "艾倫|第一次呢？", "薇拉|你。", "薇拉|九年前我沿著你的腳印往回找，想找你的爸媽。腳印一直到草原正中間。", "薇拉|然後就沒有了。前面沒有腳印，沒有馬車，連草都沒有倒。", "薇拉|像是從天上下來的一樣。" },
                atDay = new[] { "薇拉|往東是村外小徑，再過去就是迷霧森林。小徑可以，森林不行。", "薇拉|那邊有些野獸最近脾氣很差。打不過就跑，不丟臉。" },
                atDusk = new[] { "薇拉|祭典你們去就好。橋總要有人看著。" },
                atNight = new[] { "薇拉|……你聽。沒有蟲在叫。" },
            },
            new StoryFolk
            {
                id = "sain", name = "賽恩", model = "chr_priest", face = "chr_priest", speed = 1.2f, door = new Vector3(19f, 0f, 28.2f),
                day = new[] { A(16.4f, 28.0f, 120f, 9f, "掃掉葉子，留下影子……"), A(21.8f, 27.6f, 230f, 9f), A(18.6f, 26.4f, 0f, 8f) },
                dusk = new[] { A(6.8f, 1.6f, 250f, 14f, "來，坐近一點。這個故事要小聲說。"), A(6.4f, -1.8f, 280f, 12f) },
                night = new[] { A(17.4f, 27.2f, 180f, 20f), A(20.8f, 27.0f, 200f, 16f, "一百零八、一百零九……") },
                note = "賽恩每年數星星。我來的那一晚，天上少了一顆。",
                first = new[] { "賽恩|早安，艾倫。來祈禱嗎？還是來躲瑪莎婆婆？", "艾倫|……都有一點。", "賽恩|呵呵，星星都看得到喔。你知道我每年祭典都要做什麼嗎？數星星。", "賽恩|從我的師父的師父開始，每年數一次，寫在本子上。三百年了，數字從來沒有變過。", "賽恩|只有一次例外。九年前，少了一顆。", "艾倫|那不就是……", "賽恩|就是你來的那一晚。", "賽恩|我沒有告訴任何人。星星少了一顆不是壞事，也許它只是找到了想去的地方。" },
                atDay = new[] { "賽恩|走夜路迷路的時候，找銀色的鹿。老人家都說，牠會帶人回家。", "賽恩|森林裡的鹿王，角像月光一樣。我小時候見過一次。" },
                atDusk = new[] { "賽恩|從前，天上有兩顆月亮，一顆管生，一顆管死。有一天，其中一顆掉了下來。", "賽恩|故事裡說，是管死的那顆掉了。……可是我的師父說，沒有人記得到底是哪一顆。" },
                atNight = new[] { "賽恩|一百一十一、一百一十二……啊，數到哪裡了。沒關係，從頭再來就好。" },
            },
            new StoryFolk
            {
                id = "rock", name = "洛克", model = "chr_thief", face = "chr_thief", speed = 2.0f, door = new Vector3(21f, 0f, -12.0f),
                day = new[] { A(27.0f, -13.4f, 200f, 24f, "啊——好閒。"), A(13.4f, -14.0f, 90f, 7f, "誰有工作不要找我喔。") },
                dusk = new[] { A(8.4f, 4.2f, 0f, 8f, "一個麵包……沒有人會發現的。"), A(12.4f, -4.6f, 220f, 6f, "（嚼嚼）"), A(10.4f, 3.4f, 320f, 6f) },
                night = new[] { A(1.4f, -8.8f, 330f, 8f, "換我當鬼！三、二、一！"), A(-1.6f, -7.2f, 60f, 6f), A(3.0f, -7.0f, 270f, 6f) },
                note = "洛克說，我第一次看到他的時候，就哭了。",
                first = new[] { "洛克|噓。你沒看到我，我也沒看到你。", "艾倫|伯恩在找你搬木頭。", "洛克|所以我才在這裡啊。……欸，等一下。你今天要去店裡跑腿對吧？順便幫我說我病了。", "艾倫|你每年都病。", "洛克|哈。……其實啊，第一個發現你的人是我，你知道嗎？九年前，我溜出去看流星。", "洛克|你就站在村口。我喊你一聲，你轉過來看到我，然後就哭了。", "艾倫|……我被你嚇到？", "洛克|不是那種哭。是那種……好像你以為再也看不到我了的那種。", "洛克|我長這麼大，還沒有人那樣看過我。害我後來都不好意思離開這個村子。" },
                atDay = new[] { "洛克|偷懶也是要技術的。站的地方要有影子，還要看得到伯恩從哪邊來。" },
                atDusk = new[] { "洛克|（嚼嚼）看什麼看，這是試吃。試吃懂不懂。" },
                atNight = new[] { "洛克|小鬼們太會跑了……呼……我可沒有放水喔。" },
            },
        };

        public static readonly StoryFolk Shepherd = new StoryFolk
        {
            id = "shepherd", name = "牧羊少年", model = "chr_player", face = "chr_player", map = StoryScene.Trail, speed = 1.4f,
            day = new[] { A(-16.0f, 0.4f, 0f, 10f, "乖，不要擠……"), A(-12.6f, 0.0f, 330f, 8f), A(-18.4f, -0.6f, 60f, 7f, "一、二、三、四、五……") },
            dusk = new[] { A(-16.0f, 0.4f, 0f, 14f, "天黑以前要數好……"), A(-13.4f, 0.2f, 20f, 10f) },
            night = new[] { A(-16.0f, 0.4f, 0f, 30f, "不怕不怕，我在這裡。") }, late = new[] { A(-16.0f, 0.4f, 0f, 30f, "不怕不怕，我在這裡。") },
            note = "路上的羊全部擠在羊圈最裡面。牠們怕的東西在東邊。",
            first = new[] { "牧羊少年|啊，艾倫哥。你來得正好，你看羊。", "艾倫|怎麼都擠在一起？", "牧羊少年|從昨天就這樣，草也不吃。而且你看，牠們全部都背對東邊。", "艾倫|東邊是……迷霧森林。", "牧羊少年|還有路上的兔子也怪怪的。以前看到人就跑，現在會衝過來。眼睛紅紅的。", "牧羊少年|艾倫哥，牠們是生病了嗎？", "艾倫|……不知道。你先不要離開羊圈，等一下我跟薇拉說。" },
            atDay = new[] { "牧羊少年|一、二、三、四、五。五隻都在。……我每過一下子就數一次。" },
            atDusk = new[] { "牧羊少年|祭典我就不去了。羊會怕，我也會怕。兩個怕的在一起，好像就比較不怕。" },
            atNight = new[] { "牧羊少年|噓……牠們好不容易才睡著。" },
        };

        // ───────────────────────── 現在要說什麼 ─────────────────────────

        static string[] Join(string[] a, string[] b) { if (a == null) return b; if (b == null) return a; var l = new List<string>(a); l.AddRange(b); return l.ToArray(); }

        /// <summary>現在跟這個人說話會聽到什麼</summary>
        public string[] Lines(DayPart part)
        {
            if (id == "martha") return Martha(part);
            if (!StoryMode.Met.Contains(id) && first != null) return first;
            var say = part == DayPart.Day ? atDay : part == DayPart.Dusk ? atDusk : atNight;
            return say ?? atDay ?? atNight;
        }

        static string[] Martha(DayPart part)
        {
            switch (StoryMode.Now)
            {
                case StoryMode.Step.Dream: case StoryMode.Step.Morning:
                    return new[]
                    {
                        "瑪莎婆婆|睡到太陽曬屁股才起來。又是那個夢？", "艾倫|……嗯。一樣的聲音。「請不要再拯救我了。」", "瑪莎婆婆|……", "瑪莎婆婆|夢就是夢。洗把臉就沒事了。",
                        "瑪莎婆婆|今天是星辰祭，我的手忙不過來。你替我跑三個地方，把東西拿回來。", "瑪莎婆婆|釘子跟伯恩拿，彩布在席拉那裡，燈籠紙找阿茉。路上看到誰都打聲招呼，知道嗎？",
                        "艾倫|知道啦。我又不是小孩了。", "瑪莎婆婆|九年前的今天，你一個人站在村口，連自己從哪裡來都說不出來。在我眼裡，你就一直是那麼小。",
                    };
                case StoryMode.Step.Errands:
                    return new[] { "瑪莎婆婆|還差" + (StoryMode.Has(1) ? "" : "伯恩的釘子、") + (StoryMode.Has(2) ? "" : "席拉的彩布、") + (StoryMode.Has(4) ? "" : "阿茉的燈籠紙、") + "慢慢來，不要用跑的。", "瑪莎婆婆|武器店和防具店在廣場西邊，道具店和旅店在東邊。看招牌就認得出來。" };
                case StoryMode.Step.Return:
                    return new[]
                    {
                        "瑪莎婆婆|都拿齊了？……嗯，釘子沒有歪，布也沒有拿錯。長大了啊。", "艾倫|婆婆，大家今天都跟我說了九年前的事。", "瑪莎婆婆|……都說了什麼？",
                        "艾倫|每個人說的都不一樣。可是每一件都很奇怪。", "艾倫|婆婆，妳看到的又是什麼？", "旁白|婆婆把一束月見草翻了面。翻了兩次。",
                        "瑪莎婆婆|我看到一個餓壞了的孩子。就這樣。", "旁白|婆婆從圍裙的口袋拿出一本薄薄的手記。", "瑪莎婆婆|這個你拿著。月見草怎麼止血、怎麼退燒，都寫在裡面。以後我不在旁邊，你要自己會。", "艾倫|婆婆要去哪裡？", "瑪莎婆婆|……去吧。傍晚到廣場來，今晚的星星會很多。",
                    };
                default:
                    if (part == DayPart.Night || part == DayPart.Late) return new[] { "瑪莎婆婆|你的燈籠紙在這裡。想寫什麼就寫什麼，不要給別人看。", "艾倫|婆婆寫了什麼？", "瑪莎婆婆|剛剛才說不要給別人看。" };
                    if (part == DayPart.Dusk) return new[] { "瑪莎婆婆|孩子們在演戲呢。每年都演一樣的，每年都有人哭。", "瑪莎婆婆|去看看吧。小的時候，你都看得最認真。" };
                    return new[] { "瑪莎婆婆|藥草要翻面，日子也要翻面。昨天曬過的那一面，就別一直看了。" };
            }
        }
    }
}
