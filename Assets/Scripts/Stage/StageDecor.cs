using UnityEngine;

namespace AstralJourney
{
    /// <summary>每一關自己的佈置：地面色調、路線兩旁的樹和石頭、第 2 關魔王場的大石頭、第 3 關的樹屋和蘑菇</summary>
    public static partial class StageDecor
    {
        static readonly Color Bark = new Color(0.36f, 0.26f, 0.18f), Rock = new Color(0.52f, 0.50f, 0.47f);

        public static void Build(Transform root, int no)
        {
            if (no == 2) Meadow(root);
            else if (no == 3) Forest(root);
            else if (no == 4) Harbor(root);
            else if (no == 5) Mountain(root);
            else if (no == 6) { Forest(root); StageWeather.Create(root, false); }
            else if (no == 7) { Harbor(root); StageWeather.Create(root, true); }
            else if (no == 8) Summit(root);        // StageDecorLate.cs
            else if (no == 9) SkyAltar(root);
            else if (no == 10) NightCastle(root);
        }

        static int Now { get { return MapRegistry.Current != null ? MapRegistry.Current.stage : 0; } }

        static bool AtHarbor { get { return Now == 4 || Now == 7; } }

        /// <summary>第 4、7 關北邊是海：樹、石頭、草不放這裡</summary>
        public static bool InSea(float z, float margin) { return AtHarbor && z > SeaZ - 1f - margin; }

        /// <summary>第 4 關的碼頭鋪石板（1 = 石板），n = 邊緣的不規則</summary>
        public static float Paved(float z, float n)
        {
            return AtHarbor ? Mathf.Clamp01((z + 15f + (n - 0.5f) * 2f) / 0.8f) : 0f;
        }

        // ── 第 4 關：黃昏的碼頭，北邊是海、燈塔、小船，路邊是房子和貨物；第 7 關是同一個碼頭的暴風雨 ──
        const float SeaZ = 13f;

        static void Harbor(Transform root)
        {
            bool storm = Now == 7;
            TintGround(storm ? new Color(0.52f, 0.62f, 0.78f) : new Color(0.74f, 0.80f, 0.98f));   // 夕陽很橘，石板偏冷色才看得出是石頭；下雨時地面濕、顏色深
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.Destroy(sea.GetComponent<Collider>());
            sea.name = "Sea";
            sea.transform.SetParent(root, false);
            sea.transform.position = new Vector3(0f, 0.1f, SeaZ + 75f);
            sea.transform.localScale = new Vector3(40f, 1f, 15f);
            var wm = storm
                ? EnvironmentArt.WaterMaterial("StormSea", new Color(0.20f, 0.34f, 0.44f), new Color(0.05f, 0.11f, 0.20f), 1f, Vector3.zero, 0f, SeaZ, 18f, 0.6f, 1.8f)
                : EnvironmentArt.WaterMaterial("DuskSea", new Color(0.26f, 0.48f, 0.72f), new Color(0.06f, 0.18f, 0.42f), 1f, Vector3.zero, 0f, SeaZ, 18f, 0.6f, 1.8f);
            if (wm != null)
            {
                wm.SetColor("_SkyTop", storm ? new Color(0.16f, 0.20f, 0.28f) : new Color(0.26f, 0.32f, 0.52f));      // 映著晚霞（暴風雨是烏雲）
                wm.SetColor("_SkyHorizon", storm ? new Color(0.28f, 0.33f, 0.40f) : new Color(0.52f, 0.42f, 0.48f));
                sea.GetComponent<Renderer>().sharedMaterial = wm;
            }
            else sea.GetComponent<Renderer>().sharedMaterial = WorldBuilder.GetMaterial(new Color(0.16f, 0.26f, 0.40f));
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, 0.2f, SeaZ - 0.3f), new Vector3(150f, 0.5f, 0.8f), Rock);   // 碼頭邊的石緣

