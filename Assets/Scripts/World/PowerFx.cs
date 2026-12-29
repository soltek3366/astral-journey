using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 能量特效（第 17 批）：取代原本用圓柱、方塊、圓球湊出來的特效。
    /// 地面能量陣（FxZone）、往上燒的氣場、能量球、發光結晶、六角護罩和結界、聚氣、飛箭。
    /// 畫面都由 Resources 的 ZoneFx、EnergyFx 兩個著色器算出來。
    /// </summary>
    public static class PowerFx
    {
        public static readonly Color Danger = new Color(1f, 0.20f, 0.07f), Ice = new Color(0.40f, 0.78f, 1f), Gold = new Color(1f, 0.78f, 0.32f), Violet = new Color(0.66f, 0.32f, 1f);

        static Shader zone, energy;
        static Mesh quad, tube, ball, gem, arrow, blade;

        /// <summary>屬性的顏色（怪物出手、聚氣用）</summary>
        public static Color Of(Element e)
        {
            switch (e)
            {
                case Element.Fire: return new Color(1f, 0.48f, 0.12f);
                case Element.Water: return Ice;
                case Element.Wood: return new Color(0.55f, 1f, 0.35f);
                case Element.Light: return new Color(1f, 0.86f, 0.42f);
                case Element.Dark: return Violet;
            }
            return new Color(1f, 0.58f, 0.18f);
        }

        /// <summary>這隻怪的顏色；owner 是地上的一個點時，用魔王的顏色</summary>
        public static Color Of(Transform owner)
        {
            var m = owner != null ? owner.GetComponentInParent<Monster>() : null;
            if (m == null && StageManager.Instance != null) m = StageManager.Instance.boss;
            return Of(m != null ? Elements.Of(m.data) : Element.None);
        }

        // ───────────────────────── 材質和形狀 ─────────────────────────

        public static Material ZoneMat()
        {
            if (zone == null) zone = Resources.Load<Shader>("ZoneFx");
            return new Material(zone) { name = "ZoneFx" };
        }

        /// <summary>mode：0 能量球、1 火焰氣場、2 六角護罩、3 結晶</summary>
        public static Material Mat(int mode, Color color, Color core, float tileX = 1f, float tileY = 1f, float tileZ = 0f, float tileW = 0f)
        {
            if (energy == null) energy = Resources.Load<Shader>("EnergyFx");
            var m = new Material(energy) { name = "EnergyFx" };
            m.SetColor("_Color", color);
            m.SetColor("_Core", core);
            m.SetFloat("_Mode", mode);
            m.SetVector("_Tile", new Vector4(tileX, tileY, tileZ, tileW));
            m.SetVector("_State", new Vector4(1f, 0f, 1f, Random.Range(0f, 50f)));
            if (mode == 3) { m.SetFloat("_ZW", 1f); m.SetFloat("_CullMode", 2f); }
            return m;
        }

        public static Color Hot(Color c) { return Color.Lerp(c, Color.white, 0.55f); }

        public static Mesh Quad
        {
            get
            {
                if (quad != null) return quad;
                quad = new Mesh { name = "FxZone", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f) };
                quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                quad.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);   // 大小在著色器裡放大
                return quad;
            }
        }

        /// <summary>沒有上下蓋的圓筒：半徑 1、高 1，越上面越開一點</summary>
        static Mesh Tube
        {
            get
            {
                if (tube != null) return tube;
                const int Seg = 40, Rows = 6;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var nor = new List<Vector3>(); var tri = new List<int>();
                for (int j = 0; j <= Rows; j++)
                    for (int i = 0; i <= Seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / Seg, y = (float)j / Rows, r = 1f + y * y * 0.18f;
                        v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); uv.Add(new Vector2((float)i / Seg, y)); nor.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                    }
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < Seg; i++) { int a = j * (Seg + 1) + i, b = a + Seg + 1; tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1); }
                tube = new Mesh { name = "FxTube", hideFlags = HideFlags.DontSave };
                tube.SetVertices(v); tube.SetUVs(0, uv); tube.SetNormals(nor); tube.SetTriangles(tri, 0); tube.RecalculateBounds();
                return tube;
            }
        }

        static Mesh Ball
        {
            get
            {
                if (ball != null) return ball;
                const int Seg = 28, Rows = 18;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (int j = 0; j <= Rows; j++)
                    for (int i = 0; i <= Seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / Seg, b = Mathf.PI * j / Rows;
                        v.Add(new Vector3(Mathf.Cos(a) * Mathf.Sin(b), -Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)) * 0.5f); uv.Add(new Vector2((float)i / Seg, (float)j / Rows));
                    }
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < Seg; i++) { int a = j * (Seg + 1) + i, b = a + Seg + 1; tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1); }
                ball = new Mesh { name = "FxBall", hideFlags = HideFlags.DontSave };
                ball.SetVertices(v); ball.SetUVs(0, uv); ball.SetTriangles(tri, 0);
                var nor = new Vector3[v.Count]; for (int i = 0; i < nor.Length; i++) nor[i] = v[i] * 2f;
                ball.normals = nor; ball.RecalculateBounds();
                return ball;
            }
        }

        /// <summary>六角結晶：高 1，底部在原點，一面一面的</summary>
        public static Mesh GemMesh { get { if (gem == null) gem = DropLook.Lathe("fx_gem", 6, true, 0f, -0.05f, 0.15f, 0f, 0.21f, 0.42f, 0.19f, 0.62f, 0f, 1f); return gem; } }

        public static MeshRenderer Add(Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        // ───────────────────────── 結晶、能量球、護罩 ─────────────────────────

        /// <summary>一叢結晶（冰刺、晶石、結界的柱子）：中間一根高的，旁邊幾根往外斜</summary>
        public static Transform Cluster(Transform parent, Vector3 pos, float height, int count, Color color, int seed)
        {
            var t = new GameObject("CrystalCluster").transform;
            t.SetParent(parent, false);
            t.position = pos;
            var own = t.gameObject.AddComponent<FxOwnMat>();
            var mat = own.mat = Mat(3, color, Hot(color));
            for (int i = 0; i < count; i++)
            {
                float a = seed * 47f + i * 360f / Mathf.Max(1, count - 1), h = i == 0 ? height : height * (0.42f + 0.16f * ((i * 7 + seed) % 3)), off = i == 0 ? 0f : height * 0.13f, w = height * (i == 0 ? 0.95f : 0.68f);
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Quaternion lean = Quaternion.AngleAxis(i == 0 ? (seed % 5 - 2) * 3f : 22f + (i * 13 + seed * 5) % 18, Vector3.Cross(Vector3.up, d));
                Add(t, GemMesh, mat, d * off, lean * Quaternion.Euler(0f, a, 0f), new Vector3(w, h, w));
            }
            return t;
        }

        /// <summary>會飛的能量球：翻騰的火球＋光暈＋兩條拖尾。掛在 parent 上，跟著它飛</summary>
        public static Transform Orb(Transform parent, Color color, float size, bool tail)
        {
            var t = new GameObject("Orb").transform;
            t.SetParent(parent, false);
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mat = Mat(0, color, Hot(color));
            Add(t, Ball, own.mat, Vector3.zero, Quaternion.identity, Vector3.one * size);
            var h = new GameObject("Halo").AddComponent<SpriteRenderer>();
            h.sprite = AmbientFx.SoftDotSprite;
            h.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, true);
            h.color = new Color(color.r, color.g, color.b, 0.55f);
            h.transform.SetParent(t, false);
            h.transform.localScale = Vector3.one * size * 3.4f;
            h.gameObject.AddComponent<FxFaceCam>();
            if (tail) { Tail(t, color, size * 1.0f, 0.34f, 0.75f); Tail(t, Hot(color), size * 0.42f, 0.20f, 1f); }
            return t;
        }

        /// <summary>拖尾：跟著飛的光帶，越後面越細越淡</summary>
        public static TrailRenderer Tail(Transform parent, Color color, float width, float time, float alpha)
        {
            var go = new GameObject("Tail");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<TrailRenderer>();
            r.sharedMaterial = SkillFx.Mat(SkillFx.Beam, true);
            r.time = time;
            r.minVertexDistance = 0.12f;
            r.numCapVertices = 3;
            r.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 0.62f), new Keyframe(1f, 0f));
            r.widthMultiplier = width;
            r.startColor = new Color(color.r, color.g, color.b, alpha);
            r.endColor = new Color(color.r, color.g, color.b, 0f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>圓球護罩（墮天使）</summary>
        public static Transform Shield(Transform parent, Color color, float radius, Vector3 at)
        {
            var t = new GameObject("ShieldDome").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mat = Mat(2, color, Hot(color), 16f, 9f, 1.2f);
            Add(t, Ball, own.mat, Vector3.zero, Quaternion.identity, Vector3.one * radius * 2f);
            return t;
        }

        /// <summary>一道結界：從 z0 到 z1，六角光牆＋隔幾公尺一叢結晶＋地上的光</summary>
        public static Transform Wall(Transform parent, float x, float z0, float z1, Color color)
        {
            var t = new GameObject("EnergyWall").transform;
            t.SetParent(parent, false);
            t.position = new Vector3(x, 0f, 0f);
            float len = z1 - z0;
            const float High = 3.4f;
            const int Cols = 40;
            var v = new Vector3[(Cols + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[Cols * 6];
            for (int i = 0; i <= Cols; i++)
            {
                float k = (float)i / Cols, z = z0 + len * k, bend = Mathf.Sin(z * 0.45f) * 0.35f;
                v[i * 2] = new Vector3(bend, 0f, z); v[i * 2 + 1] = new Vector3(bend, High, z);
                uv[i * 2] = new Vector2(z, 0f); uv[i * 2 + 1] = new Vector2(z, High);
            }
            for (int i = 0; i < Cols; i++) { int a = i * 2, k = i * 6; tri[k] = a; tri[k + 1] = a + 1; tri[k + 2] = a + 2; tri[k + 3] = a + 2; tri[k + 4] = a + 1; tri[k + 5] = a + 3; }
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mesh = new Mesh { name = "WallFx", vertices = v, uv = uv, triangles = tri };
            own.mesh.RecalculateNormals(); own.mesh.RecalculateBounds();
            own.mat = Mat(2, color, Hot(color), 1.15f, 1.15f, 0.22f, High * 1.15f);
            Add(t, own.mesh, own.mat, Vector3.zero, Quaternion.identity, Vector3.one);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 3.2f));
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(z0, z1, (float)i / n);
                Cluster(t, new Vector3(x + Mathf.Sin(z * 0.45f) * 0.35f, 0f, z), 1.5f + 0.9f * Mathf.Abs(Mathf.Sin(i * 1.7f)), 4, Color.Lerp(color, Color.black, 0.15f), i + 3);
            }
            var g = FxZone.Line(t, new Vector3(x, 0f, z0), Vector3.forward, len, 0.5f, color, color, 0.6f);
            g.K = 1f; g.Alpha(0.4f);
            return t;
        }

        // ───────────────────────── 一次性的特效 ─────────────────────────

        /// <summary>一圈往上燒的火焰、氣場：半徑 r0 → r1、高 height，life 秒燒完。follow = 跟著誰</summary>
        public static FxAura Aura(Vector3 pos, Color color, float r0, float r1, float height, float life, Transform follow = null)
        {
            var go = new GameObject("FxAura");
            go.transform.position = new Vector3(pos.x, follow != null ? follow.position.y : 0.02f, pos.z);
            var a = go.AddComponent<FxAura>();
            a.r0 = r0; a.r1 = r1; a.height = height; a.life = Mathf.Max(0.1f, life); a.follow = follow;
            a.mat = Mat(1, color, Color.Lerp(color, new Color(1f, 0.95f, 0.75f), 0.42f), Mathf.Clamp(Mathf.Max(r0, r1) * 1.3f, 1.6f, 6f), 2.2f);
            Add(go.transform, Tube, a.mat, Vector3.zero, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one);
            a.Step(0f);
            return a;
        }

        /// <summary>一直燒著的氣場（星影身上，第 19 批）：掛在 parent 底下，不要了就刪掉物件</summary>
        public static Transform Shroud(Transform parent, Color color, float radius, float height, float alpha)
        {
            var t = new GameObject("Shroud").transform;
            t.SetParent(parent, false);
            t.localScale = new Vector3(radius, height, radius);
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mat = Mat(1, color, Color.Lerp(color, new Color(1f, 0.95f, 0.75f), 0.42f), 1.7f, 2.2f);
            own.mat.SetVector("_State", new Vector4(alpha, 0.12f, 0.8f, Random.Range(0f, 50f)));
            Add(t, Tube, own.mat, Vector3.zero, Quaternion.identity, Vector3.one);
            return t;
        }

        /// <summary>炸開的火球、能量：很快脹大，燒成碎片</summary>
        public static void Blast(Vector3 pos, Color color, float size, float life)
        {
            var go = new GameObject("FxBlast");
            go.transform.position = pos;
            var b = go.AddComponent<FxBlast>();
            b.size = size; b.life = life;
            b.mat = Mat(0, color, Hot(color));
            Add(go.transform, Ball, b.mat, Vector3.zero, Random.rotation, Vector3.one);
            b.Step(0f);
        }

        /// <summary>
        /// 要出招了：光點往身上聚，身體周圍燃起氣場，腳下亮起能量陣，到 time 秒放出來。同一個人正在聚氣就不重複
        /// </summary>
        public static void Charge(Transform owner, Color color, float time, float size)
        {
            if (owner == null || time < 0.2f || owner.Find("FxCharge") != null) return;
            var t = new GameObject("FxCharge").transform;
            t.SetParent(owner, false);
            float s = Mathf.Max(0.01f, owner.lossyScale.x);
            t.localScale = Vector3.one / s;
            t.localPosition = Vector3.up * size * 0.5f / s;
            Object.Destroy(t.gameObject, time + 0.6f);
            var ps = SkillFx.NewSystem("FxGather", t.position, color, 0f, 0.26f, 0.5f, 0f, true, true, 120);
            ps.transform.SetParent(t, false);
            var main = ps.main;
            main.duration = Mathf.Max(0.1f, time - 0.15f);
            main.startSpeed = -size * 2.1f;                       // 往中心飛
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.stopAction = ParticleSystemStopAction.None;
            var em = ps.emission; em.rateOverTime = 46f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = size * 1.05f; sh.radiusThickness = 0.15f;
            ps.Play();
            Aura(owner.position, color, size * 0.42f, size * 0.50f, size * 0.85f, time + 0.15f, owner);
        }

        /// <summary>打在地上的那一下：地面閃一下、碎石和火花、一圈矮矮的火</summary>
        public static void Slam(Vector3 pos, float radius, Color color)
        {
            var z = FxZone.Circle(null, pos, radius, Danger, color, 0.6f);
            z.K = 1f; z.Fade(0.32f, true);
            Aura(pos, color, radius * 0.55f, radius * 0.98f, Mathf.Clamp(radius * 0.45f, 0.7f, 1.8f), 0.42f);
            SkillFx.Burst(new Vector3(pos.x, 0.15f, pos.z), color, Mathf.Clamp((int)(radius * 9f), 12, 34), 6f, 0.14f, 0.45f, 1.6f, true, true, true, radius * 0.6f);
        }

        /// <summary>射出去的箭：真的有箭桿、箭頭、箭羽，後面拖著光</summary>
        public static void Arrow(Vector3 from, Vector3 to, float time, Color color, float size) { Fly(ArrowMesh(), from, to, time, color, size, 0f); }

        /// <summary>掛在 parent 上跟著飛的箭（箭頭朝前，第 19 批）</summary>
        public static void ArrowBody(Transform parent, Color color, float size)
        {
            var t = new GameObject("Arrow").transform;
            t.SetParent(parent, false);
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mat = Mat(3, color, Hot(color));
            Add(t, ArrowMesh(), own.mat, Vector3.zero, Quaternion.identity, Vector3.one * size);
            Tail(t, color, size * 0.34f, 0.26f, 0.9f);
            Tail(t, Color.white, size * 0.10f, 0.14f, 1f);
        }

        static Mesh ArrowMesh()
        {
            if (arrow == null)
            {
                var parts = new[] { DropLook.Lathe("fx_shaft", 6, true, 0.018f, -0.5f, 0.018f, 0.32f), DropLook.Lathe("fx_head", 4, true, 0f, 0.28f, 0.075f, 0.32f, 0f, 0.56f), DropLook.Plate("fx_vane", 0.012f, -0.075f, -0.52f, -0.075f, -0.36f, 0f, -0.26f, 0.075f, -0.36f, 0.075f, -0.52f, 0f, -0.44f) };
                var c = new CombineInstance[4];
                for (int i = 0; i < 4; i++) c[i] = new CombineInstance { mesh = parts[Mathf.Min(i, 2)], transform = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, i == 3 ? 90f : 0f, 0f)) };
                arrow = new Mesh { name = "FxArrow", hideFlags = HideFlags.DontSave };
                arrow.CombineMeshes(c);
            }
            return arrow;
        }

        /// <summary>飛刀、手裏劍：薄薄的刀身，邊飛邊轉（spin 度／秒）</summary>
        public static Transform Blade(Transform parent, Color color, float size)
        {
            if (blade == null) blade = DropLook.Plate("fx_blade", 0.05f, 0f, -0.62f, -0.05f, -0.30f, -0.17f, 0.02f, 0f, 0.62f, 0.17f, 0.02f, 0.05f, -0.30f);
            var t = new GameObject("Blade").transform;
            t.SetParent(parent, false);
            var own = t.gameObject.AddComponent<FxOwnMat>();
            own.mat = Mat(3, color, Hot(color));
            Add(t, blade, own.mat, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one * size);
            Tail(t, color, size * 0.34f, 0.22f, 0.9f);
            Tail(t, Color.white, size * 0.12f, 0.12f, 0.9f);
            return t;
        }

        /// <summary>丟出去的飛刀、冰手裏劍</summary>
        public static void Knife(Vector3 from, Vector3 to, float time, Color color, float size)
        {
            var go = new GameObject("FxKnife");
            go.transform.position = from;
            if ((to - from).sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(to - from);
            go.AddComponent<FxFlight>().Init(from, to, time, Blade(go.transform, color, size).GetComponentInChildren<MeshRenderer>());
        }

        /// <summary>飛出去的魔法彈、火球</summary>
        public static void Bolt(Vector3 from, Vector3 to, float time, Color color, float size)
        {
            var go = new GameObject("FxOrbShot");
            go.transform.position = from;
            var t = Orb(go.transform, color, size, true);
            go.AddComponent<FxFlight>().Init(from, to, time, t.GetComponentInChildren<MeshRenderer>());
            Object.Destroy(t.Find("Halo").gameObject, time);
        }
        static void Fly(Mesh mesh, Vector3 from, Vector3 to, float time, Color color, float size, float spin)
        {
            var go = new GameObject("FxFly");
            go.transform.position = from;
            Vector3 d = to - from;
            if (d.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(d);
            var own = go.AddComponent<FxOwnMat>();
            own.mat = Mat(3, color, Hot(color));
            var body = Add(go.transform, mesh, own.mat, Vector3.zero, Quaternion.identity, Vector3.one * size);
            Tail(go.transform, color, size * 0.30f, 0.16f, 0.9f);
            Tail(go.transform, Color.white, size * 0.10f, 0.10f, 1f);
            go.AddComponent<FxFlight>().Init(from, to, time, body);
        }
    }

    /// <summary>物件不見時，把自己專用的材質、形狀一起清掉</summary>
    public class FxOwnMat : MonoBehaviour
    {
        public Material mat;
        public Mesh mesh;
        void OnDestroy() { if (mat != null) Destroy(mat); if (mesh != null) Destroy(mesh); }
    }

    /// <summary>永遠面向鏡頭（光暈）</summary>
    public class FxFaceCam : MonoBehaviour
    {
        void LateUpdate() { if (Camera.main != null) transform.rotation = Camera.main.transform.rotation; }
    }

    /// <summary>從 A 飛到 B，到了就把箭藏起來，等拖尾收完再消失</summary>
    public class FxFlight : MonoBehaviour
    {
        Vector3 a, b; float time, t; Renderer body;
        public void Init(Vector3 from, Vector3 to, float time, Renderer body) { a = from; b = to; this.time = Mathf.Max(0.03f, time); this.body = body; }
        void Update()
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(t / time));
            if (t >= time && body != null) body.enabled = false;
            if (t >= time + 0.2f) Destroy(gameObject);
        }
    }

    /// <summary>往上燒的火焰、氣場</summary>
    public class FxAura : MonoBehaviour
    {
        public float r0, r1, height, life;
        public Transform follow;
        public Material mat;
        float t;
        void Update() { Step(Time.deltaTime); }
        public void Step(float dt)
        {
            t += dt;
            float k = Mathf.Clamp01(t / life), e = 1f - (1f - k) * (1f - k), up = Mathf.Clamp01(k / 0.18f);
            if (follow != null) transform.position = follow.position;
            float r = Mathf.Lerp(r0, r1, e);
            transform.localScale = new Vector3(r, height * (0.35f + 0.65f * up), r);
            var s = mat.GetVector("_State");
            mat.SetVector("_State", new Vector4(Mathf.Clamp01(k / 0.08f) * (1f - Mathf.Clamp01((k - 0.75f) / 0.25f)), Mathf.Clamp01((k - 0.35f) / 0.65f), 1f, s.w));
            if (t >= life) Destroy(gameObject);
        }
        void OnDestroy() { if (mat != null) Destroy(mat); }
    }

    /// <summary>炸開的能量球</summary>
    public class FxBlast : MonoBehaviour
    {
        public float size, life;
        public Material mat;
        float t;
        void Update() { Step(Time.deltaTime); }
        public void Step(float dt)
        {
            t += dt;
            float k = Mathf.Clamp01(t / life);
            transform.localScale = Vector3.one * size * Mathf.Lerp(0.35f, 1f, 1f - Mathf.Pow(1f - k, 3f));
            var s = mat.GetVector("_State");
            mat.SetVector("_State", new Vector4(1f - Mathf.Clamp01((k - 0.7f) / 0.3f), Mathf.Lerp(0f, 1.5f, k * k), 1.6f, s.w));
            if (t >= life) Destroy(gameObject);
        }
        void OnDestroy() { if (mat != null) Destroy(mat); }
    }

    /// <summary>地面能量陣：圓形或直線。K = 長滿多少（0～1，1 = 沒有在長）</summary>
    public class FxZone : MonoBehaviour
    {
        Material mat;
        Vector4 zone;
        float seed, alpha = 1f, flash, life = -1f, t, shown;
        bool boom;
        public float K;

        static FxZone Make(Transform parent, Vector3 pos, Vector4 zone, Color edge, Color core)
        {
            var go = new GameObject("FxZone");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0.05f, pos.z);
            go.transform.rotation = Quaternion.identity;
            var z = go.AddComponent<FxZone>();
            z.mat = PowerFx.ZoneMat();
            z.mat.SetColor("_Edge", edge);
            z.mat.SetColor("_Core", core);
            z.zone = zone;
            z.seed = Random.Range(0f, 40f);
            go.AddComponent<MeshFilter>().sharedMesh = PowerFx.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = z.mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            z.LateUpdate();
            return z;
        }

        /// <summary>dark = 底色多濃（0～1）</summary>
        public static FxZone Circle(Transform parent, Vector3 pos, float radius, Color edge, Color core, float dark = 1f) { return Make(parent, pos, new Vector4(0f, radius, 0f, dark), edge, core); }

        public static FxZone Line(Transform parent, Vector3 from, Vector3 dir, float length, float half, Color edge, Color core, float dark = 1f)
        {
            var z = Make(parent, from, new Vector4(1f, half, length, dark), edge, core);
            z.transform.rotation = Quaternion.LookRotation(dir);
            return z;
        }

        public void Size(float a, float len) { zone.y = a; zone.z = len; }
        public void Alpha(float a) { alpha = a; }

        /// <summary>life 秒內淡掉；boom = 先閃一下</summary>
        public void Fade(float life, bool boom) { this.life = life; this.boom = boom; t = 0f; }

        void LateUpdate()
        {
            shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / 0.12f);   // 出現時很快淡入
            float a = alpha * (life >= 0f ? 1f : Mathf.Max(0.25f, shown));
            if (life >= 0f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / life);
                a *= 1f - k * k;
                flash = boom ? (1f - k) * (1f - k) : 0f;
                if (t >= life) { Destroy(gameObject); return; }
            }
            mat.SetVector("_Zone", zone);
            mat.SetVector("_State", new Vector4(K, a, flash, seed));
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
