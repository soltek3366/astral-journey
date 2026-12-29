using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 城鎮夜晚的燈光（疊加發光層）：路燈 = 點光源＋發光光暈（會輕微閃爍），窗戶 = 暖色光暈。
    /// TownBuilder 蓋零件時登記位置（順便記煙囪頂，給 AmbientFx 冒煙用），蓋完呼叫 Create。亮度跟著 DayCycle.Night。
    /// </summary>
    public class TownLights : MonoBehaviour
    {
        public static readonly List<Vector3> Lanterns = new List<Vector3>();
        public static readonly List<Vector3> Windows = new List<Vector3>();
        public static readonly List<Vector3> Chimneys = new List<Vector3>();

        class Glow
        {
            public Transform t;
            public SpriteRenderer sr;
            public Vector3 pos;
            public Color color;
            public float phase;
            public Light light;
        }
        readonly List<Glow> glows = new List<Glow>();

        public static void Clear() { Lanterns.Clear(); Windows.Clear(); Chimneys.Clear(); }

        /// <summary>TownBuilder 每蓋一個零件呼叫一次（只記路燈、窗戶、煙囪頂）</summary>
        public static void Register(string piece, GameObject go)
        {
            bool lantern = piece == "lantern", window = piece.Contains("window"), chimney = piece == "chimney-top";
            if (!lantern && !window && !chimney) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (lantern) Lanterns.Add(new Vector3(b.center.x, b.max.y - b.size.y * 0.22f, b.center.z));   // 燈罩的位置
            else if (window) Windows.Add(b.center);
            else Chimneys.Add(new Vector3(b.center.x, b.max.y, b.center.z));
        }

        public static void Create(Transform parent)
        {
            if (Lanterns.Count + Windows.Count == 0) return;
            var mat = AmbientFx.Mat(AmbientFx.SoftDot, true);
            if (mat == null) return;
            var tl = new GameObject("TownLights").AddComponent<TownLights>();
            tl.transform.SetParent(parent, false);
            var rng = new System.Random(77);
            foreach (var p in Lanterns) tl.Add(p, 2.4f, new Color(1f, 0.82f, 0.5f), mat, true, rng);
            foreach (var p in Windows) tl.Add(p, 1.3f, new Color(1f, 0.72f, 0.38f), mat, false, rng);
            Debug.Log("[Town] 夜晚燈光：路燈 " + Lanterns.Count + "、窗戶 " + Windows.Count + "、煙囪 " + Chimneys.Count);
        }

        void Add(Vector3 pos, float size, Color color, Material mat, bool lamp, System.Random rng)
        {
            var go = new GameObject(lamp ? "LampGlow" : "WindowGlow");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AmbientFx.SoftDotSprite;
            sr.sharedMaterial = mat;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            var g = new Glow { t = go.transform, sr = sr, pos = pos, color = color, phase = (float)rng.NextDouble() * 10f };
            if (lamp)
            {
                var l = new GameObject("LampLight").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = pos;
                l.type = LightType.Point;
                l.range = 11f;
                l.color = new Color(1f, 0.78f, 0.48f);
                l.shadows = LightShadows.None;
                g.light = l;
            }
            glows.Add(g);
            Apply(g, 0f, null);
        }

        void LateUpdate()
        {
            float n = DayCycle.Night;
            var cam = Camera.main;
            foreach (var g in glows) Apply(g, n, cam);
        }

        static void Apply(Glow g, float n, Camera cam)
        {
            bool on = n > 0.01f;
            g.sr.enabled = on;
            if (g.light != null)
            {
                g.light.enabled = on;
                g.light.intensity = 2.4f * n;
            }
            if (!on || cam == null) return;
            float flicker = 1f + Mathf.Sin(Time.time * 7f + g.phase) * (g.light != null ? 0.06f : 0.02f);
            var c = g.color;
            c.a = n * flicker;
            g.sr.color = c;
            g.t.SetPositionAndRotation(g.pos - cam.transform.forward * 0.6f, cam.transform.rotation);   // 往鏡頭靠一點，不會被牆切掉一半
        }
    }
}
