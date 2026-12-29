using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 劍士新技能（劍氣波、天裂斬、亂舞斬、金龍破天斬）和數字鍵技能列（1～0）。
    /// 都是馬上放出（不用詠唱），用 ATK 算傷害（跟動作模式的普攻一樣：打得到就有傷害、保留爆擊）。
    /// 目標：目前的目標 → 滑鼠指著的怪 → 範圍內最近的怪；沒有目標時往面向的方向放（亂舞斬一定要有目標）。
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>技能列：數字鍵 1、2、…、9、0 依序對應的技能</summary>
        public static readonly SkillId[] SkillBar =
        {
            SkillId.CrescentWave, SkillId.SkyRend, SkillId.BladeDance, SkillId.GoldenDragon,
            SkillId.GlacialSpike, SkillId.ChainLightning, SkillId.Meteor, SkillId.Nova,
            SkillId.FlameBurst, SkillId.Heal,
        };

        static readonly GKey[] BarKeys = { GKey.N1, GKey.N2, GKey.N3, GKey.N4, GKey.N5, GKey.N6, GKey.N7, GKey.N8, GKey.N9, GKey.N0 };

        void HandleSkillBarKeys()
        {
            for (int k = 0; k < BarKeys.Length; k++)
                if (GameInput.KeyDown(BarKeys[k])) UseSkill((int)SkillBar[k]);
        }

        /// <summary>技能的目標：目前的目標 → 滑鼠指著的怪 → range 公尺內最近的怪（都要在 range 內）</summary>
        Monster SkillTarget(float range)
        {
            Monster t = target != null && !target.IsDead ? target : HoverMonster;
            if (t != null && (t.IsDead || FlatDist(t.transform.position, transform.position) > range)) t = null;
            if (t == null) t = NearestMonster(range);
            return t;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>瞬移、跳躍的落點：不出地圖、不卡在物件裡</summary>
        static Vector3 SafeSpot(Vector3 p)
        {
            p = WorldBuilder.ClampToMap(p);
            if (Obstacles.Blocked(p)) p = Obstacles.PushOut(p);
            return p;
        }

        void SwordHit(Monster m, float mult, Vector3 push, float pushDist, bool heavy, Element e = Element.None)
        {
            if (this == null || IsDead || m == null || m.IsDead) return;
            Combat.PlayerActionHit(this, m, mult, e);
            if (!m.IsDead) m.Knockback(push, pushDist, heavy);
        }

        static Vector3 BodyPos(Monster m) { return m.transform.position + Vector3.up * Mathf.Max(0.6f, m.Height * 0.5f); }

        /// <summary>劍士技能：放出成功就扣 SP、開始冷卻，回傳 true</summary>
        bool UseSwordSkill(int i, int lv, int cost)
        {
            var info = SkillDatabase.Get(i);
            float mult = SkillDatabase.SwordMultiplier(i, lv);
            bool need = (SkillId)i == SkillId.BladeDance && Kit == null || (SkillId)i == SkillId.Omnislash || JobDatabase.NeedsTarget(i);   // 這幾招一定要有目標（影襲、千影殺也是）
            Monster t = aimFree && !need ? null : SkillTarget(info.reach > 0f ? info.reach : 8f);
            if (need && t == null) { GameManager.Log("附近沒有敵人", Color.gray); return false; }

            if ((SkillId)i == SkillId.Revive && Fallen(14f) == null) { if (Mine) FloatingText.Spawn(HeadPos, "沒有人倒下", PaleStar); return false; }

            StandUp();
            hasMoveDest = false;
            pendingSkill = -1;
            KitBegin(i);
            Vector3 o = transform.position;
            Vector3 dir = t != null ? Flat(t.transform.position - o) : Flat(transform.forward);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            stats.sp -= cost;
            skillCd[i] = info.cooldown;
            FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, info.name.Split(' ')[0] + "!!", new Color(1f, 0.8f, 0.35f));

            if (Kit != null && UseKitSkill(i, lv, mult, dir, info)) return true;      // 新故事的招式（PlayerKit.cs）
            switch ((SkillId)i)
            {
                case SkillId.BunshinKen: StartCoroutine(BunshinKen(t, dir, mult)); break;       // 大劍技（SwordArts.cs）
                case SkillId.HuangLongKen: StartCoroutine(HuangLongKen(t, dir, mult)); break;
                case SkillId.Omnislash: StartCoroutine(Omnislash(t, mult)); break;
                case SkillId.CrescentWave:
                {
                    // 往前揮一刀，兩道新月劍氣直線飛出 11 公尺，路線上的怪依距離先後被打中
                    atkKind = "slash"; attackAnim = 0.3f;
                    SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -20f), 2.4f, 0.4f, 160f, new Color(0.75f, 0.9f, 1f), 0.3f);
                    float len = info.reach, fly = 0.45f;
                    SkillFxEx.CrescentWave(o + Vector3.up * 1.1f + dir * 0.8f, o + dir * len + Vector3.up * 1.1f, fly);
                    foreach (var m in MonstersInLine(o, dir, len, info.radius))
                    {
                        var mm = m;
                        float along = Vector3.Dot(Flat(m.transform.position - o), dir);
                        SpellVfx.After(fly * Mathf.Clamp01(along / len), () =>
                        {
                            if (mm == null || mm.IsDead) return;
                            SkillFxEx.WaveHit(BodyPos(mm));
                            SwordHit(mm, mult, dir, 1.2f, false);
                        });
                    }
                    break;
                }
                case SkillId.SkyRend:
                {
                    // 跳到目標面前（最遠 7 公尺，沒有目標就往前跳 4 公尺），落地重劈：範圍傷害＋擊退＋硬直
                    atkKind = "heavy"; attackAnim = 0.6f;
                    Vector3 dest = t != null ? t.transform.position - dir * 1.0f : o + dir * 4f;
                    if (FlatDist(dest, o) < 0.3f) dest = o;
                    dest = SafeSpot(dest);
                    float radius = info.radius;
                    SkillFxEx.LeapDust(o);
                    FxLeap.Start(transform, dest, 0.38f, 2.4f, () =>
                    {
                        if (this == null || IsDead) return;
                        Vector3 c = transform.position + dir * 0.8f;
                        SkillFxEx.SkySlam(c, radius);
                        foreach (var m in MonstersNear(c, radius + 0.3f))
                        {
                            Vector3 away = Flat(m.transform.position - c);
                            SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 2.5f, true);
                        }
                    });
                    break;
                }
                case SkillId.BladeDance:
                {
                    // 在 8 公尺內最多 5 隻怪之間瞬移，連砍 7 刀（每 0.14 秒一刀），最後一記 X 字斬打周圍 3 公尺
                    atkKind = "spin"; attackAnim = 1.1f;
                    var list = MonstersNear(o, info.reach);
                    list.Sort((a, b) => FlatDist(a.transform.position, o).CompareTo(FlatDist(b.transform.position, o)));
                    list.Remove(t);
                    list.Insert(0, t);   // 先砍目標
                    if (list.Count > 5) list.RemoveRange(5, list.Count - 5);
                    const int strikes = 7;
                    const float gap = 0.14f;
                    for (int k = 0; k < strikes; k++)
                    {
                        int kk = k;
                        SpellVfx.After(kk * gap, () =>
                        {
                            if (this == null || IsDead) return;
                            Monster m = null;
                            for (int j = 0; j < list.Count && m == null; j++)
                            {
                                var c = list[(kk + j) % list.Count];
                                if (c != null && !c.IsDead) m = c;
                            }
                            if (m == null) return;
                            Vector3 from = transform.position;
                            Vector3 mp = Flat(m.transform.position) + Vector3.up * transform.position.y;
                            Vector3 to = SafeSpot(mp + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 1.3f);
                            transform.position = to;
                            Vector3 face = Flat(mp - to);
                            if (face.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(face);
                            SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, Random.Range(-60f, 60f)), 1.8f, 0.3f, 140f, new Color(0.65f, 0.88f, 1f), 0.2f);
                            SkillFxEx.DanceStrike(from, to, BodyPos(m));
                            SwordHit(m, mult, face, 0.4f, false);
                        });
                    }
                    SpellVfx.After(strikes * gap + 0.05f, () =>
                    {
                        if (this == null || IsDead) return;
                        Vector3 c = transform.position + transform.forward * 1.2f;
                        SkillFxEx.DanceFinish(c);
                        SkillSound.Finish(SkillId.BladeDance, c);
                        foreach (var m in MonstersNear(c, 3f))
                            SwordHit(m, mult * 2f, Flat(m.transform.position - c), 2f, true);
                    });
                    break;
                }
                case SkillId.GoldenDragon:
                {
                    // 集氣 0.35 秒（金色光柱）→ 金龍往前飛 16 公尺，沿路撞到的怪各吃一次大傷害＋擊退
                    atkKind = "spin"; attackAnim = 0.8f;
                    SkillFxEx.DragonCharge(o);
                    var hit = new HashSet<Monster>();
                    float len = info.reach, width = info.radius;
                    SpellVfx.After(0.35f, () =>
                    {
                        if (this == null || IsDead) return;
                        atkKind = "heavy"; attackAnim = 0.5f;
                        SkillFxEx.Dragon(transform.position + dir * 0.8f, dir, len, head =>
                        {
                            if (this == null || IsDead) return;
                            foreach (var m in MonstersNear(head, width))
                            {
                                if (!hit.Add(m)) continue;
                                SkillFxEx.DragonHit(BodyPos(m));
                                SwordHit(m, mult, dir, 3f, true, Element.Light);
                            }
                        });
                    });
                    break;
                }
                default:
                    return UseJobSkill(i, lv, mult, t, dir, o, info);   // 弓箭手、刺客、斧師、白魔法師（PlayerJobSkills.cs）
            }
            return true;
        }

        /// <summary>c 周圍 r 公尺內活著的怪（先抄一份）</summary>
        static List<Monster> MonstersNear(Vector3 c, float r)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                if (FlatDist(m.transform.position, c) <= r + m.data.scale * 0.3f) list.Add(m);
            }
            return list;
        }

        /// <summary>從 origin 沿 dir 長 len、半寬 halfWidth 的直線範圍內活著的怪</summary>
        static List<Monster> MonstersInLine(Vector3 origin, Vector3 dir, float len, float halfWidth)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = Flat(m.transform.position - origin);
                float along = Vector3.Dot(d, dir);
                if (along < 0f || along > len) continue;
                if ((d - dir * along).magnitude <= halfWidth + m.data.scale * 0.3f) list.Add(m);
            }
            return list;
        }
    }
}
