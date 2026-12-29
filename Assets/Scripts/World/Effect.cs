using UnityEngine;

namespace AstralJourney
{
    /// <summary>一次性的簡單特效：擴散的衝擊波，或往上升的光柱（升級）。</summary>
    public static class Effect
    {
        /// <param name="ring">true = 地上一圈往外擴；false = 一圈氣場往上燒</param>
        public static void Pulse(Vector3 pos, Color color, float size, float duration, bool ring)
        {
            SkillFx.Shockwave(pos, color, 0.3f, size * (ring ? 0.5f : 0.9f), duration * 0.7f);
            if (ring) return;
            PowerFx.Aura(pos, color, size * 0.32f, size * 0.52f, size * 1.1f, duration);
            FxPillar.Spawn(pos, color, size * 0.7f, size * 3f, duration);
            SkillFx.Burst(pos + Vector3.up * 0.2f, color, 34, 3.4f, 0.2f, duration * 1.3f, -0.35f, true, false, true, size * 0.35f);
        }
    }
}
