using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 魔法特效：把 Resources/Magic 裡的元素圖（Fire_01～Wind_05）當成面向鏡頭的看板，依序播放。
    /// 可以從 A 飛到 B（火球、風刃會轉向飛行方向）、慢慢放大、最後淡出；疊加模式用在雷電的光。
    /// 找不到圖時改用原本的簡易光柱，不會出錯。
    /// </summary>
    public class SpellVfx : MonoBehaviour
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Shader shader;
        static Material alphaMat, addMat;

        /// <summary>所有魔法特效的整體大小（一般鏡頭距離下看得清楚）</summary>
        public const float SizeScale = 1.4f;

        Sprite[] frames;
        SpriteRenderer sr;
        Vector3 from, to;
        float life, t, size0, size1, artAngle;
        bool align;
        Color color;

        /// <summary>讀一張特效圖（例如 "Fire_04"）。圖的寬度 = 1 公尺，中心當原點。</summary>
        public static Sprite Frame(string name)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("Magic/" + name);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width) : null;
            if (s == null) Debug.LogWarning("[Magic] 找不到特效圖 Magic/" + name);
            cache[name] = s;
            return s;
        }

        /// <summary>讀得到幾張（測試用）</summary>
        public static int LoadedCount(string[] names)
        {
            int n = 0;
            foreach (var x in names) if (Frame(x) != null) n++;
            return n;
        }

        static Material Mat(bool additive)
        {
            if (shader == null) shader = Resources.Load<Shader>("MagicVfx");
            if (shader == null || !shader.isSupported) return null;   // 沒有就用 SpriteRenderer 預設的半透明材質
            if (additive && addMat == null)
            {
                addMat = new Material(shader) { name = "MagicAdditive" };
                addMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            }
            if (!additive && alphaMat == null)
            {
                alphaMat = new Material(shader) { name = "MagicAlpha" };
                alphaMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            return additive ? addMat : alphaMat;
        }

        /// <summary>
        /// 播一段特效。names：依序播放的圖；from → to：位置（一樣 = 不移動）；life：總秒數；
        /// size0 → size1：寬度（公尺）；additive：疊加發光；artAngle：要轉向飛行方向時，填圖本身朝向的角度（度）。
        /// </summary>
        public static SpellVfx Play(string[] names, Vector3 from, Vector3 to, float life, float size0, float size1, Color color, bool additive, float artAngle = float.NaN)
        {
            var list = new List<Sprite>();
            foreach (var n in names) { var s = Frame(n); if (s != null) list.Add(s); }
            if (list.Count == 0) { Effect.Pulse(to, color, size1, life, false); return null; }

            var go = new GameObject("Spell " + names[0]);
            var v = go.AddComponent<SpellVfx>();
            v.frames = list.ToArray();
            v.from = from;
            v.to = to;
            v.life = Mathf.Max(0.05f, life);
            v.size0 = size0 * SizeScale;
            v.size1 = size1 * SizeScale;
            v.color = color;
            v.align = !float.IsNaN(artAngle);
            v.artAngle = v.align ? artAngle : 0f;
            v.sr = go.AddComponent<SpriteRenderer>();
            v.sr.sprite = v.frames[0];
            v.sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.sr.receiveShadows = false;
            var m = Mat(additive);
            if (m != null) v.sr.sharedMaterial = m;
            v.Apply();
            return v;
        }

        /// <summary>delay 秒後執行（火球飛到時才算傷害）</summary>
        public static void After(float delay, System.Action action)
        {
            var d = new GameObject("SpellTimer").AddComponent<SpellTimer>();
            d.left = delay;
            d.action = action;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            Apply();
        }

        void Apply()
        {
            float k = Mathf.Clamp01(t / life);
            var cam = Camera.main;
            Vector3 pos = Vector3.Lerp(from, to, k);
            Quaternion rot = Quaternion.identity;
            if (cam != null)
            {
                rot = cam.transform.rotation;
                pos -= cam.transform.forward * 0.6f;   // 稍微往鏡頭靠，蓋在怪物圖片前面
                if (align)
                {
                    // 飛行方向投到畫面上的角度，減掉圖本身的角度
                    Vector3 d = cam.transform.InverseTransformDirection(to - from);
                    rot *= Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - artAngle);
                }
            }
            transform.SetPositionAndRotation(pos, rot);
            transform.localScale = Vector3.one * Mathf.Lerp(size0, size1, k);
            sr.sprite = frames[Mathf.Min(frames.Length - 1, (int)(k * frames.Length))];
            var c = color;
            c.a *= k < 0.08f ? k / 0.08f : 1f - Mathf.Clamp01((k - 0.7f) / 0.3f);   // 開頭淡入、最後 30% 淡出
            sr.color = c;
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>倒數計時後執行一次（換地圖時跟著場景一起清掉）</summary>
    public class SpellTimer : MonoBehaviour
    {
        public float left;
        public System.Action action;

        void Update()
        {
            left -= Time.deltaTime;
            if (left > 0f) return;
            Destroy(gameObject);
            action?.Invoke();
        }
    }
}
