using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 怪物的腳真的踩在地上（第 32 批）：動作檔飛奔的時候四隻腳會一起離地很高，腳步也跟不上移動，看起來像在飄。
    /// 每一格量腳底（模型真正的表面）離地多少，把身體拉回地面；踩在地上的腳釘在原地不動，身體往前走過去，再換下一步。
    /// 沒有骨架的怪物（噗嚕、蟲）只管身體不陷進地裡；會飛的不管。
    /// </summary>
    [DefaultExecutionOrder(-38)]   // 動畫、貼地、身體的彈性之後，狼趴下的姿勢之前
    public class WalkFeet : MonoBehaviour
    {
        class Leg
        {
            public Transform a, b, end; public Transform[] foot;
            public Sole[] soles; public Vector3 rest;       // rest：站好時腳底中心在怪物的哪裡
            public bool on; public Vector3 pin; public float hold, z;
        }
        struct Sole { public Transform t; public Vector3 at; }
        struct Skin { public int a, b, c, d; public float wa, wb, wc, wd; public Vector3 pa, pb, pc, pd; }

        Monster m; MonsterAnim anim; SkinnedMeshRenderer skin;
        readonly List<Leg> legs = new List<Leg>();
        Skin[] under; Transform[] bones;
        float h, air, walk; bool ready, human, hops;

        /// <summary>步伐放大幾倍（走得快的時候步子跨大一點，不是一直加快）</summary>
        public float Stride = 1f;
        /// <summary>狼：沒有快到要飛奔就用小跑的（一直有腳踩在地上）</summary>
        public bool Trots { get; private set; }
        /// <summary>野豬：跑步本來就貼著地，早一點就用跑的；走得慢步子就小一點</summary>
        public bool Scurries { get; private set; }
        /// <summary>現在有幾隻腳釘在地上（測試用）</summary>
        public int Planted { get; private set; }

        public static WalkFeet Attach(Monster m, Transform visual, MonsterAnim anim)
        {
            if (m.data.flying || m.data.moveSpeed <= 0f) return null;
            var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            float h = MonsterModels.HeightOf(m.data);
            if (skin == null || h <= 0f) return null;
            var w = visual.gameObject.AddComponent<WalkFeet>();
            w.m = m; w.anim = anim; w.skin = skin; w.h = h; w.human = m.data.character != null;
            string look = m.data.look ?? m.data.id;
            w.air = look == "meadow_rabbit" ? 0.5f : w.human ? 0.6f : 0.16f;       // 兔子本來就是用跳的；狼、豬貼著地跑
            w.Scurries = anim != null && look == "boar_cub"; w.Trots = anim != null && !w.human && !w.Scurries && look != "meadow_rabbit";
            w.hops = look != "green_worm" && look != "rock_boar";
            if (anim != null) w.FindLegs(visual);
            return w;
        }

        void FindLegs(Transform visual)
        {
            var b = new Dictionary<string, Transform>();
            foreach (var x in visual.GetComponentsInChildren<Transform>()) { int c = x.name.IndexOf(':'); b[c < 0 ? x.name : x.name.Substring(c + 1)] = x; }
            if (human)
            {
                foreach (var s in new[] { "Left", "Right" }) if (b.ContainsKey(s + "UpLeg") && b.ContainsKey(s + "Leg") && b.ContainsKey(s + "Foot")) legs.Add(new Leg { a = b[s + "UpLeg"], b = b[s + "Leg"], end = b[s + "Foot"], foot = b.ContainsKey(s + "ToeBase") ? new[] { b[s + "Foot"], b[s + "ToeBase"] } : new[] { b[s + "Foot"] } });
                return;
            }
            foreach (var kind in new[] { "front", "rear" })
                foreach (var s in new[] { "L", "R" })
                {
                    var c = new List<Transform>();
                    foreach (var part in new[] { "Leg.", "Foot." }) for (int i = 1; i <= 5; i++) { Transform t; if (b.TryGetValue(kind + part + s + "_0" + i, out t)) c.Add(t); }
                    int k = kind == "front" ? 1 : 0;        // 前腳的第一節是肩膀，不動它
                    if (c.Count < k + 3) continue;
                    legs.Add(new Leg { a = c[k], b = c[k + 1], end = c[k + 2], foot = c.GetRange(k + 2, c.Count - k - 2).ToArray() });
                }
        }

        // ───────────────────────── 量腳底 ─────────────────────────

        void Measure()
        {
            ready = true;
            if (anim == null) { MeasureSoft(); return; }
            var mesh = new Mesh(); skin.BakeMesh(mesh, true); var v = mesh.vertices; Destroy(mesh);
            var to = skin.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
            var all = skin.bones; var at = new Vector3[all.Length]; for (int i = 0; i < all.Length; i++) at[i] = all[i] != null ? all[i].position : Vector3.one * 9999f;
            var near = new Transform[v.Length];
            for (int i = 0; i < v.Length; i++) { if (v[i].y > transform.position.y + h * 0.3f) continue; float best = 1e9f; for (int k = 0; k < at.Length; k++) { float d = (v[i] - at[k]).sqrMagnitude; if (d < best) { best = d; near[i] = all[k]; } } }
            foreach (var l in legs)
            {
                float low = 1e9f; for (int i = 0; i < v.Length; i++) if (near[i] != null && System.Array.IndexOf(l.foot, near[i]) >= 0) low = Mathf.Min(low, v[i].y);
                if (low > 1e8f) { l.soles = new Sole[0]; continue; }
                var pick = new List<Sole>(); Vector3 mid = Vector3.zero;
                for (int q = 0; q < 8; q++)     // 腳底往八個方向最外面的點
                {
                    Vector3 dir = Quaternion.Euler(0f, q * 45f, 0f) * Vector3.forward; float far = -1e9f; int id = -1;
                    for (int i = 0; i < v.Length; i++) if (near[i] != null && v[i].y < low + h * 0.025f && System.Array.IndexOf(l.foot, near[i]) >= 0) { float d = Vector3.Dot(v[i], dir); if (d > far) { far = d; id = i; } }
                    pick.Add(new Sole { t = near[id], at = near[id].InverseTransformPoint(v[id]) }); mid += v[id];
                }
                l.soles = pick.ToArray(); l.rest = m.transform.InverseTransformPoint(mid / 8f);
            }
        }

        /// <summary>軟骨架：身體底下挑三十幾個點，每一格自己算它們在哪裡</summary>
        void MeasureSoft()
        {
            var mesh = skin.sharedMesh;
            if (mesh == null || !mesh.isReadable || mesh.bindposes.Length == 0) return;
            var v = mesh.vertices; var bw = mesh.boneWeights; var bind = mesh.bindposes; bones = skin.bones;
            var box = mesh.bounds; var to = skin.transform.localToWorldMatrix; var cell = new Dictionary<int, int>(); var y = new float[v.Length];
            float lo = 1e9f, hi = -1e9f, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; var p = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { p[i] = m.transform.InverseTransformPoint(to.MultiplyPoint3x4(v[i])); y[i] = p[i].y; lo = Mathf.Min(lo, y[i]); hi = Mathf.Max(hi, y[i]); x0 = Mathf.Min(x0, p[i].x); x1 = Mathf.Max(x1, p[i].x); z0 = Mathf.Min(z0, p[i].z); z1 = Mathf.Max(z1, p[i].z); }
            for (int i = 0; i < v.Length; i++)
            {
                if (y[i] > lo + (hi - lo) * 0.22f) continue;
                int c = Mathf.Min(5, (int)((p[i].x - x0) / (x1 - x0 + 1e-4f) * 6f)) * 10 + Mathf.Min(7, (int)((p[i].z - z0) / (z1 - z0 + 1e-4f) * 8f)), old;
                if (!cell.TryGetValue(c, out old) || y[i] < y[old]) cell[c] = i;
            }
            var l = new List<Skin>();
            foreach (int i in cell.Values)
            {
                var w = bw[i];
                l.Add(new Skin { a = w.boneIndex0, b = w.boneIndex1, c = w.boneIndex2, d = w.boneIndex3, wa = w.weight0, wb = w.weight1, wc = w.weight2, wd = w.weight3,
                    pa = bind[w.boneIndex0].MultiplyPoint3x4(v[i]), pb = bind[w.boneIndex1].MultiplyPoint3x4(v[i]), pc = bind[w.boneIndex2].MultiplyPoint3x4(v[i]), pd = bind[w.boneIndex3].MultiplyPoint3x4(v[i]) });
            }
            under = l.ToArray();
        }

        float LowSoft()
        {
            float low = 1e9f;
            foreach (var s in under)
            {
                float y = bones[s.a].TransformPoint(s.pa).y * s.wa;
                if (s.wb > 0f) y += bones[s.b].TransformPoint(s.pb).y * s.wb;
                if (s.wc > 0f) y += bones[s.c].TransformPoint(s.pc).y * s.wc;
                if (s.wd > 0f) y += bones[s.d].TransformPoint(s.pd).y * s.wd;
                low = Mathf.Min(low, y);
            }
            return low - m.transform.position.y;
        }

        static float Low(Leg l, out Vector3 mid)
        {
            float y = 1e9f; mid = Vector3.zero;
            foreach (var s in l.soles) { Vector3 p = s.t.TransformPoint(s.at); y = Mathf.Min(y, p.y); mid += p; }
            mid /= Mathf.Max(1, l.soles.Length); return y;
        }

        // ───────────────────────── 每一格 ─────────────────────────

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || m == null) return;          // 打擊停頓：骨頭還是上一格的樣子
            if (!ready) Measure();
            bool lying = m.IsDead || (m.Soft != null && m.Soft.Lying > 0f);
            if (anim == null)
            {
                if (under == null || lying) return;
                float y = LowSoft();
                if (y < 0f || !hops) transform.position -= Vector3.up * y;
                return;
            }
            if (legs.Count == 0) return;
            bool go = !lying && (anim.Looping("walk") || anim.Looping("run"));
            walk = Mathf.MoveTowards(walk, go ? 1f : 0f, dt * (go ? 6f : 9f));
            Planted = 0;
            if (walk <= 0f) { foreach (var l in legs) { l.on = false; l.hold = 0f; } if (lying || !anim.Looping("idle")) return; }

            // 1. 身體：最低的那隻腳剛好在地上，跳起來的高度只留一點
            float low = 1e9f; Vector3 mid;
            foreach (var l in legs) if (l.soles.Length > 0) low = Mathf.Min(low, Low(l, out mid));
            if (low > 1e8f) return;
            low -= m.transform.position.y;
            if (low < 0f) transform.position -= Vector3.up * low;
            else if (walk > 0f) transform.position -= Vector3.up * low * (1f - air) * walk;
            if (walk <= 0f) return;

            // 2. 腳：步子跨大一點；踩到地就釘住，直到要抬起來
            float ground = m.transform.position.y;
            foreach (var l in legs)
            {
                if (l.soles.Length == 0) continue;
                float y = Low(l, out mid) - ground;
                Vector3 p = m.transform.InverseTransformPoint(mid), want = p;
                want.z = l.rest.z + (p.z - l.rest.z) * Mathf.Lerp(1f, Stride, walk);
                Vector3 at = m.transform.TransformPoint(want);
                float push = (want.z - l.z) / dt; l.z = want.z;           // 腳跟身體比，往前（正）還是往後
                bool down = y < h * 0.035f && push < (l.on ? h * 0.35f : 0f);      // 還在往前跨的腳不算踩到地
                if (down && !l.on) { l.pin = Vector3.Lerp(at, l.pin, l.hold); l.hold = 1f; }      // 一踩到地就釘住
                l.on = down;
                if (!down) l.hold = Mathf.MoveTowards(l.hold, 0f, dt * 9f);
                Vector3 drag = at - l.pin; drag.y = 0f;
                if (drag.magnitude > h * 0.22f) l.pin += drag.normalized * (drag.magnitude - h * 0.22f);      // 腿不夠長：跟著走
                float near = Mathf.Clamp01(1f - y / (h * 0.035f));       // 越接近地面，越貼緊地面
                Vector3 goal = Vector3.Lerp(at, new Vector3(l.pin.x, at.y, l.pin.z), l.hold * walk) - Vector3.up * (y * near * (2f - near) * walk);
                if (down) Planted++;
                Vector3 to = l.end.position + goal - mid, reach = to - l.a.position; float up = reach.y; reach.y = 0f;
                float leg = (Vector3.Distance(l.a.position, l.b.position) + Vector3.Distance(l.b.position, l.end.position)) * 0.985f, most = Mathf.Sqrt(Mathf.Max(0f, leg * leg - up * up));
                Vector3 was = l.end.position - l.a.position; was.y = 0f; most = Mathf.Max(most, was.magnitude);      // 動作本來就站得到的地方一定可以
                if (reach.magnitude > most)      // 腿搆不到：腳跟著身體走，不會被拉離地面
                {
                    Vector3 back = reach - reach.normalized * most; to -= back; if (down) l.pin -= back;
                }
                Bend(l, to);
            }
        }

        /// <summary>彎大腿、小腿，讓腳踝到 to；腳掌的方向不變</summary>
        void Bend(Leg l, Vector3 to)
        {
            Quaternion keep = l.end.rotation;
            Vector3 a = l.a.position, b = l.b.position, c = l.end.position;
            float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, c), ac = Mathf.Clamp(Vector3.Distance(a, to), Mathf.Abs(ab - bc) * 1.02f + 1e-4f, (ab + bc) * 0.995f);
            Vector3 axis = Vector3.Cross(b - a, c - b);
            if (axis.sqrMagnitude < 1e-8f) axis = m.transform.right;
            axis.Normalize();
            float now = Vector3.Angle(b - a, c - b), need = 180f - Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - ac * ac) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg;
            l.b.rotation = Quaternion.AngleAxis(need - now, axis) * l.b.rotation;
            l.a.rotation = Quaternion.FromToRotation(l.end.position - a, to - a) * l.a.rotation;
            l.end.rotation = keep;
        }
    }
}
