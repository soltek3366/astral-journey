using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 燈塔港：北邊是海（碼頭邊 z = 40，海面低 0.8 公尺），石板碼頭廣場、藍灰石板瓦的木骨架房子、
    /// 兩座可以走上去的木棧橋和小船、東北邊海岬上的燈塔、有屋頂的水井。
    /// 房子、燈塔、小船用 Meshy 模型（Resources/Meshy）；找不到時房子改用 Kenney 城鎮零件、其他用方塊拼。
    /// </summary>
    public static class HarborScene
    {
        public const string Id = "harbor";
        public const float ShoreZ = 40f;                                    // 碼頭邊（以北是海）
        public const float SeaY = -0.8f;                                    // 海面比碼頭低
        const float PlazaX0 = -34f, PlazaX1 = 32f, PlazaZ0 = 10f;           // 石板廣場（北邊一路鋪到碼頭邊）
        static readonly Vector3[] Piers = { new Vector3(7f, 11f, 56f), new Vector3(21f, 25f, 52f) };   // 木棧橋：x 起點、x 終點、伸到 z 多少
        static readonly Vector3 LighthousePos = new Vector3(18f, 0f, 66f);   // 兩座棧橋正前方，從廣場往北看得到

        static readonly Color Stone = new Color(0.58f, 0.56f, 0.52f);
        static readonly Color Wood = new Color(0.42f, 0.31f, 0.21f);
        static readonly Color WoodLight = new Color(0.50f, 0.38f, 0.26f);
        static readonly Color WoodDark = new Color(0.28f, 0.21f, 0.15f);
        static readonly Color Slate = new Color(0.36f, 0.42f, 0.54f);       // 藍灰石板瓦（房子屋頂、水井屋頂）

        const string HouseModel = "harbor_house", LighthouseModel = "lighthouse", BoatModel = "rowboat";   // Meshy 模型
        const string WellModel = "well", CrateModel = "crate", BarrelModel = "barrel";                      // Meshy 水井、木箱、木桶
        const float ModelFront = 180f;   // 模型正面朝 +z（Meshy 的方向）；TownLayout 的 yaw 0 是正面朝 -z，所以多轉 180 度
        static readonly List<Vector4> houseSlots = new List<Vector4>();     // 用 Meshy 房子的位置：(x, z, yaw, 長幾格)

        /// <summary>目前的地圖是不是燈塔港</summary>
        public static bool Active { get { return MapRegistry.Current != null && MapRegistry.Current.scene == Id; } }

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>廣場鋪石板的程度（1 = 石板），邊緣稍微不規則（n = 雜訊）</summary>
        public static float Paved(float x, float z, float n)
        {
            float d = Mathf.Max(Mathf.Max(PlazaX0 - x, x - PlazaX1), PlazaZ0 - z);
            return 1f - SS(-0.4f, 0.2f, d + (n - 0.5f) * 0.6f);
        }

        /// <summary>在廣場（含碼頭）範圍內</summary>
        public static bool InPlaza(float x, float z, float margin)
        {
            return x > PlazaX0 - margin && x < PlazaX1 + margin && z > PlazaZ0 - margin;
        }

        /// <summary>這個位置在海上（遠景、岩壁不放這裡）</summary>
        public static bool InSea(Vector3 p) { return Active && p.z > ShoreZ - 2f; }

        /// <summary>地面要挖空的範圍（海）：碼頭邊以北全部，棧橋那兩條留著當橋面</summary>
        public static List<Rect> Holes()
        {
            var list = new List<Rect>();
            if (!Active) return list;
            float h = EnvironmentArt.GroundHalf, x = -h;
            foreach (var p in Piers)
            {
                list.Add(Rect.MinMaxRect(x, ShoreZ, p.x, h));     // 棧橋西邊的海
                list.Add(Rect.MinMaxRect(p.x, p.z, p.y, h));      // 棧橋前端外面的海
                x = p.y;
            }
            list.Add(Rect.MinMaxRect(x, ShoreZ, h, h));
            return list;
        }

        public static void Build(Transform world)
        {
            var fps = TownBuilder.Footprints;
            fps.Clear();
            var root = new GameObject("Harbor").transform;
            root.SetParent(world, false);

            // 房子、攤位、路燈：Kenney 城鎮零件（屋頂改成藍灰石板瓦）；沒有素材時只少了這些
            int pieces = 0;
            if (TownBuilder.Prepare(Slate))
            {
                var list = Layout(fps);
                pieces = list.Count;
                var town = TownBuilder.SpawnAll(world, "HarborTown", list);
                TownLights.Create(town);
                MeshyHouses(town);
            }
            BuildQuay(root);
            foreach (var p in Piers) BuildPier(root, p.x, p.y, p.z);
            BuildBoats(root);
            BuildWell(root, new Vector3(-6f, 0f, 26f));
            BuildCrates(root);
            BuildLighthouse(root);
            // 燈塔在海上：第一座棧橋前端停一條小船，划過去（第 27 批）
            MeshyProps.Spawn(BoatModel, root, new Vector3(Piers[0].y + 1.3f, SeaY, Piers[0].z - 0.8f), 8f, new Vector3(0f, 0f, 4f), true);
            Rooms.AddFar("lighthouse", "划船去", new Vector3(Piers[0].y - 0.8f, 0f, Piers[0].z - 1.6f), 180f);

            foreach (var f in fps) Obstacles.AddBox((float)f.x, (float)f.z, (float)f.yaw, (float)f.hx, (float)f.hz);
            // 海：照地面的洞擋路（碼頭邊再往內 0.6 公尺是石緣）。畫到 ±80（擋路格子的範圍），
            // 海中央的點離碼頭、棧橋最近，才會被推回岸上（只畫到地圖邊緣時會被推到地圖外又拉回來）
            float edge = EnvironmentArt.GroundHalf - 0.01f;   // 洞碰到地面邊緣（±72）的那一側，擋路範圍延伸到 ±80
            foreach (var r in Holes())
            {
                float x0 = r.xMin <= -edge ? -80f : r.xMin, x1 = r.xMax >= edge ? 80f : r.xMax;
                float z0 = r.yMin <= ShoreZ + 0.01f ? ShoreZ - 0.6f : r.yMin, z1 = r.yMax >= edge ? 80f : r.yMax;
                if (x1 - x0 < 0.01f || z1 - z0 < 0.01f) continue;
                Obstacles.AddBox((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, 0f, (x1 - x0) * 0.5f, (z1 - z0) * 0.5f);
            }
            Debug.Log("[Harbor] 建好燈塔港：" + pieces + " 個城鎮零件、" + fps.Count + " 個房子佔地");
        }

        /// <summary>房子、攤位、路燈（Kenney 零件清單）</summary>
        static List<TownPiece> Layout(List<TownFootprint> fps)
        {
            var list = new List<TownPiece>();
            houseSlots.Clear();
            // 房子之間不是貼在一起（擋路範圍重疊）就是至少隔 3 公尺，不會留下角色擠進去出不來的窄縫
            // 西側兩棟貼成一排（面向東），碼頭西北角一棟三層樓接在旁邊（面向南）
            House(list, fps, -30, 25, -90, 2, 3, 0, 31);
            House(list, fps, -30, 33, -90, 2, 2, 1, 32);
            House(list, fps, -24, 36, 0, 2, 3, 1, 37);
            // 碼頭邊一棟兩層樓（面向南），和第一座棧橋之間留通道
            House(list, fps, -6, 36, 0, 2, 2, 0, 38);
            // 南側一排（面向北），各隔 3.2 公尺；x = -4.6～10.6 留給從南邊進來的路
            House(list, fps, -23, 13, 180, 3, 2, 1, 33);
            House(list, fps, -9, 13, 180, 2, 3, 0, 34);
            House(list, fps, 15, 13, 180, 2, 2, 1, 35);
            House(list, fps, 27, 13, 180, 2, 3, 0, 36);
            // 攤位
            list.Add(new TownPiece("stall-red", -16, 0, 21, 90, 3.0));
            list.Add(new TownPiece("stall-green", -16, 0, 27, 90, 3.0));
            list.Add(new TownPiece("stall", 18, 0, 26, -90, 3.0));
            // 路燈：碼頭邊三盞（避開棧橋入口和房子之間的縫）、廣場入口兩盞
            foreach (double x in new[] { -15.0, 15.0, 29.0 }) list.Add(new TownPiece("lantern", x, 0, 37.6, 0, 2.6));
            list.Add(new TownPiece("lantern", -4.5, 0, 17.5, 0, 2.6));
            list.Add(new TownPiece("lantern", 8.5, 0, 17.5, 0, 2.6));
            return list;
        }

        /// <summary>一棟房子＋佔地（和城鎮的房子同一套做法）</summary>
        static void House(List<TownPiece> list, List<TownFootprint> fps, double cx, double cz, double yaw, int len, int floors, int style, int seed)
        {
            if (MeshyProps.Has(HouseModel)) houseSlots.Add(new Vector4((float)cx, (float)cz, (float)yaw, len));   // 用 Meshy 房子（佔地一樣）
            else TownLayout.House(list, cx, cz, yaw, len, floors, style, seed);
            double C = TownLayout.Cell;
            fps.Add(new TownFootprint { x = cx, z = cz, yaw = yaw, hx = len * C / 2 + 0.4, hz = C + 0.4, radius = len * C / 2 + 2.8 });
        }

        /// <summary>Meshy 的石造房子：放進房子的佔地裡（寬、深各留 0.2 公尺），擋住角色時一樣會變淡</summary>
        static void MeshyHouses(Transform town)
        {
            var fader = town.GetComponent<TownFader>();
            float C = (float)TownLayout.Cell;
            foreach (var h in houseSlots)
            {
                var size = new Vector3(h.w * C + 0.4f, 0f, 2f * C + 0.4f);
                var go = MeshyProps.Spawn(HouseModel, town, new Vector3(h.x, 0f, h.y), h.z + ModelFront, size, false);
                if (go != null && fader != null) fader.Add(go);
                Rooms.AddHouse(go);   // 門可以進去（第 27 批）
            }
        }

        /// <summary>碼頭邊的矮石緣（棧橋入口斷開）</summary>
        static void BuildQuay(Transform root)
        {
            float h = EnvironmentArt.GroundHalf, x = -h;
            foreach (var p in Piers) { Coping(root, x, p.x); x = p.y; }
            Coping(root, x, h);
        }

        static void Coping(Transform root, float x0, float x1)
        {
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3((x0 + x1) * 0.5f, 0.15f, ShoreZ - 0.3f), new Vector3(x1 - x0, 0.3f, 0.6f), Stone);
        }

        /// <summary>木棧橋：木板（1 公尺一塊、深淺交錯）、兩側和前端的側板、兩側木樁</summary>
        static void BuildPier(Transform root, float x0, float x1, float zEnd)
        {
            float w = x1 - x0, cx = (x0 + x1) * 0.5f, start = ShoreZ - 0.6f;
            int n = Mathf.CeilToInt(zEnd - start);
            for (int i = 0; i < n; i++)
            {
                float z0 = start + i, z1 = Mathf.Min(z0 + 1f, zEnd);
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, 0.04f, (z0 + z1) * 0.5f), new Vector3(w, 0.08f, z1 - z0 - 0.04f), i % 2 == 0 ? Wood : WoodLight);
            }
            float sideH = 0.08f - (SeaY - 0.3f), sideY = (0.08f + SeaY - 0.3f) * 0.5f;   // 側板：海面下一點 → 橋面
            float len = zEnd - ShoreZ, cz = (ShoreZ + zEnd) * 0.5f;
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x0 + 0.05f, sideY, cz), new Vector3(0.1f, sideH, len), WoodDark);
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x1 - 0.05f, sideY, cz), new Vector3(0.1f, sideH, len), WoodDark);
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, sideY, zEnd - 0.05f), new Vector3(w, sideH, 0.1f), WoodDark);
            for (float z = ShoreZ + 1f; z <= zEnd; z += 2f)
                foreach (float x in new[] { x0 - 0.12f, x1 + 0.12f })
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(x, SeaY - 0.4f + 0.75f, z), new Vector3(0.32f, 0.75f, 0.32f), WoodDark);   // 高 1.5，露出橋面一點
        }

        static void BuildBoats(Transform root)
        {
            Boat(root, 5.6f, 46f, 0f, true);
            Boat(root, 5.6f, 52f, 4f, false);
            Boat(root, 12.4f, 44f, -3f, false);
            Boat(root, 12.4f, 50f, 2f, true);
            Boat(root, 19.6f, 47f, -2f, false);
            Boat(root, 26.4f, 45f, 5f, true);
        }

        /// <summary>小船：船身、尖船頭、船內底板、座板，有些有桅杆（長 4 公尺、寬 1.5 公尺）</summary>
        static void Boat(Transform root, float x, float z, float yaw, bool mast)
        {
            // Meshy 小船：長 4 公尺（最長的一邊轉到船頭方向），船底沉到海面下 0.2 公尺
            if (MeshyProps.Spawn(BoatModel, root, new Vector3(x, SeaY - 0.2f, z), yaw, new Vector3(0f, 0f, 4f), true) != null) return;
            var b = new GameObject("Boat").transform;
            b.SetParent(root, false);
            b.position = new Vector3(x, SeaY, z);
            b.rotation = Quaternion.Euler(0f, yaw, 0f);
            WorldBuilder.Part(PrimitiveType.Cube, b, new Vector3(0f, 0.15f, 0f), new Vector3(1.5f, 0.5f, 3.6f), WoodDark);
            WorldBuilder.Part(PrimitiveType.Cube, b, new Vector3(0f, 0.15f, 1.9f), new Vector3(1.05f, 0.5f, 1.05f), WoodDark, Quaternion.Euler(0f, 45f, 0f));
            WorldBuilder.Part(PrimitiveType.Cube, b, new Vector3(0f, 0.36f, 0f), new Vector3(1.2f, 0.1f, 3.3f), Wood);
            WorldBuilder.Part(PrimitiveType.Cube, b, new Vector3(0f, 0.42f, 0.4f), new Vector3(1.3f, 0.08f, 0.3f), WoodLight);
            if (mast) WorldBuilder.Part(PrimitiveType.Cylinder, b, new Vector3(0f, 2.2f, 0.6f), new Vector3(0.12f, 1.9f, 0.12f), WoodDark);
        }

        /// <summary>有屋頂的水井：石井圈、深色井口、兩根柱子和橫桿、兩片藍灰屋頂</summary>
        static void BuildWell(Transform root, Vector3 p)
        {
            // Meshy 水井：高 3.1 公尺（和原本屋頂一樣高，寬約 2.3、深約 1.8 公尺），正面（搖桿那面）朝南、朝鏡頭；擋路照原本
            if (MeshyProps.Spawn(WellModel, root, p, 180f, new Vector3(0f, 3.1f, 0f), false) != null) { Obstacles.AddCircle(p.x, p.z, 1.3f); return; }
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.45f, 2.2f), Stone);
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, 0.91f, 0f), new Vector3(1.7f, 0.02f, 1.7f), new Color(0.12f, 0.16f, 0.20f));
            foreach (float s in new[] { -1f, 1f })
                WorldBuilder.Part(PrimitiveType.Cube, root, p + new Vector3(s * 0.95f, 1.5f, 0f), new Vector3(0.18f, 2.1f, 0.18f), WoodDark);
            WorldBuilder.Part(PrimitiveType.Cube, root, p + new Vector3(0f, 2.3f, 0f), new Vector3(2.1f, 0.12f, 0.12f), WoodDark);
            foreach (float s in new[] { -1f, 1f })
                WorldBuilder.Part(PrimitiveType.Cube, root, p + new Vector3(0f, 2.75f, s * 0.62f), new Vector3(2.6f, 0.1f, 1.45f), Slate, Quaternion.Euler(s * 35f, 0f, 0f));
            Obstacles.AddCircle(p.x, p.z, 1.3f);
        }

        /// <summary>碼頭邊的木箱、木桶</summary>
        static void BuildCrates(Transform root)
        {
            // 離碼頭邊 3 公尺以上（太靠近會在石緣前面留下窄縫）
            Vector3[] crates = { new Vector3(4.2f, 0f, 35.9f), new Vector3(5.2f, 0f, 36.2f), new Vector3(4.7f, 0.8f, 36.0f), new Vector3(19.2f, 0f, 36.0f) };
            // Meshy 木箱 0.8 公尺（疊在上面那個一樣放在 y = 0.8）、木桶寬 0.8 公尺；沒有模型時用方塊、圓柱
            foreach (var c in crates)
                if (MeshyProps.Spawn(CrateModel, root, c, c.x * 23f, new Vector3(0.8f, 0f, 0.8f), false) == null)
                    WorldBuilder.Part(PrimitiveType.Cube, root, c + Vector3.up * 0.4f, Vector3.one * 0.8f, WoodLight, Quaternion.Euler(0f, c.x * 23f, 0f));
            Vector3[] barrels = { new Vector3(12.8f, 0f, 36.2f), new Vector3(13.6f, 0f, 35.8f), new Vector3(24f, 0f, 20f), new Vector3(24.8f, 0f, 20.6f) };
            foreach (var b in barrels)
                if (MeshyProps.Spawn(BarrelModel, root, b, b.x * 37f, new Vector3(0.8f, 1f, 0.8f), false) == null)
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, b + Vector3.up * 0.5f, new Vector3(0.75f, 0.5f, 0.75f), Wood);
            Obstacles.AddBox(4.7f, 36.0f, 0f, 1.0f, 0.5f);
            Obstacles.AddBox(19.2f, 36.0f, 0f, 0.45f, 0.45f);
            Obstacles.AddBox(13.2f, 36.0f, 0f, 0.8f, 0.5f);
            Obstacles.AddBox(24.4f, 20.3f, 0f, 0.8f, 0.7f);
        }

        /// <summary>海上的岩石海岬＋燈塔（塔高 12 公尺、兩道紅色帶、平台、燈室、圓頂）</summary>
        static void BuildLighthouse(Transform root)
        {
            Vector3 p = LighthousePos;
            // Meshy 燈塔（含岩石底座）：總高 22 公尺，底部沉到海面下 1 公尺；燈光放在燈室（大約模型高度 85% 的地方）
            const float LhHeight = 22f, LhBase = SeaY - 1f;
            if (MeshyProps.Spawn(LighthouseModel, root, p + new Vector3(0f, LhBase, 0f), ModelFront, new Vector3(0f, LhHeight, 0f), false) != null)
            {
                var beacon = new GameObject("Beacon");
                beacon.transform.SetParent(root, false);
                beacon.transform.position = p + new Vector3(0f, LhBase + LhHeight * 0.85f, 0f);
                beacon.AddComponent<Beacon>();
                return;
            }
            // 岩石：高一點、往下沉（中心在海面上 0.3 倍高的地方），看起來是從海裡長出來的，不是浮在海上
            Color[] rock = { new Color(0.36f, 0.36f, 0.38f), new Color(0.30f, 0.31f, 0.34f), new Color(0.42f, 0.41f, 0.40f) };
            Vector4[] rocks = { new Vector4(0f, 0f, 12f, 7f), new Vector4(-5f, 3f, 8f, 5f), new Vector4(5f, -3f, 9f, 4.5f), new Vector4(-2f, -5f, 7f, 4f), new Vector4(4f, 5f, 7f, 4.5f) };   // (x, z, 寬, 高)
            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i];
                WorldBuilder.Part(PrimitiveType.Sphere, root, p + new Vector3(r.x, SeaY + r.w * 0.3f, r.y), new Vector3(r.z, r.w, r.z * 0.8f), rock[i % rock.Length]);
            }
            WorldBuilder.Part(PrimitiveType.Sphere, root, p + new Vector3(0f, SeaY + 4.7f, 0f), new Vector3(9f, 2f, 7f), new Color(0.30f, 0.40f, 0.26f));   // 頂上的草

            float y = 4.4f;   // 塔底高度（最高那塊岩石的頂）
            Color white = new Color(0.90f, 0.88f, 0.82f), red = new Color(0.62f, 0.22f, 0.20f);
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, y + 6f, 0f), new Vector3(2.6f, 6f, 2.6f), white);
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, y + 3f, 0f), new Vector3(2.7f, 0.6f, 2.7f), red);
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, y + 8f, 0f), new Vector3(2.7f, 0.6f, 2.7f), red);
            WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, y + 12.2f, 0f), new Vector3(3.4f, 0.2f, 3.4f), new Color(0.25f, 0.24f, 0.24f));
            var lamp = WorldBuilder.Part(PrimitiveType.Cylinder, root, p + new Vector3(0f, y + 13.2f, 0f), new Vector3(1.8f, 0.8f, 1.8f), new Color(1f, 0.86f, 0.55f));
            WorldBuilder.Part(PrimitiveType.Sphere, root, p + new Vector3(0f, y + 14.2f, 0f), new Vector3(2.2f, 1.4f, 2.2f), new Color(0.22f, 0.24f, 0.30f));
            lamp.AddComponent<Beacon>();
        }
    }

    /// <summary>燈塔的燈：點光源，白天微亮、天黑後照亮周圍 40 公尺</summary>
    public class Beacon : MonoBehaviour
    {
        Light lit;

        void Start()
        {
            var go = new GameObject("BeaconLight");
            go.transform.SetParent(transform, false);
            lit = go.AddComponent<Light>();
            lit.type = LightType.Point;
            lit.range = 40f;
            lit.color = new Color(1f, 0.85f, 0.55f);
            lit.shadows = LightShadows.None;
        }

        void Update()
        {
            if (lit != null) lit.intensity = Mathf.Lerp(0.3f, 3f, DayCycle.Night);
        }
    }
}
