using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 待機的呼吸（第 21 批）：動作檔只負責站穩，會動的部分在這裡算——吸氣時胸口慢慢挺起來、肩膀微微抬、手跟著晃一點點，
    /// 頭偶爾慢慢看向旁邊。全部都是慢慢加速、慢慢停的曲線，腳完全不動。每個人的節奏不一樣，站在一起才不會同步。
    /// </summary>
    [DefaultExecutionOrder(-55)]   // 動畫、貼地之後，跑步、說話、被打的姿勢之前
    public class IdlePose : MonoBehaviour
    {
        const float Chest = 1.6f, Shoulder = 1.5f, Arm = 1.4f, Glance = 7f;   // 各轉幾度

        MonsterAnim anim;
        readonly List<Transform> spine = new List<Transform>();
        readonly Transform[] shoulder = new Transform[2], arm = new Transform[2];
        Transform neck, head;
        Transform[] bones;
        Quaternion[] was, wrote;
        bool written;
        float w, t, period, seed;

        public static void Attach(Transform model)
        {
            var p = model.gameObject.AddComponent<IdlePose>();
            if (!p.Find()) Destroy(p);
        }

        bool Find()
        {
            anim = GetComponent<MonsterAnim>();
            foreach (var x in GetComponentsInChildren<Transform>())
            {
                string n = x.name;
                int k = n.LastIndexOf(':');
                if (k >= 0) n = n.Substring(k + 1);
                if (n == "Spine" || n == "Spine1" || n == "Spine2" || n == "Spine01" || n == "Spine02") spine.Add(x);
                else if (n == "Neck" || n == "neck") neck = x;
                else if (n == "Head") head = x;
                else if (n == "LeftShoulder") shoulder[0] = x;
                else if (n == "RightShoulder") shoulder[1] = x;
                else if (n == "LeftArm") arm[0] = x;
                else if (n == "RightArm") arm[1] = x;
            }
            var l = new List<Transform>(spine) { neck, head, shoulder[0], shoulder[1], arm[0], arm[1] };
            l.RemoveAll(x => x == null);
            if (anim == null || spine.Count == 0 || head == null) return false;
            bones = l.ToArray();
            was = new Quaternion[bones.Length]; wrote = new Quaternion[bones.Length];
            period = Random.Range(3.3f, 4.1f); seed = Random.Range(0f, 50f); t = Random.Range(0f, 4f);
            return true;
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;   // 打擊停頓：姿勢停在原地
            t += Time.deltaTime;
            w = Mathf.MoveTowards(w, anim.Looping("idle") ? 1f : 0f, Time.deltaTime / (anim.Looping("idle") ? 0.6f : 0.15f));
            // 這一幀動畫沒有重新擺骨頭：先還原，角度才不會越加越多
            if (written) for (int i = 0; i < bones.Length; i++) if (Same(bones[i].localRotation, wrote[i])) bones[i].localRotation = was[i];
            written = false;
            if (w <= 0.001f) return;
            for (int i = 0; i < bones.Length; i++) was[i] = bones[i].localRotation;

            float k = Mathf.SmoothStep(0f, 1f, w), a = t / period * Mathf.PI * 2f;
            float breath = Mathf.Sin(a) * k, late = Mathf.Sin(a - 0.7f) * k, sway = Mathf.Sin(a * 0.47f + seed) * k;   // late：手和頭慢一點才跟上
            float look = (Mathf.PerlinNoise(seed, t * 0.16f) - 0.5f) * 2f * Glance * k;
            foreach (var b in spine) Twist(b, -Chest * breath / spine.Count, 0f, 0.7f * sway / spine.Count);
            if (neck != null) Twist(neck, 0.5f * late, look * 0.45f, 0f);
            Twist(head, 0.6f * late, look * 0.55f, -0.9f * sway);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                if (shoulder[i] != null) Twist(shoulder[i], 0f, 0f, -side * Shoulder * breath);
                if (arm[i] != null) Twist(arm[i], 0.6f * late, 0f, -side * Arm * late);
            }
            for (int i = 0; i < bones.Length; i++) wrote[i] = bones[i].localRotation;
            written = true;
        }

        /// <summary>要完全一樣才算（Unity 的 == 差 0.1 度也算一樣，呼吸的角度很小，會被誤認成沒有更新而跳一下）</summary>
        public static bool Same(Quaternion a, Quaternion b) { return a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; }

        /// <summary>x = 往前低頭、y = 往右轉、z = 往右倒（度）</summary>
        void Twist(Transform b, float x, float y, float z)
        {
            b.rotation = Quaternion.AngleAxis(y, transform.up) * Quaternion.AngleAxis(x, transform.right) * Quaternion.AngleAxis(-z, transform.forward) * b.rotation;
        }
    }
}
