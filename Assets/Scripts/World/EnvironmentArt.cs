using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstralJourney
{
    /// <summary>
    /// 環境美術（全部程式產生，不需要外部素材）：
    /// 手繪感草地貼圖＋泥土小路＋石板廣場、四周岩壁、樹木、草叢、花、石頭、池塘、霧與環境光。
    /// </summary>
    public static class EnvironmentArt
    {
        public const float GroundHalf = WorldBuilder.MapHalf + 14f;
        /// <summary>小池塘中心（每張地圖不同；微風湖畔在 (-46, -42)）</summary>
        public static Vector3 PondCenter
        {
            get { return ChapterMap.On ? ChapterMap.Pond : MapRegistry.Current != null ? MapRegistry.Current.pond : new Vector3(-46f, 0f, -42f); }
        }
        public const float PondRadius = 5.5f;

        // ── 色盤（固定顏色 → 共用材質，數量少、效能好） ──
        static readonly Color[] RockCols = { C(0.56f, 0.53f, 0.48f), C(0.48f, 0.45f, 0.40f), C(0.62f, 0.57f, 0.49f), C(0.42f, 0.40f, 0.37f) };
        static readonly Color[] RockDark = { C(0.36f, 0.33f, 0.30f), C(0.40f, 0.36f, 0.31f) };
        static readonly Color[] MossCols = { C(0.30f, 0.44f, 0.18f), C(0.25f, 0.38f, 0.16f), C(0.35f, 0.48f, 0.21f) };
        static readonly Color[] LeafCols = { C(0.18f, 0.36f, 0.14f), C(0.24f, 0.44f, 0.17f), C(0.14f, 0.30f, 0.12f), C(0.30f, 0.50f, 0.20f) };
        static readonly Color[] TrunkCols = { C(0.42f, 0.29f, 0.18f), C(0.36f, 0.25f, 0.16f) };
        static readonly Color[] BladeCols = { C(0.28f, 0.45f, 0.16f), C(0.36f, 0.52f, 0.20f), C(0.23f, 0.39f, 0.14f), C(0.45f, 0.56f, 0.24f) };
        static readonly Color[] FlowerCols = { C(0.97f, 0.96f, 0.91f), C(1f, 0.86f, 0.30f), C(0.98f, 0.62f, 0.74f), C(0.74f, 0.62f, 0.96f), C(0.92f, 0.34f, 0.32f) };

        static Color C(float r, float g, float b) { return new Color(r, g, b); }
        static float R(System.Random rng) { return (float)rng.NextDouble(); }
        static float Rs(System.Random rng) { return (float)rng.NextDouble() * 2f - 1f; }
        static Color Pick(System.Random rng, Color[] a) { return a[rng.Next(a.Length)]; }
        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>可無縫重複的 value noise</summary>
        static float TileNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period;
            int ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>這張地圖的泥土路：{ 起點 x, z, 方向 dx, dz }（微風湖畔 = 四座城門出城的路）</summary>
        static double[][] Roads
        {
            get { return MapRegistry.Current != null ? MapRegistry.Current.roads : TownLayout.Gates; }
        }

        /// <summary>北邊水岸的沙灘從哪裡開始（燈塔港在碼頭邊，其他地圖在地圖北緣）</summary>
        static float ShoreLine { get { return HarborScene.Active ? HarborScene.ShoreZ - 3f : WorldBuilder.MapHalf + 0.5f; } }

        /// <summary>第 k 條路離起點 t 公尺處，路中央往旁邊偏多少（越遠越彎）</summary>
        static float RoadBend(float t, int k)
        {
            return (6f * Mathf.Sin(t * 0.07f + k * 1.7f) + 2.5f * Mathf.Sin(t * 0.19f + k * 0.9f)) * Mathf.Clamp01(t / 20f);
        }

        /// <summary>第 k 條路離起點 t 公尺處的路中央位置（放傳送點用）</summary>
        public static Vector3 RoadPoint(double[][] roads, int k, float t)
        {
            var g = roads[k];
            float gx = (float)g[0], gz = (float)g[1], dx = (float)g[2], dz = (float)g[3];
            float b = RoadBend(t, k);
            return new Vector3(gx + dx * t - dz * b, 0f, gz + dz * t + dx * b);
        }

        /// <summary>0 = 草地，1 = 泥土路中央。路從起點（微風湖畔 = 四座城門）筆直出去，越遠越彎</summary>
        public static float PathWeight(float x, float z)
        {
            if (ChapterMap.On) return ChapterMap.Path(x, z);   // 第 1 章的小路（第 24 批）
            if (StoryScene.On) return StoryScene.Path(x, z);   // 新故事的路（第 28 批）
            if (TownLayout.InTown(x, z, 0)) return 0f;
            float edge = (Mathf.PerlinNoise(x * 0.45f + 50f, z * 0.45f + 50f) - 0.5f) * 0.9f;
            float best = 0f;
            var roads = Roads;
            for (int k = 0; k < roads.Length; k++)
            {
                var g = roads[k];
                float gx = (float)g[0], gz = (float)g[1], dx = (float)g[2], dz = (float)g[3];
                float t = (x - gx) * dx + (z - gz) * dz;                 // 離起點多遠
                if (t < -1f) continue;
                float side = (x - gx) * -dz + (z - gz) * dx;             // 偏離路中央多遠
                float bend = RoadBend(t, k);
                float d = Mathf.Abs(side - bend);
                float half = 1.9f + 0.8f * Mathf.PerlinNoise(t * 0.08f, k * 3.1f);
                float w = 1f - SS(half - 0.7f, half + 0.5f, d + edge);
                if (w > best) best = w;
            }
            return best;
        }

        /// <summary>可以放裝飾物的位置（不在城牆內、小路、池塘上）</summary>
        public static bool IsOpen(float x, float z, float margin = 0f)
        {
            if (TownLayout.InTown(x, z, 2.5f + margin)) return false;
            if (HarborScene.Active && (z > HarborScene.ShoreZ - 3f - margin || HarborScene.InPlaza(x, z, 2.5f + margin))) return false;   // 燈塔港的廣場、碼頭、海
            if (ForestScene.Active && ForestScene.InClearing(x, z, margin)) return false;   // 森林樹屋村的空地（大樹、營火）
            if (MountainScene.Active && MountainScene.Built(x, z, margin)) return false;   // 山上石屋村的廣場、梯田
            if (StoryScene.On && StoryScene.Built(x, z, margin)) return false;   // 新故事的房子、田、河（第 28 批）
            if (MatchManager.InArena && MatchManager.OpenField(x, z, margin)) return false;   // 對戰競技場中間的戰場
            if (StageManager.InStage && StageManager.OpenField(x, z, margin)) return false;   // 闖關的路線
            if (StageDecor.InSea(z, margin)) return false;   // 第 4 關北邊的海
            if (MapRegistry.NearPortal(new Vector3(x, 0f, z), 6f + margin)) return false;   // 傳送點周圍留空，不會被樹叢擋住
            if (TownBuilder.Inside(x, z, 1.5f + margin)) return false;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(PondCenter.x, PondCenter.z)) < PondRadius + 1.5f + margin) return false;
            return PathWeight(x, z) < 0.05f;
        }

        /// <summary>城牆內鋪石板：1 = 石板，邊緣稍微不規則</summary>
        static float TownStone(float x, float z, float n)
        {
            if (ChapterMap.On) return ChapterMap.Paved(x, z, n);
            if (StoryScene.On) return StoryScene.Paved(x, z, n);
            if (!TownLayout.Enabled) return HarborScene.Active ? HarborScene.Paved(x, z, n) : MountainScene.Active ? MountainScene.Paved(x, z, n) : StageDecor.Paved(z, n);   // 燈塔港、山上石屋村的石板廣場、第 4 關的碼頭
            float d = Mathf.Max(Mathf.Abs(x) - (float)TownLayout.WallX, Mathf.Max((float)TownLayout.WallS - z, z - (float)TownLayout.WallN));
            return 1f - SS(-0.4f, 0.2f, d + (n - 0.5f) * 0.6f);
        }

        // ───────────────────────── 地面 ─────────────────────────

        public static GameObject BuildGround(Transform parent)
        {
            if (minimap != null) Object.Destroy(minimap);   // 換地圖：小地圖貼圖重新產生
            minimap = null;
            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);

            float h = GroundHalf;
            // 用「切線」把地面切成幾塊長方形，運河水面那幾塊不放（下陷的水道）。沒有運河時只有一整塊，和原本一樣。
            // 貼圖座標照原本：地圖左下角 (0,0)、右上角 (1,1)
            var holes = TownCanal.Holes();
            holes.AddRange(HarborScene.Holes());   // 燈塔港的海（棧橋留著）
            holes.AddRange(ChapterMap.Holes());    // 第 1 章的河（第 24 批）
            holes.AddRange(StoryScene.Holes());    // 星落村的河（第 28 批）
            var xs = new List<float> { -h, h };
            var zs = new List<float> { -h, h };
            foreach (var r in holes) { xs.Add(r.xMin); xs.Add(r.xMax); zs.Add(r.yMin); zs.Add(r.yMax); }
            xs.Sort();
            zs.Sort();
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < zs.Count; j++)
                {
                    float x0 = xs[i], x1 = xs[i + 1], z0 = zs[j], z1 = zs[j + 1];
                    if (x1 - x0 < 0.001f || z1 - z0 < 0.001f) continue;   // 重複的切線
                    var mid = new Vector2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
                    bool inHole = false;
                    foreach (var r in holes) if (r.Contains(mid)) { inHole = true; break; }
                    if (inHole) continue;
                    int n = verts.Count;
                    verts.Add(new Vector3(x0, 0f, z0)); verts.Add(new Vector3(x0, 0f, z1));
                    verts.Add(new Vector3(x1, 0f, z1)); verts.Add(new Vector3(x1, 0f, z0));
                    for (int k = n; k < n + 4; k++) uvs.Add(new Vector2((verts[k].x + h) / (2f * h), (verts[k].z + h) / (2f * h)));
                    tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                    tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
                }
            var mesh = new Mesh { name = "GroundMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            Material mat = BuildSplatMaterial();   // 有外部地面貼圖時用手繪貼圖混合
            if (mat == null)
            {
                var gsrc = Resources.Load<Material>("GroundDetail");
                mat = gsrc != null ? new Material(gsrc) : WorldBuilder.NewMaterial();
                mat.color = Color.white;
                mat.mainTexture = BuildGroundTexture(1536);
                mat.SetTexture("_DetailAlbedoMap", BuildDetailTexture());
                mat.SetTextureScale("_DetailAlbedoMap", new Vector2(70f, 70f));
                mat.EnableKeyword("_DETAIL_MULX2");
                mat.SetFloat("_Glossiness", 0.04f);
            }
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<Ground>();
            return go;
        }

        /// <summary>
        /// 外部地面貼圖：Art/Environment/ground_grass.png、ground_dirt.png、ground_stone.png（可重複拼貼的方形圖）。
        /// 有任何一張就改用手繪貼圖混合；缺的那張用程式產生的單色雜訊代替。每張貼圖鋪 4 公尺。
        /// </summary>
        static Material BuildSplatMaterial()
        {
            var grass = ArtLibrary.LoadEnvTexture("ground_grass");
            var dirt = ArtLibrary.LoadEnvTexture("ground_dirt");
            var stone = ArtLibrary.LoadEnvTexture("ground_stone");
            if (grass == null && dirt == null && stone == null) return null;

            var src = Resources.Load<Material>("GroundSplat");
            if (src == null) { Debug.LogWarning("[Art] 找不到 GroundSplat 材質，改用預設地面"); return null; }
            var m = new Material(src);
            m.SetTexture("_Control", BuildControlTexture(512));
            m.SetTexture("_Grass", grass != null ? grass : FlatTile(C(0.34f, 0.46f, 0.19f)));
            m.SetTexture("_Dirt", dirt != null ? dirt : FlatTile(C(0.55f, 0.44f, 0.30f)));
            m.SetTexture("_Stone", stone != null ? stone : FlatTile(C(0.66f, 0.62f, 0.55f)));
            m.SetFloat("_Tiling", GroundHalf * 2f / 4f);

            // 泥土：降低飽和度、偏黃褐，比較像被踩實的土路（素材的泥土偏紅偏深）
            m.SetFloat("_DirtDesat", 0.45f);
            m.SetColor("_DirtTint", new Color(1.45f, 1.38f, 1.18f, 1f));
            // 石板：略暖略亮，再疊上磚縫圖案（一張圖 = 2×2 塊、每塊 2.2 公尺）
            m.SetColor("_StoneTint", new Color(1.08f, 1.04f, 0.96f, 1f));
            m.SetTexture("_Tiles", BuildTileMask());
            m.SetFloat("_TileTiling", GroundHalf * 2f / 4.4f);
            return m;
        }

        /// <summary>
        /// 廣場石板的磚縫：灰階圖（0.8 = 原亮度），2 列 × 2 塊，第二列錯開半塊，可無縫重複。
        /// 每塊石板亮度略有不同，磚縫是暗線，邊緣有一點立體的亮邊。
        /// </summary>
        static Texture2D BuildTileMask()
        {
            const int S = 256;
            var px = new Color[S * S];
            var rng = new System.Random(42);
            float[,] shade = new float[2, 3];
            for (int r = 0; r < 2; r++) for (int c = 0; c < 3; c++) shade[r, c] = 0.74f + (float)rng.NextDouble() * 0.12f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = y / (float)S * 2f;           // 0~2 列
                    int row = (int)v;
                    float fv = v - row;
                    float u = x / (float)S * 2f + (row == 1 ? 0.5f : 0f);
                    int col = (int)u;
                    float fu = u - col;
                    col %= 2;
                    float b = shade[row, col];
                    float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv)); // 0 = 磚縫
                    if (edge < 0.025f) b = 0.48f;                                           // 磚縫
                    else if (edge < 0.06f) b *= (fu < 0.5f || fv > 0.5f) ? 1.08f : 0.9f;    // 立體邊
                    px[y * S + x] = new Color(b, b, b, 1f);
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D FlatTile(Color c)
        {
            const int s = 64;
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float n = TileNoise(x / 8f, y / 8f, 8, 5) * 0.6f + TileNoise(x / 2f, y / 2f, 32, 6) * 0.4f;
                    px[y * s + x] = c * (0.85f + n * 0.3f);
                }
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>控制圖：用跟程式地面相同的規則算出哪裡是草、土、石板，A 通道是大範圍的明暗變化</summary>
        static Texture2D BuildControlTexture(int res)
        {
            var px = new Color[res * res];
            float size = GroundHalf * 2f;
            Vector2 pond = new Vector2(PondCenter.x, PondCenter.z);
            for (int y = 0; y < res; y++)
            {
                float wz = -GroundHalf + (y + 0.5f) / res * size;
                for (int x = 0; x < res; x++)
                {
                    float wx = -GroundHalf + (x + 0.5f) / res * size;
                    float n1 = Mathf.PerlinNoise(wx * 0.025f + 11.3f, wz * 0.025f + 7.7f);
                    float n2 = Mathf.PerlinNoise(wx * 0.11f + 3.1f, wz * 0.11f + 9.4f);
                    float n3 = Mathf.PerlinNoise(wx * 0.6f + 1.7f, wz * 0.6f + 4.2f);
                    float patchN = Mathf.PerlinNoise(wx * 0.035f + 31.7f, wz * 0.035f + 17.3f) + (n2 - 0.5f) * 0.25f;
                    float dirt = Mathf.Max(SS(0.62f, 0.72f, patchN) * 0.85f, SS(0f, 0.45f, PathWeight(wx, wz)));
                    float shore = ShoreLine + (n2 - 0.5f) * 3f;
                    if (wz > shore) dirt = Mathf.Max(dirt, SS(shore, shore + 1.5f, wz));
                    float pd = Vector2.Distance(new Vector2(wx, wz), pond);
                    dirt = Mathf.Max(dirt, 1f - SS(PondRadius + 0.3f, PondRadius + 1.6f + (n2 - 0.5f) * 1.2f, pd));
                    float stone = TownStone(wx, wz, n3);
                    float grass = (1f - dirt) * (1f - stone);
                    dirt *= 1f - stone;
                    float bright = (0.86f + n1 * 0.22f + (n3 - 0.5f) * 0.06f) * 0.5f;
                    px[y * res + x] = new Color(grass, dirt, stone, bright);
                }
            }
            var t = new Texture2D(res, res, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D minimap;
        /// <summary>小地圖用的低解析度地面貼圖（範圍 = ±GroundHalf）</summary>
        public static Texture2D MinimapTexture
        {
            get { if (minimap == null) minimap = BuildGroundTexture(256); return minimap; }
            set { if (minimap != null) Object.Destroy(minimap); minimap = value; }   // 第 8～10 關自己畫的地面
        }

        static Texture2D BuildGroundTexture(int res)
        {
            var px = new Color32[res * res];
            Color grassDark = C(0.22f, 0.33f, 0.13f), grass = C(0.34f, 0.46f, 0.19f), grassLight = C(0.50f, 0.54f, 0.26f);
            Color dirtA = C(0.60f, 0.49f, 0.33f), dirtB = C(0.49f, 0.39f, 0.26f), dirtEdge = C(0.40f, 0.37f, 0.22f);
            Color sand = C(0.70f, 0.63f, 0.48f), wet = C(0.42f, 0.40f, 0.33f);
            Color stone = C(0.66f, 0.62f, 0.55f), mortar = C(0.44f, 0.41f, 0.36f), mud = C(0.40f, 0.36f, 0.26f);
            float size = GroundHalf * 2f, tile = 2.2f;
            Vector2 pond = new Vector2(PondCenter.x, PondCenter.z);

            for (int y = 0; y < res; y++)
            {
                float wz = -GroundHalf + (y + 0.5f) / res * size;
                for (int x = 0; x < res; x++)
                {
                    float wx = -GroundHalf + (x + 0.5f) / res * size;
                    float n1 = Mathf.PerlinNoise(wx * 0.025f + 11.3f, wz * 0.025f + 7.7f);
                    float n2 = Mathf.PerlinNoise(wx * 0.11f + 3.1f, wz * 0.11f + 9.4f);
                    float n3 = Mathf.PerlinNoise(wx * 0.6f + 1.7f, wz * 0.6f + 4.2f);

                    Color c = Color.Lerp(grassDark, grass, SS(0.2f, 0.7f, n1));
                    c = Color.Lerp(c, grassLight, SS(0.55f, 0.85f, n2 * 0.6f + n1 * 0.4f) * 0.7f);
                    c *= 0.9f + n3 * 0.2f;

                    // 大片的泥土空地（像被踩出來的草原）
                    float patchN = Mathf.PerlinNoise(wx * 0.035f + 31.7f, wz * 0.035f + 17.3f) + (n2 - 0.5f) * 0.25f;
                    float patch = SS(0.62f, 0.72f, patchN);
                    if (patch > 0f)
                        c = Color.Lerp(c, Color.Lerp(dirtB, dirtA, n3), patch * 0.85f);

                    // 北邊湖岸：沙灘 → 濕沙
                    float shore = ShoreLine + (n2 - 0.5f) * 3f;
                    if (wz > shore)
                    {
                        c = Color.Lerp(c, sand, SS(shore, shore + 1.5f, wz));
                        c = Color.Lerp(c, wet, SS(shore + 2.5f, shore + 4.5f, wz));
                    }

                    float p = PathWeight(wx, wz);
                    if (p > 0f)
                    {
                        Color dirt = Color.Lerp(dirtA, dirtB, n3);
                        dirt = Color.Lerp(dirtEdge, dirt, SS(0f, 0.6f, p));
                        c = Color.Lerp(c, dirt, SS(0f, 0.45f, p));
                    }

                    float pd = Vector2.Distance(new Vector2(wx, wz), pond);
                    float mudW = 1f - SS(PondRadius + 0.3f, PondRadius + 1.6f + (n2 - 0.5f) * 1.2f, pd);
                    if (mudW > 0f) c = Color.Lerp(c, mud, mudW * 0.85f);

                    float townW = TownStone(wx, wz, n3);
                    if (townW > 0f)
                    {
                        float row = Mathf.Floor(wz / tile);
                        float fx = wx / tile + ((((int)row) & 1) == 0 ? 0f : 0.5f);
                        float col = Mathf.Floor(fx);
                        float u = fx - col, v = wz / tile - row;
                        Color s = stone * (0.86f + Hash((int)col, (int)row, 7) * 0.2f);
                        float m = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                        s = Color.Lerp(mortar, s, SS(0.02f, 0.07f, m));
                        s *= 0.95f + n3 * 0.1f;
                        c = Color.Lerp(c, s, townW);
                    }
                    c.a = 1f;
                    px[y * res + x] = c;
                }
            }

            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>細節貼圖（灰階 0.5 = 不變），重複鋪在地面上增加近看的質感</summary>
        static Texture2D BuildDetailTexture()
        {
            const int res = 256;
            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float u = (float)x / res, v = (float)y / res;
                    float a = TileNoise(u * 16f, v * 16f, 16, 1);
                    float b = TileNoise(u * 48f, v * 48f, 48, 2);
                    float c = TileNoise(u * 128f, v * 128f, 128, 3);
                    float g = 0.5f + (a - 0.5f) * 0.18f + (b - 0.5f) * 0.22f + (c - 0.5f) * 0.16f;
                    if (Hash(x, y, 9) > 0.985f) g -= 0.1f;
                    byte gb = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255);
                    px[y * res + x] = new Color32(gb, gb, gb, 255);
                }
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true, true);
            return tex;
        }

        // ───────────────────────── 自然景物 ─────────────────────────

        public static void BuildNature(Transform world)
        {
            if (StageDecor.Bare)   // 雪山、祭壇、魔王城：景物都由 StageDecor 自己放，這裡只留走不出去的邊界
            {
                Obstacles.AddBox(0f, -58.4f, 0f, 70f, 2.5f);
                foreach (float bx in new[] { -58.4f, 58.4f }) Obstacles.AddBox(bx, 0f, 0f, 2.5f, 70f);
                return;
            }
            var rng = new System.Random(MapRegistry.Current != null ? MapRegistry.Current.seed : 1234);

            var solid = new GameObject("Nature").transform;     // 有影子
            solid.SetParent(world, false);
            var small = new GameObject("Ground Cover").transform; // 小草小花，不投影
            small.SetParent(world, false);

            // 外部場景素材（有放才用）
            props = new GameObject("Props").transform;            // 不合併網格（預製物、圖片植物）
            props.SetParent(world, false);
            treeSprites = ArtLibrary.LoadEnvSprites("trees");
            bushSprites = ArtLibrary.LoadEnvSprites("bushes");
            meshyNature = MeshyProps.Has(MeshyTrees[0]) && MeshyProps.Has("bush") && MeshyProps.Has(MeshyRocks[0]);
            if (meshyNature) Debug.Log("[Art] 樹、草叢、石頭、岩壁用 Meshy 模型");

            BuildCliffs(solid, rng);
            // 東、西、南邊的岩壁比地圖邊緣（58）凸進來一點：在 55.9 就擋住，人才不會走進石頭裡（燈塔港的海上沒有岩壁）
            const float edge = 58.4f;
            float northEnd = HarborScene.Active ? HarborScene.ShoreZ - 3f : 70f;
            Obstacles.AddBox(0f, -edge, 0f, 70f, 2.5f);
            foreach (float ex in new[] { -edge, edge }) Obstacles.AddBox(ex, (northEnd - 70f) * 0.5f, 0f, 2.5f, (northEnd + 70f) * 0.5f);
            BuildLake(world, solid, rng);
            BuildPond(solid, rng);

            // 樹
            int more = MapRegistry.Current != null ? MapRegistry.Current.trees : 0;   // 這張地圖自己設定的數量
            int trees = 0, treeMax = ChapterMap.On ? 170 : more > 0 ? more : ForestScene.Active ? ForestScene.Trees : 80;    // 森林樹屋村的樹多一倍
            for (int tries = 0; tries < (treeMax > 80 ? 6000 : 2000) && trees < treeMax; tries++)
            {
                float x = Rs(rng) * (WorldBuilder.MapHalf - 1f), z = Rs(rng) * (WorldBuilder.MapHalf - 1f);
                if (!IsOpen(x, z, 1f) || (ChapterMap.On && ChapterMap.Hides(x, z)) || (StoryScene.On && StoryScene.Hides(x, z))) continue;
                PlaceTree(solid, new Vector3(x, 0f, z), rng, 0.9f + R(rng) * 0.5f);
                trees++;
            }

            // 灌木叢（茂密的大片樹叢）
            for (int i = 0, n = 0; i < 3000 && n < 80; i++)
            {
                float x = Rs(rng) * WorldBuilder.MapHalf, z = Rs(rng) * WorldBuilder.MapHalf;
                if (!IsOpen(x, z)) continue;
                PlaceBush(solid, new Vector3(x, 0f, z), rng);
                n++;
            }

            // 石頭
            for (int i = 0, n = 0; i < 1500 && n < 70; i++)
            {
                float x = Rs(rng) * WorldBuilder.MapHalf, z = Rs(rng) * WorldBuilder.MapHalf;
                if (!IsOpen(x, z)) continue;
                PlaceRock(solid, new Vector3(x, 0f, z), rng, 0.5f + R(rng) * 1.1f);
                n++;
            }

            // 草叢（也長在小路邊緣與城鎮外圍）
            for (int i = 0, n = 0; i < 6000 && n < 900; i++)
            {
                float x = Rs(rng) * WorldBuilder.MapHalf, z = Rs(rng) * WorldBuilder.MapHalf;
                if (TownLayout.InTown(x, z, 0.5f)) continue;
                if (HarborScene.Active && (z > HarborScene.ShoreZ - 1f || HarborScene.InPlaza(x, z, 0.5f))) continue;
                if (MountainScene.Active && MountainScene.Built(x, z, 0.5f)) continue;
                if (ChapterMap.On && (ChapterMap.InRiver(x, 0.3f) || ChapterMap.Paved(x, z, 0.5f) > 0.3f)) continue;
                if (StoryScene.On && StoryScene.Built(x, z, 0.2f)) continue;
                if (StageDecor.Paved(z, 0.5f) > 0.2f) continue;   // 第 4 關的石板上不長草
                if (PathWeight(x, z) > 0.35f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(PondCenter.x, PondCenter.z)) < PondRadius) continue;
                GrassTuft(small, new Vector3(x, 0f, z), rng);
                n++;
            }

            // 花
            for (int i = 0, n = 0; i < 4000 && n < 260; i++)
            {
                float x = Rs(rng) * WorldBuilder.MapHalf, z = Rs(rng) * WorldBuilder.MapHalf;
                if (!IsOpen(x, z)) continue;
                Flowers(small, new Vector3(x, 0f, z), rng);
                n++;
            }

            // 城鎮廣場的花壇（只有城鎮地圖才有）
            for (int i = 0; TownLayout.Enabled && i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (WorldBuilder.TownRadius - 2.5f);
                if (Mathf.Abs(p.z - 5f) < 2.5f && Mathf.Abs(p.x) < 7f) continue; // 別擋到 NPC
                if (MeshyProps.SpawnFit("flowerbed", world, p, i * 45f, new Vector3(1.8f, 0f, 1.8f)) == null)   // 沒有 Meshy 花壇時用原本的方塊
                {
                    WorldBuilder.Part(PrimitiveType.Cylinder, solid, p + Vector3.up * 0.15f, new Vector3(1.6f, 0.15f, 1.6f), RockCols[2]);
                    WorldBuilder.Part(PrimitiveType.Sphere, solid, p + Vector3.up * 0.4f, new Vector3(1.3f, 0.5f, 1.3f), LeafCols[1]);
                    Flowers(small, p + Vector3.up * 0.45f, rng);
                }
                Obstacles.AddCircle(p.x, p.z, 0.8f);
            }

            BuildDistance(world);   // 地圖外的遠景（用自己的亂數，不影響上面樹和石頭的位置）

            // 擋住角色的樹、石頭、草叢、岩壁會以網點變淡（Meshy 模型的材質本來就是可變淡的 TownDither，只是之前沒有登記）
            var fader = props.gameObject.AddComponent<TownFader>();
            foreach (Transform c in props) fader.Add(c.gameObject);
            Debug.Log("[Art] 野外景物登記變淡：" + fader.Count + " 個（共 " + props.childCount + " 個，矮於 1.2 公尺的不登記）");

            Combine(solid, true);
            Combine(small, false);
        }

        static void BuildCliffs(Transform root, System.Random rng)
        {
            float H = WorldBuilder.MapHalf;
            // 傳送點路口的岩壁：照樣產生（亂數順序不變），放進這個暫存物件，最後刪掉
            var gap = new GameObject("CliffGap").transform;
            for (int side = 1; side < 4; side++)   // 北邊是湖，不做岩壁
            {
                // 1 南(-z，靠近鏡頭，做矮一點才不會擋視線) 2 東 3 西
                float hMul = side == 1 ? 0.45f : 1.1f;
                for (float t = -H - 10f; t <= H + 10f; t += 2.6f)
                {
                    var r = CliffGap(side, t) || (HarborScene.Active && side >= 2 && t > HarborScene.ShoreZ - 3f) ? gap : root;   // 燈塔港：海上不放岩壁
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float off = H + 2.4f + layer * 3.6f + R(rng) * 1.4f;
                        float hgt = (2.6f + R(rng) * 3.2f + layer * 2.6f) * hMul;
                        Vector3 pos;
                        if (side == 0) pos = new Vector3(t, 0f, off);
                        else if (side == 1) pos = new Vector3(t, 0f, -off);
                        else if (side == 2) pos = new Vector3(off, 0f, t);
                        else pos = new Vector3(-off, 0f, t);

                        float w = 2.8f + R(rng) * 2.4f, d = 2.8f + R(rng) * 2.4f;
                        float yaw = R(rng) * 360f;
                        if (meshyNature)
                        {
                            // Meshy 岩壁：最前排是岩石堆、後兩排是岩壁（細緻的一面朝地圖中間，南邊朝鏡頭），照原本的高度放大，三層疊成岩壁；外層偶爾長一棵樹
                            // 沒有第 4 批的模型時照舊用石頭；石頭的亂數照樣抽（只在不是路口時抽，和原本一樣），後面樹和石頭的位置才不會變
                            string rock = r != gap ? MeshyRocks[rng.Next(MeshyRocks.Length)] : null;
                            // 第 1 排岩石堆；第 2 排照石頭抽到哪一種，一半岩壁、一半岩石堆；第 3 排照舊用石頭（比較不像整面磚牆）
                            string cliff = layer == 0 ? RockOutcrop : layer == 1 ? (rock == MeshyRocks[0] ? CliffWall : RockOutcrop) : null;
                            if (cliff != null && MeshyProps.Has(cliff)) { rock = cliff; yaw = CliffFace(side) + (yaw % 60f - 30f); }
                            if (r != gap)
                            {
                                var cg = MeshyProps.Spawn(rock, props, pos + Vector3.down * 0.3f, yaw, new Vector3(0f, hgt + 0.3f, 0f), false);
                                // 三排疊在一起互相遮影子，整面太暗：岩壁、石頭不接受影子（照樣投影到地上）
                                if (cg != null) foreach (var cr in cg.GetComponentsInChildren<Renderer>()) cr.receiveShadows = false;
                            }
                            if (layer > 0 && R(rng) < 0.35f && r != gap) MeshyTree(pos + Vector3.up * (hgt - 0.6f), rng, 0.9f + R(rng) * 0.6f);
                            continue;
                        }
                        var rot = Quaternion.Euler(Rs(rng) * 6f, yaw, Rs(rng) * 6f);
                        WorldBuilder.Part(PrimitiveType.Cube, r, pos + Vector3.up * (hgt * 0.5f - 0.3f), new Vector3(w, hgt, d), Pick(rng, RockCols), rot);
                        if (hgt > 2.2f)
                            WorldBuilder.Part(PrimitiveType.Cube, r, pos + Vector3.up * (hgt * 0.42f), new Vector3(w * 1.03f, 0.28f, d * 1.03f), Pick(rng, RockDark), rot);
                        WorldBuilder.Part(PrimitiveType.Sphere, r, pos + Vector3.up * (hgt - 0.25f), new Vector3(w * 1.08f, 0.8f, d * 1.08f), Pick(rng, MossCols), Quaternion.Euler(0f, yaw, 0f));
                        if (layer > 0 && R(rng) < 0.35f)
                            Tree(r, pos + Vector3.up * (hgt - 0.3f), rng, 0.9f + R(rng) * 0.6f);
                    }
                    // 岩壁底部的小石頭與草叢，讓邊界自然一點
                    if (R(rng) < 0.6f)
                    {
                        float off = H + 0.8f;
                        Vector3 p = side == 0 ? new Vector3(t, 0f, off) : side == 1 ? new Vector3(t, 0f, -off)
                                  : side == 2 ? new Vector3(off, 0f, t) : new Vector3(-off, 0f, t);
                        if (meshyNature)
                        {
                            if (r == gap) { }
                            else if (R(rng) < 0.5f) MeshyProps.Spawn(MeshyRocks[rng.Next(MeshyRocks.Length)], props, p, R(rng) * 360f, new Vector3(0f, 0.6f + R(rng) * 0.8f, 0f), false);
                            else MeshyProps.Spawn("bush", props, p, R(rng) * 360f, new Vector3(0f, 1.1f, 0f), false);
                        }
                        else if (R(rng) < 0.5f) Rock(r, p, rng, 0.6f + R(rng) * 0.8f);
                        else Bush(r, p, rng);
                    }
                }
            }
            Object.Destroy(gap.gameObject);
        }

        /// <summary>這段岩壁在傳送點的路口上（side：1 南、2 東、3 西；t = 沿著岩壁的位置）</summary>
        static bool CliffGap(int side, float t)
        {
            var m = MapRegistry.Current;
            if (m == null) return false;
            if (StoryScene.On && StoryScene.Gap(side, t)) return true;   // 走路就能過去的路口（第 28 批）
            float H = WorldBuilder.MapHalf;
            for (int i = 0; i < m.portals.Length; i++)
            {
                Vector3 p = MapRegistry.PortalPos(m, i);
                bool near = side == 1 ? p.z < -H + 10f : side == 2 ? p.x > H - 10f : side == 3 && p.x < -H + 10f;
                float along = side == 1 ? p.x : p.z;
                if (near && Mathf.Abs(t - along) < 5f) return true;
            }
            return false;
        }

        /// <summary>第 4 批岩壁模型細緻的一面朝 +z，轉成朝地圖中間（side：1 南、2 東、3 西）。南邊的岩壁鏡頭是從南邊看，改朝鏡頭（-z）</summary>
        static float CliffFace(int side) { return side == 2 ? -90f : side == 3 ? 90f : 180f; }

        /// <summary>北邊的大湖：水面、岸邊石頭與樹叢、遠方山脈</summary>
        static void BuildLake(Transform world, Transform root, System.Random rng)
        {
            float H = WorldBuilder.MapHalf;
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.Destroy(water.GetComponent<Collider>());
            water.name = "Lake";
            water.transform.SetParent(world, false);
            float shoreZ = HarborScene.Active ? HarborScene.ShoreZ : H + 4f;   // 燈塔港：海岸在碼頭邊，海面比碼頭低
            water.transform.position = new Vector3(0f, HarborScene.Active ? HarborScene.SeaY : 0.06f, shoreZ + 120f);
            water.transform.localScale = new Vector3(50f, 1f, 24f); // 500 x 240
            // 會動的水面：湖岸在 z = H + 4，往北 14 公尺內由淺變深；燈塔港是比較深藍的海
            // 湖：岸邊淺綠、往北 24 公尺內變成深藍（原本青綠色、14 公尺就全深）；波紋大一點，白色水紋比較少
            var wm = HarborScene.Active
                ? WaterMaterial("Sea", C(0.22f, 0.46f, 0.52f), C(0.06f, 0.17f, 0.32f), 1f, Vector3.zero, 0f, shoreZ, 18f, 0.5f, 1.8f)
                : WaterMaterial("Lake", C(0.34f, 0.60f, 0.56f), C(0.08f, 0.22f, 0.40f), 1f, Vector3.zero, 0f, H + 4f, 18f, 1.2f, 2.0f);   // 淺水暗一點，18 公尺內變深藍
            if (HarborScene.Active && wm != null)
            {
                // 海反射的天空調暗（預設值太亮，海面整片偏白）
                wm.SetColor("_SkyTop", C(0.20f, 0.30f, 0.40f));
                wm.SetColor("_SkyHorizon", C(0.36f, 0.42f, 0.48f));
            }
            else if (wm != null)
            {
                // 湖反射的天空也調暗（預設的地平線色太亮，湖面整片亮青色、白色水紋）；比海亮一點
                wm.SetColor("_SkyTop", C(0.30f, 0.44f, 0.58f));
                wm.SetColor("_SkyHorizon", C(0.52f, 0.62f, 0.68f));
            }
            if (wm == null)
            {
                wm = WorldBuilder.NewMaterial();
                wm.color = C(0.16f, 0.38f, 0.42f);
                wm.SetFloat("_Glossiness", 0.9f);
            }
            var wr = water.GetComponent<Renderer>();
            wr.sharedMaterial = wm;
            wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 岸邊：零星的石頭、蘆葦叢
            for (float t = -H - 10f; !HarborScene.Active && t <= H + 10f; t += 3.2f)   // 燈塔港是石砌碼頭，不放
            {
                float z = H + 2.5f + Rs(rng) * 1.2f;
                if (R(rng) < 0.45f) Rock(root, new Vector3(t + Rs(rng), 0f, z), rng, 0.5f + R(rng) * 0.9f);
                if (R(rng) < 0.5f) Reeds(root, new Vector3(t + Rs(rng) * 1.5f, 0f, z + 1.5f + R(rng)), rng);
            }

            // 湖對岸的山（被霧淡化成剪影）：有 Meshy 雪山就用雪山（高度照原本，寬約高度的 1.26 倍）
            Color[] mount = { C(0.36f, 0.44f, 0.38f), C(0.42f, 0.50f, 0.44f), C(0.32f, 0.40f, 0.36f) };
            bool meshyMountain = MeshyProps.Has(SnowMountain);
            for (int i = 0; i < 9; i++)
            {
                float x = -160f + i * 40f + Rs(rng) * 12f;
                float z = H + 95f + R(rng) * 40f;
                float w = 45f + R(rng) * 30f, h = 22f + R(rng) * 22f;
                Color mc = Pick(rng, mount);   // 用 Meshy 時也照樣抽，亂數順序不變
                if (meshyMountain) FarFogged(MeshyProps.Spawn(SnowMountain, props, new Vector3(x, -h * 0.15f, z), 180f + Mathf.Abs(x * 7f) % 40f - 20f, new Vector3(w, h, 0f), false), 0.25f);
                else WorldBuilder.Part(PrimitiveType.Sphere, root, new Vector3(x, -h * 0.15f, z), new Vector3(w, h, w * 0.7f), mc);
            }
            // 湖中小島：有 Meshy 丘陵就用丘陵（寬 14 公尺、沉到水面下 3 公尺，露出草地和兩棵樹）。
            // 原本的扁球和樹照樣產生（亂數順序才不會變），放進暫存物件最後刪掉
            var oldIsles = MeshyProps.Has(Hill) ? new GameObject("OldIslands").transform : root;
            float waterY = water.transform.position.y;
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new Vector3(-40f + i * 38f + Rs(rng) * 8f, 0f, H + 30f + R(rng) * 25f);
                WorldBuilder.Part(PrimitiveType.Sphere, oldIsles, p, new Vector3(14f, 3f, 10f), Pick(rng, RockCols));
                WorldBuilder.Part(PrimitiveType.Sphere, oldIsles, p + Vector3.up * 1.2f, new Vector3(12f, 2f, 8f), Pick(rng, MossCols));
                for (int k = 0; k < 3; k++) Tree(oldIsles, p + new Vector3(Rs(rng) * 4f, 1.6f, Rs(rng) * 3f), rng, 1.1f);
                if (oldIsles != root)
                    MeshyProps.Spawn(Hill, props, new Vector3(p.x, waterY - 3f, p.z), Mathf.Abs(p.x * 13f) % 360f, new Vector3(14f, 0f, 14f), false);
            }
            if (oldIsles != root) Object.Destroy(oldIsles.gameObject);
        }

        static void Reeds(Transform root, Vector3 pos, System.Random rng)
        {
            int n = 5 + rng.Next(4);
            Color c = Pick(rng, MossCols);
            for (int i = 0; i < n; i++)
            {
                float hh = 0.7f + R(rng) * 0.6f;
                Vector3 o = new Vector3(Rs(rng) * 0.4f, hh * 0.45f, Rs(rng) * 0.4f);
                WorldBuilder.Part(PrimitiveType.Cube, root, pos + o, new Vector3(0.06f, hh, 0.06f), c, Quaternion.Euler(Rs(rng) * 12f, 0f, Rs(rng) * 12f));
            }
        }

        static void BuildPond(Transform root, System.Random rng)
        {
            Obstacles.AddCircle(PondCenter.x, PondCenter.z, PondRadius + 0.7f);   // 水池連同池邊的石頭
            var water = WorldBuilder.Part(PrimitiveType.Cylinder, null, PondCenter + Vector3.up * 0.03f,
                new Vector3(PondRadius * 2f, 0.02f, PondRadius * 2f), Color.white);
            water.name = "Pond";
            water.transform.SetParent(root.parent, true); // 水面要保持獨立材質（不合併）
            // 會動的水面：池邊 3 公尺內由淺變深，池邊一圈水花
            var wm = WaterMaterial("Pond", C(0.46f, 0.72f, 0.70f), C(0.12f, 0.32f, 0.50f), 0f, PondCenter, PondRadius, 0f, 3f, 0.45f, 1f);   // 中間偏深藍
            if (wm == null)
            {
                wm = WorldBuilder.NewMaterial();
                wm.color = C(0.30f, 0.55f, 0.72f);
                wm.SetFloat("_Glossiness", 0.92f);
            }
            water.GetComponent<Renderer>().sharedMaterial = wm;
            water.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            for (int i = 0; i < 5; i++) // 荷葉
            {
                float a = R(rng) * Mathf.PI * 2f, r = R(rng) * (PondRadius - 1.2f);
                Vector3 p = PondCenter + new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r);
                WorldBuilder.Part(PrimitiveType.Cylinder, root, p, new Vector3(0.8f, 0.01f, 0.8f), MossCols[2]);
                if (i % 2 == 0) WorldBuilder.Part(PrimitiveType.Sphere, root, p + Vector3.up * 0.08f, Vector3.one * 0.18f, FlowerCols[2]);
            }
            for (int i = 0; i < 14; i++) // 池邊石頭
            {
                float a = i / 14f * Mathf.PI * 2f + Rs(rng) * 0.2f;
                Vector3 p = PondCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (PondRadius + 0.3f + R(rng) * 0.4f);
                Rock(root, p, rng, 0.4f + R(rng) * 0.5f);
            }
        }

        // ───────────────────────── 水面 ─────────────────────────

        static Shader waterShader;

        /// <summary>
        /// 會動的水面材質（Resources/Water.shader）。shape 0 = 圓形水池（center、radius），1 = 湖岸是一條東西向的線（shoreZ 以北是水）。
        /// depthRange = 離岸多遠變成深水，foamWidth = 岸邊水花寬度，waveScale 越小波紋越細。
        /// 找不到 shader 時回傳 null，呼叫的地方會用回原本的單色水面。
        /// </summary>
        public static Material WaterMaterial(string name, Color shallow, Color deep, float shape, Vector3 center, float radius,
            float shoreZ, float depthRange, float foamWidth, float waveScale)
        {
            if (waterShader == null) waterShader = Resources.Load<Shader>("Water");
            if (waterShader == null || !waterShader.isSupported) { Debug.LogWarning("[Art] 找不到 Water shader，水面維持單色"); return null; }
            var m = new Material(waterShader) { name = name };
            m.SetColor("_Shallow", shallow);
            m.SetColor("_Deep", deep);
            m.SetFloat("_Shape", shape);
            m.SetVector("_Center", new Vector4(center.x, center.z, 0f, 0f));
            m.SetFloat("_Radius", radius);
            m.SetFloat("_ShoreZ", shoreZ);
            m.SetFloat("_DepthRange", depthRange);
            m.SetFloat("_FoamWidth", foamWidth);
            m.SetFloat("_WaveScale", waveScale);
            m.SetFloat("_Bands", 4f);          // 手繪感：深淺分 4 層色帶
            m.SetFloat("_FoamLine", 1f);       // 離岸一點的第二道白浪線
            m.SetFloat("_SkyStrength", 0.7f);  // 天空倒影調淡（原本湖面整片白色水紋太亮）
            return m;
        }

        // ───────────────────────── 遠景 ─────────────────────────

        /// <summary>遠景混進去的霧色（和 SetupAtmosphere 的霧相同，越遠的東西越接近這個顏色）</summary>
        static readonly Color FarFog = C(0.80f, 0.76f, 0.66f);   // 暖灰色霧氣（和 SetupAtmosphere 的霧、天空的地平線相同）

        /// <summary>
        /// 地圖外的遠景：大片地面＋三層越來越遠、越來越淡的森林帶、丘陵、遠山。
        /// 鏡頭往下看 45 度看不到地平線，所以遠景放在鏡頭看得到的距離內（地圖中心外 72～150 公尺）。
        /// 用自己的亂數，不影響地圖裡樹和石頭的位置；最後合併成少數幾個網格。
        /// </summary>
        static void BuildDistance(Transform world)
        {
            var root = new GameObject("Distance").transform;
            root.SetParent(world, false);
            var rng = new System.Random((MapRegistry.Current != null ? MapRegistry.Current.seed : 1234) + 777);
            float H = WorldBuilder.MapHalf;
            var farTrees = new GameObject("Distance Trees").transform;   // Meshy 遠景樹（有貼圖，不能跟球體合併）
            farTrees.SetParent(world, false);
            var mountains = new GameObject("Distance Mountains").transform;   // Meshy 遠景丘陵、雪山（同上，不合併）
            mountains.SetParent(world, false);

            // 地圖外的大片地面：頂面比地圖的地面低 0.1 公尺，遠處被霧淡化（原本這裡是空的，只看得到背景色）
            // 圍在地圖外面的 4 塊（地圖的地面挖了運河的洞，正下方不能再墊一整塊，不然從洞裡看得到）
            var farColor = Color.Lerp(C(0.25f, 0.37f, 0.16f), FarFog, 0.2f);
            float inner = GroundHalf - 1f, outer = 320f, band = outer - inner, mid = (inner + outer) * 0.5f;
            if (!HarborScene.Active) WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.3f, mid), new Vector3(outer * 2f, 0.4f, band), farColor);    // 北（燈塔港北邊是海）
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.3f, -mid), new Vector3(outer * 2f, 0.4f, band), farColor);   // 南
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(mid, -0.3f, 0f), new Vector3(band, 0.4f, inner * 2f), farColor);    // 東
            WorldBuilder.Part(PrimitiveType.Cube, root, new Vector3(-mid, -0.3f, 0f), new Vector3(band, 0.4f, inner * 2f), farColor);   // 西

            for (int side = 0; side < 4; side++)   // 0 北（湖對岸）、1 南、2 東、3 西
            {
                float near = side == 0 ? H + 46f : H + 14f;   // 北邊隔著湖，再遠一點
                float low = side == 1 ? 0.7f : 1f;            // 南邊靠近鏡頭，矮一點才不會擋住角色
                var turn = Quaternion.Euler(0f, side >= 2 ? 90f : 0f, 0f);   // 丘陵、山的長邊沿著地圖邊

                // 第一層：森林帶（兩排樹冠，後排稍高、稍淡）
                for (float t = -H - 70f; t <= H + 70f; t += 4.5f)
                    for (int row = 0; row < 2; row++)
                    {
                        float s = (2.6f + R(rng) * 2.2f) * low;
                        float off = near + row * 6f + R(rng) * 3f;
                        Color c = Color.Lerp(LeafCols[rng.Next(LeafCols.Length)], FarFog, 0.25f + row * 0.12f);
                        Vector3 p = SidePos(side, t + Rs(rng) * 1.5f, off);
                        if (HarborScene.InSea(p)) continue;
                        if (meshyNature) { FarTree(farTrees, p, s); continue; }   // 有 Meshy 樹：換成真的樹
                        WorldBuilder.Part(PrimitiveType.Sphere, root, p + Vector3.up * (s * 1.1f + row * 0.8f), new Vector3(s * 1.7f, s * 2f, s * 1.7f), c);
                    }

                // 第二層：丘陵
                for (float t = -H - 110f; t <= H + 110f; t += 22f)
                {
                    float w = 34f + R(rng) * 18f, h = (14f + R(rng) * 10f) * low;
                    Color c = Color.Lerp(MossCols[rng.Next(MossCols.Length)], FarFog, 0.45f);
                    Vector3 p = SidePos(side, t + Rs(rng) * 6f, near + 34f + R(rng) * 10f);
                    if (HarborScene.InSea(p)) continue;
                    if (MeshyProps.Has(Hill))   // Meshy 丘陵：寬照原本（高約寬的 0.55 倍），往下沉一點；方向用位置決定，不用亂數
                    {
                        FarFogged(MeshyProps.Spawn(Hill, mountains, p + Vector3.down * (h * 0.15f), Mathf.Abs(p.x * 17f + p.z * 5f) % 360f, new Vector3(w, 0f, 0f), false), 0.2f);
                        continue;
                    }
                    WorldBuilder.Part(PrimitiveType.Sphere, root, p + Vector3.up * (-h * 0.2f), new Vector3(w, h, w * 0.8f), c, turn);
                }

                // 第三層：遠山（最淡、偏藍）
                for (float t = -H - 160f; t <= H + 160f; t += 40f)
                {
                    float w = 55f + R(rng) * 30f, h = 38f + R(rng) * 20f;
                    Color c = Color.Lerp(rng.Next(2) == 0 ? C(0.36f, 0.44f, 0.42f) : C(0.42f, 0.48f, 0.50f), FarFog, 0.62f);
                    Vector3 p = SidePos(side, t + Rs(rng) * 10f, near + 60f + R(rng) * 15f);
                    if (HarborScene.InSea(p)) continue;
                    if (MeshyProps.Has(SnowMountain))   // Meshy 雪山：比原本的球高一成，往下沉四分之一，細緻的一面大致朝鏡頭
                    {
                        FarFogged(MeshyProps.Spawn(SnowMountain, mountains, p + Vector3.down * (h * 0.25f), 180f + Mathf.Abs(p.x * 11f + p.z * 3f) % 40f - 20f, new Vector3(0f, h * 1.1f, 0f), false), 0.25f);
                        continue;
                    }
                    WorldBuilder.Part(PrimitiveType.Sphere, root, p + Vector3.up * (-h * 0.25f), new Vector3(w, h, w * 0.7f), c, turn);
                }
            }
            Combine(root, false);   // 合併成少數幾個網格，不投影
        }

        static readonly Dictionary<Material, Material> farMats = new Dictionary<Material, Material>();

        /// <summary>
        /// 遠景的一棵 Meshy 樹：樹種、朝向用位置決定（不用亂數，後面丘陵、遠山的位置才不會變）。
        /// 高度約 8～15 公尺，混 30% 霧色看起來比較遠，不投影。
        /// </summary>
        static void FarTree(Transform parent, Vector3 p, float s)
        {
            int k = (int)Mathf.Abs(p.x * 7.3f + p.z * 3.1f) % MeshyTrees.Length;
            float yaw = Mathf.Abs(p.x * 37f + p.z * 11f) % 360f;
            var go = MeshyProps.Spawn(MeshyTrees[k], parent, p, yaw, new Vector3(0f, MeshyTreeH[k] * s * 0.55f, 0f), false);
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                var src = r.sharedMaterial;
                if (src == null) continue;
                if (!farMats.TryGetValue(src, out var m) || m == null)
                {
                    m = new Material(src) { name = src.name + "_far" };
                    m.color = Color.Lerp(Color.white, FarFog, 0.3f);
                    farMats[src] = m;
                }
                r.sharedMaterial = m;
            }
        }

        static readonly Dictionary<(Material, float), Material> fogMats = new Dictionary<(Material, float), Material>();

        /// <summary>
        /// 遠景的 Meshy 山、丘陵：顏色混 amount（0～1）的霧色，看起來比較遠；不投影、不接受影子。
        /// 同一個材質、同一個比例共用一份複製的材質。go 是 null（沒有模型）時什麼都不做。
        /// </summary>
        public static void FarFogged(GameObject go, float amount)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                var src = r.sharedMaterial;
                if (src == null || amount <= 0f) continue;
                var key = (src, amount);
                if (!fogMats.TryGetValue(key, out var m) || m == null)
                {
                    m = new Material(src) { name = src.name + "_fog" };
                    m.color = Color.Lerp(Color.white, FarFog, amount);
                    fogMats[key] = m;
                }
                r.sharedMaterial = m;
            }
        }

        /// <summary>地圖某一邊外面的位置：t = 沿著邊的位置，off = 離地圖中心多遠</summary>
        static Vector3 SidePos(int side, float t, float off)
        {
            return side == 0 ? new Vector3(t, 0f, off) : side == 1 ? new Vector3(t, 0f, -off)
                 : side == 2 ? new Vector3(off, 0f, t) : new Vector3(-off, 0f, t);
        }

        static void Tree(Transform root, Vector3 pos, System.Random rng, float s)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(root, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, R(rng) * 360f, 0f);

            if (R(rng) < 0.3f)
            {
                // 針葉樹：層層疊起的扁球
                float h = (1.0f + R(rng) * 0.6f) * s;
                WorldBuilder.Part(PrimitiveType.Cylinder, t, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.3f * s, h * 0.5f, 0.3f * s), Pick(rng, TrunkCols));
                // 深色細長樹幹芯＋由下往上越來越小的深綠葉團
                WorldBuilder.Part(PrimitiveType.Cylinder, t, new Vector3(0f, h + 1.2f * s, 0f), new Vector3(0.22f * s, 1.4f * s, 0.22f * s), Pick(rng, TrunkCols));
                for (int i = 0; i < 4; i++)
                {
                    float r = (1.5f - i * 0.3f) * s;
                    LeafClump(t, new Vector3(0f, h + 0.2f * s + i * 0.85f * s, 0f), r, 6, rng, 2);
                }
            }
            else
            {
                // 闊葉樹：樹幹＋幾團樹冠，頂端一團亮色
                float h = (1.6f + R(rng) * 1.3f) * s;
                WorldBuilder.Part(PrimitiveType.Cylinder, t, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.34f * s, h * 0.5f, 0.34f * s), Pick(rng, TrunkCols),
                    Quaternion.Euler(Rs(rng) * 4f, 0f, Rs(rng) * 4f));
                float cy = h + 0.7f * s;
                // 暗色樹冠內芯（避免從葉縫看穿）
                WorldBuilder.Part(PrimitiveType.Sphere, t, new Vector3(0f, cy, 0f), new Vector3(1.3f, 1.0f, 1.3f) * s, LeafCols[2]);
                int n = 4 + rng.Next(2);
                for (int i = 0; i < n; i++)
                {
                    Vector3 o = new Vector3(Rs(rng) * 0.9f, Rs(rng) * 0.5f + 0.2f, Rs(rng) * 0.9f) * s;
                    LeafClump(t, new Vector3(0f, cy, 0f) + o, (1.2f + R(rng) * 0.5f) * s, 6, rng);
                }
                LeafClump(t, new Vector3(0f, cy + 0.9f * s, 0f), 1.1f * s, 5, rng, 1);
            }
        }

        // ───────────── 外部植物素材：Unity 預製物 > 圖片 > 程式繪製 ─────────────

        static Transform props;
        static List<Sprite> treeSprites, bushSprites;
        // Meshy AI 的樹、灌木叢、石頭（Assets/Resources/Meshy/名稱/）；樹的高度（公尺）再乘上每棵的大小
        static readonly string[] MeshyTrees = { "tree_oak", "tree_birch", "pine_tall", "pine_bushy" };
        static readonly float[] MeshyTreeH = { 5.5f, 6f, 7f, 5f };
        static readonly string[] MeshyRocks = { "rock_boulder", "rock_cluster" };
        // 第 4 批 Meshy 山：岩壁、岩石堆、丘陵（也當湖中小島）、雪山。四個模型最細緻的一面都朝 +z
        const string CliffWall = "cliff_wall", RockOutcrop = "rock_outcrop", Hill = "hill", SnowMountain = "snow_mountain";
        static bool meshyNature;

        /// <summary>種一棵隨機的樹，回傳擋路的半徑</summary>
        static float MeshyTree(Vector3 pos, System.Random rng, float s)
        {
            int k = rng.Next(MeshyTrees.Length);
            MeshyProps.Spawn(MeshyTrees[k], props, pos, R(rng) * 360f, new Vector3(0f, MeshyTreeH[k] * s, 0f), false);
            return MeshyProps.FootRadius(MeshyTrees[k], MeshyTreeH[k] * s);
        }

        static void PlaceTree(Transform root, Vector3 pos, System.Random rng, float s)
        {
            // 樹葉在頭頂上的樹只擋樹幹、樹根，樹葉底下可以走；樹葉垂到地上的矮松樹整圈都擋
            if (meshyNature) { Obstacles.AddCircle(pos.x, pos.z, Mathf.Max(0.4f * s, MeshyTree(pos, rng, s))); return; }
            Obstacles.AddCircle(pos.x, pos.z, 0.4f * s);
            if (treeSprites != null && treeSprites.Count > 0) { PlantSprite(treeSprites, pos, rng, 5.5f * s, 2.2f * s); return; }
            Tree(root, pos, rng, s);
        }

        static void PlaceBush(Transform root, Vector3 pos, System.Random rng)
        {
            float s = 0.8f + R(rng) * 0.5f;
            if (meshyNature)
            {
                MeshyProps.Spawn("bush", props, pos, R(rng) * 360f, new Vector3(0f, 1.2f * s, 0f), false);
                Obstacles.AddCircle(pos.x, pos.z, MeshyProps.FootRadius("bush", 1.2f * s));
                return;
            }
            if (bushSprites != null && bushSprites.Count > 0) { PlantSprite(bushSprites, pos, rng, 1.6f * s, 1.4f * s); return; }
            Bush(root, pos, rng);
        }

        static void PlaceRock(Transform root, Vector3 pos, System.Random rng, float s)
        {
            if (meshyNature)
            {
                var go = MeshyProps.Spawn(MeshyRocks[rng.Next(MeshyRocks.Length)], props, pos, R(rng) * 360f, new Vector3(0f, 0.9f * s, 0f), false);
                if (go != null) { AddRockObstacle(go); return; }
            }
            Rock(root, pos, rng, s);
            Obstacles.AddCircle(pos.x, pos.z, 0.6f * s);
        }

        /// <summary>石頭：照模型實際大小加上碰撞（很小的碎石可以跨過去）</summary>
        static void AddRockObstacle(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float radius = (b.extents.x + b.extents.z) * 0.5f * 0.85f;
            if (radius > 0.25f) Obstacles.AddCircle(b.center.x, b.center.z, Mathf.Min(radius, 2.5f));
        }

        /// <summary>圖片植物：面向鏡頭的 2D 圖（高度 h 公尺），腳下放影子</summary>
        static void PlantSprite(List<Sprite> list, Vector3 pos, System.Random rng, float h, float shadow)
        {
            var owner = new GameObject("Plant").transform;
            owner.SetParent(props, false);
            owner.position = pos;
            Transform v, f;
            var sr = Billboard.Create(owner, list[rng.Next(list.Count)], out v, out f);
            v.GetComponent<Billboard>().flipRoot = null;
            sr.flipX = R(rng) < 0.5f;
            v.localScale = Vector3.one * h;
            BlobShadow.Attach(owner, shadow);
        }

        // ───────────── 葉片卡（程式畫的葉叢貼圖＋鏤空材質，交叉擺放成茂密的葉團） ─────────────

        static Material[] leafMats;

        static Material LeafMat(int i)
        {
            if (leafMats == null)
            {
                leafMats = new Material[3];
                Color[] tints = { C(0.55f, 0.72f, 0.45f), C(0.75f, 0.88f, 0.55f), C(0.42f, 0.58f, 0.38f) };
                var tex = BuildLeafTexture();
                var src = Resources.Load<Material>("LeafCutout");
                for (int k = 0; k < 3; k++)
                {
                    var m = src != null ? new Material(src) : WorldBuilder.NewMaterial();
                    m.name = "Leaves_" + k;
                    m.mainTexture = tex;
                    m.color = tints[k];
                    m.SetFloat("_Cutoff", 0.5f);
                    leafMats[k] = m;
                }
            }
            return leafMats[i];
        }

        /// <summary>畫一張葉叢貼圖：很多片隨機方向的橢圓葉子，上亮下暗、帶葉脈</summary>
        static Texture2D BuildLeafTexture()
        {
            const int S = 256;
            var px = new Color[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.2f, 0.35f, 0.15f, 0f);
            var rng = new System.Random(77);
            Color[] greens = { C(0.30f, 0.52f, 0.20f), C(0.38f, 0.60f, 0.24f), C(0.24f, 0.44f, 0.17f), C(0.46f, 0.66f, 0.28f), C(0.20f, 0.36f, 0.14f) };
            // 幾個小葉簇的中心，組成不規則（有缺口）的輪廓
            var lobes = new Vector2[6];
            for (int i = 0; i < lobes.Length; i++)
            {
                float a = i / (float)lobes.Length * Mathf.PI * 2f + R(rng) * 0.6f;
                float d = i == 0 ? 0f : 38f + R(rng) * 22f;
                lobes[i] = new Vector2(128 + Mathf.Cos(a) * d, 128 + Mathf.Sin(a) * d);
            }
            for (int n = 0; n < 420; n++)
            {
                Vector2 lc = lobes[rng.Next(lobes.Length)];
                float ang = R(rng) * Mathf.PI * 2f, rad = (R(rng) + R(rng)) * 0.5f * 46f; // 近似常態分布
                float cx = lc.x + Mathf.Cos(ang) * rad, cy = lc.y + Mathf.Sin(ang) * rad;
                float rot = R(rng) * Mathf.PI, len = 10f + R(rng) * 9f, wid = len * (0.38f + R(rng) * 0.15f);
                float ca = Mathf.Cos(rot), sa = Mathf.Sin(rot);
                Color baseC = greens[rng.Next(greens.Length)];
                float bright = 0.8f + 0.4f * (cy / S);   // 上方亮（貼圖 y 大 = 上）
                int r = (int)len + 2;
                for (int y = Mathf.Max(0, (int)cy - r); y < Mathf.Min(S, (int)cy + r); y++)
                    for (int x = Mathf.Max(0, (int)cx - r); x < Mathf.Min(S, (int)cx + r); x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                        float e = (u * u) / (len * len) + (v * v) / (wid * wid);
                        if (e > 1f) continue;
                        float shade = bright * (0.85f + 0.3f * (v / wid > 0 ? 1f : 0.6f));
                        if (Mathf.Abs(v) < 0.8f && Mathf.Abs(u) < len * 0.85f) shade *= 0.8f; // 葉脈
                        Color col = baseC * shade;
                        if (e > 0.82f) col *= 0.75f;                                           // 葉緣
                        col.a = 1f;
                        px[y * S + x] = col;
                    }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels(px);
            tex.Apply(true, true);
            tex.mipMapBias = -0.5f;
            return tex;
        }

        /// <summary>一團葉子：數張交叉的葉片卡（每張正反兩面）</summary>
        static void LeafClump(Transform root, Vector3 center, float radius, int cards, System.Random rng, int tint = -1)
        {
            for (int i = 0; i < cards; i++)
            {
                Vector3 o = new Vector3(Rs(rng), Rs(rng) * 0.6f, Rs(rng)) * radius * 0.45f;
                float size = radius * (1.15f + R(rng) * 0.4f);
                var rot = Quaternion.Euler(Rs(rng) * 35f, R(rng) * 360f, Rs(rng) * 20f);
                var mat = LeafMat(tint >= 0 ? tint : (o.y > 0 ? 1 : rng.Next(3) == 0 ? 2 : 0));
                for (int side = 0; side < 1; side++) // 專用著色器是雙面的，一張就夠
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.Destroy(q.GetComponent<Collider>());
                    q.transform.SetParent(root, false);
                    q.transform.localPosition = center + o;
                    q.transform.localRotation = rot * Quaternion.Euler(0f, side * 180f, 0f);
                    q.transform.localScale = Vector3.one * size;
                    q.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
        }

        /// <summary>茂密樹叢：暗色內芯＋多層葉片卡</summary>
        static void Bush(Transform root, Vector3 pos, System.Random rng)
        {
            float big = 0.7f + R(rng) * 0.7f;
            WorldBuilder.Part(PrimitiveType.Sphere, root, pos + Vector3.up * 0.3f * big, new Vector3(0.8f, 0.5f, 0.8f) * big, LeafCols[2]);
            LeafClump(root, pos + Vector3.up * 0.5f * big, 1.0f * big, 9 + rng.Next(4), rng);
        }

        static void Rock(Transform root, Vector3 pos, System.Random rng, float s)
        {
            var sc = new Vector3(1f + R(rng) * 0.8f, 0.6f + R(rng) * 0.6f, 1f + R(rng) * 0.8f) * s;
            WorldBuilder.Part(PrimitiveType.Sphere, root, pos + Vector3.up * sc.y * 0.3f, sc, Pick(rng, RockCols),
                Quaternion.Euler(Rs(rng) * 10f, R(rng) * 360f, Rs(rng) * 10f));
            if (R(rng) < 0.5f)
                WorldBuilder.Part(PrimitiveType.Sphere, root, pos + new Vector3(sc.x * 0.6f, sc.y * 0.15f, Rs(rng) * sc.z * 0.4f),
                    sc * 0.45f, Pick(rng, RockCols), Quaternion.Euler(0f, R(rng) * 360f, 0f));
        }

        static void GrassTuft(Transform root, Vector3 pos, System.Random rng)
        {
            int n = 3 + rng.Next(3);
            Color c = Pick(rng, BladeCols);
            for (int i = 0; i < n; i++)
            {
                float hh = 0.3f + R(rng) * 0.35f;
                Vector3 o = new Vector3(Rs(rng) * 0.15f, hh * 0.45f, Rs(rng) * 0.15f);
                WorldBuilder.Part(PrimitiveType.Cube, root, pos + o, new Vector3(0.07f, hh, 0.04f), c,
                    Quaternion.Euler(Rs(rng) * 25f, R(rng) * 360f, Rs(rng) * 25f));
            }
        }

        static void Flowers(Transform root, Vector3 pos, System.Random rng)
        {
            int n = 3 + rng.Next(4);
            Color c = Pick(rng, FlowerCols);
            for (int i = 0; i < n; i++)
            {
                Vector3 o = new Vector3(Rs(rng) * 0.45f, 0.17f + R(rng) * 0.08f, Rs(rng) * 0.45f);
                WorldBuilder.Part(PrimitiveType.Sphere, root, pos + o, Vector3.one * (0.15f + R(rng) * 0.07f), R(rng) < 0.8f ? c : FlowerCols[1]);
                WorldBuilder.Part(PrimitiveType.Cube, root, pos + new Vector3(o.x, 0.08f, o.z), new Vector3(0.03f, 0.16f, 0.03f), BladeCols[0]);
            }
        }

        // ───────────────────────── 合併網格（數千個零件 → 每種顏色一個物件） ─────────────────────────

        static void Combine(Transform root, bool castShadows)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in filters)
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable)
                {
                    // 無法合併：保留原物件，只調整影子設定
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                        r.shadowCastingMode = castShadows && !r.sharedMaterial.name.StartsWith("Leaves") ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    return;
                }
            }

            var groups = new Dictionary<Material, List<CombineInstance>>();
            Matrix4x4 toLocal = root.worldToLocalMatrix;
            foreach (var mf in filters)
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                var mat = mr.sharedMaterial;
                if (!groups.TryGetValue(mat, out var list)) groups[mat] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toLocal * mf.transform.localToWorldMatrix });
            }

            var old = new List<GameObject>();
            foreach (Transform child in root) old.Add(child.gameObject);

            foreach (var kv in groups)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = root.name + "_" + kv.Key.name };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject(root.name + " (merged)");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                // 葉片卡用專用鏤空著色器時，影子也是葉子形狀；退回 Standard 時就不投影（避免方形影子）
                bool badLeaf = kv.Key.name.StartsWith("Leaves") && kv.Key.shader.name != "AstralJourney/LeafCutout";
                mr.shadowCastingMode = castShadows && !badLeaf ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            foreach (var g in old) { g.SetActive(false); Object.Destroy(g); }
        }

        // ───────────────────────── 光線與霧 ─────────────────────────

        public static void SetupAtmosphere(Camera cam)
        {
            var map = MapRegistry.Current;
            Color fog = map != null && map.fog.a > 0f ? map.fog : C(0.80f, 0.76f, 0.66f);   // 預設暖灰色霧氣；燈塔港偏藍灰
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = 50f;    // 鏡頭壓低後看得比較遠，霧早一點開始，遠處更有空氣感
            RenderSettings.fogEndDistance = 240f;

            // 漸層天空（地平線 = 霧色）；找不到 shader 時維持單色背景
            var skyShader = Resources.Load<Shader>("SkyGradient");
            bool sky = skyShader != null && skyShader.isSupported;
            if (sky)
            {
                var skyMat = new Material(skyShader) { name = "SkyGradient" };
                skyMat.SetColor("_Horizon", fog);
                skyMat.SetVector("_SunDir", -(Quaternion.Euler(WorldBuilder.SunEuler) * Vector3.forward));
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(0.56f, 0.63f, 0.70f);
            RenderSettings.ambientEquatorColor = C(0.46f, 0.49f, 0.41f);
            RenderSettings.ambientGroundColor = C(0.28f, 0.25f, 0.20f);

            QualitySettings.shadowDistance = 80f;
            QualitySettings.pixelLightCount = 8;   // 夜晚路燈的點光源（6 盞）都能照到地面

            if (cam != null)
            {
                cam.clearFlags = sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = fog;
                cam.fieldOfView = 40f;   // 配合 30° 俯角，畫面上方看得到遠處（原本 30）
                cam.farClipPlane = 400f;
                if (cam.GetComponent<ScreenGrade>() == null) cam.gameObject.AddComponent<ScreenGrade>();
            }
        }
    }
}
