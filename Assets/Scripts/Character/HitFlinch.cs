using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 被打到的反應（第 17 批）：腳站在原地，上半身往被打的方向折過去，頭慢半拍甩過去，再彈回來。
    /// 直接加在動畫上面，站著、跑步、揮刀的時候被打都可以用，不會中斷動作，也不會移動位置。
    /// </summary>
    [DefaultExecutionOrder(-45)]   // 動畫、貼地、跑步姿勢之後，武器和特效之前
    public class HitFlinch : MonoBehaviour
    {
        class Bend
        {
            public Transform bone;
            public float body, head;             // 跟身體、頭的彈簧各轉多少
            public Quaternion plain, posed;      // 加之前、加之後的角度（遊戲停頓時動畫不會更新，不能重複加）
            public bool used;
        }

        readonly List<Bend> bends = new List<Bend>();
        Vector3 body, bodyV, head, headV;        // 旋轉軸 × 角度（世界座標）

        /// <summary>現在身體折了幾度（測試用）</summary>
        public float Angle { get { return body.magnitude; } }

        public static void Attach(Transform model)
        {
            var f = model.gameObject.AddComponent<HitFlinch>();
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                string n = t.name;
                int k = n.LastIndexOf(':');
                if (k >= 0) n = n.Substring(k + 1);
                if (n == "Spine" || n == "Spine1" || n == "Spine2" || n == "Spine01" || n == "Spine02") f.bends.Add(new Bend { bone = t, body = 0.34f });
                else if (n == "Neck" || n == "neck") f.bends.Add(new Bend { bone = t, head = 0.45f });
                else if (n == "Head") f.bends.Add(new Bend { bone = t, head = 0.55f });
            }
            if (f.bends.Count == 0) Destroy(f);
        }

        /// <summary>dir = 被打飛的方向；power 1 = 重擊、0.6 = 普通</summary>
        public void Hit(Vector3 dir, float power)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Vector3 axis = Vector3.Cross(Vector3.up, dir.normalized);
            bodyV = Vector3.ClampMagnitude(bodyV + axis * 900f * power, 1000f);
            headV = Vector3.ClampMagnitude(headV - axis * 420f * power, 700f);   // 頭先留在原地，再甩過去
        }

        static void Step(ref Vector3 x, ref Vector3 v, Vector3 to, float hz, float damp, float dt)
        {
            float w = 2f * Mathf.PI * hz;
            for (int i = 0; i < 3; i++) { v += (w * w * (to - x) - 2f * damp * w * v) * dt / 3f; x += v * dt / 3f; }
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt > 0f)
            {
                Step(ref body, ref bodyV, Vector3.zero, 3.2f, 0.42f, dt);
                Step(ref head, ref headV, body * 0.55f, 4.2f, 0.34f, dt);
            }
            bool still = body.sqrMagnitude < 0.01f && head.sqrMagnitude < 0.01f;
            foreach (var b in bends)
            {
                if (b.bone == null) continue;
                if (b.used && IdlePose.Same(b.bone.localRotation, b.posed)) b.bone.localRotation = b.plain;
                b.used = false;
                if (still) continue;
                Vector3 r = body * b.body + head * b.head;
                b.plain = b.bone.localRotation;
                b.bone.rotation = Quaternion.AngleAxis(r.magnitude, r.sqrMagnitude > 0f ? r.normalized : Vector3.up) * b.bone.rotation;
                b.posed = b.bone.localRotation;
                b.used = true;
            }
        }
    }
}
