using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新職業不用詠唱的技能：弓箭手、刺客、斧師全部，白魔法師的聖域、守護之光。
    /// UseSwordSkill 做完共同的準備（找目標、轉向、扣 SP、開始冷卻、頭上喊招式名）之後呼叫。
    /// 物理技能用 ATK（打得到就有傷害、保留爆擊），白魔法師用魔力。白魔法師要詠唱的三招在 JobMagic.cs。
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>光魔法的顏色：莉雅是藍白色的星光（第 31 批）</summary>
        Color HolyCol { get { return StarLight ? Star : new Color(1f, 0.88f, 0.45f); } }
        static readonly Color ArrowCol = new Color(0.85f, 1f, 0.75f), LeafCol = new Color(0.55f, 1f, 0.45f), FireArrowCol = new Color(1f, 0.5f, 0.15f),
            ShadowCol = new Color(0.62f, 0.35f, 0.95f), FrostCol = new Color(0.6f, 0.9f, 1f),
            AxeCol = new Color(1f, 0.6f, 0.3f), RageCol = new Color(1f, 0.3f, 0.2f);

        bool UseJobSkill(int i, int lv, float mult, Monster t, Vector3 dir, Vector3 o, SkillInfo info)
        {
            Element el = Elements.OfSkill(i);
            switch ((SkillId)i)
            {
                // ───────── 弓箭手 ─────────
                case SkillId.DoubleShot:
                {
                    // 連射兩箭（間隔 0.12 秒）；沒有目標就往前射，打第一隻擋在路上的怪
                    atkKind = "shoot"; attackAnim = 0.5f;
                    Monster tt = t != null ? t : FirstInLine(o, dir, info.reach, 0.8f);
                    for (int k = 0; k < 2; k++)
                    {
                        float side = k == 0 ? -0.15f : 0.15f;
                        SpellVfx.After(k * 0.12f, () =>
                        {
                            if (this == null || IsDead) return;
                            Vector3 from = ChestPos + dir * 0.5f + Vector3.Cross(Vector3.up, dir) * side;
                            Vector3 to = tt != null && !tt.IsDead ? BodyPos(tt) : o + dir * info.reach + Vector3.up * 1.2f;
                            float fly = Arrow(from, to, ArrowCol, 0.1f);
                            SpellVfx.After(fly, () =>
                            {
                                if (tt == null || tt.IsDead) return;
                                SkillFx.HitSpark(BodyPos(tt), false);
                                SwordHit(tt, mult, dir, 0.3f, false, el);
                            });
                        });
                    }
                    break;
                }
                case SkillId.ArrowRain:
                {
                    // 朝天射一箭 → 目標周圍降下 5 波箭雨（每 0.15 秒一波）
                    atkKind = "shoot"; attackAnim = 0.5f;
                    Vector3 c = t != null ? Flat(t.transform.position) : o + dir * 6f;
                    float r = info.radius;
                    FxStreak.Spawn(ChestPos, ChestPos + Vector3.up * 8f, ArrowCol, 0.12f, 0.25f);
                    SkillFx.Shockwave(c, LeafCol, r * 0.9f, r, 1.1f);
                    for (int w = 0; w < 5; w++)
                    {
                        SpellVfx.After(0.35f + w * 0.15f, () =>
                        {
                            if (this == null || IsDead) return;
                            for (int k = 0; k < 6; k++)
                            {
                                Vector2 rp = Random.insideUnitCircle * r;
                                Vector3 g = c + new Vector3(rp.x, 0f, rp.y);
                                PowerFx.Arrow(g + new Vector3(0.9f, 8f, 0.4f), g + Vector3.up * 0.3f, 0.17f, k % 2 == 0 ? ArrowCol : LeafCol, 1.7f);
                            }
                            SkillFx.Burst(c + Vector3.up * 0.3f, LeafCol, 14, 3f, 0.12f, 0.4f, 0.5f, false, true, true, r * 0.7f);
                            foreach (var m in MonstersNear(c, r)) SwordHit(m, mult, Vector3.zero, 0f, false, el);
                        });
                    }
                    break;
                }
                case SkillId.ImpactArrow:
                {
                    // 一支粗大的重箭：打中後爆開，周圍 2 公尺的怪被炸飛、硬直
                    atkKind = "shoot"; attackAnim = 0.5f;
                    Monster tt = t != null ? t : FirstInLine(o, dir, info.reach, 0.9f);
                    Vector3 from = ChestPos + dir * 0.5f;
                    Vector3 to = tt != null ? BodyPos(tt) : o + dir * info.reach + Vector3.up * 1.2f;
                    float fly = Arrow(from, to, new Color(1f, 0.95f, 0.7f), 0.22f);
                    SkillFx.Glow(from, Color.white, 0.6f, 2.2f, 0.2f);
                    SpellVfx.After(fly, () =>
                    {
                        if (this == null || IsDead) return;
                        Vector3 c = tt != null ? Flat(tt.transform.position) : Flat(to);
                        SkillSound.Finish(SkillId.ImpactArrow, c);
                        SkillFx.Shockwave(c, new Color(1f, 0.95f, 0.7f), 0.3f, info.radius * 2.4f, 0.35f);
                        SkillFx.Burst(c + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.6f), 30, 10f, 0.16f, 0.4f, 1f, false, true);
                        SkillFx.Flash(c + Vector3.up, Color.white, 8f, 4f, 0.3f);
                        SkillFx.Shake(0.2f, 0.2f);
                        foreach (var m in MonstersNear(c, info.radius))
                        {
                            Vector3 away = Flat(m.transform.position - c);
                            SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 4f, true, el);
                        }
                    });
                    break;
                }
                case SkillId.FlameArrow:
                {
                    // 燃燒的箭直線貫穿 14 公尺，路線上的怪依距離先後被打中、身上爆火花
                    atkKind = "shoot"; attackAnim = 0.5f;
                    float len = info.reach, fly = 0.35f;
                    Vector3 from = ChestPos + dir * 0.5f, to = o + dir * len + Vector3.up * 1.2f;
                    PowerFx.Arrow(from, to, fly, FireArrowCol, 2.6f);
                    PowerFx.Bolt(from, to, fly, FireArrowCol, 0.7f);
                    SkillFx.FireTrail(from, to, fly);
                    SkillFx.Flash(from, FireArrowCol, 8f, 4f, 0.3f);
                    foreach (var m in MonstersInLine(o, dir, len, info.radius))
                    {
                        var mm = m;
                        float along = Vector3.Dot(Flat(m.transform.position - o), dir);
                        SpellVfx.After(fly * Mathf.Clamp01(along / len), () =>
                        {
                            if (mm == null || mm.IsDead) return;
                            SkillFx.Burst(BodyPos(mm), FireArrowCol, 18, 6f, 0.18f, 0.45f, -0.5f, false, true);
                            SwordHit(mm, mult, dir, 0.8f, false, el);
                        });
                    }
                    break;
                }
                case SkillId.StarfallArrows:
                {
                    // 奧義：光柱標記 → 光之箭雨連降 3 波（每 0.45 秒），最後一波擊飛
                    atkKind = "shoot"; attackAnim = 0.6f;
                    Vector3 c = t != null ? Flat(t.transform.position) : o + dir * 6f;
                    float r = info.radius;
                    FxPillar.Spawn(c, HolyCol, 2f, 16f, 1.6f);
                    FxQuad.Spawn(SkillFx.Rune, c + Vector3.up * 0.02f, HolyCol, r * 2f, r * 2.3f, 1.6f, true, true, 90f);
                    for (int w = 0; w < 3; w++)
                    {
                        int ww = w;
                        SpellVfx.After(0.4f + w * 0.45f, () =>
                        {
                            if (this == null || IsDead) return;
                            for (int k = 0; k < 14; k++)
                            {
                                Vector2 rp = Random.insideUnitCircle * r;
                                Vector3 g = c + new Vector3(rp.x, 0f, rp.y);
                                PowerFx.Arrow(g + new Vector3(1.2f, 11f, 0.6f), g + Vector3.up * 0.4f, 0.2f, k % 3 == 0 ? Color.white : HolyCol, 2.2f);
                            }
                            SkillFx.Shockwave(c, HolyCol, 0.5f, r * 2.2f, 0.4f);
                            SkillFx.Burst(c + Vector3.up * 0.5f, HolyCol, 50, 9f, 0.18f, 0.6f, 0.8f, false, true, true, r * 0.6f);
                            SkillFx.Flash(c + Vector3.up * 3f, HolyCol, 18f, 6f, 0.4f);
                            SkillFx.Shake(ww == 2 ? 0.5f : 0.2f, 0.3f);
                            foreach (var m in MonstersNear(c, r))
                            {
                                Vector3 away = Flat(m.transform.position - c);
                                SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, ww == 2 ? 3f : 0f, ww == 2, el);
                            }
                        });
                    }
                    break;
                }

                // ───────── 刺客 ─────────
                case SkillId.ShadowStrike:
                {
                    // 瞬移到目標背後刺一刀（紫色殘影），打中硬直
                    atkKind = "slash"; attackAnim = 0.35f;
                    Vector3 from = transform.position;
                    Vector3 tp = Flat(t.transform.position);
                    Vector3 to = SafeSpot(tp + dir * (1.1f + t.data.scale * 0.4f));
                    transform.position = to;
                    FaceNow(tp);
                    SwordArtsFx.CloneStreak(from + Vector3.up, to + Vector3.up);
                    SkillFxEx.DanceStrike(from, to, BodyPos(t));
                    SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -30f), 2.2f, 0.45f, 150f, ShadowCol, 0.3f);
                    SkillFx.Burst(BodyPos(t), ShadowCol, 20, 6f, 0.16f, 0.4f, 0f, false, true);
                    SwordHit(t, mult, -dir, 1.2f, true, el);
                    break;
                }
                case SkillId.VenomFang:
                {
                    // 往前方連刺 5 下（每 0.1 秒），扇形內的怪每下都會被打
                    atkKind = "slash"; attackAnim = 0.6f;
                    for (int k = 0; k < 5; k++)
                    {
                        int kk = k;
                        SpellVfx.After(kk * 0.1f, () =>
                        {
                            if (this == null || IsDead) return;
                            atkKind = kk % 2 == 0 ? "slash" : "slash2"; attackAnim = 0.12f;
                            SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)), 2f, 0.25f, 100f, LeafCol, 0.18f);
                            foreach (var m in MonstersInCone(transform.position, transform.forward, info.radius, 60f))
                            {
                                SkillFx.Burst(BodyPos(m), LeafCol, 6, 3f, 0.12f, 0.3f, -0.3f, false, true);
                                SwordHit(m, mult, transform.forward, 0.15f, kk == 4, el);
                            }
                        });
                    }
                    break;
                }
                case SkillId.SpinBlade:
                {
                    // 雙刃轉兩圈（間隔 0.2 秒），周圍的怪每圈都被打、往外推
                    atkKind = "spin"; attackAnim = 0.55f;
                    for (int k = 0; k < 2; k++)
                    {
                        SpellVfx.After(k * 0.2f, () =>
                        {
                            if (this == null || IsDead) return;
                            Vector3 c = transform.position;
                            SlashVfx.Play(ChestPos, transform.rotation, info.radius, 0.45f, 360f, new Color(0.85f, 0.75f, 1f), 0.3f);
                            SkillFx.Shockwave(c, ShadowCol, 0.3f, info.radius * 2f, 0.3f);
                            foreach (var m in MonstersNear(c, info.radius))
                            {
                                Vector3 away = Flat(m.transform.position - c);
                                SkillFx.HitSpark(BodyPos(m), false);
                                SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 0.6f, false, el);
                            }
                        });
                    }
                    break;
                }
                case SkillId.FrostShuriken:
                {
                    // 扇形擲出 3 枚冰手裏劍（−15°、0°、+15°），各自貫穿 10 公尺
                    atkKind = "slash2"; attackAnim = 0.4f;
                    float len = info.reach, fly = 0.3f;
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 d = Quaternion.Euler(0f, k * 15f, 0f) * dir;
                        Vector3 from = ChestPos + d * 0.5f, to = o + d * len + Vector3.up * 1.2f;
                        PowerFx.Knife(from, to, fly, FrostCol, 1.2f);
                        SkillFx.Trail(from, to, fly, FrostCol, 0.22f, 12f);
                        foreach (var m in MonstersInLine(o, d, len, info.radius))
                        {
                            var mm = m;
                            Vector3 dd = d;
                            float along = Vector3.Dot(Flat(m.transform.position - o), d);
                            SpellVfx.After(fly * Mathf.Clamp01(along / len), () =>
                            {
                                if (mm == null || mm.IsDead) return;
                                SkillFx.Burst(BodyPos(mm), FrostCol, 14, 5f, 0.15f, 0.4f, 0.5f, false, true);
                                SwordHit(mm, mult, dd, 0.4f, false, el);
                            });
                        }
                    }
                    break;
                }
                case SkillId.ThousandShadows:
                    StartCoroutine(ThousandShadows(t, mult, info.radius));   // 奧義：施放中無敵
                    break;

                // ───────── 斧師 ─────────
                case SkillId.WhirlAxe:
                {
                    // 掄斧轉 3 圈（每 0.2 秒）捲起旋風，周圍的怪每圈都被打
                    atkKind = "spin"; attackAnim = 0.7f;
                    SkillFx.Swirl(o, LeafCol, info.radius, 0.7f);
                    for (int k = 0; k < 3; k++)
                    {
                        SpellVfx.After(k * 0.2f, () =>
                        {
                            if (this == null || IsDead) return;
                            Vector3 c = transform.position;
                            SlashVfx.Play(ChestPos + Vector3.down * 0.3f, transform.rotation, info.radius, 0.6f, 360f, AxeCol, 0.3f);
                            SkillFx.Shockwave(c, LeafCol, 0.4f, info.radius * 2f, 0.3f);
                            foreach (var m in MonstersNear(c, info.radius))
                            {
                                Vector3 away = Flat(m.transform.position - c);
                                SkillFx.HitSpark(BodyPos(m), true);
                                SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 0.5f, false, el);
                            }
                        });
                    }
                    break;
                }
                case SkillId.EarthCrush:
                {
                    // 往前小跳，落地重砸：地裂、碎石，周圍的怪硬直
                    atkKind = "heavy"; attackAnim = 0.6f;
                    Vector3 dest = SafeSpot(t != null && FlatDist(t.transform.position, o) < info.reach ? t.transform.position - dir * 1.0f : o + dir * 1.5f);
                    float r = info.radius;
                    SkillFxEx.LeapDust(o);
                    FxLeap.Start(transform, dest, 0.3f, 1.6f, () =>
                    {
                        if (this == null || IsDead) return;
                        Vector3 c = transform.position + dir * 0.6f;
                        SkillFxEx.SkySlam(c, r);
                        foreach (var m in MonstersNear(c, r + 0.2f))
                        {
                            Vector3 away = Flat(m.transform.position - c);
                            SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 1.5f, true, el);
                        }
                    });
                    break;
                }
                case SkillId.FlameAxe:
                {
                    // 燃燒的斧頭往前大範圍劈下（左右 65 度、3.4 公尺），前方爆火
                    atkKind = "heavy"; attackAnim = 0.55f;
                    SpellVfx.After(0.18f, () =>
                    {
                        if (this == null || IsDead) return;
                        SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -80f), info.radius, 0.8f, 170f, FireArrowCol, 0.4f);
                        SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, -80f), info.radius + 0.3f, 0.3f, 160f, new Color(1f, 0.9f, 0.5f), 0.3f);
                        SkillFx.FireExplosion(transform.position + transform.forward * 2f + Vector3.up * 0.4f);
                        SkillFx.Shake(0.25f, 0.2f);
                        foreach (var m in MonstersInCone(transform.position, transform.forward, info.radius, 65f))
                            SwordHit(m, mult, Flat(m.transform.position - transform.position), 2f, true, el);
                    });
                    break;
                }
                case SkillId.WarCry:
                {
                    // 怒吼 10 秒：ATK +30%、受到的傷害 −20%；周圍 4 公尺的怪嚇到硬直
                    atkKind = "heavy"; attackAnim = 0.5f;
                    warCryT = 10f;
                    PowerFx.Aura(o, RageCol, 0.9f, 1.3f, 3.2f, 1.1f, transform);
                    PowerFx.Aura(o, RageCol, 1f, info.radius, 1.4f, 0.55f);
                    SkillFx.Shockwave(o, RageCol, 0.5f, info.radius * 2.4f, 0.5f);
                    SkillFx.Shockwave(o, new Color(1f, 0.7f, 0.3f), 0.3f, info.radius * 1.6f, 0.35f);
                    SkillFx.Burst(o + Vector3.up * 1.2f, RageCol, 40, 7f, 0.2f, 0.6f, -0.3f, true);
                    SkillFx.Flash(o + Vector3.up * 1.5f, RageCol, 10f, 5f, 0.5f);
                    SkillFx.Shake(0.2f, 0.3f);
                    FloatingText.Spawn(HeadPos + Vector3.up * 0.6f, "ATK +30%", RageCol);
                    foreach (var m in MonstersNear(o, info.radius)) m.Knockback(Flat(m.transform.position - o), 0.4f, true);
                    break;
                }
                case SkillId.SkyfallAxe:
                {
                    // 奧義：高高躍起往目標劈下，天崩地裂（光柱、三圈衝擊波），周圍 6 公尺擊飛
                    atkKind = "heavy"; attackAnim = 0.9f;
                    Vector3 dest = SafeSpot(t != null ? t.transform.position - dir * 0.8f : o + dir * 4f);
                    float r = info.radius;
                    SkillFxEx.LeapDust(o);
                    FxPillar.Spawn(o, HolyCol, 1.2f, 8f, 0.5f);
                    FxLeap.Start(transform, dest, 0.5f, 4.5f, () =>
                    {
                        if (this == null || IsDead) return;
                        Vector3 c = transform.position + dir * 0.8f;
                        SkillFxEx.SkySlam(c, r * 0.7f);
                        FxPillar.Spawn(c, HolyCol, 4f, 22f, 0.9f);
                        SkillFx.Shockwave(c, HolyCol, 0.8f, r * 2.6f, 0.6f);
                        SkillFx.Shockwave(c, Color.white, 0.5f, r * 1.8f, 0.4f);
                        SkillFx.Burst(c + Vector3.up, HolyCol, 90, 14f, 0.2f, 0.8f, 1f, false, true, true, 1f);
                        SkillFx.Flash(c + Vector3.up * 3f, HolyCol, 24f, 8f, 0.7f);
                        SkillFx.Shake(0.7f, 0.5f);
                        foreach (var m in MonstersNear(c, r))
                        {
                            Vector3 away = Flat(m.transform.position - c);
                            SwordHit(m, mult, away.sqrMagnitude > 0.01f ? away : dir, 3f, true, el);
                        }
                    });
                    break;
                }

                // ───────── 白魔法師（不用詠唱的兩招）─────────
                case SkillId.Sanctuary:
                {
                    // 腳下展開光之領域 6 秒：每 0.5 秒打一次敵人；自己站在裡面每次回復 2% HP
                    atkKind = "cast"; attackAnim = 0.5f;
                    Vector3 c = o;
                    float r = info.radius, magic = SkillDatabase.MagicMultiplier(i, lv);
                    FxQuad.Spawn(SkillFx.Rune, c + Vector3.up * 0.02f, HolyCol, r * 2f, r * 2.1f, 6f, true, true, 30f);
                    SkillFx.Shockwave(c, HolyCol, 0.4f, r * 2f, 0.5f);
                    FxPillar.Spawn(c, HolyCol, r * 0.8f, 6f, 0.6f);
                    for (int k = 1; k <= 12; k++)
                    {
                        SpellVfx.After(k * 0.5f, () =>
                        {
                            if (this == null || IsDead) return;
                            SkillFx.Burst(c + Vector3.up * 0.2f, HolyCol, 10, 2f, 0.14f, 0.8f, -0.6f, true, false, true, r * 0.8f);
                            if (Kit != null) KitFx.LightRain(c, r);
                            foreach (var m in MonstersNear(c, r)) Combat.PlayerMagicHitMonster(this, m, magic, el);
                            foreach (var o in Members) if (!o.IsDead && FlatDist(o.transform.position, c) <= r) o.HealHp(Mathf.Max(1, Mathf.RoundToInt(o.stats.MaxHP * 0.02f * MendPower)));   // 站在裡面的夥伴也會回復（第 31 批）
                        });
                    }
                    break;
                }
                case SkillId.GuardLight:
                {
                    // 光之護盾 15 秒：受到的傷害 −30%，馬上回復 10% HP
                    atkKind = "cast"; attackAnim = 0.5f;
                    foreach (var mate in Members)   // 8 公尺內的夥伴一起（第 31 批）
                    {
                        if (mate == this || mate.IsDead || FlatDist(mate.transform.position, o) > 8f) continue;
                        mate.guardT = 15f;
                        mate.HealHp(Mathf.Max(1, mate.stats.MaxHP / 10));
                        SkillFx.Glow(mate.ChestPos, HolyCol, 1f, 4f, 0.5f);
                        SkillFx.Shockwave(mate.transform.position, HolyCol, 0.3f, 2.4f, 0.5f);
                    }
                    guardT = 15f;
                    SkillFx.Heal(o);
                    SkillFx.Shockwave(o, HolyCol, 0.3f, 3f, 0.5f);
                    SkillFx.Glow(ChestPos, HolyCol, 1f, 4f, 0.5f);
                    FxPillar.Spawn(o, HolyCol, 1.4f, 7f, 0.6f);
                    HealHp(Mathf.Max(1, stats.MaxHP / 10));
                    FloatingText.Spawn(HeadPos + Vector3.up * 0.6f, "守護 15 秒", HolyCol);
                    break;
                }
                default:
                    return false;
            }
            return true;
        }

        /// <summary>千影殺：化成殘影在 6 公尺內的怪之間連斬 12 刀（越來越快），最後爆開打周圍 4 公尺（3 倍）</summary>
        IEnumerator ThousandShadows(Monster first, float mult, float range)
        {
            BeginSuper(2.6f);
            Vector3 o = Flat(transform.position);
            SwordArtsFx.SplitFlash(transform.position + Vector3.up);
            SkillFx.Shockwave(o, ShadowCol, 0.4f, 6f, 0.5f);
            for (float w = 0f; w < 0.25f && !SuperStop; w += Time.deltaTime) yield return null;
            var list = MonstersNear(o, range);
            list.Remove(first);
            list.Insert(0, first);
            for (int k = 0; k < 12 && !SuperStop; k++)
            {
                Monster m = null;
                for (int j = 0; j < list.Count && m == null; j++)
                {
                    var c = list[(k + j) % list.Count];
                    if (c != null && !c.IsDead) m = c;
                }
                if (m == null) break;
                Vector3 from = transform.position;
                Vector3 mp = Flat(m.transform.position);
                Vector3 to = SafeSpot(mp + Quaternion.Euler(0f, k * 137f, 0f) * Vector3.forward * (1.2f + m.data.scale * 0.4f));
                transform.position = to;
                FaceNow(mp);
                atkKind = k % 2 == 0 ? "slash" : "slash2"; attackAnim = 0.15f;
                if (model3d != null) SwordArtsFx.Afterimage(model3d, k);
                SkillFxEx.DanceStrike(from, to, BodyPos(m));
                SlashVfx.Play(ChestPos, transform.rotation * Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)), 2f, 0.35f, 150f, ShadowCol, 0.22f);
                SwordHit(m, mult, Flat(mp - to), 0.3f, false, Element.Dark);
                float gap = Mathf.Lerp(0.14f, 0.07f, k / 11f);
                for (float w = 0f; w < gap && !SuperStop; w += Time.deltaTime) yield return null;
            }
            if (!SuperStop)
            {
                Vector3 c = Flat(transform.position);
                atkKind = "spin"; attackAnim = 0.4f;
                SwordArtsFx.BunshinFinish(c);
                SkillSound.Finish(SkillId.ThousandShadows, c);
                SkillFx.Shockwave(c, ShadowCol, 0.5f, 9f, 0.5f);
                SkillFx.Burst(c + Vector3.up, ShadowCol, 70, 12f, 0.2f, 0.7f, 0f, false, true, true, 1f);
                SkillFx.Shake(0.5f, 0.4f);
                foreach (var m in MonstersNear(c, 4f)) SwordHit(m, mult * 3f, Flat(m.transform.position - c), 2.5f, true, Element.Dark);
            }
            for (float w = 0f; w < 0.2f && !SuperStop; w += Time.deltaTime) yield return null;
            EndSuper();
        }

        /// <summary>箭的樣子：一道細光＋白色拖尾；回傳飛行秒數</summary>
        static float Arrow(Vector3 from, Vector3 to, Color c, float width)
        {
            float fly = Mathf.Clamp(Vector3.Distance(from, to) / 30f, 0.05f, 0.4f);
            PowerFx.Arrow(from, to, fly, c, 1.1f + width * 5f);
            SkillFx.Trail(from, to, fly, Color.white, width, 8f);
            return fly;
        }

        /// <summary>從 origin 沿 dir 最先碰到的怪（沒有就 null）</summary>
        static Monster FirstInLine(Vector3 origin, Vector3 dir, float len, float halfWidth)
        {
            Monster best = null;
            float bestA = float.MaxValue;
            foreach (var m in MonstersInLine(origin, dir, len, halfWidth))
            {
                float a = Vector3.Dot(Flat(m.transform.position - origin), dir);
                if (a < bestA) { bestA = a; best = m; }
            }
            return best;
        }

        /// <summary>c 前方 r 公尺、左右 deg 度內活著的怪（先抄一份）</summary>
        static List<Monster> MonstersInCone(Vector3 c, Vector3 fwd, float r, float deg)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = Flat(m.transform.position - c);
                float d = to.magnitude;
                if (d > r + m.data.scale * 0.5f) continue;
                if (d > 0.6f && Vector3.Angle(fwd, to) > deg) continue;
                list.Add(m);
            }
            return list;
        }
    }
}
