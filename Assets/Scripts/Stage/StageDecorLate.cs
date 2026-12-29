using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 8～10 關的佈置（第 12 批）：雪山山頂、雲上的祭壇、沒有白天的魔王城。這三關不長一般的樹和草，地面也自己畫</summary>
    public static partial class StageDecor
    {
        /// <summary>這張地圖不要一般的岩壁、湖、樹、草（EnvironmentArt.BuildNature 會略過）</summary>
        public static bool Bare { get { return Now >= 8; } }

        static float Noise(float x, float z, float s) { return Mathf.PerlinNoise(x * s + 41.3f, z * s + 17.9f); }

        /// <summary>整張地面換成自己畫的圖：paint 傳回世界座標 (x, z) 的顏色</summary>
        static void PaintGround(System.Func<float, float, Color> paint)
        {
            const int N = 1536;
            float h = EnvironmentArt.GroundHalf, size = h * 2f;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color c = paint(-h + (x + 0.5f) / N * size, -h + (y + 0.5f) / N * size);
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "StageGround", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            foreach (var g in Object.FindObjectsByType<Ground>(FindObjectsInactive.Exclude))
            {
                var m = WorldBuilder.NewMaterial();
                m.color = Color.white;
                m.mainTexture = tex;
                m.SetFloat("_Glossiness", 0.08f);
                g.GetComponent<Renderer>().sharedMaterial = m;
            }
            EnvironmentArt.MinimapTexture = tex;   // 小地圖也用這張
        }

        /// <summary>線條的邊緣（1 = 線上），比一格像素寬一點，看起來才不會鋸齒</summary>
        static float Line(float dist, float half) { return 1f - Mathf.InverseLerp(half - 0.06f, half + 0.06f, Mathf.Abs(dist)); }

        /// <summary>雪堆：一大兩小扁扁的圓</summary>
        static void Mound(Transform root, Vector3 at, float r, float h, int i)
        {
            Color c = new Color(0.70f, 0.75f, 0.83f), low = new Color(0.60f, 0.67f, 0.78f);
            WorldBuilder.Part(PrimitiveType.Sphere, root, at, new Vector3(r * 2f, h * 2f, r * 1.7f), c, Quaternion.Euler(0f, i * 47f, 0f));
            for (int k = 0; k < 2; k++)
            {
                float a = (i * 70f + k * 150f) * Mathf.Deg2Rad;
                WorldBuilder.Part(PrimitiveType.Sphere, root, at + new Vector3(Mathf.Cos(a) * r * 0.8f, 0f, Mathf.Sin(a) * r * 0.6f), new Vector3(r * 1.1f, h * 1.2f, r), low);
            }
        }

        /// <summary>石板：回傳這個位置離磚縫多近（0 = 磚縫上），shade = 這一塊磚的深淺</summary>
        static float Tile(float x, float z, float size, out float shade)
        {
            float row = Mathf.Floor(z / size), fx = x / size + (((int)row & 1) == 0 ? 0f : 0.5f), col = Mathf.Floor(fx);
            float u = fx - col, v = z / size - row;
            shade = Mathf.Repeat(Mathf.Sin(col * 12.9898f + row * 78.233f) * 43758.5f, 1f);
            return Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * size;
        }

        static void Tinted(GameObject go, Color c) { if (go != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.material.color *= c; }

        /// <summary>一叢晶石：好幾根斜斜的六角結晶，會發光</summary>
        static Transform Crystals(Transform root, Vector3 at, float height, Color a, Color b, int i)
        {
            return PowerFx.Cluster(root, at, height, 6, Color.Lerp(a, b, 0.35f), Mathf.Abs(i));
        }

        static void Lamp(Transform root, Vector3 at, float range, float day, float night, Color c, bool flicker = false)
        {
            var go = new GameObject("StageGlow");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var f = go.AddComponent<ForestGlow>();
            f.range = range; f.day = day; f.night = night; f.color = c; f.flicker = flicker;
        }

        static SpriteRenderer Halo(Transform root, Vector3 at, float size, Color c)
        {
            var h = new GameObject("Halo").AddComponent<SpriteRenderer>();
            h.sprite = AmbientFx.SoftDotSprite;
            h.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            h.color = c;
            h.transform.SetParent(root, false);
            h.transform.position = at;
            h.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
            h.transform.localScale = Vector3.one * size;
            return h;
        }

        // ── 第 8 關：山頂的雪原。一排沒有被雪蓋掉的腳印一直通到山頂；魔王場有四根擋風的冰柱 ──
        static void Summit(Transform root)
        {
            Color white = new Color(0.66f, 0.71f, 0.79f), blue = new Color(0.46f, 0.56f, 0.71f), ice = new Color(0.36f, 0.54f, 0.70f), print = new Color(0.28f, 0.38f, 0.56f);
            PaintGround((x, z) =>
            {
                float n = Noise(x, z, 0.05f) * 0.6f + Noise(x, z, 0.21f) * 0.4f;
                Color c = Color.Lerp(blue, white, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.62f, n)));
                if (n < 0.30f) c = Color.Lerp(ice, c, n / 0.30f);                       // 結冰的地方
                c *= 0.97f + Noise(x, z, 1.7f) * 0.06f;
                float path = 1f - Mathf.InverseLerp(2.2f, 4.5f, Mathf.Abs(z - Mathf.Sin(x * 0.09f) * 1.2f));
                c = Color.Lerp(c, new Color(0.54f, 0.62f, 0.73f), Mathf.Clamp01(path) * 0.55f);   // 踩過的雪
                float line = 3.4f + Mathf.Sin(x * 0.12f) * 1.6f;                         // 哥哥的腳印：左一步、右一步
                float step = Mathf.Repeat(x, 1.5f) - 0.75f, side = z - line - (Mathf.Repeat(Mathf.Floor(x / 1.5f), 2f) < 1f ? 0.32f : -0.32f);
                float d = step * step / 0.115f + side * side / 0.030f;
                return d < 1.5f && x < 44f ? Color.Lerp(print, c, Mathf.InverseLerp(0.55f, 1.5f, d)) : c;
            });
            var beyond = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.6f, 120f), new Vector3(420f, 1f, 110f), new Color(0.62f, 0.69f, 0.79f));
            beyond.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 6; i++)
                EnvironmentArt.FarFogged(MeshyProps.Spawn("snow_mountain", root, new Vector3(-150f + i * 58f, -24f, 104f + i % 2 * 26f), 170f + i * 40f, new Vector3(0f, 74f + i % 3 * 22f, 0f), false), 0.10f);

            var fader = root.gameObject.AddComponent<TownFader>();
            Color snowy = new Color(1.55f, 1.75f, 2.2f), ca = new Color(0.40f, 0.68f, 0.92f), cb = new Color(0.72f, 0.86f, 0.96f);
            for (int i = 0; i < 16; i++)   // 北邊一整排雪堆和大冰柱
            {
                float x = -58f + i * 7.8f;
                Mound(root, new Vector3(x, -0.3f, 25.5f + i % 2 * 1.5f), 5.2f, 2.6f + i % 3 * 0.8f, i);
                if (i % 2 == 1) Crystals(root, new Vector3(x + 3f, 0f, 24.5f), 5.5f + i % 3 * 1.6f, ca, cb, i);
            }
            Obstacles.AddBox(0f, 24f, 0f, 62f, 2.4f);
            float[,] pine = { { -52f, 16f }, { -43f, 18f }, { -34f, 15.5f }, { -21f, 18f }, { -11f, 16f }, { -1f, 18.5f }, { 6f, 15f }, { 17f, 18f }, { 27f, 16.5f }, { 34f, 19f }, { 53f, 19f }, { -47f, -17f }, { -8f, -18f }, { 22f, -17f } };
            for (int i = 0; i < pine.GetLength(0); i++)
            {
                float h = pine[i, 1] < 0f ? 5f : 8f + i % 3 * 1.6f;
                string model = i % 2 == 0 ? "pine_bushy" : "pine_tall";
                var go = MeshyProps.Spawn(model, root, new Vector3(pine[i, 0], 0f, pine[i, 1]), i * 73f, new Vector3(0f, h, 0f), false);
                if (go == null) continue;
                Tinted(go, snowy);
                fader.Add(go);
                Obstacles.AddCircle(pine[i, 0], pine[i, 1], Mathf.Max(0.6f, MeshyProps.FootRadius(model, h)));
            }
            float[,] rocks =   // 路邊的雪堆
            { { -45f, -12f }, { -36f, 10f }, { -29f, -14f }, { -19f, -12.5f }, { -9f, 11f }, { -2f, -13.5f }, { 4f, -11.5f }, { 14f, 11f }, { 20f, -13f }, { 27f, -14f }, { 35f, -18f }, { 53f, -17f } };
            for (int i = 0; i < rocks.GetLength(0); i++)
            {
                Mound(root, new Vector3(rocks[i, 0], -0.1f, rocks[i, 1]), 1.5f, 1f + i % 3 * 0.3f, i);
                Obstacles.AddCircle(rocks[i, 0], rocks[i, 1], 1.5f);
            }
            float[,] cr = { { -50f, 9f }, { -40f, -9f }, { -26f, 13f }, { -16f, 9.5f }, { -5f, 14f }, { 9f, -14f }, { 18f, 13f }, { 28f, 11f }, { 34f, 14f }, { 53f, 12f }, { 53f, -10f } };
            for (int i = 0; i < cr.GetLength(0); i++)
            {
                Crystals(root, new Vector3(cr[i, 0], 0f, cr[i, 1]), 2.2f + i % 3 * 0.9f, ca, cb, i);
                Obstacles.AddCircle(cr[i, 0], cr[i, 1], 1f);
            }
            foreach (var p in BossFrostGiant.Pillars)   // 擋暴風雪的冰柱：又粗又高
            {
                Crystals(root, p, 5.4f, new Color(0.38f, 0.68f, 0.96f), cb, (int)p.x);
                Crystals(root, p + new Vector3(0.7f, 0f, -0.5f), 3.2f, ca, cb, (int)p.z);
                GroundRing.Create(root, p, BossFrostGiant.PillarR + 0.25f, new Color(0.80f, 0.95f, 1f), 0.14f, 0.35f);
                Obstacles.AddCircle(p.x, p.z, BossFrostGiant.PillarR);
            }
            StageSky.Create(root, 8);
        }

        // ── 第 9 關：浮在雲海上的白石祭壇，星核原本掛在最裡面的石環中間 ──
        static void SkyAltar(Transform root)
        {
            Color stone = new Color(0.72f, 0.72f, 0.73f), warm = new Color(0.63f, 0.62f, 0.62f), joint = new Color(0.45f, 0.45f, 0.48f), gold = new Color(0.86f, 0.62f, 0.20f), cloud = new Color(0.72f, 0.77f, 0.86f), sky = new Color(0.52f, 0.62f, 0.80f);
            var boss = new Vector2(43f, 0f);
            PaintGround((x, z) =>
            {
                float edge = 20.2f + (Noise(x, 3f, 0.35f) - 0.5f) * 2.4f;
                if (Mathf.Abs(z) > edge || Mathf.Abs(x) > 57.4f) return cloud;
                float shade, j = Tile(x, z, 2.4f, out shade);
                Color c = Color.Lerp(warm, stone, 0.35f + shade * 0.65f) * (0.95f + Noise(x, z, 0.9f) * 0.09f);
                c = Color.Lerp(joint, c, Mathf.InverseLerp(0.03f, 0.13f, j));
                float a = Mathf.Abs(z);
                if (a < 3.1f) c = Color.Lerp(c, sky, 0.45f);
                c = Color.Lerp(c, gold, Mathf.Max(Line(a - 3.12f, 0.13f), Line(a - 17.4f, 0.2f)));        // 中間走道和兩邊的金線
                float r = Vector2.Distance(new Vector2(x, z), boss);
                if (r < 12.2f)                                                            // 魔王場：兩圈金環和十道刻痕
                {
                    float ang = Mathf.Repeat(Mathf.Atan2(z, x - boss.x) * Mathf.Rad2Deg, 36f) - 18f;
                    if (r < 5f) c = Color.Lerp(c, sky, 0.5f);
                    float g = Mathf.Max(Line(r - 11.8f, 0.24f), Line(r - 5f, 0.18f));
                    if (r > 5f && r < 11.8f) g = Mathf.Max(g, Line(ang * Mathf.Deg2Rad * r, 0.12f));
                    c = Color.Lerp(c, gold, g);
                }
                return a > edge - 0.7f ? Color.Lerp(c, new Color(0.60f, 0.62f, 0.70f), 0.6f) : c;   // 石板的邊緣
            });
            Color shaft = new Color(0.94f, 0.93f, 0.90f), cap = new Color(0.85f, 0.83f, 0.80f);
            var fader = root.gameObject.AddComponent<TownFader>();
            for (int i = 0; i < 13; i++)   // 北邊一排石柱，有幾根斷掉了
            {
                float x = -54f + i * 9f;
                if (Mathf.Abs(x - 43f) < 5f) continue;   // 這裡是石環
                fader.Add(Column(root, new Vector3(x, 0f, 18.6f), i % 4 == 2 ? 3.2f : 8.5f, i % 4 != 2, shaft, cap, gold));
                Obstacles.AddCircle(x, 18.6f, 1.1f);
            }
            foreach (float x in new[] { -45f, -22f, 2f, 21f }) { Column(root, new Vector3(x, 0f, -18.6f), 1.5f + Mathf.Abs(x) % 2f, false, shaft, cap, gold); Obstacles.AddCircle(x, -18.6f, 1.1f); }   // 南邊只剩底座，才不會擋住鏡頭
            float[,] drum = { { -39f, 12f, 20f }, { -18f, -13f, 70f }, { -6f, 13f, 130f }, { 11f, -12f, 35f }, { 27f, 12f, 100f } };   // 倒在地上的柱子
            for (int i = 0; i < drum.GetLength(0); i++)
            {
                var g = WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(drum[i, 0], 0.7f, drum[i, 1]), new Vector3(1.4f, 1.6f, 1.4f), shaft, Quaternion.Euler(90f, drum[i, 2], 0f));
                g.name = "Drum";
                Obstacles.AddCircle(drum[i, 0], drum[i, 1], 1.5f);
            }
            // 放星核的石環：現在是空的
            var ring = new GameObject("StarRing").transform;
            ring.SetParent(root, false);
            ring.position = new Vector3(43f, 0f, 21f);
            for (int k = 0; k < 3; k++) WorldBuilder.Part(PrimitiveType.Cube, ring, new Vector3(0f, 0.25f + k * 0.5f, 0f), new Vector3(13f - k * 2.4f, 0.5f, 5f - k * 1.1f), k == 1 ? gold : cap);
            for (int k = 0; k < 20; k++)
            {
                if (k == 4 || k == 5) continue;   // 破掉的缺口
                float a = k * 18f * Mathf.Deg2Rad;
                WorldBuilder.Part(PrimitiveType.Cube, ring, new Vector3(Mathf.Cos(a) * 4.4f, 6.2f + Mathf.Sin(a) * 4.4f, 0f), new Vector3(0.9f, 1.5f, 0.9f), k % 5 == 0 ? gold : shaft, Quaternion.Euler(0f, 0f, k * 18f));
            }
            Obstacles.AddBox(43f, 21f, 0f, 6.8f, 2.8f);
            Halo(ring, ring.position + Vector3.up * 6.2f, 9f, new Color(1f, 0.90f, 0.62f, 0.25f));
            for (int i = 0; i < 4; i++)   // 遠方也飄在雲上的小島
            {
                var isle = MeshyProps.Spawn("rock_outcrop", root, new Vector3(-70f + i * 46f, 2f + i % 2 * 7f, 66f + i % 3 * 16f), i * 70f, new Vector3(0f, 13f + i % 2 * 6f, 0f), false);
                EnvironmentArt.FarFogged(isle, 0.45f);
            }
            StageSky.Create(root, 9);
        }

        static GameObject Column(Transform root, Vector3 at, float h, bool top, Color shaft, Color cap, Color gold)
        {
            var g = new GameObject("Column");
            g.transform.SetParent(root, false);
            g.transform.position = at;
            WorldBuilder.Part(PrimitiveType.Cube, g.transform, new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.6f, 2f), cap);
            WorldBuilder.Part(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.6f + h * 0.5f, 0f), new Vector3(1.25f, h * 0.5f, 1.25f), shaft);
            WorldBuilder.Part(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.42f, 0.10f, 1.42f), gold);
            if (!top) { WorldBuilder.Part(PrimitiveType.Cube, g.transform, new Vector3(0.1f, 0.6f + h, 0f), new Vector3(0.95f, 0.5f, 0.95f), shaft, Quaternion.Euler(14f, 30f, 18f)); return g; }
            WorldBuilder.Part(PrimitiveType.Cylinder, g.transform, new Vector3(0f, 0.4f + h, 0f), new Vector3(1.42f, 0.10f, 1.42f), gold);
            WorldBuilder.Part(PrimitiveType.Cube, g.transform, new Vector3(0f, 0.85f + h, 0f), new Vector3(2f, 0.6f, 2f), cap);
            return g;
        }

        // ── 第 10 關：沒有白天的城。深色石板、紫色火把、破掉的星核掛在天上 ──
        static void NightCastle(Transform root)
        {
            Color dark = new Color(0.27f, 0.23f, 0.28f), mid = new Color(0.42f, 0.37f, 0.43f), joint = new Color(0.13f, 0.11f, 0.15f), rug = new Color(0.50f, 0.13f, 0.30f), gold = new Color(0.78f, 0.62f, 0.34f), star = new Color(0.52f, 0.66f, 1f);
            var boss = new Vector2(43f, 0f);
            PaintGround((x, z) =>
            {
                float shade, j = Tile(x, z, 2f, out shade);
                Color c = Color.Lerp(dark, mid, shade * 0.75f + Noise(x, z, 0.5f) * 0.25f);
                c = Color.Lerp(joint, c, Mathf.InverseLerp(0.03f, 0.12f, j));
                float a = Mathf.Abs(z), r = Vector2.Distance(new Vector2(x, z), boss);
                if (r > 12.5f && a < 2.7f) c = a > 2.35f ? gold : Color.Lerp(rug, rug * 0.72f, Noise(x, z, 1.3f));   // 地毯
                if (r < 12.5f)   // 魔王場：會發光的十角星
                {
                    float ang = Mathf.Repeat(Mathf.Atan2(z, x - boss.x) * Mathf.Rad2Deg, 72f) - 36f;
                    float arm = Mathf.Cos(ang * Mathf.Deg2Rad) * r, off = Mathf.Abs(Mathf.Sin(Mathf.Abs(ang) * Mathf.Deg2Rad - 0.55f) * r);
                    float g = Mathf.Max(Line(r - 12f, 0.20f), Mathf.Max(Line(r - 10.9f, 0.11f), Line(r - 4.2f, 0.15f)));
                    if (r > 4.2f && r < 10.9f) g = Mathf.Max(g, 0.8f * Mathf.Max(Line(off, 0.13f), Line(arm - 7.2f, 0.11f)));
                    c = Color.Lerp(c, star, g);
                }
                return c;
            });
            Color night = new Color(0.62f, 0.56f, 0.95f);
            var fader = root.gameObject.AddComponent<TownFader>();
            for (int i = 0; i < 12; i++)   // 北邊的城牆，每三段一座塔
            {
                float x = -56f + i * 10f;
                bool tower = i % 3 == 2;
                var w = MeshyProps.Spawn(tower ? "castle_tower" : "castle_wall", root, new Vector3(x, 0f, tower ? 23.5f : 23f), 0f, tower ? new Vector3(0f, 17f, 0f) : new Vector3(10.4f, 0f, 0f), false);
                if (w == null) w = WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 4f, 23f), new Vector3(10f, tower ? 14f : 8f, 3f), dark);
                else Tinted(w, night);
                fader.Add(w);
            }
            Obstacles.AddBox(0f, 23.4f, 0f, 62f, 2.6f);
            foreach (float x in new[] { -52f, -40f, -28f, -16f, -4f, 8f, 20f, 33f, 53f })   // 紫色的火把
                foreach (float z in new[] { 14f, -14f })
                {
                    WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(x, 1.3f, z), new Vector3(0.22f, 1.3f, 0.22f), new Color(0.16f, 0.14f, 0.24f));
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 2.65f, z), new Vector3(0.6f, 0.25f, 0.6f), gold * 0.7f);
                    WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(x, 3.05f, z), new Vector3(0.34f, 0.5f, 0.34f), new Color(0.86f, 0.62f, 1f), Quaternion.Euler(0f, 45f, 0f));
                    Halo(root, new Vector3(x, 3.1f, z - 0.3f), 3f, new Color(0.62f, 0.32f, 1f, 0.55f));
                    if (z > 0f || (int)x % 2 == 0) Lamp(root, new Vector3(x, 3.2f, z - 0.8f), 11f, 1.4f, 1.7f, new Color(0.70f, 0.46f, 1f), true);
                    Obstacles.AddCircle(x, z, 0.5f);
                }
            for (int i = 0; i < 10; i++)   // 斷掉的牆塊和紫色晶石
            {
                float x = -46f + i * 9.4f + i % 2 * 2f, z = i % 2 == 0 ? 11f : -16f;
                if (x > 31f && x < 52f) continue;
                Crystals(root, new Vector3(x, 0f, z), 1.8f + i % 3 * 0.6f, new Color(0.34f, 0.20f, 0.62f), new Color(0.72f, 0.52f, 1f), i);
                Obstacles.AddCircle(x, z, 0.9f);
            }
            StarCore.Create(root, new Vector3(43f, 4.8f, 15f));   // 飄在魔王場後面，打魔王時看得到
            StageSky.Create(root, 10);
        }
    }

    /// <summary>飄在魔王場後面的星核：碎成好幾塊慢慢繞著轉；結局時會拼回去（Mend 從 0 變 1）</summary>
    public class StarCore : MonoBehaviour
    {
        public static StarCore Now { get; private set; }
        public float Mend;          // 0 = 碎掉、1 = 拼好了
        /// <summary>被諾克斯吞掉多少（第 21 批）：0 = 還在、1 = 全部不見；吞的時候碎片往 Into 飛</summary>
        public float Eaten;
        public Vector3 Into;
        readonly System.Collections.Generic.List<ForestGlow> glows = new System.Collections.Generic.List<ForestGlow>();
        readonly Transform[] bits = new Transform[10];
        readonly Vector3[] dir = new Vector3[10];
        SpriteRenderer halo;
        float spin;

        public static void Create(Transform root, Vector3 at)
        {
            var go = new GameObject("StarCore");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * 0.6f;
            go.AddComponent<StarCore>().Build();
        }

        void OnDestroy() { if (Now == this) Now = null; }

        void Build()
        {
            Now = this;
            for (int i = 0; i < bits.Length; i++)
            {
                float y = 1f - (i + 0.5f) / bits.Length * 2f, a = i * 137.5f * Mathf.Deg2Rad, r = Mathf.Sqrt(1f - y * y);
                dir[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var b = TownLook.Put(transform, DropLook.Lathe("core_shard", 6, true, 0f, -0.5f, 0.30f, -0.14f, 0.33f, 0.10f, 0f, 0.5f), TownLook.Glowing(transform, Color.Lerp(new Color(0.42f, 0.66f, 1f), new Color(1f, 0.86f, 0.52f), i / 9f)), Vector3.zero, new Vector3(i * 47f, i * 71f, 45f), new Vector3(3.1f, 3.9f, 3.1f));   // 水晶碎片（第 21 批；原本是方塊）
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bits[i] = b;
            }
            halo = new GameObject("Halo").AddComponent<SpriteRenderer>();
            halo.sprite = AmbientFx.SoftDotSprite;
            halo.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            halo.transform.SetParent(transform, false);
            halo.transform.localPosition = new Vector3(0f, 0f, 3f);
            foreach (var o in new[] { new Vector3(0f, 2f, -7f), new Vector3(5f, -4f, -5f), new Vector3(-5f, -4f, -5f) })
            {
                var g = new GameObject("CoreGlow");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = o;
                var f = g.AddComponent<ForestGlow>();
                f.range = 13f; f.day = 1f; f.night = 1.3f; f.color = new Color(0.72f, 0.84f, 1f);
                glows.Add(f);
            }
            Update();
        }

        void Update()
        {
            spin += Time.deltaTime * Mathf.Lerp(9f, 26f, Mend);
            float far = Mathf.Lerp(4.6f, 1.05f, Mathf.SmoothStep(0f, 1f, Mend));
            for (int i = 0; i < bits.Length; i++)
            {
                bits[i].localPosition = Quaternion.Euler(12f, spin, 0f) * dir[i] * (far + Mathf.Sin(Time.time * 0.8f + i) * 0.25f * (1f - Mend));
                bits[i].Rotate(0f, 14f * Time.deltaTime * (1f - Mend), 0f);
                if (Eaten <= 0f) continue;
                float gone = Mathf.Clamp01(Eaten * 1.8f - i * 0.08f);   // 一塊一塊被吸過去，越近越小
                bits[i].position = Vector3.Lerp(bits[i].position, Into, gone * gone);
                if (gone >= 1f) bits[i].position = Into + Vector3.down * 60f;
            }
            foreach (var g in glows) { g.day = 1f - Eaten; g.night = 1.3f * (1f - Eaten); }
            float s = Mathf.Lerp(15f, 20f, Mend) * (1f + Mathf.Sin(Time.time * 1.3f) * 0.04f);
            halo.transform.localScale = Vector3.one * s;
            halo.color = Color.Lerp(new Color(0.45f, 0.42f, 1f, 0.35f), new Color(1f, 0.86f, 0.52f, 0.50f), Mend) * new Color(1f, 1f, 1f, 1f - Eaten);
        }
    }
}
