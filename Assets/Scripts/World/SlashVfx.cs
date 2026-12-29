using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 劍光特效：一道弧形的手繪刀光（第 26 批）。沒有揮劍動作可以跟的時候用：其他職業、重斬、旋風、對戰的對手。
    /// 弧線在物件本地的水平面上、以 +z 為中心左右展開，先從一端劃到另一端，再碎開。
    /// 轉動物件可以做出斜劈（重斬的交叉十字）；sweep 接近 360 度就是繞身一圈的旋風（炎爆斬）。
    /// </summary>
    public class SlashVfx : FxInk
    {
        float life;

        /// <summary>
        /// center：弧線的圓心；rot：方向（+z 是弧線中間）；radius：半徑；width：最亮那一道的寬度；
        /// sweepDeg：弧線的角度；color：顏色；life：總秒數
        /// </summary>
        public static void Play(Vector3 center, Quaternion rot, float radius, float width, float sweepDeg, Color color, float life)
        {
            var v = new GameObject("Slash").AddComponent<SlashVfx>();
            v.transform.SetPositionAndRotation(center, rot);
            v.tone = BladeTone.From(color);
            v.life = Mathf.Max(0.12f, life);
            float inner = Mathf.Max(radius * 0.25f, radius - Mathf.Max(width * 2.0f, 0.8f)), outer = radius + Mathf.Max(width * 0.9f, 0.4f);
            v.AddLayer(Ink.ArcStrip("Slash", inner, outer, sweepDeg), sweepDeg > 250f ? Ink.Pick(InkKind.Flame, InkKind.Twin) : Ink.Any(), 8, false, color.a, 0.95f);
            v.LateUpdate();
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            float k = t / life;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * (1f + 0.15f * k);   // 微微擴散
            Paint(k / 0.35f * 1.15f, Mathf.Clamp01((k - 0.35f) / 0.65f));   // 前 35% 的時間從一端劃到另一端
        }
    }
}
