using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新故事的地圖（第 28 批）：星落村、村外小徑。x 往東、z 往北，鏡頭從南邊看，所以每一棟房子的門都朝南。
    /// 沒有傳送門：走到路的盡頭（Edges）就到下一張地圖。
    /// </summary>
    public static class StoryScene
    {
        public const string Village = "starfall", Trail = "starfall_trail";
        public static readonly Vector3 InnDoor = new Vector3(21f, 0f, -13.2f), HomeDoor = new Vector3(-20f, 0f, 26.6f);

        public static bool Is(string id) { return id == Village || id == Trail; }
        public static bool On { get { return MapRegistry.Current != null && Is(MapRegistry.Current.id); } }
        static bool V { get { return MapRegistry.Current.id == Village; } }

        /// <summary>路的盡頭：走到這裡會到哪一張地圖的哪裡</summary>
        public class Edge
        {
            public string map, to, sign;    // 在哪張地圖、去哪張地圖（null = 還不能去）、路牌上的字
            public Vector3 at, arrive;      // 路口、到了以後站的地方
            public float yaw;               // 到了以後面向哪邊
        }
        public static readonly Edge[] Edges =
        {
            new Edge { map = Village, to = Trail, sign = "村外小徑", at = new Vector3(58f, 0f, 2f), arrive = new Vector3(-50.5f, 0f, 2f), yaw = 90f },
            new Edge { map = Trail, to = Village, sign = "星落村", at = new Vector3(-58f, 0f, 2f), arrive = new Vector3(50.5f, 0f, 2f), yaw = 270f },
            new Edge { map = Trail, to = null, sign = "迷霧森林", at = new Vector3(58f, 0f, 3f) },
        };

        public static MapDef[] Maps()
        {
            return new[]
            {
                new MapDef { id = Village, name = "星落村", seed = 2801, scene = Village, trees = 46, pond = new Vector3(6f, 0f, -47f), start = new Vector3(0f, 0f, -8f), roads = new double[0][], spawns = new SpawnDef[0], portals = new PortalDef[0], fog = new Color(0.80f, 0.80f, 0.72f) },
                new MapDef
                {
                    id = Trail, name = "村外小徑", seed = 2802, scene = Trail, trees = 105, pond = new Vector3(-34f, 0f, -34f), start = new Vector3(-50f, 0f, 2f), roads = new double[0][], portals = new PortalDef[0], fog = new Color(0.72f, 0.78f, 0.70f),
                    spawns = new[]   // 不會一直重生擋路：離開再回來才會有新的
                    {
                        new SpawnDef("meadow_rabbit", 4, -30f, 24f, 0f, 9f, 1e6f), new SpawnDef("puru", 4, 26f, 26f, 0f, 10f, 1e6f),
                        new SpawnDef("boar_cub", 3, 22f, -20f, 0f, 9f, 1e6f), new SpawnDef("meadow_rabbit", 3, -8f, -26f, 0f, 8f, 1e6f),
                    },
                },
            };
        }

        // ───────────────────────── 路、石板、河 ─────────────────────────

        static readonly float[,] villageRoads =
        {
            { -44f, 2f, 64f, 2f, 1.9f }, { 0f, -34f, 0f, 27.5f, 1.8f }, { -21f, 6.6f, -21f, 2f, 1.3f }, { 21f, 6.6f, 21f, 2f, 1.3f },
            { -23f, -13.6f, 23f, -13.6f, 1.6f }, { 0f, 18f, -20f, 25.6f, 1.6f }, { -20f, 25.6f, -39f, 25.6f, 1.5f }, { 0f, 18f, 19f, 25.6f, 1.6f }, { 19f, 25.6f, 27f, 38f, 1.4f },
            { -34f, -34f, 16f, -34f, 1.7f }, { 6f, -34f, 6f, -39f, 1.2f },
        };
        static readonly float[,] trailRoads =
        {
            { -64f, 2f, -40f, 2f, 1.9f }, { -40f, 2f, -27f, -9f, 1.9f }, { -27f, -9f, -9f, -7f, 1.8f }, { -9f, -7f, 3f, 5f, 1.8f }, { 3f, 5f, 20f, 10f, 1.9f }, { 20f, 10f, 34f, 3f, 1.9f }, { 34f, 3f, 64f, 3f, 1.8f },
            { -18f, -8f, -16f, 0f, 1.2f }, { 9f, 7f, 12f, -1f, 1.3f },
        };

        public const float RiverX = 36f, RiverHalf = 2.7f, BridgeZ = 2f, Square = 12f;
        public static bool River { get { return On && V; } }

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static float Along(float[,] r, int i, float x, float z)
        {
            float dx = r[i, 2] - r[i, 0], dz = r[i, 3] - r[i, 1], t = Mathf.Clamp01(((x - r[i, 0]) * dx + (z - r[i, 1]) * dz) / (dx * dx + dz * dz));
            float ex = x - r[i, 0] - dx * t, ez = z - r[i, 1] - dz * t;
            return Mathf.Sqrt(ex * ex + ez * ez);
        }

        /// <summary>泥土路：0 = 草地，1 = 路中央</summary>
        public static float Path(float x, float z)
        {
            var r = V ? villageRoads : trailRoads;
            float edge = (Mathf.PerlinNoise(x * 0.45f + 50f, z * 0.45f + 50f) - 0.5f) * 1.1f, best = 0f;
            for (int i = 0; i < r.GetLength(0); i++) best = Mathf.Max(best, 1f - SS(r[i, 4] - 0.7f, r[i, 4] + 0.6f, Along(r, i, x, z) + edge));
            return best;
        }

        /// <summary>廣場、小祠前的石板（1 = 石板），n = 邊緣的不規則</summary>
        public static float Paved(float x, float z, float n)
        {
            if (!V) return 0f;
            float a = 1f - SS(Square - 0.4f, Square + 0.5f, Mathf.Sqrt(x * x + z * z) + (n - 0.5f) * 1.6f);
            float b = 1f - SS(3.6f, 4.3f, Mathf.Sqrt((x - 19f) * (x - 19f) + (z - 29.4f) * (z - 29.4f)) + (n - 0.5f) * 1.2f);
            return Mathf.Max(a, b);
        }

        public static List<Rect> Holes()
        {
            var l = new List<Rect>();
            if (River) l.Add(new Rect(RiverX - RiverHalf, -EnvironmentArt.GroundHalf, RiverHalf * 2f, EnvironmentArt.GroundHalf + 60f));
            return l;
        }

        // 房子、田、羊圈佔的地方：中心 x、z、半徑（自然景物不會長在裡面）
        static readonly float[,] villageKeep = { { -21f, 10f, 6f }, { -21f, -8f, 6f }, { 21f, 10f, 6f }, { 21f, -9f, 10f }, { 0f, 31f, 10f }, { -20f, 31f, 6f }, { -39f, 32f, 7f }, { 19f, 31f, 6f }, { -34f, -28f, 6f }, { -15f, -28f, 6f }, { 15f, -28f, 6f }, { 0f, 0f, 15f }, { 28f, 47f, 9f }, { 49f, 2f, 6f }, { 6f, -40f, 3f } };
        static readonly float[,] trailKeep = { { -14f, 6f, 9f }, { 13f, -3f, 6f }, { -46f, 2f, 13f }, { 46f, 2f, 12f } };

        /// <summary>蓋了東西的地方：不長樹、草叢、石頭</summary>
        public static bool Built(float x, float z, float margin)
        {
            if (V)
            {
                if (Mathf.Abs(x - RiverX) < RiverHalf + 1.2f + margin) return true;
                if (x > -53f - margin && x < -35f + margin && z > -13f - margin && z < 19f + margin) return true;   // 麥田、菜園
            }
            var k = V ? villageKeep : trailKeep;
            for (int i = 0; i < k.GetLength(0); i++) { float dx = x - k[i, 0], dz = z - k[i, 1], r = k[i, 2] + margin; if (dx * dx + dz * dz < r * r) return true; }
            return Paved(x, z, 0.5f) > 0.05f;
        }

        /// <summary>這裡種樹會不會擋到北邊的路（鏡頭從南邊看過去）</summary>
        public static bool Hides(float x, float z) { for (float d = 3f; d <= 9f; d += 2f) if (Path(x, z + d) > 0.2f || (V && Paved(x, z + d, 0.5f) > 0.2f)) return true; return false; }

        /// <summary>這段岩壁在路口上（side：1 南、2 東、3 西）</summary>
        public static bool Gap(int side, float t)
        {
            foreach (var e in Edges)
                if (e.map == MapRegistry.Current.id && (side == 2 && e.at.x > 0f || side == 3 && e.at.x < 0f) && Mathf.Abs(t - e.at.z) < 5f) return true;
            return false;
        }

        // ───────────────────────── 佈置 ─────────────────────────

        static TownFader fader;
        static Transform root;

        static GameObject Put(string name, float x, float z, float yaw, float h, float block = 0f, float y = 0f)
        {
            var go = MeshyProps.Spawn(name, root, new Vector3(x, y, z), yaw, new Vector3(0f, h, 0f), false);
            if (go == null) return null;
            if (fader != null) fader.Add(go);
            if (block > 0f) Obstacles.AddCircle(x, z, block);
            return go;
        }

        /// <summary>自己做的小東西（招牌、籬笆……）：正面朝 +z，所以 yaw 180 = 面向鏡頭</summary>
        static GameObject Prop(string name, float x, float z, float yaw, float h, float block = 0f) { return Put("prop_" + name, x, z, yaw, h, block); }

        /// <summary>一棟房子：門朝南；kind = 店的種類（室內擺設用），title = 門口的提示</summary>
        static void House(string model, float x, float z, float h, string title, string kind, float hx, float hz, float smoke = 0f)
        {
            var go = Put(model, x, z, 180f, h);
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)      // 碰撞照模型真正的大小，屋簷可以走到下面
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                hx = b.extents.x * 0.92f; hz = b.extents.z * 0.84f;
            }
            Obstacles.AddBox(x, z, 0f, hx, hz);
            int had = Rooms.Doors.Count;
            Rooms.AddHouse(go);
            if (Rooms.Doors.Count > had) { var d = Rooms.Doors[Rooms.Doors.Count - 1]; d.name = title; d.kind = kind; }
            foreach (float s in new[] { -1f, 1f }) TownLights.Windows.Add(new Vector3(x + s * hx * 0.62f, h * 0.30f, z - hz - 0.1f));
            if (smoke != 0f) TownLights.Chimneys.Add(new Vector3(x + smoke, h * 0.94f, z));
        }

        static void Lamp(float x, float z) { Put("lamp", x, z, 180f, 3.4f, 0.25f); TownLights.Lanterns.Add(new Vector3(x, 2.85f, z)); }

        /// <summary>一段籬笆（從 a 到 b），擋路</summary>
        static void Fence(float ax, float az, float bx, float bz)
        {
            Vector3 a = new Vector3(ax, 0f, az), b = new Vector3(bx, 0f, bz);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.45f));
            float yaw = Quaternion.LookRotation(b - a).eulerAngles.y - 90f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = Vector3.Lerp(a, b, (i + 0.5f) / n);
                var go = MeshyProps.Spawn("prop_fence", root, c, yaw, new Vector3((b - a).magnitude / n + 0.12f, 0f, 0f), false);
                if (go != null && fader != null) fader.Add(go);
            }
            Vector3 m = (a + b) * 0.5f;
            Obstacles.AddBox(m.x, m.z, yaw, (b - a).magnitude * 0.5f, 0.12f);
        }

        /// <summary>路牌：按 F 看上面寫什麼</summary>
        static void Sign(float x, float z, string text)
        {
            Prop("signpost", x, z, 180f, 2.7f, 0.3f);
            ChapterSpot.Create(root, new Vector3(x, 0f, z), "", "看看路牌", () => GameUI.Whisper(text));
        }

        public static void Build(Transform world)
        {
            root = world;
            fader = world.gameObject.AddComponent<TownFader>();
            if (V) BuildVillage(); else BuildTrail();
            TownLights.Create(world);
        }

        static void BuildVillage()
        {
            BuildRiver();

            // ── 店和住家 ──
            // 第 33 批：門比人高一個頭（約 3.1 公尺），一樓、二樓都站得下人；房子變大，所以往後退一點，門口的位置差不多
            House("house_a", -21f, 10.8f, 11.4f, "鐵鎚與星（武器店）", "weapon", 2.9f, 2.6f, 1.9f);
            House("house_b", -21f, -6.6f, 12.0f, "厚皮防具（防具店）", "armor", 2.8f, 2.5f);
            House("house_b", 21f, 11.8f, 12.0f, "小瓶子雜貨（道具店）", "item", 2.8f, 2.5f);
            House("house_c", 21f, -7.4f, 8.4f, "晚安旅店", "inn", 4.0f, 3.0f, 1.8f);
            House("house_c", 0f, 32.6f, 8.6f, "村長的家", "chief", 4.0f, 3.0f, -1.8f);
            House("house_b", -20f, 32.6f, 11.8f, "艾倫的家", "home", 2.7f, 2.4f);
            House("house_a", -34f, -27.0f, 11.2f, "老鐸的家", "farmer", 2.8f, 2.5f, 1.8f);
            House("house_b", -15f, -26.2f, 11.8f, "米拉的家", "tailor", 2.7f, 2.4f);
            House("house_a", 15f, -27.0f, 11.2f, "薇拉的家", "hunter", 2.8f, 2.5f);
            var mill = Put("windmill", -39f, 32f, 180f, 14.6f, 4.0f);
            if (mill != null) { MillBlades.Attach(mill); if (MillBlades.Now != null) MillBlades.Now.Speed = 22f; Rooms.AddHouse(mill); Rooms.Doors[Rooms.Doors.Count - 1].name = "風車磨坊"; }

            // ── 招牌（形狀看得出賣什麼） ──
            Prop("sign_sword", -17.4f, 6.2f, 180f, 3.4f, 0.3f); Prop("sign_shield", -17.4f, -11.6f, 180f, 3.4f, 0.3f);
            Prop("sign_bottle", 17.2f, 6.2f, 180f, 3.4f, 0.3f); Prop("sign_bed", 16.2f, -11.8f, 180f, 3.4f, 0.3f);
            Prop("anvil", -24.8f, 6.0f, 150f, 1.15f, 0.65f); Put("barrel", -25.2f, 7.4f, 20f, 1.2f, 0.5f);
            Prop("armorstand", -24.9f, -11.8f, 170f, 2.0f, 0.5f); Put("crate", 24.9f, 6.6f, 12f, 1.05f, 0.6f); Put("barrel", 25.4f, 7.9f, 60f, 1.2f, 0.5f);
            Put("bench", 26.8f, -12.0f, 180f, 1.0f, 0.8f);

            // ── 廣場 ──
            var f = Put("fountain", 0f, 0f, 0f, 3.6f, 2.5f);
            if (f == null) Obstacles.AddCircle(0f, 0f, 2f);
            Put("stall_red", -8.6f, 7.0f, 150f, 3.2f, 1.7f); Put("stall_green", 8.6f, 7.0f, 210f, 3.2f, 1.7f);
            foreach (float x in new[] { -6.6f, 6.6f })
                foreach (float z in new[] { 11.4f, -10.4f })
                {
                    Prop("garland", x, z, 180f, 4.4f);
                    Obstacles.AddCircle(x - 3.26f, z, 0.3f); Obstacles.AddCircle(x + 3.26f, z, 0.3f);
                    TownLights.Lanterns.Add(new Vector3(x, 2.7f, z - 0.2f));
                }
            foreach (float a in new[] { 25f, 155f, 205f, 335f }) { float x = Mathf.Cos(a * Mathf.Deg2Rad) * 10.6f, z = Mathf.Sin(a * Mathf.Deg2Rad) * 10.6f; Put("bench", x, z, 90f - a + 180f, 1.0f, 0.8f); }
            foreach (float a in new[] { 60f, 120f, 240f, 300f }) { float x = Mathf.Cos(a * Mathf.Deg2Rad) * 4.6f, z = Mathf.Sin(a * Mathf.Deg2Rad) * 4.6f; Put("flowerbed", x, z, a, 0.75f, 0.75f); }

            // ── 村長家、艾倫家、小祠 ──
            Prop("herbrack", 6.6f, 27.6f, 180f, 1.7f); Obstacles.AddBox(6.6f, 27.6f, 0f, 1.25f, 0.5f);
            Put("flowerbed", -5.2f, 28f, 0f, 0.8f, 0.8f); Put("bench", -23.8f, 27.6f, 180f, 1.0f, 0.8f); Put("flowerbed", -16.4f, 28f, 30f, 0.8f, 0.8f);
            Prop("shrine", 19f, 31.4f, 180f, 4.9f); Obstacles.AddBox(19f, 31.4f, 0f, 1.75f, 1.5f);
            TownLights.Lanterns.Add(new Vector3(19f, 2.2f, 30.2f));
            Put("flowerbed", 15.6f, 30.6f, 0f, 0.8f, 0.8f); Put("flowerbed", 22.4f, 30.6f, 50f, 0.8f, 0.8f);
            Put("cart", -33.2f, 28.4f, 240f, 1.9f, 1.4f); Put("barrel", -44.2f, 27.6f, 0f, 1.2f, 0.5f);

            // ── 觀星丘 ──
            Put("hill", 27.4f, 52.4f, 200f, 4.2f, 4.2f); Put("log_bench", 27.2f, 44.2f, 180f, 0.8f, 0.7f); Put("log_bench", 30.6f, 43.4f, 195f, 0.8f, 0.7f); Put("tree_oak", 20.4f, 46.4f, 20f, 7.6f, 1.0f); Lamp(24.6f, 40.6f);

            // ── 麥田（中間有一條田埂）、菜園 ──
            foreach (float z in new[] { 5.6f, 12.4f, 15.4f }) for (int i = 0; i < 4; i++) Prop("wheat", -50.2f + i * 3.05f, z, i * 90f, 1.38f);
            Obstacles.AddBox(-45.6f, 5.6f, 0f, 6.3f, 1.5f); Obstacles.AddBox(-45.6f, 13.9f, 0f, 6.3f, 3.0f);
            for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++) Prop("crops", -47.6f + i * 3.8f, -3.6f - k * 2.9f, 180f, 0.74f);
            Obstacles.AddBox(-45.7f, -6.5f, 0f, 3.8f, 4.3f);
            Fence(-38.2f, 17.4f, -52.6f, 17.4f); Fence(-52.6f, 17.4f, -52.6f, -11.6f); Fence(-52.6f, -11.6f, -40.6f, -11.6f);
            Put("cart", -37.6f, -7.2f, 200f, 1.9f, 1.4f); Put("barrel", -38.6f, -10.4f, 0f, 1.2f, 0.5f);

            // ── 南邊的住家 ──
            Put("cart", -28.6f, -31.6f, 160f, 1.9f, 1.4f); Put("barrel", -38.4f, -31.6f, 0f, 1.2f, 0.5f);
            Prop("rolls", -10.6f, -30.6f, 180f, 1.9f); Obstacles.AddBox(-10.6f, -30.6f, 0f, 1.1f, 0.5f);
            Put("log_bench", 19.6f, -31.2f, 170f, 0.8f, 0.7f); Put("crate", 10.8f, -31.0f, 30f, 1.05f, 0.6f);
            Put("well", 6f, -29.0f, 180f, 3.0f, 1.3f); Put("bench", 11.8f, -41.6f, 220f, 1.0f, 0.8f);

            // ── 東邊的村口 ──
            var arch = Prop("arch", 47.5f, 2f, 90f, 5.8f);
            Obstacles.AddCircle(47.5f, 5.1f, 0.6f); Obstacles.AddCircle(47.5f, -1.1f, 0.6f);
            Sign(44.2f, 5.6f, "往東：村外小徑　　往西：星落村廣場");
            TownLights.Lanterns.Add(new Vector3(47.5f, 3.4f, 2f));

            foreach (var p in new[] { new Vector2(-13.4f, 4.8f), new Vector2(-30.6f, 4.8f), new Vector2(13.4f, 4.8f), new Vector2(31.2f, 5.0f), new Vector2(3.0f, 16.0f), new Vector2(-3.0f, -16.6f), new Vector2(13.4f, -16.4f), new Vector2(-12.6f, -16.4f), new Vector2(-9.0f, 24.6f), new Vector2(9.6f, 24.4f), new Vector2(3.2f, -31.4f), new Vector2(-24.4f, -36.6f), new Vector2(40.8f, -1.4f) }) Lamp(p.x, p.y);

            ChapterSpot.Create(root, new Vector3(19f, 0f, 28.4f), "", "在小祠前祈禱（存檔）", StoryTown.Pray);
            ChapterSpot.Create(root, new Vector3(28.8f, 0f, 42.6f), "", "看看天空", () => StoryTown.Say(new[] { "旁白|從這裡看得到整個天空。白天也有一顆星星亮著，很小，很固執。", "艾倫|……那是月亮掉下來以前，就在那裡的嗎？" }));
        }

        static void BuildRiver()
        {
            var wm = EnvironmentArt.WaterMaterial("River28", new Color(0.24f, 0.50f, 0.52f), new Color(0.10f, 0.30f, 0.38f), 0f, Vector3.zero, 1000f, 0f, 1f, 0.1f, 0.6f);
            var water = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(RiverX, -0.62f, -6f), new Vector3(RiverHalf * 2f, 0.02f, 132f), new Color(0.16f, 0.34f, 0.38f));
            if (wm != null) { wm.SetColor("_SkyTop", new Color(0.36f, 0.52f, 0.58f)); wm.SetColor("_SkyHorizon", new Color(0.56f, 0.62f, 0.56f)); water.GetComponent<Renderer>().sharedMaterial = wm; }
            var rng = new System.Random(77);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = RiverX + side * RiverHalf;
                WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x + side * 0.15f, -0.52f, -6f), new Vector3(0.3f, 1.0f, 132f), new Color(0.34f, 0.30f, 0.24f));
                for (float z = -56f; z < 57f; z += 1.9f + (float)rng.NextDouble() * 1.5f)
                {
                    if (Mathf.Abs(z - BridgeZ) < 4.4f) continue;
                    float k = (float)rng.NextDouble(), px = x + side * (0.15f + k * 0.5f);
                    if (k < 0.55f) Put("rock_cluster", px, z, k * 640f, 0.55f + k * 0.5f, 0f, -0.18f);
                    else if (k < 0.8f) Put("rock_boulder", px, z, k * 640f, 0.8f + k * 0.4f, 0f, -0.25f);
                    else Put("bush", px + side * 0.5f, z, k * 640f, 1.0f, 0f, -0.1f);
                }
            }
            var b = MeshyProps.Spawn("stone_bridge", root, new Vector3(RiverX, -1.35f, BridgeZ), 0f, new Vector3(11.2f, 0f, 0f), false);
            if (b != null) b.transform.localScale = Vector3.Scale(b.transform.localScale, new Vector3(1f, 0.42f, 0.78f));
            Obstacles.AddBox(RiverX, BridgeZ - 31f, 0f, RiverHalf + 0.4f, 28.4f);   // 橋以外的地方過不去
            Obstacles.AddBox(RiverX, BridgeZ + 31f, 0f, RiverHalf + 0.4f, 28.4f);
        }

        static void BuildTrail()
        {
            // ── 羊圈：羊全部擠在最裡面 ──
            Fence(-21f, 11f, -7f, 11f); Fence(-7f, 11f, -7f, 2.4f); Fence(-21f, 2.4f, -21f, 11f); Fence(-21f, 2.4f, -17.6f, 2.4f); Fence(-14.4f, 2.4f, -7f, 2.4f);
            float[,] sheep = { { -9.0f, 9.4f, 215f }, { -10.9f, 9.7f, 160f }, { -8.7f, 7.4f, 250f }, { -10.6f, 7.8f, 200f }, { -12.6f, 9.0f, 140f } };
            for (int i = 0; i < sheep.GetLength(0); i++)
            {
                var go = Prop("sheep", sheep[i, 0], sheep[i, 1], sheep[i, 2], 1.12f + i % 3 * 0.07f, 0.62f);
                if (go != null) go.AddComponent<Shiver>().phase = i * 1.7f;
            }
            Put("cart", -18.8f, 8.6f, 20f, 1.8f, 1.3f); Put("barrel", -19.8f, 5.0f, 0f, 1.1f, 0.5f);
            Sign(-13.4f, -4.4f, "往西：星落村　　往東：迷霧森林");

            // ── 休息的地方 ──
            Put("campfire", 13f, -4.2f, 0f, 0.9f, 0.8f); Put("log_bench", 10.4f, -4.6f, 90f, 0.8f, 0.7f); Put("log_bench", 15.6f, -4.6f, 270f, 0.8f, 0.7f); Put("crate", 16.4f, -1.9f, 20f, 0.95f, 0.55f);
            TownLights.Lanterns.Add(new Vector3(13f, 0.9f, -4.4f));
            ChapterSpot.Create(root, new Vector3(13f, 0f, -2.8f), "", "在營火旁邊休息", StoryTown.Rest);

            Put("rock_outcrop", -34f, 15.4f, 40f, 2.4f, 1.9f); Put("mushroom", 30f, -3.0f, 0f, 1.5f, 0.55f); Put("mushroom", 31.6f, -4.2f, 80f, 0.9f); Put("flowerbed", -31f, -14.6f, 0f, 0.8f, 0.8f); 
            // ── 村口外面的空地（第 31 批：格拉姆在這裡） ──
            Prop("arch", -57.2f, 2f, 90f, 5.8f); Obstacles.AddCircle(-57.2f, 5.1f, 0.6f); Obstacles.AddCircle(-57.2f, -1.1f, 0.6f); TownLights.Lanterns.Add(new Vector3(-57.2f, 3.4f, 2f));
            Lamp(-55.0f, 6.6f); Lamp(-55.0f, -2.8f); Put("log_bench", -48.6f, 13.4f, 170f, 0.8f, 0.7f);

            // ── 迷霧森林的入口：樹越來越密，霧從路的盡頭流出來 ──
            float[,] dark = { { 40f, 9.6f }, { 44.5f, 10.8f }, { 48.6f, 9.0f }, { 53f, 11f }, { 40.6f, -9.6f }, { 45f, -11.6f }, { 49.4f, -9.8f }, { 53.6f, -11.8f }, { 56f, 8.6f } };
            for (int i = 0; i < dark.GetLength(0); i++) Put(i % 3 == 0 ? "tree_oak" : "pine_tall", dark[i, 0], dark[i, 1], i * 77f, 8.2f + i % 4 * 0.9f, 0.85f);
            Sign(37.4f, 7.6f, "往東：迷霧森林。「起霧的時候不要一個人進去。」字被人描了好幾次。");
            Fog(new Vector3(55f, 1.2f, 3f), 26f, 12f); Fog(new Vector3(50f, 0.7f, 3f), 9f, 8f);
        }

        /// <summary>貼著地面慢慢飄的霧</summary>
        static void Fog(Vector3 at, float rate, float wide)
        {
            var mat = AmbientFx.Mat(AmbientFx.SoftDot, false);
            if (mat == null) return;
            var go = new GameObject("Fog"); go.transform.SetParent(root, false); go.transform.position = at;
            var p = go.AddComponent<ParticleSystem>(); p.Stop();
            var m = p.main; m.startLifetime = 9f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(4f, 7.5f); m.startColor = new Color(0.86f, 0.90f, 0.94f, 0.20f); m.maxParticles = 260; m.prewarm = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = rate * 0.6f;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(6f, 1.6f, wide);
            var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-0.55f, -0.15f); v.y = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
        }
    }

    /// <summary>擠在一起發抖的羊</summary>
    public class Shiver : MonoBehaviour
    {
        public float phase;
        Vector3 at; Quaternion rot;
        void Start() { at = transform.position; rot = transform.rotation; }
        void Update()
        {
            float t = Time.time + phase, k = Mathf.Clamp01(Mathf.Sin(t * 0.7f) * 2f);      // 抖一陣、停一陣
            transform.position = at + new Vector3(Mathf.Sin(t * 31f) * 0.012f * k, 0f, 0f);
            transform.rotation = rot * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.6f, Mathf.Sin(t * 0.43f) * 9f, 0f);
        }
    }
}
