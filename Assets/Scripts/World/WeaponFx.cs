using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 專屬武器的特效（第 33 批）：每一把都有自己的主題，一直纏在武器上跟著動；揮劍、放招式的時候變強，
    /// 打中敵人會跳到牠身上。全部畫在同一張網格裡（WeaponFx.shader），一把武器只多畫一次。
    /// </summary>
    public class WeaponFx : MonoBehaviour
    {
        const float Bolt = 0f, Band = 1f, Fire = 2f, Star = 3f, Soft = 4f, Dial = 5f, Moon = 6f, Galaxy = 7f;
        struct Mote { public Vector3 at, go; public float t, life, size; public Color col; }
        struct Jump { public Vector3 to; public float t; public int seed; }

        static Shader shader; static Material mat;
        PlayerController me; Transform weapon; string id; float len, side = 1f;
        Mesh mesh; MeshRenderer show; Light glow;
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector4> u = new List<Vector4>(); readonly List<int> tri = new List<int>();
        readonly List<Mote> motes = new List<Mote>(); readonly List<Jump> jumps = new List<Jump>();
        readonly Vector3[] path = new Vector3[40];
        float power = 0.75f, spawn, lastHit; Vector3 eye, root, up, a, b;

        /// <summary>現在的武器要不要特效：不是專屬武器就拿掉</summary>
        public static void Set(PlayerController p, Transform weapon, string id)
        {
            if (p.weaponFx != null) { Destroy(p.weaponFx.gameObject); p.weaponFx = null; }
            if (weapon == null || HeroWeapons.Get(id) == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            if (shader == null) shader = Resources.Load<Shader>("WeaponFx");
            if (shader == null || !shader.isSupported) return;
            if (mat == null) mat = new Material(shader);
            var o = new GameObject("WeaponFx").AddComponent<WeaponFx>();
            o.me = p; o.weapon = weapon; o.id = id; o.len = CharacterModels.WeaponLength(id);
            // 有的模型上下顛倒：離手比較遠的那一頭才是劍尖、杖頭
            Vector3 hand = weapon.parent != null ? weapon.parent.position : weapon.position;
            o.side = (weapon.position + weapon.up * o.len - hand).sqrMagnitude >= (weapon.position - hand).sqrMagnitude ? 1f : -1f;
            o.mesh = new Mesh { name = "WeaponFx" }; o.mesh.MarkDynamic();
            o.gameObject.AddComponent<MeshFilter>().sharedMesh = o.mesh;
            o.show = o.gameObject.AddComponent<MeshRenderer>(); o.show.sharedMaterial = mat; o.show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.show.receiveShadows = false;
            if (HeroWeapons.Get(id).quality >= 3)
            {
                o.glow = new GameObject("Glow").AddComponent<Light>(); o.glow.transform.SetParent(o.transform, false);
                o.glow.type = LightType.Point; o.glow.range = 2.6f; o.glow.shadows = LightShadows.None; o.glow.color = Main(id); o.glow.intensity = 0f;
            }
            p.weaponFx = o;
        }

        /// <summary>這把武器特效的主色</summary>
        public static Color Main(string id)
        {
            switch (id)
            {
                case "al_sword_1": return new Color(0.62f, 0.84f, 1f);
                case "al_sword_2": return new Color(0.30f, 1f, 0.82f);
                case "al_sword_3": return new Color(1f, 0.42f, 0.10f);
                case "al_sword_4": return new Color(0.62f, 0.34f, 1f);
                case "al_sword_5": return new Color(1f, 0.82f, 0.36f);
                case "li_staff_1": return new Color(0.66f, 1f, 0.58f);
                case "li_staff_2": return new Color(0.34f, 0.66f, 1f);
                case "li_staff_3": return new Color(1f, 0.56f, 0.92f);
                case "li_staff_4": return new Color(1f, 0.74f, 0.28f);
                case "li_staff_5": return new Color(0.56f, 0.50f, 1f);
            }
            return Color.white;
        }

        /// <summary>揮劍的刀光也用武器的顏色</summary>
        public static bool Tone(string id, out BladeTone tone)
        {
            Color m = Main(id); tone = new BladeTone(Color.Lerp(m, Color.white, 0.82f), m, new Color(m.r * 0.32f, m.g * 0.28f, m.b * 0.45f));
            return id == "al_sword_2" || id == "al_sword_3" || id == "al_sword_4" || id == "al_sword_5";
        }

        /// <summary>打中敵人：雷電、火花跳到牠身上</summary>
        public void Struck(Monster m)
        {
            if (m == null || Time.time - lastHit < 0.09f) return;
            lastHit = Time.time;
            Vector3 at = m.transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f);
            if (Thunder) for (int i = 0; i < 2; i++) jumps.Add(new Jump { to = at + Random.insideUnitSphere * 0.35f, t = 0f, seed = Random.Range(0, 9999) });
            int n = id.EndsWith("_1") ? 5 : 9;
            for (int i = 0; i < n; i++) Add(at + Random.insideUnitSphere * 0.25f, Random.onUnitSphere * Random.Range(1.2f, 3.4f) + Vector3.up, Random.Range(0.25f, 0.5f), Random.Range(0.10f, 0.24f), Main(id));
        }

        bool Thunder { get { return id == "al_sword_4" || id == "al_sword_5" || id == "li_staff_5"; } }
        void Add(Vector3 at, Vector3 go, float life, float size, Color col) { if (motes.Count < 60) motes.Add(new Mote { at = at, go = go, life = life, size = size, col = col }); }

        void LateUpdate()
        {
            if (weapon == null || me == null) { Destroy(gameObject); return; }
            var cam = Camera.main;
            show.enabled = weapon.gameObject.activeInHierarchy && cam != null;
            if (glow != null) glow.enabled = show.enabled;
            if (!show.enabled) return;
            float dt = Time.deltaTime, T = Time.time;
            power = Mathf.MoveTowards(power, me.Swinging ? 1.35f : 0.8f, dt * (me.Swinging ? 6f : 1.4f));
            eye = cam.transform.position; up = weapon.up * side; root = side > 0f ? weapon.position : weapon.position + weapon.up * len;
            a = Vector3.Cross(up, Mathf.Abs(up.y) > 0.95f ? Vector3.right : Vector3.up).normalized; b = Vector3.Cross(up, a);
            v.Clear(); c.Clear(); u.Clear(); tri.Clear();
            Draw(T, dt);
            Motes(dt); Jumps(dt);
            mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(tri, 0);
            if (glow != null) { glow.transform.position = P(0.75f); glow.intensity = (Thunder ? 0.7f + 0.8f * Mathf.PerlinNoise(T * 14f, 3f) : 1.0f + 0.2f * Mathf.Sin(T * 7f)) * power; }
        }

        // ───────────────────────── 每一把的樣子 ─────────────────────────

        void Draw(float T, float dt)
        {
            Color m = Main(id);
            switch (id)
            {
                case "al_sword_1":      // 星光從護手流到劍尖
                {
                    float k = Mathf.Repeat(T * 0.55f, 1.35f); Vector3 at = P(Mathf.Lerp(0.26f, 1f, Mathf.Clamp01(k)));
                    float on = k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.6f + 0.4f : Mathf.Clamp01(1f - (k - 1f) * 5f);
                    for (int i = 0; i < 10; i++) path[i] = P(Mathf.Lerp(0.26f, 1f, Mathf.Clamp01(k - (9 - i) * 0.035f)));
                    Strip(10, 0.07f, 0.13f, Band, m, 0f, on * 1.3f);
                    for (int i = 0; i < 2; i++) Helix(0.20f, 1.04f, 1.3f, 0.17f, T * 150f + i * 180f, 0.065f, Band, m, 0.95f);
                    Quad(at, 0.42f, T * 80f, Star, m, on * 1.2f); Quad(P(0.65f), 0.85f, 0f, Soft, m, 0.34f);
                    Drip(dt, 8f, 0.3f, 1f, 0.12f, new Vector3(0f, 0.45f, 0f), 0.8f, 0.14f, m);
                    break;
                }
                case "al_sword_2":      // 三條風繞著劍往上捲
                    for (int i = 0; i < 3; i++) Helix(0.16f + i * 0.05f, 1.08f, 1.5f + i * 0.25f, 0.17f + 0.05f * i, T * (330f + 50f * i) + i * 120f, 0.085f, Band, i == 1 ? Color.Lerp(m, Color.white, 0.35f) : m, 0.75f);
                    Quad(P(0.7f), 0.8f, 0f, Soft, m, 0.30f);
                    Drip(dt, 9f, 0.4f, 1.05f, 0.2f, up * 0.9f + Vector3.up * 0.2f, 0.5f, 0.09f, Color.Lerp(m, Color.white, 0.3f));
                    break;
                case "al_sword_3":      // 火焰包住整個劍身
                    Sheath(0.22f, 1.32f, 0.34f, -0.05f, m, 1f, 1.7f); Sheath(0.22f, 1.18f, 0.24f, 0.07f, new Color(1f, 0.62f, 0.18f), 0.55f, 5.3f);
                    Helix(0.24f, 1.05f, 1.6f, 0.20f, T * 260f, 0.09f, Band, new Color(1f, 0.55f, 0.16f), 0.85f);
                    Quad(P(0.7f), 1.15f, 0f, Soft, m, 0.38f);
                    Drip(dt, 20f, 0.35f, 1.1f, 0.12f, new Vector3(0f, 1.5f, 0f), 0.6f, 0.10f, new Color(1f, 0.60f, 0.20f));
                    break;
                case "al_sword_4":      // 紫色雷電環繞，劍尖一彎月影
                    Sheath(0.20f, 1.22f, 0.24f, -0.05f, new Color(0.30f, 0.12f, 0.75f), 0.55f, 2.2f);
                    for (int i = 0; i < 3; i++) Storm(0.20f, 1.06f, 1.3f + i * 0.3f, 0.17f + 0.04f * i, T * 200f + i * 120f, 0.060f, i == 2 ? new Color(0.86f, 0.70f, 1f) : m, i, 1f);
                    Forks(3, 0.42f, m);
                    Quad(P(1.0f) + (a * Mathf.Cos(T * 1.8f) + b * Mathf.Sin(T * 1.8f)) * 0.26f, 0.26f, Mathf.Sin(T) * 25f, Moon, new Color(0.62f, 0.44f, 1f), 0.75f); Quad(P(0.7f), 1.15f, 0f, Soft, m, 0.36f);
                    Drip(dt, 10f, 0.3f, 1f, 0.15f, new Vector3(0f, 0.3f, 0f), 0.4f, 0.11f, new Color(0.84f, 0.66f, 1f));
                    break;
                case "al_sword_5":      // 金白雷電、三圈星環
                    Sheath(0.20f, 1.28f, 0.28f, -0.08f, new Color(1f, 0.70f, 0.24f), 0.32f, 3.1f);
                    for (int i = 0; i < 3; i++) Storm(0.20f, 1.05f, 1.2f + i * 0.3f, 0.19f + 0.04f * i, -T * 180f + i * 120f, 0.052f, i == 0 ? new Color(0.50f, 0.80f, 1f) : new Color(1f, 0.70f, 0.20f), i, 0.80f);
                    Forks(2, 0.40f, new Color(0.80f, 0.92f, 1f));
                    for (int i = 0; i < 3; i++) Ring(P(0.42f + 0.25f * i), up, a, b, 0.30f - 0.055f * i, 0.055f, T * (70f + 40f * i) * (i == 1 ? -1f : 1f), 14f, new Color(1f, 0.72f, 0.24f), 0.62f, i);
                    Orbit(5, 0.62f, 0.38f, T * 130f, 0.22f, 0.26f, new Color(1f, 0.80f, 0.40f), 0.75f);
                    Quad(P(1.02f), 0.42f, T * 25f, Star, new Color(1f, 0.84f, 0.50f), 0.8f); Quad(P(0.7f), 1.4f, 0f, Soft, m, 0.20f);
                    Drip(dt, 11f, 0.3f, 1.05f, 0.2f, new Vector3(0f, 0.7f, 0f), 0.8f, 0.10f, new Color(1f, 0.90f, 0.60f));
                    break;

                case "li_staff_1":      // 兩隻螢火繞著杖頭
                    Orbit(3, 0.86f, 0.38f, T * 120f, 0.30f, 0.42f, m, 1.15f); Quad(P(0.86f), 1.1f, 0f, Soft, m, 0.46f + 0.10f * Mathf.Sin(T * 2.4f));
                    Drip(dt, 8f, 0.75f, 1f, 0.24f, new Vector3(0f, 0.5f, 0f), 0.9f, 0.16f, m);
                    break;
                case "li_staff_2":      // 彎月繞著杖頭轉，水帶環繞
                {
                    float w = T * 1.5f; Vector3 h = P(0.87f), f = h + (a * Mathf.Cos(w) + b * Mathf.Sin(w)) * 0.36f + up * 0.05f;
                    for (int i = 0; i < 2; i++) Helix(0.42f, 1.12f, 1.5f, 0.32f + 0.06f * i, -T * 190f + i * 180f, 0.115f, Band, i == 0 ? m : new Color(0.50f, 0.86f, 1f), 1.25f);
                    Quad(f + (f - h) * 0.45f, 0.36f, Mathf.Sin(T) * 25f, Moon, new Color(0.52f, 0.76f, 1f), 0.95f); Quad(h, 1.35f, 0f, Soft, m, 0.52f);
                    Drip(dt, 8f, 0.7f, 1f, 0.18f, new Vector3(0f, -0.25f, 0f), 0.7f, 0.10f, new Color(0.66f, 0.90f, 1f));
                    break;
                }
                case "li_staff_3":      // 五顆星拖著尾巴繞行
                    Orbit(5, 0.86f, 0.46f, T * 170f, 0.32f, 0.44f, m, 1.2f); Orbit(3, 0.80f, 0.28f, -T * 210f, -0.35f, 0.28f, new Color(1f, 0.84f, 0.56f), 1f);
                    Quad(P(0.86f), 1.4f, 0f, Soft, m, 0.50f);
                    Drip(dt, 9f, 0.7f, 1f, 0.24f, new Vector3(0f, 0.35f, 0f), 0.7f, 0.13f, new Color(1f, 0.78f, 0.95f));
                    break;
                case "li_staff_4":      // 時之環一格一格轉
                {
                    Vector3 h = P(0.86f); float tick = (Mathf.Floor(T * 2f) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Repeat(T * 2f, 1f) * 3f))) * 30f;
                    Vector3 n1 = Quaternion.AngleAxis(38f, a) * up, n2 = Quaternion.AngleAxis(-52f, b) * up;
                    Ring(h, n1, Vector3.Cross(n1, b).normalized, Vector3.Cross(n1, Vector3.Cross(n1, b)).normalized, 0.56f, 0.15f, tick, 24f, m, 1.6f, 1);
                    Ring(h, n2, Vector3.Cross(n2, a).normalized, Vector3.Cross(n2, Vector3.Cross(n2, a)).normalized, 0.42f, 0.12f, -tick * 0.5f, 24f, new Color(1f, 0.84f, 0.46f), 1.5f, 4);
                    for (int i = 0; i < 2; i++) Helix(0.25f, 0.98f, 1.5f, 0.20f, T * 120f + i * 180f, 0.075f, Band, m, 1.0f);
                    Quad(h, 0.42f, T * 20f, Star, new Color(1f, 0.88f, 0.56f), 0.9f); Quad(h, 1.45f, 0f, Soft, m, 0.50f);
                    Drip(dt, 9f, 0.6f, 1f, 0.22f, new Vector3(0f, 0.6f, 0f), 0.8f, 0.11f, new Color(1f, 0.84f, 0.46f));
                    break;
                }
                case "li_staff_5":      // 銀河繞著杖頭轉，藍白雷電
                {
                    Vector3 h = P(0.86f), n = (Quaternion.AngleAxis(20f, a) * up + (eye - h).normalized * 0.9f).normalized, x = Vector3.Cross(n, b).normalized, y = Vector3.Cross(n, x).normalized;
                    Plane(h, x, y, 1.45f, Galaxy, new Color(0.56f, 0.34f, 1f), 1.15f);
                    for (int i = 0; i < 2; i++) Storm(0.36f, 1.08f, 1.4f, 0.28f + 0.07f * i, T * 200f + i * 180f, 0.070f, i == 0 ? new Color(0.40f, 0.76f, 1f) : m, i, 1.2f);
                    Forks(3, 0.55f, new Color(0.50f, 0.82f, 1f));
                    Orbit(4, 0.86f, 0.62f, T * 95f, 0.18f, 0.36f, new Color(0.84f, 0.92f, 1f), 0.95f); Quad(h, 1.4f, 0f, Soft, m, 0.42f);
                    Drip(dt, 13f, 0.7f, 1f, 0.35f, new Vector3(0f, 0.3f, 0f), 0.9f, 0.13f, new Color(0.80f, 0.86f, 1f));
                    break;
                }
            }
        }

        // ───────────────────────── 畫法 ─────────────────────────

        Vector3 P(float k) { return root + up * (len * k); }

        /// <summary>繞著武器往上捲的帶子</summary>
        void Helix(float from, float to, float turns, float radius, float deg, float wide, float mode, Color col, float alpha)
        {
            const int n = 30;
            for (int i = 0; i < n; i++) { float k = i / (n - 1f), g = (deg - k * turns * 360f) * Mathf.Deg2Rad, rr = radius * (1f - 0.45f * k); path[i] = P(Mathf.Lerp(from, to, k)) + (a * Mathf.Cos(g) + b * Mathf.Sin(g)) * rr; }
            Strip(n, wide * 0.35f, wide, mode, col, deg * 0.001f, alpha);
        }

        /// <summary>繞著武器的雷電：每 0.06 秒換一次形狀，會一閃一閃</summary>
        void Storm(float from, float to, float turns, float radius, float deg, float wide, Color col, int no, float alpha)
        {
            const int n = 26; int beat = Mathf.FloorToInt(Time.time * 16f) + no * 131;
            float lit = Rand(beat, 7) < 0.16f ? 0.15f : 0.6f + 0.4f * Rand(beat, 9);
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), g = (deg + k * turns * 360f) * Mathf.Deg2Rad, rr = radius * (1f - 0.4f * k) * (0.75f + 0.6f * Rand(beat, i * 3 + 20));
                path[i] = P(Mathf.Lerp(from, to, k) + (Rand(beat, i * 3 + 21) - 0.5f) * 0.05f) + (a * Mathf.Cos(g) + b * Mathf.Sin(g)) * rr;
            }
            Strip(n, wide, wide * 0.7f, Bolt, col, 0f, alpha * lit);
        }

        /// <summary>從武器往外竄的小電</summary>
        void Forks(int count, float reach, Color col)
        {
            for (int j = 0; j < count; j++)
            {
                int beat = Mathf.FloorToInt(Time.time * 11f + j * 0.37f) + j * 977; if (Rand(beat, 1) < 0.35f) continue;
                float g = Rand(beat, 2) * 6.283f; Vector3 at = P(0.35f + 0.65f * Rand(beat, 3)), go = (a * Mathf.Cos(g) + b * Mathf.Sin(g) + up * (Rand(beat, 4) - 0.2f)).normalized;
                Zig(at, at + go * reach * power * (0.6f + 0.6f * Rand(beat, 5)), 7, 0.10f, 0.045f, col, beat, 0.9f);
            }
        }

        void Zig(Vector3 from, Vector3 to, int n, float shake, float wide, Color col, int seed, float alpha)
        {
            Vector3 d = to - from, s1 = Vector3.Cross(d, eye - from).normalized, s2 = Vector3.Cross(d, s1).normalized; float big = d.magnitude * shake * 2f;
            for (int i = 0; i < n; i++) { float k = i / (n - 1f), e = Mathf.Sin(k * Mathf.PI); path[i] = from + d * k + (s1 * (Rand(seed, i * 2 + 40) - 0.5f) + s2 * (Rand(seed, i * 2 + 41) - 0.5f)) * (big * (0.35f + e)); }
            path[0] = from; path[n - 1] = to;
            Strip(n, wide, wide * 0.5f, Bolt, col, 0f, alpha);
        }

        /// <summary>貼著武器的火焰：push 小於 0 在武器後面，大於 0 在前面</summary>
        void Sheath(float from, float to, float half, float push, Color col, float alpha, float seed)
        {
            Vector3 p0 = P(from), p1 = P(to), look = (eye - (p0 + p1) * 0.5f).normalized, s = Vector3.Cross(up, look).normalized * (half * (0.85f + 0.15f * power));
            p1 += Vector3.up * (0.10f * len) + up * (0.08f * power); p0 += look * push; p1 += look * push;
            Four(p0 - s, p0 + s, p1 - s, p1 + s, Fire, seed, col, alpha * power);
        }

        /// <summary>繞著武器的星星，每一顆拖著尾巴</summary>
        void Orbit(int count, float at, float radius, float deg, float tilt, float size, Color col, float alpha)
        {
            Vector3 h = P(at);
            for (int j = 0; j < count; j++)
            {
                const int n = 12; float g0 = deg + j * 360f / count, dir = Mathf.Sign(tilt), sw = Mathf.Sign(deg);
                for (int i = 0; i < n; i++) { float g = (g0 - sw * (n - 1 - i) * 6.5f) * Mathf.Deg2Rad; path[i] = h + (a * Mathf.Cos(g) + b * Mathf.Sin(g)) * radius + up * (Mathf.Sin(g * 1f + j * 1.3f) * radius * tilt); }
                Strip(n, 0.004f, size * 0.20f, Band, col, j, alpha * 0.9f);
                Quad(path[n - 1], size * (0.85f + 0.15f * Mathf.Sin(Time.time * 6f + j * 2f)), 0f, Star, col, alpha);
            }
        }

        /// <summary>一圈有刻度的光環</summary>
        void Ring(Vector3 at, Vector3 n, Vector3 x, Vector3 y, float radius, float wide, float deg, float marks, Color col, float alpha, int seed)
        {
            int first = v.Count; const int seg = 36;
            for (int i = 0; i <= seg; i++)
            {
                float k = i / (float)seg, g = (deg + k * 360f) * Mathf.Deg2Rad; Vector3 d = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                Put(at + d * (radius - wide), k * marks / 24f, 0f, Dial, seed, col, alpha); Put(at + d * radius, k * marks / 24f, 1f, Dial, seed, col, alpha);
                if (i > 0) Join(first + i * 2 - 2);
            }
        }

        void Quad(Vector3 at, float size, float deg, float mode, Color col, float alpha)
        {
            Vector3 look = (eye - at).normalized, x = Vector3.Cross(Vector3.up, look).normalized, y = Vector3.Cross(look, x); float g = deg * Mathf.Deg2Rad;
            Plane(at + look * 0.02f, x * Mathf.Cos(g) + y * Mathf.Sin(g), y * Mathf.Cos(g) - x * Mathf.Sin(g), size, mode, col, alpha);
        }
        void Plane(Vector3 at, Vector3 x, Vector3 y, float size, float mode, Color col, float alpha)
        {
            x *= size * 0.5f; y *= size * 0.5f; Four(at - x - y, at + x - y, at - x + y, at + x + y, mode, 0.3f, col, alpha * power);
        }
        void Four(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float mode, float seed, Color col, float alpha)
        {
            int f = v.Count; Put(p0, 0f, 0f, mode, seed, col, alpha); Put(p1, 1f, 0f, mode, seed, col, alpha); Put(p2, 0f, 1f, mode, seed, col, alpha); Put(p3, 1f, 1f, mode, seed, col, alpha); Join(f);
        }

        /// <summary>把 path 前 n 點畫成永遠面向鏡頭的帶子，兩頭淡掉</summary>
        void Strip(int n, float w0, float w1, float mode, Color col, float seed, float alpha)
        {
            int first = v.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)], s = Vector3.Cross(d, eye - path[i]).normalized; float k = i / (n - 1f);
                float w = Mathf.Lerp(w0, w1, k) * (0.8f + 0.25f * power), fade = mode == Bolt ? Mathf.Clamp01(k * 10f) * Mathf.Clamp01((1f - k) * 5f) : Mathf.Clamp01(k * 3f) * Mathf.Clamp01((1f - k) * 6f);
                Put(path[i] - s * w, k, 0f, mode, seed, col, alpha * fade * power); Put(path[i] + s * w, k, 1f, mode, seed, col, alpha * fade * power);
                if (i > 0) Join(first + i * 2 - 2);
            }
        }
        void Put(Vector3 p, float x, float y, float mode, float seed, Color col, float alpha) { v.Add(p); c.Add(new Color(col.r, col.g, col.b, Mathf.Min(alpha, 1.6f))); u.Add(new Vector4(x, y, mode, seed)); }
        void Join(int f) { tri.Add(f); tri.Add(f + 1); tri.Add(f + 2); tri.Add(f + 2); tri.Add(f + 1); tri.Add(f + 3); }
        static float Rand(int seed, int k) { float x = Mathf.Sin(seed * 12.9898f + k * 78.233f) * 43758.547f; return x - Mathf.Floor(x); }

        // ───────────────────────── 飄出來的光點、跳到敵人身上的雷電 ─────────────────────────

        /// <summary>從武器上飄出來：留在原地，所以揮劍的時候會拖出一條</summary>
        void Drip(float dt, float rate, float from, float to, float wide, Vector3 go, float life, float size, Color col)
        {
            spawn += dt * rate * (power > 1f ? 2.4f : 1f);
            while (spawn >= 1f)
            {
                spawn -= 1f;
                Add(P(Random.Range(from, to)) + (a * Random.Range(-1f, 1f) + b * Random.Range(-1f, 1f)) * wide * 0.7f, go * Random.Range(0.6f, 1.3f) + Random.insideUnitSphere * 0.25f, life * Random.Range(0.7f, 1.3f), size * Random.Range(0.6f, 1.4f), col);
            }
        }

        void Motes(float dt)
        {
            for (int i = motes.Count - 1; i >= 0; i--)
            {
                var m = motes[i]; m.t += dt; if (m.t >= m.life) { motes.RemoveAt(i); continue; }
                m.go *= Mathf.Exp(-1.8f * dt); m.at += m.go * dt; motes[i] = m;
                float k = m.t / m.life; Quad(m.at, m.size * (1f - 0.5f * k), 0f, Star, m.col, Mathf.Clamp01(k * 8f) * (1f - k));
            }
        }

        void Jumps(float dt)
        {
            for (int i = jumps.Count - 1; i >= 0; i--)
            {
                var j = jumps[i]; j.t += dt; if (j.t > 0.22f) { jumps.RemoveAt(i); continue; }
                jumps[i] = j; float on = 1f - j.t / 0.22f; int seed = j.seed + Mathf.FloorToInt(j.t * 28f);
                Vector3 from = P(0.9f); if ((from - j.to).sqrMagnitude > 16f) from = j.to + (from - j.to).normalized * 4f;      // 飛出去才打中的，不要拉一條太長的電
                Zig(from, j.to, 10, 0.10f, 0.13f, id == "al_sword_4" ? new Color(0.70f, 0.40f, 1f) : id == "al_sword_5" ? new Color(1f, 0.76f, 0.30f) : new Color(0.40f, 0.74f, 1f), seed, on * 1.5f);
                Zig(j.to, j.to + Quaternion.Euler(0f, j.seed, 0f) * new Vector3(0.7f, -0.35f, 0.3f), 6, 0.2f, 0.05f, Main(id), seed + 3, on);
                Quad(j.to, 1.0f * on + 0.2f, 0f, Soft, Main(id), on);
            }
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
