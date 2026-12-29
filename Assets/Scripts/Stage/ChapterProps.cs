using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 1 章可以按 F 的地方（人、線索、機關）：hint = 畫面上的提示，use = 按下去做什麼，can = 現在能不能用</summary>
    public class ChapterSpot : MonoBehaviour
    {
        public string hint;
        public Action use;
        public Func<bool> can;
        NpcShop npc;

        public static ChapterSpot Create(Transform parent, Vector3 pos, string name, string hint, Action use, Func<bool> can = null)
        {
            var go = new GameObject("Spot_" + hint);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var s = go.AddComponent<ChapterSpot>();
            s.hint = hint; s.use = use; s.can = can;
            s.npc = go.AddComponent<NpcShop>();
            s.npc.npcId = "chapter"; s.npc.npcName = name; s.npc.kind = NpcKind.Story;
            s.npc.enabled = can == null || can();
            return s;
        }

        void Update() { if (can != null) { bool on = can(); if (npc.enabled != on) npc.enabled = on; } }
    }

    /// <summary>第 1 章的小東西：碎牆、齒輪、紙星星、木碗、鈴鐺</summary>
    public static class ChapterProps
    {
        static readonly Color Gold = new Color(1f, 0.80f, 0.32f), Iron = new Color(0.62f, 0.50f, 0.36f), Wood = new Color(0.50f, 0.33f, 0.19f);

        /// <summary>遺跡的立石：長了青苔的大石頭拉高、立起來，每一根高矮、歪的方向都不一樣</summary>
        public static void Pillar(Transform root, Vector3 pos, float h, float yaw, int i)
        {
            var go = ChapterMap.Put("rock_boulder", root, pos.x, pos.z, yaw, h, 0f, -0.15f);
            if (go == null) return;
            float wide = 1.45f / h;      // 不管多高，都差不多一樣粗
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(wide, 1f, wide * 0.8f));
            go.transform.rotation = Quaternion.Euler((i * 5 % 4 - 1.5f) * 3.5f, yaw, (i * 3 % 4 - 1.5f) * 4.5f);
        }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        /// <summary>從中心往外、每個角度的半徑照 r 給的扁平形狀（星星、齒輪），中間厚、邊緣薄</summary>
        static Mesh Disc(string name, int seg, float mid, float rim, Func<int, float> r)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg, b = (i + 1) * Mathf.PI * 2f / seg, ra = r(i), rb = r((i + 1) % seg);
                Vector3 A = new Vector3(Mathf.Sin(a) * ra, Mathf.Cos(a) * ra, 0f), B = new Vector3(Mathf.Sin(b) * rb, Mathf.Cos(b) * rb, 0f), M = new Vector3(0f, 0f, mid), R = new Vector3(0f, 0f, rim);
                Tri(v, tri, -M, A - R, B - R); Tri(v, tri, M, B + R, A + R);
                Tri(v, tri, A - R, A + R, B + R); Tri(v, tri, A - R, B + R, B - R);
            }
            m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return meshes[name] = m;
        }

        static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c) { t.Add(v.Count); t.Add(v.Count + 1); t.Add(v.Count + 2); v.Add(a); v.Add(b); v.Add(c); }

        static GameObject Make(string name, Transform parent, Mesh mesh, Color c, bool shiny)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = shiny ? DropLook.Shiny(c) : WorldBuilder.GetMaterial(c);
            return go;
        }

        public static GameObject Star(Transform parent, float size)
        {
            var go = Make("PaperStar", parent, Disc("paper_star", 10, 0.16f, 0.02f, i => i % 2 == 0 ? 1f : 0.46f), Gold, true);
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        public static GameObject Gear(Transform parent, float size)
        {
            var go = Make("Gear", parent, Disc("mill_gear", 48, 0.10f, 0.13f, i => i % 6 < 3 ? 1f : 0.76f), Iron, true);
            var hub = Make("Hub", go.transform, DropLook.Lathe("gear_hub", 16, false, 0f, -0.24f, 0.26f, -0.22f, 0.30f, -0.12f, 0.30f, 0.12f, 0.26f, 0.22f, 0f, 0.24f), Gold, true);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        public static GameObject Bowl(Transform parent, Vector3 at, float size, Color c)
        {
            var go = Make("Bowl", parent, DropLook.Lathe("wood_bowl", 20, false, 0f, 0f, 0.34f, 0f, 0.38f, 0.05f, 0.72f, 0.30f, 0.98f, 0.62f, 1f, 0.68f, 0.92f, 0.66f, 0.66f, 0.34f, 0.30f, 0.14f, 0f, 0.12f), c, false);
            go.transform.localPosition = at; go.transform.localScale = Vector3.one * size;
            return go;
        }

        public static GameObject Bread(Transform parent, Vector3 at, float size)
        {
            var go = Make("Bread", parent, DropLook.Lathe("round_bread", 20, false, 0f, 0f, 0.80f, 0.02f, 1f, 0.22f, 0.92f, 0.46f, 0.62f, 0.66f, 0.25f, 0.74f, 0f, 0.74f), new Color(0.86f, 0.60f, 0.30f), false);
            go.transform.localPosition = at; go.transform.localScale = Vector3.one * size;
            return go;
        }

        /// <summary>掛在彎樹枝上的鈴鐺；回傳會搖的那一段</summary>
        public static Transform Bell(Transform parent, Vector3 at, float yaw)
        {
            var g = new GameObject("Bell").transform;
            g.SetParent(parent, false);
            g.position = at; g.rotation = Quaternion.Euler(0f, yaw, 0f);
            Make("Branch", g, DropLook.Horn("bell_branch", 10, 3.6f, 0.13f, 0.05f, 100f), Wood, false);
            var sway = new GameObject("Sway").transform;
            sway.SetParent(g, false);
            sway.localPosition = new Vector3(1.55f, 2.18f, 0f);
            Make("Rope", sway, DropLook.Horn("bell_rope", 6, 0.42f, 0.018f, 0.018f, 0f), new Color(0.75f, 0.66f, 0.48f), false).transform.localPosition = new Vector3(0f, -0.40f, 0f);
            var b = Make("Cup", sway, DropLook.Lathe("brass_bell", 24, false, 0.96f, 0f, 1f, 0.06f, 0.78f, 0.30f, 0.62f, 0.62f, 0.56f, 0.92f, 0.36f, 1.14f, 0.12f, 1.20f, 0f, 1.20f), Gold, true);
            b.transform.localPosition = new Vector3(0f, -0.88f, 0f); b.transform.localScale = Vector3.one * 0.44f;
            var c = Make("Clapper", sway, DropLook.Lathe("bell_clapper", 12, false, 0f, -0.2f, 0.18f, -0.1f, 0.18f, 0.08f, 0f, 0.2f), Iron, true);
            c.transform.localPosition = new Vector3(0f, -0.90f, 0f); c.transform.localScale = Vector3.one * 0.5f;
            return sway;
        }

        // ───────────────────────── 鈴聲（程式合成） ─────────────────────────

        static readonly Dictionary<int, AudioClip> tones = new Dictionary<int, AudioClip>();
        static readonly float[] Notes = { 523.25f, 659.25f, 587.33f, 783.99f };   // 四個鈴鐺四個音：照歌的順序敲就是一小段旋律

        public static void Ring(int i, Vector3 at)
        {
            AudioClip c;
            if (!tones.TryGetValue(i, out c) || c == null)
            {
                const int rate = 32000; int n = (int)(rate * 1.9f);
                var d = new float[n];
                float f = Notes[i % 4];
                for (int k = 0; k < n; k++)
                {
                    float u = k / (float)rate, w = 2f * Mathf.PI * f * u;
                    d[k] = 0.34f * Mathf.Min(1f, u * 400f) * (Mathf.Sin(w) * Mathf.Exp(-u * 2.6f) + 0.5f * Mathf.Sin(w * 2.01f) * Mathf.Exp(-u * 4f) + 0.28f * Mathf.Sin(w * 2.99f) * Mathf.Exp(-u * 6.5f) + 0.16f * Mathf.Sin(w * 5.4f) * Mathf.Exp(-u * 11f));
                }
                c = AudioClip.Create("bell_" + i, n, 1, rate, false);
                c.SetData(d, 0);
                tones[i] = c;
            }
            var cam = Camera.main;
            if (cam != null) AudioSource.PlayClipAtPoint(c, cam.transform.position, GameAudio.SfxVol);
        }
    }

    /// <summary>風車：把模型的扇葉從塔身拆開（不用另外做模型），Speed 是每秒轉幾度</summary>
    public class MillBlades : MonoBehaviour
    {
        public static MillBlades Now;
        public float Speed;
        Transform pivot;
        Vector3 axis = Vector3.forward;
        float now;
        public bool Ready { get { return pivot != null; } }

        public static void Attach(GameObject mill)
        {
            Now = mill.AddComponent<MillBlades>();
            Now.Split();
        }

        void Split()
        {
            var mf = GetComponentInChildren<MeshFilter>();
            if (mf == null || !mf.sharedMesh.isReadable) return;
            var src = mf.sharedMesh;
            var vs = src.vertices; var tri = src.triangles;
            // 模型座標 → 高度 1、底部中心是原點、臉朝 +z
            var to = transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var p = new Vector3[vs.Length];
            float top = 0f;
            for (int i = 0; i < p.Length; i++) { p[i] = to.MultiplyPoint3x4(vs[i]); top = Mathf.Max(top, p[i].y); }
            for (int i = 0; i < p.Length; i++) p[i] /= top;
            // 位置一樣的點當成同一個，再找出連在一起的零件
            var weld = new Dictionary<Vector3Int, int>(); var root = new int[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                var k = Vector3Int.RoundToInt(p[i] * 5000f); int o;
                if (weld.TryGetValue(k, out o)) root[i] = o; else { weld[k] = i; root[i] = i; }
            }
            Func<int, int> find = null;
            find = a => { while (root[a] != a) { root[a] = root[root[a]]; a = root[a]; } return a; };
            for (int i = 0; i < tri.Length; i += 3) { int a = find(tri[i]); root[find(tri[i + 1])] = a; root[find(tri[i + 2])] = a; }
            var box = new Dictionary<int, Bounds>();
            for (int i = 0; i < p.Length; i++) { int r = find(i); Bounds b; if (!box.TryGetValue(r, out b)) b = new Bounds(p[i], Vector3.zero); else b.Encapsulate(p[i]); box[r] = b; }
            // 扇葉 = 在塔身前面（z > 0.15）、離地夠高的零件
            var blade = new HashSet<int>();
            foreach (var kv in box) if (kv.Value.center.z > 0.15f && kv.Value.min.y > 0.24f && kv.Value.min.z > 0.10f) blade.Add(kv.Key);
            var t0 = new List<int>(); var t1 = new List<int>();
            Bounds all = new Bounds(); bool any = false; int big = -1; float most = 0f;
            for (int i = 0; i < tri.Length; i += 3)
            {
                int r = find(tri[i]); bool on = blade.Contains(r);
                (on ? t1 : t0).Add(tri[i]); (on ? t1 : t0).Add(tri[i + 1]); (on ? t1 : t0).Add(tri[i + 2]);
                if (!on) continue;
                if (!any) { all = new Bounds(p[tri[i]], Vector3.zero); any = true; }
                for (int k = 0; k < 3; k++) all.Encapsulate(p[tri[i + k]]);
                float sz = box[r].size.magnitude; if (sz > most) { most = sz; big = r; }
            }
            if (!any || big < 0) { Debug.LogWarning("[Chapter] 找不到風車的扇葉"); return; }
            // 扇葉的平面 z = a x + b y + c（最小平方法），垂直的方向就是轉軸
            double sx = 0, sy = 0, sz1 = 0, sxx = 0, sxy = 0, syy = 0, sxz = 0, syz = 0; int n = 0;
            foreach (int i in new HashSet<int>(t1)) { var q = p[i] - all.center; sx += q.x; sy += q.y; sz1 += q.z; sxx += q.x * q.x; sxy += q.x * q.y; syy += q.y * q.y; sxz += q.x * q.z; syz += q.y * q.z; n++; }
            sxx -= sx * sx / n; sxy -= sx * sy / n; syy -= sy * sy / n; sxz -= sx * sz1 / n; syz -= sy * sz1 / n;
            double det = sxx * syy - sxy * sxy;
            float A = (float)((sxz * syy - syz * sxy) / det), B = (float)((syz * sxx - sxz * sxy) / det);
            axis = new Vector3(-A, -B, 1f).normalized;

            pivot = new GameObject("Blades").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = all.center * top;
            var tower = Instantiate(src); tower.SetTriangles(t0, 0); tower.name = "mill_tower"; mf.sharedMesh = tower;
            var wing = Instantiate(src); wing.SetTriangles(t1, 0); wing.name = "mill_blades";
            var go = new GameObject("Wing");
            go.transform.SetParent(mf.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = wing;
            go.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
            go.transform.SetParent(pivot, true);
        }

        void Update()
        {
            if (pivot == null) return;
            now = Mathf.MoveTowards(now, Speed, 22f * Time.deltaTime);
            pivot.Rotate(axis, now * Time.deltaTime, Space.Self);
        }

        void OnDestroy() { if (Now == this) Now = null; }
    }

    /// <summary>遺跡的石頭：站在旁邊按 F，往你面對的方向推一格。三塊都推到發光的石板上就解開；推到死角可以敲石鐘重來</summary>
    public class StonePuzzle : MonoBehaviour
    {
        const float Cell = 2.3f;
        public static readonly Vector2Int[] Begin = { new Vector2Int(1, 1), new Vector2Int(3, 2), new Vector2Int(2, 3) }, Goal = { new Vector2Int(1, 4), new Vector2Int(4, 1), new Vector2Int(2, 0) };
        public static readonly Vector2Int[] Wall = { new Vector2Int(1, 3), new Vector2Int(3, 1) };
        readonly Vector2Int[] at = new Vector2Int[3];
        readonly Transform[] stone = new Transform[3];
        readonly ParticleSystem[] glow = new ParticleSystem[3];
        Vector3 origin;
        Action done;
        float move = -1f; int moving; Vector3 from, to;
        public bool Solved { get; private set; }

        public static StonePuzzle Create(Transform root, Vector3 center, bool solved, Action done)
        {
            var go = new GameObject("StonePuzzle");
            go.transform.SetParent(root, false);
            var p = go.AddComponent<StonePuzzle>();
            p.origin = center - new Vector3(2f, 0f, 2f) * Cell; p.done = done; p.Solved = solved;
            p.Build(solved);
            return p;
        }

        public Vector3 Pos(Vector2Int c) { return origin + new Vector3(c.x * Cell, 0f, c.y * Cell); }
        public Vector2Int Cellof(int i) { return at[i]; }
        public Vector3 StoneAt(int i) { return stone[i].position; }

        void Build(bool solved)
        {
            foreach (var g in Goal)
            {
                GroundRing.Create(transform, Pos(g), 0.95f, new Color(0.55f, 0.85f, 1f), 0.16f, 0.30f);
                GroundRing.Create(transform, Pos(g), 0.55f, new Color(1f, 0.92f, 0.6f), 0.08f, 0.0f);
            }
            foreach (var w in Wall) { var q = Pos(w); ChapterProps.Pillar(transform, q, 1.5f, w.x * 60f, 1); Obstacles.AddCircle(q.x, q.z, 0.75f); }
            for (int i = 0; i < 3; i++)
            {
                at[i] = solved ? Goal[i] : Begin[i];
                var q = Pos(at[i]);
                var go = MeshyProps.Spawn("rock_boulder", transform, q, i * 80f, new Vector3(0f, 1.5f, 0f), false);
                if (go != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.material.color *= new Color(0.62f, 0.82f, 1.12f);   // 推得動的石頭帶一點藍光，跟立石分得出來
                stone[i] = go != null ? go.transform : new GameObject("Stone").transform;
                Obstacles.AddCircle(q.x, q.z, 0.85f);
                int k = i;
                var s = ChapterSpot.Create(stone[i], q, "", "推石頭", () => Push(k), () => !Solved && move < 0f);
                s.transform.localPosition = Vector3.zero;
            }
            var bell = Pos(new Vector2Int(-1, 2)) + new Vector3(-0.9f, 0f, 0f);
            ChapterProps.Bell(transform, bell, 0f); Obstacles.AddCircle(bell.x, bell.z, 0.3f);
            ChapterSpot.Create(transform, bell + new Vector3(0.9f, 0f, 0f), "", "敲鈴，石頭回到原位", ResetAll, () => !Solved && move < 0f);
        }

        /// <summary>從人站的位置把石頭往前推一格</summary>
        public void Push(int i)
        {
            var p = PlayerController.Instance;
            float best = 99f;
            for (int k = 0; k < 3; k++)      // 兩塊都在旁邊：推面對的那一塊
            {
                Vector3 e = stone[k].position - p.transform.position; e.y = 0f;
                if (e.magnitude > 3f) continue;
                float score = e.magnitude - Vector3.Dot(p.transform.forward, e.normalized) * 1.6f;
                if (score < best) { best = score; i = k; }
            }
            Vector3 d = stone[i].position - p.transform.position;
            TryPush(i, Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector2Int(d.x > 0f ? 1 : -1, 0) : new Vector2Int(0, d.z > 0f ? 1 : -1));
        }

        public bool TryPush(int i, Vector2Int dir)
        {
            if (Solved || move >= 0f) return false;
            var next = at[i] + dir;
            bool ok = next.x >= 0 && next.y >= 0 && next.x < 5 && next.y < 5 && Array.IndexOf(at, next) < 0 && Array.IndexOf(Wall, next) < 0;
            if (!ok) { GameAudio.SfxAt("hit", stone[i].position, 0.4f); SkillFx.Burst(stone[i].position + Vector3.up * 0.3f, new Color(0.7f, 0.65f, 0.55f), 5, 1.4f, 0.2f, 0.4f, 0.4f, false, false, false); return false; }
            Obstacles.RemoveCircle(Pos(at[i]).x, Pos(at[i]).z);
            from = stone[i].position; at[i] = next; to = Pos(next); moving = i; move = 0f;
            Obstacles.AddCircle(to.x, to.z, 0.85f);
            GameAudio.SfxAt("slam", from, 0.35f);
            return true;
        }

        void ResetAll()
        {
            ChapterProps.Ring(0, transform.position);
            for (int i = 0; i < 3; i++)
            {
                Obstacles.RemoveCircle(Pos(at[i]).x, Pos(at[i]).z);
                at[i] = Begin[i];
                stone[i].position = Pos(at[i]);
                Obstacles.AddCircle(stone[i].position.x, stone[i].position.z, 0.85f);
                SkillFx.Burst(stone[i].position + Vector3.up * 0.5f, new Color(0.6f, 0.85f, 1f), 10, 1.8f, 0.2f, 0.5f);
            }
        }

        void Update()
        {
            if (move >= 0f)
            {
                move = Mathf.Min(1f, move + Time.deltaTime / 0.42f);
                float k = move * move * (3f - 2f * move);
                stone[moving].position = Vector3.Lerp(from, to, k);
                stone[moving].Rotate(Vector3.up, 40f * Time.deltaTime);
                if (move >= 1f)
                {
                    move = -1f;
                    if (Array.IndexOf(Goal, at[moving]) >= 0) { GameAudio.Sfx("ready", 0.7f); SkillFx.Shockwave(to, new Color(0.55f, 0.85f, 1f), 0.3f, 2f, 0.5f); }
                    int on = 0;
                    foreach (var a in at) if (Array.IndexOf(Goal, a) >= 0) on++;
                    if (on == 3 && !Solved) { Solved = true; if (done != null) done(); }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                bool on = Array.IndexOf(Goal, at[i]) >= 0 && (move < 0f || moving != i);
                if (on && glow[i] == null) glow[i] = SkillFx.Sparkle(stone[i], new Color(0.6f, 0.88f, 1f), 0.9f, 14f, 0.2f);
                else if (!on && glow[i] != null) { Destroy(glow[i].gameObject); glow[i] = null; }
            }
        }
    }

    /// <summary>花叢迷宮的四個鈴鐺：照孩子的歌敲（燈 → 井 → 牽手的長椅 → 花）。敲錯就全部安靜下來，花叢裡會跳出東西</summary>
    public class BellPuzzle : MonoBehaviour
    {
        public static readonly string[] Names = { "燈旁邊的鈴", "井旁邊的鈴", "長椅旁邊的鈴", "花裡面的鈴" };
        static readonly Vector3[] Offset = { new Vector3(-8.4f, 0f, 1.4f), new Vector3(8.2f, 0f, -1.8f), new Vector3(1.4f, 0f, -8.6f), new Vector3(0f, 0f, 0f) };
        readonly Transform[] bell = new Transform[4];
        readonly float[] swing = new float[4];
        int next;
        Action done; Action<int> wrong;
        public bool Solved { get; private set; }

        public static Vector3 Spot(int i) { return ChapterMap.Maze + Offset[i]; }

        public static BellPuzzle Create(Transform root, bool solved, Action done, Action<int> wrong)
        {
            var go = new GameObject("BellPuzzle");
            go.transform.SetParent(root, false);
            var b = go.AddComponent<BellPuzzle>();
            b.done = done; b.wrong = wrong; b.Solved = solved;
            string[] prop = { "lamp", "well", "log_bench", "flowerbed" };
            float[] high = { 3.2f, 2.6f, 0.8f, 1.3f }, wide = { 0.3f, 1.2f, 0.9f, 1.1f };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Spot(i);
                ChapterMap.Put(prop[i], go.transform, p.x, p.z, i == 2 ? 0f : i * 40f, high[i], wide[i]);
                Vector3 at = p + new Vector3(i == 1 ? -2.0f : i == 3 ? -1.7f : -1.5f, 0f, 0.4f);
                b.bell[i] = ChapterProps.Bell(go.transform, at, 180f);
                Obstacles.AddCircle(at.x, at.z, 0.2f);
                int k = i;
                ChapterSpot.Create(go.transform, at + new Vector3(-0.8f, 0f, -0.9f), "", "敲" + Names[i], () => b.Hit(k), () => !b.Solved);
            }
            return b;
        }

        public void Hit(int i)
        {
            if (Solved) return;
            swing[i] = 1f;
            ChapterProps.Ring(i, bell[i].position);
            SkillFx.Burst(bell[i].position, new Color(1f, 0.85f, 0.45f), 8, 1.6f, 0.16f, 0.6f);
            if (i == next)
            {
                if (++next < 4) { GameUI.Whisper("鈴聲留在風裡，沒有散掉。（" + next + "／4）"); return; }
                Solved = true;
                if (done != null) done();
                return;
            }
            int was = next;
            next = i == 0 ? 1 : 0;      // 敲錯的那一下剛好是第一句，就當作重新開始
            GameUI.Whisper(next == 1 ? "歌從頭開始了。" : "鈴聲斷掉了。歌要從頭開始。");
            if (was > 0 && wrong != null) wrong(i);
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                swing[i] = Mathf.MoveTowards(swing[i], Solved ? 0.25f : 0f, Time.deltaTime * 0.45f);
                bell[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 7f + i) * (2f + 26f * swing[i]));
            }
        }
    }

    /// <summary>國王花園的四盞燈：碰一盞，它跟順時針的下一盞會一起亮或一起暗</summary>
    public class LampPuzzle : MonoBehaviour
    {
        static readonly Vector3[] At = { new Vector3(20.2f, 0f, 11.0f), new Vector3(20.6f, 0f, 4.6f), new Vector3(26.8f, 0f, 4.6f), new Vector3(27.2f, 0f, 11.0f) };
        readonly bool[] on = { true, false, true, false };
        readonly Light[] lit = new Light[4];
        readonly ParticleSystem[] spark = new ParticleSystem[4];
        Action done;
        public bool Solved { get; private set; }
        public static Vector3 Spot(int i) { return At[i]; }
        public bool On(int i) { return on[i]; }

        public static LampPuzzle Create(Transform root, bool solved, Action done)
        {
            var go = new GameObject("LampPuzzle");
            go.transform.SetParent(root, false);
            var l = go.AddComponent<LampPuzzle>();
            l.done = done; l.Solved = solved;
            for (int i = 0; i < 4; i++)
            {
                if (solved) l.on[i] = true;
                ChapterMap.Put("lamp", go.transform, At[i].x, At[i].z, i * 90f, 3.4f, 0.25f);
                var li = new GameObject("Light").AddComponent<Light>();
                li.transform.SetParent(go.transform, false);
                li.transform.position = At[i] + Vector3.up * 2.9f;
                li.type = LightType.Point; li.range = 8f; li.color = new Color(1f, 0.78f, 0.42f); li.intensity = 0f;
                l.lit[i] = li;
                int k = i;
                ChapterSpot.Create(go.transform, At[i] + new Vector3(0f, 0f, -0.8f), "", "碰一下燈", () => l.Touch(k), () => !l.Solved);
            }
            return l;
        }

        public void Touch(int i)
        {
            if (Solved) return;
            on[i] = !on[i]; on[(i + 1) % 4] = !on[(i + 1) % 4];
            GameAudio.Sfx(on[i] ? "ready" : "click", 0.7f);
            foreach (int k in new[] { i, (i + 1) % 4 }) SkillFx.Glow(At[k] + Vector3.up * 2.9f, on[k] ? new Color(1f, 0.82f, 0.45f) : new Color(0.4f, 0.45f, 0.7f), 0.4f, 2.2f, 0.45f);
            foreach (bool b in on) if (!b) return;
            Solved = true;
            if (done != null) done();
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                lit[i].intensity = Mathf.MoveTowards(lit[i].intensity, on[i] ? 2.2f : 0f, Time.deltaTime * 6f);
                if (on[i] && spark[i] == null) spark[i] = SkillFx.Sparkle(lit[i].transform, new Color(1f, 0.82f, 0.45f), 0.5f, 7f, 0.18f);
                else if (!on[i] && spark[i] != null) { Destroy(spark[i].gameObject); spark[i] = null; }
            }
        }
    }

    /// <summary>慢慢轉、上下浮的東西（紙星星、齒輪）</summary>
    public class SlowSpin : MonoBehaviour
    {
        public float speed = 50f, bob = 0.12f;
        Vector3 at; float t;
        void Start() { at = transform.position; t = at.x; }
        void Update() { t += Time.deltaTime; transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World); transform.position = at + Vector3.up * Mathf.Sin(t * 1.8f) * bob; }
    }
}
