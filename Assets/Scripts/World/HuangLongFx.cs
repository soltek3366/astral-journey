using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 黃龍劍集氣：所有的光都集中在劍上。劍身包著金光、金色閃電纏著劍跑，四周的光一條一條被吸進劍裡。
    /// Power 0 → 1 越來越亮；劍打到地上時呼叫 Release，光全部放出去（由 SwordArtsFx.HuangImpact 接著爆發）。
    /// </summary>
    public class FxBladePower : FxExBase
    {
        const int Arcs = 4, ArcPts = 9, Streaks = 16;
        static readonly Color Orange = new Color(1f, 0.5f, 0.08f), Gold = new Color(1f, 0.78f, 0.22f), Pale = new Color(1f, 0.96f, 0.75f);

        public float Power;
        Transform blade, owner;
        float len, t, arcT;
        LineRenderer[] body, arcs, streaks;
        readonly Vector3[] from = new Vector3[Streaks];
        readonly float[] phase = new float[Streaks], along = new float[Streaks];
        Light lamp;

        /// <summary>weapon = 手上的劍（沒有劍的模型就用 owner 頭上那一段）；劍身方向是劍的 +y</summary>
        public static FxBladePower Spawn(Transform weapon, float length, Transform owner)
        {
            var p = new GameObject("FxBladePower").AddComponent<FxBladePower>();
            p.blade = weapon; p.owner = owner; p.len = length;
            p.body = new[] { p.Line(2, 1f), p.Line(2, 0.5f), p.Line(2, 0.22f) };
            p.arcs = new LineRenderer[Arcs];
            for (int i = 0; i < Arcs; i++) p.arcs[i] = p.Line(ArcPts, 0.13f);
            p.streaks = new LineRenderer[Streaks];
            for (int i = 0; i < Streaks; i++) { p.streaks[i] = p.Line(2, 0.16f); p.phase[i] = (float)i / Streaks; p.NewStreak(i); }
            p.lamp = p.gameObject.AddComponent<Light>();
            p.lamp.type = LightType.Point;
            p.lamp.color = Gold;
            p.lamp.range = 9f;
            p.lamp.intensity = 0f;
            p.lamp.shadows = LightShadows.None;
            p.LateUpdate();
            return p;
        }

        LineRenderer Line(int count, float width)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = count;
            lr.widthMultiplier = width;
            lr.numCapVertices = 3;
            lr.textureMode = LineTextureMode.Stretch;
            var m = SkillFxEx.TopMat(SkillFx.Beam);
            if (m != null) lr.sharedMaterial = m;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        void NewStreak(int i)
        {
            from[i] = Random.onUnitSphere * Random.Range(1.8f, 3.2f);
            along[i] = Random.Range(0.3f, 1f);
        }

        static void Tint(LineRenderer l, Color c, float a0, float a1)
        {
            l.startColor = new Color(c.r, c.g, c.b, a0);
            l.endColor = new Color(c.r, c.g, c.b, a1);
        }

        void LateUpdate()   // 動畫算完之後才取劍的位置
        {
            t += Time.deltaTime;
            if (owner == null || t > 3f) { Destroy(gameObject); return; }
            Vector3 up = blade != null ? blade.up : Vector3.up;
            Vector3 root = blade != null ? blade.position : owner.position + Vector3.up * 2.2f;
            Vector3 a = root + up * len * 0.26f, b = root + up * len * 1.06f;
            float p = Mathf.Clamp01(Power), beat = 0.85f + 0.15f * Mathf.Sin(t * 40f);

            float[] w = { 1f, 0.5f, 0.22f };
            Color[] c = { Orange, Gold, Pale };
            float[] al = { 0.4f, 0.6f, 1f };
            for (int i = 0; i < 3; i++)   // 劍身的光：外橘、中金、裡白
            {
                body[i].SetPosition(0, a);
                body[i].SetPosition(1, b);
                body[i].widthMultiplier = w[i] * Mathf.Lerp(0.25f, 1f, p) * beat;
                Tint(body[i], c[i], al[i] * p, al[i] * p);
            }

            arcT -= Time.deltaTime;
            Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, side2 = Vector3.Cross(up, side);
            if (arcT <= 0f)   // 纏著劍跑的金色閃電：每 0.04 秒換一次形狀
            {
                arcT = 0.04f;
                for (int i = 0; i < Arcs; i++)
                {
                    float turn = Random.value * Mathf.PI * 2f, r = Mathf.Lerp(0.15f, 0.5f, p);
                    for (int k = 0; k < ArcPts; k++)
                    {
                        float u = (float)k / (ArcPts - 1), ang = turn + u * 7f, rr = r * Random.Range(0.4f, 1.2f);
                        arcs[i].SetPosition(k, Vector3.Lerp(a, b, u) + (side * Mathf.Cos(ang) + side2 * Mathf.Sin(ang)) * rr);
                    }
                    float on = Random.value < 0.35f + 0.65f * p ? 1f : 0f;
                    Tint(arcs[i], i % 2 == 0 ? Pale : Gold, on, on * 0.7f);
                }
            }

            for (int i = 0; i < Streaks; i++)   // 四周的光被吸進劍裡
            {
                phase[i] += Time.deltaTime * 2.8f;
                if (phase[i] >= 1f) { phase[i] -= 1f; NewStreak(i); }
                float k = phase[i], k0 = Mathf.Max(0f, k - 0.16f);
                Vector3 at = Vector3.Lerp(a, b, along[i]);
                streaks[i].SetPosition(0, at + from[i] * (1f - k0 * k0));
                streaks[i].SetPosition(1, at + from[i] * (1f - k * k));
                Tint(streaks[i], Gold, 0f, Mathf.Min(1f, k * 3f) * (1f - k * 0.3f));
            }
            transform.position = Vector3.Lerp(a, b, 0.6f);
            lamp.intensity = 5f * p * beat;
        }

        /// <summary>劍打到地上：劍上的光全部放出去</summary>
        public void Release() { Destroy(gameObject); }
    }

    // 第 14 批：原本從地底衝出來的金龍拿掉了，劍打到之後的特效改在 DragonSealFx.cs（盤龍紋章、龍爪痕、龍珠）
}
