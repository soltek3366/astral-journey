using UnityEngine;

namespace AstralJourney
{
    /// <summary>一個怪物生成區：中心 (x, z)、半徑 minR～maxR 的環形範圍</summary>
    public class SpawnDef
    {
        public string monster;
        public int count;
        public float x, z, minR, maxR, respawn;

        public SpawnDef(string monster, int count, float x, float z, float minR, float maxR, float respawn)
        {
            this.monster = monster; this.count = count; this.x = x; this.z = z;
            this.minR = minR; this.maxR = maxR; this.respawn = respawn;
        }
    }

    /// <summary>傳送點：放在第 road 條路、離路起點 along 公尺處；走進去會到 toMap 的第 toPortal 個傳送點旁邊</summary>
    public class PortalDef
    {
        public int road;
        public float along;
        public string toMap;
        public int toPortal;

        public PortalDef(int road, float along, string toMap, int toPortal)
        {
            this.road = road; this.along = along; this.toMap = toMap; this.toPortal = toPortal;
        }
    }

    /// <summary>一張地圖的設定</summary>
    public class MapDef
    {
        public string id, name;
        public bool town;              // 有城牆、房屋、NPC
        public int seed;               // 樹、石頭、花的亂數種子（不同地圖長得不一樣）
        public Vector3 pond;           // 小池塘中心
        public Vector3 start;          // 沒有其他位置可用時出現的地方
        public double[][] roads;       // 泥土路：{ 起點 x, z, 方向 dx, dz }
        public SpawnDef[] spawns;
        public PortalDef[] portals;
        public string scene;           // 特別場景：null = 一般地圖，"harbor" = 燈塔港，"forest" = 森林樹屋村，"mountain" = 山上石屋村
        public Color fog;              // 霧和地平線的顏色；alpha = 0 時用預設的暖灰色
        public int stage;              // 第幾關的地圖（StageManager 控制流程），0 = 不是關卡
        public int trees;              // 樹的數量，0 = 一般（80 棵）
        public float hour;             // 固定在幾點（黃昏的關卡），0 = 跟著遊戲時間
    }

    /// <summary>所有地圖的設定，以及目前在哪張地圖</summary>
    public static class MapRegistry
    {
        public const string Town = "town";

        /// <summary>目前的地圖（GameManager 蓋世界之前用 Select 決定）</summary>
        public static MapDef Current { get; private set; }

        static MapDef[] maps;

