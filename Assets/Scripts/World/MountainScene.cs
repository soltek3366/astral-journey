using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 山上石屋村：南邊下層是石板廣場（四棟石屋、路燈），北邊是一層層往上的石砌梯田，
    /// 梯田上有石屋、菜園、石階；東西兩邊是高岩壁，東邊岩壁的瀑布流進池塘；遠方是雪山。
    /// 角色只在下層走（梯田、岩壁整片擋路），梯田上的東西是看的。
    /// 先用方塊和 Kenney 城鎮零件拼；之後換成 Meshy 模型時位置照這裡。
    /// </summary>
    public static class MountainScene
    {
        public const string Id = "mountain";
        public const float TerraceZ = 20f;                                  // 第一層梯田的牆（以北都不能走）
        static readonly float[] Fronts = { 20f, 31f, 42f, 54f };            // 每一層梯田的前緣 z
        static readonly float[] Heights = { 2.5f, 5f, 7.5f, 11f };          // 每一層的高度（最後一層是山壁，不放房子）
        const float TerraceHalfW = 34f, Back = 110f;                        // 梯田東西寬的一半、往北延伸到哪
        const float SqX0 = -20f, SqX1 = 20f, SqZ0 = 0f;                     // 下層石板廣場（北邊一路鋪到梯田牆）
        static readonly float[] StairXs = { 2f, -6.5f, 9.5f };              // 第 k 層的石階在哪（第 0 個在廣場上）
        const float StairLen = 6f;                                          // 石階往南伸出多長
        static readonly Vector3 FallPos = new Vector3(44f, 0f, 20f);        // 瀑布（東邊岩壁正面）
        const float FallH = 15f;                                            // 東邊岩壁的高度 = 瀑布落差
        const string HouseSmall = "stone_house", HouseTall = "stone_house2", WallModel = "terrace_wall";   // Meshy 小石屋、兩層石屋、梯田石牆
        const float ModelFront = 180f;   // Meshy 模型正面朝 +z；TownLayout 的 yaw 0 是正面朝 -z，所以多轉 180 度
        const float WallDepth = 0.35f;   // 梯田石牆前後壓扁成 35%（約 0.8 公尺厚），石塊花紋不變
        static readonly List<float[]> houseSlots = new List<float[]>();     // 用 Meshy 石屋的位置：{ x, z, yaw, 長幾格, 幾層, 高度 }

        static readonly Color Stone = new Color(0.55f, 0.53f, 0.49f);
        static readonly Color StoneLight = new Color(0.60f, 0.58f, 0.53f);
        static readonly Color StoneDark = new Color(0.40f, 0.38f, 0.35f);
        static readonly Color Rock = new Color(0.46f, 0.45f, 0.43f);
        static readonly Color RockDark = new Color(0.37f, 0.36f, 0.35f);
        static readonly Color Moss = new Color(0.36f, 0.46f, 0.28f);
        static readonly Color Grass = new Color(0.40f, 0.52f, 0.30f);
        static readonly Color Soil = new Color(0.36f, 0.26f, 0.18f);
        static readonly Color Crop = new Color(0.34f, 0.56f, 0.26f);
        static readonly Color CropLight = new Color(0.52f, 0.66f, 0.30f);
        static readonly Color WaterCol = new Color(0.58f, 0.76f, 0.86f);
        static readonly Color Foam = new Color(0.88f, 0.93f, 0.95f);
        static readonly Color Roof = new Color(0.40f, 0.29f, 0.21f);         // 深咖啡色木瓦屋頂
        static readonly Color PeakRock = new Color(0.50f, 0.54f, 0.60f);
        static readonly Color Snow = new Color(0.94f, 0.96f, 0.98f);

        /// <summary>目前的地圖是不是山上石屋村</summary>
        public static bool Active { get { return MapRegistry.Current != null && MapRegistry.Current.scene == Id; } }

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>廣場鋪石板的程度（1 = 石板），邊緣稍微不規則（n = 雜訊）</summary>
        public static float Paved(float x, float z, float n)
        {
            float d = Mathf.Max(Mathf.Max(SqX0 - x, x - SqX1), SqZ0 - z);
            return 1f - SS(-0.4f, 0.2f, d + (n - 0.5f) * 0.6f);
        }

        /// <summary>蓋了東西的地方（廣場、梯田牆前 4 公尺以北）：不長樹、灌木、石頭、花、草</summary>
        public static bool Built(float x, float z, float margin)
        {
            if (z > TerraceZ - 4f - margin) return true;
            return x > SqX0 - 1.5f - margin && x < SqX1 + 1.5f + margin && z > SqZ0 - 1.5f - margin;
        }

        public static void Build(Transform world)
        {
            var fps = TownBuilder.Footprints;
            fps.Clear();
            var root = new GameObject("Mountain").transform;
            root.SetParent(world, false);

            // 房子、路燈：Kenney 城鎮零件（屋頂改成深咖啡色木瓦）；沒有素材時只少了這些
            int pieces = 0;
            if (TownBuilder.Prepare(Roof))
            {
                var list = Layout(fps);
                pieces = list.Count;
                var town = TownBuilder.SpawnAll(world, "MountainTown", list);
                TownLights.Create(town);
                MeshyHouses(town);
            }
            BuildTerraces(root);
            BuildCliffs(root);
            for (int k = 0; k < StairXs.Length; k++) BuildStairs(root, k);
            BuildGardens(root);
            BuildFalls(root);
            BuildPeaks(root);

            foreach (var f in fps) Obstacles.AddBox((float)f.x, (float)f.z, (float)f.yaw, (float)f.hx, (float)f.hz);
            // 梯田＋東西岩壁：整片一個擋路方塊。往東西、往北都延伸很遠，地圖裡任何被擋住的點最近的邊都是梯田的牆（z = 20），
            // 會被推回廣場這一側（和燈塔港的海同樣做法）
            Obstacles.AddBox(0f, (TerraceZ + Back) * 0.5f, 0f, 100f, (Back - TerraceZ) * 0.5f);
            Obstacles.AddBox(StairXs[0], TerraceZ - StairLen * 0.5f, 0f, 1.7f, StairLen * 0.5f);   // 廣場上的石階（看的，不能爬）
            if (MeshyProps.Has(WallModel)) Obstacles.AddBox(0f, TerraceZ - 0.1f, 0f, TerraceHalfW, 0.1f);   // 第一層 Meshy 梯田石牆比方塊凸出 0.2 公尺
            Debug.Log("[Mountain] 建好山上石屋村：" + pieces + " 個城鎮零件、" + fps.Count + " 個房子佔地、" + Fronts.Length + " 層梯田");
        }

        /// <summary>房子、路燈（Kenney 零件清單）</summary>
        static List<TownPiece> Layout(List<TownFootprint> fps)
        {
            var list = new List<TownPiece>();
            houseSlots.Clear();
            // 下層廣場兩側的石屋（面向廣場），佔地擋路；房子之間隔 7 公尺以上
            House(list, fps, -27, 8, -90, 2, 2, 0, 41, 0f);
            House(list, fps, 27, 8, 90, 2, 2, 1, 42, 0f);
            House(list, fps, -26, -8, -90, 2, 1, 0, 43, 0f);
            House(list, fps, 26, -8, 90, 2, 1, 0, 44, 0f);
            // 梯田上的石屋（面向南、鏡頭這一邊）：在梯田的擋路範圍裡，不另外加佔地
            House(list, null, -20, 26, 0, 2, 2, 0, 45, Heights[0]);
            House(list, null, 16, 26, 0, 2, 1, 0, 46, Heights[0]);
            House(list, null, -8, 37, 0, 3, 2, 1, 47, Heights[1]);
            House(list, null, 22, 37, 0, 2, 2, 0, 48, Heights[1]);
            House(list, null, -22, 48, 0, 2, 3, 0, 49, Heights[2]);
            House(list, null, 6, 48, 0, 2, 2, 0, 50, Heights[2]);
            // 路燈：廣場四角（離梯田牆 3.5 公尺），梯田上三盞
            foreach (var p in new[] { new Vector2(-14f, 16.5f), new Vector2(14f, 16.5f), new Vector2(-14f, 1f), new Vector2(14f, 1f) })
                list.Add(new TownPiece("lantern", p.x, 0, p.y, 0, 2.6));
            list.Add(new TownPiece("lantern", -12, Heights[0], 22, 0, 2.6));
            list.Add(new TownPiece("lantern", 24, Heights[0], 22, 0, 2.6));
            list.Add(new TownPiece("lantern", 4, Heights[1], 33, 0, 2.6));
            return list;
        }

        /// <summary>一棟房子（和城鎮的房子同一套零件），整棟往上移 y（放在梯田上）；fps 不是 null 時加上佔地</summary>
        static void House(List<TownPiece> list, List<TownFootprint> fps, double cx, double cz, double yaw, int len, int floors, int style, int seed, float y)
        {
            if (MeshyProps.Has(HouseSmall) && MeshyProps.Has(HouseTall)) houseSlots.Add(new[] { (float)cx, (float)cz, (float)yaw, len, floors, y });   // 用 Meshy 石屋（佔地一樣）
            else
            {
                int n0 = list.Count;
                TownLayout.House(list, cx, cz, yaw, len, floors, style, seed);
                for (int k = n0; k < list.Count; k++) list[k].y += y;
            }
            if (fps == null) return;
            double C = TownLayout.Cell;
            fps.Add(new TownFootprint { x = cx, z = cz, yaw = yaw, hx = len * C / 2 + 0.4, hz = C + 0.4, radius = len * C / 2 + 2.8 });
        }

        /// <summary>
        /// Meshy 石屋：一層樓放小石屋、兩層以上放有陽台的兩層石屋；放進原本的佔地（寬、深各留 0.2 公尺），
        /// 高度不超過「樓層 × 4 + 5 公尺」，放在梯田上的照梯田高度。擋住角色時一樣會變淡。
        /// </summary>
        static void MeshyHouses(Transform town)
        {
            var fader = town.GetComponent<TownFader>();
            float C = (float)TownLayout.Cell;
            foreach (var h in houseSlots)
            {
                var size = new Vector3(h[3] * C + 0.4f, h[4] * C + 5f, 2f * C + 0.4f);
                var go = MeshyProps.Spawn(h[4] < 2f ? HouseSmall : HouseTall, town, new Vector3(h[0], h[5], h[1]), h[2] + ModelFront, size, false);
                if (go != null && fader != null) fader.Add(go);
                if (h[5] < 0.1f) { Rooms.AddHouse(go); continue; }   // 廣場上的石屋：門可以進去（第 27 批）
                // 梯田上的石屋：第一層石牆前放一把梯子，爬上去
                float x = LadderX(h[0], h[1]);
                Rooms.Ladder(town, new Vector3(x, 0f, TerraceZ - 0.9f), 180f, Heights[0] + 0.3f);
                Rooms.AddFar(go != null ? go.name : HouseSmall, h[5] > Heights[0] + 0.1f ? "爬上梯田到" : "爬梯子到", new Vector3(x, 0f, TerraceZ - 1.4f), 180f);
            }
        }

        /// <summary>每棟梯田石屋的梯子放在石牆前的哪裡：盡量在房子正下方，隔開 4 公尺以上，也避開石階</summary>
        static float LadderX(float x, float z) { return z < 30f ? x : z < 40f ? (x < 0f ? -11f : 21f) : x < 0f ? -25f : 7f; }

        // ───────── 梯田、岩壁 ─────────

        /// <summary>一層層的石砌梯田：每 8.5 公尺一段，前緣稍微參差（只往內縮，不會超出擋路範圍），石牆有橫向灰縫、牆頂壓頂石、上面草皮</summary>
        static void BuildTerraces(Transform root)
        {
            for (int i = 0; i < Fronts.Length; i++)
            {
                float h = Heights[i];
                bool rock = i == Fronts.Length - 1;   // 最後一層是後面的山壁
                for (float x0 = -TerraceHalfW; x0 < TerraceHalfW - 0.01f; x0 += 8.5f)
                {
                    float x1 = Mathf.Min(x0 + 8.5f, TerraceHalfW), cx = (x0 + x1) * 0.5f, w = x1 - x0;
                    float zf = Fronts[i] + 0.3f + 0.3f * Mathf.Sin(cx * 0.9f + i * 2.1f);
                    float d = Back - zf;
                    Color wall = rock ? Rock : (Mathf.FloorToInt((cx + 40f) / 8.5f) % 2 == 0 ? Stone : StoneLight);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, h * 0.5f, zf + d * 0.5f), new Vector3(w + 0.02f, h, d), wall);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, h + 0.04f, zf + 0.5f + (d - 0.5f) * 0.5f), new Vector3(w + 0.02f, 0.08f, d - 0.5f), rock ? Moss : Grass);
                    if (rock) continue;
                    if (MeshyProps.Has(WallModel)) { TerraceWall(root, x0, w, zf, i == 0 ? 0f : Heights[i - 1], h); continue; }   // 灰縫、壓頂石改由石牆模型提供
                    for (float y = 0.7f; y < h - 0.3f; y += 0.7f)   // 石塊的橫向灰縫
                        WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, y, zf - 0.01f), new Vector3(w, 0.05f, 0.04f), StoneDark);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, h + 0.1f, zf + 0.25f), new Vector3(w + 0.02f, 0.2f, 0.6f), StoneDark);   // 壓頂石
                }
            }
        }

        /// <summary>
        /// 一段梯田正面（x 從 x0 起、寬 w，牆面在 zf，露出的部分從 y0 到 h）換成 Meshy 石牆：每段放 2 塊，左右壓窄到剛好排滿（互相重疊 4%），
        /// 底部埋進下面 0.3 公尺、頂端（青苔）比梯田高 0.1 公尺；前後壓扁成 WallDepth，牆面比方塊凸出 0.2 公尺，其餘埋進方塊。
        /// </summary>
        static void TerraceWall(Transform root, float x0, float w, float zf, float y0, float h)
        {
            const int n = 2;
            float pw = w / n;
            for (int k = 0; k < n; k++)
            {
                var go = MeshyProps.Spawn(WallModel, root, new Vector3(x0 + pw * (k + 0.5f), y0 - 0.3f, zf), 180f, new Vector3(0f, h - y0 + 0.4f, 0f), false);
                if (go == null) return;
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(pw * 1.04f / b.size.x, 1f, WallDepth));
                go.transform.position += Vector3.forward * (b.size.z * WallDepth * 0.5f - 0.2f);
            }
        }

        /// <summary>梯田東西兩側的高岩壁（每 10 公尺一段、高低不一，頂上長青苔），正面有凸出的岩塊</summary>
        static void BuildCliffs(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float baseH = side > 0 ? FallH : 12f, cx = side * (TerraceHalfW + 100f) * 0.5f, w = 100f - TerraceHalfW;
                for (float z0 = TerraceZ; z0 < Back - 0.01f; z0 += 10f)
                {
                    float hh = side > 0 && z0 < TerraceZ + 1f ? FallH : baseH + 3f * Mathf.Sin(z0 * 0.21f + side) + (z0 - TerraceZ) * 0.05f;
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, hh * 0.5f, z0 + 5f), new Vector3(w, hh, 10.02f), Rock);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(cx, hh + 0.3f, z0 + 5f), new Vector3(w, 0.6f, 10.02f), Moss);
                }
                for (int k = 0; k < 6; k++)
                {
                    float x = side * (TerraceHalfW + 4f + k * 9f);
                    if (side > 0 && Mathf.Abs(x - FallPos.x) < 6f) continue;   // 瀑布前面不放
                    float hh = 4f + (k % 3) * 2.5f;
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, hh * 0.5f, TerraceZ + 3.2f), new Vector3(5f, hh, 3f), RockDark, Quaternion.Euler(0f, k * 23f, 0f));
                }
            }
            BuildCliffFaces(root);
        }

        const float FaceDepth = 0.35f;   // 岩壁模型前後壓扁成 35%（約 2.5 公尺厚），石塊花紋不變

        /// <summary>
        /// Meshy 岩壁模型貼在東西岩壁看得到的兩面：正面（z = 20，朝鏡頭）、朝梯田的內側（x = ±34）。
        /// 模型最細緻的一面朝 +z，寬約高度的 1.06 倍；石頭牆面在模型外框後面 1～2 公尺，所以模型前後壓扁，整塊放在方塊牆面前面（背面埋進方塊 0.4 公尺）。
        /// 正面凸出擋路範圍，每一塊補一個擋路方塊；內側本來就在擋路範圍裡。原本的方塊照樣留著（頂上的青苔、後面的山壁）。
        /// 瀑布前面不放。沒有模型時什麼都不做。
        /// </summary>
        static void BuildCliffFaces(Transform root)
        {
            if (!MeshyProps.Has("cliff_wall")) return;
            var faces = new GameObject("Cliff Faces").transform;
            faces.SetParent(root, false);
            for (int side = -1; side <= 1; side += 2)
            {
                // 正面：高度用第一段（z = 20）的高度，往東西排到地圖外
                float hf = side > 0 ? FallH : 12f + 3f * Mathf.Sin(TerraceZ * 0.21f + side);
                float wf = (hf + 0.3f) * 1.06f;
                for (float x = TerraceHalfW + wf * 0.5f; x < 100f; x += wf * 0.8f)
                {
                    float fl = FallPos.x - 1.8f, fr = FallPos.x + 1.8f, x0 = x - wf * 0.5f, x1 = x + wf * 0.5f;
                    if (side > 0 && x1 > fl && x0 < fr)
                    {
                        // 蓋到瀑布（寬 3.2 公尺）的這一塊切成左右兩塊、各自壓窄，瀑布兩旁才不會露出方塊
                        FrontWall(faces, x0, fl, hf, wf, 180f);
                        FrontWall(faces, fr, x1, hf, wf, 180f);
                        continue;
                    }
                    FrontWall(faces, side * x0, side * x1, hf, wf, 180f + Mathf.Sin(x) * 8f);
                }
                // 內側：每 10 公尺一段，高度照那一段方塊的高度；第一段往北挪，不超出正面
                for (float z0 = TerraceZ; z0 < Back - 0.01f; z0 += 10f)
                {
                    float hh = side > 0 && z0 < TerraceZ + 1f ? FallH : (side > 0 ? FallH : 12f) + 3f * Mathf.Sin(z0 * 0.21f + side) + (z0 - TerraceZ) * 0.05f;
                    float zc = Mathf.Max(z0 + 5f, TerraceZ + (hh + 0.3f) * 0.55f);
                    float d = (hh + 0.3f) * 0.47f * FaceDepth;
                    Flatten(MeshyProps.Spawn("cliff_wall", faces, new Vector3(side * (TerraceHalfW + 0.4f - d * 0.5f), -0.3f, zc), side > 0 ? -90f : 90f, new Vector3(0f, hh + 0.3f, 0f), false), 1f);
                }
            }
        }

        /// <summary>
        /// 正面一塊岩壁（x 從 a 到 b，wf = 這個高度原本的寬；比 wf 窄就左右壓窄）：背面埋進方塊 0.4 公尺，
        /// 牆面凸出擋路範圍（z = 20）外約 d - 0.4 公尺，補一塊擋路。太窄（不到 1 公尺）就不放。
        /// </summary>
        static void FrontWall(Transform parent, float a, float b, float h, float wf, float yaw)
        {
            if (a > b) { float t = a; a = b; b = t; }   // 西邊（side * x）左右是反的
            if (b - a < 1f) return;
            float d = (h + 0.3f) * 0.47f * FaceDepth, cx = (a + b) * 0.5f;
            Flatten(MeshyProps.Spawn("cliff_wall", parent, new Vector3(cx, -0.3f, TerraceZ + 0.4f - d * 0.5f), yaw, new Vector3(0f, h + 0.3f, 0f), false), (b - a) / wf);
            Obstacles.AddBox(cx, TerraceZ + 0.2f - d * 0.5f, 0f, (b - a) * 0.5f, (d - 0.4f) * 0.5f);
        }

        /// <summary>岩壁模型左右縮成 kx 倍、前後壓扁成 FaceDepth 倍（go 是 null 時什麼都不做）</summary>
        static void Flatten(GameObject go, float kx)
        {
            if (go != null) go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(kx, 1f, FaceDepth));
        }

        /// <summary>第 k 層梯田的石階：8 階從下一層爬到這一層的頂，兩側有斜的矮牆</summary>
        static void BuildStairs(Transform root, int k)
        {
            float x = StairXs[k], y0 = k == 0 ? 0f : Heights[k - 1], y1 = Heights[k], zw = Fronts[k];
            const int steps = 8;
            float run = StairLen / steps, rise = (y1 - y0) / steps;
            for (int s = 0; s < steps; s++)
            {
                float top = y0 + rise * (s + 1), z0 = zw - StairLen + run * s;   // 這一階的高度、前緣
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, (y0 + top) * 0.5f, (z0 + zw) * 0.5f), new Vector3(3f, top - y0, zw - z0), s % 2 == 0 ? Stone : StoneLight);
            }
            float len = Mathf.Sqrt(StairLen * StairLen + (y1 - y0) * (y1 - y0)), pitch = Mathf.Atan2(y1 - y0, StairLen) * Mathf.Rad2Deg;
            foreach (float sx in new[] { -1.65f, 1.65f })
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x + sx, (y0 + y1) * 0.5f + 0.3f, zw - StairLen * 0.5f), new Vector3(0.3f, 0.6f, len), StoneDark, Quaternion.Euler(-pitch, 0f, 0f));
        }

        /// <summary>梯田上的菜園：一塊泥土、上面一排排菜</summary>
        static void BuildGardens(Transform root)
        {
            Vector4[] beds = { new Vector4(-2f, 8f, 22.5f, 29f), new Vector4(-30f, -18f, 33f, 40f), new Vector4(18f, 30f, 44.5f, 52f) };   // x0, x1, z0, z1（第 0、1、2 層）
            for (int k = 0; k < beds.Length; k++)
            {
                var b = beds[k];
                float y = Heights[k];
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3((b.x + b.y) * 0.5f, y + 0.15f, (b.z + b.w) * 0.5f), new Vector3(b.y - b.x, 0.3f, b.w - b.z), Soil);
                for (float z = b.z + 0.7f; z < b.w - 0.4f; z += 1.2f)
                    for (float x = b.x + 0.6f; x < b.y - 0.4f; x += 0.9f)
                        WorldBuilder.Part(PrimitiveType.Sphere, root, new Vector3(x, y + 0.45f, z), new Vector3(0.6f, 0.45f, 0.6f), Mathf.FloorToInt(x * 3f + z) % 3 == 0 ? CropLight : Crop);
            }
        }

        /// <summary>東邊岩壁的瀑布：水幕＋往下流的水紋，底下水花、一條淺溪流到池塘（淺溪不擋路）</summary>
        static void BuildFalls(Transform root)
        {
            Vector3 p = FallPos;
            var fall = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(p.x, FallH * 0.5f, p.z - 0.2f), new Vector3(3.2f, FallH, 0.4f), WaterCol);
            fall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fall.AddComponent<MountainFalls>().height = FallH;
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(p.x, FallH + 0.15f, p.z + 2f), new Vector3(3.2f, 0.3f, 4f), WaterCol);   // 岩壁頂上的出水口
            for (int k = 0; k < 4; k++)
                WorldBuilder.Part(PrimitiveType.Sphere, root, new Vector3(p.x - 1.5f + k, 0.4f, p.z - 0.8f), new Vector3(1.6f, 0.8f, 1.2f), Foam);
            float pondEdge = (MapRegistry.Current != null ? MapRegistry.Current.pond.z : 8f) + EnvironmentArt.PondRadius - 0.5f;
            if (pondEdge < p.z - 0.5f)
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(p.x, 0.03f, (pondEdge + p.z) * 0.5f), new Vector3(2.6f, 0.04f, p.z - pondEdge), WaterCol);
        }

        /// <summary>遠方的雪山：方塊的一個角朝上 = 金字塔形的山頭，頂上一個小一點的白色山頭當積雪（不投影）</summary>
        static void BuildPeaks(Transform root)
        {
            var peaks = new GameObject("Peaks").transform;
            peaks.SetParent(root, false);
            peaks.localScale = new Vector3(1f, 1.3f, 0.7f);   // 拉高、前後壓扁，比較像山峰
            Vector3[] spots = { new Vector3(-150f, 120f, 80f), new Vector3(-80f, 105f, 70f), new Vector3(-15f, 125f, 95f), new Vector3(55f, 110f, 75f), new Vector3(125f, 125f, 85f), new Vector3(190f, 140f, 70f) };   // x, z, 大小
            if (MeshyProps.Has("snow_mountain"))
            {
                // Meshy 雪山（放在 root 底下，不跟著 Peaks 的壓扁縮放）：位置照原本（x, z），山頂高度照原本（約 0.87 倍大小），
                // 往下沉 0.25 倍；細緻的一面朝鏡頭，混 15% 霧色、不投影
                foreach (var s in spots)
                    EnvironmentArt.FarFogged(MeshyProps.Spawn("snow_mountain", root, new Vector3(s.x, -s.z * 0.25f, s.y), 180f + s.x % 25f, new Vector3(0f, s.z * 1.1f, 0f), false), 0.15f);
                return;
            }
            var tip = Quaternion.FromToRotation(new Vector3(1f, 1f, 1f).normalized, Vector3.up);
            foreach (var s in spots)
            {
                Vector3 c = new Vector3(s.x, -s.z * 0.2f, s.y / 0.7f);
                Vector3 apex = c + Vector3.up * s.z * 0.866f;
                Peak(peaks, c, s.z, tip, PeakRock);
                float cap = s.z * 0.36f * 1.04f;
                Peak(peaks, apex + Vector3.up * (s.z * 0.01f) - Vector3.up * cap * 0.866f, cap, tip, Snow);
            }
        }

        static void Peak(Transform parent, Vector3 pos, float size, Quaternion rot, Color c)
        {
            var go = WorldBuilder.Part(PrimitiveType.Cube, parent, pos, Vector3.one * size, c, rot);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>瀑布的水流：幾條淺色水紋從上往下流（不用貼圖）</summary>
    public class MountainFalls : MonoBehaviour
    {
        public float height = 15f, speed = 7f;
        readonly List<Transform> streaks = new List<Transform>();
        readonly List<float> offs = new List<float>();

        void Start()
        {
            // 水幕是放大過的方塊，水紋放在旁邊另一個物件裡，才不會跟著被拉長
            var holder = new GameObject("Streaks").transform;
            holder.SetParent(transform.parent, false);
            holder.position = new Vector3(transform.position.x, 0f, transform.position.z - transform.lossyScale.z * 0.5f - 0.03f);
            float w = transform.lossyScale.x;
            for (int i = 0; i < 7; i++)
            {
                var s = WorldBuilder.Part(PrimitiveType.Cube, holder, Vector3.zero, new Vector3(0.18f, 2.2f + (i % 3) * 0.8f, 0.04f), new Color(0.90f, 0.95f, 0.97f));
                s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s.transform.localPosition = new Vector3((i / 6f - 0.5f) * (w - 0.5f), 0f, 0f);
                streaks.Add(s.transform);
                offs.Add(i * 2.3f);
            }
        }

        void Update()
        {
            float span = Mathf.Max(1f, height - 2.4f);
            for (int i = 0; i < streaks.Count; i++)
            {
                var lp = streaks[i].localPosition;
                lp.y = 1.2f + span - Mathf.Repeat(Time.time * speed + offs[i], span);
                streaks[i].localPosition = lp;
            }
        }
    }
}
