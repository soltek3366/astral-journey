using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>分身劍（藍）、黃龍劍（黃金）、超究武神斬（青白＋金）的特效，全部用程式產生</summary>
    public static class SwordArtsFx
    {
        static readonly Color Blue = new Color(0.35f, 0.65f, 1f);
        static readonly Color Cyan = new Color(0.45f, 0.95f, 1f);
        static readonly Color Gold = new Color(1f, 0.75f, 0.2f);
        static readonly Color Pale = new Color(1f, 0.95f, 0.7f);

        static Vector3 Up(float y) { return Vector3.up * y; }
        static Vector3 Ground(Vector3 p, float y) { return new Vector3(p.x, y, p.z); }

        /// <summary>腳下變暗：後面的光才顯眼</summary>
        static void Dim(Vector3 at, float size, float life, float alpha)
        {
            FxQuad.Spawn(SkillFx.Dot, Ground(at, 0.05f), new Color(0.01f, 0.01f, 0.05f, alpha), size * 0.8f, size, life, true, false);
        }

        // ── 分身劍 ──

        public static void SplitFlash(Vector3 at)
        {
            Dim(at, 18f, 1.6f, 0.7f);
            SkillFx.Shockwave(at, Blue, 0.4f, 6f, 0.4f);
            SkillFx.Glow(at + Up(1.2f), new Color(0.7f, 0.85f, 1f), 1f, 5f, 0.25f);
            SkillFx.Flash(at + Up(1.5f), Blue, 9f, 4f, 0.5f);
        }

        public static void CloneStreak(Vector3 from, Vector3 to)
        {
            FxBladeDash.Spawn(from + Up(1.1f), to + Up(1.1f), 0.6f, BladeTone.Moon, 0.06f, 0.36f);
            SkillFx.Burst(to + Up(1f), Blue, 16, 3f, 0.4f, 0.45f);
        }

        public static void ClonePuff(Vector3 at)
        {
            SkillFx.Burst(at + Up(1.1f), Blue, 22, 3f, 0.5f, 0.5f, -0.2f, false, false, true, 0.5f);
        }

        // ── 分身劍、超究共用（第 16 批） ──

        /// <summary>砍中的那一刻：身上一道手繪的斬痕，方向跟劍一樣，加上往那個方向噴的火花</summary>
        public static void CutHit(Vector3 at, float deg, float size, BladeTone tone, bool strong)
        {
            GameAudio.SfxAt("sk_cut", at);
            if (strong) GameAudio.SfxAt("heavy", at, 0.7f);
            float len = (strong ? 4.4f : 3.2f) + size * 0.8f;
            FxBladeArc.Spawn(at, deg, len, len * (strong ? 0.42f : 0.34f), len * 0.10f * (Random.value < 0.5f ? 1f : -1f), tone, strong ? 0.34f : 0.25f);
            SkillFx.Burst(at, Color.Lerp(tone.body, Color.white, 0.3f), strong ? 16 : 8, strong ? 11f : 8f, 0.11f, 0.28f, 1f, false, true);
            SkillFx.Shake(strong ? 0.22f : 0.09f, strong ? 0.16f : 0.08f);
        }

        /// <summary>舉劍，劍上的光散開</summary>
        public static void BunshinOpen(Vector3 at)
        {
            GameAudio.SfxAt("ult", at);
            SkillFx.Shockwave(at, Blue, 0.4f, 3.6f, 0.35f);
            SkillFx.Flash(at + Up(2f), Blue, 8f, 2f, 0.4f);
        }

        /// <summary>分身出現在光劍旁邊</summary>
        public static void CloneIn(Vector3 at)
        {
            SkillFx.Burst(at + Up(1f), Blue, 12, 3f, 0.16f, 0.28f, 0f, false, false, true, 0.4f);
        }

        /// <summary>一起蓄勢：地上一圈光往中間收</summary>
        public static void BunshinGather(Vector3 at)
        {
            SkillFx.Shockwave(at, Blue, 5.5f, 1.0f, 0.30f);
        }

        /// <summary>五道斬痕一起裂開：像一顆星，中間最亮，馬上收掉</summary>
        public static void BunshinBurst(Vector3 at, Vector3 body, float size)
        {
            SkillSound.Finish(SkillId.BunshinKen, at);   // 第 22 批
            float len = 7.0f + size * 1.2f;
            for (int i = 0; i < 5; i++)
                FxBladeArc.Spawn(body, 90f + i * 144f, len, len * 0.25f, len * 0.07f, i % 2 == 0 ? BladeTone.Moon : BladeTone.Azure, 0.48f, i * 0.025f, i % 2 == 0 ? InkKind.Flame : InkKind.Bolt);
            SkillFx.Shockwave(at, Blue, 0.5f, 6f, 0.4f);
            SkillFx.Burst(body, new Color(0.55f, 0.8f, 1f), 34, 12f, 0.14f, 0.45f, 1f, false, true);
            SkillFx.Flash(at + Up(1.5f), Blue, 9f, 2.5f, 0.35f);
            SkillFx.Shake(0.38f, 0.3f);
        }

        public static void BunshinFinish(Vector3 at)
        {
            for (int i = 0; i < 5; i++)   // 五道劍光在中間交會成星形
            {
                Vector3 d = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                FxBladeDash.Spawn(at + d * 4.2f + Up(0.5f), at - d * 1.2f + Up(0.9f), 0.65f, i % 2 == 0 ? BladeTone.Moon : BladeTone.Azure, 0.10f, 0.46f);
            }
            SkillFx.Shockwave(at, Blue, 0.5f, 8f, 0.45f);
            SkillFx.Shockwave(at, Color.white, 0.3f, 5f, 0.3f);
            SkillFx.Burst(at + Up(0.8f), new Color(0.75f, 0.9f, 1f), 46, 11f, 0.15f, 0.5f, 1f, false, true);
            FxPillar.Spawn(at, Blue, 2.2f, 8f, 0.45f);
            SkillFx.Flash(at + Up(1.5f), Blue, 12f, 6f, 0.45f);
            SkillFx.Shake(0.35f, 0.3f);
        }

        // ── 黃龍劍 ──

        /// <summary>集氣：只讓四周變暗，光全部在劍上（FxBladePower）</summary>
        public static void HuangCharge(Vector3 at)
        {
            Dim(at, 24f, 1.4f, 0.5f);
            SkillFx.Shake(0.08f, 0.6f);
        }

        /// <summary>跳過去的時候留下的金色殘影</summary>
        public static void GoldGhost(Transform model)
        {
            if (model != null) FxGhost.Spawn(model, new Color(1f, 0.65f, 0.15f, 0.32f), 0.35f);
        }

        /// <summary>
        /// 劍打到的那一刻（第 14 批）：頭上的盤龍紋章砸到地上（見 HuangLongKen 的 seal.Hit）、三道龍爪痕從右上往左下撕過去、
        /// 六顆龍珠繞著敵人轉一圈多再收進去炸開；金光從敵人的腳漫到頭（HuangGold）
        /// </summary>
        public static void HuangImpact(Vector3 at, Monster target, float high)
        {
            SkillSound.Finish(SkillId.HuangLongKen, at);   // 第 22 批
            FxDragonClaw.Spawn(at, Mathf.Clamp(high * 3.6f, 11f, 15f));
            FxDragonPearls.Spawn(target != null ? target.transform : null, at, high);
            SkillFx.Burst(at + Up(0.3f), new Color(0.42f, 0.36f, 0.28f), 18, 9f, 0.35f, 0.9f, 2.6f, true, false, false, 1.6f);   // 紋章砸到地上噴起的碎石
            SkillFx.Burst(at + Up(0.4f), new Color(1f, 0.8f, 0.25f), 26, 10f, 0.14f, 0.5f, 0.8f, false, true);
            SkillFx.Flash(at + Up(2.5f), Gold, 12f, 2.5f, 0.5f);
            SkillFx.Shake(0.45f, 0.4f);
        }

        /// <summary>被黃龍劍打中的敵人：金光從腳漫到頭</summary>
        public static void HuangGold(Monster m, float life)
        {
            if (m != null) FxGoldSkin.Spawn(m.transform, life, m.Height);
        }

        // ── 超究武神斬 ──

        static readonly BladeTone[] Tones = { BladeTone.Azure, BladeTone.Violet, BladeTone.Gold };

        /// <summary>第幾段用什麼顏色：0 = 十字（青）、1 = 斜十字（紫）、2 = 劍輪（金）</summary>
        public static BladeTone OmniTone(int part) { return Tones[Mathf.Clamp(part, 0, 2)]; }

        public static void OmniCharge(Vector3 at)
        {
            Dim(at, 30f, 4.2f, 0.6f);
            SkillFx.Swirl(at, Cyan, 3.5f, 0.5f);
            SkillFx.Shockwave(at, Cyan, 5f, 0.6f, 0.45f);   // 光圈往人身上收
            SkillFx.Burst(at + Up(0.2f), Cyan, 26, 6f, 0.14f, 0.6f, -0.6f, true, true, true, 1.6f);
            SkillFx.Flash(at + Up(1.5f), Cyan, 9f, 2.5f, 0.6f);
            SkillFx.Shake(0.12f, 0.45f);
        }



        public static void Afterimage(Transform model, int part)
        {
            if (model == null) return;
            Color c = OmniTone(part).body;
            c.a = 0.4f;
            FxGhost.Spawn(model, c, 0.22f);
        }

        /// <summary>留下一個 c 顏色的殘影（第 16 批）</summary>
        public static void Afterimage(Transform model, Color c)
        {
            if (model == null) return;
            c.a = 0.4f;
            FxGhost.Spawn(model, c, 0.26f);
        }

        /// <summary>跳到最高點、舉劍的那一拍：背後亮起一團藍光</summary>
        public static void OmniApex(Vector3 at)
        {
            GameAudio.SfxAt("ult", at);
            SkillFx.Glow(at + Up(1.2f), new Color(0.35f, 0.7f, 1f), 1.5f, 5.5f, 0.36f);
            SkillFx.Shockwave(at, Cyan, 3f, 0.4f, 0.25f);
            SkillFx.Flash(at + Up(1.5f), Cyan, 9f, 2f, 0.36f);
        }

        /// <summary>最後一劍落地：一道從天上貫到地面的光，地面沿著劍的方向 d 裂開，碎石一路往前噴</summary>
        public static void OmniFinish(Vector3 at, Vector3 d, float size)
        {
            SkillSound.Finish(SkillId.Omnislash, at);   // 第 22 批
            FxBladeArc.Spawn(at + Up(3.6f), -90f, 9.5f, 3.4f, 0.5f, BladeTone.Gold, 0.46f, 0f, InkKind.Pierce);
            FxQuad.Spawn(SkillFxEx.Crack, Ground(at, 0.06f), new Color(0.10f, 0.07f, 0.06f, 0.9f), 8f, 9f, 1.6f, true, false);
            Vector3 n = Vector3.Cross(d, Vector3.up);
            var rift = FxBladeSeal.Spawn(at);
            rift.Line(at - d * 3f, at + d * 10f, 1.9f, BladeTone.Gold, 0.14f);
            rift.Line(at - d * 1.5f + n * 0.5f, at + d * 6f + n * 2.4f, 0.7f, BladeTone.Gold, 0.18f);   // 旁邊兩道小裂縫
            rift.Line(at - d * 1.5f - n * 0.5f, at + d * 6f - n * 2.4f, 0.7f, BladeTone.Gold, 0.18f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = at + d * (i * 1.8f);
                SpellVfx.After(0.02f + i * 0.035f, () =>
                {
                    SkillFx.Burst(p + Up(0.2f), new Color(0.40f, 0.33f, 0.27f), 9, 8f, 0.32f, 0.9f, 2.6f, true, false, false, 0.7f);
                    SkillFx.Burst(p + Up(0.3f), Gold, 9, 9f, 0.13f, 0.45f, 1f, false, true);
                });
            }
            SpellVfx.After(0.32f, () => { if (rift != null) rift.Break(); });
            SkillFx.Shockwave(at, Gold, 0.8f, 9f, 0.5f);
            SkillFx.Flash(at + Up(2f), Gold, 12f, 3f, 0.5f);
            SkillFx.Shake(0.7f, 0.5f);
        }
    }

    /// <summary>主角的分身：同樣的模型和武器，染成藍色，會移動、揮劍，收招時消失</summary>
    public class SwordClone : FxExBase
    {
        readonly List<Material> mats = new List<Material>();
        MonsterAnim anim;
        SwordTrail trail;
        Vector3 from, to;
        float t, time = -1f, height, life, blade;

        public static SwordClone Spawn(string model, string weapon, Vector3 at, Vector3 face)
        {
            var go = new GameObject("SwordClone");
            go.transform.position = new Vector3(at.x, 0f, at.z);
            var c = go.AddComponent<SwordClone>();
            c.Face(face);
            var m = CharacterModels.Spawn(model, go.transform, CharacterModels.Height);
            if (m == null) { Destroy(go); return null; }
            c.anim = m.GetComponent<MonsterAnim>();
            c.blade = Mathf.Max(1.5f, CharacterModels.WeaponLength(weapon));
            var w = CharacterModels.AttachWeapon(m, weapon);
            if (w != null) c.trail = SwordTrail.Add(w);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.material.color *= new Color(0.66f, 0.92f, 1.5f);
                c.mats.Add(r.material);
            }
            return c;
        }

        void Face(Vector3 d)
        {
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>等 delay 秒後，time 秒內從 a 移到 b；height &gt; 0 會跳起來</summary>
        public void Move(Vector3 a, Vector3 b, float seconds, float jump, float delay)
        {
            from = new Vector3(a.x, 0f, a.z); to = new Vector3(b.x, 0f, b.z);
            time = Mathf.Max(0.05f, seconds); t = -delay; height = jump;
            Face(to - from);
        }

        /// <summary>乾脆的一刀，跟主角的 SuperCut 一樣</summary>
        public void Cut(string kind, float wind, float swing, float hold, BladeTone tone, float big, float fxLife)
        {
            if (anim == null || !anim.Has(kind)) kind = "slash";
            SwordCuts.Play(anim, kind, wind, swing, hold);
            FxBladeSwing.Spawn(transform, kind, blade, tone, wind, swing, fxLife, big);
        }

        /// <summary>面向 look，擺好姿勢不動</summary>
        public void Pose(Vector3 look, string kind, float at, float hold)
        {
            Face(look - transform.position);
            if (anim != null && anim.Has(kind)) SwordCuts.Pose(anim, kind, at, hold);
        }

        void Update()
        {
            life += Time.deltaTime;
            if (trail != null) trail.SetEmitting(false, Color.white);   // 刀光另外畫（FxBladeSwing）
            if (time > 0f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * height * 4f * k * (1f - k);
                if (k >= 1f) time = -1f;
            }
            if (life > 4.5f) Vanish();   // 保險：一定會消失
        }

        public void Vanish()
        {
            SwordArtsFx.ClonePuff(transform.position);
            Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (var m in mats) if (m != null) Destroy(m);
        }
    }

    /// <summary>殘影：把人物現在的姿勢拍下來，變成一個發光的影子慢慢淡掉</summary>
    public class FxGhost : FxExBase
    {
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Color32[]> cols = new List<Color32[]>();
        Color color;
        float life, t;

        public static void Spawn(Transform model, Color color, float life)
        {
            var go = new GameObject("FxGhost");
            var g = go.AddComponent<FxGhost>();
            g.color = color; g.life = life;
            foreach (var sk in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (sk.sharedMesh == null) continue;
                var m = new Mesh { name = "FxGhost" };
                sk.BakeMesh(m, true);
                int n = m.vertexCount;
                if (n == 0) { Destroy(m); continue; }
                var uv = new Vector2[n];
                for (int i = 0; i < n; i++) uv[i] = new Vector2(0.5f, 0.5f);   // 整個人用同一種顏色
                m.uv = uv;
                var part = new GameObject("Part");
                part.transform.SetParent(go.transform, false);
                part.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation);
                part.transform.localScale = sk.transform.lossyScale;
                SkillFxEx.AddRenderer(part, m, Texture2D.whiteTexture, true);
                g.meshes.Add(m);
                g.cols.Add(new Color32[n]);
            }
            g.Update();
        }

        void Update()
        {
            t += Time.deltaTime;
            var c = color;
            c.a *= 1f - Mathf.Clamp01(t / life);
            Color32 c32 = c;
            for (int k = 0; k < meshes.Count; k++)
            {
                var a = cols[k];
                for (int i = 0; i < a.Length; i++) a[i] = c32;
                meshes[k].colors32 = a;
            }
            if (t >= life) Destroy(gameObject);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (var m in meshes) if (m != null) Destroy(m);
        }
    }
}
