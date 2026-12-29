using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>水平轉一圈的手繪刀光：從一點開始劃過去，劃完一絲一絲碎掉（旋風劍舞）</summary>
    public class FxInkRing : FxInk
    {
        float sweep, life, turn;

        public static void Spawn(Vector3 at, float radius, float width, float tilt, InkKind kind, BladeTone tone, float life)
        {
            var o = new GameObject("FxInkRing").AddComponent<FxInkRing>();
            o.transform.position = at;
            o.tone = tone; o.life = life; o.sweep = life * 0.42f; o.turn = Random.Range(0f, 360f);
            o.AddLayer(Ink.ArcStrip("FxInkRing", Mathf.Max(0.2f, radius - width), radius + width * 0.35f, 330f), kind, 5, false, 1f, 0.9f);
            o.transform.rotation = Quaternion.Euler(tilt, o.turn, 0f);
            o.LateUpdate();
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (t >= life) { Destroy(gameObject); return; }
            transform.Rotate(0f, 260f * Time.deltaTime, 0f, Space.Self);
            Paint(t / sweep * 1.2f, Mathf.Clamp01((t - sweep) / (life - sweep)));
        }
    }

    /// <summary>覺醒的時候：腳下的星圖慢慢轉、星光往上飄、手上的星星亮著，劍也跟著發光</summary>
    public class FxAwake : MonoBehaviour
    {
        readonly List<Object> parts = new List<Object>();
        Transform shroud;
        float t, stopAt = -1f;

        public static FxAwake Spawn(PlayerController p)
        {
            var o = new GameObject("FxAwake").AddComponent<FxAwake>();
            o.transform.SetParent(p.transform, false);
            o.shroud = PowerFx.Shroud(o.transform, KitFx.Soul, 0.75f, 1.9f, 0.34f);
            o.parts.Add(SkillFx.Sparkle(o.transform, KitFx.Soul, 0.9f, 22f, 0.16f).gameObject);
            if (p.Weapon3D != null) o.parts.Add(SkillFx.Sparkle(p.Weapon3D, new Color(0.80f, 0.94f, 1f), 0.4f, 20f, 0.14f).gameObject);
            if (p.Weapon3D != null) o.parts.Add(StorySky.StarMark(p.Weapon3D.root).gameObject);
            return o;
        }

        public void End() { if (stopAt < 0f) { stopAt = t; foreach (var p in parts) if (p != null) Destroy(p); } }

        void Update()
        {
            t += Time.deltaTime;
            float a = stopAt >= 0f ? Mathf.Clamp01(1f - (t - stopAt) / 0.4f) : Mathf.Clamp01(t / 0.3f);
            if (shroud != null) shroud.localScale = new Vector3(0.75f, 1.9f * a, 0.75f);
            if (stopAt >= 0f && a <= 0f) Destroy(gameObject);
        }

        void OnDestroy() { foreach (var p in parts) if (p != null) Destroy(p); }
    }

    /// <summary>會自己追著敵人飛的星星：先往外彎一下，再轉過去</summary>
    public class KitMissile : MonoBehaviour
    {
        Vector3 from, side;
        Monster to; Vector3 last;
        float t, time, wait;
        System.Action hit;
        Color col;
        Transform orb;

        public static void Spawn(Vector3 from, Monster to, float time, float wait, Color col, float size, System.Action hit)
        {
            if (to == null) return;
            var o = new GameObject("StarMissile").AddComponent<KitMissile>();
            o.transform.position = o.from = from; o.to = to; o.time = Mathf.Max(0.12f, time); o.wait = wait; o.hit = hit; o.col = col;
            Vector3 d = to.transform.position - from; d.y = 0f;
            Vector3 n = Vector3.Cross(Vector3.up, d.normalized);
            o.side = n * Random.Range(1.4f, 2.6f) * (Random.value < 0.5f ? -1f : 1f) + Vector3.up * Random.Range(1.0f, 2.4f);
            o.orb = PowerFx.Orb(o.transform, col, size, true);
            StorySky.Halo(o.orb, Vector3.zero, size * 5f, new Color(col.r, col.g, col.b, 0.8f));
            o.orb.gameObject.SetActive(wait <= 0f);
        }

        void Update()
        {
            if (wait > 0f) { wait -= Time.deltaTime; if (wait <= 0f) { orb.gameObject.SetActive(true); GameAudio.SfxAt("bas_magic", from, 0.6f); } return; }
            if (to != null && !to.IsDead) last = to.transform.position + Vector3.up * Mathf.Max(0.6f, to.Height * 0.5f);
            else if (last == Vector3.zero) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time), e = k * k * (3f - 2f * k);
            transform.position = Vector3.Lerp(from, last, e) + side * (4f * e * (1f - e) * (1f - e * 0.5f));
            if (k < 1f) return;
            KitFx.StarHit(last, col);
            if (hit != null && to != null && !to.IsDead) hit();
            Destroy(gameObject);
        }
    }

    /// <summary>新故事招式的特效（第 33 批）</summary>
    public static class KitFx
    {
        public static readonly Color Soul = new Color(0.46f, 0.80f, 1f), Dark = new Color(0.58f, 0.36f, 1f), Pale = new Color(0.92f, 0.98f, 1f), Wind = new Color(0.45f, 1f, 0.85f), Warm = new Color(1f, 0.90f, 0.62f);
        static readonly BladeTone Night = new BladeTone(new Color(0.96f, 0.98f, 1f), new Color(0.36f, 0.58f, 1f), new Color(0.12f, 0.10f, 0.48f));

        static Vector3 G(Vector3 p) { p.y = 0f; return p; }
        static Vector3 Round(Vector3 c, float r, float deg) { return c + Quaternion.Euler(0f, deg, 0f) * Vector3.forward * r; }

        // ── 艾倫 ──

        /// <summary>疾風斬衝過去的路：貼著地的風、一路往後捲</summary>
        public static void GaleTrail(Vector3 a, Vector3 b)
        {
            FxInkWave.Spawn(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, 0.16f, 2.1f, 12f, InkKind.Feather, new BladeTone(Pale, Wind, new Color(0.05f, 0.40f, 0.42f)));
            SkillFx.Trail(a + Vector3.up * 0.5f, b + Vector3.up * 0.5f, 0.16f, Wind, 0.30f, 14f);
            for (int i = 1; i < 5; i++) { Vector3 p = Vector3.Lerp(a, b, i / 5f); SpellVfx.After(i * 0.03f, () => SkillFx.Burst(p + Vector3.up * 0.15f, new Color(0.80f, 0.84f, 0.76f, 0.7f), 5, 2.4f, 0.55f, 0.5f, -0.1f, true, false, false, 0.4f)); }
            SkillFx.Shake(0.12f, 0.12f);
        }

        /// <summary>旋風劍舞：身邊的風往上捲</summary>
        public static void Gale(Vector3 at, float r, float time)
        {
            SkillFx.Swirl(at, Wind, r * 0.8f, time);
            SkillFx.Swirl(at, new Color(0.75f, 0.92f, 1f), r * 0.5f, time);
            PowerFx.Aura(at, new Color(0.40f, 0.85f, 0.95f), r * 0.35f, r * 0.85f, 1.7f, time);
        }

        public static void SpinRing(Vector3 at, float r, float high, BladeTone tone, bool last)
        {
            Vector3 c = at + Vector3.up * (0.5f + high);
            FxInkRing.Spawn(c, r, r * 0.42f, Random.Range(-10f, 10f), last ? InkKind.Flame : Ink.Pick(InkKind.Feather, InkKind.Bolt), tone, last ? 0.46f : 0.34f);
            if (last) FxInkRing.Spawn(c + Vector3.up * 0.5f, r * 0.8f, r * 0.3f, 14f, InkKind.Twin, BladeTone.Gold, 0.52f);
            SkillFx.Shockwave(at, tone.body, r * 0.6f, r * 2f, 0.28f);
        }

        /// <summary>覺醒的那一刻</summary>
        public static void AwakeBurst(Vector3 at)
        {
            at = G(at);
            StarSeal(at, 3.6f, 0.9f, Night);
            PowerFx.Aura(at, Soul, 0.4f, 3.2f, 3.0f, 0.7f);
            SkillFx.Shockwave(at, Soul, 0.4f, 9f, 0.55f);
            SkillFx.Shockwave(at, Pale, 0.3f, 6f, 0.35f);
            SkillFx.Burst(at + Vector3.up, Soul, 60, 9f, 0.17f, 0.9f, -0.5f, true);
            SkillFx.Glow(at + Vector3.up * 1.2f, Pale, 1f, 6f, 0.35f);
            SkillFx.Flash(at + Vector3.up * 2f, Soul, 14f, 6f, 0.5f);
            SkillFx.Shake(0.3f, 0.35f);
            for (int i = 0; i < 6; i++) { Vector3 p = Round(at, 2.6f, i * 60f + 20f); StorySky.Fall(p + new Vector3(2.5f, 9f, 2.5f), p, 0.32f + i * 0.03f, Soul, 0.30f); }
        }

        /// <summary>畫在地上的八角星：一筆一筆連起來，最後往外散開</summary>
        static void StarSeal(Vector3 at, float r, float time, BladeTone tone)
        {
            var s = FxBladeSeal.Spawn(at);
            for (int i = 0; i < 8; i++) { Vector3 a = Round(at, r, i * 135f), b = Round(at, r, (i + 1) * 135f); SpellVfx.After(i * 0.03f, () => { if (s != null) s.Line(a, b, 0.17f, tone, 0.10f); }); }
            SpellVfx.After(time, () => { if (s != null) s.Break(); });
        }

        /// <summary>覺醒的時候，每一劍多飛出去的星光劍氣</summary>
        public static void StarWave(Vector3 from, Vector3 dir, float len, float time, float tilt)
        {
            FxInkWave.Spawn(from, from + dir * len, time, 1.7f, tilt, Ink.Pick(InkKind.Burst, InkKind.Feather), Night);
            SkillFx.Trail(from, from + dir * len, time, Soul, 0.26f, 9f);
        }

        public static void ShieldOn(Vector3 at, Color col)
        {
            at = G(at);
            SkillFx.Shockwave(at, col, 0.3f, 3.4f, 0.4f);
            SkillFx.Burst(at + Vector3.up, Pale, 26, 4f, 0.13f, 0.7f, -0.4f, true);
            SkillFx.Glow(at + Vector3.up, col, 0.8f, 3.8f, 0.3f);
            SkillFx.Flash(at + Vector3.up * 1.5f, col, 7f, 3f, 0.35f);
        }

        public static void ShieldHit(Vector3 at) { SkillFx.Burst(at, Pale, 8, 5f, 0.10f, 0.3f, 0f, false, true, true, 0.9f); SkillFx.Glow(at, Soul, 1.6f, 2.8f, 0.16f); }

        public static void ShieldBreak(Vector3 at)
        {
            SkillFx.Burst(at, Pale, 34, 7f, 0.15f, 0.6f, 1.6f, false, true, true, 0.9f);
            SkillFx.Shockwave(G(at), Soul, 1f, 4.2f, 0.35f);
        }

        /// <summary>終焉星爆：地上的星圖，兩層往相反的方向轉</summary>
        public static void StarMap(Vector3 at, float r, float time)
        {
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.03f, new Color(0.40f, 0.62f, 1f, 0.9f), r * 0.6f, r * 2.1f, time, true, true, 26f);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.04f, new Color(0.86f, 0.94f, 1f, 0.6f), r * 0.3f, r * 1.2f, time, true, true, -46f);
            StarSeal(at, r * 0.92f, time - 0.5f, Night);
            SkillFx.Swirl(at, Soul, r * 0.7f, time * 0.8f);
        }

        /// <summary>一輪往四面八方飛的劍氣，從空中斜斜地打到地上</summary>
        public static void StarRing(Vector3 from, Vector3 ground, float r, int round, BladeTone tone)
        {
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                Vector3 to = Round(ground, r, i * 360f / n + round * 13f) + Vector3.up * 0.7f;
                FxInkWave.Spawn(Vector3.Lerp(from, to, 0.12f), to, 0.34f, 2.0f, i % 2 == 0 ? 24f : -24f, i % 2 == 0 ? InkKind.Burst : InkKind.Bolt, tone);
            }
            SkillFx.Shockwave(ground, tone.body, 1f, r * 2f, 0.36f);
            SkillFx.Flash(from, tone.body, 13f, 5f, 0.3f);
            SkillFx.Shake(0.16f, 0.16f);
        }

        /// <summary>把天上的星星叫過來：光往劍尖聚</summary>
        public static void StarCall(Vector3 tip, float time)
        {
            FxFocusLines.Spawn(tip, Soul, 1.4f, time);
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = tip + Random.onUnitSphere * 5.5f; a.y = Mathf.Max(a.y, tip.y - 1f);
                StorySky.Fall(a, tip, 0.30f + i * 0.045f, i % 3 == 0 ? Warm : Soul, 0.20f);
            }
            SkillFx.Glow(tip, Pale, 0.4f, 5f, time);
        }

        /// <summary>一整片星星斜斜地落下來</summary>
        public static void StarRain(Vector3 at, float r)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector2 q = Random.insideUnitCircle * r * 0.95f; Vector3 p = at + new Vector3(q.x, 0f, q.y);
                float wait = Random.Range(0f, 0.22f);
                SpellVfx.After(wait, () =>
                {
                    StorySky.Fall(p + new Vector3(6f, 16f, 5f), p, 0.22f, Random.value < 0.3f ? Warm : Soul, 0.55f);
                    SpellVfx.After(0.22f, () => { SkillFx.Shockwave(p, Soul, 0.3f, 3.2f, 0.35f); SkillFx.Burst(p + Vector3.up * 0.2f, Pale, 10, 7f, 0.14f, 0.5f, 1.2f, true, true); });
                });
            }
        }

        public static void StarEnd(Vector3 at, float r)
        {
            FxPillar.Spawn(at, Soul, 5.5f, 26f, 0.8f);
            FxPillar.Spawn(at, Color.white, 2.2f, 26f, 0.6f);
            FxInkRing.Spawn(at + Vector3.up * 0.6f, r * 0.75f, r * 0.42f, 0f, InkKind.Flame, Night, 0.6f);
            FxInkRing.Spawn(at + Vector3.up * 0.9f, r * 0.45f, r * 0.30f, 0f, InkKind.Burst, BladeTone.Gold, 0.5f);
            PowerFx.Aura(at, Soul, 0.8f, r * 0.8f, 3.4f, 0.8f);
            FxQuad.Spawn(SkillFxEx.Crack, at + Vector3.up * 0.06f, new Color(0.08f, 0.08f, 0.16f, 0.9f), r * 0.9f, r, 1.6f, true, false);
            SkillFx.Burst(at + Vector3.up * 0.4f, new Color(0.40f, 0.36f, 0.40f), 26, 10f, 0.32f, 1.0f, 2.6f, true, false, false, 1.6f);
            SkillFx.Burst(at + Vector3.up, Pale, 90, 16f, 0.18f, 0.9f, 0.4f, false, true);
            SkillFx.Shockwave(at, Pale, 1f, r * 2.4f, 0.5f);
            SkillFx.Flash(at + Vector3.up * 3f, Soul, 26f, 9f, 0.6f);
            SkillFx.Shake(0.7f, 0.5f);
        }

        // ── 莉雅 ──

        /// <summary>換星：身邊的星星轉一圈，顏色跟著變</summary>
        public static void StarTurn(Transform who, bool dark)
        {
            Color c = dark ? Dark : Pale;
            Vector3 at = who.position;
            FxQuad.Spawn(SkillFx.Rune, G(at) + Vector3.up * 0.03f, new Color(c.r, c.g, c.b, 0.8f), 0.6f, 2.8f, 0.6f, true, true, dark ? -240f : 240f, who);
            for (int i = 0; i < 5; i++) { Vector3 a = Round(at + Vector3.up * 0.2f, 1.2f, i * 72f), b = Round(at + Vector3.up * 2.5f, 0.25f, i * 72f + 130f); StorySky.Fall(a, b, 0.28f + i * 0.03f, dark ? Dark : StorySky.Blue, 0.16f); }
            SkillFx.Glow(at + Vector3.up * 1.3f, c, 0.4f, 2.8f, 0.3f);
        }

        public static void StarHit(Vector3 at, Color c)
        {
            SkillFx.Glow(at, Pale, 0.5f, 2.6f, 0.2f);
            SkillFx.Burst(at, c, 16, 6f, 0.14f, 0.45f, 0.4f, false, true);
            FxBladeArc.Spawn(at, 90f, 2.2f, 0.7f, 0.02f, BladeTone.From(c), 0.22f, 0f, InkKind.Pierce);      // 十字的星芒
            FxBladeArc.Spawn(at, 0f, 1.7f, 0.6f, 0.02f, BladeTone.From(c), 0.22f, 0f, InkKind.Pierce);
        }

        /// <summary>月光屏障：一輪月亮升起來，光灑到每個人身上</summary>
        public static void Moon(Vector3 at)
        {
            Vector3 sky = at + Vector3.up * 4.6f;
            FxQuad.Spawn(SkillFx.Ring, sky, new Color(0.86f, 0.95f, 1f, 0.9f), 1.0f, 3.6f, 1.1f, false, true, 30f);
            SkillFx.Glow(sky, Pale, 0.8f, 4.6f, 0.9f);
            SkillFx.Shockwave(G(at), StorySky.Blue, 0.6f, 20f, 0.8f);
            foreach (var p in PlayerController.Members) if (p != null && !p.IsDead) SkillFx.Trail(sky, p.ChestAt, 0.35f, StorySky.Pale, 0.24f, 8f);
        }

        /// <summary>時間緩速：地上一個慢慢走的星之鐘</summary>
        public static void Clock(Vector3 at, float r, float time)
        {
            at = G(at);
            Color c = new Color(0.52f, 0.56f, 1f, 0.85f);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.03f, c, r * 0.5f, r * 2f, time, true, true, 10f);
            FxQuad.Spawn(SkillFx.Ring, at + Vector3.up * 0.04f, new Color(0.85f, 0.90f, 1f, 0.6f), r * 0.5f, r * 2f, time, true, true, 0f);
            for (int i = 0; i < 12; i++) { Vector3 p = Round(at, r * 0.92f, i * 30f); SpellVfx.After(i * 0.035f, () => { SkillFx.Glow(p + Vector3.up * 0.3f, Pale, 0.2f, 0.9f, time * 0.5f); SkillFx.Burst(p + Vector3.up * 0.2f, c, 4, 1.4f, 0.12f, 1.0f, -0.4f, true); }); }
            var hand = FxBladeSeal.Spawn(at);      // 兩支針
            hand.Line(at, Round(at, r * 0.82f, 35f), 0.22f, Night, 0.2f); hand.Line(at, Round(at, r * 0.52f, 150f), 0.28f, Night, 0.2f);
            SpellVfx.After(time - 0.6f, () => { if (hand != null) hand.Break(); });
            SkillFx.Shockwave(at, c, 0.5f, r * 2.2f, 0.7f);
            SkillFx.Flash(at + Vector3.up * 2f, c, 12f, 4f, 0.5f);
        }

        /// <summary>復活、祈願：光從地上升起來，星星圍著往上繞</summary>
        public static void Rise(Vector3 at)
        {
            at = G(at);
            FxPillar.Spawn(at, StorySky.Blue, 1.5f, 9f, 0.9f);
            FxPillar.Spawn(at, Color.white, 0.6f, 9f, 0.7f);
            StarSeal(at, 1.3f, 0.7f, Night);
            SkillFx.Swirl(at, Warm, 1.1f, 0.9f);
            SkillFx.Burst(at + Vector3.up * 0.3f, Pale, 26, 3.4f, 0.13f, 1.1f, -0.7f, true, false, true, 0.6f);
            SkillFx.Flash(at + Vector3.up * 1.5f, StorySky.Blue, 8f, 4f, 0.5f);
        }

        /// <summary>聖光之雨：一絲一絲的光斜斜落下來</summary>
        public static void LightRain(Vector3 c, float r)
        {
            for (int i = 0; i < 7; i++)
            {
                Vector2 q = Random.insideUnitCircle * r * 0.92f; Vector3 p = c + new Vector3(q.x, 0.1f, q.y); float w = Random.Range(0f, 0.42f);
                SpellVfx.After(w, () => { StorySky.Fall(p + new Vector3(0.9f, 6f, 0.9f), p, 0.26f, Random.value < 0.35f ? Warm : StorySky.Blue, 0.17f); SpellVfx.After(0.26f, () => SkillFx.Shockwave(p, StorySky.Blue, 0.1f, 0.9f, 0.3f)); });
            }
        }

        /// <summary>星辰祈願：好多星星慢慢落下來，圍成一圈</summary>
        public static void Prayer(Vector3 at)
        {
            at = G(at);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.03f, new Color(0.62f, 0.82f, 1f, 0.9f), 3f, 13f, 2.0f, true, true, 22f);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.04f, new Color(1f, 0.92f, 0.70f, 0.7f), 2f, 7f, 2.0f, true, true, -40f);
            for (int i = 0; i < 14; i++) { Vector3 p = Round(at, 2f + i % 4 * 1.4f, i * 47f); float w = i * 0.05f; SpellVfx.After(w, () => { StorySky.Fall(p + new Vector3(3f, 11f, 3f), p, 0.5f, p.x > at.x ? Warm : StorySky.Blue, 0.34f); SpellVfx.After(0.5f, () => SkillFx.Burst(p + Vector3.up * 0.2f, Pale, 8, 2.4f, 0.13f, 0.9f, -0.5f, true)); }); }
            SkillFx.Shockwave(at, Pale, 0.6f, 16f, 1.0f);
        }

        /// <summary>
        /// 要詠唱的星光魔法（JobMagic.Release 先問這裡）：星辰飛彈、流星墜落。神聖淨化多照顧夥伴，傷害照原本的。
        /// 回傳 true = 這一招已經放完
        /// </summary>
        public static bool Release(PlayerController p, int skill, Monster target, float mult)
        {
            switch ((SkillId)skill)
            {
                case SkillId.HolyLight:
                {
                    int n = p.inventory.weaponId == "li_staff_3" ? 4 : 3;
                    Color c = p.DarkStar ? Dark : StorySky.Blue;
                    for (int i = 0; i < n; i++) KitMissile.Spawn(p.ChestAt + p.transform.forward * 0.5f, target, 0.46f, i * 0.10f, c, 0.30f, () => Combat.PlayerMagicHitMonster(p, target, mult / 3f, Element.Light));
                    return true;
                }
                case SkillId.PurifyRain: p.Cleanse(12f); return false;
                case SkillId.Meteor:
                {
                    float r = SkillDatabase.Get(skill).radius;
                    Vector3 at = G(target.transform.position);
                    float[] part = { 0.18f, 0.18f, 0.18f, 0.46f };
                    FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.03f, new Color(0.56f, 0.76f, 1f, 0.85f), r * 0.8f, r * 2f, 1.3f, true, true, 50f);
                    for (int i = 0; i < part.Length; i++)
                    {
                        bool big = i == part.Length - 1; float share = part[i];
                        Vector2 q = big ? Vector2.zero : Random.insideUnitCircle * 1.6f; Vector3 g = at + new Vector3(q.x, 0f, q.y);
                        SpellVfx.After(i * 0.18f + (big ? 0.12f : 0f), () =>
                        {
                            StorySky.Fall(g + new Vector3(5f, 15f, 5f), g, 0.30f, big ? Warm : StorySky.Blue, big ? 1.5f : 0.6f);
                            SpellVfx.After(0.30f, () => StarLand(p, g, big ? r : r * 0.6f, big, mult * share));
                        });
                    }
                    return true;
                }
            }
            if ((SkillId)skill == SkillId.Judgment) { Galaxy(p, G(target.transform.position), SkillDatabase.Get(skill).radius, mult); return true; }
            return false;
        }

        /// <summary>銀河審判：天暗下來，敵人腳下轉出一整片銀河，星星越落越密，最後整條銀河一起壓下來</summary>
        static void Galaxy(PlayerController p, Vector3 at, float r, float mult)
        {
            var violet = new BladeTone(new Color(0.96f, 0.92f, 1f), Dark, new Color(0.16f, 0.06f, 0.44f));
            FxDuelDim.Spawn(at, 1.9f);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.03f, new Color(0.42f, 0.56f, 1f, 0.9f), r * 0.8f, r * 2.2f, 1.7f, true, true, 40f);
            FxQuad.Spawn(SkillFx.Rune, at + Vector3.up * 0.04f, new Color(0.72f, 0.48f, 1f, 0.8f), r * 0.4f, r * 1.3f, 1.7f, true, true, -75f);
            StarSeal(at, r * 0.95f, 1.5f, Night);
            for (int i = 0; i < 4; i++) { int k = i; SpellVfx.After(i * 0.16f, () => FxInkRing.Spawn(at + Vector3.up * (0.25f + k * 0.12f), r * (0.95f - k * 0.2f), r * 0.24f, k * 4f - 6f, k % 2 == 0 ? InkKind.Feather : InkKind.Burst, k % 2 == 0 ? Night : violet, 0.75f)); }
            SkillFx.Swirl(at, Soul, r * 0.8f, 1.2f); SkillFx.Swirl(at, Dark, r * 0.45f, 1.2f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f, far = r * 0.95f * Mathf.Sqrt((i + 0.5f) / 26f), w = 0.15f + 0.75f * Mathf.Sqrt(i / 26f); Vector3 g = Round(at, far, a); int k = i;
                SpellVfx.After(w, () => { StorySky.Fall(g + new Vector3(4f, 14f, 4f), g, 0.24f, k % 4 == 0 ? Warm : k % 3 == 0 ? Dark : StorySky.Blue, 0.32f); SpellVfx.After(0.24f, () => SkillFx.Burst(g + Vector3.up * 0.2f, k % 3 == 0 ? Dark : Soul, 7, 4f, 0.12f, 0.5f, 0.6f, true, true)); });
            }
            SpellVfx.After(1.15f, () =>
            {
                FxPillar.Spawn(at, new Color(0.40f, 0.46f, 1f), 3.6f, 26f, 0.75f);
                FxPillar.Spawn(at, StorySky.Blue, 1.2f, 26f, 0.6f);
                FxInkRing.Spawn(at + Vector3.up * 0.7f, r * 0.8f, r * 0.42f, 0f, InkKind.Flame, violet, 0.6f);
                FxInkRing.Spawn(at + Vector3.up * 1.0f, r * 0.5f, r * 0.3f, 6f, InkKind.Burst, Night, 0.5f);
                PowerFx.Aura(at, new Color(0.45f, 0.42f, 1f), 0.8f, r * 0.8f, 3.0f, 0.7f);
                FxQuad.Spawn(SkillFxEx.Crack, at + Vector3.up * 0.06f, new Color(0.08f, 0.06f, 0.18f, 0.9f), r * 1.0f, r * 1.1f, 1.5f, true, false);
                SkillFx.Burst(at + Vector3.up, Pale, 70, 14f, 0.16f, 0.9f, 0.4f, false, true);
                SkillFx.Shockwave(at, Dark, 1f, r * 2.4f, 0.55f);
                SkillFx.Flash(at + Vector3.up * 3f, new Color(0.55f, 0.50f, 1f), 20f, 8f, 0.5f);
                SkillFx.Shake(0.6f, 0.5f); GameAudio.SfxAt("boom", at, 0.9f);
                if (p == null || p.IsDead) return;
                foreach (var m in Monster.All.ToArray()) if (m != null && !m.IsDead && (G(m.transform.position) - at).magnitude <= r + m.data.scale * 0.3f) Combat.PlayerMagicHitMonster(p, m, mult, Element.Light);
            });
        }

        static void StarLand(PlayerController p, Vector3 at, float r, bool big, float mult)
        {
            SkillFx.Shockwave(at, StorySky.Blue, 0.4f, r * (big ? 2.4f : 1.8f), 0.45f);
            SkillFx.Burst(at + Vector3.up * 0.3f, Pale, big ? 60 : 18, big ? 12f : 7f, 0.16f, 0.7f, 1f, false, true);
            SkillFx.Flash(at + Vector3.up * 1.5f, StorySky.Blue, big ? 16f : 8f, big ? 7f : 3f, 0.4f);
            SkillFx.Shake(big ? 0.5f : 0.15f, big ? 0.4f : 0.15f);
            GameAudio.SfxAt(big ? "boom" : "imp_holy", at, big ? 0.9f : 0.6f);
            if (big)
            {
                FxPillar.Spawn(at, StorySky.Blue, 3f, 18f, 0.6f);
                PowerFx.Aura(at, StorySky.Blue, 0.6f, r * 0.85f, 2.4f, 0.7f);
                FxQuad.Spawn(SkillFxEx.Crack, at + Vector3.up * 0.05f, new Color(0.08f, 0.08f, 0.16f, 0.85f), r * 0.8f, r * 0.9f, 1.4f, true, false);
                StarSeal(at, r * 0.7f, 0.5f, Night);
            }
            if (p == null || p.IsDead) return;
            foreach (var m in Monster.All.ToArray())
            {
                if (m == null || m.IsDead) continue;
                Vector3 d = G(m.transform.position) - at;
                if (d.magnitude > r + m.data.scale * 0.3f) continue;
                Combat.PlayerMagicHitMonster(p, m, mult, Element.Light);
                if (big && !m.IsDead) m.Knockback(d.sqrMagnitude > 0.01f ? d : Vector3.forward, 2.2f, true);
            }
        }
    }
}