        static void Ensure()
        {
            if (maps != null) return;
            var town = new MapDef
            {
                id = Town, name = "微風湖畔", town = true, seed = 1234,
                pond = new Vector3(-46f, 0f, -42f), start = new Vector3(0f, 0f, -4f),
                roads = TownLayout.Gates,   // 四座城門出城的路（南、北、西、東）
                // 城牆外；越外圍越強（和原本 WorldBuilder 裡的數字相同）
                spawns = new[]
                {
                    new SpawnDef("puru", 12, 0f, 0f, 40f, 54f, 8f),
                    new SpawnDef("meadow_rabbit", 7, 0f, 0f, 40f, 54f, 10f),
                    new SpawnDef("green_worm", 7, 0f, 0f, 40f, 54f, 10f),
                    new SpawnDef("big_fly", 6, 0f, 0f, 42f, 56f, 12f),
                    new SpawnDef("orange_puru", 5, 0f, 0f, 42f, 56f, 12f),
                    new SpawnDef("boar_cub", 5, 0f, 0f, 44f, 58f, 15f),
                    new SpawnDef("grasshopper", 5, 0f, 0f, 46f, 58f, 15f),
                    new SpawnDef("wolf", 5, -42f, 42f, 0f, 12f, 20f),
                    new SpawnDef("angel_puru", 1, 44f, 44f, 0f, 4f, 120f),
                },
                // 東門出城 18 公尺 → 東方草原；西門 → 燈塔港；北門 → 森林樹屋村；南門 → 山上石屋村（順序不要改，換地圖測試照編號用）
                portals = new[] { new PortalDef(3, 18f, "east_field", 0), new PortalDef(2, 18f, HarborScene.Id, 0), new PortalDef(1, 18f, ForestScene.Id, 0), new PortalDef(0, 18f, MountainScene.Id, 0) },
            };
            var field = new MapDef
            {
                id = "east_field", name = "東方草原", town = false, seed = 5678,
                pond = new Vector3(22f, 0f, -30f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },   // 從西邊地圖外進來，一路往東
                spawns = new[]
                {
                    new SpawnDef("puru", 6, 0f, 0f, 8f, 50f, 8f),
                    new SpawnDef("meadow_rabbit", 6, 0f, 0f, 8f, 50f, 10f),
                    new SpawnDef("big_fly", 6, 10f, 0f, 10f, 46f, 12f),
                    new SpawnDef("boar_cub", 8, 15f, 0f, 10f, 42f, 15f),
                    new SpawnDef("grasshopper", 8, 15f, 0f, 10f, 42f, 15f),
                    new SpawnDef("wolf", 6, 36f, 36f, 0f, 14f, 20f),
                },
                portals = new[] { new PortalDef(0, 10f, Town, 0) },   // 西邊路口
            };
            var harbor = new MapDef
            {
                id = HarborScene.Id, name = "燈塔港", town = false, seed = 2468, scene = HarborScene.Id,
                pond = new Vector3(-38f, 0f, -26f),
                roads = new[] { new[] { 0.0, -64, 0, 1 } },   // 從南邊地圖外進來，往北到碼頭廣場
                spawns = new[]   // 南邊草地的弱怪（廣場、碼頭沒有怪）
                {
                    new SpawnDef("puru", 6, 0f, -28f, 8f, 22f, 8f),
                    new SpawnDef("orange_puru", 5, 0f, -28f, 8f, 22f, 10f),
                    new SpawnDef("green_worm", 4, 0f, -28f, 8f, 22f, 10f),
                },
                portals = new[] { new PortalDef(0, 10f, Town, 1) },   // 南邊路口 → 城鎮西門外
                fog = new Color(0.62f, 0.68f, 0.76f),                // 海邊偏藍的灰色霧
            };
            var forest = new MapDef
            {
                id = ForestScene.Id, name = "森林樹屋村", town = false, seed = 3579, scene = ForestScene.Id,
                pond = new Vector3(34f, 0f, -34f),
                roads = new[] { new[] { 0.0, -64, 0, 1 } },   // 從南邊地圖外進來，往北穿過村子中央的空地
                spawns = new[]   // 空地外圍的森林（空地裡沒有怪）
                {
                    new SpawnDef("puru", 5, 0f, 8f, 26f, 48f, 8f),
                    new SpawnDef("meadow_rabbit", 5, 0f, 8f, 26f, 48f, 10f),
                    new SpawnDef("green_worm", 5, 0f, 8f, 26f, 48f, 10f),
                    new SpawnDef("big_fly", 5, 0f, 8f, 28f, 48f, 12f),
                    new SpawnDef("boar_cub", 4, 0f, 8f, 30f, 48f, 15f),
                },
                portals = new[] { new PortalDef(0, 10f, Town, 2) },   // 南邊路口 → 城鎮北門外
                fog = new Color(0.52f, 0.60f, 0.50f),                // 森林偏綠的灰色霧
            };
            var mountain = new MapDef
            {
                id = MountainScene.Id, name = "山上石屋村", town = false, seed = 4680, scene = MountainScene.Id,
                pond = new Vector3(44f, 0f, 8f),                // 東邊瀑布下面的池塘
                roads = new[] { new[] { 0.0, -64, 0, 1 } },   // 從南邊地圖外進來，往北到石板廣場
                spawns = new[]   // 南邊草地（廣場、梯田沒有怪）
                {
                    new SpawnDef("puru", 5, 0f, -32f, 6f, 24f, 8f),
                    new SpawnDef("grasshopper", 5, 0f, -32f, 6f, 24f, 12f),
                    new SpawnDef("boar_cub", 4, 0f, -32f, 8f, 24f, 15f),
                    new SpawnDef("wolf", 3, -36f, -36f, 0f, 10f, 20f),
                },
                portals = new[] { new PortalDef(0, 10f, Town, 3) },   // 南邊路口 → 城鎮南門外
                fog = new Color(0.66f, 0.72f, 0.80f),                // 山上偏藍的灰色霧
            };
            // 對戰競技場（MatchManager）：三路都有小怪，中間是空地
            var arena = new MapDef
            {
                id = MatchManager.ArenaId, name = "對戰競技場", town = false, seed = 8642,
                pond = new Vector3(0f, 0f, -50f), start = MatchManager.BasePos(MatchManager.Blue),
                roads = new[] { new[] { -64.0, 21, 1, 0 }, new[] { -64.0, -21, 1, 0 } },
                spawns = new[]
                {
                    new SpawnDef("puru", 3, -34f, 18f, 0f, 4f, 9f), new SpawnDef("puru", 3, 34f, 18f, 0f, 4f, 9f),
                    new SpawnDef("puru", 3, -34f, -18f, 0f, 4f, 9f), new SpawnDef("puru", 3, 34f, -18f, 0f, 4f, 9f),
                    new SpawnDef("meadow_rabbit", 4, 0f, 24f, 0f, 6f, 10f), new SpawnDef("meadow_rabbit", 4, 0f, -24f, 0f, 6f, 10f),
                    new SpawnDef("boar_cub", 2, -14f, 0f, 0f, 4f, 14f), new SpawnDef("boar_cub", 2, 14f, 0f, 0f, 4f, 14f),
                    new SpawnDef("grasshopper", 2, 0f, 4f, 0f, 5f, 16f), new SpawnDef("grasshopper", 2, 0f, -4f, 0f, 5f, 16f),
                },
                portals = new PortalDef[0],
            };
            // 第 1 關：由西往東的草原路線，小怪和魔王由 StageManager 生出來
            var stage1 = new MapDef
            {
                id = "stage1", name = "風車村", town = false, seed = 1357, stage = 1,
                pond = new Vector3(-12f, 0f, 36f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
            };
            // 第 2 關：陽光草原；第 3 關：路邊有樹屋的密林
            var stage2 = new MapDef
            {
                id = "stage2", name = "東方草原", town = false, seed = 5791, stage = 2,
                pond = new Vector3(22f, 0f, 36f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.84f, 0.77f, 0.58f),
            };
            var stage3 = new MapDef
            {
                id = "stage3", name = "森林樹屋村", town = false, seed = 3791, stage = 3, trees = 150,
                pond = new Vector3(-8f, 0f, -38f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.46f, 0.58f, 0.44f),
            };
            // 第 4 關：黃昏的碼頭；第 5 關：白天的雪山石屋村
            var stage4 = new MapDef
            {
                id = "stage4", name = "黃昏的燈塔港", town = false, seed = 2469, stage = 4, hour = 18.4f,
                pond = new Vector3(-8f, 0f, -40f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.86f, 0.58f, 0.45f),
            };
            var stage5 = new MapDef
            {
                id = "stage5", name = "山上石屋村", town = false, seed = 4681, stage = 5, hour = 10f,
                pond = new Vector3(20f, 0f, -40f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.70f, 0.78f, 0.88f),
            };
            // 第 6 關：深夜起霧的森林；第 7 關：暴風雨的港口
            var stage6 = new MapDef
            {
                id = "stage6", name = "深夜的森林", town = false, seed = 6137, stage = 6, trees = 150, hour = 23f,
                pond = new Vector3(14f, 0f, -38f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.30f, 0.42f, 0.44f),
            };
            var stage7 = new MapDef
            {
                id = "stage7", name = "暴風雨的港口", town = false, seed = 7253, stage = 7, hour = 19.6f,
                pond = new Vector3(-8f, 0f, -40f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.36f, 0.42f, 0.50f),
            };
            // 第 8 關：下雪的山頂；第 9 關：雲上的祭壇；第 10 關：沒有白天的城（景物在 StageDecorLate.cs）
            var stage8 = new MapDef
            {
                id = "stage8", name = "雪山山頂", town = false, seed = 8311, stage = 8, hour = 11f,
                pond = new Vector3(0f, 0f, -90f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.80f, 0.87f, 0.95f),
            };
            var stage9 = new MapDef
            {
                id = "stage9", name = "天空祭壇", town = false, seed = 9127, stage = 9, hour = 8.5f,
                pond = new Vector3(0f, 0f, -90f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.84f, 0.90f, 0.98f),
            };
            var stage10 = new MapDef
            {
                id = "stage10", name = "魔王城", town = false, seed = 10061, stage = 10, hour = 23.9f,
                pond = new Vector3(0f, 0f, -90f), start = new Vector3(-48f, 0f, 0f),
                roads = new[] { new[] { -64.0, 0, 1, 0 } },
                spawns = new SpawnDef[0], portals = new PortalDef[0],
                fog = new Color(0.15f, 0.12f, 0.27f),
            };
            var all = new System.Collections.Generic.List<MapDef> { town, field, harbor, forest, mountain, arena, stage1, stage2, stage3, stage4, stage5, stage6, stage7, stage8, stage9, stage10 };
            all.AddRange(StoryScene.Maps());   // 新故事的地圖（第 28 批）
            maps = all.ToArray();
            field.start = ArrivalPos(field, 0);
            harbor.start = ArrivalPos(harbor, 0);
            forest.start = ArrivalPos(forest, 0);
            mountain.start = ArrivalPos(mountain, 0);
        }

        public static MapDef Get(string id)
        {
            Ensure();
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var m in maps) if (m.id == id) return m;
            return null;
        }

