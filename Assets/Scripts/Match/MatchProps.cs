using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>平貼地面的圓圈：外圈一條線，中間可以填半透明顏色。會跟著 parent 移動</summary>
    public static class GroundRing
    {
        public static void Create(Transform parent, Vector3 pos, float r, Color c, float width, float fill)
        {
            Arc(parent, pos, r, width, c, 0.05f);
            if (fill > 0f) Arc(parent, pos, r * 0.5f, r, new Color(c.r, c.g, c.b, fill), 0.04f);   // 半徑一半、寬度 = 半徑 → 剛好填滿
        }

        static void Arc(Transform parent, Vector3 pos, float r, float width, Color c, float y)
        {
            const int seg = 48;
            var go = new GameObject("Ring");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, y, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var l = go.AddComponent<LineRenderer>();
            l.alignment = LineAlignment.TransformZ;
            l.useWorldSpace = false;
            l.loop = true;
            l.sharedMaterial = SkillFx.Mat(Texture2D.whiteTexture, false);
            l.startColor = l.endColor = c;
            l.widthMultiplier = width;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.positionCount = seg;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                l.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
        }
    }

    /// <summary>得分區。capacity = 裝滿幾分會被擊破（0 = 沒有上限，主得分區）</summary>
    public class GoalZone : MonoBehaviour
    {
        public int team, capacity, filled;
        public float radius;
        public bool Broken { get; private set; }

        Transform crystal;

        public static GoalZone Create(Transform parent, int team, Vector3 pos, float radius, int capacity)
        {
            var go = new GameObject("Goal");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var g = go.AddComponent<GoalZone>();
            g.team = team; g.radius = radius; g.capacity = capacity;
            Color c = MatchManager.TeamColor[team];
            GroundRing.Create(go.transform, pos, radius, c, 0.35f, 0.30f);
            GroundRing.Create(go.transform, pos, radius * 0.45f, Color.Lerp(c, Color.white, 0.5f), 0.12f, 0f);
            // 邊緣四根小石柱和中間飄著的水晶，遠遠就看得到
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                WorldBuilder.Part(PrimitiveType.Cylinder, go.transform, p + Vector3.up * 0.5f, new Vector3(0.45f, 0.5f, 0.45f), new Color(0.62f, 0.60f, 0.58f));
                WorldBuilder.Part(PrimitiveType.Sphere, go.transform, p + Vector3.up * 1.15f, Vector3.one * 0.5f, c);
                Obstacles.AddCircle(pos.x + p.x, pos.z + p.z, 0.23f);
            }
            g.crystal = WorldBuilder.Part(PrimitiveType.Cube, go.transform, Vector3.up * 3.4f, new Vector3(0.7f, 0.7f, 0.7f), c, Quaternion.Euler(45f, 0f, 35f)).transform;
            return g;
        }

        /// <summary>裝進能量；剛好裝滿（被擊破）時回傳 true</summary>
        public bool Fill(int amount)
        {
            filled += amount;
            if (capacity <= 0 || filled < capacity || Broken) return false;
            filled = capacity;
            Broken = true;
            SkillFx.Shockwave(transform.position, MatchManager.TeamColor[team], 0.5f, radius * 2f, 0.8f);
            SkillFx.Shake(0.25f, 0.3f);
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Vector3 q = transform.GetChild(i).position;
                Obstacles.RemoveCircle(q.x, q.z);   // 石柱不見了，那裡就能走
                Destroy(transform.GetChild(i).gameObject);
            }
            GroundRing.Create(transform, transform.position, radius, new Color(0.4f, 0.4f, 0.4f, 0.6f), 0.2f, 0f);   // 剩一圈灰色
            return true;
        }

        void Update()
        {
            if (crystal == null) return;
            crystal.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            crystal.localPosition = new Vector3(0f, 3.4f + Mathf.Sin(Time.time * 2f) * 0.2f, 0f);
        }
    }

    /// <summary>掉在地上的能量球，走過去就會撿起來；30 秒沒人撿會消失</summary>
    public class EnergyOrb : MonoBehaviour
    {
        public int value;
        float t;
        Transform ball;

        public static EnergyOrb Create(Transform parent, Vector3 pos, int value)
        {
            var go = new GameObject("Energy");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var o = go.AddComponent<EnergyOrb>();
            o.value = value;
            float s = Mathf.Lerp(0.45f, 0.8f, value / 8f);
            o.ball = WorldBuilder.Part(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.6f, 0f), Vector3.one * s, new Color(1f, 0.85f, 0.2f)).transform;
            GroundRing.Create(go.transform, pos, s + 0.15f, new Color(1f, 0.9f, 0.4f, 0.8f), 0.08f, 0.25f);
            return o;
        }

        void Update()
        {
            t += Time.deltaTime;
            ball.localPosition = new Vector3(0f, 0.6f + Mathf.Abs(Mathf.Sin(t * 3f)) * 0.25f, 0f);
            if (t > 30f && MatchManager.Active) MatchManager.Instance.Take(this);
        }
    }

    /// <summary>高草叢：一大叢比人矮一點的草，躲在裡面對手看不到</summary>
    public class TallGrass : MonoBehaviour
    {
        public float radius;

        static readonly Color[] Cols = { new Color(0.24f, 0.47f, 0.15f), new Color(0.33f, 0.58f, 0.20f), new Color(0.45f, 0.66f, 0.26f) };

        public static TallGrass Create(Transform parent, Vector3 pos, float radius)
        {
            var go = new GameObject("TallGrass");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var g = go.AddComponent<TallGrass>();
            g.radius = radius;
            var rng = new System.Random(Mathf.RoundToInt(pos.x * 31f + pos.z * 17f));
            for (int k = 0; k < Cols.Length; k++)
            {
                var part = new GameObject("Blades");
                part.transform.SetParent(go.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = Blades(rng, radius, 110);
                part.AddComponent<MeshRenderer>().sharedMaterial = WorldBuilder.GetMaterial(Cols[k]);
            }
            return g;
        }

        /// <summary>n 根草合成一個網格：每根是三面的尖錐，法線朝上，光線才柔和</summary>
        static Mesh Blades(System.Random rng, float radius, int n)
        {
            var v = new List<Vector3>();
            var nm = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * radius;
                float h = (1.1f + (float)rng.NextDouble() * 0.8f) * (1f - 0.35f * r / radius), w = 0.10f + (float)rng.NextDouble() * 0.06f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Vector3 tip = p + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.9f, h, ((float)rng.NextDouble() - 0.5f) * 0.9f);
                int b = v.Count;
                for (int k = 0; k < 3; k++)
                {
                    float ka = a + k * Mathf.PI * 2f / 3f;
                    Vector3 o = new Vector3(Mathf.Cos(ka), 0f, Mathf.Sin(ka));
                    v.Add(p + o * w);
                    nm.Add((Vector3.up * 2f + o).normalized);
                }
                v.Add(tip);
                nm.Add(Vector3.up);
                for (int k = 0; k < 3; k++) { tri.Add(b + (k + 1) % 3); tri.Add(b + k); tri.Add(b + 3); }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(nm);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
