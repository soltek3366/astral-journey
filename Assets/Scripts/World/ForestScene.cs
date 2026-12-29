using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 森林樹屋村：中央是林間空地（營火、原木長椅、路燈、大蘑菇），圍著 6 棵大樹，
    /// 每棵樹上有木平台、小屋、梯子、吊燈，相鄰的平台之間有吊橋；空地外面是很密的森林。
    /// 先用方塊拼；之後換成 Meshy 模型時位置照這裡。
    /// </summary>
    public static class ForestScene
    {
        public const string Id = "forest";
        public const int Trees = 160;                                       // 森林的樹（一般地圖 80）
        static readonly Vector3 Center = new Vector3(0f, 0f, 8f);           // 空地中心
        const float ClearingR = 24f;                                        // 空地半徑（不長樹）
        const float RingR = 18f;                                            // 大樹離空地中心多遠
        static readonly Vector3 Fire = new Vector3(-3f, 0f, 8f);            // 營火（路從空地中央偏東經過）

        // 大樹：(角度, 樹幹半徑, 平台高度)；角度從東邊逆時針算，南邊 240～300 度是路進來的方向，不放
        static readonly Vector3[] Giants =
        {
            new Vector3(0f, 1.8f, 7f), new Vector3(55f, 2.0f, 8f), new Vector3(110f, 1.7f, 6.5f),
            new Vector3(160f, 2.1f, 7.5f), new Vector3(210f, 1.8f, 6.5f), new Vector3(330f, 1.9f, 7f),
        };
        static readonly int[,] Bridges = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 4 }, { 5, 0 } };   // 吊橋連哪兩棵（南邊不連）
        const string TreehouseModel = "treehouse";   // Meshy 樹屋（Resources/Meshy/treehouse）；沒有時用方塊拼
        const float TreehouseHeight = 22.9f, Lower = 0.917f; // 第 33 批：小屋和門加高 1.3 倍，整棵從 21 變 22.9 公尺；平台、樹幹的位置不變（Lower）          // Meshy 樹屋整棵的高度（公尺）
        const float MeshyDeckY = 0.34f, MeshyDeckR = 0.25f;   // Meshy 樹屋的平台：地板高度、吊橋接點半徑（整棵高度的比例，從 FBX 頂點量的）
        static bool meshyTrees;                               // 這次建的是不是 Meshy 樹屋
        const string CampfireModel = "campfire", BenchModel = "log_bench", MushroomModel = "mushroom";   // Meshy 營火、原木長椅、大蘑菇；沒有時用方塊拼

        static readonly Color Bark = new Color(0.36f, 0.26f, 0.18f);
        static readonly Color BarkDark = new Color(0.27f, 0.19f, 0.13f);
        static readonly Color Plank = new Color(0.52f, 0.38f, 0.24f);
        static readonly Color PlankDark = new Color(0.38f, 0.27f, 0.17f);
        static readonly Color Rope = new Color(0.62f, 0.52f, 0.36f);
        static readonly Color Moss = new Color(0.30f, 0.42f, 0.26f);        // 小屋屋頂
        static readonly Color Window = new Color(1f, 0.82f, 0.45f);
        static readonly Color[] Leaves = { new Color(0.24f, 0.40f, 0.21f), new Color(0.30f, 0.47f, 0.24f), new Color(0.20f, 0.34f, 0.19f) };
        static readonly Color StoneCol = new Color(0.46f, 0.45f, 0.43f);

        /// <summary>目前的地圖是不是森林樹屋村</summary>
        public static bool Active { get { return MapRegistry.Current != null && MapRegistry.Current.scene == Id; } }

        /// <summary>在空地裡（不長樹、灌木、石頭、花）</summary>
        public static bool InClearing(float x, float z, float margin)
        {
            float dx = x - Center.x, dz = z - Center.z, r = ClearingR + margin;
            return dx * dx + dz * dz < r * r;
        }

        /// <summary>第 i 棵大樹的平台地板高度（Meshy 樹屋用量到的比例，方塊版用 Giants 的設定）</summary>
        static float DeckY(int i) { return meshyTrees ? TreehouseHeight * Lower * MeshyDeckY : Giants[i].z; }

        /// <summary>第 i 棵大樹的平台半徑（吊橋接在這裡）</summary>
        static float DeckR(int i) { return meshyTrees ? TreehouseHeight * Lower * MeshyDeckR : Giants[i].y + 3f; }

        static Vector3 GiantPos(int i)
        {
            float a = Giants[i].x * Mathf.Deg2Rad;
            return Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * RingR;
        }

        public static void Build(Transform world)
        {
            TownBuilder.Footprints.Clear();   // 這張地圖沒有房子佔地（清掉上一張地圖的）
            var root = new GameObject("Forest").transform;
            root.SetParent(world, false);
            var fader = root.gameObject.AddComponent<TownFader>();   // 樹幹、平台、小屋擋住角色時變淡

            for (int i = 0; i < Giants.Length; i++) BuildGiant(root, fader, i);
            bool meshy = meshyTrees = MeshyProps.Has(TreehouseModel);
            int bridges = 0;   // 平台重疊（太近）的那一對不放吊橋
            for (int k = 0; k < Bridges.GetLength(0); k++) if (BuildBridge(root, Bridges[k, 0], Bridges[k, 1])) bridges++;
            BuildCampfire(root);
            BuildMushrooms(root);

            // 路燈：Kenney 城鎮零件（晚上會亮）；沒有素材時只少了路燈
            int lamps = 0;
            if (TownBuilder.Prepare(Color.clear))
            {
                var list = new List<TownPiece>();
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    list.Add(new TownPiece("lantern", Fire.x + Mathf.Cos(a) * 9f, 0, Fire.z + Mathf.Sin(a) * 9f, 0, 2.6));
                }
                lamps = list.Count;
                TownLights.Create(TownBuilder.SpawnAll(world, "ForestLamps", list));
            }
            Debug.Log("[Forest] 建好森林樹屋村：" + Giants.Length + " 棵大樹" + (meshy ? "（Meshy 樹屋）" : "") + "、" + bridges + " 座吊橋、" + lamps + " 盞路燈");
        }

        // ───────── 大樹 ─────────

        static void BuildGiant(Transform root, TownFader fader, int i)
        {
            Vector3 t = GiantPos(i);
            float r = Giants[i].y, p = Giants[i].z, R = r + 3f;   // 樹幹半徑、平台高度、平台半徑
            Vector3 toC = Center - t; toC.y = 0f; toC.Normalize();
            float face = Mathf.Atan2(toC.x, toC.z) * Mathf.Rad2Deg;   // 小屋正面朝空地中心

            // Meshy 樹屋（樹幹、樹根、平台、小屋、梯子、樹冠都在模型裡）：高 21 公尺，正面（門）朝空地中心
            var model = MeshyProps.Spawn(TreehouseModel, root, t, face, new Vector3(0f, TreehouseHeight, 0f), false);
            if (model != null)
            {
                fader.Add(model);                                // 擋住角色時變淡
                TreehouseObstacle(t, face, TreehouseHeight * Lower);     // 樹幹和往外長的樹根、梯子
                Rooms.AddHouse(model);                           // 爬梯子進樹屋（第 27 批）
                var glow = new GameObject("TreeLamp");           // 模型裡的吊燈不會發光，在平台前下方另外放點光源
                glow.transform.SetParent(root, false);
                glow.transform.position = t + toC * (r + 2f) + Vector3.up * (TreehouseHeight * 0.35f);
                glow.AddComponent<ForestGlow>().range = 9f;
                return;
            }

            // 樹幹＋樹根（擋住角色時變淡）
            var trunk = new GameObject("Trunk").transform;
            trunk.SetParent(root, false);
            Fadeable(PrimitiveType.Cylinder, trunk, t + Vector3.up * 9f, new Vector3(r * 2f, 9f, r * 2f), Bark, Quaternion.identity);
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 20f + i * 17f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Fadeable(PrimitiveType.Sphere, trunk, t + d * r * 0.9f + Vector3.up * 0.3f, new Vector3(r * 1.1f, 1.2f, r * 1.1f), BarkDark, Quaternion.identity);
            }
            fader.Add(trunk.gameObject);
            Obstacles.AddCircle(t.x, t.z, r + 0.3f);

            // 平台、斜撐、欄杆、小屋（擋住角色時變淡）
            var deck = new GameObject("Deck").transform;
            deck.SetParent(root, false);
            Fadeable(PrimitiveType.Cylinder, deck, t + Vector3.up * p, new Vector3(R * 2f, 0.12f, R * 2f), Plank, Quaternion.identity);
            Fadeable(PrimitiveType.Cylinder, deck, t + Vector3.up * (p - 0.2f), new Vector3(R * 2f - 0.3f, 0.1f, R * 2f - 0.3f), PlankDark, Quaternion.identity);
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Stick(deck, t + d * r + Vector3.up * (p - 2.6f), t + d * (R - 0.4f) + Vector3.up * (p - 0.2f), 0.22f, PlankDark, true);
            }
            const int posts = 10;
            for (int k = 0; k < posts; k++)
            {
                float a0 = k * Mathf.PI * 2f / posts, a1 = (k + 1) * Mathf.PI * 2f / posts;
                var q0 = t + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (R - 0.15f);
                var q1 = t + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (R - 0.15f);
                Fadeable(PrimitiveType.Cube, deck, q0 + Vector3.up * (p + 0.55f), new Vector3(0.14f, 1.0f, 0.14f), PlankDark, Quaternion.identity);
                Stick(deck, q0 + Vector3.up * (p + 0.95f), q1 + Vector3.up * (p + 0.95f), 0.08f, Plank, true);
            }
            BuildHut(deck, t + toC * (r + 1.5f) + Vector3.up * (p + 0.06f), face);
            fader.Add(deck.gameObject);

            // 梯子：從地面斜靠到平台邊（偏離小屋門口 35 度），梯腳擋路
            float la = (Mathf.Atan2(toC.z, toC.x) * Mathf.Rad2Deg - 35f) * Mathf.Deg2Rad;
            var ld = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
            Vector3 foot = t + ld * (R + 1.2f), top = t + ld * R + Vector3.up * p;
            BuildLadder(root, foot, top);
            Obstacles.AddCircle(foot.x, foot.z, 0.45f);

            // 平台下的吊燈（晚上亮）
            Vector3 lampPos = t + toC * (R - 0.8f) + Vector3.up * (p - 1.1f);
            Stick(root, lampPos + Vector3.up * 0.3f, lampPos + Vector3.up * 0.9f, 0.04f, BarkDark, false);
            var lamp = WorldBuilder.Part(PrimitiveType.Sphere, root, lampPos, Vector3.one * 0.45f, Window);
            lamp.AddComponent<ForestGlow>().range = 9f;

            // 樹冠（5 顆大球）
            Vector4[] crowns = { new Vector4(0f, 17f, 0f, 11f), new Vector4(3.5f, 15f, 1.5f, 8f), new Vector4(-3f, 15.5f, 2.5f, 8.5f), new Vector4(1f, 14f, -3.5f, 7.5f), new Vector4(-2f, 18.5f, -1.5f, 7f) };
            for (int k = 0; k < crowns.Length; k++)
            {
                var c = crowns[k];
                WorldBuilder.Part(PrimitiveType.Sphere, root, t + new Vector3(c.x, c.y, c.z), new Vector3(c.w, c.w * 0.7f, c.w), Leaves[(k + i) % Leaves.Length]);
            }
        }

        // Meshy 樹屋貼地的部分（模型朝 +z、÷ 模型高度）：往外長的樹根和梯子的末端
        static readonly Vector2[] Roots =
        {
            new Vector2(-0.221f, 0.236f), new Vector2(-0.014f, 0.271f), new Vector2(0.136f, 0.257f), new Vector2(0.262f, 0.079f),
            new Vector2(-0.271f, -0.014f), new Vector2(-0.186f, -0.214f), new Vector2(0.007f, -0.271f), new Vector2(0.229f, -0.186f),
        };

        /// <summary>Meshy 樹屋的擋路範圍：中間樹幹一個圓，每條樹根一個細長方塊。第 3、6 關的樹屋也用</summary>
        public static void TreehouseObstacle(Vector3 p, float yaw, float height)
        {
            Obstacles.AddCircle(p.x, p.z, height * 0.135f);
            foreach (var e in Roots)
            {
                float a = yaw + Mathf.Atan2(e.x, e.y) * Mathf.Rad2Deg, half = e.magnitude * height * 0.5f;
                Vector3 c = p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * half;
                Obstacles.AddBox(c.x, c.z, a, height * 0.045f, half);
            }
        }

        /// <summary>平台上的小屋：木牆、門、兩扇亮窗、兩片苔綠斜屋頂（pos = 地板中心，yaw = 正面方向）</summary>
        static void BuildHut(Transform parent, Vector3 pos, float yaw)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            System.Func<float, float, float, Vector3> at = (x, y, z) => pos + rot * new Vector3(x, y, z);
            Fadeable(PrimitiveType.Cube, parent, at(0f, 1.15f, 0f), new Vector3(3.0f, 2.3f, 2.4f), Plank, rot);
            Fadeable(PrimitiveType.Cube, parent, at(0f, 0.85f, 1.21f), new Vector3(0.8f, 1.6f, 0.05f), BarkDark, rot);         // 門
            foreach (float s in new[] { -1f, 1f })
                Fadeable(PrimitiveType.Cube, parent, at(s * 1.0f, 1.4f, 1.21f), new Vector3(0.5f, 0.45f, 0.05f), Window, rot);   // 窗
            foreach (float s in new[] { -1f, 1f })
                Fadeable(PrimitiveType.Cube, parent, at(s * 0.85f, 2.75f, 0f), new Vector3(2.0f, 0.12f, 3.0f), Moss, rot * Quaternion.Euler(0f, 0f, -s * 32f));
        }

        static void BuildLadder(Transform root, Vector3 foot, Vector3 top)
        {
            Vector3 d = top - foot;
            float len = d.magnitude;
            var rot = Quaternion.LookRotation(d / len);
            Vector3 side = rot * Vector3.right * 0.3f;
            Stick(root, foot + side, top + side, 0.09f, PlankDark, false);
            Stick(root, foot - side, top - side, 0.09f, PlankDark, false);
            for (float s = 0.4f; s < len - 0.1f; s += 0.42f)
                WorldBuilder.Part(PrimitiveType.Cube, root, foot + d / len * s, new Vector3(0.6f, 0.06f, 0.07f), Plank, rot);
        }

        // ───────── 吊橋 ─────────

        /// <summary>兩個平台之間的吊橋；兩個平台之間不到 1.5 公尺（或重疊）就不放，回傳 false</summary>
        static bool BuildBridge(Transform root, int a, int b)
        {
            Vector3 ta = GiantPos(a), tb = GiantPos(b);
            Vector3 u = tb - ta; u.y = 0f;
            float gap = u.magnitude - DeckR(a) - DeckR(b);
            if (gap < 1.5f) return false;
            u.Normalize();
            Vector3 A = ta + u * DeckR(a) + Vector3.up * DeckY(a);
            Vector3 B = tb - u * DeckR(b) + Vector3.up * DeckY(b);
            float sag = Mathf.Min(0.7f, gap * 0.12f);   // 下垂深度：短橋垂少一點
            System.Func<float, Vector3> at = s => Vector3.Lerp(A, B, s) + Vector3.down * (sag * 4f * s * (1f - s));
            float len = Vector3.Distance(A, B);
            var rot = Quaternion.LookRotation(u);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.5f));
            for (int k = 0; k <= n; k++)
                WorldBuilder.Part(PrimitiveType.Cube, root, at(k / (float)n) + Vector3.down * 0.04f, new Vector3(1.3f, 0.07f, 0.38f), k % 2 == 0 ? Plank : PlankDark, rot);
            Vector3 side = rot * Vector3.right * 0.7f;
            const int segs = 8;
            for (int k = 0; k < segs; k++)
            {
                Vector3 p0 = at(k / (float)segs), p1 = at((k + 1) / (float)segs);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 o = side * s;
                    Stick(root, p0 + o + Vector3.up * 0.9f, p1 + o + Vector3.up * 0.9f, 0.05f, Rope, false);   // 扶手繩
                    Stick(root, p0 + o, p0 + o + Vector3.up * 0.9f, 0.04f, Rope, false);                        // 直繩
                }
            }
            return true;
        }

        // ───────── 空地中央 ─────────

        static void BuildCampfire(Transform root)
        {
            GameObject flame;
            if (MeshyProps.Spawn(CampfireModel, root, Fire, 0f, new Vector3(2.6f, 0f, 2.6f), false) != null)
            {
                // Meshy 營火（寬 2.6 公尺，和原本的石頭圈一樣大；模型本身有火焰）：光源掛在原本火焰的位置（看不到的空物件）
                flame = new GameObject("CampfireGlow");
                flame.transform.SetParent(root, false);
                flame.transform.position = Fire + Vector3.up * 0.7f;
            }
            else
            {
                for (int k = 0; k < 9; k++)
                {
                    float a = k * Mathf.PI * 2f / 9f;
                    WorldBuilder.Part(PrimitiveType.Sphere, root, Fire + new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)) * 1.1f, new Vector3(0.55f, 0.35f, 0.5f), StoneCol);
                }
                for (int k = 0; k < 3; k++)
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, Fire + Vector3.up * 0.25f, new Vector3(0.22f, 0.7f, 0.22f), BarkDark, Quaternion.Euler(0f, k * 60f, 75f));
                flame = WorldBuilder.Part(PrimitiveType.Sphere, root, Fire + Vector3.up * 0.7f, new Vector3(0.7f, 1.1f, 0.7f), new Color(1f, 0.58f, 0.18f));
                flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var glow = flame.AddComponent<ForestGlow>();   // 晚上會亮、會閃（兩種都一樣）
            glow.range = 12f; glow.day = 0.4f; glow.night = 2.2f; glow.flicker = true;
            Obstacles.AddCircle(Fire.x, Fire.z, 1.5f);

            // 原木長椅：營火周圍 5 公尺、沿圓周擺（和營火之間留 3 公尺以上）。
            // Meshy 長椅長約 2.4、高 0.9、深約 0.9 公尺（長邊照原本圓柱的方向），擋路的深度從 0.35 加到 0.45
            for (int k = 0; k < 4; k++)
            {
                float deg = k * 90f + 45f, a = deg * Mathf.Deg2Rad, yaw = -(deg + 90f);
                Vector3 c = Fire + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5f;
                if (MeshyProps.SpawnFit(BenchModel, root, c, yaw, new Vector3(2.6f, 0.9f, 0f)) == null)
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, c + Vector3.up * 0.28f, new Vector3(0.55f, 1.3f, 0.55f), Bark, Quaternion.Euler(0f, yaw, 90f));
                Obstacles.AddBox(c.x, c.z, yaw, 1.3f, 0.45f);
            }
        }

        /// <summary>空地邊緣的大蘑菇（和梯子、路燈之間留 3 公尺以上）</summary>
        static void BuildMushrooms(Transform root)
        {
            Vector3[] spots = { new Vector3(9.2f, 0f, 15.7f), new Vector3(-4.1f, 0f, -3.3f), new Vector3(-2.6f, 0f, 20.8f) };
            Color[] caps = { new Color(0.72f, 0.24f, 0.20f), new Color(0.78f, 0.52f, 0.26f), new Color(0.72f, 0.24f, 0.20f) };
            for (int k = 0; k < spots.Length; k++)
            {
                var s = spots[k];
                // Meshy 大蘑菇：傘寬 1.7 公尺（和原本一樣），高約 1.9 公尺；三朵轉不同方向。Meshy 只有紅傘白點一種
                if (MeshyProps.Spawn(MushroomModel, root, s, k * 70f, new Vector3(1.7f, 0f, 1.7f), false) == null)
                {
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, s + Vector3.up * 0.6f, new Vector3(0.5f, 0.6f, 0.5f), new Color(0.90f, 0.86f, 0.76f));
                    WorldBuilder.Part(PrimitiveType.Sphere, root, s + Vector3.up * 1.3f, new Vector3(1.7f, 0.8f, 1.7f), caps[k]);
                }
                Obstacles.AddCircle(s.x, s.z, 0.45f);
            }
        }

        // ───────── 小工具 ─────────

        static Shader dither;
        static readonly Dictionary<Color32, Material> ditherMats = new Dictionary<Color32, Material>();

        /// <summary>方塊零件，換成可以網點變淡的材質（找不到 TownDither 時維持一般材質，只是不會變淡）</summary>
        static GameObject Fadeable(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Quaternion rot)
        {
            var go = WorldBuilder.Part(type, parent, pos, scale, c, rot);
            if (dither == null) dither = Resources.Load<Shader>("TownDither");
            if (dither == null || !dither.isSupported) return go;
            Color32 key = c;
            if (!ditherMats.TryGetValue(key, out var m) || m == null)
            {
                m = new Material(dither) { name = "ForestDither_" + key.r + "_" + key.g + "_" + key.b, color = c };
                m.SetFloat("_Glossiness", 0.08f);
                ditherMats[key] = m;
            }
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>從 a 到 b 的細長方塊（木條、繩子）</summary>
        static void Stick(Transform parent, Vector3 a, Vector3 b, float thick, Color c, bool fade)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            var rot = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.99f ? Vector3.forward : Vector3.up);
            var scale = new Vector3(thick, thick, len);
            if (fade) Fadeable(PrimitiveType.Cube, parent, (a + b) * 0.5f, scale, c, rot);
            else WorldBuilder.Part(PrimitiveType.Cube, parent, (a + b) * 0.5f, scale, c, rot);
        }
    }

    /// <summary>森林的燈（樹下吊燈、營火）：點光源，天黑後變亮；營火會閃</summary>
    public class ForestGlow : MonoBehaviour
    {
        public float range = 9f, day = 0f, night = 1.6f;
        public Color color = new Color(1f, 0.72f, 0.40f);
        public bool flicker;
        Light lit;
        float seed;

        void Start()
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(transform, false);
            lit = go.AddComponent<Light>();
            lit.type = LightType.Point;
            lit.range = range;
            lit.color = color;
            lit.shadows = LightShadows.None;
            seed = Random.value * 10f;
        }

        void Update()
        {
            if (lit == null) return;
            float k = Mathf.Lerp(day, night, DayCycle.Night);
            if (flicker) k *= 0.82f + 0.18f * Mathf.PerlinNoise(Time.time * 6f + seed, 0f);
            lit.intensity = k;
        }
    }
}
