using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 房子的門和室內（第 27 批）。房間蓋在同一張地圖很遠的北邊（z = 900，海面和遠方的地面都到不了），進門時才蓋、出門就拆掉：
    /// 不用重新載入地圖，關卡裡的怪物和任務進度都不會變。
    /// 蓋房子的地方呼叫 AddDoor 登記一扇門；走到門口、用滑鼠點門或房子都會進去，按 F 也可以；從裡面往外走就出來。
    /// </summary>
    public class Rooms : MonoBehaviour
    {
        public class Door
        {
            public string model, name;      // 房子的模型、門口顯示的名稱
            public string kind;             // 新故事的店和住家（StoryRooms.cs）；null = 照模型和編號擺
            public string verb = "進去";     // 提示文字：進去、爬梯子上、划船去…
            public Vector3 at;              // 門口（人站的地方）
            public float yaw;               // 門朝哪邊
            public int seed;                // 擺設的變化
            public bool sides;              // 兩側都有門（矮石屋）：選走得到的那一側
            public float push = 6f;         // 門口被擋住時最多往外找幾公尺（0 = 就用這個位置）
            public Vector3 Center;          // 房子的位置
            public Bounds body;             // 房子大概的大小：滑鼠點到房子就走去門口
            public Vector3 Out { get { return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; } }
        }

        /// <summary>每種房子的門在模型的哪裡（從模型正面圖量的）：離中線多遠、牆離中心多遠，都是「模型高度的幾倍」</summary>
        static readonly Dictionary<string, Vector2> doorSpots = new Dictionary<string, Vector2>
        {
            { "house_a", new Vector2(0f, 0.24f) }, { "house_b", new Vector2(0.087f, 0.272f) }, { "house_c", new Vector2(0.14f, 0.377f) },   // 第 33 批：門和一樓加高以後重新量
            { "harbor_house", new Vector2(-0.092f, 0.275f) }, { "stone_house", new Vector2(0f, 0.425f) }, { "stone_house2", new Vector2(0f, 0.445f) },
            { "treehouse", new Vector2(0f, 0.257f) }, { "windmill", new Vector2(0.03f, 0.30f) },
        };

        /// <summary>門口顯示的名稱，依序輪流：店、住家、倉庫（和室內的擺設同一套順序）</summary>
        static readonly string[] TownNames = { "木工坊", "裁縫的家", "麵粉倉庫", "皮革鋪", "老獵人的家", "木料倉庫", "草藥鋪", "鐘錶匠的家", "酒窖", "陶器鋪", "學者的家", "旅人倉庫" };
        static readonly string[] HarborNames = { "漁具行", "船長的家", "魚貨倉庫", "繩索行", "水手的家", "鹽倉庫", "海圖行", "守塔人的家", "船塢倉庫" };
        static readonly string[] StoneNames = { "石匠鋪", "牧羊人的家", "糧倉", "打鐵鋪", "採藥人的家", "柴房", "織毯鋪", "老村長的家", "乳酪窖", "藥草鋪" };

        static string Title(string model, int seed)
        {
            switch (model)
            {
                case "treehouse": return "樹屋";
                case "windmill": return "風車磨坊";
                case "lighthouse": return "燈塔";
                case "harbor_house": return HarborNames[seed % HarborNames.Length];
                case "stone_house": case "stone_house2": return StoneNames[seed % StoneNames.Length];
                default: return TownNames[seed % TownNames.Length];
            }
        }

        public static readonly Vector3 Origin = new Vector3(0f, 0f, 900f);
        const float Border = 200f, Touch = 1.0f, Hint = 2.4f, FadeTime = 0.22f;

        public static readonly List<Door> Doors = new List<Door>();
        public static Rooms Instance { get; private set; }
        /// <summary>現在在哪一間（在外面是 null）</summary>
        public static Door Now { get; private set; }
        public static bool Busy { get; private set; }

        class Ob { public float x, z, hx, hz, r; }
        static readonly List<Ob> obs = new List<Ob>();
        static float halfW = 6f, halfD = 4.5f;
        static GameObject room;
        bool armed;
        float black;
        Vector3 last;

        /// <summary>這個位置是不是在室內</summary>
        public static bool Here(Vector3 p) { return p.z > Border; }

        /// <summary>存檔用：人在室內就記門口的位置</summary>
        public static Vector3 Outside(Vector3 p) { return Here(p) && Now != null ? Now.at : p; }

        /// <summary>蓋新地圖之前清掉上一張地圖的門</summary>
        public static void Clear() { Doors.Clear(); obs.Clear(); Now = null; Busy = false; room = null; }

        public static void Create(Transform world)
        {
            Instance = new GameObject("Rooms").AddComponent<Rooms>();
            Instance.transform.SetParent(world, false);
            foreach (var d in Doors)
            {
                if (d.sides)      // 兩側都有門：選比較近、走得到的那一側
                {
                    Vector3 a = d.at, b = d.at;
                    float back = Vector3.Dot(d.at - d.Center, d.Out);
                    b = d.Center - d.Out * back;
                    bool ok1 = Outward(ref a, d.Out, d.push), ok2 = Outward(ref b, -d.Out, d.push);
                    if (ok2 && (!ok1 || Mathf.Abs(b.x) < Mathf.Abs(a.x))) { d.at = b; d.yaw += 180f; }
                    else d.at = a;
                }
                else if (d.push > 0f) Outward(ref d.at, d.Out, d.push);
            }
        }

        /// <summary>從牆邊往外走，找到第一個站得下的地方</summary>
        static bool Outward(ref Vector3 p, Vector3 dir, float max)
        {
            for (float k = 0f; k <= max; k += 0.15f)
                if (!Obstacles.Blocked(p + dir * k)) { p += dir * (k + 0.1f); return true; }
            p = Obstacles.PushOut(p);
            return false;
        }

        /// <summary>登記一棟房子的門：go = 剛放好的房子模型，位置和大小都從模型量出來</summary>
        public static void AddHouse(GameObject go)
        {
            Vector2 spot;
            if (go == null || !doorSpots.TryGetValue(go.name, out spot)) return;   // 沒有模型（用方塊代替）的房子就沒有門
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float h = b.size.y, yaw = go.transform.eulerAngles.y;
            bool low = go.name == "stone_house", tall = go.name == "stone_house2";
            var d = new Door { model = go.name, name = Title(go.name, Doors.Count), yaw = low ? yaw + 90f : yaw, seed = Doors.Count, sides = low };
            d.Center = go.transform.position; d.Center.y = 0f;
            d.at = d.Center + Quaternion.Euler(0f, d.yaw, 0f) * new Vector3(spot.x * h, 0f, spot.y * h);
            if (tall)      // 兩層石屋的門在二樓陽台：陽台前面放一把梯子
            {
                d.verb = "爬梯子上";
                Ladder(go.transform.parent, go.transform.position + d.Out * h * 0.463f, yaw, h * 0.333f);
            }
            else if (go.name == "treehouse") d.verb = "爬上";
            float thin = go.name == "treehouse" || go.name == "windmill" ? 0.5f : 0.8f;   // 樹冠和風車葉不算
            d.body = new Bounds(b.center, new Vector3(b.size.x * thin, b.size.y * 0.9f, b.size.z * thin));
            Doors.Add(d);
        }

        /// <summary>登記一個「從別的地方過去」的入口（梯田上的石屋、海上的燈塔）：at = 人站的地方，yaw = 出來時面向哪邊</summary>
        public static void AddFar(string model, string verb, Vector3 at, float yaw)
        {
            Doors.Add(new Door { model = model, name = Title(model, Doors.Count), verb = verb, at = at, yaw = yaw, seed = Doors.Count, Center = at, push = 3f });
        }

        /// <summary>靠在牆上的木梯：foot = 梯腳，yaw = 牆面朝哪邊，h = 要爬多高</summary>
        public static void Ladder(Transform parent, Vector3 foot, float yaw, float h)
        {
            var go = MeshyProps.Spawn("room_ladder", parent, foot, yaw, new Vector3(0f, h * 1.12f, 0f), false);
            if (go != null) go.transform.rotation = Quaternion.Euler(0f, yaw + 180f, 0f) * Quaternion.Euler(13f, 0f, 0f);
        }

        // ───────────────────────── 進門、出門 ─────────────────────────

        public static Vector3 ExitAt { get { return Origin + new Vector3(0f, 0f, -halfD + 0.7f); } }

        /// <summary>室內門口那一塊（左右各 1.3 公尺）：走到這裡再往外走就出去，不用按 F</summary>
        public static bool AtExit(Vector3 p) { return Here(p) && p.z < ExitAt.z + 0.9f && Mathf.Abs(p.x - ExitAt.x) < 1.3f; }

        /// <summary>滑鼠點的是不是室內的門口（門口外面黑黑的地方也算）</summary>
        public static bool ClickedExit(Vector3 g) { return g.z < ExitAt.z + 0.5f && Mathf.Abs(g.x - ExitAt.x) < 1.8f; }

        /// <summary>滑鼠點到的門或房子；沒有就是 null。ground = 那一點後面的地面有多遠，me = 玩家的位置</summary>
        public static Door Clicked(Ray ray, float ground, Vector3 me)
        {
            Door best = null;
            float near = ground, k;
            foreach (var d in Doors)      // 先看門：隔壁房子的屋簷擋在前面也點得到
                if (new Bounds(d.at - d.Out * 0.3f + Vector3.up * 1.6f, new Vector3(2.0f, 3.2f, 1.8f)).IntersectRay(ray, out k) && k < near) { near = k; best = d; }
            if (best != null) return best;
            foreach (var d in Doors)      // 點到牆或屋頂：玩家在門那一側才算。站在房子後面時房子是半透明的，點的是地面
                if (d.body.size.y > 0f && Vector3.Dot(me - d.Center, d.Out) > 0f && d.body.IntersectRay(ray, out k) && k < near) { near = k; best = d; }
            return best;
        }

        /// <summary>點了門走到門口：進去。魔王戰、劇情時門鎖著就不動</summary>
        public static void Arrive(Door d) { if (!Locked) Enter(d); }

        /// <summary>魔王戰和劇情演出時門是鎖著的</summary>
        static bool Locked { get { return StageStory.Active || (StageManager.Active && StageManager.Instance.phase != StageManager.Phase.Area && StageManager.Instance.phase != StageManager.Phase.Rest); } }

        /// <summary>人旁邊的門；沒有就是 null</summary>
        public static Door Near(Vector3 p, float r)
        {
            Door best = null;
            foreach (var d in Doors)
            {
                float k = Flat(d.at - p);
                if (k < r) { r = k; best = d; }
            }
            return best;
        }

        /// <summary>畫面上「F　進去…」的提示；沒有門就是 null</summary>
        public static string HintAt(Vector3 p, out Vector3 at)
        {
            at = ExitAt + Vector3.up * 1.9f;
            if (Busy || Locked) return null;
            if (Here(p)) return Flat(ExitAt - p) < Hint ? "往外走就離開" : null;
            var d = Near(p, Hint);
            if (d == null) return null;
            at = d.at + Vector3.up * 2.4f;
            return "F　" + d.verb + d.name;
        }

        /// <summary>按 F：進門或出門，有做事就回傳 true</summary>
        public static bool Use(Vector3 p)
        {
            Vector3 at;
            if (Instance == null || HintAt(p, out at) == null) return false;
            if (Here(p)) Leave(); else Enter(Near(p, Hint));
            return true;
        }

        public static void Enter(Door d) { if (d != null && !Busy && Instance != null) Instance.StartCoroutine(Instance.Move(d)); }
        public static void Leave() { if (Now != null && !Busy && Instance != null) Instance.StartCoroutine(Instance.Move(null)); }

        IEnumerator Move(Door to)
        {
            Busy = true;
            armed = false;
            GameAudio.Sfx("chest");
            while (black < 1f) { black = Mathf.MoveTowards(black, 1f, Time.unscaledDeltaTime / FadeTime); yield return null; }
            var p = PlayerController.Instance;
            if (p != null)
            {
                var from = Now;
                if (room != null) Destroy(room);
                obs.Clear();
                wayTo = Vector3.one * 9999f;
                Now = to;
                p.StopForDoor();
                if (to != null)
                {
                    room = RoomLook.Build(transform, to, out halfW, out halfD);
                    p.transform.position = ExitAt + Vector3.forward * 1.6f;
                    p.transform.rotation = Quaternion.identity;
                }
                else
                {
                    p.transform.position = Obstacles.PushOut(from.at + Quaternion.Euler(0f, from.yaw, 0f) * Vector3.forward * 1.3f);
                    p.transform.rotation = Quaternion.Euler(0f, from.yaw, 0f);
                }
                Party.Gather();   // 夥伴一起進出門（第 31 批）
                if (CameraController.Instance != null) CameraController.Instance.SnapToTarget();
            }
            yield return null;
            while (black > 0f) { black = Mathf.MoveTowards(black, 0f, Time.unscaledDeltaTime / FadeTime); yield return null; }
            Busy = false;
        }

        void Update()
        {
            var p = PlayerController.Instance;
            if (p == null || p.IsDead || Busy || MapTravel.Busy || Locked) return;
            Vector3 at = p.transform.position, step = at - last;
            last = at; step.y = 0f;
            Vector3 go = step.normalized;
            if (Here(at))      // 室內：碰到門口、往外走就出去；滑鼠點別的地方、只是路過門口就不會（第 30 批）
            {
                if (!AtExit(at)) armed = true;
                else if (armed && step.sqrMagnitude > 1e-6f && step.sqrMagnitude < 4f && step.normalized.z < -0.5f && !p.PassingDoor) Leave();
                return;
            }
            Door n = Near(at, Hint + 1f);
            float d = n != null ? Flat(n.at - at) : 99f;
            if (d > Touch + 0.5f) armed = true;         // 要先離開門口一次，才不會一出來又進去
            else if (armed && d < Touch && step.sqrMagnitude > 1e-6f && step.sqrMagnitude < 4f)
            {
                // 朝著門走才會進去，沿著牆邊路過不會；打鬥中、要爬梯子或划船的也不會（按 F 都可以）
                if (p.InFight) return;
                foreach (var o in Doors)      // 兩扇門靠在一起時，進正對著走的那一扇
                    if (o.verb == "進去" && Flat(o.at - at) < Touch && Vector3.Dot(go, o.Out) < -0.4f) { Enter(o); return; }
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnGUI()
        {
            if (black <= 0f) return;
            GUI.depth = -900;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, black);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        // ───────────────────────── 室內的碰撞（房間只有幾件東西，一件一件檢查） ─────────────────────────

        /// <summary>擺設擋路：x、z 是離房間中心的位置</summary>
        public static void Box(float x, float z, float hx, float hz) { obs.Add(new Ob { x = Origin.x + x, z = Origin.z + z, hx = hx, hz = hz }); }
        public static void Round(float x, float z, float r) { obs.Add(new Ob { x = Origin.x + x, z = Origin.z + z, r = r }); }

        static bool Push(ref float x, ref float z, float m)
        {
            bool hit = false;
            foreach (var o in obs)
            {
                float dx = x - o.x, dz = z - o.z;
                if (o.r > 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dz * dz), to = o.r + m;
                    if (d >= to) continue;
                    if (d < 0.01f) { dx = 0f; dz = -1f; d = 1f; }
                    x = o.x + dx / d * (to + 0.001f); z = o.z + dz / d * (to + 0.001f);
                }
                else
                {
                    float hx = o.hx + m, hz = o.hz + m;
                    if (Mathf.Abs(dx) >= hx || Mathf.Abs(dz) >= hz) continue;
                    if (hx - Mathf.Abs(dx) < hz - Mathf.Abs(dz)) x = o.x + (dx < 0f ? -1f : 1f) * (hx + 0.001f);
                    else z = o.z + (dz < 0f ? -1f : 1f) * (hz + 0.001f);
                }
                hit = true;
            }
            float w = halfW - m, b = halfD - m, cx = Mathf.Clamp(x, Origin.x - w, Origin.x + w), cz = Mathf.Clamp(z, Origin.z - b, Origin.z + b);
            if (cx != x || cz != z) { x = cx; z = cz; hit = true; }
            return hit;
        }

        public static bool Blocked(Vector3 p, float m) { float x = p.x, z = p.z; return Push(ref x, ref z, m); }

        public static Vector3 PushOut(Vector3 p, float m)
        {
            float x = p.x, z = p.z;
            for (int i = 0; i < 12 && Push(ref x, ref z, m); i++) { }
            return new Vector3(x, p.y, z);
        }

        static readonly List<Vector3> way = new List<Vector3>();
        static Vector3 wayTo = Vector3.one * 9999f;

        static bool Straight(Vector3 a, Vector3 b, float m)
        {
            a.y = b.y = 0f;
            int n = Mathf.CeilToInt((b - a).magnitude / 0.12f);
            for (int i = 1; i <= n; i++) if (Blocked(Vector3.Lerp(a, b, (float)i / n), m)) return false;
            return true;
        }

        /// <summary>繞過家具的路：房間切成 0.15 公尺的小格，從玩家往外找到離目的地最近的一格，再把直線走得到的彎去掉</summary>
        static void FindWay(Vector3 p, Vector3 dest, float m)
        {
            const float C = 0.15f;
            way.Clear(); wayTo = dest;
            if (Straight(p, dest, m)) return;
            int nx = Mathf.CeilToInt(halfW / C), nz = Mathf.CeilToInt(halfD / C), w = nx * 2 + 1, h = nz * 2 + 1;
            var from = new int[w * h];
            System.Func<int, Vector3> at = i => Origin + new Vector3((i % w - nx) * C, 0f, (i / w - nz) * C);
            int px = Mathf.RoundToInt((p.x - Origin.x) / C) + nx, pz = Mathf.RoundToInt((p.z - Origin.z) / C) + nz, best = -1;
            var q = new Queue<int>();
            for (int r = 0; r <= 2 && q.Count == 0; r++)      // 起點：身邊直接走得到的格子（貼著家具時，腳下那一格可能算在家具裡）
                for (int x = Mathf.Max(0, px - r); x <= Mathf.Min(w - 1, px + r); x++)
                    for (int z = Mathf.Max(0, pz - r); z <= Mathf.Min(h - 1, pz + r); z++)
                    {
                        int n = x + z * w;
                        if (from[n] == 0 && !Blocked(at(n), m) && Straight(p, at(n), m)) { from[n] = n + 1; q.Enqueue(n); if (best < 0) best = n; }
                    }
            if (best < 0) return;
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (Flat(at(c) - dest) < Flat(at(best) - dest)) best = c;
                for (int k = 0; k < 4; k++)
                {
                    int x = c % w + (k == 0 ? 1 : k == 1 ? -1 : 0), z = c / w + (k == 2 ? 1 : k == 3 ? -1 : 0), n = x + z * w;
                    if (x < 0 || z < 0 || x >= w || z >= h || from[n] != 0 || Blocked(at(n), m)) continue;
                    from[n] = c + 1; q.Enqueue(n);
                }
            }
            var all = new List<Vector3>();
            if (Straight(at(best), dest, m)) all.Add(dest);      // 點在家具上：走到旁邊就好
            for (int c = best; ; c = from[c] - 1) { all.Add(at(c)); if (from[c] == c + 1) break; }
            all.Reverse();
            Vector3 now = p;
            for (int i = 0; i < all.Count; )
            {
                int k = all.Count - 1;
                while (k > i && !Straight(now, all[k], m)) k--;
                way.Add(all[k]); now = all[k]; i = k + 1;
            }
        }

        /// <summary>往目的地走一步：中間有家具就照算好的路繞過去，擦到邊就滑過去</summary>
        public static Vector3 Step(Vector3 p, Vector3 dest, float step, float m)
        {
            if (Flat(dest - wayTo) > 0.3f || (way.Count > 0 && !Straight(p, way[0], m))) FindWay(p, dest, m);      // 被推開了就重新找路
            while (way.Count > 0 && Flat(way[0] - p) < 0.06f) way.RemoveAt(0);
            if (way.Count > 0) dest = way[0];
            Vector3 d = dest - p; d.y = 0f;
            if (d.magnitude <= step && !Blocked(dest, m)) return new Vector3(dest.x, p.y, dest.z);
            d.Normalize();
            for (int deg = 0; deg <= 100; deg += 20)
                for (int s = deg == 0 ? 1 : -1; s <= 1; s += 2)
                {
                    Vector3 q = p + Quaternion.Euler(0f, deg * s, 0f) * d * step;
                    if (!Blocked(q, m)) return q;
                }
            return PushOut(p, m);
        }
    }
}
