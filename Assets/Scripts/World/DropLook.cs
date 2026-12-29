using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 掉在地上的東西長什麼樣子（第 17 批）：藥水是瓶子、蘋果是蘋果、羽毛是羽毛，武器直接用手上拿的模型。
    /// 形狀都是程式做的（一個形狀只做一次），沒有專屬造型的東西用小布袋。大小約 0.5～0.9 公尺，斜上方的鏡頭才看得清楚。
    /// </summary>
    public static class DropLook
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<Color32, Material> shiny = new Dictionary<Color32, Material>();
        static Texture2D glow, beam;

        // ───────────────────────── 哪個道具用哪個造型 ─────────────────────────

        /// <summary>造型名稱（測試也用）</summary>
        public static string KindOf(ItemData d)
        {
            switch (d.id)
            {
                case "apple": case "carrot": case "clover": case "feather": case "fluff": case "shell": return d.id;
                case "red_potion": case "orange_potion": case "yellow_potion": case "blue_potion": return "potion";
                case "jelly_crystal": case "enhance_stone": case "dark_shard": return "crystal";
                case "slime_goo": return "drop";
                case "grasshopper_leg": return "leg";
                case "animal_skin": return "hide";
                case "wolf_claw": return "claw";
                case "angel_feather": return "wings";
            }
            if (d.type == ItemType.Weapon) return MeshyProps.Has(CharacterModels.WeaponModel(d.id)) ? "weapon" : "bag";
            if (d.type == ItemType.Armor) return "clothes";
            return "bag";
        }

        /// <summary>稀有的東西：裝備、很值錢的收集品，會有光柱</summary>
        public static bool Rare(ItemData d) { return d.type == ItemType.Weapon || d.type == ItemType.Armor || d.type == ItemType.Head || d.type == ItemType.Accessory || d.sellPrice >= 1000; }

        /// <summary>在 parent 底下做出這個道具；底部在原點</summary>
        public static Transform Build(ItemData d, Transform parent)
        {
            var t = new GameObject("Look").transform;
            t.SetParent(parent, false);
            Color c = d.color, light = Color.Lerp(c, Color.white, 0.55f), dark = Color.Lerp(c, Color.black, 0.35f);
            Color wood = new Color(0.50f, 0.33f, 0.18f), leaf = new Color(0.36f, 0.68f, 0.24f);
            switch (KindOf(d))
            {
                case "potion":
                    Add(t, Lathe("potion", 18, false, 0f, 0f, 0.20f, 0f, 0.26f, 0.05f, 0.28f, 0.15f, 0.25f, 0.26f, 0.15f, 0.35f), Shiny(c));
                    Add(t, Lathe("potion_neck", 18, false, 0.155f, 0.345f, 0.09f, 0.42f, 0.085f, 0.50f, 0.12f, 0.51f, 0.12f, 0.55f, 0.07f, 0.55f), Shiny(new Color(0.88f, 0.95f, 1f)));
                    Add(t, Lathe("potion_cork", 12, false, 0.07f, 0.52f, 0.075f, 0.64f, 0.06f, 0.66f, 0f, 0.66f), Flat(new Color(0.72f, 0.52f, 0.32f)));
                    Ball(t, new Vector3(-0.13f, 0.21f, -0.20f), new Vector3(0.06f, 0.13f, 0.05f), Color.white, new Vector3(0f, 30f, 12f));   // 玻璃反光
                    break;
                case "apple":
                    Add(t, Lathe("apple", 18, false, 0f, 0.05f, 0.10f, 0f, 0.22f, 0.06f, 0.28f, 0.20f, 0.26f, 0.34f, 0.15f, 0.42f, 0f, 0.36f), Shiny(c));
                    Add(t, Horn("stem", 6, 0.20f, 0.022f, 0.016f, 25f), Flat(wood), new Vector3(0f, 0.36f, 0f));
                    Add(t, Leaf("leaf", 0.24f, 0.13f, 30f), Flat(leaf), new Vector3(0.02f, 0.46f, 0f), new Vector3(0f, 50f, -55f));
                    Ball(t, new Vector3(-0.13f, 0.30f, -0.19f), new Vector3(0.07f, 0.10f, 0.05f), light, new Vector3(20f, 30f, 15f));
                    break;
                case "carrot":
                {
                    var g = Group(t, new Vector3(-0.16f, 0.05f, 0f), new Vector3(0f, 0f, -38f));
                    Add(g, Lathe("carrot", 14, false, 0f, 0f, 0.035f, 0.05f, 0.09f, 0.26f, 0.13f, 0.48f, 0.12f, 0.55f, 0.05f, 0.58f, 0f, 0.57f), Flat(c));
                    for (int i = 0; i < 3; i++) Add(g, Leaf("carrot_leaf", 0.34f, 0.12f, 25f), Flat(leaf), new Vector3(0f, 0.55f, 0f), new Vector3(0f, i * 120f, 16f));
                    for (int i = 0; i < 3; i++) Add(g, Lathe("ring", 14, false, 1f, -0.06f, 1.04f, 0f, 1f, 0.06f), Flat(dark), new Vector3(0f, 0.20f + i * 0.13f, 0f), Vector3.zero, new Vector3(0.078f + i * 0.025f, 0.1f, 0.078f + i * 0.025f));
                    break;
                }
                case "crystal":
                    Gem(t, Vector3.zero, new Vector3(0f, 0f, 6f), 1.15f, Shiny(c));
                    Gem(t, new Vector3(0.17f, 0f, 0.05f), new Vector3(0f, 40f, -28f), 0.72f, Shiny(light));
                    Gem(t, new Vector3(-0.15f, 0f, -0.07f), new Vector3(0f, 80f, 30f), 0.60f, Shiny(dark));
                    break;
                case "drop":
                    Add(t, Lathe("drop", 18, false, 0f, 0f, 0.20f, 0.01f, 0.28f, 0.09f, 0.27f, 0.20f, 0.17f, 0.34f, 0.07f, 0.47f, 0.02f, 0.56f, 0f, 0.58f), Shiny(c));
                    Ball(t, new Vector3(0.30f, 0.05f, 0.05f), Vector3.one * 0.13f, c, Vector3.zero, true);
                    Ball(t, new Vector3(-0.25f, 0.04f, 0.18f), Vector3.one * 0.09f, c, Vector3.zero, true);
                    Ball(t, new Vector3(-0.12f, 0.22f, -0.19f), new Vector3(0.07f, 0.12f, 0.05f), Color.white, new Vector3(0f, 30f, 15f));
                    break;
                case "clover":
                {
                    var g = Group(t, new Vector3(0f, 0.34f, 0f), new Vector3(-48f, 0f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        var l = Group(g, Vector3.zero, new Vector3(0f, i * 120f, 0f));
                        Ball(l, new Vector3(0.065f, 0f, 0.17f), new Vector3(0.18f, 0.045f, 0.25f), c, new Vector3(0f, 24f, 0f));
                        Ball(l, new Vector3(-0.065f, 0f, 0.17f), new Vector3(0.18f, 0.045f, 0.25f), c, new Vector3(0f, -24f, 0f));
                        Ball(l, new Vector3(0f, 0.022f, 0.12f), new Vector3(0.03f, 0.02f, 0.20f), light, Vector3.zero);
                    }
                    Add(t, Horn("stem", 6, 0.36f, 0.022f, 0.016f, 25f), Flat(dark), new Vector3(0.02f, 0f, 0.02f), new Vector3(0f, 0f, 8f));
                    break;
                }
                case "feather":
                    Feather(t, new Vector3(-0.10f, 0.02f, 0f), new Vector3(0f, 0f, -24f), 1f, c, new Color(0.70f, 0.72f, 0.78f));
                    break;
                case "wings":
                    Feather(t, new Vector3(0.02f, 0.02f, 0f), new Vector3(0f, 0f, -26f), 1.15f, c, new Color(1f, 0.80f, 0.35f));
                    Feather(t, new Vector3(-0.02f, 0.02f, 0.04f), new Vector3(0f, 0f, 26f), 1.15f, c, new Color(1f, 0.80f, 0.35f));
                    Ball(t, new Vector3(0f, 0.07f, 0f), Vector3.one * 0.12f, new Color(1f, 0.80f, 0.35f), Vector3.zero, true);
                    break;
                case "fluff":
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Vector3 p = i == 6 ? new Vector3(0f, 0.30f, 0f) : new Vector3(Mathf.Cos(a) * 0.17f, 0.17f + (i % 2) * 0.05f, Mathf.Sin(a) * 0.17f);
                        Ball(t, p, Vector3.one * (i == 6 ? 0.34f : 0.27f), i % 2 == 0 ? c : Color.Lerp(c, new Color(0.9f, 0.82f, 0.7f), 0.35f), Vector3.zero);
                    }
                    break;
                case "shell":
                {
                    var g = Group(t, new Vector3(0f, 0.12f, 0f), new Vector3(-24f, 0f, 0f), Vector3.one * 1.1f);   // 一節一節疊起來的硬殼
                    Color s = Color.Lerp(c, new Color(0.80f, 0.45f, 0.18f), 0.5f);
                    float[] w = { 0.34f, 0.48f, 0.54f, 0.50f, 0.36f }, h = { 0.22f, 0.32f, 0.37f, 0.34f, 0.24f };
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 at = new Vector3(0f, 0f, (i - 2) * 0.13f);
                        Ball(g, at, new Vector3(w[i], h[i], 0.21f), i % 2 == 0 ? s : Color.Lerp(s, Color.black, 0.32f), new Vector3((i - 2) * 14f, 0f, 0f), true);
                        for (int e = -1; e <= 1; e += 2) Add(g, Horn("spike", 6, 0.12f, 0.03f, 0.003f, 30f), Flat(light), at + new Vector3(e * w[i] * 0.45f, 0.01f, 0f), new Vector3(0f, e < 0 ? 180f : 0f, -80f));
                    }
                    break;
                }
                case "leg":
                {
                    var g = Group(t, new Vector3(-0.22f, 0.04f, 0f), Vector3.zero);
                    Add(g, Lathe("thigh", 12, false, 0f, 0f, 0.05f, 0.03f, 0.10f, 0.16f, 0.09f, 0.32f, 0.045f, 0.50f, 0f, 0.54f), Flat(c), Vector3.zero, new Vector3(0f, 0f, -26f));
                    Add(g, Horn("shin", 8, 0.62f, 0.035f, 0.016f, 12f), Flat(dark), new Vector3(0.225f, 0.48f, 0f), new Vector3(0f, 0f, -155f));
                    for (int i = 0; i < 3; i++) Add(g, Horn("spur", 5, 0.09f, 0.016f, 0.002f, 20f), Flat(light), new Vector3(0.28f + i * 0.055f, 0.34f - i * 0.10f, 0f), new Vector3(0f, 0f, -70f));
                    break;
                }
                case "hide":
                {
                    var g = Group(t, new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0f, 90f));   // 捲起來、用繩子綁住的獸皮
                    Add(g, Lathe("roll", 18, false, 0f, -0.36f, 0.15f, -0.36f, 0.17f, -0.33f, 0.16f, 0f, 0.17f, 0.33f, 0.15f, 0.36f, 0f, 0.36f), Flat(c));
                    foreach (float y in new[] { -0.365f, 0.365f })
                        for (int i = 0; i < 3; i++) Add(g, Lathe("ring", 14, false, 1f, -0.06f, 1.04f, 0f, 1f, 0.06f), Flat(i % 2 == 0 ? light : dark), new Vector3(0f, y, 0f), Vector3.zero, new Vector3(0.13f - i * 0.045f, 0.12f, 0.13f - i * 0.045f));
                    foreach (float y in new[] { -0.17f, 0.17f }) Add(g, Lathe("ring", 14, false, 1f, -0.06f, 1.04f, 0f, 1f, 0.06f), Flat(new Color(0.92f, 0.80f, 0.55f)), new Vector3(0f, y, 0f), Vector3.zero, new Vector3(0.175f, 0.4f, 0.175f));
                    Ball(t, new Vector3(0f, 0.05f, -0.16f), new Vector3(0.66f, 0.05f, 0.14f), light, new Vector3(12f, 0f, 0f));   // 露出來的毛邊
                    break;
                }
                case "claw":
                    for (int i = 0; i < 2; i++)
                    {
                        var g = Group(t, new Vector3(-0.05f + i * 0.17f, 0.02f, i * 0.10f), new Vector3(0f, i * 24f, 14f), Vector3.one * (i == 0 ? 1f : 0.75f));
                        Add(g, Horn("claw", 12, 0.66f, 0.10f, 0.004f, 75f), Shiny(Color.Lerp(c, new Color(1f, 0.95f, 0.82f), 0.6f)));
                        Ball(g, new Vector3(0f, 0.02f, 0f), new Vector3(0.23f, 0.13f, 0.23f), new Color(0.32f, 0.26f, 0.24f), Vector3.zero);
                    }
                    break;
                case "clothes":
                {
                    var g = Group(t, new Vector3(0f, 0.05f, 0f), new Vector3(-12f, 0f, 0f));
                    Add(g, Plate("shirt", 0.15f, -0.22f, 0f, -0.19f, 0.48f, -0.10f, 0.55f, 0.10f, 0.55f, 0.19f, 0.48f, 0.22f, 0f), Flat(c));
                    Add(g, Plate("sleeveL", 0.13f, -0.44f, 0.24f, -0.17f, 0.54f, -0.18f, 0.32f, -0.34f, 0.16f), Flat(c));
                    Add(g, Plate("sleeveR", 0.13f, 0.17f, 0.54f, 0.44f, 0.24f, 0.34f, 0.16f, 0.18f, 0.32f), Flat(c));
                    Add(g, Plate("collar", 0.17f, -0.09f, 0.56f, 0.09f, 0.56f, 0f, 0.42f), Flat(light));
                    Add(g, Plate("belt", 0.17f, -0.22f, 0.13f, -0.215f, 0.19f, 0.215f, 0.19f, 0.22f, 0.13f), Flat(wood));
                    Add(g, Plate("buckle", 0.19f, -0.04f, 0.12f, -0.04f, 0.20f, 0.04f, 0.20f, 0.04f, 0.12f), Shiny(new Color(1f, 0.82f, 0.35f)));
                    break;
                }
                case "weapon":
                {
                    float len = Mathf.Clamp(CharacterModels.WeaponLength(d.id), 0.9f, 1.4f);
                    var g = Group(t, new Vector3(-0.18f, 0.04f, 0f), new Vector3(0f, 0f, -28f));
                    var w = MeshyProps.Spawn(CharacterModels.WeaponModel(d.id), g, Vector3.zero, 0f, new Vector3(0f, len, 0f), false);
                    if (w != null) { w.transform.localPosition = Vector3.zero; w.transform.localRotation = Quaternion.identity; }
                    break;
                }
                default:   // 小布袋，袋口綁著道具顏色的繩子
                    Add(t, Lathe("bag", 18, false, 0f, 0f, 0.20f, 0.01f, 0.28f, 0.10f, 0.27f, 0.22f, 0.17f, 0.34f, 0.08f, 0.39f, 0.13f, 0.48f, 0.10f, 0.49f, 0f, 0.44f), Flat(new Color(0.78f, 0.62f, 0.40f)));
                    Add(t, Lathe("ring", 14, false, 1f, -0.06f, 1.04f, 0f, 1f, 0.06f), Flat(c), new Vector3(0f, 0.39f, 0f), Vector3.zero, new Vector3(0.10f, 0.5f, 0.10f));
                    Gem(t, new Vector3(0f, 0.12f, -0.27f), new Vector3(-15f, 0f, 0f), 0.30f, Shiny(c));
                    break;
            }
            return t;
        }

        /// <summary>地上淡淡的光；稀有的多一道光柱</summary>
        public static void Glow(ItemData d, Transform parent)
        {
            if (glow == null)
            {
                glow = Paint(64, 64, (x, y) => { float r = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f)) * 2f, k = Mathf.Clamp01(1f - r); return k * k * 0.8f + Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) * 9f) * 0.5f; });
                beam = Paint(32, 64, (x, y) => { float k = Mathf.Clamp01(1f - Mathf.Abs(x - 0.5f) * 2f); return k * k * (1f - y) * (1f - y); });
            }
            bool rare = Rare(d);
            Color c = rare ? new Color(1f, 0.78f, 0.30f) : Color.Lerp(d.color, Color.white, 0.35f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(ring.GetComponent<Collider>());
            ring.name = "Glow";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * (rare ? 1.7f : 1.15f);
            Tint(ring, glow, c, rare ? 0.9f : 0.5f);
            if (!rare) return;
            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.name = "Beam";
                q.transform.SetParent(parent, false);
                q.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                q.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                q.transform.localScale = new Vector3(0.7f, 3.2f, 1f);
                Tint(q, beam, c, 0.7f);
            }
        }

        static void Tint(GameObject go, Texture2D tex, Color c, float a)
        {
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var m = r.material = SkillFx.Mat(tex, true);
            c.a = a;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c * 0.5f); else m.color = c;
        }

        static Texture2D Paint(int w, int h, System.Func<float, float, float> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f((x + 0.5f) / w, (y + 0.5f) / h)));
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        // ───────────────────────── 零件 ─────────────────────────

        static Material Flat(Color c) { return WorldBuilder.GetMaterial(c); }

        public static Material Shiny(Color c)
        {
            Material m;
            if (shiny.TryGetValue(c, out m) && m != null) return m;
            m = WorldBuilder.NewMaterial();
            m.color = c;
            m.SetFloat("_Glossiness", 0.72f);
            shiny[c] = m;
            return m;
        }

        static Transform Group(Transform parent, Vector3 pos, Vector3 rot) { return Group(parent, pos, rot, Vector3.one); }
        static Transform Group(Transform parent, Vector3 pos, Vector3 rot, Vector3 scale)
        {
            var g = new GameObject("G").transform;
            g.SetParent(parent, false);
            g.localPosition = pos; g.localRotation = Quaternion.Euler(rot); g.localScale = scale;
            return g;
        }

        static void Add(Transform parent, Mesh mesh, Material mat, Vector3 pos = default(Vector3), Vector3 rot = default(Vector3), Vector3? scale = null)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(rot); go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void Ball(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 rot, bool gloss = false)
        {
            var go = WorldBuilder.Part(PrimitiveType.Sphere, parent, pos, size, c, Quaternion.Euler(rot));
            if (gloss) go.GetComponent<Renderer>().sharedMaterial = Shiny(c);
        }

        static void Gem(Transform parent, Vector3 pos, Vector3 rot, float size, Material mat)
        {
            Add(parent, Lathe("gem", 6, true, 0f, 0f, 0.15f, 0.13f, 0.17f, 0.34f, 0f, 0.56f), mat, pos, rot, Vector3.one * size);
        }

        public static void Feather(Transform parent, Vector3 pos, Vector3 rot, float size, Color c, Color quill)
        {
            var g = Group(parent, pos, rot, Vector3.one * size);
            Add(g, Leaf("vane", 0.62f, 0.24f, 34f), Flat(c), new Vector3(0f, 0.12f, 0f));
            Add(g, Leaf("vane_tip", 0.22f, 0.12f, 14f), Flat(Color.Lerp(c, quill, 0.45f)), new Vector3(0f, 0.10f, -0.012f));   // 根部的絨毛
            Add(g, Horn("quill", 6, 0.70f, 0.016f, 0.004f, 34f), Flat(quill), Vector3.zero, new Vector3(0f, 90f, 0f));
        }

        // ───────────────────────── 形狀 ─────────────────────────

        /// <summary>繞著中心轉一圈做出來的形狀（瓶子、蘋果、水滴）。p = 半徑、高度、半徑、高度……由下往上。flat = 一面一面的（水晶）</summary>
        public static Mesh Lathe(string name, int seg, bool flat, params float[] p)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            int rows = p.Length / 2;
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * p[j * 2], p[j * 2 + 1], Mathf.Sin(a) * p[j * 2]));
                }
            Skin(tri, seg, rows);
            return meshes[name] = Finish(name, v, tri, flat);
        }

        /// <summary>彎彎的尖角（爪子、梗、腿）：長 len，從 r0 細到 r1，總共彎 bend 度（往 +x）</summary>
        public static Mesh Horn(string name, int seg, float len, float r0, float r1, float bend)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            const int Rows = 9;
            var v = new List<Vector3>(); var tri = new List<int>();
            Vector3 at = Vector3.zero;
            for (int j = 0; j < Rows; j++)
            {
                float k = j / (Rows - 1f), a = -bend * k * Mathf.Deg2Rad, r = Mathf.Lerp(r0, r1, k);
                Vector3 up = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int i = 0; i < seg; i++)
                {
                    float b = i * Mathf.PI * 2f / seg;
                    v.Add(at + (side * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * r);
                }
                at += up * len / (Rows - 1);
            }
            Skin(tri, seg, Rows);
            return meshes[name] = Finish(name, v, tri, false);
        }

        static void Skin(List<int> tri, int seg, int rows)
        {
            for (int j = 0; j + 1 < rows; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * seg + i, d = j * seg + (i + 1) % seg, b = a + seg, c = d + seg;
                    tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d);
                }
        }

        /// <summary>一片葉子、羽毛：往上長 len，最寬 wide，往後彎 bend 度，兩面都看得到</summary>
        static Mesh Leaf(string name, float len, float wide, float bend)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            const int Rows = 10;
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                Vector3 at = Vector3.zero;
                int start = v.Count;
                for (int j = 0; j < Rows; j++)
                {
                    float k = j / (Rows - 1f), a = bend * k * Mathf.Deg2Rad, w = wide * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.8f)), 0.75f);
                    if (j == 0 || j == Rows - 1) w = 0.004f;
                    v.Add(at + Vector3.left * w + Vector3.forward * w * 0.25f); v.Add(at); v.Add(at + Vector3.right * w + Vector3.forward * w * 0.25f);
                    at += new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * len / (Rows - 1);
                }
                for (int j = 0; j + 1 < Rows; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int a = start + j * 3 + i, b = a + 3, c = b + 1, d = a + 1;
                        if (side == 0) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
                        else { tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(a); tri.Add(d); tri.Add(c); }
                    }
            }
            return meshes[name] = Finish(name, v, tri, false);
        }

        /// <summary>有厚度的平板（衣服、腰帶）：p = x、y、x、y……順時針的外框（凸的形狀）</summary>
        public static Mesh Plate(string name, float thick, params float[] p)
        {
            Mesh m;
            if (meshes.TryGetValue(name, out m) && m != null) return m;
            int n = p.Length / 2;
            float h = thick * 0.5f;
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int s = 0; s < 2; s++) for (int i = 0; i < n; i++) v.Add(new Vector3(p[i * 2], p[i * 2 + 1], s == 0 ? -h : h));
            for (int i = 1; i + 1 < n; i++) { tri.Add(0); tri.Add(i); tri.Add(i + 1); tri.Add(n); tri.Add(n + i + 1); tri.Add(n + i); }
            for (int i = 0; i < n; i++) { int a = i, b = (i + 1) % n; tri.Add(a); tri.Add(n + a); tri.Add(n + b); tri.Add(a); tri.Add(n + b); tri.Add(b); }
            return meshes[name] = Finish(name, v, tri, true);
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> tri, bool flat)
        {
            if (flat)   // 每一面有自己的頂點，稜角才會清楚
            {
                var fv = new List<Vector3>(tri.Count);
                foreach (int i in tri) fv.Add(v[i]);
                for (int i = 0; i < tri.Count; i++) tri[i] = i;
                v = fv;
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(v);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
