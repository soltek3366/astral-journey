using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 室內的樣子（第 27 批）：牆和地板用手繪貼圖，家具用 Blender 做、材質取自現有的 Meshy 模型，再配上原本的木桶、木箱、燈、武器、帽子。
    /// 六種屋子：木骨架民家、港口石屋、山村石屋、樹屋、風車磨坊、燈塔；同一種也會照門的編號換擺法。
    /// </summary>
    public static partial class RoomLook
    {
        class Style
        {
            public string wall, floor;          // Resources/Rooms/ 裡的貼圖
            public float w, d, h;               // 半寬、半深、牆高
            public Color light;
        }

        static readonly Color Warm = new Color(1f, 0.80f, 0.54f);

        static Style StyleOf(string model)
        {
            switch (model)
            {
                case "harbor_house": return new Style { wall = "wall_stone", floor = "floor_plank", w = 6.4f, d = 4.6f, h = 4.4f, light = Warm };
                case "stone_house": case "stone_house2": return new Style { wall = "wall_stone", floor = "floor_stone", w = 6f, d = 4.4f, h = 4.2f, light = Warm };
                case "treehouse": return new Style { wall = "wall_plank", floor = "floor_plank", w = 5f, d = 4.2f, h = 4f, light = new Color(1f, 0.86f, 0.56f) };
                case "windmill": return new Style { wall = "wall_plaster", floor = "floor_stone", w = 5.4f, d = 4.6f, h = 5f, light = Warm };
                case "lighthouse": return new Style { wall = "wall_stone", floor = "floor_stone", w = 4.8f, d = 4.6f, h = 5.4f, light = new Color(1f, 0.90f, 0.66f) };
                case "house_c": return new Style { wall = "wall_plaster", floor = "floor_plank", w = 7.4f, d = 4.8f, h = 4.4f, light = Warm };
                default: return new Style { wall = "wall_plaster", floor = "floor_plank", w = 6f, d = 4.5f, h = 4.4f, light = Warm };
            }
        }

        static Transform root;
        static Style st;

        public static GameObject Build(Transform parent, Rooms.Door door, out float halfW, out float halfD)
        {
            st = StyleOf(door.model);
            halfW = st.w; halfD = st.d;
            root = new GameObject("Room").transform;
            root.SetParent(parent, false);
            root.position = Rooms.Origin;
            Shell();
            if (door.kind == null || !FurnishStory(door.kind)) Furnish(door.model, door.seed);   // 星落村的店和住家（StoryRooms.cs，第 28 批）
            root.gameObject.AddComponent<RoomLight>().warm = st.light;
            return root.gameObject;
        }

        // ───────────────────────── 牆、地板 ─────────────────────────

        static void Shell()
        {
            float w = st.w, d = st.d, h = st.h;
            var wall = Mat(st.wall); var floor = Mat(st.floor); var top = WorldBuilder.GetMaterial(new Color(0.16f, 0.11f, 0.08f));
            Quad("Floor", floor, new Vector3(-w, 0f, -d - 0.6f), new Vector3(w * 2f, 0f, 0f), new Vector3(0f, 0f, d * 2f + 0.6f), 5f, 5f);
            Quad("Back", wall, new Vector3(-w, 0f, d), new Vector3(w * 2f, 0f, 0f), new Vector3(0f, h, 0f), h * 1.5f, h);
            Quad("Left", wall, new Vector3(-w, 0f, -d - 0.6f), new Vector3(0f, 0f, d * 2f + 0.6f), new Vector3(0f, h, 0f), h * 1.5f, h);
            Quad("Right", wall, new Vector3(w, 0f, d), new Vector3(0f, 0f, -d * 2f - 0.6f), new Vector3(0f, h, 0f), h * 1.5f, h);
            // 牆頭的厚度，牆外是全黑
            Quad("TopB", top, new Vector3(-w - 0.4f, h, d), new Vector3(w * 2f + 0.8f, 0f, 0f), new Vector3(0f, 0f, 0.4f), 1f, 1f);
            Quad("TopL", top, new Vector3(-w - 0.4f, h, -d - 0.6f), new Vector3(0.4f, 0f, 0f), new Vector3(0f, 0f, d * 2f + 0.6f), 1f, 1f);
            Quad("TopR", top, new Vector3(w, h, -d - 0.6f), new Vector3(0.4f, 0f, 0f), new Vector3(0f, 0f, d * 2f + 0.6f), 1f, 1f);
        }

        /// <summary>一片牆或地板：corner 起點、right 和 up 兩邊；貼圖每 tileU × tileV 公尺重複一次</summary>
        static void Quad(string name, Material mat, Vector3 corner, Vector3 right, Vector3 up, float tileU, float tileV)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            float u = Mathf.Max(1f, Mathf.Round(right.magnitude / tileU)), v = Mathf.Max(1f, Mathf.Round(up.magnitude / tileV));
            Vector3 n = Vector3.Cross(up, right).normalized;
            var m = new Mesh
            {
                vertices = new[] { corner, corner + up, corner + right + up, corner + right },
                uv = new[] { Vector2.zero, new Vector2(0f, v), new Vector2(u, v), new Vector2(u, 0f) },
                normals = new[] { n, n, n, n },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> mats = new System.Collections.Generic.Dictionary<string, Material>();

        static Material Mat(string name)
        {
            Material m;
            if (mats.TryGetValue(name, out m) && m != null) return m;
            m = WorldBuilder.NewMaterial();
            m.name = "Room_" + name;
            var t = Resources.Load<Texture2D>("Rooms/" + name);
            if (t != null) { m.mainTexture = t; m.color = Color.white; }
            else { Debug.LogWarning("[Rooms] 找不到貼圖 " + name); m.color = new Color(0.55f, 0.42f, 0.30f); }
            m.SetFloat("_Glossiness", 0.05f);
            mats[name] = m;
            return m;
        }

        // ───────────────────────── 擺設（x、z 是離房間中心的位置） ─────────────────────────

        /// <summary>放一個模型：高 h 公尺；block &gt; 0 = 擋路的半徑</summary>
        static GameObject Put(string model, float x, float z, float yaw, float h, float block, float y = 0f)
        {
            var go = MeshyProps.Spawn(model, root, Rooms.Origin + new Vector3(x, y, z), yaw, new Vector3(0f, h, 0f), false);
            if (go != null && block > 0f) Rooms.Round(x, z, block);
            return go;
        }

        /// <summary>掛在後牆上的武器或帽子：薄的那一面貼牆</summary>
        static void Hang(string model, float x, float y, float size, float tilt)
        {
            var go = MeshyProps.Spawn(model, root, Rooms.Origin, 0f, new Vector3(size, size, size), false);
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.x < b.size.z) go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, tilt) * go.transform.rotation;
            b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            go.transform.position += Rooms.Origin + new Vector3(x, y, st.d - b.extents.z - 0.06f) - b.center;
        }

        static void Lamp(float x, float z, float h = 2.5f)
        {
            Put("lamp", x, z, 0f, h, 0.3f);
            Glow(new Vector3(x, h * 0.86f, z - 0.35f), st.light, 8.5f, 1.5f);
        }

        static void Glow(Vector3 at, Color c, float range, float power)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.color = c; l.intensity = power; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
        }

        static readonly string[] Arms = { "wpn_sword_3", "wpn_axe_1", "wpn_bow_1", "wpn_staff_1", "wpn_sword_4", "wpn_bow_3", "wpn_axe_3", "wpn_staff_3" };
        static readonly string[] Hats = { "hd_hat_1", "hd_mhat_1", "hd_hat_2", "hd_mhat_2" };

        /// <summary>家具（Blender 做的，材質取自 Meshy 模型）：h = 高度，hx、hz = 擋路的半寬、半深（0 = 不擋）</summary>
        static GameObject Fit(string model, float x, float z, float yaw, float h, float hx, float hz, float y = 0f)
        {
            var go = MeshyProps.Spawn("room_" + model, root, Rooms.Origin + new Vector3(x, y, z), yaw + Front, new Vector3(0f, h, 0f), false);
            if (go != null && hx > 0f) Rooms.Box(x, z, hx, hz);
            return go;
        }
        const float Front = 180f;   // 模型正面朝 +z，鏡頭在 -z

        static void Fireplace(float x)
        {
            Fit("fireplace", x, st.d - 0.62f, 0f, Mathf.Min(4.3f, st.h), 1.35f, 0.65f);
            Put("campfire", x, st.d - 0.75f, 0f, 0.75f, 0f, 0.12f);
            Glow(new Vector3(x, 1.0f, st.d - 1.7f), new Color(1f, 0.55f, 0.24f), 8f, 2.0f);
        }

        /// <summary>窗戶：外面的天光照進來</summary>
        static void Window(float x)
        {
            Fit("window", x, st.d - 0.14f, 0f, 1.75f, 0f, 0f, 1.55f);
            Glow(new Vector3(x, 2.3f, st.d - 1.3f), new Color(0.72f, 0.86f, 1f), 5.5f, 1.1f);
        }

        /// <summary>餐桌和兩張椅子</summary>
        static void Table(float x, float z)
        {
            Fit("table", x, z, 0f, 1.24f, 1.05f, 0.6f);
            Fit("chair", x - 1.5f, z, 90f, 1.2f, 0.3f, 0.3f); Fit("chair", x + 1.5f, z + 0.1f, -90f, 1.2f, 0.3f, 0.3f);
            Glow(new Vector3(x + 0.1f, 1.5f, z - 0.3f), new Color(1f, 0.76f, 0.42f), 4.5f, 1.2f);   // 桌上的蠟燭
        }

        static void Rug(float x, float z, float yaw = 0f) { Fit("rug", x, z, yaw, 0.08f, 0f, 0f, 0.005f); }

        static void Furnish(string model, int seed)
        {
            float w = st.w, d = st.d, s = seed % 2 == 0 ? 1f : -1f;   // s：左右對調
            int k = seed % 3;
            Fit("post", -w + 0.12f, d - 0.12f, 0f, st.h, 0f, 0f); Fit("post", w - 0.12f, d - 0.12f, 0f, st.h, 0f, 0f);
            switch (model)
            {
                case "treehouse":
                    Fit("bed", s * (w - 1.25f), d - 1.35f, 0f, 1.5f, 0.98f, 1.2f); Window(-s * 0.2f); Rug(-s * 0.8f, -0.4f);
                    Fit("shelf", -s * 2.4f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f);
                    Put("mushroom", -s * (w - 0.7f), d - 0.8f, 20f, 1.5f, 0.55f); Put("log_bench", -s * (w - 0.8f), -0.6f, 90f, 0.7f, 0.7f);
                    Put("flowerbed", s * (w - 0.8f), -1.6f, 40f, 0.7f, 0.6f); Fit("chair", s * 1.5f, d - 0.8f, 0f, 1.2f, 0.3f, 0.3f);
                    Glow(new Vector3(s * 0.6f, 3.0f, 0.6f), st.light, 8.5f, 1.5f);
                    Hang(k == 0 ? "wpn_bow_1" : Hats[seed % 4], s * 0.9f, 3.0f, k == 0 ? 1.5f : 0.8f, 0f);
                    break;
                case "windmill":
                    Fit("millstone", 0.2f, 0.9f, 20f, 3.2f, 1.0f, 0.95f);
                    Fit("ladder", -3.4f, d - 0.5f, 0f, 4.4f, 0.45f, 0.3f); Window(-1.6f);
                    Fit("sacks", 3.9f, d - 1.0f, 0f, 1.45f, 0.85f, 0.65f); Fit("sacks", 4.3f, 1.2f, 70f, 1.3f, 0.65f, 0.75f);
                    Put("barrel", 2.2f, d - 0.7f, 0f, 1.15f, 0.5f); Put("crate", -4.6f, d - 0.9f, 14f, 1.0f, 0.6f); Put("crate", -4.6f, 1.9f, -8f, 1.0f, 0.6f);
                    Put("cart", -3.7f, -1.0f, 90f, 1.5f, 1.1f); Lamp(4.6f, -1.2f);
                    break;
                case "lighthouse":
                    Fit("ladder", 0f, d - 0.45f, 0f, 5.2f, 0.45f, 0.3f); Fit("bed", w - 1.25f, d - 1.35f, 0f, 1.5f, 0.98f, 1.2f);
                    Fit("shelf", -2.0f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Window(1.7f); Table(-1.6f, 0.0f); Rug(-1.6f, -0.1f);
                    Put("barrel", -w + 0.8f, d - 0.8f, 0f, 1.1f, 0.5f); Put("rowboat", w - 1.4f, -1.6f, 0f, 1.1f, 0.9f);
                    Glow(new Vector3(0f, st.h - 0.5f, 0.5f), new Color(1f, 0.93f, 0.70f), 9f, 1.4f);
                    break;
                default:
                    bool harbor = model == "harbor_house", stone = model.StartsWith("stone");
                    float far = w - 6f;                 // 長屋比較寬，兩側的東西往外移
                    Fireplace(s * (w - 1.9f));
                    if (k == 0)        // 店：櫃台、貨架、牆上的東西
                    {
                        Fit("counter", -s * 1.9f, 0.7f, 0f, 1.44f, 1.3f, 0.45f);
                        Fit("shelf", -s * 1.1f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Fit("shelf", -s * 3.2f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f);
                        Hang(Arms[seed % 8], s * 0.9f, 2.6f, 1.6f, 25f);
                        Fit("sacks", -s * (w - 1.0f), 1.0f, 0f, 1.3f, 0.75f, 0.6f); Put("crate", -s * (w - 0.8f), -0.7f, 8f, 1.0f, 0.6f); Put("barrel", s * (w - 0.8f), 0.6f, 0f, 1.1f, 0.48f);
                        Rug(-s * 1.6f, -1.6f); Glow(new Vector3(-s * 1.9f, 2.4f, 0.4f), st.light, 6f, 1.3f);
                    }
                    else if (k == 1)   // 住家：床、餐桌、書櫃
                    {
                        Fit("bed", -s * (w - 1.25f), d - 1.35f, 0f, 1.5f, 0.98f, 1.2f);
                        Fit("shelf", -s * (2.2f + far * 0.5f), d - 0.32f, 0f, 2.3f, 0.95f, 0.3f); Window(s * 0.2f);
                        Table(s * 1.0f, -0.4f); Rug(s * 1.0f, -0.5f);
                        Hang(Hats[seed % 4], s * 1.6f, 2.7f, 0.8f, 0f);
                        if (!harbor) Put("flowerbed", -s * (w - 0.9f), -1.6f, 0f, 0.7f, 0.6f);
                    }
                    else               // 倉庫：木箱、木桶、麻袋、推車
                    {
                        Put("cart", -s * 0.9f, 0.6f, 90f, 1.6f, 1.2f); Fit("ladder", s * 0.9f, d - 0.45f, 0f, 4.0f, 0.45f, 0.3f);
                        Fit("sacks", -s * 1.0f, d - 0.9f, 0f, 1.5f, 0.85f, 0.65f); Fit("shelf", -s * 3.0f, d - 0.32f, 0f, 2.3f, 0.95f, 0.3f);
                        Put("crate", -s * (w - 0.9f), d - 1.0f, 5f, 1.05f, 0.62f); Put("crate", -s * (w - 0.9f), d - 1.0f, 25f, 0.85f, 0f, 1.05f); Put("crate", -s * (w - 0.9f), 1.4f, -9f, 1.0f, 0.6f);
                        for (int i = 0; i < 3; i++) Put("barrel", s * (w - 0.8f - i % 2 * 0.95f), 1.9f - i * 1.15f, i * 40f, 1.0f, 0.46f);
                        Glow(new Vector3(-s * 2.0f, 2.4f, 0.6f), st.light, 7f, 1.4f);
                    }
                    if (harbor) Put("rowboat", -s * (w - 1.4f), -1.9f, 0f, 1.1f, 0.9f);
                    if (stone) Put("log_bench", s * (w - 0.9f), -2.3f, 90f, 0.7f, 0.7f);
                    break;
            }
            Fit("rug", 0f, -d + 0.55f, 0f, 0.045f, 0f, 0f, 0.004f);   // 門墊：出口在這裡
            Glow(new Vector3(0f, 1.6f, -st.d + 0.2f), new Color(0.92f, 0.95f, 1f), 4.5f, 1.0f);   // 門口透進來的光
        }
    }
    /// <summary>在室內時固定燈光：不管外面是白天、夜晚還是暴風雨。出門後 DayCycle 下一幀就會設回外面的光</summary>
    [DefaultExecutionOrder(500)]
    public class RoomLight : MonoBehaviour
    {
        public Color warm = Color.white;
        Light sun;
        Camera cam;
        CameraClearFlags flags;
        Color back;
        float far;

        void Start()
        {
            var l = GameObject.Find("Directional Light");
            sun = l != null ? l.GetComponent<Light>() : null;
            cam = Camera.main;
            if (cam != null) { far = cam.farClipPlane; cam.farClipPlane = 70f; flags = cam.clearFlags; back = cam.backgroundColor; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.035f, 0.028f, 0.04f); }
            if (CameraController.Instance != null) CameraController.Instance.Wide(-3f, 0.6f, -10f);   // 近一點、俯視一點
        }

        void LateUpdate()
        {
            if (sun != null) { sun.color = Color.Lerp(Color.white, warm, 0.5f); sun.intensity = 0.72f; sun.shadowStrength = 0.35f; }
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.53f, 0.48f); RenderSettings.ambientEquatorColor = new Color(0.50f, 0.43f, 0.38f); RenderSettings.ambientGroundColor = new Color(0.32f, 0.26f, 0.22f);
            RenderSettings.fogColor = new Color(0.10f, 0.08f, 0.08f);
        }

        void OnDestroy()
        {
            if (cam != null) { cam.farClipPlane = far; cam.clearFlags = flags; cam.backgroundColor = back; }
            if (CameraController.Instance != null) CameraController.Instance.Wide(0f, 0f, 0f);
        }
    }
}
