using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 沒有手指骨頭的手（第 7 批的 Q 版人物）：量手掌的頂點，補兩節手指骨頭，手指那一截的頂點改跟著新骨頭動，手才握得起來。
    /// 改的是網格的複本，每個模型的每隻手只做一次，之後大家共用。
    /// </summary>
    public class HandMesh
    {
        const float Knuckle = 0.45f, Joint = 0.72f;   // 手指根部、中間關節在手長的幾成

        static readonly Dictionary<Mesh, Mesh>[] done = { new Dictionary<Mesh, Mesh>(), new Dictionary<Mesh, Mesh>() };   // 原本的網格 → 補好的網格（右手、左手）

        public Vector3 fingers;   // 手腕 → 手掌中心（世界方向，不是單位長度）
        public Vector3 thumb;     // 大拇指那一側（世界方向）：模型剛載入是跑步的一格，要用網格記的標準站姿（A 字）算，那時大拇指朝正前方
        public float reach;       // 手腕到指尖（公尺）
        public float thick;       // 手掌中線到手心表面（公尺，AddFingers 之後才有）

        SkinnedMeshRenderer skin;
        Transform hand;
        int bone;
        Matrix4x4 bind;
        List<Vector3> pts;        // 手的頂點（手的骨頭座標）

        /// <summary>量這隻手；網格不能讀或頂點太少回傳 null</summary>
        public static HandMesh Measure(Transform model, Transform hand)
        {
            foreach (var sk in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = sk.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                int b = System.Array.IndexOf(sk.bones, hand);
                if (b < 0) continue;
                var h = new HandMesh { skin = sk, hand = hand, bone = b, bind = mesh.bindposes[b], pts = new List<Vector3>() };
                var vs = mesh.vertices;
                var ws = mesh.boneWeights;
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < vs.Length; i++)
                {
                    if (WeightOf(ws[i], b) < 0.5f) continue;
                    Vector3 p = h.bind.MultiplyPoint3x4(vs[i]);
                    h.pts.Add(p);
                    sum += p;
                }
                if (h.pts.Count < 20) continue;
                h.fingers = hand.TransformVector(sum / h.pts.Count);
                h.thumb = hand.TransformVector(h.bind.MultiplyVector(Vector3.forward)).normalized;
                if (h.fingers.sqrMagnitude < 0.000001f) continue;
                Vector3 dir = h.fingers.normalized;
                foreach (var p in h.pts) h.reach = Mathf.Max(h.reach, Vector3.Dot(hand.TransformVector(p), dir));
                return h;
            }
            return null;
        }

        /// <summary>補兩節手指骨頭（a 掛在手底下、b 掛在 a 底下），palm = 手心的世界方向</summary>
        public void AddFingers(Vector3 palm, bool left, out Transform a, out Transform b)
        {
            Vector3 dir = fingers.normalized;
            // 手掌的厚度和中線
            float lo = 9f, hi = -9f;
            foreach (var p in pts)
            {
                Vector3 w = hand.TransformVector(p);
                float d = Vector3.Dot(w, dir) / reach;
                if (d < 0.25f || d > 0.6f) continue;
                float n = Vector3.Dot(w, palm);
                lo = Mathf.Min(lo, n); hi = Mathf.Max(hi, n);
            }
            if (hi < lo) lo = hi = 0f;
            float mid = (lo + hi) * 0.5f;
            thick = hi;

            a = new GameObject(hand.name + "Fingers1").transform;
            a.SetParent(hand, false);
            a.position = hand.position + dir * (reach * Knuckle) + palm * mid;
            b = new GameObject(hand.name + "Fingers2").transform;
            b.SetParent(a, false);
            b.position = hand.position + dir * (reach * Joint) + palm * mid;

            var src = skin.sharedMesh;
            var cache = done[left ? 1 : 0];
            Mesh m;
            if (!cache.TryGetValue(src, out m) || m == null)
            {
                m = Object.Instantiate(src);
                m.name = src.name;
                int na = src.bindposes.Length, nb = na + 1;
                var binds = new List<Matrix4x4>(src.bindposes);
                Matrix4x4 ta = Matrix4x4.TRS(a.localPosition, a.localRotation, a.localScale), tb = ta * Matrix4x4.TRS(b.localPosition, b.localRotation, b.localScale);
                binds.Add(ta.inverse * bind);
                binds.Add(tb.inverse * bind);
                var vs = src.vertices;
                var ws = src.boneWeights;
                Vector3 axis = hand.InverseTransformVector(dir * reach);   // 手腕 → 指尖（手的骨頭座標）
                for (int i = 0; i < ws.Length; i++)
                {
                    float w = WeightOf(ws[i], bone);
                    if (w <= 0f) continue;
                    float d = Vector3.Dot(bind.MultiplyPoint3x4(vs[i]), axis) / axis.sqrMagnitude;
                    float ka = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Knuckle - 0.06f, Knuckle + 0.06f, d));
                    if (ka <= 0f) continue;
                    float kb = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Joint - 0.06f, Joint + 0.06f, d));
                    ws[i] = Split(ws[i], bone, w * (1f - ka), na, w * (ka - ka * kb), nb, w * ka * kb);
                }
                m.bindposes = binds.ToArray();
                m.boneWeights = ws;
                cache[src] = m;
            }
            var bones = new List<Transform>(skin.bones) { a, b };
            skin.bones = bones.ToArray();
            skin.sharedMesh = m;
        }

        static float WeightOf(BoneWeight w, int b)
        {
            return (w.boneIndex0 == b ? w.weight0 : 0f) + (w.boneIndex1 == b ? w.weight1 : 0f) + (w.boneIndex2 == b ? w.weight2 : 0f) + (w.boneIndex3 == b ? w.weight3 : 0f);
        }

        /// <summary>把手的重量分給手、第一節、第二節，留最重的 4 個，加起來是 1</summary>
        static BoneWeight Split(BoneWeight w, int h, float wh, int a, float wa, int b, float wb)
        {
            var l = new List<KeyValuePair<int, float>>();
            if (w.boneIndex0 != h) l.Add(new KeyValuePair<int, float>(w.boneIndex0, w.weight0));
            if (w.boneIndex1 != h) l.Add(new KeyValuePair<int, float>(w.boneIndex1, w.weight1));
            if (w.boneIndex2 != h) l.Add(new KeyValuePair<int, float>(w.boneIndex2, w.weight2));
            if (w.boneIndex3 != h) l.Add(new KeyValuePair<int, float>(w.boneIndex3, w.weight3));
            l.Add(new KeyValuePair<int, float>(h, wh));
            l.Add(new KeyValuePair<int, float>(a, wa));
            l.Add(new KeyValuePair<int, float>(b, wb));
            l.Sort((x, y) => y.Value.CompareTo(x.Value));
            float sum = l[0].Value + l[1].Value + l[2].Value + l[3].Value;
            if (sum <= 0f) return w;
            return new BoneWeight
            {
                boneIndex0 = l[0].Key, weight0 = l[0].Value / sum, boneIndex1 = l[1].Key, weight1 = l[1].Value / sum,
                boneIndex2 = l[2].Key, weight2 = l[2].Value / sum, boneIndex3 = l[3].Key, weight3 = l[3].Value / sum
            };
        }
    }
}
