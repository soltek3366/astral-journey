using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 城鎮居民的對話（第 11 批）：每打贏兩關，大家就會多想起一些事，說的話也會跟著變。
    /// 廣場上的四個人可以按 F 聊天；商人、鐵匠、嚮導、轉職官走近時頭上會冒出一句話。只在闖關模式出現。
    /// </summary>
    public static class TownTalk
    {
        public const int Moods = 6;

        /// <summary>現在是哪一段：0 還沒出發、1 打贏第 1～2 關、2 第 3～4 關、3 第 5～6 關、4 第 7～9 關、5 打贏諾克斯以後</summary>
        public static int Mood { get { return StageProgress.Top[StageDatabase.Count - 1] > 0 ? 5 : MoodOf(StageProgress.Unlocked - 1); } }
        public static int MoodOf(int cleared) { return Mathf.Clamp((cleared + 1) / 2, 0, 4); }

        // ───────────────────────── 廣場上的四個人 ─────────────────────────

        public class Person
        {
            public string id, name, model;
            public string[][] lines;   // 每一段說的話，寫法跟主線一樣：「名字|台詞」
        }

        public static readonly Person[] People =
        {
            new Person
            {
                id = "folk_mira", name = "米拉", model = "chr_female_mage",
                lines = new[]
                {
                    new[]
                    {
                        "米拉|早安！……咦，我剛剛要做什麼來著？",
                        "米拉|最近老是這樣。咒語念到一半，後半句就不見了。",
                        "旅人|米拉，你還記得我哥哥嗎？",
                        "米拉|哥哥？你不是一直都一個人住嗎？",
                    },
                    new[]
                    {
                        "米拉|你看！我今天把整段火焰咒都念完了，一個字都沒忘！",
                        "米拉|一定是因為湖邊的碎片不見了。旅人，是你做的吧？",
                    },
                    new[]
                    {
                        "米拉|我夢到一個圍藍圍巾的人，教我怎麼點亮第一根蠟燭。",
                        "旅人|……他笑起來是不是有點傻？",
                        "米拉|對！你怎麼知道？",
                    },
                    new[]
                    {
                        "米拉|我查了舊書。以前的人會把捨不得忘記的事，寄放在天上的星核裡。",
                        "米拉|所以碎片不是壞東西。它們只是碎了，一直在找自己少掉的部分。",
                    },
                    new[]
                    {
                        "米拉|我全都想起來了。你哥哥出發那天，拜託我幫忙看著你。",
                        "米拉|對不起，我居然忘了這麼重要的事。去吧，我們等你們兩個回來。",
                    },
                    new[]
                    {
                        "米拉|昨天晚上的星星，你看到了嗎？最亮的那顆，一直在閃。",
                        "米拉|點蠟燭的咒語，我教給隔壁的小孩了。你哥哥教我的，一個字都沒少。",
                    },
                },
            },
            new Person
            {
                id = "folk_noah", name = "諾亞", model = "chr_priest",
                lines = new[]
                {
                    new[]
                    {
                        "諾亞|今天又有人來問我，他在等誰。我也答不出來。",
                        "諾亞|旅人，把重要的事寫下來吧。記憶不見的時候，至少字還在。",
                    },
                    new[]
                    {
                        "諾亞|有位老奶奶想起了她丈夫的名字。她笑了，然後哭了很久。",
                        "諾亞|原來想起來……也會痛。",
                    },
                    new[]
                    {
                        "諾亞|有人問我，忘掉難過的事，不是比較好嗎？",
                        "旅人|……我不想忘。就算會難過。",
                        "諾亞|嗯。我也是這麼回答的。",
                    },
                    new[]
                    {
                        "諾亞|你說，有個人想讓妹妹回來……我可以懂他。",
                        "諾亞|可是離開的人，應該不會希望我們一直停在原地。",
                    },
                    new[]
                    {
                        "諾亞|記憶之碑亮了這麼多盞。大家每天都會去看一看。",
                        "諾亞|不管最後找到什麼答案，你都不是一個人。",
                    },
                    new[]
                    {
                        "諾亞|有人問我，一直記得一個不會回來的人，有什麼用？",
                        "諾亞|我說，你抬頭看看。",
                        "旅人|……嗯。今天也看得到。",
                    },
                },
            },
            new Person
            {
                id = "folk_vira", name = "薇拉", model = "chr_archer",
                lines = new[]
                {
                    new[]
                    {
                        "薇拉|城外的魔物都瘋了。牠們的眼神好像在問：「我是誰？」",
                        "薇拉|出門小心。等紅圈快滿的時候再翻滾，抓準了，下一擊會特別痛。",
                    },
                    new[]
                    {
                        "薇拉|蠻牙送了一籃蘋果來道歉。牠用頭頂著籃子，掉了一路。",
                        "薇拉|碎片拿走以後，牠們就跟以前一樣了。",
                    },
                    new[]
                    {
                        "薇拉|港口又有船進來了。夜影的手下在幫忙搬貨，真不敢相信。",
                        "薇拉|對了，魔王血條下面那條黃色的，打滿牠就會站不穩。別錯過。",
                    },
                    new[]
                    {
                        "薇拉|石屋村的燈又亮了。我從瞭望塔上數，一盞都沒少。",
                        "薇拉|……我也想起一件事。以前站在這裡瞭望的，是你哥哥。",
                    },
                    new[]
                    {
                        "薇拉|北邊的雪山整夜都在發光。下一塊碎片，一定在那裡。",
                        "薇拉|帶件厚一點的衣服。還有……帶他回來。",
                    },
                    new[]
                    {
                        "薇拉|瞭望塔的椅子修好了。就是你哥哥以前坐的那一張。",
                        "薇拉|想看星星的時候就上來。位子我幫你留著。",
                    },
                },
            },
            new Person
            {
                id = "folk_rock", name = "洛克", model = "chr_thief",
                lines = new[]
                {
                    new[]
                    {
                        "洛克|嘿，你的錢包掉了！……開玩笑的。",
                        "洛克|咦？那我自己的錢包放到哪裡去了？",
                    },
                    new[]
                    {
                        "洛克|聽說有人在收碎片，價錢高得嚇人。這種生意我可不碰。",
                        "洛克|會買那種東西的人不是想發財，是想要回什麼。",
                    },
                    new[]
                    {
                        "洛克|夜影是我以前的老大。……別那樣看我，我早就不幹了。",
                        "洛克|他說小時候，有個女孩給過他麵包。奇怪，我好像也吃過一塊。",
                    },
                    new[]
                    {
                        "洛克|諾克斯不是壞人。壞人不會把一張照片看到邊邊都磨破。",
                        "旅人|可是大家都因為他受苦。",
                        "洛克|所以才要有人去告訴他啊。",
                    },
                    new[]
                    {
                        "洛克|那個雷歐法師住進旅店了，每天幫人修屋頂。",
                        "洛克|他說修好一百個，才有臉去見你哥哥。現在修到第三個。",
                    },
                    new[]
                    {
                        "洛克|雷歐寄了一張畫回來，畫的是海。旁邊那個人的背影，看起來滿高興的。",
                        "洛克|他說屋頂還差九十一個，要我先幫忙修。……這算什麼朋友啊。",
                    },
                },
            },
        };

        /// <summary>模型對應的居民；沒有就是 null</summary>
        public static Person ByModel(string model) { foreach (var p in People) if (p.model == model) return p; return null; }
        public static Person ById(string id) { foreach (var p in People) if (p.id == id) return p; return null; }

        /// <summary>對話框的頭像；不是居民就是 null</summary>
        public static string FaceOf(string who) { foreach (var p in People) if (p.name == who) return p.model; return null; }

        // ───────────────────────── 店家走近時說的一句話 ─────────────────────────

        static readonly string[] Item = { "紅藥水一瓶……咦，多少錢來著？", "今天的帳都對了！好久沒這樣了。", "港口的貨船回來了，貨都齊了！", "以前有位客人，每次都多買一份給弟妹……", "路上小心，最新鮮的都留給你了。", "今天蘋果特價！因為昨晚星星很漂亮。" };
        static readonly string[] Weapon = { "這把劍是誰訂的？完全想不起來。", "想起來了！那把劍早就付過錢了。", "母后訂了一百多雙小鞋子，店快搬空了。", "石屋村訂了一批新盾牌，要趕工了。", "你哥哥的那把劍，也是在這裡買的。", "有小朋友來買木劍，說要學你走路。" };
        static readonly string[] Smith = { "打鐵三十年，今天居然忘了先生火。", "手比腦袋記得清楚，放心交給我。", "把星核碎屑拿來，我能打出更好的。", "狼王送了我一把毛，說很適合做護手。", "雪山很冷，鐵會變脆。武器要顧好。", "修好一把舊劍，上面刻著藍色的星星。" };
        static readonly string[] Guide = { "您的紀錄……有的，這裡都寫著。", "我把大家的名字，都多抄了一份。", "今天有三位客人，來領回忘記的東西。", "有人在這裡寄放了一封信，收件人是您。", "那封信上寫著：「等旅途走完再打開。」", "信送到了。我也終於鬆了一口氣。" };
        static readonly string[] Job = { "你想當什麼？……我自己又是當什麼的？", "想換條路走，隨時來找我。", "夜影來問過我，盜賊能不能改當好人。", "換了職業，走過的路也不會不見。", "不管是什麼職業，你都是你。", "走到最後的人，又想從頭開始了嗎？" };

        /// <summary>這位店家現在會說的話；不是店家就是 null</summary>
        public static string Shop(string npcId, int mood)
        {
            string[] a;
            switch (npcId)
            {
                case "item_merchant": a = Item; break;
                case "weapon_merchant": a = Weapon; break;
                case "smith": a = Smith; break;
                case "guide": a = Guide; break;
                case "job_master": a = Job; break;
                default: return null;
            }
            return a[Mathf.Clamp(mood, 0, a.Length - 1)];
        }
    }
}
