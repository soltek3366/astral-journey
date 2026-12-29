using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 狼倒下來的姿勢（第 31 批）：原本的動作是整隻側翻、四隻腳伸直，背上有東西時看起來像浮在半空中。
    /// 改成累癱了趴著：前腳先軟、身體落下、後腳收到旁邊，最後頭靠在地上慢慢喘氣。
    /// 姿勢在倒下的那一刻算一次；肚子和下巴用模型真正的表面去量，剛好碰到地。
    /// </summary>
    [DefaultExecutionOrder(-35)]   // 動畫、貼地、身體的彈性之後
    public class WolfRest : MonoBehaviour
    {
        const float Size = 3.565f;      // 下面的長度是用這麼高的狼量的
        const float FallTime = 0.95f, RiseTime = 0.8f;

        /// <summary>要不要趴下</summary>
        public bool Down;
        /// <summary>趴下去多少（0～1）</summary>
        public float Amount { get { return t; } }

        Transform root, armature;
        readonly Dictionary<string, Transform> b = new Dictionary<string, Transform>();
        Transform[] all; Quaternion[] was, wrote, pose; float[] late;
        Vector3 bodyPose, bodyWas, bodyWrote;   // 身體（spine_01）：趴著時在狼的哪裡
        Quaternion bodyTurn;
        bool written, ready; float t, k, breath;
        SkinnedMeshRenderer skin; MonsterAnim anim;
        Quaternion[] stand; float standT;       // 站好的樣子：不管倒下前在做什麼，都從這裡開始算，腳才不會扭成一團

        public static WolfRest Attach(Transform visual, Transform root, float height)
        {
            var w = visual.gameObject.AddComponent<WolfRest>();
            w.root = root; w.k = height / Size; w.skin = visual.GetComponentInChildren<SkinnedMeshRenderer>(); w.anim = visual.GetComponent<MonsterAnim>();
            foreach (var x in visual.GetComponentsInChildren<Transform>()) w.b[x.name] = x;
            string[] need = { "spine_01", "spine_02", "spine_03", "head_01", "head_02", "head_05", "tail_01", "tail_02", "tail_03", "tail_04", "tail_05",
                "frontLeg.L_01", "frontLeg.L_02", "frontLeg.L_03", "frontLeg.L_04", "frontLeg.R_01", "frontLeg.R_02", "frontLeg.R_03", "frontLeg.R_04", "frontLeg.L_05", "frontLeg.R_05",
                "rearLeg.L_01", "rearLeg.L_02", "rearFoot.L_01", "rearFoot.L_02", "rearLeg.R_01", "rearLeg.R_02", "rearFoot.R_01", "rearFoot.R_02" };
            var l = new List<Transform>();
            foreach (var n in need) if (w.b.ContainsKey(n)) l.Add(w.b[n]);
            if (l.Count < need.Length || w.skin == null) { Destroy(w); return null; }
            w.all = l.ToArray(); w.was = new Quaternion[l.Count]; w.wrote = new Quaternion[l.Count]; w.pose = new Quaternion[l.Count]; w.late = new float[l.Count];
            for (int i = 0; i < l.Count; i++) { string n = l[i].name; w.late[i] = n.StartsWith("frontLeg") ? 0f : n.StartsWith("rear") ? 0.12f : n.StartsWith("head") ? 0.34f : n.StartsWith("tail") ? 0.28f : 0.06f; }
            return w;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (written)        // 這一幀動畫沒有重新擺骨頭（打擊停頓）：先還原
            {
                for (int i = 0; i < all.Length; i++) if (IdlePose.Same(all[i].localRotation, wrote[i])) all[i].localRotation = was[i];
                if (all[0].localPosition == bodyWrote) all[0].localPosition = bodyWas;
                written = false;
            }
            if (standT < 0.5f && !Down && t <= 0f)
            {
                standT = anim != null && anim.Looping("idle") ? standT + dt : 0f;
                if (standT >= 0.5f) { stand = new Quaternion[all.Length]; for (int i = 0; i < all.Length; i++) stand[i] = all[i].localRotation; }
            }
            if (Down && !ready) { Solve(); ready = true; }
            t = Mathf.MoveTowards(t, Down ? 1f : 0f, dt / (Down ? FallTime : RiseTime));
            if (t <= 0f) { ready = false; return; }
            breath += dt;
            for (int i = 0; i < all.Length; i++) was[i] = all[i].localRotation;
            bodyWas = all[0].localPosition;

            float b0 = Ease(late[0]);
            Vector3 now = root.InverseTransformPoint(all[0].position), at = Vector3.Lerp(now, bodyPose, b0);
            all[0].position = root.TransformPoint(at);
            all[0].rotation = Quaternion.Slerp(all[0].rotation, root.rotation * bodyTurn, b0);
            for (int i = 1; i < all.Length; i++) all[i].localRotation = Quaternion.Slerp(all[i].localRotation, pose[i], Ease(late[i]));
            float air = Mathf.Sin(breath * 2.4f) * t;      // 喘氣：胸口慢慢起伏，頭跟著一點點
            b["spine_02"].rotation = Quaternion.AngleAxis(-1.6f * air, root.right) * b["spine_02"].rotation;
            b["head_01"].rotation = Quaternion.AngleAxis(1.6f * air, root.right) * b["head_01"].rotation;

            for (int i = 0; i < all.Length; i++) wrote[i] = all[i].localRotation;
            bodyWrote = all[0].localPosition; written = true;
        }

        /// <summary>每個部位晚一點點才軟下去</summary>
        float Ease(float delay)
        {
            float x = Mathf.Clamp01((t - delay) / (1f - 0.34f));
            return Down ? x * x * (3f - 2f * x) : Mathf.SmoothStep(0f, 1f, t);
        }

        // ───────────────────────── 算出趴著的姿勢 ─────────────────────────

        void Solve()
        {
            var keep = new Quaternion[all.Length]; for (int i = 0; i < all.Length; i++) keep[i] = all[i].localRotation;
            Vector3 keepAt = all[0].localPosition;
            if (stand != null) for (int i = 0; i < all.Length; i++) all[i].localRotation = stand[i];

            Vector3 f = Vector3.forward, r = Vector3.right;
            // 身體放平，屁股往右邊歪一點
            Aim("spine_01", "spine_02", f, 0f); Roll("spine_01", 9f);
            Aim("spine_02", "spine_03", f - r * 0.04f, 0.02f);
            Transform body = all[0]; body.position = root.TransformPoint(new Vector3(0f, 1.0f * k, -0.75f * k));
            // 先把腳往上收，量肚子最低的地方
            foreach (var s in new[] { "L", "R" }) { Aim("frontLeg." + s + "_02", "frontLeg." + s + "_03", f, 0.8f); Aim("rearLeg." + s + "_01", "rearLeg." + s + "_02", f, 0.8f); }
            Vector3 a = Local("spine_01"), c = Local("spine_03");
            body.position -= root.up * (Lowest(p => Mathf.Abs(p.x) < 0.22f * k && p.z > Mathf.Lerp(a.z, c.z, 0.15f) && p.z < c.z) - 0.01f * k);

            foreach (var s in new[] { "L", "R" })
            {
                float d = s == "L" ? -1f : 1f; string q = "frontLeg." + s, e = "rearLeg." + s, g = "rearFoot." + s;
                // 前腳：手肘落在胸口旁邊，前臂平平往前攤，兩隻不一樣長
                Reach(q + "_02", q + "_03", -f * 0.8f + r * d * 0.35f, 0.24f);
                Reach(q + "_03", q + "_04", f + r * d * (s == "L" ? 0.34f : 0.10f), 0.17f);
                Reach(q + "_04", q + "_05", f + r * d * (s == "L" ? 0.20f : 0.04f), 0.10f);
                // 後腳：膝蓋往前折，腳掌收在身體旁邊
                Reach(e + "_01", e + "_02", f * 0.75f + r * d * 0.65f, 0.46f);
                Reach(e + "_02", g + "_01", -f * 0.9f + r * d * 0.30f, 0.20f);
                Reach(g + "_01", g + "_02", f + r * d * 0.22f, 0.09f);
            }
            // 頭：往左邊偏一點，下巴靠在地上
            for (int i = 0; i < 14; i++)
            {
                float y = Local("spine_03").y / k * (0.98f - i * 0.045f);
                Reach("head_01", "head_02", f - r * 0.22f, y); Aim("head_02", "head_05", f - r * 0.30f, -0.42f);
                Vector3 h = Local("head_02");
                if (Lowest(p => p.z > h.z + 0.05f * k && Mathf.Abs(p.x - h.x) < 0.55f * k && !Paw(p)) < 0.03f * k) break;
            }
            // 尾巴：一節一節垂到地上，往旁邊彎
            Reach("tail_01", "tail_02", -f + r * 0.10f, 0.50f); Reach("tail_02", "tail_03", -f + r * 0.35f, 0.34f); Reach("tail_03", "tail_04", -f + r * 0.75f, 0.24f); Reach("tail_04", "tail_05", -f * 0.7f + r, 0.18f);

            bodyPose = Local("spine_01"); bodyTurn = Quaternion.Inverse(root.rotation) * body.rotation;
            for (int i = 0; i < all.Length; i++) { pose[i] = all[i].localRotation; all[i].localRotation = keep[i]; }
            body.localPosition = keepAt;
        }

        Vector3 Local(string n) { return root.InverseTransformPoint(b[n].position); }

        /// <summary>兩隻前腳附近的點不算下巴</summary>
        bool Paw(Vector3 p)
        {
            foreach (var n in new[] { "frontLeg.L_04", "frontLeg.L_05", "frontLeg.R_04", "frontLeg.R_05" }) { Vector3 d = p - Local(n); d.y = 0f; if (d.magnitude < 0.34f * k) return true; }
            return false;
        }

        /// <summary>模型表面符合條件的點裡，最低的高度</summary>
        float Lowest(System.Func<Vector3, bool> want)
        {
            var m = new Mesh(); skin.BakeMesh(m, true); float y = 99f; var to = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            foreach (var v in m.vertices) { Vector3 p = to.MultiplyPoint3x4(v); if (p.y < y && want(p)) y = p.y; }
            Destroy(m);
            return y > 90f ? 0f : y;
        }

        /// <summary>轉骨頭，讓它的下一節往 dir 走（up = 往上斜多少）</summary>
        void Aim(string bone, string next, Vector3 dir, float up)
        {
            dir.y = 0f; dir = dir.normalized; dir.y = up;
            b[bone].rotation = Quaternion.FromToRotation(b[next].position - b[bone].position, root.TransformDirection(dir)) * b[bone].rotation;
        }

        /// <summary>轉骨頭，讓它的下一節往 dir 走，而且剛好在離地 y 的地方</summary>
        void Reach(string bone, string next, Vector3 dir, float y)
        {
            float len = Vector3.Distance(b[bone].position, b[next].position), dy = Mathf.Clamp(y * k - Local(bone).y, -len * 0.96f, len * 0.96f);
            Aim(bone, next, dir, dy / Mathf.Sqrt(Mathf.Max(1e-5f, len * len - dy * dy)));
        }

        void Roll(string bone, float angle) { b[bone].rotation = Quaternion.AngleAxis(-angle, root.forward) * b[bone].rotation; }
    }
}
