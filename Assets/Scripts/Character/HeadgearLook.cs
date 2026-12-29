using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 第 5 批「頭飾」的外觀：頭盔、帽子、魔法帽、頭巾各有一般（第 1～12 件）和終極兩個 Meshy 模型，戴在 3D 人物的頭上。
    ///
    /// 蓋住頭頂的頭飾（鐵盔、旅人帽、兩頂魔法帽）：人物模型本身有帽子的話（法師、弓箭手、見習旅人、商人…）會變成戴兩頂，
    /// 所以先把人物頭頂（原本的帽子和頭頂的頭髮）切掉，頭飾的帽口對齊切口戴上去，切口剛好被頭飾蓋住。
    /// 卸下或換成不蓋頭頂的頭飾時，人物換回原本完整的網格。
    ///
    /// 不蓋頭頂的頭飾（聖盔、王冠、頭巾、頭環）：不切，量脖子以上的頭（寬深去掉最外面 5%，長頭髮、馬尾不算），
    /// 放大到蓋得住，再用頭頂對齊、往下沉幾成。原本有帽子的就戴在帽子外面。
    ///
    /// 頭飾掛在頭的骨頭底下，點頭、轉頭都跟著。
    /// </summary>
    public static class HeadgearLook
    {
        /// <summary>這件頭飾用的模型名稱（hd_種類_1 一般、hd_種類_2 終極）；不是頭飾、沒有模型回傳 null</summary>
        public static string Model(string id)
        {
            var d = ItemDatabase.Get(id);
            if (d == null || d.type != ItemType.Head) return null;
            string n = "hd_" + Kind(d.cls) + (d.tier >= EquipDatabase.UltTier ? "_2" : "_1");
            return MeshyProps.Has(n) ? n : null;
        }

        static string Kind(EquipClass c)
        {
            switch (c)
            {
                case EquipClass.Helm: return "helm";
                case EquipClass.Hat: return "hat";
                case EquipClass.MageHat: return "mhat";
                default: return "band";
            }
        }

        /// <summary>蓋住頭頂的頭飾：x = 寬、深是切口附近頭寬的幾倍；y = 帽口在頭飾高度的幾成（從底部算）。不蓋頭頂的回傳 false</summary>
        static bool Cover(string model, out Vector2 f)
        {
            switch (model)
            {
                case "hd_helm_1": f = new Vector2(1.10f, 0.42f); return true;   // 鐵盔：下巴帶垂在帽口下面
                case "hd_hat_1": f = new Vector2(1.25f, -0.12f); return true;   // 旅人帽：帽沿比頭寬（帽沿前面往下彎，整頂再高一點才不會蓋到眼睛）
                case "hd_mhat_1": case "hd_mhat_2": f = new Vector2(1.35f, -0.10f); return true;   // 魔法帽：寬帽沿（跟法師原本的帽子差不多高，看得到眼睛）
                default: f = Vector2.zero; return false;
            }
        }

        /// <summary>不蓋頭頂的頭飾：x = 寬、深是頭的幾倍；y = 頭飾的高度有幾成在頭頂下面；z = 最高不超過頭部高度的幾倍</summary>
        static Vector3 Fit(string model)
        {
            switch (model)
            {
                case "hd_helm_2": return new Vector3(1.10f, 0.68f, 1.3f);   // 聖盔：兩邊翅膀往上翹
                case "hd_hat_2": return new Vector3(1.00f, 0.50f, 0.9f);    // 王冠：戴在頭頂一圈
                case "hd_band_1": return new Vector3(1.04f, 1.15f, 1.0f);   // 頭巾：布圈在模型上面、尾巴垂在下面，整個沉到頭頂下面
                default: return new Vector3(1.04f, 0.75f, 1.4f);            // 頭環：彩帶垂在後面
            }
        }

        /// <summary>每個人物模型頭頂從哪裡切（頭頂高度的幾成）：有帽子的切在帽沿下面，沒帽子的切在額頭上面</summary>
        static float CutFrac(string chr)
        {
            switch (chr)
            {
                case "chr_mage": return 0.73f;          // 大尖帽，帽沿約在 2.1
                case "chr_archer": return 0.74f;        // 鴨舌帽
                case "chr_player": return 0.77f;        // 毛帽
                case "chr_female_mage": return 0.78f;   // 尖帽
                case "chr_merchant": return 0.79f;      // 帽子
                case "chr_thief": return 0.84f;
                case "chr_priest": return 0.85f;
                case "chr_swordsman": return 0.87f;
                default: return 0.82f;
            }
        }

        /// <summary>戴上這件頭飾，回傳頭飾物件；沒戴、沒有模型、找不到頭的骨頭回傳 null（人物換回完整的網格）</summary>
        public static Transform Attach(Transform model, string id)
        {
            HeadCut.Restore(model);
            string n = Model(id);
            if (n == null || model == null || model.parent == null) return null;
            Transform head = Bone(model, "head"), neck = Bone(model, "neck");
            if (head == null || neck == null) return null;
            Transform frame = model.parent;   // 角色本體：用它的座標量（不受角色轉向影響）
            float neckY = frame.InverseTransformPoint(neck.position).y;
            var pts = HeadPoints(model, frame);
            float top = float.MinValue;
            foreach (var p in pts) if (p.y > top) top = p.y;
            if (top <= neckY) return null;

            var go = MeshyProps.Spawn(n, frame, frame.position, 0f, Vector3.zero, false);   // 原本大小，下面自己縮放
            if (go == null) return null;
            var t = go.transform;
            t.localRotation = Quaternion.identity;
            Bounds gb = LocalBounds(t, frame);
            if (gb.size.x < 1e-4f || gb.size.y < 1e-4f || gb.size.z < 1e-4f) { Object.Destroy(go); return null; }

            Vector2 cf;
            Vector3 hc, hs;
            float cutY = CutFrac(model.name) * top;
            if (Cover(n, out cf) && HeadCut.Apply(model, frame, cutY))
            {
                // 切口下面 0.15 的頭有多寬（去掉最外面 10%，頭髮不算），頭飾放大到蓋得住，帽口對齊切口（稍微低一點，看不到縫）
                if (!Spread(pts, cutY - 0.15f, cutY, out hc, out hs, 10)) Spread(pts, neckY, top, out hc, out hs);
                float s = Mathf.Max(hs.x * cf.x / gb.size.x, hs.z * cf.x / gb.size.z);
                t.localScale *= s;
                gb = LocalBounds(t, frame);
                float bottom = cutY - 0.04f - gb.size.y * cf.y;
                t.localPosition += new Vector3(hc.x, bottom + gb.size.y * 0.5f, hc.z) - gb.center;
            }
            else
            {
                Spread(pts, neckY, top, out hc, out hs);
                float hh = top - neckY;
                Vector3 f = Fit(n);
                float s = Mathf.Max(hs.x * f.x / gb.size.x, hs.z * f.x / gb.size.z);   // 寬、深都要蓋得住頭
                s = Mathf.Min(s, hh * f.z / gb.size.y);                                 // 但不要高得太誇張
                t.localScale *= s;
                gb = LocalBounds(t, frame);
                // 頭飾的中心對齊頭的中心；高度：頭飾有 f.y 成在頭頂下面
                t.localPosition += new Vector3(hc.x, top - gb.size.y * f.y + gb.size.y * 0.5f, hc.z) - gb.center;
            }
            t.SetParent(head, true);   // 掛在頭上，點頭、轉頭都跟著
            return t;
        }

        /// <summary>人物目前姿勢所有頂點的位置（角色本體的座標，只留脖子附近以上的）</summary>
        static List<Vector3> HeadPoints(Transform model, Transform frame)
        {
            var list = new List<Vector3>();
            foreach (var sk in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (sk.sharedMesh == null) continue;
                var m = new Mesh();
                sk.BakeMesh(m, true);
                foreach (var v in m.vertices)
                {
                    var p = frame.InverseTransformPoint(sk.transform.TransformPoint(v));
                    if (p.y > CharacterModels.Height * 0.5f) list.Add(p);
                }
                Object.Destroy(m);
            }
            return list;
        }

        /// <summary>高度 y0～y1 之間頂點的中心、寬深（兩邊各去掉最外面 trim %）</summary>
        static bool Spread(List<Vector3> pts, float y0, float y1, out Vector3 center, out Vector3 size, int trim = 5)
        {
            var xs = new List<float>(); var zs = new List<float>();
            foreach (var p in pts) if (p.y >= y0 && p.y <= y1) { xs.Add(p.x); zs.Add(p.z); }
            center = size = Vector3.zero;
            if (xs.Count < 20) return false;
            xs.Sort(); zs.Sort();
            int lo = xs.Count * trim / 100, hi = xs.Count - 1 - lo;
            center = new Vector3((xs[lo] + xs[hi]) * 0.5f, 0f, (zs[lo] + zs[hi]) * 0.5f);
            size = new Vector3(xs[hi] - xs[lo], 0f, zs[hi] - zs[lo]);
            return true;
        }

        /// <summary>頭飾模型的外框（角色本體的座標；用網格外框的 8 個角算，不用讀頂點，角色轉向也準）</summary>
        static Bounds LocalBounds(Transform go, Transform frame)
        {
            var b = new Bounds(); bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = frame.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static Transform Bone(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t.name.ToLowerInvariant().EndsWith(part) && t.GetComponent<Renderer>() == null) return t;
            return null;
        }
    }

    /// <summary>
    /// 把人物頭頂切掉（戴蓋住頭頂的頭飾時用）：高度 cutY 以上的三角形拿掉，換成切過的網格；Restore 換回原本的。
    /// 切過的網格每個模型做一次就記住。人物模型要打開「可以讀網格」（Read/Write），沒打開就不切。
    /// </summary>
    public class HeadCut : MonoBehaviour
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        SkinnedMeshRenderer[] skins;
        Mesh[] original;

        /// <summary>切掉 cutY（角色本體的座標）以上的頭頂；成功回傳 true</summary>
        public static bool Apply(Transform model, Transform frame, float cutY)
        {
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var sk in skins) if (sk.sharedMesh == null || !sk.sharedMesh.isReadable) return false;
            var hc = model.GetComponent<HeadCut>();
            if (hc == null) hc = model.gameObject.AddComponent<HeadCut>();
            hc.skins = skins;
            hc.original = new Mesh[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                var sk = skins[i];
                hc.original[i] = sk.sharedMesh;
                string key = model.name + "/" + sk.sharedMesh.name + "/" + i;
                Mesh cut;
                if (!cache.TryGetValue(key, out cut) || cut == null)
                {
                    // 目前姿勢的頂點位置（順序和原本的網格一樣）決定哪些在切口上面
                    var baked = new Mesh();
                    sk.BakeMesh(baked, true);
                    var vs = baked.vertices;
                    var above = new bool[vs.Length];
                    for (int v = 0; v < vs.Length; v++) above[v] = frame.InverseTransformPoint(sk.transform.TransformPoint(vs[v])).y > cutY;
                    Object.Destroy(baked);
                    cut = Object.Instantiate(sk.sharedMesh);
                    cut.name = sk.sharedMesh.name + "_headcut";
                    for (int s = 0; s < cut.subMeshCount; s++)
                    {
                        var tri = cut.GetTriangles(s);
                        var keep = new List<int>(tri.Length);
                        for (int k = 0; k + 2 < tri.Length; k += 3)
                            if (!above[tri[k]] && !above[tri[k + 1]] && !above[tri[k + 2]]) { keep.Add(tri[k]); keep.Add(tri[k + 1]); keep.Add(tri[k + 2]); }
                        cut.SetTriangles(keep, s);
                    }
                    cache[key] = cut;
                }
                sk.sharedMesh = cut;
            }
            return true;
        }

        /// <summary>換回原本完整的網格</summary>
        public static void Restore(Transform model)
        {
            if (model == null) return;
            var hc = model.GetComponent<HeadCut>();
            if (hc == null || hc.skins == null) return;
            for (int i = 0; i < hc.skins.Length; i++) if (hc.skins[i] != null && hc.original[i] != null) hc.skins[i].sharedMesh = hc.original[i];
            hc.skins = null;
            hc.original = null;
        }

        /// <summary>頭頂現在是不是切掉的（測試用）</summary>
        public static bool IsCut(Transform model) { var hc = model != null ? model.GetComponent<HeadCut>() : null; return hc != null && hc.skins != null; }
    }
}
