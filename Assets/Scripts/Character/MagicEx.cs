using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 魔法師新魔法（冰河突刺、連鎖閃電、隕石召喚、終焉新星）放出後的效果和打中判定。
    /// 詠唱、扣 SP、冷卻跟原本的元素魔法一樣由 PlayerController 處理；Magic.Release 遇到新魔法時轉到這裡。
    /// </summary>
    public static class MagicEx
    {
        public static void Release(PlayerController p, int skill, int lv, Monster target, float mult)
        {
            var info = SkillDatabase.Get(skill);
            Vector3 o = p.transform.position;
            Vector3 tpos = target.transform.position;
            Vector3 dir = tpos - o; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : p.transform.forward;

            switch ((SkillId)skill)
            {
                case SkillId.GlacialSpike:
                {
                    // 冰刺從腳前一路往目標竄出，一直到目標後面 3 公尺（每 0.05 秒一根），碰到的怪各被打一次
                    float dist = new Vector2(tpos.x - o.x, tpos.z - o.z).magnitude;
                    float len = Mathf.Clamp(dist + 3f, 6f, 13f);
                    int n = Mathf.RoundToInt(len / 1.1f);
                    var hit = new HashSet<Monster>();
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    for (int k = 0; k < n; k++)
                    {
                        int kk = k;
                        SpellVfx.After(kk * 0.05f, () =>
                        {
                            Vector3 pos = o + dir * (1.2f + kk * 1.1f) + side * Random.Range(-0.35f, 0.35f);
                            SkillFxEx.IceSpike(pos, 0.8f + 0.5f * kk / Mathf.Max(1, n - 1));
                            foreach (var m in InRadius(pos, info.radius))
                                if (hit.Add(m)) Hit(p, m, mult, skill);
                        });
                    }
                    SkillFx.Shake(0.15f, 0.5f);
                    break;
                }
                case SkillId.ChainLightning:
                {
                    // 從手上劈到目標，再跳到 6 公尺內還沒被打過的最近的怪，最多 4+Lv/2 隻；每跳一次傷害少 10%
                    int count = 4 + lv / 2;
                    Chain(p, 0, count, p.HeadPos - Vector3.up * 0.9f + dir * 0.5f, target, mult, new HashSet<Monster>(), info.radius);
                    break;
                }
                case SkillId.Meteor:
                {
                    // 上空出現魔法陣 → 0.3 秒後隕石從天上斜斜砸下（0.85 秒）→ 落地大爆炸，周圍 5 公尺的怪全部被打飛
                    float radius = info.radius;
                    SkillFxEx.MeteorSign(tpos, 1.3f);
                    SpellVfx.After(0.3f, () => SkillFxEx.MeteorFall(tpos, 0.85f, () =>
                    {
                        SkillFxEx.MeteorImpact(tpos, radius);
                        foreach (var m in InRadius(tpos, radius))
                        {
                            Hit(p, m, mult, skill);
                            Push(m, tpos, 2.5f);
                        }
                    }));
                    break;
                }
                case SkillId.Nova:
                {
                    // 以自己為中心：光柱 → 0.25 秒後光球膨脹、衝擊波 → 0.35 秒時 10 公尺內所有的怪受到巨大傷害
                    float radius = info.radius;
                    SkillFxEx.Nova(o, radius);
                    SpellVfx.After(0.35f, () =>
                    {
                        foreach (var m in InRadius(o, radius))
                        {
                            SkillFxEx.NovaHit(m.transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f));
                            Hit(p, m, mult, skill);
                            Push(m, o, 3f);
                        }
                    });
                    break;
                }
            }
        }

        static void Chain(PlayerController p, int k, int count, Vector3 from, Monster m, float mult, HashSet<Monster> hit, float jump)
        {
            if (p == null || p.IsDead || m == null || m.IsDead) return;
            hit.Add(m);
            Vector3 at = m.transform.position + Vector3.up * Mathf.Max(0.7f, m.Height * 0.55f);
            SkillFxEx.ChainArc(from, at);
            Hit(p, m, mult * Mathf.Pow(0.9f, k), (int)SkillId.ChainLightning);
            if (k + 1 >= count) return;
            Monster next = null;
            float best = jump;
            foreach (var c in Monster.All)
            {
                if (c == null || c.IsDead || hit.Contains(c)) continue;
                Vector3 d = c.transform.position - m.transform.position; d.y = 0f;
                if (d.magnitude <= best) { best = d.magnitude; next = c; }
            }
            if (next == null) return;
            SpellVfx.After(0.1f, () => Chain(p, k + 1, count, at, next, mult, hit, jump));
        }

        static void Hit(PlayerController p, Monster m, float mult, int skill)
        {
            if (p == null || p.IsDead || m == null || m.IsDead) return;
            Combat.PlayerMagicHitMonster(p, m, mult, Elements.OfSkill(skill));
        }

        /// <summary>從 center 往外推開（重擊：會打斷怪物出手並硬直）</summary>
        static void Push(Monster m, Vector3 center, float dist)
        {
            if (m == null || m.IsDead) return;
            Vector3 d = m.transform.position - center; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            m.Knockback(d, dist, true);
        }

        static List<Monster> InRadius(Vector3 c, float r)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = m.transform.position - c;
                d.y = 0f;
                if (d.magnitude <= r + m.data.scale * 0.3f) list.Add(m);
            }
            return list;
        }
    }
}
