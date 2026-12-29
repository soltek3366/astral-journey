using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 地圖上所有擋路的東西（房子、噴水池、花盆、路燈、攤位、NPC、樹幹、石頭、池塘）。
    /// 形狀只有圓形和可旋轉的長方形，玩家和怪物共用。
    /// 新增擋路的物件：放好之後呼叫 AddCircle 或 AddBox。
    /// </summary>
    public static class Obstacles
    {
        /// <summary>角色中心跟物件邊緣至少要隔多遠（約等於角色半個身體寬）</summary>
        public const float Margin = 0.55f;

        class Ob
        {
            public float x, z, r;            // r > 0：圓形
            public float c, s, hx, hz;       // 長方形：旋轉的 cos / sin、半長、半深
            public float bound;              // 外接圓半徑（快速略過用）
            public bool fill;                // 自動填起來的小空地（FillPockets）
        }

        static readonly List<Ob> list = new List<Ob>();

        public static void Clear() { list.Clear(); dirty = true; }

        // ── 把地圖切成 4 公尺的大格，只檢查附近的物件 ──
        const float BucketSize = 4f;
        const int BucketN = 40;                       // 涵蓋 ±80 公尺
        static List<Ob>[] buckets;
        static bool dirty = true;

        static int BucketIndex(float v) { return Mathf.Clamp(Mathf.FloorToInt(v / BucketSize) + BucketN / 2, 0, BucketN - 1); }

        static void Rebuild()
        {
            dirty = false;
            list.RemoveAll(o => o.fill);
            buckets = new List<Ob>[BucketN * BucketN];
            foreach (var o in list) Put(o);
            BuildGrid();
            FillPockets();
        }

        /// <summary>把物件登記到它碰得到的每一個大格</summary>
        static void Put(Ob o)
        {
            float e = o.bound + 1.5f;             // 比 Margin 多一點，邊界上的點也查得到
            for (int i = BucketIndex(o.x - e); i <= BucketIndex(o.x + e); i++)
                for (int j = BucketIndex(o.z - e); j <= BucketIndex(o.z + e); j++)
                {
                    int k = j * BucketN + i;
                    if (buckets[k] == null) buckets[k] = new List<Ob>();
                    buckets[k].Add(o);
                }
        }

        const int PocketCells = 40;               // 小於 40 格（約 6 平方公尺）而且走不出去，就算小空地

        /// <summary>被樹根、草叢、石頭圍起來、走不出去的小空地：填起來，人和怪物才不會被關在裡面</summary>
        static void FillPockets()
        {
            var seen = new bool[wall.Length];
            var q = new List<int>();
            for (int i = 0; i < wall.Length; i++)
            {
                if (wall[i] || seen[i]) continue;
                q.Clear(); q.Add(i); seen[i] = true;
                for (int h = 0; h < q.Count; h++)
                    for (int k = 0; k < 4; k++)
                    {
                        int x = q[h] % gridN + (k == 0 ? 1 : k == 1 ? -1 : 0), z = q[h] / gridN + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (x < 0 || z < 0 || x >= gridN || z >= gridN) continue;
                        int nb = z * gridN + x;
                        if (wall[nb] || seen[nb]) continue;
                        seen[nb] = true;
                        q.Add(nb);
                    }
                if (q.Count >= PocketCells) continue;
                foreach (int c in q)
                {
                    Vector3 p = CellPos(c);
                    var o = new Ob { x = p.x, z = p.z, r = 0.01f, bound = 0.01f, fill = true };   // 加上角色的半個身體寬，剛好蓋住這一格
                    wall[c] = true;
                    list.Add(o);
                    Put(o);
                }
            }
        }

        public static void AddCircle(float x, float z, float radius)
        {
            list.Add(new Ob { x = x, z = z, r = radius, bound = radius });
            dirty = true;
        }

        /// <summary>拿掉中心在 (x, z) 的圓（物件消失時）</summary>
        public static void RemoveCircle(float x, float z)
        {
            if (list.RemoveAll(o => o.r > 0f && Mathf.Abs(o.x - x) < 0.01f && Mathf.Abs(o.z - z) < 0.01f) > 0) dirty = true;
        }

        /// <summary>yaw 是 Unity 的 Y 軸角度；hx、hz 是旋轉前沿 X、Z 的一半長度</summary>
        public static void AddBox(float x, float z, float yaw, float hx, float hz)
        {
            float a = yaw * Mathf.Deg2Rad;
            list.Add(new Ob { x = x, z = z, c = Mathf.Cos(a), s = Mathf.Sin(a), hx = hx, hz = hz, bound = Mathf.Sqrt(hx * hx + hz * hz) });
            dirty = true;
        }

        /// <summary>把點推出單一物件；沒有重疊就回傳 false</summary>
        static bool Push(Ob o, ref float x, ref float z, float margin)
        {
            float dx = x - o.x, dz = z - o.z, reach = o.r > 0f ? o.r + margin : o.bound + margin * 1.5f;
            float d2 = dx * dx + dz * dz;
            if (d2 >= reach * reach) return false;
            if (o.r > 0f)
            {
                float d = Mathf.Sqrt(d2), to = reach + 0.001f;
                if (d < 0.01f) { x = o.x; z = o.z - to; }
                else { x = o.x + dx / d * to; z = o.z + dz / d * to; }
                return true;
            }
            // 世界 → 物件局部（Unity yaw 的反向旋轉）
            float lx = dx * o.c - dz * o.s, lz = dx * o.s + dz * o.c;
            float hx = o.hx + margin, hz = o.hz + margin;
            if (Mathf.Abs(lx) >= hx || Mathf.Abs(lz) >= hz) return false;
            if (hx - Mathf.Abs(lx) < hz - Mathf.Abs(lz)) lx = (lx < 0f ? -1f : 1f) * (hx + 0.001f);
            else lz = (lz < 0f ? -1f : 1f) * (hz + 0.001f);
            x = o.x + lx * o.c + lz * o.s;
            z = o.z - lx * o.s + lz * o.c;
            return true;
        }

        static bool OutOfMap(float x, float z)
        {
            return Mathf.Abs(x) > WorldBuilder.MapHalf || Mathf.Abs(z) > WorldBuilder.MapHalf;
        }

        /// <summary>站在這裡會不會碰到東西</summary>
        public static bool Blocked(Vector3 p, float margin = Margin)
        {
            if (Rooms.Here(p)) return Rooms.Blocked(p, margin);   // 室內（第 27 批）
            if (dirty) Rebuild();
            var near = buckets[BucketIndex(p.z) * BucketN + BucketIndex(p.x)];
            if (near == null) return false;
            float x = p.x, z = p.z;
            foreach (var o in near) if (Push(o, ref x, ref z, margin)) return true;
            return false;
        }

        /// <summary>把點推到物件外面。物件靠在一起時會多推幾次，還是不行（或推進走不出去的小縫）就找最近的空位</summary>
        public static Vector3 PushOut(Vector3 p, float margin = Margin)
        {
            if (Rooms.Here(p)) return Rooms.PushOut(p, margin);
            if (dirty) Rebuild();
            float x = p.x, z = p.z;
            for (int pass = 0; pass < 6; pass++)
            {
                bool moved = false;
                foreach (var o in list) moved |= Push(o, ref x, ref z, margin);
                if (!moved && !OutOfMap(x, z))
                {
                    var r = new Vector3(x, p.y, z);
                    if (pass == 0 || Connected(r)) return r;   // 本來就沒碰到東西：不用推
                    break;
                }
                x = Mathf.Clamp(x, -WorldBuilder.MapHalf, WorldBuilder.MapHalf);
                z = Mathf.Clamp(z, -WorldBuilder.MapHalf, WorldBuilder.MapHalf);
            }
            for (float r = 0.25f; r < 12f; r += 0.25f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    var q = new Vector3(p.x + Mathf.Cos(a) * r, p.y, p.z + Mathf.Sin(a) * r);
                    if (!OutOfMap(q.x, q.z) && !Blocked(q, margin) && Connected(q)) return q;
                }
            return new Vector3(x, p.y, z);
        }

        /// <summary>從這裡走不走得到尋路的空格（1.6 公尺內）。走不到就是樹根、石頭之間的小縫</summary>
        static bool Connected(Vector3 p)
        {
            int cx = Mathf.RoundToInt((p.x + WorldBuilder.MapHalf) / Cell), cz = Mathf.RoundToInt((p.z + WorldBuilder.MapHalf) / Cell);
            for (int ring = 0; ring <= 4; ring++)
                for (int dz = -ring; dz <= ring; dz++)
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= gridN || z >= gridN || wall[z * gridN + x]) continue;
                        if (LineFree(p, CellPos(z * gridN + x))) return true;
                    }
            return false;
        }

        // ───────────────────────── 移動時繞過障礙物 ─────────────────────────

        /// <summary>每個會走路的角色一份，記住正在從哪一邊繞</summary>
        public class Detour
        {
            public int side;           // 0 = 直走，±1 = 沿著障礙物的其中一邊繞
            public Vector3 dest;       // 決定從哪一邊繞時的目的地

            public int maxNodes = 90000;                                  // 尋路最多找幾格（怪物設小一點）
            public readonly List<Vector3> path = new List<Vector3>();     // 算好的轉彎點，最後一個是目的地
            public int next;
            public bool planned;
            public Vector3 planDest;
        }

        const float LookAhead = 1.5f;

        static bool Free(Vector3 p) { return !OutOfMap(p.x, p.z) && !Blocked(p); }

        /// <summary>往目的地的前方一小段路是不是空的</summary>
        static bool ClearAhead(Vector3 p, Vector3 dir, float dist)
        {
            float len = Mathf.Min(LookAhead, dist);
            for (float t = 0.15f; t < len; t += 0.15f) if (!Free(p + dir * t)) return false;
            return Free(p + dir * len);
        }

        /// <summary>從朝目的地的方向開始，往 side 那邊一點一點轉，找到第一個走得過去的方向</summary>
        static bool Slide(Vector3 p, Vector3 dir, float step, int side, out Vector3 next)
        {
            for (int deg = 0; deg <= 170; deg += 10)
            {
                next = p + Quaternion.Euler(0f, deg * side, 0f) * dir * step;
                if (Free(next)) return true;
            }
            next = p;
            return false;
        }

        /// <summary>試走看看：從這一邊繞要幾步才會看到路</summary>
        static int Cost(Vector3 p, Vector3 dest, int side)
        {
            const float step = 0.3f;
            for (int n = 0; n < 120; n++)
            {
                Vector3 to = dest - p; to.y = 0f;
                float dist = to.magnitude;
                if (dist < step) return n;
                Vector3 dir = to / dist;
                if (n > 0 && ClearAhead(p, dir, dist)) return n;
                if (!Slide(p, dir, step, side, out p)) return 999;
            }
            return 500;
        }

        /// <summary>往目的地走一步。直線走得到就直走；被擋住就先算好整條路，再依序走過每個轉彎點</summary>
        public static Vector3 Step(Vector3 p, Vector3 dest, float step, Detour d)
        {
            if (Rooms.Here(p)) { d.planned = false; d.side = 0; return Rooms.Step(p, dest, step, Margin); }
            if (Blocked(p)) { p = PushOut(p); d.planned = false; }
            Vector3 shift = dest - d.planDest; shift.y = 0f;
            if (!d.planned || shift.sqrMagnitude > 1f)      // 目的地移動超過 1 公尺（例如追怪）才重算
            {
                d.planned = true;
                d.planDest = dest;
                d.next = 0;
                d.side = 0;
                d.path.Clear();
                if (!LineFree(p, dest)) FindPath(p, dest, d.maxNodes, d.path);
            }
            while (d.next < d.path.Count)
            {
                Vector3 w = d.path[d.next]; w.y = p.y;
                float gap = (w - p).magnitude;
                if (gap > 0.05f)
                {
                    // 照算好的路走；稍微擦到轉角就順著邊滑過去。只有真的推不動才改用「沿邊繞」
                    float go = Mathf.Min(step, gap);
                    if (d.side == 0)
                    {
                        Vector3 q = p + (w - p) / gap * go;
                        if (!Free(q)) q = PushOut(q);
                        if ((w - q).magnitude < gap - go * 0.2f) return q;
                    }
                    return LocalStep(p, w, step, d);
                }
                d.next++;
                d.side = 0;
            }
            Vector3 left = dest - p; left.y = 0f;
            if (left.magnitude <= step) d.planned = false;  // 到了，下次重新算
            return LocalStep(p, dest, step, d);
        }

        /// <summary>只看眼前的一步：前面擋住就選比較近的一邊滑過去</summary>
        static Vector3 LocalStep(Vector3 p, Vector3 dest, float step, Detour d)
        {
            Vector3 to = dest - p; to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.0001f) return p;
            Vector3 dir = to / dist;
            step = Mathf.Min(step, dist);

            if (d.side != 0)
            {
                Vector3 moved = dest - d.dest; moved.y = 0f;
                if (moved.sqrMagnitude > 2.25f || ClearAhead(p, dir, dist)) d.side = 0;   // 換目的地，或已經繞過去了
            }
            if (d.side == 0)
            {
                Vector3 straight = p + dir * step;
                if (Free(straight)) return straight;
                d.side = Cost(p, dest, 1) <= Cost(p, dest, -1) ? 1 : -1;
                d.dest = dest;
            }
            Slide(p, dir, step, d.side, out var next);
            return next;
        }

        // ───────────────────────── 尋路（A*，每格 0.4 公尺） ─────────────────────────

        const float Cell = 0.4f;
        static int gridN;
        static bool[] wall;
        static float[] cost;
        static int[] from, stamp, done;
        static int run;

        static Vector3 CellPos(int i)
        {
            return new Vector3((i % gridN) * Cell - WorldBuilder.MapHalf, 0f, (i / gridN) * Cell - WorldBuilder.MapHalf);
        }

        static void BuildGrid()
        {
            gridN = Mathf.FloorToInt(WorldBuilder.MapHalf * 2f / Cell) + 1;
            int n = gridN * gridN;
            wall = new bool[n]; cost = new float[n]; from = new int[n]; stamp = new int[n]; done = new int[n];
            run = 0;
            for (int i = 0; i < n; i++) wall[i] = Blocked(CellPos(i), Margin + 0.02f);
        }

        /// <summary>兩點之間整條直線都走得過去</summary>
        static bool LineFree(Vector3 a, Vector3 b)
        {
            Vector3 to = b - a; to.y = 0f;
            float len = to.magnitude;
            if (len < 0.001f) return Free(a);
            Vector3 dir = to / len;
            for (float t = 0.1f; t < len; t += 0.1f) if (!Free(a + dir * t)) return false;
            return Free(b);
        }

        /// <summary>離這個點最近、而且直線走得到的空格；找不到就用最近的空格</summary>
        static int NearestCell(Vector3 p)
        {
            int cx = Mathf.RoundToInt((p.x + WorldBuilder.MapHalf) / Cell), cz = Mathf.RoundToInt((p.z + WorldBuilder.MapHalf) / Cell);
            int best = -1, bestAny = -1;
            float bd = float.MaxValue, bdAny = float.MaxValue;
            for (int dz = -4; dz <= 4; dz++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= gridN || z >= gridN || wall[z * gridN + x]) continue;
                    Vector3 q = CellPos(z * gridN + x) - p; q.y = 0f;
                    float d = q.sqrMagnitude;
                    if (d < bdAny) { bdAny = d; bestAny = z * gridN + x; }
                    if (d < bd && LineFree(p, CellPos(z * gridN + x))) { bd = d; best = z * gridN + x; }
                }
            return best >= 0 ? best : bestAny;
        }

        // 最小堆積：依預估總距離取出下一格
        static readonly List<int> heap = new List<int>();
        static readonly List<float> heapKey = new List<float>();

        static void HeapPush(int node, float key)
        {
            heap.Add(node); heapKey.Add(key);
            int i = heap.Count - 1;
            while (i > 0)
            {
                int up = (i - 1) / 2;
                if (heapKey[up] <= heapKey[i]) break;
                HeapSwap(i, up); i = up;
            }
        }

        static int HeapPop()
        {
            int top = heap[0], last = heap.Count - 1;
            HeapSwap(0, last);
            heap.RemoveAt(last); heapKey.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < heap.Count && heapKey[l] < heapKey[m]) m = l;
                if (r < heap.Count && heapKey[r] < heapKey[m]) m = r;
                if (m == i) break;
                HeapSwap(i, m); i = m;
            }
            return top;
        }

        static void HeapSwap(int a, int b)
        {
            int n = heap[a]; heap[a] = heap[b]; heap[b] = n;
            float k = heapKey[a]; heapKey[a] = heapKey[b]; heapKey[b] = k;
        }

        static float Guess(int a, int b)
        {
            int dx = Mathf.Abs(a % gridN - b % gridN), dz = Mathf.Abs(a / gridN - b / gridN);
            return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
        }

        /// <summary>算出從 a 到 b 的轉彎點。完全到不了時，走到離目的地最近的地方</summary>
        static void FindPath(Vector3 a, Vector3 b, int maxNodes, List<Vector3> result)
        {
            if (dirty) Rebuild();
            int start = NearestCell(a), goal = NearestCell(b);
            if (start < 0 || goal < 0) return;

            run++;
            heap.Clear(); heapKey.Clear();
            cost[start] = 0f; from[start] = -1; stamp[start] = run;
            HeapPush(start, Guess(start, goal));
            int closest = start, count = 0;
            float closestD = Guess(start, goal);
            while (heap.Count > 0 && count < maxNodes)
            {
                int cur = HeapPop();
                if (done[cur] == run) continue;
                done[cur] = run;
                count++;
                float left = Guess(cur, goal);
                if (left < closestD) { closestD = left; closest = cur; }
                if (cur == goal) break;
                int cx = cur % gridN, cz = cur / gridN;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= gridN || z >= gridN) continue;
                        int nb = z * gridN + x;
                        if (wall[nb] || done[nb] == run) continue;
                        if (dx != 0 && dz != 0 && (wall[cz * gridN + x] || wall[z * gridN + cx])) continue;   // 不斜切轉角
                        float c = cost[cur] + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                        if (stamp[nb] == run && c >= cost[nb]) continue;
                        stamp[nb] = run; cost[nb] = c; from[nb] = cur;
                        HeapPush(nb, c + Guess(nb, goal));
                    }
            }

            var cells = new List<Vector3>();
            for (int i = closest; i >= 0; i = from[i]) cells.Add(CellPos(i));
            cells.Reverse();
            if (closest == goal) cells.Add(new Vector3(b.x, 0f, b.z));

            // 拉直：看得到下一個點就跳過中間的格子，只留下轉彎點
            Vector3 anchor = new Vector3(a.x, 0f, a.z);
            for (int i = 0; i < cells.Count; i++)
            {
                if (i + 1 < cells.Count && LineFree(anchor, cells[i + 1])) continue;
                result.Add(cells[i]);
                anchor = cells[i];
            }
        }
    }
}
