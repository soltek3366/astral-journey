using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 右手握武器：人物剛建立（還沒播動畫）時記下手掌的方向和手指的原始角度；
    /// 拿著武器時，每幀在動畫算完之後把手指彎起來，包住握把。沒拿武器時不作用。
    /// </summary>
    public class WeaponGrip : MonoBehaviour
    {
        // 手指、大拇指彎曲的角度（度）：近拍比較過，這組包得最緊
        const float Curl1 = 70f, Curl2 = 130f, ThumbCurl1 = 55f, ThumbCurl2 = 95f, ThumbDown = 50f;

        Transform hand, middle1, middle3, thumb1, thumb3;
        Quaternion rest1, rest3, restT1, restT3;
        Vector3 fingers, blade, palm;   // 手的骨頭座標裡的方向：手指、劍身（大拇指那一側）、手心
        float size;                     // 手腕到手指根部的長度（公尺）
        bool left;                      // 左手（拿弓）
        float palmAt, palmUp;           // 補了手指骨頭的手（第 7 批）：握把放在離手腕多遠、離手掌中線多高（公尺）；0 = 用原本的算法

        public Transform Hand { get { return hand; } }
        /// <summary>現在武器指的方向（握把 → 尖端，第 14 批跑步姿勢用）</summary>
        public Vector3 Blade { get { return hand.rotation * blade; } }
        /// <summary>手指、手心現在朝哪裡（說話的手勢用，第 19 批）</summary>
        public Vector3 Fingers { get { return hand.rotation * fingers; } }
        public Vector3 Palm { get { return hand.rotation * palm; } }
        public bool IsLeft { get { return left; } }
        /// <summary>這隻手原本沒有手指骨頭，是程式補的（第 7 批的新人物、舊斧師）</summary>
        public bool Mitten { get { return palmAt > 0f; } }

        /// <summary>這個人物右手（left = false）或左手的握法；沒有回傳 null</summary>
        public static WeaponGrip Of(Transform model, bool left)
        {
            foreach (var g in model.GetComponents<WeaponGrip>()) if (g.left == left) return g;
            return null;
        }

        /// <summary>記下右手（left = true 時是左手）的原始姿勢（要在播動畫之前呼叫）；手的骨頭不齊就不加，回傳 null</summary>
        public static WeaponGrip Capture(Transform model, bool left = false)
        {
            string side = left ? "LeftHand" : "RightHand";
            Transform hand = null, m1 = null, m3 = null, t1 = null, t3 = null;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith(side)) hand = t;
                else if (t.name.EndsWith(side + "Middle1")) m1 = t;
                else if (t.name.EndsWith(side + "Middle3")) m3 = t;
                else if (t.name.EndsWith(side + "Thumb1")) t1 = t;
                else if (t.name.EndsWith(side + "Thumb3")) t3 = t;
            }
            if (hand == null || hand.parent == null) return null;
            bool bare = m1 == null || m3 == null || t1 == null || t3 == null;   // 手沒有手指骨頭（斧師的模型，第 6 批）
            // 沒有手指：手指方向 = 前臂 → 手腕，手掌長度約前臂的 0.35 倍；原始姿勢兩手平舉、手心朝下，大拇指朝人物正面
            Vector3 f = bare ? (hand.position - hand.parent.position) * 0.35f : m1.position - hand.position;
            var hm = bare ? HandMesh.Measure(model, hand) : null;   // 第 7 批：量手掌的頂點，手指方向和長度才準（Q 版的手比較大）
            if (hm != null) f = hm.fingers;
            // 大拇指根部 → 大拇指尖 = 劍身方向（大拇指根部很靠近手腕，用手腕算的話站著時劍會插進身體）
            Vector3 b = Vector3.ProjectOnPlane(bare ? (hm != null ? hm.thumb : model.forward) : t3.position - t1.position, f).normalized;
            if (f.sqrMagnitude < 0.000001f || b.sqrMagnitude < 0.0001f) return null;
            var g = model.gameObject.AddComponent<WeaponGrip>();
            g.hand = hand;
            if (!bare) { g.middle1 = m1; g.middle3 = m3; g.thumb1 = t1; g.thumb3 = t3; }
            g.size = f.magnitude;
            Quaternion inv = Quaternion.Inverse(hand.rotation);
            g.fingers = inv * f.normalized;
            g.blade = inv * b;
            g.left = left;
            g.palm = Vector3.Cross(g.fingers, g.blade) * (left ? -1f : 1f);   // 大拇指朝上時手心的方向（左手跟右手相反）
            if (!bare)
            {
                g.rest1 = m1.localRotation; g.rest3 = m3.localRotation;
                g.restT1 = t1.localRotation; g.restT3 = t3.localRotation;
            }
            else if (hm != null)
            {
                hm.AddFingers(hand.rotation * g.palm, left, out g.middle1, out g.middle3);
                g.rest1 = g.rest3 = Quaternion.identity;
                g.palmAt = hm.reach * 0.42f;
                g.palmUp = hm.thick * 0.6f;
            }
            g.enabled = false;   // 拿武器時才作用
            return g;
        }

        /// <summary>把武器（劍身 = +y）放進手心並握住：gripY = 握把中間離底端多遠，gripR = 握把半徑（公尺）</summary>
        public void Hold(Transform weapon, float gripY, float gripR)
        {
            Vector3 up = hand.rotation * blade, f = hand.rotation * fingers, n = hand.rotation * palm;
            weapon.rotation = Quaternion.LookRotation(left ? -n : n, up);   // 劍刃（模型的 x 方向）朝手指那一側，砍下去才是用刃砍（左手的手心方向相反）
            weapon.position = hand.position + (palmAt > 0f ? f * palmAt + n * (palmUp + gripR) : f * (size * 0.85f) + n * (size * 0.05f + gripR)) - up * gripY;
            enabled = true;
            Pose();
        }

        /// <summary>放下武器：手指回到原本的樣子</summary>
        public void Release()
        {
            enabled = false;
            if (hand == null || middle1 == null) return;   // 沒有手指骨頭：不用還原
            middle1.localRotation = rest1; middle3.localRotation = rest3;
            if (thumb1 == null) return;   // 補的骨頭只有手指，沒有大拇指
            thumb1.localRotation = restT1; thumb3.localRotation = restT3;
        }

        void LateUpdate() { Pose(); }   // 動畫算完之後才彎手指

        public void Pose()
        {
            if (hand == null || middle1 == null) return;   // 沒有手指骨頭：不用彎
            Curl(middle1, middle3, rest1, rest3, Curl1, Curl2);
            if (thumb1 == null) return;
            Curl(thumb1, thumb3, Quaternion.AngleAxis(left ? ThumbDown : -ThumbDown, palm) * restT1, restT3, ThumbCurl1, ThumbCurl2);
        }

        // 繞著劍身的方向往手心彎；a 的父物件是手、b 的父物件是 a（左手鏡像，繞反方向彎）
        void Curl(Transform a, Transform b, Quaternion restA, Quaternion restB, float degA, float degB)
        {
            Vector3 axis = left ? blade : -blade;
            a.localRotation = Quaternion.AngleAxis(degA, axis) * restA;
            b.localRotation = Quaternion.Inverse(restA) * Quaternion.AngleAxis(degB, axis) * restA * restB;
        }
    }
}
