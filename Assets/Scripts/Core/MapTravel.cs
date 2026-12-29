using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralJourney
{
    /// <summary>
    /// 換地圖：畫面變暗 → 記下角色資料 → 重新載入場景、蓋出新地圖 → 畫面變亮。
    /// 整個世界都是程式產生的，重新載入場景可以確保上一張地圖的怪物、掉落物、碰撞資料全部清掉。
    /// 這個物件跨場景保留（DontDestroyOnLoad），負責畫黑幕。
    /// </summary>
    public class MapTravel : MonoBehaviour
    {
        const float FadeTime = 0.35f, OutTime = 0.55f, InTime = 1.1f, CardTime = 0.3f;
        const float Walk = 5.5f, Slow = 0.66f;      // 新地圖裡從多遠的地方走進來、走多慢

        Vector3 way;        // 走出去的方向（零 = 不是用走的）
        float card, settle; // 黑幕上的地名；新地圖蓋好以後等畫面穩定
        int frames;
        string place;

        /// <summary>正在走出、走進地圖：主角自己走，先不聽按鍵（第 32 批）</summary>
        public static bool Leading { get { return Busy && instance.way != Vector3.zero; } }

        /// <summary>
        /// 走到路的盡頭，到下一張地圖（第 32 批）：主角繼續往外走、畫面慢慢暗下來 → 黑幕上浮出地名 → 
        /// 新地圖亮起來的時候主角正從路口走進來，鏡頭從遠一點的地方靠過來。
        /// </summary>
        public static void WalkTo(string mapId, Vector3 pos, Vector3 dir)
        {
            Begin(mapId, pos, null);
            if (!Busy) return;
            instance.way = dir.normalized; instance.place = MapRegistry.Get(mapId).name;
            var p = PlayerController.Instance;
            p.MoveTo(p.transform.position + instance.way * 6f);
        }

        /// <summary>換地圖途中帶過去的角色資料（GameManager 讀完會清掉）</summary>
        public static SaveData Pending;

        /// <summary>正在換地圖（變暗、載入、變亮途中）</summary>
        public static bool Busy { get { return instance != null && instance.phase != 0; } }

        /// <summary>這一次換地圖不要存檔（回標題：先存好才換背景的地圖）</summary>
        public static bool KeepSave;

        /// <summary>這一次是讀檔（標題的「繼續」、系統選單的「讀檔」），不是走到別張地圖</summary>
        public static bool Loaded;

        static MapTravel instance;
        int phase;          // 0 沒事、1 變暗中、2 載入中、3 變亮中
        float alpha;
        SaveData carry;     // 讀檔時直接帶這份資料；null = 帶目前的角色
        string toMap;
        Vector3 toPos;

        /// <summary>走進傳送點：到 mapId 地圖第 portal 個傳送點旁邊</summary>
        public static void Go(string mapId, int portal)
        {
            var m = MapRegistry.Get(mapId);
            if (m == null || portal < 0 || portal >= m.portals.Length) return;
            Begin(mapId, MapRegistry.ArrivalPos(m, portal), null);
        }

        /// <summary>到 mapId 地圖的指定位置（例如復活回城鎮）</summary>
        public static void Go(string mapId, Vector3 pos)
        {
            Begin(mapId, pos, null);
        }

        /// <summary>讀取存檔：同一張地圖直接套用，不同地圖就先換過去</summary>
        public static void LoadSave(SaveData d)
        {
            var p = PlayerController.Instance;
            if (d == null || p == null) return;
            string id = MapRegistry.Normalize(d.map);
            if (MapRegistry.Current != null && MapRegistry.Current.id == id)
            {
                Party.Hero.ApplySave(d);   // 存檔的主角永遠是艾倫（第 31 批）
                StoryGuide.ShowRecap();
                GameManager.Log("已讀取存檔。", new Color(0.6f, 1f, 0.6f));
            }
            else Begin(id, new Vector3(d.px, 0f, d.pz), d);
        }

        /// <summary>從標題畫面開始：用這份資料重新蓋世界（同一張地圖也重蓋）</summary>
        public static void Restart(SaveData d)
        {
            if (d != null) Begin(MapRegistry.Normalize(d.map), new Vector3(d.px, 0f, d.pz), d);
        }

        static void Begin(string mapId, Vector3 pos, SaveData data)
        {
            if (Busy || PlayerController.Instance == null || MapRegistry.Get(mapId) == null) return;
            if (instance == null)
            {
                var go = new GameObject("[MapTravel]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<MapTravel>();
            }
            instance.toMap = mapId;
            instance.toPos = pos;
            instance.carry = data;
            instance.phase = 1; instance.way = Vector3.zero; instance.place = null; instance.card = 0f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), step = dt / FadeTime;      // 剛載入完的那一格很長，不能一下子就亮起來
            if (phase == 1)
            {
                if (alpha >= 1f && (place == null || card >= 1f)) { Load(); return; }      // 全黑、地名都畫出來以後才開始載入
                if (alpha >= 1f) card = Mathf.MoveTowards(card, 1f, dt / CardTime);
                alpha = Mathf.MoveTowards(alpha, 1f, way != Vector3.zero ? dt / OutTime : step);
            }
            else if (phase == 3)
            {
                card = Mathf.MoveTowards(card, 0f, dt / 0.6f);
                alpha = Mathf.MoveTowards(alpha, 0f, dt / InTime);
                settle += dt; var p = PlayerController.Instance;
                if (alpha > 0f || (way != Vector3.zero && p != null && p.Walking && settle < 3f)) return;      // 走到了才把操作交還給玩家
                if (way != Vector3.zero && p != null) p.Pace(1f);
                phase = 0;
            }
            else if (phase == 4)        // 新地圖剛蓋好：等東西都站到位置、鏡頭對準了才亮
            {
                settle += dt; frames++;
                var p = PlayerController.Instance;
                if (frames < 4 || settle < 0.15f || p == null) return;
                if (way != Vector3.zero) { p.transform.rotation = Quaternion.LookRotation(way); Party.Gather(); p.Pace(Slow); p.MoveTo(toPos); }
                if (CameraController.Instance != null) CameraController.Instance.Arrive();
                phase = 3; settle = 0f;
            }
        }

        void Load()
        {
            var p = PlayerController.Instance;
            if (p == null) { phase = 3; return; }
            Loaded = carry != null;
            var data = carry ?? SaveSystem.Capture(p);
            carry = null;
            bool arena = toMap == MatchManager.ArenaId || MapRegistry.Get(toMap).stage > 0;   // 競技場、關卡都不記進存檔
            if (arena) SaveSystem.Write(data);   // 進競技場：存檔記的是進場前的地方
            data.map = toMap;
            Vector3 from = toPos - way * Walk;
            data.px = from.x;
            data.pz = from.z;
            Pending = data;
            if (!arena && !KeepSave) SaveSystem.Write(data);   // 換地圖時順便存檔（測試模式不會寫）
            KeepSave = false;
            phase = 2;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>新地圖蓋好了（GameManager 呼叫）：畫面開始變亮</summary>
        public static void Arrived()
        {
            if (instance != null && instance.phase == 2) { instance.phase = 4; instance.settle = 0f; instance.frames = 0; }
        }

        void OnGUI()
        {
            if (alpha <= 0f) return;
            GUI.depth = -1000;   // 蓋在所有介面上面
            var old = GUI.color;
            GUI.color = new Color(0.02f, 0.025f, 0.06f, Mathf.SmoothStep(0f, 1f, alpha));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
            if (place != null && card > 0f && GameUI.Instance != null) GameUI.Instance.DrawTravel(place, Mathf.Min(card, alpha));
        }
    }

    public partial class GameUI
    {
        /// <summary>換地圖的黑幕上：地名、兩條細線、一顆小星星（第 32 批）</summary>
        public void DrawTravel(string place, float a)
        {
            if (Event.current.type != EventType.Repaint || shadowStyle == null) return;
            var old = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            float W = Screen.width / uiScale, H = Screen.height / uiScale, y = H * 0.46f, w = 150f * Mathf.SmoothStep(0f, 1f, a);
            var gold = new Color(1f, 0.88f, 0.58f, a * 0.85f);
            ShadowLabel(new Rect(0f, y - 30f, W, 60f), place, new Color(1f, 0.97f, 0.90f, a), shadowStyle, 34);
            Fill(new Rect(W * 0.5f - 18f - w, y + 46f, w, 1.5f), gold); Fill(new Rect(W * 0.5f + 18f, y + 46f, w, 1.5f), gold);
            Mark(new Vector2(W * 0.5f, y + 46.5f), 20f, a);
            GUI.matrix = old;
        }
    }
}
