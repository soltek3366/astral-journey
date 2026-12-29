using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 元素魔法（火焰箭、冰凍箭、雷擊、旋風刃）：詠唱時的光、放出後的特效組合、打中判定。
    /// 詠唱、扣 SP、冷卻由 PlayerController 處理；SP、倍率、詠唱時間在 SkillDatabase。
    /// </summary>
    public static class Magic
    {
        public static readonly string[] AllFrames =
        {
            "Fire_01", "Fire_02", "Fire_03", "Fire_04", "Fire_05",
            "Ice_01", "Ice_02", "Ice_03", "Ice_04", "Ice_05",
            "Lightning_01", "Lightning_02", "Lightning_03", "Lightning_04", "Lightning_05",
            "Wind_01", "Wind_02", "Wind_03", "Wind_04", "Wind_05",
        };

        // 圖本身的朝向（度）：火球往右下飛、風刃往右上飛
        const float WindSlashAngle = 22f;

        public static Color ElementColor(string element)
        {
            switch (element)
            {
                case "Fire": return new Color(1f, 0.55f, 0.2f);
                case "Ice": return new Color(0.55f, 0.85f, 1f);
                case "Lightning": return new Color(0.78f, 0.82f, 1f);
                case "Arcane": return new Color(0.8f, 0.6f, 1f);
                case "Holy": return new Color(1f, 0.88f, 0.45f);    // 光屬性的新技能
                case "Dark": return new Color(0.62f, 0.38f, 0.95f); // 闇屬性的新技能
                default: return new Color(0.55f, 0.95f, 0.75f);
            }
        }

        static Vector3 Chest(Transform t) { return t.position + Vector3.up * 1.3f; }

        /// <summary>莉雅的光是藍白色的（第 31 批）</summary>
        static Color ColorOf(PlayerController p, string element) { return p.StarLight && element == "Holy" ? PlayerController.Star : ElementColor(element); }

        /// <summary>開始詠唱：腳下元素色光圈，頭上一團元素小光</summary>
        public static void BeginCast(PlayerController p, int skill)
        {
            var info = SkillDatabase.Get(skill);
            float dur = Mathf.Max(0.3f, info.castTime);
            GameAudio.SfxAt(SkillSound.Chant(info.element), p.transform.position);
            SkillFx.CastCircle(p.transform, ColorOf(p, info.element), dur);   // 腳下旋轉的魔法陣
            bool bolt = info.element == "Lightning" || info.element == "Arcane" || info.element == "Holy";
            string glow = info.element == "Fire" ? "Fire_01" : info.element == "Ice" ? "Ice_04" : bolt ? "Lightning_05" : "Wind_05";
            Vector3 at = p.HeadPos + Vector3.up * 0.2f;
            SpellVfx.Play(new[] { glow }, at, at, dur, 0.5f, 1.1f, Color.white, bolt);
            // 大魔法：腳下再加一個巨大的魔法陣和捲上來的光點
            if (skill == (int)SkillId.Meteor || skill == (int)SkillId.Nova || skill == (int)SkillId.Judgment)
                SkillFxEx.BigCast(p.transform, ColorOf(p, info.element), dur, skill != (int)SkillId.Meteor);
        }

        /// <summary>放出魔法：播特效，打中時才算傷害</summary>
        public static void Release(PlayerController p, int skill, int lv, Monster target)
        {
            var info = SkillDatabase.Get(skill);
            float mult = SkillDatabase.MagicMultiplier(skill, lv);
            Vector3 start = Chest(p.transform);
            Vector3 tpos = target.transform.position;
            Vector3 hit = tpos + Vector3.up * 1.0f;
            FloatingText.Spawn(p.HeadPos + Vector3.up * 0.3f, info.name.Split(' ')[0] + "!!", ColorOf(p, info.element));

            switch ((SkillId)skill)
            {
                case SkillId.FireLance:
                {
                    // 火球飛過去 → 爆炸 → 火星往上飄
                    float fly = Mathf.Clamp(Vector3.Distance(start, hit) / 16f, 0.12f, 0.6f);
                    PowerFx.Bolt(start, hit, fly, new Color(1f, 0.45f, 0.10f), 1.0f);
                    SkillFx.FireTrail(start, hit, fly);   // 火球一路灑火星
                    SpellVfx.After(fly, () =>
                    {
                        Vector3 at = target != null ? target.transform.position + Vector3.up : hit;
                        SpellVfx.Play(new[] { "Fire_02", "Fire_03" }, at, at, 0.4f, 1.4f, 2.6f, Color.white, false);
                        SpellVfx.Play(new[] { "Fire_05" }, at + Vector3.up * 0.3f, at + Vector3.up * 0.9f, 0.7f, 1.6f, 2.2f, Color.white, false);
                        SkillFx.FireExplosion(at);
                        Hit(p, target, mult, skill);
                    });
                    break;
                }
                case SkillId.FrostLance:
                {
                    // 腳下冰環 → 冰晶竄出 → 碎冰
                    Vector3 ground = tpos + Vector3.up * 0.3f;
                    SpellVfx.Play(new[] { "Ice_01", "Ice_05" }, ground, ground, 0.8f, 2.0f, 2.6f, Color.white, false);
                    SpellVfx.Play(new[] { "Ice_02", "Ice_03", "Ice_03", "Ice_04" }, tpos + Vector3.up * 0.9f, tpos + Vector3.up * 1.1f, 0.7f, 1.6f, 2.3f, Color.white, false);
                    SkillFx.IceBurst(tpos);
                    SpellVfx.After(0.18f, () => Hit(p, target, mult, skill));
                    break;
                }
                case SkillId.StormCall:
                {
                    // 目標上方落雷＋地面閃光；周圍的怪各挨一道小雷
                    Vector3 sky = tpos + Vector3.up * 1.6f;
                    SpellVfx.Play(new[] { "Lightning_01", "Lightning_02", "Lightning_01", "Lightning_03" }, sky, sky, 0.45f, 2.6f, 2.8f, Color.white, true);
                    SpellVfx.Play(new[] { "Lightning_04" }, tpos + Vector3.up * 0.4f, tpos + Vector3.up * 0.4f, 0.4f, 1.5f, 4.0f, new Color(0.8f, 0.9f, 1f), true);
                    SkillFx.Thunder(tpos);   // 天上劈下真的閃電
                    float radius = info.radius;
                    SpellVfx.After(0.15f, () =>
                    {
                        foreach (var m in InRadius(tpos, radius))
                        {
                            if (m != target)
                            {
                                Vector3 mp = m.transform.position + Vector3.up * 1.2f;
                                SpellVfx.Play(new[] { "Lightning_05" }, mp, mp, 0.35f, 1.6f, 1.8f, Color.white, true);
                                SkillFx.ChainBolt(tpos + Vector3.up * 1.2f, mp);   // 從目標連到旁邊的怪
                            }
                            Hit(p, m, mult, skill);
                        }
                    });
                    break;
                }
                case SkillId.WindCutter:
                {
                    // 風刃直線飛到目標後面一點，路線上的怪都會被打到；目標處捲起旋風
                    Vector3 origin = p.transform.position;
                    Vector3 dir = tpos - origin;
                    dir.y = 0f;
                    float len = dir.magnitude + 1.5f;
                    dir = dir.sqrMagnitude > 0.001f ? dir.normalized : p.transform.forward;
                    Vector3 end = origin + dir * len + Vector3.up * 1.0f;
                    float fly = Mathf.Clamp(len / 18f, 0.12f, 0.6f);
                    float width = info.radius;
                    SpellVfx.Play(new[] { "Wind_04" }, start, end, fly, 1.5f, 1.8f, Color.white, false, WindSlashAngle);
                    SkillFx.WindTrail(start, end, fly);
                    SpellVfx.After(fly * 0.8f, () =>
                    {
                        Vector3 tw = tpos + Vector3.up * 1.2f;
                        SpellVfx.Play(new[] { "Wind_01", "Wind_02", "Wind_03", "Wind_01", "Wind_02", "Wind_03", "Wind_05" }, tw, tw + Vector3.up * 0.3f, 0.9f, 2.0f, 2.4f, Color.white, false);
                        SkillFx.WindSwirl(tpos);
                        foreach (var m in InLine(origin, dir, len, width)) Hit(p, m, mult, skill);
                    });
                    break;
                }
                default:
                    JobMagic.Release(p, skill, lv, target, mult);   // 白魔法師的魔法（JobMagic.cs）；其他交給魔法師新魔法（MagicEx.cs）
                    break;
            }
        }

        static void Hit(PlayerController p, Monster m, float mult, int skill)
        {
            if (p == null || p.IsDead || m == null || m.IsDead) return;
            Combat.PlayerMagicHitMonster(p, m, mult, Elements.OfSkill(skill));
        }

        /// <summary>某點周圍 r 公尺內活著的怪（先抄一份，打死怪時清單變動也沒關係）</summary>
        static List<Monster> InRadius(Vector3 c, float r)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = m.transform.position - c;
                d.y = 0f;
                if (d.magnitude <= r) list.Add(m);
            }
            return list;
        }

        /// <summary>從 origin 沿 dir 長 len、半寬 halfWidth 的直線範圍內活著的怪</summary>
        static List<Monster> InLine(Vector3 origin, Vector3 dir, float len, float halfWidth)
        {
            var list = new List<Monster>();
            foreach (var m in Monster.All)
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = m.transform.position - origin;
                d.y = 0f;
                float along = Vector3.Dot(d, dir);
                if (along < 0f || along > len) continue;
                if ((d - dir * along).magnitude <= halfWidth + m.data.scale * 0.3f) list.Add(m);
            }
            return list;
        }
    }
}