        /// <summary>找不到的地圖代號（例如舊存檔沒有這個欄位）一律當成微風湖畔</summary>
        public static string Normalize(string id)
        {
            return Get(id) != null ? id : Town;
        }

        /// <summary>決定目前的地圖（蓋世界之前呼叫）</summary>
        public static MapDef Select(string id)
        {
            Current = Get(id) ?? Get(Town);
            TownLayout.Enabled = Current.town;
            return Current;
        }

        /// <summary>第 i 個傳送點的位置（在路中央）</summary>
        public static Vector3 PortalPos(MapDef m, int i)
        {
            var p = m.portals[i];
            return EnvironmentArt.RoadPoint(m.roads, p.road, p.along);
        }

        /// <summary>從別張地圖傳送過來時出現的位置：傳送點往地圖內側 5 公尺的路上</summary>
        public static Vector3 ArrivalPos(MapDef m, int i)
        {
            var p = m.portals[i];
            Vector3 a = EnvironmentArt.RoadPoint(m.roads, p.road, p.along - 5f);
            Vector3 b = EnvironmentArt.RoadPoint(m.roads, p.road, p.along + 5f);
            return Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.z)) <= Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.z)) ? a : b;
        }

        /// <summary>這個位置離目前地圖的傳送點是不是在 r 公尺內</summary>
        public static bool NearPortal(Vector3 pos, float r)
        {
            if (Current == null) return false;
            for (int i = 0; i < Current.portals.Length; i++)
            {
                Vector3 d = pos - PortalPos(Current, i);
                d.y = 0f;
                if (d.sqrMagnitude < r * r) return true;
            }
            return false;
        }
    }
}
