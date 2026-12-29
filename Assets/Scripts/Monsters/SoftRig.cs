using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 軟骨架（第 16 批）：噗嚕、果凍怪、天使噗嚕、綠蟲、大眼蠅、蚱蜢的模型本來沒有骨架，是一整塊硬的。
    /// 載入時照身體的形狀自動裝上幾根骨頭（身體分段、葉子、翅膀、觸角、腳），每個點跟著附近的骨頭走，
    /// 身體才彎得起來、晃得起來。要怎麼動由 MonsterSoft 決定。
    /// 座標都用「身高的幾倍」：腳底中心 = 原點、右 = +x、上 = +y、臉的方向 = +z。
    /// </summary>
    public class SoftRig : MonoBehaviour
    {
        public class Bone
        {
            public Transform t;
            public Vector3 rest, off, rot;      // 原本的位置、位移、轉的角度
        }

        class Def
        {
            public readonly string name, parent;
            public readonly Vector3 at;
            public readonly System.Func<Vector3, float> take;   // 這一點有多少比例從上一節改跟著這一節（0～1）
            public Def(string name, string parent, float x, float y, float z, System.Func<Vector3, float> take) { this.name = name; this.parent = parent; at = new Vector3(x, y, z); this.take = take; }
        }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
        readonly List<Bone> list = new List<Bone>();

        /// <summary>沒有這根骨頭時回傳一根沒接東西的，呼叫的地方不用檢查</summary>
        public Bone this[string name]
        {
            get { Bone b; if (!bones.TryGetValue(name, out b)) bones[name] = b = new Bone(); return b; }
        }
        public int Count { get { return list.Count; } }

        /// <summary>v 從 a 到 b，結果從 0 平滑到 1</summary>
        static float R(float v, float a, float b) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

        static Def[] Plan(string look)
        {
            switch (look)
            {
                case "puru":      // 果凍：三段身體＋頭上的葉子
                    return new[] {
                        new Def("root", null, 0f, 0f, 0f, null),
                        new Def("mid", "root", 0f, 0.26f, 0f, p => R(p.y, 0.10f, 0.46f)),
                        new Def("top", "mid", 0f, 0.52f, 0f, p => R(p.y, 0.38f, 0.74f)),
                        new Def("tip", "top", 0f, 0.80f, 0f, p => R(p.y, 0.80f, 0.86f)) };
                case "orange_puru":       // 果凍＋兩隻手、兩隻腳
                    return new[] {
                        new Def("root", null, 0f, 0f, 0f, null),
                        new Def("mid", "root", 0f, 0.28f, 0f, p => R(p.y, 0.16f, 0.48f)),
                        new Def("top", "mid", 0f, 0.58f, 0f, p => R(p.y, 0.44f, 0.80f)),
                        new Def("handL", "root", -0.44f, 0.46f, 0f, p => R(-p.x, 0.43f, 0.49f) * (1f - R(p.y, 0.46f, 0.56f))),
                        new Def("handR", "root", 0.44f, 0.46f, 0f, p => R(p.x, 0.43f, 0.49f) * (1f - R(p.y, 0.46f, 0.56f))),
                        new Def("footL", "root", -0.15f, 0.13f, 0f, p => p.x < 0f ? 1f - R(p.y, 0.08f, 0.15f) : 0f),
                        new Def("footR", "root", 0.15f, 0.13f, 0f, p => p.x >= 0f ? 1f - R(p.y, 0.08f, 0.15f) : 0f) };
                case "angel_puru":    // 毛球＋翅膀、光環、手、腳
                    return new[] {
                        new Def("root", null, 0f, 0f, 0f, null),
                        new Def("mid", "root", 0f, 0.28f, 0f, p => R(p.y, 0.16f, 0.46f)),
                        new Def("top", "mid", 0f, 0.56f, 0f, p => R(p.y, 0.42f, 0.74f)),
                        new Def("tip", "top", 0f, 0.90f, 0f, p => R(p.y, 0.895f, 0.92f)),
                        new Def("wingL", "top", -0.27f, 0.64f, -0.06f, p => R(-p.x, 0.25f, 0.33f) * R(p.y, 0.53f, 0.60f)),
                        new Def("wingR", "top", 0.27f, 0.64f, -0.06f, p => R(p.x, 0.25f, 0.33f) * R(p.y, 0.53f, 0.60f)),
                        new Def("handL", "root", -0.32f, 0.44f, 0f, p => R(-p.x, 0.30f, 0.38f) * (1f - R(p.y, 0.44f, 0.54f)) * R(p.y, 0.16f, 0.22f)),
                        new Def("handR", "root", 0.32f, 0.44f, 0f, p => R(p.x, 0.30f, 0.38f) * (1f - R(p.y, 0.44f, 0.54f)) * R(p.y, 0.16f, 0.22f)),
                        new Def("footL", "root", -0.13f, 0.13f, 0f, p => p.x < 0f ? 1f - R(p.y, 0.08f, 0.16f) : 0f),
                        new Def("footR", "root", 0.13f, 0.13f, 0f, p => p.x >= 0f ? 1f - R(p.y, 0.08f, 0.16f) : 0f) };
                case "green_worm":       // 綠蟲：從尾巴到頭五節＋觸角
                    return new[] {
                        new Def("s0", null, 0f, 0.18f, -0.56f, null),
                        new Def("s1", "s0", 0f, 0.18f, -0.36f, p => R(p.z, -0.52f, -0.30f)),
                        new Def("s2", "s1", 0f, 0.18f, -0.10f, p => R(p.z, -0.28f, -0.06f)),
                        new Def("s3", "s2", 0f, 0.18f, 0.15f, p => R(p.z, -0.02f, 0.20f)),
                        new Def("top", "s3", 0f, 0.36f, 0.36f, p => R(p.z, 0.16f, 0.40f) * R(p.y, 0.20f, 0.46f)),
                        new Def("tip", "top", 0f, 0.82f, 0.44f, p => R(p.y, 0.82f, 0.90f)) };
                case "big_fly":    // 大眼蠅：肚子、翅膀、腳
                    return new[] {
                        new Def("root", null, 0f, 0.42f, 0.05f, null),
                        new Def("tail", "root", 0f, 0.42f, -0.02f, p => R(-p.z, -0.02f, 0.18f)),
                        new Def("legs", "root", 0f, 0.26f, 0.08f, p => 1f - R(p.y, 0.12f, 0.26f)),
                        new Def("wingL", "root", -0.23f, 0.62f, 0f, p => R(-p.x, 0.24f, 0.34f) * R(p.y, 0.54f, 0.62f)),
                        new Def("wingR", "root", 0.23f, 0.62f, 0f, p => R(p.x, 0.24f, 0.34f) * R(p.y, 0.54f, 0.62f)) };
                case "grasshopper":      // 蚱蜢：肚子、頭、觸角、兩隻大腿
                    return new[] {
                        new Def("root", null, 0f, 0.36f, 0.08f, null),
                        new Def("tail", "root", 0f, 0.34f, -0.04f, p => R(-p.z, 0f, 0.20f) * (1f - R(Mathf.Abs(p.x), 0.14f, 0.19f))),
                        new Def("top", "root", 0f, 0.60f, 0.24f, p => R(p.y, 0.56f, 0.70f) * R(p.z, 0.06f, 0.24f)),
                        new Def("tip", "top", 0f, 0.80f, 0.32f, p => R(p.y, 0.81f, 0.87f)),
                        new Def("legL", "root", -0.20f, 0.36f, 0.06f, p => R(-p.x, 0.14f, 0.20f) * (1f - R(p.z, 0.04f, 0.14f)) * (1f - R(p.y, 0.78f, 0.84f))),
                        new Def("legR", "root", 0.20f, 0.36f, 0.06f, p => R(p.x, 0.14f, 0.20f) * (1f - R(p.z, 0.04f, 0.14f)) * (1f - R(p.y, 0.78f, 0.84f))) };
                case "pudding":      // 布丁：三段軟軟的身體（第 24 批）
                    return new[] {
                        new Def("root", null, 0f, 0f, 0f, null),
                        new Def("mid", "root", 0f, 0.28f, 0f, p => R(p.y, 0.10f, 0.48f)),
                        new Def("top", "mid", 0f, 0.58f, 0f, p => R(p.y, 0.46f, 0.80f)) };
                case "shroom_puru":      // 蘑菇噗嚕：身體＋大傘
                    return new[] {
                        new Def("root", null, 0f, 0f, 0f, null),
                        new Def("mid", "root", 0f, 0.20f, 0f, p => R(p.y, 0.08f, 0.36f)),
                        new Def("top", "mid", 0f, 0.44f, 0f, p => R(p.y, 0.36f, 0.52f)),
                        new Def("tip", "top", 0f, 0.62f, 0f, p => R(p.y, 0.62f, 0.95f)) };
                case "flower_rabbit":      // 花叢兔：頭、耳朵、花叢、四隻腳
                    return new[] {
                        new Def("root", null, 0f, 0.28f, 0f, null),
                        new Def("head", "root", 0f, 0.40f, 0.20f, p => R(p.z, 0.14f, 0.30f) * R(p.y, 0.26f, 0.42f)),
                        new Def("tip", "head", 0f, 0.66f, 0.28f, p => R(p.y, 0.64f, 0.74f) * R(p.z, 0.08f, 0.16f)),
                        new Def("shell", "root", 0f, 0.36f, -0.12f, p => R(-p.z, -0.10f, 0.06f) * R(p.y, 0.28f, 0.44f)),
                        new Def("legFL", "root", -0.13f, 0.24f, 0.22f, p => p.x < 0f && p.z > 0.02f ? 1f - R(p.y, 0.12f, 0.26f) : 0f),
                        new Def("legFR", "root", 0.13f, 0.24f, 0.22f, p => p.x >= 0f && p.z > 0.02f ? 1f - R(p.y, 0.12f, 0.26f) : 0f),
                        new Def("legBL", "root", -0.15f, 0.24f, -0.20f, p => p.x < 0f && p.z <= 0.02f ? 1f - R(p.y, 0.12f, 0.26f) : 0f),
                        new Def("legBR", "root", 0.15f, 0.24f, -0.20f, p => p.x >= 0f && p.z <= 0.02f ? 1f - R(p.y, 0.12f, 0.26f) : 0f) };
                case "rock_boar":      // 岩背野豬：頭、背上的石頭、四隻腳
                    return new[] {
                        new Def("root", null, 0f, 0.34f, 0f, null),
                        new Def("head", "root", 0f, 0.44f, 0.30f, p => R(p.z, 0.26f, 0.44f)),
                        new Def("shell", "root", 0f, 0.52f, -0.10f, p => R(p.y, 0.52f, 0.68f) * (1f - R(p.z, 0.22f, 0.36f))),
                        new Def("legFL", "root", -0.18f, 0.30f, 0.24f, p => p.x < 0f && p.z > -0.08f ? (1f - R(p.y, 0.16f, 0.30f)) * (1f - R(p.z, 0.36f, 0.46f)) : 0f),
                        new Def("legFR", "root", 0.18f, 0.30f, 0.24f, p => p.x >= 0f && p.z > -0.08f ? (1f - R(p.y, 0.16f, 0.30f)) * (1f - R(p.z, 0.36f, 0.46f)) : 0f),
                        new Def("legBL", "root", -0.18f, 0.30f, -0.42f, p => p.x < 0f && p.z <= -0.08f ? 1f - R(p.y, 0.16f, 0.30f) : 0f),
                        new Def("legBR", "root", 0.18f, 0.30f, -0.42f, p => p.x >= 0f && p.z <= -0.08f ? 1f - R(p.y, 0.16f, 0.30f) : 0f) };
            }
            return null;
        }

        /// <summary>幫 model（沒有骨架的模型）裝骨架。不認識的怪物、模型讀不到點時回傳 null，照原本的樣子顯示</summary>
        public static SoftRig Build(string look, Transform visual, Transform model, float height)
        {
            var plan = Plan(look);
            var mf = model.GetComponentInChildren<MeshFilter>();
            if (plan == null || mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return null;
            var mt = mf.transform;
            var rig = visual.gameObject.AddComponent<SoftRig>();
            var frame = new GameObject("SoftFrame").transform;   // 讓骨頭的座標變成「身高的幾倍」
            frame.SetParent(mt, false);
            frame.SetPositionAndRotation(visual.position, visual.rotation);
            frame.localScale = Vector3.one * (height / mt.lossyScale.x);
            var tf = new Transform[plan.Length];
            for (int i = 0; i < plan.Length; i++)
            {
                int up = System.Array.FindIndex(plan, d => d.name == plan[i].parent);
                tf[i] = new GameObject("soft_" + plan[i].name).transform;
                tf[i].SetParent(up < 0 ? frame : tf[up], false);
                tf[i].localPosition = plan[i].at - (up < 0 ? Vector3.zero : plan[up].at);
                var b = new Bone { t = tf[i], rest = tf[i].localPosition };
                rig.bones[plan[i].name] = b;
                rig.list.Add(b);
            }

            Mesh mesh;
            if (!meshes.TryGetValue(look, out mesh) || mesh == null)
            {
                mesh = Object.Instantiate(mf.sharedMesh);
                mesh.name = "soft_" + look;
                Matrix4x4 to = frame.worldToLocalMatrix * mt.localToWorldMatrix;
                var vs = mesh.vertices;
                var bw = new BoneWeight[vs.Length];
                var w = new float[plan.Length];
                for (int v = 0; v < vs.Length; v++)
                {
                    Vector3 p = to.MultiplyPoint3x4(vs[v]);
                    for (int i = 0; i < plan.Length; i++)
                    {
                        w[i] = i == 0 ? 1f : 0f;
                        if (plan[i].take == null) continue;
                        int up = System.Array.FindIndex(plan, d => d.name == plan[i].parent);
                        w[i] = w[up] * plan[i].take(p);
                        w[up] -= w[i];
                    }
                    bw[v] = Pack(w);
                }
                mesh.boneWeights = bw;
                var bind = new Matrix4x4[plan.Length];
                for (int i = 0; i < plan.Length; i++) bind[i] = tf[i].worldToLocalMatrix * mt.localToWorldMatrix;
                mesh.bindposes = bind;
                meshes[look] = mesh;
            }

            var old = mf.GetComponent<MeshRenderer>();
            var mats = old.sharedMaterials;
            var shadow = old.shadowCastingMode;
            Object.DestroyImmediate(old);   // 同一個物件上不能有兩個 Renderer
            Object.DestroyImmediate(mf);
            var sk = mt.gameObject.AddComponent<SkinnedMeshRenderer>();
            sk.sharedMesh = mesh;
            sk.sharedMaterials = mats;
            sk.shadowCastingMode = shadow;
            sk.bones = tf;
            sk.rootBone = tf[0];
            sk.localBounds = new Bounds(new Vector3(0f, 0.3f, 0f), Vector3.one * 3f);
            return rig;
        }

        /// <summary>一個點最多跟四根骨頭：取最大的四個</summary>
        static BoneWeight Pack(float[] w)
        {
            var id = new int[4]; var v = new float[4];
            for (int i = 0; i < w.Length; i++)
                for (int k = 0; k < 4; k++)
                    if (w[i] > v[k])
                    {
                        for (int q = 3; q > k; q--) { v[q] = v[q - 1]; id[q] = id[q - 1]; }
                        v[k] = w[i]; id[k] = i;
                        break;
                    }
            float sum = Mathf.Max(0.0001f, v[0] + v[1] + v[2] + v[3]);
            return new BoneWeight { boneIndex0 = id[0], boneIndex1 = id[1], boneIndex2 = id[2], boneIndex3 = id[3], weight0 = v[0] / sum, weight1 = v[1] / sum, weight2 = v[2] / sum, weight3 = v[3] / sum };
        }

        /// <summary>把算好的位移、角度放到骨頭上</summary>
        public void Apply()
        {
            foreach (var b in list)
            {
                b.t.localPosition = b.rest + b.off;
                b.t.localRotation = Quaternion.Euler(b.rot);
            }
        }
    }
}
