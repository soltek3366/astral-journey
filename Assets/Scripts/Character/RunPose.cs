using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 跑步姿勢（第 14 批）：原本的跑步動作身體太直、大頭往後仰、手甩得太高，看起來像往上仰。
    /// 動畫算完之後，只在跑步時把姿勢改成一般跑步的樣子：整個人往前傾、上半身再往前一點、臉看前方、
    /// 手肘彎約 90 度在身體兩側前後擺，前腳落在身體比較正下方的地方。腳步的節奏維持原本的動作。
    /// 右手拿著武器時，手臂往後、武器拖在身後（原本劍會在臉前面揮來揮去）。
    /// </summary>
    [DefaultExecutionOrder(-50)]   // 比武器、刀光、特效早，它們才會跟著新的姿勢
    public class RunPose : MonoBehaviour
    {
        const float Lean = 10f;             // 整個人（連腳）往前傾幾度
        const float Bend = 11f;             // 上半身再往前幾度（分給每一節脊椎）
        const float Face = 5f;              // 頭往前低幾度（原本是往後仰約 5 度）
        const float ArmMid = 14f;           // 上臂擺動的中間（正 = 手肘在身體後面）
        const float ArmSwing = 0.62f;       // 上臂擺動的幅度變成原本的幾倍（原本手肘會抬到肩膀那麼高）
        const float ArmMid0 = 24f;          // 原本動作擺動的中間
        const float Elbow = 92f;            // 手肘彎的角度
        const float CarryArm = 44f;         // 拿武器的手：上臂往後幾度
        const float CarryElbow = 24f;       // 拿武器的手：手肘彎幾度
        const float CarryDown = 16f;        // 武器往後指，尖端再往下幾度
        const float CarryOut = 16f;         // 武器往外張開幾度，才不會碰到腿和披風
        const float BlendTime = 0.15f;      // 開始跑、停下來的過渡（秒）

        MonsterAnim anim;
        WeaponGrip grip;                    // 右手的握法（拿著武器時 enabled）
        Transform hips, neck, head, headTop;
        readonly Transform[] arm = new Transform[2], fore = new Transform[2], hand = new Transform[2], toe = new Transform[2];
        readonly System.Collections.Generic.List<Transform> spine = new System.Collections.Generic.List<Transform>();   // 新人物三節、舊人物兩節
        Transform[] bones;                  // 會改到的骨頭
        Quaternion[] was, wrote;            // 動畫給的角度、改過的角度
        Vector3 hipsWas, hipsWrote;
        bool written;
        float w;

        // 敵人用（第 19 批）：走得比跑步動作慢的時候，步伐跟著變小，不會像慢動作、也不會在地上滑
        Transform[] legs;                   // 大腿、小腿、腳掌（左右）
        Quaternion[] legRest;               // 站直時的角度
        float size = 1f;                    // 身高是玩家的幾倍
        /// <summary>步伐多大：1 = 跟跑步動作一樣，0.6 = 六成</summary>
        public float Stride = 1f;

        /// <summary>現在用了多少跑步姿勢（0～1，測試用）</summary>
        public float Weight { get { return w; } }

        /// <summary>裝到 3D 人物上（玩家、人形的敵人）；size = 身高是玩家的幾倍。骨頭不齊的模型不裝，回傳 null</summary>
        public static RunPose Attach(Transform model, float size = 1f)
        {
            if (model == null) return null;
            var p = model.GetComponent<RunPose>();
            if (p != null) return p;
            p = model.gameObject.AddComponent<RunPose>();
            if (p.Find()) { p.size = size; return p; }
            Destroy(p);
            return null;
        }

        bool Find()
        {
            anim = GetComponent<MonsterAnim>();
            grip = WeaponGrip.Of(transform, false);
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                string n = t.name;
                if (n.EndsWith("Hips")) hips = t;
                else if (n.EndsWith("Spine") || n.EndsWith("Spine1") || n.EndsWith("Spine2")) spine.Add(t);
                else if (n.EndsWith("Neck")) neck = t;
                else if (n.EndsWith("Head")) head = t;
                else if (n.EndsWith("HeadTop_End")) headTop = t;
                else for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "Left" : "Right";
                    if (n.EndsWith(side + "Arm")) arm[i] = t;
                    else if (n.EndsWith(side + "ForeArm")) fore[i] = t;
                    else if (n.EndsWith(side + "Hand")) hand[i] = t;
                    else if (n.EndsWith(side + "ToeBase")) toe[i] = t;
                }
            }
            var all = new System.Collections.Generic.List<Transform>(spine) { hips, neck, head, arm[0], arm[1], fore[0], fore[1], hand[1] };
            if (spine.Count == 0 || all.Contains(null)) return false;
            var leg = new System.Collections.Generic.List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name.EndsWith("UpLeg") || t.name.EndsWith("LeftLeg") || t.name.EndsWith("RightLeg") || t.name.EndsWith("LeftFoot") || t.name.EndsWith("RightFoot")) leg.Add(t);
            legs = leg.ToArray();
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;   // 還沒播動畫：兩腳站直
            all.AddRange(legs);
            bones = all.ToArray();
            if (headTop == null) headTop = head;   // 舊人物沒有頭頂的骨頭：頭直接往回轉
            if (hand[0] == null || hand[1] == null || toe[0] == null || toe[1] == null) return false;
            was = new Quaternion[bones.Length];
            wrote = new Quaternion[bones.Length];
            return true;
        }

        void LateUpdate()   // 動畫算完之後
        {
            bool run = anim != null && anim.Looping("run");
            w = Mathf.MoveTowards(w, run ? 1f : 0f, Time.deltaTime / BlendTime);
            Apply(w);
        }

        /// <summary>往前倒的角度：v 往上 = 0，往角色前方倒 = 正</summary>
        float Pitch(Vector3 v) { return Mathf.Atan2(Vector3.Dot(v, transform.forward), v.y) * Mathf.Rad2Deg; }

        float LowestToe() { return Mathf.Min(toe[0].position.y, toe[1].position.y); }

        public void Apply(float weight)
        {
            // 這一幀動畫沒有重新擺骨頭（例如打擊停頓）：先還原，角度才不會越加越多
            if (written)
                for (int i = 0; i < bones.Length; i++)
                    if (IdlePose.Same(bones[i].localRotation, wrote[i])) bones[i].localRotation = was[i];
            if (written && hips.localPosition == hipsWrote) hips.localPosition = hipsWas;
            written = false;
            if (weight <= 0.001f) return;
            for (int i = 0; i < bones.Length; i++) was[i] = bones[i].localRotation;
            hipsWas = hips.localPosition;

            Vector3 side = transform.right;
            float a0 = Pitch(arm[0].position - fore[0].position), a1 = Pitch(arm[1].position - fore[1].position);
            float toe0 = LowestToe();
            float small = Mathf.Clamp01(1f - Stride) * weight;
            if (small > 0.001f) for (int i = 0; i < legs.Length; i++) legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, legRest[i], small);
            // 整個人繞骨盆往前傾：前腳自然收到身體下面。再補回高度，腳才不會踩進地裡或浮起來
            hips.rotation = Quaternion.AngleAxis(Lean * weight, side) * hips.rotation;
            hips.position += Vector3.up * Mathf.Clamp(toe0 - LowestToe(), (-0.07f - small * 0.5f) * size, (0.03f + small * 0.5f) * size);
            foreach (var b in spine) b.rotation = Quaternion.AngleAxis(Bend / spine.Count * weight, side) * b.rotation;
            // 頭：脖子轉一半、頭轉一半，臉看著前方
            float turn = (headTop != head ? Face - Pitch(headTop.position - head.position) : (Lean + Bend) * -0.55f) * weight;
            neck.rotation = Quaternion.AngleAxis(turn * 0.5f, side) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(turn * 0.5f, side) * head.rotation;
            Arm(0, a0, side, weight);
            if (grip != null && grip.enabled) Carry(a1, side, weight);
            else Arm(1, a1, side, weight);

            for (int i = 0; i < bones.Length; i++) wrote[i] = bones[i].localRotation;
            hipsWrote = hips.localPosition;
            written = true;
        }

        /// <summary>右手拿著武器跑：手臂往後伸，武器拖在身後，跟著腳步輕輕晃</summary>
        void Carry(float before, Vector3 side, float weight)
        {
            Transform a = arm[1], f = fore[1], h = hand[1];
            float bob = (before - ArmMid0) * 0.12f;
            Turn(a, a.position - f.position, Quaternion.AngleAxis(CarryArm + bob, side) * (Vector3.up - side * 0.16f), weight);
            Turn(f, f.position - h.position, Quaternion.AngleAxis(CarryArm + bob - CarryElbow, side) * (Vector3.up - side * 0.10f), weight);
            // 武器要指的方向：後面，尖端往下、往外一點
            Vector3 want = Quaternion.AngleAxis(-CarryOut, Vector3.up) * (Quaternion.AngleAxis(-CarryDown + bob, side) * -transform.forward);
            // 先沿著前臂的方向轉（前臂、手腕各一半，袖子才不會扭成一團），剩下的由手掌補
            Vector3 axis = (h.position - f.position).normalized;
            float twist = Vector3.SignedAngle(Vector3.ProjectOnPlane(grip.Blade, axis), Vector3.ProjectOnPlane(want, axis), axis);
            f.rotation = Quaternion.AngleAxis(twist * 0.5f * weight, axis) * f.rotation;
            h.rotation = Quaternion.AngleAxis(twist * 0.5f * weight, axis) * h.rotation;
            Turn(h, grip.Blade, want, weight);
        }

        /// <summary>轉骨頭 b，讓 now 這個方向變成 want</summary>
        static void Turn(Transform b, Vector3 now, Vector3 want, float weight)
        {
            b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, want), weight) * b.rotation;
        }

        void Arm(int i, float before, Vector3 side, float weight)
        {
            float want = ArmMid + (before - ArmMid0) * ArmSwing, now = Pitch(arm[i].position - fore[i].position);
            arm[i].rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(now, want) * weight, side) * arm[i].rotation;
            Vector3 up = arm[i].position - fore[i].position, low = hand[i].position - fore[i].position;
            Vector3 axis = Vector3.Cross(up, low);
            if (axis.sqrMagnitude < 1e-8f) return;
            float bend = 180f - Vector3.Angle(up, low);
            fore[i].rotation = Quaternion.AngleAxis((bend - Elbow) * 0.7f * weight, axis.normalized) * fore[i].rotation;
        }
    }
}
