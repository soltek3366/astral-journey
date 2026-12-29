using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 怪物出手前的預兆：腳下亮起能量陣，中間的亮圈慢慢長大，長到邊上的瞬間就是出手（第 17 批：不再是紅色圓盤）。
    /// 站在圈外或在那一刻翻滾就不會被打到。跟著怪物移動，怪物不見時自己消失。
    /// </summary>
    public class AttackWarn : MonoBehaviour
    {
        /// <summary>現在亮著的紅圈（電腦控制的夥伴會躲，第 31 批）</summary>
        public static readonly System.Collections.Generic.List<AttackWarn> All = new System.Collections.Generic.List<AttackWarn>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Transform owner;
        FxZone zone;
        Color core;
        bool big, done;
        float total, t, radius;
        public float Radius { get { return radius; } }
        public float Left { get { return total - t; } }
        public float Shown { get { return t; } }

        public static AttackWarn Show(Transform owner, float radius, float time)
        {
            var go = new GameObject("AttackWarn");
            var w = go.AddComponent<AttackWarn>();
            w.owner = owner;
            w.radius = radius;
            w.total = Mathf.Max(0.05f, time);
            var m = owner.GetComponent<Monster>();
            w.core = PowerFx.Of(owner);
            w.big = m == null || m.boss != null;
            go.transform.position = new Vector3(owner.position.x, 0.04f, owner.position.z);
            w.zone = FxZone.Circle(go.transform, owner.position, radius, PowerFx.Danger, w.core);
            if (m != null) PowerFx.Charge(owner, w.core, w.total, Mathf.Clamp(m.Height, 1f, 4.5f));
            w.LateUpdate();
            return w;
        }

        void LateUpdate()
        {
            if (owner == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / total);
            transform.position = new Vector3(owner.position.x, 0.04f, owner.position.z);   // 飛行怪也畫在地面
            zone.K = k;
            if (!done && t >= total)
            {
                done = true;
                if (big) PowerFx.Slam(owner.position, radius, core);
                else { var z = FxZone.Circle(null, owner.position, radius, PowerFx.Danger, core, 0.5f); z.K = 1f; z.Fade(0.25f, true); }
            }
            if (t >= total + 0.08f) Destroy(gameObject);
        }
    }
}
