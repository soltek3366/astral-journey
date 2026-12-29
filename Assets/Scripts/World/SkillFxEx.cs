using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新技能的華麗特效（全部用程式產生）：劍氣波、天裂斬、亂舞斬、金龍破天斬、冰河突刺、連鎖閃電、隕石召喚、終焉新星。
    /// 用 SkillFx 的基本零件（粒子、光環、閃光、閃電、鏡頭震動），再加幾種會動的特效物件：
    /// 光柱（FxPillar）、冰刺（FxSpike）、瞬移殘光（FxStreak）、金龍（FxDragon）、隕石（FxMeteor）、跳躍（FxLeap）。
    /// </summary>
    public static class SkillFxEx
    {
        /// <summary>場上還在播的新特效物件數（測試用來確認都會自己消失）</summary>
        public static int Alive;

        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color PaleGold = new Color(1f, 0.92f, 0.6f);
        static readonly Color SwordBlue = new Color(0.6f, 0.85f, 1f);
        static readonly Color FireCol = new Color(1f, 0.45f, 0.12f);
        static readonly Color IceCol = new Color(0.6f, 0.9f, 1f);
        static readonly Color BoltCol = new Color(0.75f, 0.85f, 1f);
        static readonly Color Arcane = new Color(0.8f, 0.6f, 1f);
        static readonly Color Dust = new Color(0.45f, 0.38f, 0.3f, 0.55f);

        static Texture2D crescent, crack;
        static readonly Dictionary<Texture, Material> topMats = new Dictionary<Texture, Material>();

        /// <summary>疊加發光、畫在樹和房子上面（不被擋住）的材質：劍氣、金龍、瞬移殘光用</summary>
        public static Material TopMat(Texture tex)
        {
            if (topMats.TryGetValue(tex, out var m) && m != null) return m;
            var src = SkillFx.Mat(tex, true);
            if (src == null) return null;
            m = new Material(src) { name = "FxTop" };
            m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.renderQueue = 3100;   // 排在一般透明物件和特效後面畫
            topMats[tex] = m;
            return m;
        }

        static Texture2D NewTex(int n, string name)
        {
            return new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        /// <summary>新月形劍氣：往右（+x）凸出的弧，外緣最亮</summary>
        public static Texture2D Crescent
        {
            get
            {
                if (crescent != null) return crescent;
                const int n = 128;
                crescent = NewTex(n, "FxCrescent");
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                        float ro = p.magnitude;                                  // 外圓
                        float ri = (p - new Vector2(-0.38f, 0f)).magnitude;      // 往左挖掉的內圓
                        float a = Mathf.Clamp01((0.86f - ro) / 0.08f) * Mathf.Clamp01((ri - 0.74f) / 0.14f);
                        float edge = Mathf.Clamp01(1f - Mathf.Abs(ro - 0.8f) / 0.1f);
                        a = Mathf.Clamp01(a * (0.45f + 0.75f * edge));
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                crescent.SetPixels(px); crescent.Apply();
                return crescent;
            }
        }

        /// <summary>地面裂痕：中間一團暗色＋往外的 9 條裂縫</summary>
        public static Texture2D Crack
        {
            get
            {
                if (crack != null) return crack;
                const int n = 128;
                crack = NewTex(n, "FxCrack");
                var px = new Color[n * n];
                var ang = new float[9];
                var len = new float[9];
                for (int k = 0; k < 9; k++) { ang[k] = k * 40f + (k * 37 % 17); len[k] = 0.6f + (k * 53 % 30) / 100f; }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                        float r = p.magnitude, a0 = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                        float a = Mathf.Clamp01(1f - r / 0.28f) * 0.85f;
                        for (int k = 0; k < 9; k++)
                        {
                            if (r > len[k]) continue;
                            float wob = Mathf.Sin(r * 14f + k) * 6f;   // 裂縫彎彎曲曲
                            float d = Mathf.Abs(Mathf.DeltaAngle(a0, ang[k] + wob)) * Mathf.Deg2Rad * r;
                            float w = 0.03f * (1f - r / len[k]) + 0.006f;
                            a = Mathf.Max(a, Mathf.Clamp01(1f - d / w) * (1f - r / len[k] * 0.6f));
                        }
                        if (r > 0.97f) a = 0f;
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                crack.SetPixels(px); crack.Apply();
                return crack;
            }
        }

        static Vector3 G(Vector3 p) { return new Vector3(p.x, 0.07f, p.z); }

        static Vector3 CamRight()
        {
            var cam = Camera.main;
            if (cam == null) return Vector3.right;
            Vector3 r = cam.transform.right; r.y = 0f;
            return r.sqrMagnitude > 0.001f ? r.normalized : Vector3.right;
        }

        // ───────────────────────── 劍士 ─────────────────────────

        /// <summary>劍氣波：兩道手繪的弧形劍氣往前飛（一道斜躺、一道直立），一路灑淡藍光點</summary>
        public static void CrescentWave(Vector3 from, Vector3 to, float time)
        {
            FxInkWave.Spawn(from, to, time, 2.9f, 30f, InkKind.Burst, BladeTone.Azure);
            FxInkWave.Spawn(from + Vector3.up * 0.3f, to + Vector3.up * 0.3f, time * 1.04f, 2.2f, 80f, InkKind.Bolt, BladeTone.Moon);   // 直立的那道：從斜上方的鏡頭也看得清楚
            SkillFx.Trail(from, to, time, SwordBlue, 0.55f, 16f);
            SkillFx.Trail(from, to, time, new Color(1f, 0.9f, 0.6f), 0.35f, 12f);
            SkillFx.Glow(from, new Color(0.9f, 0.95f, 1f), 0.8f, 4f, 0.25f);
            SkillFx.Flash(from, SwordBlue, 9f, 4f, 0.4f);
            SkillFx.Shake(0.15f, 0.15f);
        }

        /// <summary>劍氣打中：藍白火花＋閃光</summary>
        public static void WaveHit(Vector3 at)
        {
            GameAudio.SfxAt("crit", at);
            SkillFx.Burst(at, SwordBlue, 26, 9f, 0.16f, 0.4f, 1.2f, false, true);
            SkillFx.Glow(at, new Color(0.85f, 0.95f, 1f), 0.6f, 3.2f, 0.2f);
            SkillFx.Shockwave(at, SwordBlue, 0.3f, 2.4f, 0.3f);
        }

        /// <summary>天裂斬起跳：腳下一圈塵土</summary>
        public static void LeapDust(Vector3 pos)
        {
            SkillFx.Shockwave(pos, new Color(0.85f, 0.8f, 0.7f, 0.6f), 0.4f, 2.4f, 0.3f);
            SkillFx.Burst(pos + Vector3.up * 0.2f, Dust, 12, 2.5f, 0.9f, 0.6f, -0.1f, false, false, false, 0.6f);
        }

        /// <summary>天裂斬落地：三圈衝擊波、地面裂痕、碎石往上噴再掉下、金色火花、光柱、大震動</summary>
        public static void SkySlam(Vector3 center, float radius)
        {
            GameAudio.SfxAt("slam", center);
            GameAudio.SfxAt("boom", center, 0.7f);
            SkillFx.Shockwave(center, Gold, 0.6f, radius * 2.8f, 0.45f);
            SkillFx.Shockwave(center, new Color(1f, 1f, 0.9f), 0.4f, radius * 1.9f, 0.3f);
            SkillFx.Shockwave(center, new Color(0.7f, 0.6f, 0.45f, 0.7f), 0.8f, radius * 2.3f, 0.8f);
            FxQuad.Spawn(Crack, G(center) + Vector3.up * 0.01f, new Color(0.12f, 0.08f, 0.05f, 0.9f), radius * 2.0f, radius * 2.3f, 1.8f, true, false);
            FxQuad.Spawn(Crack, G(center) + Vector3.up * 0.02f, new Color(1f, 0.6f, 0.2f, 0.9f), radius * 1.9f, radius * 2.2f, 0.7f, true, true);   // 裂縫裡的光
            SkillFx.Burst(center + Vector3.up * 0.3f, new Color(0.4f, 0.33f, 0.25f), 36, 9f, 0.3f, 1.0f, 2.8f, true, false, false, radius * 0.6f);   // 碎石
            SkillFx.Burst(center + Vector3.up * 0.4f, Gold, 40, 12f, 0.14f, 0.5f, 1.2f, false, true);
            SkillFx.Burst(center + Vector3.up * 0.3f, Dust, 14, 3f, 1.6f, 1.2f, -0.1f, false, false, false, radius * 0.5f);   // 塵土
            FxPillar.Spawn(center, PaleGold, 2.2f, 9f, 0.5f);
            SkillFx.Glow(center + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.6f), 1f, 6f, 0.25f);
            SkillFx.Flash(center + Vector3.up * 1.5f, Gold, 14f, 7f, 0.5f);
            SkillFx.Shake(0.45f, 0.4f);
        }

        /// <summary>亂舞斬一擊：瞬移殘光（從原本的位置拉一道光到新位置）、火花</summary>
        public static void DanceStrike(Vector3 from, Vector3 to, Vector3 hitAt)
        {
            FxBladeDash.Spawn(from + Vector3.up * 1.1f, to + Vector3.up * 1.1f, 0.5f, BladeTone.Azure, 0.05f, 0.34f);
            SkillFx.Burst(to + Vector3.up * 1f, new Color(0.6f, 0.85f, 1f, 0.8f), 14, 2.5f, 0.45f, 0.4f, 0f, false);
            // 怪身上一道斜斜的劍光（左上→右下或右上→左下，隨機）
            FxBladeArc.Spawn(hitAt, Random.value < 0.5f ? Random.Range(-50f, -15f) : Random.Range(195f, 230f), 3.8f, 1.35f, 0.4f, BladeTone.Azure, 0.28f);
            SkillFx.HitSpark(hitAt, false);
        }

        /// <summary>亂舞斬收尾：巨大的 X 字劍光、衝擊波、閃光</summary>
        public static void DanceFinish(Vector3 at)
        {
            Vector3 c = at + Vector3.up * 0.4f;
            FxBladeArc.Spawn(c + Vector3.up * 0.8f, -33f, 8.4f, 2.8f, 0.7f, BladeTone.Azure, 0.52f, 0f, InkKind.Flame);
            FxBladeArc.Spawn(c + Vector3.up * 0.8f, 213f, 8.4f, 2.8f, -0.7f, BladeTone.Moon, 0.56f, 0.06f, InkKind.Bolt);
            SkillFx.Shockwave(at, SwordBlue, 0.5f, 7f, 0.4f);
            SkillFx.Burst(c + Vector3.up * 0.6f, new Color(0.85f, 0.95f, 1f), 50, 12f, 0.14f, 0.5f, 1f, false, true);
            SkillFx.Glow(c + Vector3.up * 0.6f, new Color(0.9f, 0.97f, 1f), 1f, 5f, 0.25f);
            SkillFx.Flash(c + Vector3.up, SwordBlue, 12f, 6f, 0.4f);
            SkillFx.Shake(0.35f, 0.3f);
        }

        /// <summary>金龍破天斬集氣：身上金色光柱、金光往上冒、腳下光環</summary>
        public static void DragonCharge(Vector3 pos)
        {
            FxPillar.Spawn(pos, Gold, 2.6f, 16f, 0.9f);
            FxPillar.Spawn(pos, new Color(1f, 1f, 0.9f), 1.0f, 16f, 0.7f);
            SkillFx.Burst(pos + Vector3.up * 0.2f, Gold, 50, 6f, 0.2f, 0.9f, -0.6f, true, false, true, 1.6f);
            SkillFx.Shockwave(pos, Gold, 0.5f, 5f, 0.5f);
            SkillFx.Flash(pos + Vector3.up * 1.5f, Gold, 10f, 5f, 0.8f);
            SkillFx.Shake(0.12f, 0.5f);
        }

        /// <summary>金龍：從 origin 往 dir 飛 len 公尺（彎彎曲曲），每一幀回報龍頭位置；飛完往上衝、炸開</summary>
        public static void Dragon(Vector3 origin, Vector3 dir, float len, System.Action<Vector3> onMove)
        {
            FxDragon.Spawn(origin, dir, len, onMove);
            SkillFx.Shake(0.25f, 1.0f);
        }

        /// <summary>金龍撞到怪：金色爆光</summary>
        public static void DragonHit(Vector3 at)
        {
            SkillFx.Burst(at, Gold, 28, 10f, 0.18f, 0.45f, 1f, false, true);
            SkillFx.Glow(at, PaleGold, 0.8f, 3.6f, 0.2f);
            SkillFx.Shockwave(at, Gold, 0.4f, 3.4f, 0.35f);
        }

        /// <summary>金龍飛完：天上一團大金光炸開</summary>
        public static void DragonBurst(Vector3 at)
        {
            SkillFx.Burst(at, Gold, 80, 14f, 0.2f, 0.8f, 0.6f, false, true);
            SkillFx.Burst(at, PaleGold, 30, 4f, 0.5f, 1.0f, -0.2f, false);
            SkillFx.Glow(at, new Color(1f, 0.95f, 0.7f), 1.5f, 9f, 0.35f);
            SkillFx.Flash(at, Gold, 22f, 8f, 0.6f);
            SkillFx.Shake(0.4f, 0.35f);
        }

        // ───────────────────────── 魔法師 ─────────────────────────

        /// <summary>大魔法詠唱（隕石召喚、終焉新星）：腳下巨大魔法陣＋反轉的內圈＋光點往上捲</summary>
        public static void BigCast(Transform owner, Color color, float time, bool ultimate)
        {
            float s = ultimate ? 14f : 6f;
            FxQuad.Spawn(SkillFx.Rune, G(owner.position) + Vector3.up * 0.01f, color, s * 0.3f, s, time + 0.2f, true, true, 40f, owner);
            FxQuad.Spawn(SkillFx.Rune, G(owner.position) + Vector3.up * 0.02f, new Color(1f, 1f, 1f, 0.7f), s * 0.2f, s * 0.6f, time + 0.2f, true, true, -90f, owner);
            SkillFx.Swirl(owner.position, color, ultimate ? 5f : 2.2f, time);
            if (ultimate) SkillFx.Shake(0.06f, time);
        }

        /// <summary>冰河突刺：地上竄出一根冰刺＋碎冰＋冰霜圈</summary>
        public static void IceSpike(Vector3 pos, float scale)
        {
            GameAudio.SfxAt("ice", pos, 0.8f, 0.1f);
            FxSpike.Spawn(G(pos) - Vector3.up * 0.07f, scale);
            SkillFx.Burst(pos + Vector3.up * 0.3f, new Color(0.88f, 0.97f, 1f), 10, 5f, 0.12f, 0.45f, 2f, true, true, true, 0.4f);
            SkillFx.Shockwave(pos, IceCol, 0.3f, 2.2f * scale, 0.4f);
        }

        /// <summary>連鎖閃電的一段：兩點之間的閃電、火花、閃光</summary>
        public static void ChainArc(Vector3 from, Vector3 to)
        {
            SkillFx.Bolt(from, to, BoltCol, 0.5f, 0.7f);
            SkillFx.Bolt(from, to, new Color(0.9f, 0.95f, 1f), 0.2f, 0.55f);
            SkillFx.Burst(to, new Color(0.9f, 0.95f, 1f), 24, 8f, 0.12f, 0.4f, 1f, false, true);
            SkillFx.Glow(to, new Color(0.8f, 0.88f, 1f), 0.8f, 3.4f, 0.3f);
            SkillFx.Flash(to, BoltCol, 7f, 4f, 0.25f);
            SkillFx.Shake(0.08f, 0.08f);
        }

        /// <summary>隕石預兆：目標上空的紅色魔法陣、地上的警告圈</summary>
        public static void MeteorSign(Vector3 target, float time)
        {
            FxQuad.Spawn(SkillFx.Rune, new Vector3(target.x, 7.5f, target.z), new Color(1f, 0.4f, 0.15f, 0.6f), 3f, 6.5f, time, true, true, 70f);
            FxQuad.Spawn(SkillFx.Rune, G(target), new Color(1f, 0.3f, 0.1f, 0.8f), 6f, 10f, time + 0.2f, true, true, -50f);
            FxQuad.Spawn(SkillFx.Ring, G(target) + Vector3.up * 0.01f, new Color(1f, 0.5f, 0.2f, 0.7f), 10f, 9.6f, time + 0.2f, true, true);
        }

        /// <summary>隕石從天上斜斜砸下來（time 秒），撞到地面時呼叫 onImpact</summary>
        public static void MeteorFall(Vector3 target, float time, System.Action onImpact)
        {
            Vector3 to = new Vector3(target.x, 0.6f, target.z);
            Vector3 from = to + Vector3.up * 20f + CamRight() * 7f;
            FxMeteor.Spawn(from, to, time, onImpact);
            SkillFx.Trail(from, to, time, FireCol, 1.1f, 8f);
            SkillFx.Trail(from, to, time, new Color(1f, 0.85f, 0.4f), 0.6f, 10f);
        }

        /// <summary>隕石落地：大爆炸（火焰衝擊波、火柱、碎石、煙、強光、大震動），地上留一段時間的火星</summary>
        public static void MeteorImpact(Vector3 center, float radius)
        {
            GameAudio.SfxAt("boom", center);
            GameAudio.SfxAt("fire", center);
            SkillFx.Shockwave(center, FireCol, 1f, radius * 3.2f, 0.6f);
            SkillFx.Shockwave(center, new Color(1f, 0.85f, 0.4f), 0.6f, radius * 2.2f, 0.4f);
            SkillFx.Shockwave(center, new Color(0.25f, 0.18f, 0.12f, 0.7f), 1f, radius * 2.6f, 1.4f);
            FxQuad.Spawn(Crack, G(center) + Vector3.up * 0.01f, new Color(0.1f, 0.05f, 0.03f, 0.95f), radius * 1.8f, radius * 2.1f, 2.0f, true, false);
            FxQuad.Spawn(Crack, G(center) + Vector3.up * 0.02f, new Color(1f, 0.45f, 0.1f), radius * 1.7f, radius * 2.0f, 1.6f, true, true);
            FxPillar.Spawn(center, new Color(1f, 0.6f, 0.2f), radius * 1.1f, 14f, 0.6f);
            SkillFx.Burst(center + Vector3.up * 0.5f, FireCol, 120, 14f, 0.3f, 1.0f, 0.4f, true, false, true, radius * 0.4f);
            SkillFx.Burst(center + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.5f), 60, 18f, 0.14f, 0.6f, 1.5f, false, true);
            SkillFx.Burst(center + Vector3.up * 0.4f, new Color(0.3f, 0.22f, 0.16f), 30, 10f, 0.35f, 1.2f, 2.6f, true, false, false, radius * 0.4f);   // 碎石
            SkillFx.Burst(center + Vector3.up * 1f, new Color(0.25f, 0.2f, 0.18f, 0.55f), 18, 3f, 3f, 1.8f, -0.25f, false, false, false, radius * 0.5f);   // 煙
            SkillFx.Burst(center + Vector3.up * 0.2f, new Color(1f, 0.55f, 0.2f), 40, 1.5f, 0.18f, 1.8f, -0.3f, true, false, true, radius * 0.8f);   // 地上的火星
            SkillFx.Glow(center + Vector3.up * 1.5f, new Color(1f, 0.8f, 0.5f), 2f, 16f, 0.45f);
            SkillFx.Flash(center + Vector3.up * 3f, FireCol, 30f, 9f, 0.9f);
            SkillFx.Shake(0.7f, 0.6f);
        }

        /// <summary>終焉新星：周圍 8 根光柱＋中間的巨大光柱 → 白紫色的光球膨脹 → 三圈衝擊波、光點四散、強光、大震動</summary>
        public static void Nova(Vector3 center, float radius)
        {
            GameAudio.SfxAt("boom", center);
            GameAudio.SfxAt("thunder", center);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.7f;
                FxPillar.Spawn(p, k % 2 == 0 ? Arcane : PaleGold, 1.4f, 18f, 1.1f);
            }
            FxPillar.Spawn(center, new Color(1f, 0.95f, 1f), 5f, 30f, 1.0f);
            FxQuad.Spawn(SkillFx.Rune, G(center) + Vector3.up * 0.01f, Arcane, radius * 2f, radius * 2.6f, 1.2f, true, true, 120f);
            SkillFx.Shake(0.15f, 0.3f);
            SpellVfx.After(0.25f, () =>
            {
                SkillFx.Glow(center + Vector3.up * 2f, new Color(0.95f, 0.85f, 1f), 2f, radius * 3f, 0.7f);
                SkillFx.Glow(center + Vector3.up * 2f, Color.white, 1f, radius * 1.4f, 0.45f);
                SkillFx.Shockwave(center, Arcane, 1f, radius * 2.6f, 0.6f);
                SkillFx.Shockwave(center, PaleGold, 0.8f, radius * 2.0f, 0.45f);
                SkillFx.Shockwave(center, Color.white, 0.6f, radius * 1.4f, 0.3f);
                SkillFx.Burst(center + Vector3.up * 1.5f, Arcane, 160, 20f, 0.2f, 0.9f, 0f, false, true, true, 1f);
                SkillFx.Burst(center + Vector3.up * 0.3f, PaleGold, 80, 5f, 0.25f, 1.6f, -0.4f, true, false, true, radius * 0.8f);
                SkillFx.Flash(center + Vector3.up * 4f, new Color(0.9f, 0.8f, 1f), 45f, 10f, 1.0f);
                SkillFx.Shake(0.8f, 0.7f);
            });
        }

        /// <summary>終焉新星打中的怪：身上一團紫白光</summary>
        public static void NovaHit(Vector3 at)
        {
            SkillFx.Burst(at, Arcane, 14, 6f, 0.14f, 0.4f, 0f, false, true);
            SkillFx.Glow(at, new Color(0.95f, 0.85f, 1f), 0.6f, 2.8f, 0.2f);
        }

        // ───────────────────────── 共用的網格 ─────────────────────────

        internal static Mesh QuadMesh(string name, Vector3[] v, Vector2[] uv)
        {
            var m = new Mesh { name = name };
            m.vertices = v;
            m.uv = uv;
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.colors = new Color[4];
            return m;
        }

        internal static MeshRenderer AddRenderer(GameObject go, Mesh mesh, Texture tex, bool additive, bool onTop = false)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = onTop ? TopMat(tex) : SkillFx.Mat(tex, additive);   // onTop：畫在樹和房子上面
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        internal static void SetColor(Mesh m, Color[] buf, Color c)
        {
            for (int i = 0; i < buf.Length; i++) buf[i] = c;
            m.colors = buf;
        }

        internal static float Fade(float k, float fadeIn, float fadeOutFrom)
        {
            float a = fadeIn > 0f && k < fadeIn ? k / fadeIn : 1f;
            if (k > fadeOutFrom) a *= 1f - Mathf.Clamp01((k - fadeOutFrom) / (1f - fadeOutFrom));
            return a;
        }
    }

    /// <summary>新特效物件的共同底層：計算場上還有幾個（測試用）</summary>
    public abstract class FxExBase : MonoBehaviour
    {
        protected virtual void Awake() { SkillFxEx.Alive++; }
        protected virtual void OnDestroy() { SkillFxEx.Alive--; }
    }

    /// <summary>光柱：從地面往上的直立光束（左右轉向鏡頭），先變粗再變細消失</summary>
    public class FxPillar : FxExBase
    {
        Mesh mesh;
        readonly Color[] cols = new Color[4];
        Color color;
        float width, height, life, t;

        public static FxPillar Spawn(Vector3 basePos, Color color, float width, float height, float life)
        {
            var go = new GameObject("FxPillar");
            go.transform.position = new Vector3(basePos.x, 0f, basePos.z);
            var p = go.AddComponent<FxPillar>();
            p.color = color; p.width = width; p.height = height; p.life = Mathf.Max(0.05f, life);
            // 光束圖是「上下方向」中間亮，這裡把它轉 90 度貼：左右中間亮、上下兩端淡
            p.mesh = SkillFxEx.QuadMesh("FxPillar",
                new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f) },
                new[] { new Vector2(0.15f, 0f), new Vector2(0.15f, 1f), new Vector2(0.85f, 0f), new Vector2(0.85f, 1f) });
            SkillFxEx.AddRenderer(go, p.mesh, SkillFx.Beam, true);
            p.Update();
            PowerFx.Aura(basePos, color, width * 0.45f, width * 0.75f, Mathf.Min(height * 0.4f, 1.2f + width * 0.8f), life);   // 腳下一圈往上燒
            return p;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 f = cam.transform.forward; f.y = 0f;
                if (f.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(f);
            }
            float w = k < 0.15f ? k / 0.15f : 1f - Mathf.Clamp01((k - 0.5f) / 0.5f) * 0.9f;
            transform.localScale = new Vector3(width * w, height * Mathf.Min(1f, k / 0.1f + 0.3f), 1f);
            var c = color; c.a *= SkillFxEx.Fade(k, 0.05f, 0.55f);
            SkillFxEx.SetColor(mesh, cols, c);
            if (t >= life) Destroy(gameObject);
        }

        protected override void OnDestroy() { base.OnDestroy(); if (mesh != null) Destroy(mesh); }
    }

    /// <summary>冰刺：一叢透亮的冰晶從地面竄出（0.1 秒），停一下，再縮回地面</summary>
    public class FxSpike : FxExBase
    {
        float t, w, h;
        const float Life = 1.1f;

        public static FxSpike Spawn(Vector3 basePos, float scale)
        {
            var go = new GameObject("FxSpike");
            go.transform.position = basePos;
            go.transform.rotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-14f, 14f));
            var s = go.AddComponent<FxSpike>();
            s.w = Random.Range(1.5f, 1.9f) * scale;
            s.h = Random.Range(1.6f, 2.4f) * scale;
            PowerFx.Cluster(go.transform, basePos, 1f, 4, new Color(0.36f, 0.72f, 1f), Random.Range(0, 60)).localRotation = Quaternion.identity;
            s.Update();
            return s;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Life);
            float grow = t < 0.1f ? 1f - (1f - t / 0.1f) * (1f - t / 0.1f) : 1f;
            float sink = k > 0.65f ? 1f - (k - 0.65f) / 0.35f : 1f;
            transform.localScale = new Vector3(w, h * grow * Mathf.Max(0.01f, sink), w);

            if (t >= Life) Destroy(gameObject);
        }

    }

    /// <summary>一道直直的光（瞬移殘光、X 字劍光）：中間白、外圈有顏色，慢慢淡掉</summary>
    public class FxStreak : FxExBase
    {
        LineRenderer core, glow;
        Color color;
        float life, t;

        public static FxStreak Spawn(Vector3 from, Vector3 to, Color color, float width, float life)
        {
            var go = new GameObject("FxStreak");
            var s = go.AddComponent<FxStreak>();
            s.color = color; s.life = Mathf.Max(0.05f, life);
            s.core = s.Line("Core", from, to, width * 0.35f);
            s.glow = s.Line("Glow", from, to, width);
            s.Update();
            return s;
        }

        LineRenderer Line(string name, Vector3 a, Vector3 b, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.textureMode = LineTextureMode.Stretch;
            var m = SkillFxEx.TopMat(SkillFx.Beam);   // 殘光、劍光不被樹擋住
            if (m != null) lr.sharedMaterial = m;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / life);
            core.startColor = core.endColor = new Color(1f, 1f, 1f, k);
            var g = color; g.a = k * 0.6f;
            glow.startColor = glow.endColor = g;
            if (t >= life) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 金龍：龍頭（大金光＋兩支金色龍角）帶著 34 節越來越小的身體，沿著左右上下擺動的路線往前飛，一路灑金色火花（畫在樹上面）；
    /// 飛完 len 公尺後往上衝 0.45 秒並炸開。onMove 每一幀拿到龍頭位置（用來判定撞到怪）。
    /// </summary>
    public class FxDragon : FxExBase
    {
        const int N = 34;
        const float Gap = 0.6f;     // 每節身體在路線上相隔幾公尺
        const float Speed = 12f;
        const float Rise = 0.45f;   // 飛完之後往上衝的秒數

        Vector3 origin, dir, side;
        float len, t, sparkT;
        bool burst;
        System.Action<Vector3> onMove;
        Transform[] segs, horns;
        Mesh[] meshes, hornMeshes;
        readonly Color[] buf = new Color[4];

        public static FxDragon Spawn(Vector3 origin, Vector3 dir, float len, System.Action<Vector3> onMove)
        {
            var go = new GameObject("FxDragon");
            var d = go.AddComponent<FxDragon>();
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            d.origin = origin; d.dir = dir.normalized; d.len = len; d.onMove = onMove;
            d.side = Vector3.Cross(Vector3.up, d.dir);
            d.segs = new Transform[N];
            d.meshes = new Mesh[N];
            for (int i = 0; i < N; i++)
            {
                var s = new GameObject(i == 0 ? "Head" : "Body");
                s.transform.SetParent(go.transform, false);
                d.meshes[i] = SkillFxEx.QuadMesh("FxDragon",
                    new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) },
                    new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
                SkillFxEx.AddRenderer(s, d.meshes[i], SkillFx.Dot, true, true);
                d.segs[i] = s.transform;
            }
            // 龍角：兩道新月形的金光，從龍頭左右往上翹
            d.horns = new Transform[2];
            d.hornMeshes = new Mesh[2];
            for (int j = 0; j < 2; j++)
            {
                var h = new GameObject("Horn");
                h.transform.SetParent(go.transform, false);
                d.hornMeshes[j] = SkillFxEx.QuadMesh("FxDragonHorn",
                    new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) },
                    new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
                SkillFxEx.AddRenderer(h, d.hornMeshes[j], SkillFxEx.Crescent, true, true);
                d.horns[j] = h.transform;
            }
            d.Update();
            return d;
        }

        /// <summary>路線上 s 公尺處的位置：往前、左右擺、上下起伏，越飛越高；飛完之後往上衝</summary>
        Vector3 Path(float s)
        {
            float extra = Mathf.Max(0f, s - len);
            float u = Mathf.Min(s, len);
            Vector3 p = origin + dir * u + side * Mathf.Sin(u * 0.55f) * 1.6f
                      + Vector3.up * (2.2f + Mathf.Sin(u * 0.35f + 1f) * 0.8f + u * 0.06f);
            return p + dir * extra * 0.3f + Vector3.up * extra;
        }

        void Update()
        {
            t += Time.deltaTime;
            float head = t * Speed;
            float total = len / Speed + Rise;
            float k = Mathf.Clamp01(t / total);
            float fade = 1f - Mathf.Clamp01((t - len / Speed) / Rise);   // 往上衝時慢慢淡掉
            var cam = Camera.main;
            for (int i = 0; i < N; i++)
            {
                float s = head - i * Gap;
                var tr = segs[i];
                if (s < 0f) { tr.gameObject.SetActive(false); continue; }
                tr.gameObject.SetActive(true);
                tr.position = Path(s);
                if (cam != null) tr.rotation = cam.transform.rotation;
                float body = 1f - (float)i / N;
                float size = (i == 0 ? 4.6f : 1.1f + 3.0f * body) * (1f + 0.12f * Mathf.Sin(t * 18f + i));
                tr.localScale = Vector3.one * size;
                Color c = i == 0 ? new Color(1f, 0.97f, 0.8f) : Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.82f, 0.35f), body);
                c.a = (i == 0 ? 1f : 0.35f + 0.6f * body) * fade * Mathf.Min(1f, s / 0.5f);
                SkillFxEx.SetColor(meshes[i], buf, c);
            }

            Vector3 hp = Path(head);
            for (int j = 0; j < 2; j++)
            {
                var hr = horns[j];
                hr.gameObject.SetActive(head > 0.5f);
                if (head <= 0.5f) continue;
                float sgn = j == 0 ? -1f : 1f;
                Vector3 right = cam != null ? cam.transform.right : side;
                Vector3 upv = cam != null ? cam.transform.up : Vector3.up;
                hr.position = hp + right * sgn * 1.2f + upv * 1.5f;
                if (cam != null) hr.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, 90f - sgn * 35f);   // 凸出的那邊朝上、往外斜
                hr.localScale = Vector3.one * 2.6f;
                SkillFxEx.SetColor(hornMeshes[j], buf, new Color(1f, 0.9f, 0.55f, 0.95f * fade));
            }
            sparkT -= Time.deltaTime;
            if (sparkT <= 0f && fade > 0.2f)
            {
                sparkT = 0.04f;
                SkillFx.Burst(hp, new Color(1f, 0.85f, 0.4f), 8, 4f, 0.22f, 0.6f, 0.6f, false, true);
            }
            if (onMove != null && head <= len) onMove(hp);
            if (!burst && t >= total * 0.9f) { burst = true; SkillFxEx.DragonBurst(hp); }
            if (k >= 1f) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (meshes != null) foreach (var m in meshes) if (m != null) Destroy(m);
            if (hornMeshes != null) foreach (var m in hornMeshes) if (m != null) Destroy(m);
        }
    }

    /// <summary>隕石：有 Meshy 模型 fx_meteor 就用模型（邊掉邊轉），沒有就是一團燃燒的火球；外面包一層會閃的火光</summary>
    public class FxMeteor : FxExBase
    {
        Vector3 a, b;
        float time, t;
        System.Action onImpact;
        Transform rock, fire, core;
        Mesh fireMesh, coreMesh;
        readonly Color[] buf = new Color[4];

        public static FxMeteor Spawn(Vector3 from, Vector3 to, float time, System.Action onImpact)
        {
            var go = new GameObject("FxMeteor");
            go.transform.position = from;
            var m = go.AddComponent<FxMeteor>();
            m.a = from; m.b = to; m.time = Mathf.Max(0.05f, time); m.onImpact = onImpact;
            var model = MeshyProps.Spawn("fx_meteor", go.transform, from, 0f, new Vector3(2.6f, 2.6f, 2.6f), false);
            if (model != null)
            {
                // Spawn 把模型底部放在原點：往下移一半，讓模型中心在隕石的位置
                model.transform.localPosition = Vector3.down * 1.3f;
                var spin = new GameObject("Spin").transform;
                spin.SetParent(go.transform, false);
                model.transform.SetParent(spin, true);
                m.rock = spin;
            }
            m.fire = m.Billboard("Fire", out m.fireMesh);
            m.core = m.Billboard("Core", out m.coreMesh);
            m.Update();
            return m;
        }

        Transform Billboard(string name, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            mesh = SkillFxEx.QuadMesh("FxMeteor",
                new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) },
                new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            SkillFxEx.AddRenderer(go, mesh, SkillFx.Dot, true);
            return go.transform;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            transform.position = Vector3.Lerp(a, b, k * k * 0.4f + k * 0.6f);   // 越掉越快
            if (rock != null) rock.rotation = Quaternion.Euler(t * 300f, t * 170f, 0f);
            var cam = Camera.main;
            float flick = 1f + 0.15f * Mathf.Sin(t * 40f);
            bool hasRock = rock != null;
            if (cam != null) { fire.rotation = cam.transform.rotation; core.rotation = cam.transform.rotation; }
            fire.localScale = Vector3.one * (hasRock ? 5.5f : 5f) * flick;
            core.localScale = Vector3.one * (hasRock ? 2.2f : 2.8f) * flick;
            SkillFxEx.SetColor(fireMesh, buf, new Color(1f, 0.45f, 0.12f, hasRock ? 0.65f : 0.9f));
            SkillFxEx.SetColor(coreMesh, buf, hasRock ? new Color(1f, 0.8f, 0.4f, 0.45f) : new Color(1f, 0.95f, 0.75f, 1f));
            if (t >= time)
            {
                var cb = onImpact;
                onImpact = null;
                Destroy(gameObject);
                if (cb != null) cb();
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (fireMesh != null) Destroy(fireMesh);
            if (coreMesh != null) Destroy(coreMesh);
        }
    }

    /// <summary>跳躍：time 秒內把物件沿拋物線從 A 移到 B（在 LateUpdate 蓋掉其他移動），落地時呼叫 onLand</summary>
    public class FxLeap : FxExBase
    {
        Transform target;
        Vector3 a, b;
        float time, t, height;
        System.Action onLand;

        public static FxLeap Start(Transform target, Vector3 to, float time, float height, System.Action onLand)
        {
            var go = new GameObject("FxLeap");
            var l = go.AddComponent<FxLeap>();
            l.target = target; l.a = target.position; l.b = to; l.b.y = l.a.y;
            l.time = Mathf.Max(0.05f, time); l.height = height; l.onLand = onLand;
            return l;
        }

        void LateUpdate()
        {
            if (target == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            target.position = Vector3.Lerp(a, b, k) + Vector3.up * height * 4f * k * (1f - k);
            if (k >= 1f)
            {
                target.position = b;
                var cb = onLand;
                onLand = null;
                Destroy(gameObject);
                if (cb != null) cb();
            }
        }
    }
}
