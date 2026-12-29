using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 白魔法師要詠唱的魔法：神聖之光、淨化之雨、審判。詠唱完由 Magic.Release 轉過來；不是這三招就交給 MagicEx（魔法師新魔法）。
    /// 一定命中、不會爆擊、只扣怪物一半 DEF（Combat.PlayerMagicHitMonster）。
    /// </summary>
    public static class JobMagic
    {
        static readonly Color Gold = new Color(1f, 0.88f, 0.45f), PaleGold = new Color(1f, 0.96f, 0.78f), Water = new Color(0.55f, 0.85f, 1f);

        public static void Release(PlayerController p, int skill, int lv, Monster target, float mult)
        {
            if (p.Kit != null && KitFx.Release(p, skill, target, mult)) return;      // 新故事的星光魔法（第 33 批）
            var info = SkillDatabase.Get(skill);
            Color Holy = p.StarLight ? PlayerController.Star : Gold, PaleHoly = p.StarLight ? PlayerController.PaleStar : PaleGold;   // 莉雅：藍白色的星光（第 31 批）
            Vector3 c = target.transform.position; c.y = 0f;
            switch ((SkillId)skill)
            {
                case SkillId.HolyLight:
                {
                    // 一道光柱打在目標身上：金白光柱、閃光、往上飄的光點
                    FxPillar.Spawn(c, Holy, 1.3f, 12f, 0.55f);
                    FxPillar.Spawn(c, Color.white, 0.5f, 12f, 0.4f);
                    SkillFx.Shockwave(c, Holy, 0.3f, 2.6f, 0.35f);
                    Vector3 at = c + Vector3.up * Mathf.Max(0.6f, target.Height * 0.5f);
                    SkillFx.Glow(at, PaleHoly, 0.8f, 3f, 0.25f);
                    SkillFx.Burst(at, Holy, 18, 4f, 0.15f, 0.6f, -0.8f, true);
                    SkillFx.Flash(at + Vector3.up, Holy, 8f, 4f, 0.3f);
                    Hit(p, target, mult, skill);
                    break;
                }
                case SkillId.PurifyRain:
                {
                    // 目標周圍降下 3 波聖水（每 0.3 秒），每波打一次範圍內的怪
                    float r = info.radius;
                    SkillFx.Shockwave(c, Water, r * 0.9f, r, 1.0f);
                    for (int w = 0; w < 3; w++)
                    {
                        SpellVfx.After(w * 0.3f, () =>
                        {
                            if (p == null || p.IsDead) return;
                            for (int k = 0; k < 10; k++)
                            {
                                Vector2 rp = Random.insideUnitCircle * r;
                                Vector3 g = c + new Vector3(rp.x, 0f, rp.y);
                                FxStreak.Spawn(g + Vector3.up * 6f, g, k % 2 == 0 ? Water : Color.white, 0.07f, 0.2f);
                            }
                            SkillFx.Shockwave(c, Water, 0.4f, r * 2f, 0.35f);
                            SkillFx.Burst(c + Vector3.up * 0.2f, Water, 24, 4f, 0.14f, 0.5f, 1.5f, true, false, true, r * 0.7f);
                            foreach (var m in Near(c, r)) Hit(p, m, mult, skill);
                        });
                    }
                    break;
                }
                case SkillId.Judgment:
                {
                    // 白魔法師奧義：地上金色法陣 → 0.4 秒後 8 道光劍從天而降圍成一圈，中間一道巨大光柱，範圍內的怪全部被打
                    float r = info.radius;
                    FxQuad.Spawn(SkillFx.Rune, c + Vector3.up * 0.02f, Holy, r * 2f, r * 2.4f, 1.3f, true, true, 100f);
                    SkillFx.Shake(0.15f, 0.3f);
                    SpellVfx.After(0.4f, () =>
                    {
                        for (int k = 0; k < 8; k++)
                        {
                            float a = k * 45f * Mathf.Deg2Rad;
                            Vector3 g = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.65f;
                            FxStreak.Spawn(g + Vector3.up * 14f, g, PaleHoly, 0.5f, 0.35f);
                            FxPillar.Spawn(g, Holy, 1.2f, 14f, 0.9f);
                        }
                        FxPillar.Spawn(c, Color.white, 5f, 30f, 1.0f);
                        SkillFx.Shockwave(c, Holy, 1f, r * 2.6f, 0.6f);
                        SkillFx.Shockwave(c, Color.white, 0.6f, r * 1.6f, 0.35f);
                        SkillFx.Glow(c + Vector3.up * 2f, PaleHoly, 2f, r * 2.6f, 0.6f);
                        SkillFx.Burst(c + Vector3.up * 1.5f, Holy, 140, 18f, 0.2f, 0.9f, 0f, false, true, true, 1f);
                        SkillFx.Flash(c + Vector3.up * 4f, Holy, 40f, 10f, 0.9f);
                        SkillFx.Shake(0.7f, 0.6f);
                        if (p == null || p.IsDead) return;
                        foreach (var m in Near(c, r))
                        {
                            SkillFx.Glow(m.transform.position + Vector3.up, PaleHoly, 0.6f, 2.4f, 0.2f);
                            Hit(p, m, mult, skill);
                        }
                    });
                    break;
                }
                default:
                    MagicEx.Release(p, skill, lv, target, mult);   // 魔法師新魔法（MagicEx.cs）
                    break;
            }
        }

        static void Hit(PlayerController p, Monster m, float mult, int skill)
        {
            Combat.PlayerMagicHitMonster(p, m, mult, Elements.OfSkill(skill));
        }

        static List<Monster> Near(Vector3 c, float r)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = m.transform.position - c; d.y = 0f;
                if (d.magnitude <= r + m.data.scale * 0.3f) list.Add(m);
            }
            return list;
        }
    }
}
