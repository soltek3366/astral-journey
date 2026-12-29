using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 人物的臉型（第 32 批）：有些模型的臉又寬又短，看起來像餅。把頭收窄、拉高一點，下巴再收尖一點，比例比較好看。
    /// 每個模型的數字不一樣，看著正面的照片調的；帽子、頭髮跟著頭一起，不會跑掉。
    /// </summary>
    [DefaultExecutionOrder(-59)]   // 動畫之後（動作檔會把頭的大小寫回 1）
    public class FaceShape : MonoBehaviour
    {
        /// <summary>寬、高、前後各幾倍；下巴收多少</summary>
        static readonly Dictionary<string, Vector4> Shapes = new Dictionary<string, Vector4>
        {
            { "hero_priest", new Vector4(0.77f, 1.05f, 0.92f, 0.34f) }, { "hero_archer", new Vector4(0.82f, 1.04f, 0.94f, 0.28f) }, { "hero_mage", new Vector4(0.87f, 1.03f, 0.95f, 0.18f) },
            { "hero_thief", new Vector4(0.85f, 1.03f, 0.94f, 0.18f) }, { "hero_sword", new Vector4(0.90f, 1.02f, 0.96f, 0.16f) }, { "hero_axe", new Vector4(0.92f, 1.02f, 0.96f, 0f) },
            { "chr_player", new Vector4(0.83f, 1.04f, 0.94f, 0.22f) }, { "chr_swordsman", new Vector4(0.95f, 1.01f, 0.98f, 0f) }, { "chr_mage", new Vector4(0.84f, 1.03f, 0.95f, 0.22f) },
            { "chr_female_mage", new Vector4(0.88f, 1.03f, 0.95f, 0.10f) }, { "chr_archer", new Vector4(0.84f, 1.04f, 0.95f, 0.18f) }, { "chr_thief", new Vector4(0.80f, 1.04f, 0.93f, 0.24f) },
            { "chr_priest", new Vector4(0.78f, 1.05f, 0.93f, 0.28f) }, { "chr_merchant", new Vector4(0.84f, 1.03f, 0.95f, 0.16f) }, { "chr_guide", new Vector4(0.84f, 1.03f, 0.95f, 0.10f) },
            { "chr_item_merchant", new Vector4(0.76f, 1.05f, 0.92f, 0.12f) }, { "chr_weapon_merchant", new Vector4(0.92f, 1.02f, 0.97f, 0f) }, { "chr_granny", new Vector4(0.86f, 1.04f, 0.95f, 0f) },
            { "chr_child", new Vector4(0.84f, 1.04f, 0.95f, 0f) },
        };

        Transform head; Vector3 size;

        public static void Attach(Transform model, string name)
        {
            Vector4 s;
            if (!Shapes.TryGetValue(name, out s)) return;
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Head" || t.name.EndsWith(":Head"))
                {
                    var f = model.gameObject.AddComponent<FaceShape>();
                    f.head = t; f.size = new Vector3(s.x, s.y, s.z); t.localScale = f.size;
                    if (s.w > 0f) Chin(model, t, name, s.w);
                    return;
                }
        }

        const float Up = 9f;        // 動作檔的頭一直往下低，鏡頭又在上面，臉看起來更扁：抬起來幾度
        Quaternion was, wrote; bool turned;

        void LateUpdate()
        {
            if (head == null) return;
            head.localScale = size;
            if (turned && IdlePose.Same(head.localRotation, wrote)) head.localRotation = was;      // 這一格動畫沒有重新擺（打擊停頓）
            was = head.localRotation;
            head.localRotation = was * Quaternion.Euler(-Up, 0f, 0f);
            wrote = head.localRotation; turned = true;
        }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        /// <summary>下巴收尖：臉的下半部越往下越窄（同一個模型只做一次，大家共用）</summary>
        static void Chin(Transform model, Transform head, string name, float amount)
        {
            var r = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (r == null || r.sharedMesh == null || !r.sharedMesh.isReadable) return;
            Mesh m;
            if (!meshes.TryGetValue(name, out m) || m == null)
            {
                int id = System.Array.IndexOf(r.bones, head);
                if (id < 0) return;
                m = Instantiate(r.sharedMesh); m.name = name + "_face";
                var v = m.vertices; var w = m.boneWeights; var to = m.bindposes[id]; var back = to.inverse;
                float hi = 0f, front = 0f; var p = new Vector3[v.Length]; var k = new float[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var b = w[i];
                    k[i] = (b.boneIndex0 == id ? b.weight0 : 0f) + (b.boneIndex1 == id ? b.weight1 : 0f) + (b.boneIndex2 == id ? b.weight2 : 0f) + (b.boneIndex3 == id ? b.weight3 : 0f);
                    p[i] = to.MultiplyPoint3x4(v[i]);
                    if (k[i] > 0.6f) { hi = Mathf.Max(hi, p[i].y); front = Mathf.Max(front, p[i].z); }
                }
                for (int i = 0; i < v.Length; i++)
                {
                    if (k[i] <= 0f) continue;
                    float down = Mathf.Clamp01(1f - p[i].y / (hi * 0.34f)), face = Mathf.Clamp01(p[i].z / (front * 0.45f));      // 眼睛以下、臉的前面
                    p[i].x *= 1f - amount * down * down * (3f - 2f * down) * face * k[i];
                    p[i].y -= hi * 0.16f * amount * down * face * k[i];      // 臉也長一點
                    v[i] = back.MultiplyPoint3x4(p[i]);
                }
                m.vertices = v;
                meshes[name] = m;
            }
            r.sharedMesh = m;
        }
    }
}
