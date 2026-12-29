using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 用 Kenney Fantasy Town Kit（CC0，Assets/Resources/Town）蓋出圓形廣場外圍的木骨架房屋、噴水池、路燈、攤位。
    /// 配置寫在 TownLayout（純 C#）。零件的方向與大小在執行時量測，不怕匯入設定不同。
    /// 沒有素材時回傳 false，WorldBuilder 會改用原本的簡易噴水池。
    /// </summary>
    public static class TownBuilder
    {
        /// <summary>建築物佔地（玩家、怪物不能走進去；樹也不會種在這裡）</summary>
        public static readonly List<TownFootprint> Footprints = new List<TownFootprint>();

        static Material mat, roofMat, castleMat;   // 城鎮一般零件、屋頂、城堡零件
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static float unitScale = 1f, castleScale = 1f;

        static GameObject Prefab(string name)
        {
            if (!prefabs.TryGetValue(name, out var p))
            {
                p = Resources.Load<GameObject>(name.StartsWith("c:") ? "Castle/" + name.Substring(2) : "Town/" + name);   // c: 開頭 = 城堡素材
                if (p == null) Debug.LogWarning("[Town] 找不到零件 " + name);
                prefabs[name] = p;
            }
            return p;
        }

        public static bool Build(Transform world)
        {
            Footprints.Clear();
            if (!Prepare(Color.clear)) return false;
            TownLayout.UseHouseSlots = HasMeshyHouses();   // 三種 Meshy 房子都在 → 房子改放 Meshy 模型（佔地不變）
            TownLayout.UseMeshyCastle = HasAll(CastleModels);   // 城牆、角塔、城門三個 Meshy 模型都在 → 一起換（擋路區塊不變）
            var pieces = TownLayout.Build(Footprints);
            var root = SpawnAll(world, "Town", pieces);
            if (TownLayout.UseHouseSlots) MeshyHouses(root);
            TownCanal.Build(root);   // 東西兩條運河和石橋（佔地加進 Footprints）
            foreach (var f in Footprints) Obstacles.AddBox((float)f.x, (float)f.z, (float)f.yaw, (float)f.hx, (float)f.hz);
            Obstacles.AddCircle(0f, 3f, 4.3f);   // 噴水池

            // 噴水池的水面（下層大池、上層小池）；Meshy 噴水池本身就畫了水，不用再放
            if (!MeshyProps.Has(FountainModel))
            {
                var water = new Color(0.42f, 0.68f, 0.92f, 1f);
                var lower = WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.8f, 3f), new Vector3(6.6f, 0.03f, 6.6f), water);
                var upper = WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 2.25f, 3f), new Vector3(2.2f, 0.03f, 2.2f), water);
                // 會動的水面（找不到水面 shader 時維持原本的單色）
                var lowerMat = EnvironmentArt.WaterMaterial("FountainLower", new Color(0.50f, 0.76f, 0.86f), new Color(0.22f, 0.48f, 0.66f),
                    0f, new Vector3(0f, 0f, 3f), 3.3f, 0f, 1.6f, 0.22f, 0.6f);
                var upperMat = EnvironmentArt.WaterMaterial("FountainUpper", new Color(0.50f, 0.76f, 0.86f), new Color(0.26f, 0.52f, 0.70f),
                    0f, new Vector3(0f, 0f, 3f), 1.1f, 0f, 0.6f, 0.15f, 0.5f);
                if (lowerMat != null) lower.GetComponent<Renderer>().sharedMaterial = lowerMat;
                if (upperMat != null) upper.GetComponent<Renderer>().sharedMaterial = upperMat;
                // 水柱
                var jet = WorldBuilder.Part(PrimitiveType.Cylinder, root, new Vector3(0f, 3.6f, 3f), new Vector3(0.18f, 0.9f, 0.18f), new Color(0.75f, 0.9f, 1f));
                jet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            TownLights.Create(root);   // 夜晚的路燈與窗光

            Debug.Log("[Town] 建好 " + pieces.Count + " 個零件、" + Footprints.Count + " 個擋路區塊（單位縮放 " + unitScale.ToString("0.###") + "、城堡 " + castleScale.ToString("0.###") + "）");
            return true;
        }

        /// <summary>
        /// 準備城鎮零件的材質並量測零件大小；找不到素材時回傳 false。
        /// roofColor 的 alpha &gt; 0 時屋頂改成這個單色（燈塔港的藍灰石板瓦），否則用原本的紅屋頂調色盤。
        /// </summary>
        public static bool Prepare(Color roofColor)
        {
            var wall = Prefab("wall");
            var tex = Resources.Load<Texture2D>("Town/colormap");
            if (wall == null || tex == null) return false;

            // 新配色（Tools/MapArt/make_colormaps.ps1 產生）；找不到時退回原本的調色盤
            mat = ColormapMaterial("TownColormap", "Town/colormap_warm", tex);
            roofMat = ColormapMaterial("TownRoof", "Town/colormap_roof", tex);
            castleMat = ColormapMaterial("CastleColormap", "Castle/colormap", tex);
            if (roofColor.a > 0f) { roofMat.mainTexture = Texture2D.whiteTexture; roofMat.color = roofColor; }

            // 量測：牆的高度 = 1 格，牆在格子的哪一邊
            var probe = Spawn("wall", null, Vector3.zero, 0f, 1f, false);
            var b = Bounds(probe);
            unitScale = b.size.y > 0.001f ? 1f / b.size.y : 1f;
            TownLayout.WallDirX = b.center.x < 0f ? -1 : 1;
            if (TownLayout.WallDirX > 0) { TownLayout.RoofEndA = "roof-right"; TownLayout.RoofEndB = "roof-left"; }
            Object.Destroy(probe);

            // 城堡零件：量塔座的高度（應該是 1.01 格），換算成跟城鎮零件一樣的單位
            castleScale = 1f;
            var cprobe = Spawn("c:tower-square-base", null, Vector3.zero, 0f, 1f, false);
            if (cprobe != null)
            {
                var cb = Bounds(cprobe);
                castleScale = cb.size.y > 0.001f ? 1.01f / cb.size.y : 1f;
                Object.Destroy(cprobe);
            }
            return true;
        }

        /// <summary>把一份零件清單蓋出來（擋住角色時會變淡、登記路燈和窗戶）；回傳放零件的物件。要先呼叫 Prepare</summary>
        public static Transform SpawnAll(Transform world, string name, List<TownPiece> pieces)
        {
            var root = new GameObject(name).transform;
            root.SetParent(world, false);
            var fader = root.gameObject.AddComponent<TownFader>();   // 擋住角色的牆、塔、屋頂會變淡
            foreach (var pc in pieces)
            {
                if ((pc.piece == "pillar-stone" || pc.piece == "fountain-round") && MeshyProps.Has(FountainModel)) continue;   // Meshy 噴水池本身就有柱子和上層水盆
                if (pc.piece.StartsWith("meshy:"))   // 城牆、角塔、城門（TownLayout 已經算好位置、方向、寬度）
                {
                    var castle = SpawnCastle(pc, root);
                    if (castle != null) fader.Add(castle);
                    continue;
                }
                var go = Spawn(pc.piece, root, new Vector3((float)pc.x, (float)pc.y, (float)pc.z), (float)pc.yaw, (float)pc.scale, true);
                if (go != null) go = SwapToMeshy(pc.piece, go, root);   // 有 Meshy 模型的零件換掉（擋路、燈光、變淡都改照 Meshy 模型算）
                if (go != null && pc.y < 0.01) AddPropObstacle(pc.piece, go.transform);
                if (go != null) fader.Add(go);   // 牆、屋頂以外，路燈、攤位、噴水池等高的零件也會變淡（矮的由 Add 略過）
                if (go != null) TownLights.Register(pc.piece, go);   // 路燈、窗戶、煙囪頂
            }
            return root;
        }

        /// <summary>用某張調色盤貼圖建立材質；找不到貼圖時用 fallback</summary>
        static Shader ditherShader;

        static Material ColormapMaterial(string name, string path, Texture2D fallback)
        {
            var t = Resources.Load<Texture2D>(path);
            if (t == null) { Debug.LogWarning("[Town] 找不到 " + path + "，改用原本的調色盤"); t = fallback; }
            // 可以網點變淡的材質（擋住角色時用）；找不到就用原本的材質，只是不會變淡
            if (ditherShader == null) ditherShader = Resources.Load<Shader>("TownDither");
            Material m;
            if (ditherShader != null && ditherShader.isSupported) m = new Material(ditherShader);
            else { Debug.LogWarning("[Town] 找不到 TownDither shader，城牆擋住角色時不會變淡"); m = WorldBuilder.NewMaterial(); }
            m.name = name;
            m.mainTexture = t;
            m.color = Color.white;
            m.SetFloat("_Glossiness", 0.08f);
            return m;
        }

        static GameObject Spawn(string name, Transform parent, Vector3 pos, float yaw, float scale, bool shadows)
        {
            var prefab = Prefab(name);
            if (prefab == null) return null;
            var pivot = new GameObject(name).transform;
            if (parent != null) pivot.SetParent(parent, false);
            pivot.position = pos;
            pivot.rotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.localScale = Vector3.one * scale * (name.StartsWith("c:") ? castleScale : unitScale);
            var inst = Object.Instantiate(prefab, pivot, false);   // 保留模型本身的旋轉（Blender 匯出常帶 -90 度）
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                var use = name.StartsWith("c:") ? castleMat : name.StartsWith("roof") ? roofMat : mat;
                for (int i = 0; i < mats.Length; i++) mats[i] = use;
                if (mats.Length == 0) mats = new[] { use };
                r.sharedMaterials = mats;
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return pivot.gameObject;
        }

        // ───── Meshy 模型替換 Kenney 零件（找不到 Meshy 模型時照舊用 Kenney）─────

        /// <summary>零件 → Meshy 模型；byHeight = 照零件的高度縮放（否則照寬和深）；fixedWidth &gt; 0 = 固定寬度；turn = 多轉的角度</summary>
        class Swap { public string model; public bool byHeight; public float fixedWidth, turn; }

        static readonly Dictionary<string, Swap> Swaps = new Dictionary<string, Swap>
        {
            { "lantern", new Swap { model = "lamp", byHeight = true } },
            { "stall-red", new Swap { model = "stall_red" } },
            { "stall-green", new Swap { model = "stall_green" } },
            { "stall", new Swap { model = "stall_green" } },
            { "stall-stool", new Swap { model = "bench", fixedWidth = 1.2f } },
            { "cart", new Swap { model = "cart", fixedWidth = 2.6f } },        // Kenney 推車零件放得很大，照它縮放會比角色高很多
            { "cart-high", new Swap { model = "cart", fixedWidth = 2.6f } },
            { "fountain-round-detail", new Swap { model = "fountain" } },
        };

        const string FountainModel = "fountain";
        static readonly string[] HouseModels = { "house_a", "house_b", "house_c" };
        const float MeshyFront = 180f;   // Meshy 模型正面朝 +z；TownLayout 的 yaw 0 是正面朝 -z

        /// <summary>有對應的 Meshy 模型就換掉：量 Kenney 零件（轉正量）的大小和中心，Meshy 模型放進同樣的範圍，刪掉 Kenney 零件</summary>
        static GameObject SwapToMeshy(string piece, GameObject kenney, Transform root)
        {
            if (!Swaps.TryGetValue(piece, out var sw) || !MeshyProps.Has(sw.model)) return kenney;
            var t = kenney.transform;
            Quaternion rot = t.rotation;
            t.rotation = Quaternion.identity;
            var b = Bounds(kenney);
            t.rotation = rot;
            Vector3 off = rot * (b.center - t.position);   // 零件的中心不一定在放置點上
            Vector3 pos = new Vector3(t.position.x + off.x, t.position.y, t.position.z + off.z);
            Vector3 size = sw.fixedWidth > 0f ? new Vector3(sw.fixedWidth, 0f, 0f)
                         : sw.byHeight ? new Vector3(0f, b.size.y, 0f)
                         : new Vector3(b.size.x, 0f, b.size.z);
            var go = MeshyProps.SpawnFit(sw.model, root, pos, rot.eulerAngles.y + MeshyFront + sw.turn, size);
            if (go == null) return kenney;
            Object.Destroy(kenney);
            return go;
        }

        static bool HasMeshyHouses()
        {
            foreach (var m in HouseModels) if (!MeshyProps.Has(m)) return false;
            return true;
        }

        static readonly string[] CastleModels = { "castle_wall", "castle_tower", "castle_gate" };

        static bool HasAll(string[] names)
        {
            foreach (var m in names) if (!MeshyProps.Has(m)) return false;
            return true;
        }

        /// <summary>城牆、城門：長邊 = scale 公尺；角塔：寬和深 = scale 公尺。等比例縮放，底部中心對齊</summary>
        static GameObject SpawnCastle(TownPiece pc, Transform root)
        {
            string model = pc.piece.Substring(6);
            float w = (float)pc.scale;
            var size = model == "castle_tower" ? new Vector3(w, 0f, w) : new Vector3(w, 0f, 0f);
            return MeshyProps.SpawnFit(model, root, new Vector3((float)pc.x, (float)pc.y, (float)pc.z), (float)pc.yaw, size);
        }

        /// <summary>城鎮的 Meshy 房子：3 格長放長屋，2 格長輪流放兩層、三層的；放進原本的佔地，高度不超過「樓層 × 4 + 5 公尺」</summary>
        static void MeshyHouses(Transform root)
        {
            var fader = root.GetComponent<TownFader>();
            float C = (float)TownLayout.Cell;
            foreach (var h in TownLayout.HouseSlots)   // { cx, cz, yaw, len, floors, seed }
            {
                int len = (int)h[3], floors = (int)h[4], seed = (int)h[5];
                string model = len >= 3 ? "house_c" : seed % 2 == 0 ? "house_a" : "house_b";
                var size = new Vector3(len * C + 0.4f, Mathf.Max(11.4f, floors * C + 5f), 2f * C + 0.4f);   // 第 33 批：一層樓的也要夠高，門才比人高
                var go = MeshyProps.Spawn(model, root, new Vector3((float)h[0], 0f, (float)h[1]), (float)h[2] + MeshyFront, size, false);
                if (go != null && fader != null) fader.Add(go);
                Rooms.AddHouse(go);   // 門可以進去（第 27 批）
            }
        }

        /// <summary>路燈、攤位、推車、長椅：照模型實際大小加上碰撞</summary>
        static void AddPropObstacle(string piece, Transform t)
        {
            if (piece != "lantern" && !piece.StartsWith("cart") && !piece.StartsWith("stall")) return;   // cart、cart-high 都是手推車
            Quaternion rot = t.rotation;
            t.rotation = Quaternion.identity;          // 先轉正再量，斜放的物件才不會量得太大
            var b = Bounds(t.gameObject);
            t.rotation = rot;
            Vector3 c = t.position + rot * (b.center - t.position);
            if (piece == "lantern") Obstacles.AddCircle(t.position.x, t.position.z, Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z), 0.25f, 0.5f));
            else Obstacles.AddBox(c.x, c.z, rot.eulerAngles.y, b.extents.x * 0.92f, b.extents.z * 0.92f);
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>這個點在不在房子裡（含一點邊距）</summary>
        public static bool Inside(float x, float z, float margin)
        {
            foreach (var f in Footprints)
            {
                float dx = x - (float)f.x, dz = z - (float)f.z;
                if (dx * dx + dz * dz > (f.radius + margin) * (f.radius + margin)) continue;
                float r = (float)f.yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
                // 世界 → 房子局部（Unity yaw 的反向旋轉）
                float lx = dx * c - dz * s, lz = dx * s + dz * c;
                if (Mathf.Abs(lx) < f.hx + margin && Mathf.Abs(lz) < f.hz + margin) return true;
            }
            return false;
        }
    }
}
