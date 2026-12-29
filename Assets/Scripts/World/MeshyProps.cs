using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// Meshy AI 做的模型（Assets/Resources/Meshy/名稱/名稱.fbx ＋ 名稱_albedo.png）。
    /// 執行時量模型大小，等比例縮放到指定範圍內，底部中心對齊放置點（不怕 FBX 的單位、原點不同）。
    /// 找不到模型時 Spawn 回傳 null，呼叫的地方改用原本的方塊。
    /// </summary>
    public static class MeshyProps
    {
        static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Shader shader;

        static GameObject Model(string name)
        {
            if (!models.TryGetValue(name, out var m))
            {
                m = Resources.Load<GameObject>("Meshy/" + name + "/" + name);
                models[name] = m;
            }
            return m;
        }

        /// <summary>有沒有這個模型</summary>
        public static bool Has(string name) { return Model(name) != null; }

        /// <summary>
        /// 模型在角色身高的地方（離地 0.3～1.5 公尺）有多粗：半徑 ÷ 模型高度，照模型網格量出來的。
        /// 樹葉在頭頂上的樹只算樹幹和樹根；pine_bushy 的樹葉垂到地上，所以整圈都算。
        /// </summary>
        static readonly Dictionary<string, float> foot = new Dictionary<string, float>
        {
            { "pine_bushy", 0.42f }, { "tree_oak", 0.15f }, { "pine_tall", 0.06f }, { "tree_birch", 0.05f }, { "bush", 0.55f },
            { "rock_cluster", 0.85f }, { "rock_outcrop", 0.85f }, { "rock_boulder", 0.78f }, { "mushroom", 0.42f },
        };

        /// <summary>高 height 公尺的這種模型，擋路的圓要多大（公尺）；表裡沒有的回傳 0</summary>
        public static float FootRadius(string name, float height) { return foot.TryGetValue(name, out var k) ? k * height : 0f; }

        /// <summary>模型的材質：城鎮用的網點變淡材質（擋住角色時可以變淡）＋顏色貼圖</summary>
        static Material Mat(string name)
        {
            if (mats.TryGetValue(name, out var m)) return m;
            if (shader == null) shader = Resources.Load<Shader>("TownDither");
            m = shader != null && shader.isSupported ? new Material(shader) : WorldBuilder.NewMaterial();
            m.name = "Meshy_" + name;
            var tex = Resources.Load<Texture2D>("Meshy/" + name + "/" + name + "_albedo");
            if (tex != null) m.mainTexture = tex;
            else Debug.LogWarning("[Meshy] 找不到 " + name + " 的貼圖");
            m.color = Color.white;
            m.SetFloat("_Glossiness", 0.1f);
            mats[name] = m;
            return m;
        }

        /// <summary>
        /// 放一個模型。size = 允許的寬（x）、高（y）、深（z），0 = 不限；等比例縮放到全部都放得下。
        /// longZ = 先把模型最長的水平邊轉到 z 方向（船）。回傳外層物件（位置 = 底部中心）。
        /// </summary>
        public static GameObject Spawn(string name, Transform parent, Vector3 pos, float yaw, Vector3 size, bool longZ)
        {
            var prefab = Model(name);
            if (prefab == null) return null;
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.position = Vector3.zero;
            pivot.rotation = Quaternion.identity;
            pivot.localScale = Vector3.one;
            var inst = Object.Instantiate(prefab, pivot, false);   // 保留模型本身的旋轉
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            var mat = Mat(name);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                if (ms.Length == 0) ms = new[] { mat };
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            var b = Bounds(inst);
            if (longZ && b.size.x > b.size.z)
            {
                inst.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.rotation;
                b = Bounds(inst);
            }
            float s = float.MaxValue;
            if (size.x > 0f && b.size.x > 0.0001f) s = Mathf.Min(s, size.x / b.size.x);
            if (size.y > 0f && b.size.y > 0.0001f) s = Mathf.Min(s, size.y / b.size.y);
            if (size.z > 0f && b.size.z > 0.0001f) s = Mathf.Min(s, size.z / b.size.z);
            if (s == float.MaxValue) s = 1f;
            inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);   // 底部中心移到外層物件的原點

            pivot.localScale = Vector3.one * s;
            pivot.position = pos;
            pivot.rotation = Quaternion.Euler(0f, yaw, 0f);
            return pivot.gameObject;
        }

        /// <summary>
        /// 放進一個盒子（size = 盒子在 yaw 轉之前的寬、高、深，0 = 不限），底部中心對齊 pos。
        /// 模型最長的水平邊跟盒子最長的水平邊方向不同時，先轉 90 度再縮放（攤位、推車才不會被縮得太小）。
        /// </summary>
        public static GameObject SpawnFit(string name, Transform parent, Vector3 pos, float yaw, Vector3 size)
        {
            var go = Spawn(name, parent, pos, 0f, Vector3.zero, false);   // 先照原本大小、不轉，量模型的方向
            if (go == null) return null;
            var b = Bounds(go);
            Vector3 m = b.size;
            float turn = 0f;
            if (size.x > 0f && size.z > 0f && (m.x >= m.z) != (size.x >= size.z)) { turn = 90f; m = new Vector3(m.z, m.y, m.x); }
            float s = float.MaxValue;
            if (size.x > 0f && m.x > 0.0001f) s = Mathf.Min(s, size.x / m.x);
            if (size.y > 0f && m.y > 0.0001f) s = Mathf.Min(s, size.y / m.y);
            if (size.z > 0f && m.z > 0.0001f) s = Mathf.Min(s, size.z / m.z);
            if (s == float.MaxValue) s = 1f;
            go.transform.localScale = Vector3.one * s;
            go.transform.rotation = Quaternion.Euler(0f, yaw + turn, 0f);
            return go;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = RendererBounds(rs[0]);
            foreach (var r in rs) b.Encapsulate(RendererBounds(r));
            return b;
        }

        /// <summary>
        /// 一個 Renderer 的世界外框。有骨架的模型（人物、會動的怪物）Unity 的外框會往外多留一截，
        /// 用它對齊地面會浮空 0.1～0.4 公尺，所以改用目前姿勢的實際頂點來量。
        /// </summary>
        static Bounds RendererBounds(Renderer r)
        {
            var sk = r as SkinnedMeshRenderer;
            if (sk == null || sk.sharedMesh == null) return r.bounds;
            var m = new Mesh();
            sk.BakeMesh(m, true);    // 本地頂點，下面再用 TransformPoint 換成世界座標（用 false 的話，上層物件有縮放時縮放會被算兩次）
            var vs = m.vertices;
            Object.Destroy(m);
            if (vs.Length == 0) return r.bounds;
            var t = sk.transform;
            var b = new Bounds(t.TransformPoint(vs[0]), Vector3.zero);
            for (int i = 1; i < vs.Length; i++) b.Encapsulate(t.TransformPoint(vs[i]));
            return b;
        }
    }
}
