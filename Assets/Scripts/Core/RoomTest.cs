using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -roomtest，配合 -map 地圖代號）：這張地圖的每一扇門都走進去、檢查室內、再走出來（第 27 批）。全程不寫存檔。
    /// </summary>
    public class RoomTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-roomtest") < 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "chapter") < 0;   // 第 1 章的新地圖要開著劇情才會用
            var go = new GameObject("[RoomTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<RoomTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 室內" + (ok ? "　通過：" : "　失敗：") + what);
        }

        /// <summary>從 from 開始，照擋路範圍一格一格能走到哪些地方（每格 0.5 公尺）</summary>
        static HashSet<Vector2Int> Reach(Vector3 from, Vector3 mid, float half)
        {
            const float C = 0.5f;
            var seen = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            var s = new Vector2Int(Mathf.RoundToInt((from.x - mid.x) / C), Mathf.RoundToInt((from.z - mid.z) / C));
            seen.Add(s); q.Enqueue(s);
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = new Vector2Int(c.x + dx[i], c.y + dz[i]);
                    if (seen.Contains(n)) continue;
                    var p = mid + new Vector3(n.x * C, 0f, n.y * C);
                    if (Mathf.Abs(p.x - mid.x) > half || Mathf.Abs(p.z - mid.z) > half || Obstacles.Blocked(p)) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
            return seen;
        }

        static bool Near(HashSet<Vector2Int> r, Vector3 p, Vector3 mid)
        {
            int x = Mathf.RoundToInt((p.x - mid.x) / 0.5f), z = Mathf.RoundToInt((p.z - mid.z) / 0.5f);
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (r.Contains(new Vector2Int(x + i, z + k))) return true;
            return false;
        }

        /// <summary>擺設有沒有疊在一起（地毯、牆上的東西、角落的柱子、疊起來的箱子、壁爐裡的火不算）</summary>
        static string Overlap(Transform room)
        {
            var list = new List<KeyValuePair<string, Bounds>>();
            foreach (Transform t in room)
            {
                if (t.name == "room_rug" || t.name == "room_post" || t.name == "campfire" || t.name.StartsWith("Keeper_")) continue;   // 人的外框是張開手量的，不準
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0 || t.GetComponent<MeshFilter>() != null) continue;   // 牆和地板
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.min.y > 0.5f && !(t.name == "room_window")) continue;
                list.Add(new KeyValuePair<string, Bounds>(t.name, b));
            }
            string bad = "";
            for (int i = 0; i < list.Count; i++)
                for (int k = i + 1; k < list.Count; k++)
                {
                    Bounds a = list[i].Value, b = list[k].Value;
                    float x = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x), y = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y), z = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                    if (x > 0.12f && y > 0.12f && z > 0.12f) bad += list[i].Key + "＋" + list[k].Key + "(" + x.ToString("0.0") + "," + z.ToString("0.0") + ") ";
                }
            return bad;
        }

        /// <summary>從鏡頭指向 to 的射線，跟滑鼠點在那裡一樣</summary>
        static Ray Aim(Vector3 to)
        {
            if (CameraController.Instance != null) CameraController.Instance.SnapToTarget();
            Vector3 from = Camera.main.transform.position;
            return new Ray(from, (to - from).normalized);
        }

        static bool OnFolk(Ray ray)
        {
            Physics.SyncTransforms();
            foreach (var h in Physics.RaycastAll(ray, 500f)) if (h.collider.GetComponentInParent<NpcShop>() != null) return true;
            return false;
        }

        IEnumerator Wait(System.Func<bool> until, float sec)
        {
            float t0 = Time.time;
            while (Time.time - t0 < sec && !until()) yield return null;
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(2f);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "chapter") > 0)   // 第 1 章的新地圖要從城鎮出發
            {
                TitleScreen.StartAdventure(true);
                yield return StageTest.WaitMap(MapRegistry.Town);
                yield return null;
                StageManager.Enter(1);
                yield return StageTest.WaitMap("stage1");
                yield return new WaitForSeconds(1f);
                for (int i = 0; i < 400 && StageStory.Active; i++) { StageStory.Next(); yield return null; yield return null; }   // 開場故事跳過
                yield return new WaitForSeconds(1f);
            }
            else P.NewCharacter();
            string map = MapRegistry.Current.id;
            bool stage = StageManager.Active;
            if (!stage) foreach (var m in new List<Monster>(Monster.All)) if (m != null) Destroy(m.gameObject);
            yield return new WaitForSeconds(1f);
            var S = StageManager.Instance;
            int mobs = stage ? S.MobsLeft : 0; var phase = stage ? S.phase : default(StageManager.Phase);
            Vector3 start = P.transform.position;
            if (stage && Rooms.Doors.Count > 0 && mobs > 0)      // 魔物正在追的時候進屋：不會追進來，也不會受傷
            {
                foreach (var m in new List<Monster>(Monster.All)) if (m != null) m.Aggro();
                Rooms.Enter(Rooms.Doors[0]);
                yield return Wait(() => !Rooms.Busy && Rooms.Now != null, 3f);
                P.stats.hp = P.stats.MaxHP;
                yield return new WaitForSeconds(4f);
                bool near = false;
                foreach (var m in Monster.All) if (m != null && Rooms.Here(m.transform.position)) near = true;
                Check(P.stats.hp >= P.stats.MaxHP && !near && S.MobsLeft == mobs && S.phase == phase, map + " 被追的時候進屋：魔物不會追進來，4 秒都沒受傷");
                Rooms.Leave();
                yield return Wait(() => !Rooms.Busy && Rooms.Now == null, 3f);
                foreach (var m in new List<Monster>(Monster.All)) if (m != null) m.enabled = false;   // 接下來只測門
                if (!ChapterMap.On) typeof(StageManager).GetField("right", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(S, 60f);   // 每一區都先打開
            }
            var reach = Reach(start, Vector3.zero, EnvironmentArt.GroundHalf);
            Check(Rooms.Doors.Count > 0, map + " 有 " + Rooms.Doors.Count + " 扇門");
            string[] cmd = System.Environment.GetCommandLineArgs(); int half = System.Array.IndexOf(cmd, "-half");      // -half 0／1：只測一半的門（門多的地圖分兩個程式同時測）
            for (int i = 0; i < Rooms.Doors.Count; i++)
            {
                if (half >= 0 && i % 2 != int.Parse(cmd[half + 1])) continue;
                var d = Rooms.Doors[i];
                string who = map + " 第 " + (i + 1) + " 扇「" + d.verb + d.name + "」";
                Check(!Obstacles.Blocked(d.at) && Near(reach, d.at, Vector3.zero) && Flat(WorldBuilder.ClampToMap(d.at) - d.at) < 0.1f, who + " 走得到門口 " + d.at.ToString("0.0"));
                foreach (var o in Rooms.Doors) if (o != d && Flat(o.at - d.at) < 1.2f) Check(false, who + " 和「" + o.name + "」的門口太近");

                // 進門：一般的門朝著門走就會進去；要爬梯子、划船的按 F
                P.stats.hp = P.stats.MaxHP;
                P.StopForDoor();
                P.transform.position = start;                    // 先離開上一扇門
                yield return new WaitForSeconds(0.1f);
                float far = 0.3f;
                while (far < 2.2f && !Obstacles.Blocked(d.at + d.Out * (far + 0.1f))) far += 0.1f;
                P.transform.position = d.at + d.Out * far;
                yield return null; yield return null;
                if (d.verb == "進去") { P.ClickGround(d.at - d.Out * 0.3f); yield return Wait(() => Rooms.Now == d, 3f); }
                else
                {
                    P.transform.position = d.at;
                    yield return null; yield return null;
                    Check(Rooms.Now == null && !Rooms.Busy && P.InteractHint == "F　" + d.verb + d.name, who + " 門口有提示，不會自己進去");
                    typeof(PlayerController).GetMethod("Interact", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(P, null);   // 按 F
                }
                yield return Wait(() => !Rooms.Busy && Rooms.Now == d, 3f);
                bool inside = Rooms.Now == d && Rooms.Here(P.transform.position);
                Check(inside, who + " 進得去" + (inside ? "" : "（人在 " + P.transform.position.ToString("0.0") + "、提示 " + P.InteractHint + "）"));
                if (!inside) { P.StopForDoor(); continue; }

                var room = Rooms.Instance.transform.Find("Room");
                string bad = room != null ? Overlap(room) : "沒有房間";
                Check(bad == "", who + " 擺設沒有疊在一起" + (bad == "" ? "" : "：" + bad));
                var free = Reach(P.transform.position, Rooms.Origin, 12f);
                Check(!Obstacles.Blocked(P.transform.position) && free.Count > 60 && Near(free, Rooms.ExitAt, Rooms.Origin), who + " 室內走得動、走得到出口（" + free.Count + " 格）");
                var cap = SaveSystem.Capture(P);
                if (!stage) Check(Mathf.Abs(cap.px - d.at.x) < 0.1f && Mathf.Abs(cap.pz - d.at.z) < 0.1f, who + " 在室內存檔會記門口的位置");

                // 滑鼠點室內各處都走得過去（第 30 批）
                Time.timeScale = 3f;
                var spots = new List<Vector2Int>(free); spots.Sort((x, y) => x.x != y.x ? x.x - y.x : x.y - y.y);
                string stuck = ""; int tried = 0;
                for (int k = 0; k < 9; k++)
                {
                    var c = spots[Mathf.Min(spots.Count - 1, spots.Count * k / 8)];
                    Vector3 to = Rooms.Origin + new Vector3(c.x * 0.5f, 0f, c.y * 0.5f);
                    if (Rooms.ClickedExit(to)) continue;
                    var ray = Aim(to);
                    if (OnFolk(ray)) continue;                   // 點到人是說話，不是走路
                    tried++;
                    P.ClickRay(ray);
                    yield return Wait(() => Flat(P.transform.position - to) < 0.3f, 6f);
                    if (Flat(P.transform.position - to) >= 0.3f) stuck += to.x.ToString("0.0") + "," + (to.z - 900f).ToString("0.0") + (Rooms.Now == null ? "（跑到外面）" : "") + " ";
                }
                Check(tried >= 4 && stuck == "", who + " 滑鼠點地板走得過去（" + tried + " 個地方）" + stuck);

                // 出門：三種走法輪流試，都不按 F
                if (i % 3 == 0) P.ClickRay(Aim(Rooms.ExitAt + Vector3.back * 0.5f));      // 點門口
                else
                {
                    float side = i % 3 == 1 ? 1f : -1f;                                  // 從左右兩邊往外走
                    P.StopForDoor();
                    P.transform.position = Rooms.ExitAt + new Vector3(side, 0f, 2f);
                    yield return new WaitForSeconds(0.1f);
                    P.ClickGround(Rooms.ExitAt + new Vector3(side, 0f, -0.1f));
                }
                yield return Wait(() => Rooms.Now == null, 9f);
                Time.timeScale = 1f;
                yield return Wait(() => !Rooms.Busy, 2f);
                Check(Rooms.Now == null && Flat(P.transform.position - d.at) < 2.6f && !Obstacles.Blocked(P.transform.position), who + " 走得出來，站在門口");
                yield return new WaitForSeconds(0.3f);
                Check(Rooms.Now == null && !Rooms.Busy, who + " 出來後不會又被帶進去");

                // 站遠一點，用滑鼠點門：會走過去進門（第 30 批）
                float away = 0.3f;
                while (away < 5f && !Obstacles.Blocked(d.at + d.Out * (away + 0.1f))) away += 0.1f;
                P.transform.position = d.at + d.Out * away;
                yield return null;
                var dr = Aim(d.at - d.Out * 0.3f + Vector3.up); bool folk = OnFolk(dr);
                if (folk) dr = Aim(d.at - d.Out * 0.3f + Vector3.up * 1.9f);
                if (folk) yield return Wait(() => !OnFolk(Aim(d.at - d.Out * 0.3f + Vector3.up * 1.9f)), 15f);      // 村民剛好站在門口：等他走開（第 31 批）
                P.ClickRay(dr); var got = Rooms.Clicked(dr, 500f, P.transform.position);
                yield return Wait(() => Rooms.Now == d, 6f);
                yield return Wait(() => !Rooms.Busy, 2f);
                Check(Rooms.Now == d, who + " 用滑鼠點門會走過去進門（離 " + away.ToString("0.0") + " 公尺）" + (Rooms.Now == d ? "" : "點到 " + (got == null ? "沒有" : got.name) + "、人 " + folk + "、停在 " + Flat(P.transform.position - d.at).ToString("0.0")));
                if (Rooms.Now != null) { Rooms.Leave(); yield return Wait(() => !Rooms.Busy && Rooms.Now == null, 3f); }
            }
            if (stage) Check(S.phase == phase && S.MobsLeft == mobs, map + " 進出房子後，關卡的進度和魔物數量沒變（" + S.MobsLeft + " 隻）");
            Check(Rooms.Instance.transform.Find("Room") == null, map + " 出來後房間有拆掉");
            Debug.Log("[Test] 測試完成：通過 " + pass + "、失敗 " + fail);
        }
    }
}
