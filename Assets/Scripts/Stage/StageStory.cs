using System;
using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>主線劇情的一章：進關、魔王登場、打贏以後的對話。每一句寫成「名字|台詞」</summary>
    public class StoryChapter
    {
        public string title;
        public string[] open, boss, after;
        /// <summary>打贏以後找回的記憶：名字、內容（三句）、旅人看完想到的事</summary>
        public string memoryTitle, clue;
        public string[] memory;
        /// <summary>只有第 10 關：星核拼好以後的道別、回到城鎮的尾聲</summary>
        public string[] ending, epilogue;
    }

    /// <summary>
    /// 主線劇情：只在第一次打普通難度的主線時播放（看過就不再播，關卡地圖可以選重看）。
    /// 播放時玩家不能動；點畫面、空白鍵、F 看下一句，Esc 或「跳過」整段略過。
    /// </summary>
    public static class StageStory
    {
        public const int Open = 0, Boss = 1, After = 2, Ending = 3, Epilogue = 4;

        static readonly StoryChapter[] chapters =
        {
            new StoryChapter
            {
                title = "第一章・上　忘記名字的國王",
                open = new[]
                {
                    "旁白|那一夜，天上的星核碎了。碎片像流星一樣落下來。從第二天起，人們開始忘記事情。",
                    "旁白|先忘記鑰匙放在哪裡，再忘記一首歌的第二句。最後，忘記一個人。",
                    "旅人|我問遍了整座鎮。每個人都笑著說：「你家只有你一個孩子啊。」",
                    "旅人|可是我記得。我記得哥哥的藍圍巾，記得他把水晶塞進我手裡的時候，手在發抖。",
                    "旅人|……水晶指著這條路。這裡，也有人忘記了什麼。",
                },
                boss = new[]
                {
                    "旅人|他抱著的那塊碎片，在發抖。",
                    "噗嚕王|你後面……躲著誰？為什麼我一看到牠，眼睛就會流水？",
                    "布丁|……",
                    "噗嚕王|不要。不要還給我！那個很痛！！",
                },
                after = new[]
                {
                    "旁白|碎片從皇冠上掉下來，在草地上亮著。裡面有水聲，還有一個很小的聲音：「沒關係，我會浮起來。」",
                    "旅人|這不是它搶走的。是你交給它的，對不對？",
                    "噗嚕王|我只有兩隻手……應該夠的。應該要夠的啊。",
                    "噗嚕王|旅人。那裡面有很重要的東西。也有我這輩子最痛的東西。……你說，我該拿回來嗎？",
                    "選擇|把那一夜還給他|讓那一夜睡著",
                    "A>旅人|那裡面有一個人。他一直在等你叫他的名字。",
                    "A>旁白|碎片化成光，回到國王身上。他哭了很久很久，像一場下不完的雨。",
                    "A>噗嚕王|布丁。……布丁！你浮起來了！你真的浮起來了！",
                    "A>布丁|嗯。走了三十天。腳好痠。",
                    "A>噗嚕王|我會一直記得那天晚上。每天都會痛。……沒關係。痛的地方，剛好是你在的地方。",
                    "B>旅人|你救了一個孩子。這樣就夠了。那天晚上，我替你記著。",
                    "B>旁白|碎片安靜了下來。國王皺著的眉頭，一點一點鬆開了。",
                    "B>噗嚕王|……奇怪，好輕。咦，小不點，你是誰？怎麼在哭？",
                    "B>布丁|我叫布丁。我是……剛搬來的。",
                    "B>噗嚕王|布丁！好名字。從今天起你就是我的朋友了。我會把你的名字，刻在燈下面。",
                    "B>旁白|布丁笑得很用力。這是牠第二次，當國王的第一個朋友。",
                    "旅人|……噗嚕王。你見過一個圍藍圍巾的人嗎？",
                    "噗嚕王|啊！有。星星掉下來的前一天，他給了我一封信。他說，會有人沿著這條路找來。",
                    "旅人|前一天？……他早就知道星星會掉下來？",
                    "旁白|信只剩下一半。「如果有一天，有人沿著這條路找來，請替我告訴那個人——」後面被撕掉了。",
                    "旅人|是哥哥的字。另一半呢？",
                    "噗嚕王|被一個穿黑斗篷的人撕走了，往東邊蠻牙的草原去了。我本來要追的。",
                    "噗嚕王|可是那個人，一邊撕，一邊在哭。",
                    "A>布丁|哥哥，我想跟旅人去。他也在找哥哥。",
                    "A>噗嚕王|……去吧。這次，換我等你。",
                    "B>布丁|旅人，我可以跟你走嗎？國王已經不缺什麼了。……可是你缺。",
                },
                memoryTitle = "金紙皇冠",
                memory = new[]
                {
                    "剛出生的小噗嚕總是被笑：「這麼小，怎麼當國王？」",
                    "一個圍著藍圍巾的旅人蹲下來，把用金紙和樹莓做的皇冠，放在牠頭上。",
                    "「國王不用很大。只要記得每一個朋友的名字就好。」",
                },
                clue = "藍圍巾……他蹲下來，跟一隻最小的噗嚕說話。這就是我記得的那個哥哥。",
            },
            new StoryChapter
            {
                title = "第一章・下　停不下來的野豬王",
                open = new[]
                {
                    "旅人|地上都是被撞斷的樹。蠻牙就在這附近。",
                    "旅人|噗嚕王說牠本來很溫和。牠一定也忘了什麼重要的事。",
                    "P>布丁|牠一直跑，是不是因為停下來就會想起來？",
                },
                boss = new[]
                {
                    "蠻牙|我要去……哪裡？停不……下來！快躲開！！",
                    "旅人|牠看不清楚前面……那些大石頭也許有用。",
                },
                after = new[]
                {
                    "蠻牙|呼……終於停下來了。多謝你，小個子。",
                    "蠻牙|我一直跑，是因為忘了自己要回哪裡去。",
                    "旅人|碎片掉下來以後，還有別人來過嗎？",
                    "蠻牙|有個披黑斗篷的人來找過碎片，往森林去了。你要小心，母后在那裡養孩子。",
                },
                memoryTitle = "回家的路",
                memory = new[]
                {
                    "暴風雨的晚上，一隻迷路的小野豬在草原上哭。",
                    "圍藍圍巾的旅人提著燈走在前面，把路上的石頭一顆一顆搬開。",
                    "「往前跑就對了，家就在前面。跑錯了也沒關係，我會去找你。」",
                },
                clue = "……他也對我說過一樣的話。",
            },
            new StoryChapter
            {
                title = "第二章・上　森林裡的母親",
                open = new[]
                {
                    "旅人|樹屋村的門都關著。有個孩子站在路邊，問我知不知道他媽媽是誰。",
                    "旅人|他媽媽就在旁邊，也想不起來他是誰……不能再拖了。",
                    "A>布丁|叫他大聲一點喊名字。有用的。我試過。",
                    "B>布丁|……沒關係的。站在旁邊，也算在一起。",
                },
                boss = new[]
                {
                    "巨蟲母后|不准……靠近……我的孩子！！孩子……我有幾個孩子？",
                    "旅人|我不會傷害你們的。先讓你清醒過來！",
                },
                after = new[]
                {
                    "巨蟲母后|一、二、三……都在。孩子們，都還在。",
                    "旅人|牠們一直在等你想起來。",
                    "巨蟲母后|黑斗篷的人說，碎片能讓離開的人回來。他把另一塊交給了港口的盜賊。",
                    "旅人|讓離開的人……回來？",
                },
                memoryTitle = "數孩子的歌",
                memory = new[]
                {
                    "每天晚上，母后都會唱歌，把孩子一隻一隻數過一遍。",
                    "有一年冬天特別冷，最小的那隻沒有醒來。",
                    "圍藍圍巾的旅人陪牠坐到天亮。「牠還在你的歌裡。只要你還會唱，牠就沒有不見。」",
                },
                clue = "只要還記得，就沒有不見……",
            },
            new StoryChapter
            {
                title = "第二章・下　沒有影子的盜賊",
                open = new[]
                {
                    "旅人|燈塔亮著，港口卻一個人也沒有。",
                    "盜賊的聲音|外地人，碎片是我們老大的。回去吧！",
                    "P>布丁|這裡的人都沒有影子。……不對，是影子比人還多。",
                },
                boss = new[]
                {
                    "夜影|你就是那個到處收碎片的旅人？",
                    "夜影|我有好多個影子，哪一個才是真的我？……連我自己都快分不出來了。",
                },
                after = new[]
                {
                    "夜影|哈……我認輸。碎片拿去吧，再留著它，我連自己長什麼樣子都要忘了。",
                    "旅人|是誰叫你收集碎片的？",
                    "夜影|一個叫諾克斯的人。他有張舊照片，每天都要看好幾次，怕自己忘記。",
                    "夜影|他帶著一塊碎片上山了。狼群也是從那天開始發狂的。",
                },
                memoryTitle = "偷來的麵包",
                memory = new[]
                {
                    "港口的孤兒偷了一塊麵包，被抓住的時候，有人替他付了錢。",
                    "那個人圍著藍圍巾，身邊跟著一個愛笑的女孩。「我哥哥說，肚子餓的人不算小偷。」",
                    "女孩把剩下的麵包全給了他。那是他這輩子第一次說「謝謝」。",
                },
                clue = "和哥哥走在一起的，不只一個人。那個愛笑的女孩是誰？",
            },
            new StoryChapter
            {
                title = "第三章・上　銀色的狼王",
                open = new[]
                {
                    "旅人|諾克斯……他也在害怕忘記某個人嗎？",
                    "P>布丁|他就是一邊撕信、一邊哭的那個人嗎？",
                    "旁白|遠處傳來狼嚎。石屋村的燈一盞一盞熄滅。",
                },
                boss = new[]
                {
                    "銀牙|嗷嗚嗚嗚嗚——！！",
                    "旅人|好快！等牠喘氣的時候再出手。",
                },
                after = new[]
                {
                    "銀牙|旅人，你的劍裡沒有恨意。你和那個人不一樣。",
                    "旅人|你見過諾克斯？",
                    "銀牙|他站在懸崖邊看著照片，哭了很久。照片裡有四個人，其中一個圍著藍色的圍巾。",
                    "旅人|……！",
                    "銀牙|他把下一塊碎片埋在森林深處。從那天起，那裡的夜晚再也沒有天亮。",
                },
                memoryTitle = "懸崖上的約定",
                memory = new[]
                {
                    "年輕的狼王守著這座山，不讓任何人通過。",
                    "四個旅人不怕牠，在懸崖邊升起營火，還分了一半的肉給牠。",
                    "「等我們老了，再一起回來這裡看星星。」四個人把手疊在了一起。",
                },
                clue = "哥哥、愛笑的女孩、諾克斯……第四個人是誰？",
            },
            new StoryChapter
            {
                title = "第三章・下　不會天亮的森林",
                open = new[]
                {
                    "旅人|現在明明是中午，森林裡卻是深夜。",
                    "旅人|這片霧有毒，吸久了連自己為什麼來都會忘記。要快點找到碎片。",
                    "P>布丁|我不怕黑。……好啦，有一點點。你的衣角借我抓著。",
                },
                boss = new[]
                {
                    "蝕翼|嘶嘶嘶——！！",
                    "旅人|毒霧是從牠的翅膀來的！發綠光的地方應該是安全的。",
                },
                after = new[]
                {
                    "蝕翼|嘶……？（牠輕輕拍了拍翅膀，霧散開了）",
                    "旅人|霧散了，天快亮了……咦，樹下有一封信。",
                    "旁白|「雷歐：照計畫在港口會合。集滿十塊，星核就會復原，莉娜就能回來。——諾克斯」",
                    "旅人|莉娜……是那個愛笑的女孩嗎？",
                },
                memoryTitle = "提燈的女孩",
                memory = new[]
                {
                    "森林裡最膽小的那隻蟲怕黑，怕得不敢飛。",
                    "愛笑的女孩發著燒，還是把自己的提燈掛上樹枝。「這樣你就不怕了吧？」",
                    "隔天早上，提燈還亮著。圍藍圍巾的旅人背著她下山，她再也沒有醒來。",
                },
                clue = "……原來是這樣。諾克斯想帶回來的，是她。",
            },
            new StoryChapter
            {
                title = "第四章・上　暴風雨中的約定",
                open = new[]
                {
                    "旅人|這場暴風雨是魔法造成的。",
                    "見習法師的聲音|雷歐老師說，誰都不能過去！",
                    "旅人|雷歐……照片裡的第四個人。",
                    "P>布丁|他們想把一個人帶回來，結果弄丟了好多人。……一定是很想很想她吧。",
                },
                boss = new[]
                {
                    "雷歐|那顆水晶……難怪。你是他的家人。",
                    "旅人|你認識我哥哥！他在哪裡？",
                    "雷歐|……回去吧。我答應過諾克斯，要幫他把莉娜帶回來。對不起了。",
                },
                after = new[]
                {
                    "雷歐|我輸了……也好，我早就該攔住他。",
                    "雷歐|莉娜走了以後，諾克斯想從星核裡把她帶回來。星核承受不住，碎了。",
                    "雷歐|那一晚，你哥哥衝進光裡，替你們的城鎮擋住了落下來的星星。",
                    "旅人|……他還活著嗎？",
                    "雷歐|我不知道。但是碎片裡一直有他，對吧？往北走，去雪山。",
                },
                memoryTitle = "四個人的營火",
                memory = new[]
                {
                    "四個人圍著營火，輪流說自己最想去的地方。",
                    "諾克斯說海邊，莉娜說天上，雷歐說去哪裡都好。",
                    "圍藍圍巾的旅人想了很久。「我想回家。家裡還有人在等我。」",
                },
                clue = "……哥哥。",
            },
            new StoryChapter
            {
                title = "第四章・下　雪山上的守望者",
                open = new[]
                {
                    "旁白|雪山山頂的雪下了整整一年，蓋住了所有的東西。",
                    "旅人|奇怪……這裡有一排腳印，雪怎麼下都蓋不住。",
                    "旅人|小小的步子，走幾步就停一下。哥哥怕冷，他走路就是這樣。",
                    "旁白|腳印一直往山頂去。盡頭站著一個比房子還高的影子。",
                },
                boss = new[]
                {
                    "霜牙巨人|站住。不准踩。這些腳印……誰都不准踩。",
                    "旅人|你在守著它們？是誰留下的？",
                    "霜牙巨人|不記得。名字，臉，都不記得。只記得我答應過，要守著。",
                    "旅人|那我們是一樣的。我來把你忘記的還給你！",
                },
                after = new[]
                {
                    "霜牙巨人|……手套。對了，他給過我一隻手套。太小了，我只戴得進一根手指。",
                    "旅人|藍色的，上面縫了一顆歪掉的星星。那是我縫的。",
                    "霜牙巨人|那麼，你就是「家裡的那個人」。他說，總有一天你會走到這裡。",
                    "P>霜牙巨人|還有這個。穿黑斗篷的人塞給我的。他說，他丟不掉。",
                    "P>旁白|是那封信的另一半。「——請替我告訴那個人，不用一直往前找我。抬起頭，就看得到了。」",
                    "P>旅人|抬起頭……？",
                    "P>布丁|旅人。有一顆星星，從風車村就一直跟著我們耶。",
                    "霜牙巨人|祭壇在雲的上面。踩著他的腳印走吧，孩子。我不攔你了。",
                },
                memoryTitle = "不會消失的腳印",
                memory = new[]
                {
                    "那一晚，圍藍圍巾的人獨自爬上雪山。巨人問他：「上面只有快要碎掉的星星，你去做什麼？」",
                    "他把一隻手套套在巨人凍僵的手指上。「可是山下有我的家。有人得把那些星星接住。」",
                    "「幫我守著這排腳印，好嗎？這樣有人來找我的時候，就不會迷路。」",
                },
                clue = "他早就知道……自己回不來。",
            },
            new StoryChapter
            {
                title = "第五章・上　折斷翅膀的天使",
                open = new[]
                {
                    "旅人|雲的上面，真的有一座祭壇。星核以前就掛在這裡吧。",
                    "旁白|石環中間空空的。地上有兩個人的腳印，一個往前，一個往後退。",
                    "旅人|往前的那個，走幾步就停一下。……哥哥，你就是走到這裡。",
                    "A>布丁|如果可以許願，哥哥會希望那天晚上沒有發生嗎？……可是那樣，小麥就不在了。",
                    "B>布丁|哥哥把那天晚上忘了，我沒有。兩個人裡面有一個記得，就不會不見，對吧？",
                },
                boss = new[]
                {
                    "墮天使噗嚕|許願的人，請說出你的願望。……願望？我聽過太多願望，翅膀都折斷了。",
                    "旅人|牠的光環破了。掉在地上發光的，是牠自己的羽毛。",
                    "旅人|把羽毛撿回來，就能打破那層黑色的殼！",
                },
                after = new[]
                {
                    "墮天使噗嚕|噗啾……謝謝你，光又回來了。我是這座祭壇的守門人。",
                    "旅人|星核真的能讓離開的人回來嗎？",
                    "墮天使噗嚕|不能。星核不讓人復活。它只是替我們記得。",
                    "墮天使噗嚕|那天晚上有兩個人許了願。兩個願望撞在一起，星核就碎了。你看吧，這是我最後的記憶。",
                },
                memoryTitle = "兩個願望",
                memory = new[]
                {
                    "黑斗篷的人跪在星核前面：「把莉娜還給我。要我拿什麼換都可以。」星核裂開，星星一顆一顆往下掉。",
                    "圍藍圍巾的人跑進光裡，張開雙手：「不要帶走我家人的記憶。要的話，拿我的去。」",
                    "星核收下了他的願望。於是全世界都忘了他，只有家裡的那個人，什麼都沒有忘。",
                },
                clue = "哥哥……你把我的記憶留了下來，卻把自己弄丟了。",
            },
            new StoryChapter
            {
                title = "第五章・下　星之彼岸",
                open = new[]
                {
                    "旁白|星核掉下來的地方，長出了一座沒有白天的城。",
                    "旅人|諾克斯把自己關在這裡，守著碎掉的星核，等最後一塊碎片。",
                    "旅人|水晶好燙。……哥哥，你也在這裡，對不對？",
                    "P>布丁|旅人。等一下如果想哭，可以靠著我。我很軟。",
                },
                boss = new[]
                {
                    "諾克斯|你來了。把你身上的碎片給我。只差這些，她就能回來。",
                    "旅人|星核沒辦法讓人復活。你早就知道了吧。",
                    "諾克斯|……我已經快想不起她的聲音了。你懂嗎？連她的聲音，我都快留不住了！",
                    "旅人|我懂。所以我才不能讓你一個人留在這裡。",
                },
                after = new[]
                {
                    "諾克斯|……夠了。我輸了。不是輸給你，是輸給時間。",
                    "旅人|你沒有忘記她。最後一塊碎片一直在你身上，對不對？",
                    "諾克斯|……我不敢看。看了，就得承認她已經不在了。",
                    "旅人|我陪你一起看。",
                },
                memoryTitle = "最後一塊碎片",
                memory = new[]
                {
                    "發著燒的女孩靠在哥哥肩上，指著天空。「哥，等我變成星星，你就抬頭看。」",
                    "「看得到我，就不准難過太久。看不到，就是雲太厚，等一下再看。」",
                    "「還有，要去看海喔。你最想去的，不是海邊嗎？答應我。」",
                },
                clue = "他不是忘了她。他只是不敢記得。",
                ending = new[]
                {
                    "旁白|十塊碎片飛上天空，一塊一塊，拼回原來的樣子。整座城第一次亮了起來。",
                    "旅人|水晶在發光。……裡面有人在說話。",
                    "諾克斯|這個腳步聲……不可能。",
                    "莉娜|哥！你又沒有好好吃飯，對不對？",
                    "諾克斯|莉娜……對不起。我把大家的記憶都弄丟了，只是想再聽一次你的聲音。",
                    "莉娜|那你現在聽到了。笨蛋，我一直都在上面看著，是你都不抬頭。",
                    "莉娜|不用帶我回去。帶著我去看海就好。",
                    "諾克斯|……好。我們去看海。",
                    "旁白|光裡走出另一個人。藍色的圍巾，有一點傻的笑容。",
                    "哥哥|嗨。你長高了。",
                    "旅人|哥哥……！！",
                    "哥哥|對不起，讓你找了這麼久。這一路，很累吧？",
                    "旅人|不累。……騙你的，累死了。跟我回家吧，家裡的燈我每天都留著。",
                    "哥哥|我知道，我都看到了。可是那天晚上，我把自己許給了星核。它好了，我就是它的一部分了。",
                    "旅人|那我也留下來。",
                    "哥哥|不行。往前跑就對了，家就在前面。以前都是我跑在前面，這次換你了。",
                    "旅人|……我會記得你。每一天都記得。",
                    "哥哥|偶爾忘記也沒關係。忘記的時候，就抬頭看一下。我幫你記著。",
                    "旅人|……再見，哥哥。謝謝你，記得我。",
                    "哥哥|再見。回家的路上，小心一點。",
                    "旁白|兩道光慢慢升起，回到了天上。這一次，旅人沒有伸手去追。",
                },
                epilogue = new[]
                {
                    "旁白|那天早上，所有的人都在同一個時間醒來。",
                    "旁白|有人想起了回家的路，有人想起一首歌。全鎮的人，都想起了一個圍藍圍巾的人。",
                    "雷歐|屋頂我會修完的。不過在那之前，我得先陪這傢伙去一趟海邊。",
                    "諾克斯|她說要我帶她去看。……這個給你。我已經不用每天看，也不會忘記了。",
                    "旁白|是那張舊照片。邊邊都磨破了，四個人都笑得很開心。",
                    "星語嚮導|不好意思，打擾了。有一封寄放很久的信。寄件人說，等您走完這段路再交給您。",
                    "信|「如果你正在讀這封信，代表你走得比我還遠。」",
                    "信|「不用急著不難過。難過，是因為我們真的一起走過。」",
                    "信|「晚上記得關窗。還有，替我把圍巾洗一洗，我放在你床底下。」",
                    "旅人|……笨蛋哥哥。",
                    "A>旁白|風車村寄來一個箱子。裡面是一大一小兩個木碗，兩個碗底下，都刻著名字。",
                    "B>旁白|風車村寄來一盞小燈。燈座上刻著一個新朋友的名字：布丁。",
                    "旁白|旅人把水晶放上記憶之碑。十顆星一起亮了起來。",
                    "旁白|那天晚上，鎮上的人都走出來看星星。最亮的那一顆一閃一閃的，看起來有一點傻。",
                    "旅人|晚安，哥哥。明天，我也會往前跑的。",
                },
            },
        };

        public static StoryChapter Get(int no) { return no >= 1 && no <= chapters.Length ? chapters[no - 1] : null; }

        /// <summary>劇情改版的編號：存檔裡的比較舊，就當作還沒看過，再打主線會播新劇情</summary>
        public const int Version = 3;   // 第 24 批：第 1 章重寫、布丁同行

        /// <summary>這一關的記憶找回來了沒有：打贏過就有（以前的存檔也算）</summary>
        public static bool HasMemory(int no) { return Get(no) != null && StageProgress.Top[no - 1] > 0; }
        public static int MemoryCount { get { int n = 0; for (int i = 1; i <= StageDatabase.Count; i++) if (HasMemory(i)) n++; return n; } }

        /// <summary>
        /// 這一句要不要播（第 24 批）：「A>」「B>」開頭的只有選了那一邊才播，「P>」開頭的是布丁同行以後才有。
        /// </summary>
        static bool Hear(string s)
        {
            int c = StageProgress.Choice;
            return s.Length < 2 || s[1] != '>' || (s[0] == 'P' ? c > 0 : s[0] == 'A' ? c == 1 : s[0] == 'B' ? c == 2 : c == 3);
        }

        /// <summary>這一段要播的所有句子；打贏以後的對話後面接著播記憶</summary>
        public static string[] Lines(int no, int part)
        {
            var c = Get(no);
            if (part != After) return part == Open ? c.open : part == Boss ? c.boss : part == Ending ? c.ending : c.epilogue;
            var all = new System.Collections.Generic.List<string>(c.after);
            all.Add("旁白|碎片亮了起來。一段不屬於旅人的記憶，輕輕流了進來——");
            foreach (var m in c.memory) all.Add("記憶|" + m);
            all.Add("旅人|" + c.clue);
            all.Add("旁白|找回了記憶〈" + c.memoryTitle + "〉。回到城鎮，可以在「記憶之碑」再看一次。");
            return all.ToArray();
        }

        /// <summary>現在播的是哪一關（0 = 城鎮居民的對話）</summary>
        public static int Playing { get; private set; }

        /// <summary>測試時設成 true：不播劇情</summary>
        public static bool Off;

        /// <summary>這一段要不要播：普通難度的主線、還沒看過</summary>
        public static bool Wants(int no, int part)
        {
            return !Off && !StageManager.Hunt && StageManager.Diff == 0 && Get(no) != null && Lines(no, part) != null && (StageProgress.Seen[no - 1] & (1 << part)) == 0;
        }

        // ───────────────────────── 播放 ─────────────────────────

        static string[] lines;
        static int index;
        static float shown;

        public static bool Active { get { return lines != null; } }
        public static string Speaker { get; private set; }
        static string full = "";
        /// <summary>目前顯示到第幾個字（字一個一個出現）</summary>
        public static string Text { get { return full.Substring(0, Mathf.Clamp(Mathf.FloorToInt(shown), 0, full.Length)); } }
        public static int Shown { get { return Mathf.Clamp(Mathf.FloorToInt(shown), 0, full.Length); } }
        /// <summary>這一句完整的台詞（說話的動作用，第 19 批）</summary>
        public static string Full { get { return full; } }
        public static bool LineDone { get { return shown >= full.Length; } }
        public static int Index { get { return index; } }

        public static IEnumerator Play(int no, int part)
        {
            Playing = no;
            yield return Run(Lines(no, part));
            StageProgress.Seen[no - 1] |= 1 << part;
        }

        /// <summary>城鎮居民的對話：不記錄看過沒有，每次都可以聽</summary>
        public static IEnumerator Talk(string[] say)
        {
            Playing = 0;
            yield return Run(say);
        }

        static IEnumerator Run(string[] say)
        {
            lines = say;
            if (Array.IndexOf(Array.ConvertAll(say, q => q.StartsWith("選擇|")), true) >= 0) StageProgress.Choice = 0;   // 要重新選
            SetLine(0);
            yield return null;                       // 這一幀的點擊不算
            while (lines != null)
            {
                shown += Time.unscaledDeltaTime * 32f;
                if (Options != null) { if (GameInput.KeyDown(GKey.N1)) Pick(1); else if (GameInput.KeyDown(GKey.N2)) Pick(2); else if (Options.Length > 2 && GameInput.KeyDown(GKey.N3)) Pick(3); }   // 選擇：一定要選
                else if (GameInput.KeyDown(GKey.Escape)) Skip();
                else if (GameInput.LeftDown || GameInput.KeyDown(GKey.Space) || GameInput.KeyDown(GKey.F)) Next();
                yield return null;
            }
        }

        static void SetLine(int i)
        {
            while (i < lines.Length && !Hear(lines[i])) i++;
            if (i >= lines.Length) { lines = null; return; }
            index = i;
            string s = lines[i].Length > 1 && lines[i][1] == '>' ? lines[i].Substring(2) : lines[i];
            int k = s.IndexOf('|');
            Speaker = s.Substring(0, k);
            full = s.Substring(k + 1);
            shown = 0f;
            Options = Speaker == "選擇" ? full.Split('|') : null;
            if (Options != null) { full = ""; GameAudio.Sfx("ready", 0.6f); }
            if (Speaker == "記憶" && (i == 0 || !lines[i - 1].StartsWith("記憶|"))) GameAudio.Sfx("levelup", 0.7f);
        }

        /// <summary>字還沒出完就先全部顯示；出完了就換下一句</summary>
        public static void Next()
        {
            if (lines == null || Options != null) return;
            if (!LineDone) shown = full.Length;
            else if (index + 1 < lines.Length) SetLine(index + 1);
            else lines = null;
        }

        /// <summary>現在要選的兩個答案；null = 不是在選</summary>
        public static string[] Options { get; private set; }

        /// <summary>選第 n 個（1、2），記在存檔裡，後面的台詞會跟著不一樣</summary>
        public static void Pick(int n)
        {
            if (lines == null || Options == null) return;
            StageProgress.Choice = n;
            Options = null;
            GameAudio.Sfx("click");
            SetLine(index + 1);
        }

        /// <summary>跳過：後面還有選擇的話，跳到選擇那裡停下來</summary>
        public static void Skip()
        {
            if (lines == null || Options != null) return;
            for (int i = index + 1; i < lines.Length; i++) if (lines[i].StartsWith("選擇|")) { SetLine(i); return; }
            lines = null;
        }

        /// <summary>離開關卡：直接結束</summary>
        public static void Stop() { lines = null; Options = null; }
    }
}