            var fader = root.gameObject.AddComponent<TownFader>();
            foreach (float x in new[] { -46f, -33f, -17f, 4f, 20f })
            {
                var h = MeshyProps.Spawn("harbor_house", root, new Vector3(x, 0f, -20.6f), 0f, new Vector3(8f, 0f, 8f), false);   // 第 33 批：門比人高
                if (h == null) h = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 2.5f, -20f), new Vector3(7f, 5f, 5f), Rock);
                fader.Add(h);
                Obstacles.AddBox(x, -20.6f, 0f, 3.7f, 3.8f);
                Rooms.AddHouse(h);   // 門可以進去（第 27 批）
            }
            Rooms.AddFar("lighthouse", "划船去", new Vector3(24f, 0f, SeaZ - 1.5f), 180f);   // 岸邊的小船
            MeshyProps.Spawn("lighthouse", root, new Vector3(30f, -0.5f, 36f), 180f, new Vector3(0f, 24f, 0f), false);
            var beacon = new GameObject("Beacon");
            beacon.transform.SetParent(root, false);
            beacon.transform.position = new Vector3(30f, 19.5f, 34f);
            beacon.AddComponent<Beacon>();
            float[,] boat = { { -45f, 15.6f }, { -34f, 18f }, { -20f, 15.8f }, { -9f, 17.5f }, { 3f, 15.6f }, { 14f, 17f }, { 24f, 15.8f }, { 37f, 17f }, { 49f, 15.8f } };
            foreach (float px in new[] { -28f, -2f, 43f })   // 伸進海裡的木棧橋（只是佈置，走不上去）
            {
                for (int i = 0; i < 12; i++) WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(px, 0.32f, SeaZ + 0.6f + i), new Vector3(3.2f, 0.12f, 0.92f), i % 2 == 0 ? new Color(0.46f, 0.34f, 0.24f) : new Color(0.54f, 0.41f, 0.29f));
                for (int i = 0; i < 6; i++) foreach (float sx in new[] { -1.7f, 1.7f }) WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(px + sx, 0.5f, SeaZ + 1f + i * 2f), new Vector3(0.3f, 0.6f, 0.3f), Bark);
            }
            for (int i = 0; i < boat.GetLength(0); i++) MeshyProps.Spawn("rowboat", root, new Vector3(boat[i, 0], -0.1f, boat[i, 1]), i * 47f, new Vector3(0f, 0f, 5f), true);
            foreach (float x in new[] { -51f, -39.5f, -25f, -11f, 3f, 16.5f, 31f, 40f, 49f })
            {
                const float z = 11.8f;
                if (MeshyProps.Spawn("lamp", root, new Vector3(x, 0f, z), 0f, new Vector3(0f, 4.4f, 0f), false) == null) continue;
                Obstacles.AddCircle(x, z, 0.4f);
                var glow = new GameObject("LampGlow");
                glow.transform.SetParent(root, false);
                glow.transform.position = new Vector3(x, 3.8f, z - 0.6f);
                var f = glow.AddComponent<ForestGlow>();
                f.range = 11f; f.day = 1.3f; f.night = 1.8f;
            }
            float[,] cargo = { { -44f, -11f }, { -34f, -13f }, { -31f, 10f }, { -21f, -12f }, { -9f, -13f }, { 0f, -12f }, { 7f, 10.5f }, { 14f, -13f }, { 27f, -12f }, { 34f, -18f }, { 52f, -18f }, { 53f, 9f } };
            for (int i = 0; i < cargo.GetLength(0); i++)
            {
                Low(root, i % 3 == 2 ? "barrel" : "crate", cargo[i, 0], cargo[i, 1], 1.5f, 1.1f, i);
                Low(root, i % 2 == 0 ? "barrel" : "crate", cargo[i, 0] + 1.5f, cargo[i, 1] - 0.6f, 1.2f, 0.9f, i + 3);
            }
        }

        // ── 第 5 關：山上的石屋村，梯田石牆、松樹、積雪、遠方的雪山 ──
        static void Mountain(Transform root)
        {
            TintGround(new Color(1.15f, 1.12f, 1.45f));   // 結了一層霜
            var fader = root.gameObject.AddComponent<TownFader>();
            for (int i = 0; i < 5; i++)
                EnvironmentArt.FarFogged(MeshyProps.Spawn("snow_mountain", root, new Vector3(-130f + i * 62f, -20f, 118f + i % 2 * 14f), 180f + i * 20f, new Vector3(0f, 88f + i % 3 * 12f, 0f), false), 0.12f);
            foreach (float x in new[] { -45f, -24f, -4f, 14f })
            {
                string model = x == -24f || x == 14f ? "stone_house2" : "stone_house";
                bool two = model == "stone_house2"; float hz = two ? 14.8f : 15.5f;   // 第 33 批：兩層的放大，陽台的門才比人高
                var h = MeshyProps.Spawn(model, root, new Vector3(x, 0f, hz), 180f, new Vector3(8f, 0f, two ? 8f : 6f), false);   // 正面（陽台）朝路這邊
                if (h == null) h = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 2f, 15.5f), new Vector3(7f, 4f, 5f), Rock);
                fader.Add(h);
                Obstacles.AddBox(x, hz, 0f, 4f, two ? 3.8f : 3f);
                Rooms.AddHouse(h);   // 門可以進去（第 27 批）
            }
            for (float x = -54f; x <= 56f; x += 7.4f)   // 梯田石牆
            {
                var w = MeshyProps.Spawn("terrace_wall", root, new Vector3(x, -0.2f, 21f), 180f, new Vector3(7.6f, 0f, 0f), false);
                if (w != null) fader.Add(w);
            }
            Obstacles.AddBox(0f, 21.5f, 0f, 60f, 2f);   // 石牆從 z = 19.4 開始
            float[,] pine = { { -52f, 15f }, { -36f, 14f }, { -32f, 19f }, { -16f, 14f }, { -12f, 19f }, { 4f, 15f }, { 22f, 14f }, { 27f, 19f }, { 34f, 19f }, { 43f, 20f }, { 52f, 19f } };
            for (int i = 0; i < pine.GetLength(0); i++) Tall(root, fader, i % 2 == 0 ? "pine_bushy" : "pine_tall", pine[i, 0], pine[i, 1], 8f + i % 3 * 1.5f, i);
            float[,] rocks = { { -46f, -11f }, { -38f, 10f }, { -31f, -13f }, { -20f, -12f }, { -10f, 11f }, { -5f, -13f }, { 2f, -12f }, { 13f, -13f }, { 21f, -11f }, { 27f, -13f }, { 35f, -18f }, { 44f, -19f }, { 53f, -17f } };
            for (int i = 0; i < rocks.GetLength(0); i++) Low(root, i % 3 == 0 ? "rock_outcrop" : i % 3 == 1 ? "rock_boulder" : "rock_cluster", rocks[i, 0], rocks[i, 1], 1.6f + i % 3 * 0.5f, 1.4f, i);
            for (int i = 0; i < 60; i++)   // 地上的積雪：路兩旁多、路中間少
            {
                float z = Mathf.Sin(i * 2.4f) * 19f, w = 5f + Mathf.Abs(Mathf.Sin(i * 1.3f)) * 6f;
                if (Mathf.Abs(z) < 5f) w *= 0.5f;
                var p = new GameObject("Snow").AddComponent<SpriteRenderer>();
                p.sprite = SnowSprite();
                p.color = new Color(0.90f, 0.95f, 1f, 0.80f);
                p.sortingOrder = -20;   // 在腳下影子的下面
                p.transform.SetParent(root, false);
                p.transform.position = new Vector3(-56f + i * 1.9f, 0.02f, z);
                p.transform.rotation = Quaternion.Euler(90f, i * 67f, 0f);
                p.transform.localScale = new Vector3(w, w * 0.7f, 1f);
            }
        }

        static Sprite snow;

        /// <summary>邊緣不規則、慢慢變透明的一塊雪</summary>
        static Sprite SnowSprite()
        {
            if (snow != null) return snow;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = new Vector2(x - S * 0.5f, y - S * 0.5f).magnitude / (S * 0.5f);
                    float n = Mathf.PerlinNoise(x * 0.06f + 3f, y * 0.06f + 8f) * 0.7f + Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.3f;
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((n * 1.1f + 0.35f - d * 1.15f) * 2.6f) * Mathf.Clamp01((1f - d) * 6f));
                }
            tex.SetPixels(px);
            tex.Apply(true, true);
            snow = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            snow.hideFlags = HideFlags.DontSave;
            return snow;
        }

        // ── 第 2 關：金黃色的草原，樺樹和石頭堆 ──
        static void Meadow(Transform root)
        {
            TintGround(new Color(1f, 0.90f, 0.58f));
            var fader = root.gameObject.AddComponent<TownFader>();
            foreach (var r in BossBoarKing.Rocks)
            {
                if (MeshyProps.SpawnFit("rock_boulder", root, r, r.x * 7f, new Vector3(4f, 3.2f, 4f)) == null)
                    WorldBuilder.Part(PrimitiveType.Sphere, root, r + Vector3.up, new Vector3(3.4f, 3f, 3.4f), Rock);
                Obstacles.AddCircle(r.x, r.z, BossBoarKing.RockR);
            }
            float[,] birch = { { -45f, 13f }, { -33f, 17f }, { -28f, 12f }, { -20f, 15f }, { -9f, 12.5f }, { -6f, 18f }, { 2f, 14f }, { 13f, 12.5f }, { 16f, 18f }, { 27f, 14f } };
            for (int i = 0; i < birch.GetLength(0); i++) Tall(root, fader, "tree_birch", birch[i, 0], birch[i, 1], 8f + i % 3, i);
            float[,] rocks = { { -44f, -12f }, { -30f, -14f }, { -21f, -13f }, { -7f, -14f }, { 1f, -12f }, { 15f, -13f }, { 26f, -12f } };
            for (int i = 0; i < rocks.GetLength(0); i++) Low(root, i % 2 == 0 ? "rock_cluster" : "bush", rocks[i, 0], rocks[i, 1], 1.3f + i % 2 * 0.5f, 1.2f, i);
        }

        // ── 第 3 關：偏暗的森林，樹屋、高大的松樹、大蘑菇；第 6 關是同一個森林的深夜，蘑菇會發光 ──
        static void Forest(Transform root)
        {
            bool night = Now == 6;
            TintGround(night ? new Color(0.85f, 1.02f, 1.05f) : new Color(0.58f, 0.78f, 0.62f));
            var fader = root.gameObject.AddComponent<TownFader>();
            foreach (float x in new[] { -32f, -8f, 13f, 43f })
            {
                Vector3 p = new Vector3(x, 0f, x > 30f ? 22f : 17f);
                var tree = MeshyProps.Spawn("treehouse", root, p, 180f, new Vector3(0f, 18.5f, 0f), false);
                if (tree != null)
                {
                    ForestScene.TreehouseObstacle(p, 180f, 17f);   // 樹幹、樹根、梯子
                    Rooms.AddHouse(tree);                          // 爬梯子進樹屋（第 27 批）
                }
                else
                {
                    tree = WorldBuilder.Part(PrimitiveType.Cylinder, root, p + Vector3.up * 8f, new Vector3(3.4f, 8f, 3.4f), Bark);
                    Obstacles.AddCircle(p.x, p.z, 2f);
                }
                fader.Add(tree);   // 擋住角色時變淡
                var glow = new GameObject("TreeLamp");
                glow.transform.SetParent(root, false);
                glow.transform.position = p + new Vector3(0f, 5f, -4f);
                glow.AddComponent<ForestGlow>().range = 10f;
            }
            float[,] pine = { { -46f, 13f }, { -41f, 18f }, { -22f, 13f }, { -19f, 18f }, { 1f, 12.5f }, { 4f, 18f }, { 22f, 13f }, { 27f, 18f }, { 33f, 18f }, { 53f, 18f } };
            for (int i = 0; i < pine.GetLength(0); i++) Tall(root, fader, i % 3 == 2 ? "tree_oak" : "pine_tall", pine[i, 0], pine[i, 1], 10f + i % 3 * 1.5f, i);
            float[,] low = { { -45f, -10f }, { -42f, 9f }, { -31f, -13f }, { -27f, 10f }, { -21f, -12f }, { -14f, 12f }, { -6f, -13f }, { 0f, -11f }, { 7f, 13f }, { 15f, -12f }, { 21f, -11f }, { 28f, 9f }, { 35f, -15f }, { 51f, -14f } };
            for (int i = 0; i < low.GetLength(0); i++)
                if (i % 4 == 2) Low(root, "log_bench", low[i, 0], low[i, 1], 0.9f, 1.2f, i);
                else if (night) GlowMushroom(root, low[i, 0], low[i, 1], 1.9f + i % 3 * 0.8f, i);
                else Low(root, "mushroom", low[i, 0], low[i, 1], 1.6f + i % 3 * 0.7f, 0.8f, i);
            if (!night) return;
            float[,] more = { { -50f, 6f }, { -37f, -9f }, { -17f, 8f }, { -11f, -10f }, { 10f, -9f }, { 17f, 8f }, { 35f, 12f }, { 41f, -13f }, { 47f, 13f }, { 53f, -6f }, { 53f, 7f } };
            for (int i = 0; i < more.GetLength(0); i++) GlowMushroom(root, more[i, 0], more[i, 1], 1.5f + i % 3 * 0.7f, i + 1);
        }

        /// <summary>會發光的大蘑菇：藍綠色和紫色輪流</summary>
        static void GlowMushroom(Transform root, float x, float z, float height, int i)
        {
            var go = MeshyProps.Spawn("mushroom", root, new Vector3(x, 0f, z), i * 50f, new Vector3(0f, height, 0f), false);
            if (go == null) return;
            Obstacles.AddCircle(x, z, Mathf.Max(0.8f, MeshyProps.FootRadius("mushroom", height)));
            Color c = i % 3 == 0 ? new Color(0.78f, 0.45f, 1f) : new Color(0.30f, 0.95f, 1f);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.material.color = Color.Lerp(Color.white, c, 0.6f) * 1.7f;
            var halo = new GameObject("Halo").AddComponent<SpriteRenderer>();   // 蘑菇周圍一圈柔和的光
            halo.sprite = AmbientFx.SoftDotSprite;
            halo.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            halo.color = new Color(c.r, c.g, c.b, 0.32f);
            halo.transform.SetParent(root, false);
            halo.transform.position = new Vector3(x, height * 0.6f, z - 0.4f);
            halo.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            halo.transform.localScale = Vector3.one * height * 2.6f;
            var glow = new GameObject("MushroomGlow");
            glow.transform.SetParent(root, false);
            glow.transform.position = new Vector3(x, height * 0.7f, z - 0.8f);
            var f = glow.AddComponent<ForestGlow>();
            f.range = 7.5f; f.night = 1.7f; f.color = c;
        }

        static void Tall(Transform root, TownFader fader, string model, float x, float z, float height, int i)
        {
            var go = MeshyProps.Spawn(model, root, new Vector3(x, 0f, z), i * 73f, new Vector3(0f, height, 0f), false);
            if (go == null) return;
            fader.Add(go);
            Obstacles.AddCircle(x, z, Mathf.Max(0.6f, MeshyProps.FootRadius(model, height)));
        }

        static void Low(Transform root, string model, float x, float z, float height, float radius, int i)
        {
            if (MeshyProps.Spawn(model, root, new Vector3(x, 0f, z), i * 50f, new Vector3(0f, height, 0f), false) != null)
                Obstacles.AddCircle(x, z, Mathf.Max(radius, MeshyProps.FootRadius(model, height)));
        }

        static void TintGround(Color c)
        {
            foreach (var g in Object.FindObjectsByType<Ground>(FindObjectsInactive.Exclude))
            {
                var r = g.GetComponent<Renderer>();
                if (r != null) r.material.color *= c;
            }
        }
    }
}
