using UnityEngine;

namespace AstralJourney
{
    /// <summary>點擊地面時出現的收縮圈圈</summary>
    public class ClickMarker : MonoBehaviour
    {
        static ClickMarker instance;
        FxZone ring;
        float t = 1f;
        const float Duration = 0.45f;

        void Awake()
        {
            instance = this;
            ring = FxZone.Circle(transform, transform.position, 0.6f, new Color(1f, 0.92f, 0.45f), new Color(1f, 1f, 0.8f), 0.2f);
            ring.K = 1f;
            ring.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Show(Vector3 p)
        {
            if (instance == null) return;
            instance.transform.position = new Vector3(p.x, 0.03f, p.z);
            instance.t = 0f;
            instance.ring.gameObject.SetActive(true);
        }

        void Update()
        {
            if (t >= 1f) return;
            t += Time.deltaTime / Duration;
            float s = Mathf.Lerp(1.2f, 0.1f, t);
            ring.Size(s * 0.6f, 0f);
            ring.Alpha(1f - t * t);
            if (t >= 1f) ring.gameObject.SetActive(false);
        }
    }
}
