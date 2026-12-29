using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 1 章的地圖（第 24 批）：不再是一條直路，而是可以自由走的整張地圖——
    /// 起點 → 風車村 → 斷柱遺跡、花叢迷宮、蘑菇林（三個地方順序自由）→ 風車讓沉在河底的橋升起來 → 國王的花園 → 魔王場。
    /// 走得到的範圍由很多個圓和走道拼成，邊界種樹叢、石頭。只有第一次的普通主線用這張；困難、極限、討伐用原本的路線。
    /// </summary>
    public static class ChapterMap
    {
        /// <summary>現在這張地圖是不是第 1 章的新地圖（蓋世界之前決定，整張地圖存在的期間都不變）</summary>
        public static bool On { get; private set; }
        public static bool BridgeUp, ArenaOpen;      // 橋升起來了、魔王場打開了

        public const float RiverX = 14.5f, RiverHalf = 3.2f;
        public static readonly Vector3 Start = new Vector3(-48f, 0f, -30f), Village = new Vector3(-30f, 0f, -2f), Ruins = new Vector3(-36f, 0f, 36f),
            Maze = new Vector3(-6f, 0f, -34f), Nest = new Vector3(0f, 0f, 34f), Garden = new Vector3(23.5f, 0f, 9f), Camp = new Vector3(24.5f, 0f, -6f), Pond = new Vector3(-18f, 0f, 36f);

        public static void Decide()
        {
            On = MapRegistry.Current != null && MapRegistry.Current.stage == 1 && StageManager.Diff == 0 && !StageManager.Hunt && !StageStory.Off;
            BridgeUp = ArenaOpen = false;
        }

        /// <summary>一塊走得到的地方：線段兩端畫圓連起來（兩端一樣 = 圓形）</summary>
        struct Area
        {
            public float x0, z0, x1, z1, r;
            public int gate;                 // 1 = 橋升起來以後、2 = 魔王場打開以後
            public Area(float x0, float z0, float x1, float z1, float r, int gate = 0) { this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; this.r = r; this.gate = gate; }
            public Vector2 Near(float x, float z)
            {
                float dx = x1 - x0, dz = z1 - z0, l = dx * dx + dz * dz, t = l < 0.001f ? 0f : Mathf.Clamp01(((x - x0) * dx + (z - z0) * dz) / l);
                return new Vector2(x0 + dx * t, z0 + dz * t);
            }
            public float Dist(float x, float z) { return Vector2.Distance(Near(x, z), new Vector2(x, z)) - r; }
            public bool Open { get { return gate == 0 || (gate == 1 && BridgeUp) || (gate == 2 && ArenaOpen); } }
        }

        static readonly Area[] areas =
        {
            new Area(-48f, -30f, -48f, -30f, 6.5f),      // 起點的空地
            new Area(-48f, -30f, -40f, -20f, 3.4f), new Area(-40f, -20f, -32f, -10f, 3.4f),
            new Area(-30f, -2f, -30f, -2f, 14f),         // 風車村
            new Area(-37f, 8f, -36f, 25f, 3.4f),         // 往北：斷柱遺跡
            new Area(-36f, 36f, -36f, 36f, 12.5f),
            new Area(-18f, -2f, -8f, 0f, 3.6f),          // 往東：河邊的草地
            new Area(-2f, 0f, -2f, 0f, 9f),
            new Area(-2f, 8f, 0f, 23f, 3.2f),            // 往北：蘑菇林
            new Area(0f, 34f, 0f, 34f, 12.5f),
            new Area(-2f, -8f, -5f, -20f, 3.2f),         // 往南：花叢迷宮
            new Area(-6f, -34f, -6f, -34f, 15f),
            new Area(4f, 0f, 7.8f, 0f, 2.6f),            // 橋頭
            new Area(7.8f, 0f, 20f, 0f, 2.1f, 1),          // 橋
            new Area(23.7f, -13f, 23.7f, 13f, 5.6f, 1),  // 國王的花園、營火
            new Area(28f, 0f, 33f, 0f, 6f, 2),
            new Area(43f, -8f, 43f, 8f, 13f, 2),         // 魔王場
        };

        // 泥土小路：起點、終點、半寬
        static readonly float[,] paths =
        {
            { -54f, -34f, -48f, -30f, 1.6f }, { -48f, -30f, -40f, -20f, 1.7f }, { -40f, -20f, -32f, -9f, 1.7f }, { -32f, -9f, -30f, -2f, 2.0f }, { -31f, -1f, -27f, -1f, 4.6f },
            { -34f, 0f, -37f, 8f, 1.6f }, { -37f, 8f, -36f, 27f, 1.6f }, { -26f, -2f, -8f, 0f, 1.8f }, { -8f, 0f, 10f, 0f, 1.8f }, { -2f, 0f, -2f, 8f, 1.4f }, { -2f, 8f, 0f, 27f, 1.4f },
            { -2f, 0f, -2f, -8f, 1.4f }, { -2f, -8f, -5f, -22f, 1.4f }, { 19f, 0f, 60f, 0f, 1.8f }, { 23.5f, -10f, 23.5f, 12f, 1.5f },
        };

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>離走得到的範圍多遠（負的 = 在裡面）。all = 還沒開放的地方也算（種樹用）</summary>
        static float Dist(float x, float z, bool all)
        {
            float best = 999f;
            foreach (var a in areas) if (all || a.Open) best = Mathf.Min(best, a.Dist(x, z));
            return best;
        }

        public static bool Inside(float x, float z, float margin) { return Dist(x, z, true) < margin; }
        public static bool InRiver(float x, float margin) { return Mathf.Abs(x - RiverX) < RiverHalf + margin; }

        /// <summary>這裡種樹會不會擋到北邊的路（鏡頭從南邊看過去，樹很高）</summary>
        public static bool Hides(float x, float z)
        {
            for (float d = 3f; d <= 9f; d += 1.5f) if (Inside(x, z + d, 0.5f)) return true;
            return false;
        }

        /// <summary>走到範圍外面就拉回邊上</summary>
        public static Vector3 Keep(Vector3 p)
        {
            float best = 999f; Area near = areas[0];
            foreach (var a in areas)
            {
                if (!a.Open) continue;
                float d = a.Dist(p.x, p.z);
                if (d < best) { best = d; near = a; }
            }
            if (best <= 0f) return p;
            Vector2 c = near.Near(p.x, p.z), dir = (new Vector2(p.x, p.z) - c).normalized * near.r;
            return new Vector3(c.x + dir.x, p.y, c.y + dir.y);
        }

        public static float Path(float x, float z)
        {
            float edge = (Mathf.PerlinNoise(x * 0.45f + 50f, z * 0.45f + 50f) - 0.5f) * 1.1f, best = 0f;
            for (int i = 0; i < paths.GetLength(0); i++)
            {
                float dx = paths[i, 2] - paths[i, 0], dz = paths[i, 3] - paths[i, 1], t = Mathf.Clamp01(((x - paths[i, 0]) * dx + (z - paths[i, 1]) * dz) / (dx * dx + dz * dz));
                float d = Mathf.Sqrt((x - paths[i, 0] - dx * t) * (x - paths[i, 0] - dx * t) + (z - paths[i, 1] - dz * t) * (z - paths[i, 1] - dz * t)), h = paths[i, 4];
                best = Mathf.Max(best, 1f - SS(h - 0.7f, h + 0.6f, d + edge));
            }
            return best;
        }

        /// <summary>遺跡的舊石板（1 = 石板），n = 邊緣的不規則</summary>
        public static float Paved(float x, float z, float n)
        {
            float d = Mathf.Sqrt((x - Ruins.x) * (x - Ruins.x) + (z - Ruins.z) * (z - Ruins.z));
            return 1f - SS(8.2f, 9.2f, d + (n - 0.5f) * 3.4f);
        }

        /// <summary>地面要挖空的地方：河</summary>
        public static List<Rect> Holes()
        {
            var l = new List<Rect>();
            if (On) l.Add(new Rect(RiverX - RiverHalf, -EnvironmentArt.GroundHalf, RiverHalf * 2f, EnvironmentArt.GroundHalf + 60f));
            return l;
        }

        // ───────────────────────── 佈置 ─────────────────────────

        static TownFader fader;

        /// <summary>放一個模型（高 h 公尺），登記擋住人時變淡；block &gt; 0 = 擋路的半徑</summary>
        public static GameObject Put(string name, Transform root, float x, float z, float yaw, float h, float block = 0f, float y = 0f)
        {
            var go = MeshyProps.Spawn(name, root, new Vector3(x, y, z), yaw, new Vector3(0f, h, 0f), false);
            if (go == null) return null;
            if (fader != null) fader.Add(go);
            if (block > 0f) Obstacles.AddCircle(x, z, block);
            return go;
        }

        public static void Build(Transform root)
        {
            fader = root.gameObject.AddComponent<TownFader>();
            River(root);
            Border(root);

            // ── 風車村 ──
            var mill = Put("windmill", root, -24.5f, 8.8f, 180f, 14.4f, 3.9f);
            Rooms.AddHouse(mill);   // 門可以進去（第 27 批）
            if (mill != null) MillBlades.Attach(mill);
            Rooms.AddHouse(Put("house_a", root, -42f, 6.4f, 155f, 11.0f)); Obstacles.AddBox(-42f, 6.4f, 155f, 3.0f, 2.7f);   // 第 33 批：門比人高
            Rooms.AddHouse(Put("house_b", root, -42.4f, -8.1f, 120f, 11.6f)); Obstacles.AddBox(-42.4f, -8.1f, 120f, 3.2f, 3.2f);
            Put("well", root, -37.5f, -3f, 180f, 3.0f, 1.3f);
            Put("cart", root, -19.8f, -9f, 205f, 1.9f, 1.4f);
            Put("barrel", root, -20.2f, 4.2f, 0f, 1.25f, 0.5f); Put("barrel", root, -19.2f, 3.2f, 40f, 1.15f, 0.5f);
            Put("crate", root, -28.6f, 7.4f, 20f, 1.1f, 0.6f);
            Put("lamp", root, -33.8f, 3.4f, 0f, 3.4f, 0.25f); Put("lamp", root, -22f, -4.6f, 0f, 3.4f, 0.25f);
            Put("flowerbed", root, -28.9f, 4.6f, 0f, 0.8f, 0.8f); Put("flowerbed", root, -20f, 7.0f, 60f, 0.8f, 0.8f);
            Put("tree_oak", root, -21.6f, -14.4f, 30f, 7.2f, 0.9f);

            // ── 橋頭：守橋人的燈 ──
            Put("lamp", root, 8.6f, 4.0f, 0f, 3.4f, 0.25f);
            Put("rowboat", root, 9.8f, -5.6f, 70f, 1.0f, 1.2f);

            // ── 遺跡：一圈斷掉的石柱 ──
            for (int i = 0; i < 9; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 9f + 0.35f, x = Ruins.x + Mathf.Cos(a) * 10.4f, z = Ruins.z + Mathf.Sin(a) * 10.4f;
                if (z < 28f && Mathf.Abs(x + 36f) < 4f) continue;      // 入口
                ChapterProps.Pillar(root, new Vector3(x, 0f, z), 2.0f + (i * 7 % 5) * 0.5f, i * 47f, i);
                Obstacles.AddCircle(x, z, 0.75f);
            }
            Put("rock_outcrop", root, -45.6f, 42.8f, 40f, 2.0f, 1.5f);

            // ── 花叢迷宮：兩圈花籬笆，缺口錯開 ──
            Hedge(root, 11f, 90f, 205f, 330f);
            Hedge(root, 5.6f, 270f, 20f, -999f);

            // ── 蘑菇林 ──
            float[,] mush = { { -9.5f, 38f, 4.6f }, { -8.8f, 31.5f, 3.2f }, { 8.2f, 37.5f, 4.6f }, { 8.2f, 29.4f, 2.8f }, { -5.6f, 44.2f, 3.8f }, { 6.0f, 44.0f, 4.2f }, { -5.2f, 27.0f, 1.9f }, { 5.0f, 25.6f, 1.6f } };
            for (int i = 0; i < mush.GetLength(0); i++) Put("mushroom", root, mush[i, 0], mush[i, 1], i * 67f, mush[i, 2], mush[i, 2] * 0.30f);

            // ── 國王的花園、營火 ──
            Put("flowerbed", root, 20f, 14.4f, 0f, 0.8f, 0.8f); Put("flowerbed", root, 27.2f, 14.4f, 0f, 0.8f, 0.8f); Put("fountain", root, 23.6f, 10.2f, 0f, 2.6f, 1.7f);
            Put("log_bench", root, 26.8f, -8.6f, 235f, 0.8f, 0.7f); Put("log_bench", root, 21.6f, -8.2f, 130f, 0.8f, 0.7f);
        }

        static void Hedge(Transform root, float r, float g0, float g1, float g2)
        {
            int n = Mathf.RoundToInt(2f * Mathf.PI * r / 1.75f);
            for (int i = 0; i < n; i++)
            {
                float deg = i * 360f / n, gap = 2.0f / r * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, g0)) < gap || Mathf.Abs(Mathf.DeltaAngle(deg, g1)) < gap || (g2 > -900f && Mathf.Abs(Mathf.DeltaAngle(deg, g2)) < gap)) continue;
                float a = deg * Mathf.Deg2Rad, x = Maze.x + Mathf.Cos(a) * r, z = Maze.z + Mathf.Sin(a) * r;
                bool bloom = i % 4 == 1;
                Put(bloom ? "flowerbed" : "bush", root, x, z, i * 73f, bloom ? 1.15f : 1.75f + (i % 3) * 0.2f);
                Obstacles.AddCircle(x, z, 0.95f);
            }
        }

        /// <summary>沿著走得到的範圍外圍種一排樹叢、石頭、樹：南邊（靠鏡頭）只放矮的，才不會擋住畫面</summary>
        static void Border(Transform root)
        {
            var rng = new System.Random(2424);
            var put = new List<Vector3>();
            foreach (var a in areas)
            {
                float len = Vector2.Distance(new Vector2(a.x0, a.z0), new Vector2(a.x1, a.z1)), ang = Mathf.Atan2(a.z1 - a.z0, a.x1 - a.x0);
                float around = 2f * Mathf.PI * a.r, total = around + 2f * len;
                for (float s = 0f; s < total; s += 2.3f)
                {
                    float ux, uz, cx, cz, q = s;      // 沿著外框走一圈：右半圓 → 上邊 → 左半圓 → 下邊
                    if (q < around * 0.5f) { float w = ang - Mathf.PI * 0.5f + q / a.r; ux = Mathf.Cos(w); uz = Mathf.Sin(w); cx = a.x1; cz = a.z1; }
                    else if ((q -= around * 0.5f) < len) { ux = -Mathf.Sin(ang); uz = Mathf.Cos(ang); float k = q / Mathf.Max(0.001f, len); cx = Mathf.Lerp(a.x1, a.x0, k); cz = Mathf.Lerp(a.z1, a.z0, k); }
                    else if ((q -= len) < around * 0.5f) { float w = ang + Mathf.PI * 0.5f + q / a.r; ux = Mathf.Cos(w); uz = Mathf.Sin(w); cx = a.x0; cz = a.z0; }
                    else { q -= around * 0.5f; ux = Mathf.Sin(ang); uz = -Mathf.Cos(ang); float k = q / Mathf.Max(0.001f, len); cx = Mathf.Lerp(a.x0, a.x1, k); cz = Mathf.Lerp(a.z0, a.z1, k); }
                    float roll = (float)rng.NextDouble(), size = (float)rng.NextDouble(), off = a.r + 1.3f + size * 0.7f, x = cx + ux * off, z = cz + uz * off, yaw = size * 360f;
                    bool tree = uz > -0.25f && roll < 0.36f && !Hides(x, z);
                    if (Mathf.Abs(x) > 56f || Mathf.Abs(z) > 56f || Dist(x, z, true) < (tree ? 1.5f : 1.15f) || InRiver(x, 1.1f)) continue;
                    if (x > 28f && x < 34f && Mathf.Abs(z) < 8f) continue;   // 往魔王場的路口
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(Pond.x, Pond.z)) < EnvironmentArt.PondRadius + 0.8f) continue;
                    if (new Vector2(x + 24.5f, z - 8.5f).magnitude < 5.4f || new Vector2(x + 41.5f, z - 5f).magnitude < 5f || new Vector2(x + 43f, z + 9.5f).magnitude < 4.6f) continue;   // 風車、房子
                    if (new Vector2(x - ChapterOne.KeeperAt.x, z - ChapterOne.KeeperAt.z).magnitude < 3.6f) continue;   // 守橋人的椅子
                    bool near = false;
                    foreach (var o in put) if (new Vector2(o.x - x, o.z - z).magnitude < (tree || o.y > 0f ? 2.4f : 1.7f)) { near = true; break; }
                    if (near) continue;
                    put.Add(new Vector3(x, tree ? 1f : 0f, z));
                    bool wood = a.x0 > -20f && z > 20f;       // 蘑菇林旁邊多長香菇
                    if (tree) { string n = roll < 0.10f ? "tree_oak" : roll < 0.20f ? "tree_birch" : "pine_bushy"; Put(n, root, x, z, yaw, 5.6f + size * 2.4f); }
                    else if (wood && roll < 0.6f) Put("mushroom", root, x, z, yaw, 1.2f + size * 1.6f);
                    else if (roll < 0.74f) Put("bush", root, x, z, yaw, 1.3f + size * 0.7f);
                    else if (roll < 0.90f) Put("rock_boulder", root, x, z, yaw, 0.9f + size * 0.7f);
                    else Put("rock_cluster", root, x, z, yaw, 0.8f + size * 0.5f);
                    Obstacles.AddCircle(x, z, tree ? 0.8f : 0.65f);
                }
            }
        }

        static void River(Transform root)
        {
            var wm = EnvironmentArt.WaterMaterial("River", new Color(0.24f, 0.50f, 0.52f), new Color(0.10f, 0.30f, 0.38f), 0f, Vector3.zero, 1000f, 0f, 1f, 0.1f, 0.6f);
            var water = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(RiverX, -0.62f, -6f), new Vector3(RiverHalf * 2f, 0.02f, 132f), new Color(0.16f, 0.34f, 0.38f));
            if (wm != null) { wm.SetColor("_SkyTop", new Color(0.30f, 0.44f, 0.50f)); wm.SetColor("_SkyHorizon", new Color(0.48f, 0.52f, 0.48f)); water.GetComponent<Renderer>().sharedMaterial = wm; }
            var rng = new System.Random(77);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = RiverX + side * RiverHalf;
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x + side * 0.15f, -0.52f, -6f), new Vector3(0.3f, 1.0f, 132f), new Color(0.34f, 0.30f, 0.24f));   // 地面下的土壁
                for (float z = -52f; z < 57f; z += 1.9f + (float)rng.NextDouble() * 1.5f)     // 岸邊的石頭和草叢，蓋住直直的水邊
                {
                    if (Mathf.Abs(z) < 4.2f) continue;
                    float k = (float)rng.NextDouble(), px = x + side * (0.15f + k * 0.5f);
                    if (k < 0.55f) Put("rock_cluster", root, px, z, k * 640f, 0.55f + k * 0.5f, 0f, -0.18f);
                    else if (k < 0.8f) Put("rock_boulder", root, px, z, k * 640f, 0.8f + k * 0.4f, 0f, -0.25f);
                    else Put("bush", root, px + side * 0.5f, z, k * 640f, 1.0f, 0f, -0.1f);
                }
            }
            Obstacles.AddBox(RiverX, -31f, 0f, RiverHalf + 0.4f, 28.4f);   // 橋以外的地方過不去
            Obstacles.AddBox(RiverX, 31f, 0f, RiverHalf + 0.4f, 28.4f);
        }
    }
}
