using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新故事每一張地圖的管理：時段、村民、走到路口換地圖、對話之後發生的事、開場（第 28 批）。
    /// </summary>
    public class StoryTown : MonoBehaviour
    {
        public static StoryTown Now { get; private set; }

        /// <summary>現在是一天的哪一段</summary>
        public static DayPart Part { get { float h = DayCycle.Hour; return h < 5f ? DayPart.Late : h < 16.5f ? DayPart.Day : h < 19.5f ? DayPart.Dusk : DayPart.Night; } }

        /// <summary>畫面全黑（夢、睡覺）：介面先不要畫</summary>
        public static bool Dark { get { return Now != null && Now.black > 0.02f && Now.hide; } }

        DayPart part;
        float black, fogSaid = -99f;
        bool hide, petals, leaving;

        public static void Create(Transform world)
        {
            var go = new GameObject("StoryTown");
            go.transform.SetParent(world, false);
            Now = go.AddComponent<StoryTown>();
            Now.part = Part;
            StoryShow.Enter();      // 演出（第 31 批）
            foreach (var f in StoryFolk.All)
            {
                if (f.map != MapRegistry.Current.id) continue;
                Rooms.Door near = null;      // 回家走到真正的門口（房子大小改了也對得上）
                foreach (var d in Rooms.Doors) if ((d.at - f.door).sqrMagnitude < 36f && (near == null || (d.at - f.door).sqrMagnitude < (near.at - f.door).sqrMagnitude)) near = d;
                if (near != null) f.door = near.at;
                Villager.Create(world, f, Now.part);
            }
            if (StoryFolk.Shepherd.map == MapRegistry.Current.id) Villager.Create(world, StoryFolk.Shepherd, Now.part);
        }

        void OnDestroy() { if (Now == this) Now = null; }

        void Start()
        {
            var p = PlayerController.Instance;
            if (!StoryMode.On || TitleScreen.Active || p == null) return;
            if (StoryMode.ArriveYaw >= 0f) { p.transform.rotation = Quaternion.Euler(0f, StoryMode.ArriveYaw, 0f); StoryMode.ArriveYaw = -1f; }
            StoryMode.Seen.Add(MapRegistry.Current.id);
            if (StageStory.Off) { if (StoryMode.Now == StoryMode.Step.Dream) StoryMode.Now = StoryMode.Step.Morning; return; }
            if (StoryMode.Now == StoryMode.Step.Dream) { black = 1f; hide = true; StartCoroutine(Dream()); }
            else StartCoroutine(Settle());
        }

        /// <summary>畫面亮了、人站定以後，才顯示地名、補等級（原本一進來就冒出升級的光柱，第 32 批）</summary>
        IEnumerator Settle()
        {
            bool walked = MapTravel.Leading;      // 走過來的：黑幕上已經寫過地名了
            while (MapTravel.Busy) yield return null;
            if (!walked) GameUI.Place(MapRegistry.Current.name);
            while (StoryShow.Busy || StageStory.Active) yield return null;
            StoryPace.Grow();
        }

        void Update()
        {
            var now = Part;
            if (now != part)
            {
                part = now;
                foreach (var v in Villager.All) v.Change(now);
                if (StoryMode.On && !TitleScreen.Active && StoryMode.Peaceful)
                    GameUI.Whisper(now == DayPart.Dusk ? "太陽下山了。廣場那邊傳來笑聲。" : now == DayPart.Night ? "燈籠一盞一盞亮起來了。" : now == DayPart.Late ? "大家都回家睡了。" : "天亮了。");
            }
            if (StoryMode.On && !TitleScreen.Active) { CheckEdges(); if (!hide && !leaving && !StoryShow.Busy) { if (!StoryShow.Fight) StorySkills.Tick(); StoryGuide.Tick(); } if (!hide && !leaving) StoryShow.Tick(); if (!StageManager.Frozen) Party.Tick(Time.deltaTime); }
        }

        // ───────────────────────── 走到路口換地圖 ─────────────────────────

        void CheckEdges()
        {
            var p = PlayerController.Instance;
            if (p == null || p.IsDead || leaving || MapTravel.Busy || StageStory.Active || StoryShow.Busy || Rooms.Busy) return;
            Vector3 q = p.transform.position;
            if (Rooms.Here(q)) return;
            foreach (var e in StoryScene.Edges)
            {
                if (e.map != MapRegistry.Current.id || Mathf.Abs(q.z - e.at.z) > 3.6f || Mathf.Abs(q.x - e.at.x) > 3.7f) continue;
                if (e.to == null)
                {
                    if (Time.unscaledTime - fogSaid > 6f) { fogSaid = Time.unscaledTime; GameUI.Whisper("霧太濃了，連自己的手都看不到。現在還不能過去。"); }
                    return;
                }
                if (StoryShow.HoldEdge()) return;      // 打鬥中（第 31 批）
                leaving = true;
                StoryMode.ArriveYaw = e.yaw;
                MapTravel.WalkTo(e.to, e.arrive, Quaternion.Euler(0f, e.yaw, 0f) * Vector3.forward);
                return;
            }
        }

        // ───────────────────────── 說話 ─────────────────────────

        public static void Say(string[] lines, System.Action after = null) { if (!StageStory.Active && GameUI.Instance != null) GameUI.Instance.StartCoroutine(Speak(lines, null, after)); }

        static IEnumerator Speak(string[] lines, Villager v, System.Action after)
        {
            if (v != null) { v.Talking = true; v.BubbleLeft = 0f; }
            yield return StageStory.Talk(lines);
            if (v != null) v.Talking = false;
            if (after != null) after();
        }

        /// <summary>跟村民說話（v = 外面走動的那個人；在店裡是 null）</summary>
        public static void TalkTo(StoryFolk f, Villager v)
        {
            if (StageStory.Active || GameUI.Instance == null) return;
            var part = Part;
            bool fresh = !StoryMode.Met.Contains(f.id);
            var say = new List<string>(f.Lines(part));
            bool counter = StoryShop.Sells(f.id);
            if (!fresh && counter)
            {
                if (say.Count > 1) { string one = say[Random.Range(0, say.Count)]; say.Clear(); say.Add(one); }      // 常常會來的地方：只說一句
                say.Add("選擇|" + (f.id == "ada" ? "睡一下" : "看看東西") + "|先這樣");
            }
            string hint = fresh ? null : StoryGuide.Rumor(f);                    // 再說一次話：提到現在該做的事（第 30 批）
            if (hint != null) say.Insert(counter ? say.Count - 1 : say.Count, hint);
            GameUI.Instance.StartCoroutine(Speak(say.ToArray(), v, () => After(f, fresh, counter)));
        }

        /// <summary>說完以後：記進日記、拿到東西、故事往前走、打開商店</summary>
        static void After(StoryFolk f, bool fresh, bool counter)
        {
            if (fresh) { StoryMode.Met.Add(f.id); StoryMode.Note(f.note); StoryPace.Meet(); }
            var p = Party.Hero;
            switch (f.id)
            {
                case "martha":
                    if (StoryMode.Now <= StoryMode.Step.Morning) StoryMode.Now = StoryMode.Errands == 7 ? StoryMode.Step.Return : StoryMode.Step.Errands;
                    else if (StoryMode.Now == StoryMode.Step.Return) { StoryMode.Now = StoryMode.Step.Evening; StoryMode.Note("大家記得的事都不一樣，可是每一件都很奇怪。只有婆婆說，她什麼都沒看到。"); }
                    break;
                case "bern": if (fresh && !StoryMode.Has(1)) { p.inventory.Add("al_sword_1", 1); p.Equip("al_sword_1"); StoryMode.Got(1, "釘子和旅人之劍"); } break;
                case "shira": if (fresh && !StoryMode.Has(2)) StoryMode.Got(2, "祭典的彩布"); break;
                case "amo": if (fresh && !StoryMode.Has(4)) StoryMode.Got(4, "燈籠紙"); break;
            }
            StoryPace.Grow();                                                   // 劇情往前走，等級也跟上（第 30 批）
            if (fresh || !counter || StageProgress.Choice != 1) return;
            if (f.id == "ada") Now.StartCoroutine(Now.Sleep()); else GameUI.OpenStoryShop(f);
        }

        // ───────────────────────── 休息、存檔 ─────────────────────────

        static void Heal() { Party.HealAll(); }      // 夥伴也一起（第 31 批）

        public static void Pray()
        {
            SaveSystem.Save(PlayerController.Instance);
            GameAudio.Sfx("levelup", 0.5f);
            GameUI.Whisper("小祠裡的燈輕輕晃了一下。（已存檔）");
        }

        public static void Rest()
        {
            Heal();
            SaveSystem.Save(PlayerController.Instance);
            var l = StorySkills.Due(LearnAt.Fire);                             // 營火旁邊想起來的招式（第 30 批）
            if (l != null) { GameUI.Instance.StartCoroutine(StorySkills.Remember(l)); return; }
            GameAudio.Sfx("levelup", 0.5f);
            GameUI.Whisper("火劈啪作響。身體暖起來了。（體力補滿、已存檔）");
        }

        IEnumerator Fade(float to, float sec) { while (black != to) { black = Mathf.MoveTowards(black, to, Time.unscaledDeltaTime / sec); yield return null; } }

        /// <summary>演出用的黑幕：0 = 看得到，1 = 全黑（第 31 批）</summary>
        public IEnumerator Curtain(float to, float sec) { yield return Fade(to, sec); }

        /// <summary>旅店：白天睡到傍晚，晚上睡到早上</summary>
        public IEnumerator Sleep()
        {
            if (hide) yield break;
            hide = true;
            yield return Fade(1f, 0.6f);
            bool nap = Part == DayPart.Day, stay = StoryMode.Now >= StoryMode.Step.Fallen && StoryMode.Now <= StoryMode.Step.Mark;      // 那一晚還沒過完（第 31 批）
            DayCycle.Hour = stay ? 20.5f : nap ? 17f : 7f;
            Heal();
            SaveSystem.Save(PlayerController.Instance);
            yield return new WaitForSecondsRealtime(0.7f);
            var l = StorySkills.Due(LearnAt.Sleep);                            // 夢裡想起來的招式（第 30 批）
            if (l != null) yield return StageStory.Talk(l.say);
            yield return Fade(0f, 0.8f);
            hide = false;
            if (l != null) { StorySkills.Learn(l); yield break; }
            GameUI.Whisper(stay ? "閉上眼睛就聽到那個聲音。……睡不著。（體力補滿、已存檔）" : nap ? "睡到傍晚了。外面有人在唱歌。（體力補滿、已存檔）" : "天亮了。床單有太陽的味道。（體力補滿、已存檔）");
        }

        // ───────────────────────── 開場 ─────────────────────────

        static readonly string[] DreamLines = { "？？？|……", "？？？|這一次……", "？？？|請不要再拯救我了。" };
        static readonly string[] WakeLines =
        {
            "艾倫|——！", "艾倫|……又是這個夢。", "旁白|窗外有人在敲釘子，有人在笑。今天是星辰祭。",
            "艾倫|對了，婆婆說今天要早點過去。", "艾倫|……到底是誰啊。用那麼難過的聲音說話。",
        };

        IEnumerator Dream()
        {
            var p = PlayerController.Instance;
            petals = true;
            Rooms.Door home = null;
            foreach (var d in Rooms.Doors) if (d.kind == "home") home = d;
            yield return null;
            if (home != null)
            {
                Rooms.Enter(home);
                while (Rooms.Busy) yield return null;
                p.transform.position = Rooms.Origin + RoomLook.Bedside;
                p.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (CameraController.Instance != null) CameraController.Instance.SnapToTarget();
            }
            while (MapTravel.Busy) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return StageStory.Talk(DreamLines);
            petals = false;
            yield return Fade(0f, 1.4f);
            hide = false;
            yield return StageStory.Talk(WakeLines);
            StoryMode.Now = StoryMode.Step.Morning;
            StoryMode.Note("又做了那個夢。白色的花瓣，還有一個很難過的聲音：「這一次，請不要再拯救我了。」");
            GameUI.Chapter("序章", "星星墜落的夜晚");
            SaveSystem.Save(p);
        }

        void OnGUI()
        {
            if (black <= 0f) return;
            GUI.depth = 20;      // 在對話下面、場景上面
            var old = GUI.color;
            GUI.color = new Color(0.02f, 0.02f, 0.05f, black);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (petals && Event.current.type == EventType.Repaint)      // 夢裡的白色花瓣，慢慢往下飄
            {
                float H = Screen.height, W = Screen.width, t = Time.unscaledTime;
                for (int i = 0; i < 26; i++)
                {
                    float sp = 0.035f + i % 5 * 0.011f, y = Mathf.Repeat(i * 0.377f + t * sp, 1.1f) - 0.05f, x = Mathf.Repeat(i * 0.618f + Mathf.Sin(t * 0.5f + i) * 0.03f + t * 0.008f, 1f), r = H * (0.006f + i % 4 * 0.003f);
                    GUI.color = new Color(1f, 0.97f, 0.98f, black * (0.25f + i % 3 * 0.18f));
                    var m = GUI.matrix;
                    GameUI.Spin(t * (25f + i * 3f) + i * 47f, new Vector2(x * W, y * H));
                    GUI.DrawTexture(new Rect(x * W - r * 1.7f, y * H - r * 0.8f, r * 3.4f, r * 1.6f), AmbientFx.SoftDot);
                    GUI.matrix = m;
                }
            }
            GUI.color = old;
        }
    }
}
