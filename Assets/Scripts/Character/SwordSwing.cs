using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 揮劍看得清楚：
    /// (1) 攻擊動作只播「揮刀那一段」，不再把整段（含前後很長的站姿）硬壓縮成 0.3 秒；
    /// (2) 劍身畫出一道刀光拖影（SwordTrail），鏡頭在背後也看得到劍揮過的弧線；
    /// (3) 雙手大劍用四段大劍動作，照「慢慢舉劍 → 一瞬間揮下 → 放慢收勢」的節奏播（SwingWarp）。
    /// </summary>
    public partial class PlayerController
    {
        SwordTrail swordTrail;

        /// <summary>每個攻擊動作裡「揮刀」的那一段（秒），用劍尖速度量出來的；回傳 (0,0) = 照舊播整段</summary>
        static Vector2 SwingRange(string clip)
        {
            switch (clip)
            {
                case "slash": return new Vector2(0.30f, 1.05f);    // 右手斜劈：舉劍 0.3～0.5，最快在 0.68 秒，收劍到 1.05
                case "slash2": return new Vector2(0.55f, 1.05f);   // 左劈（反手）：最快在 0.8 秒
                case "heavy": return new Vector2(0.55f, 1.50f);     // 蓄力重劈：0.55～1.0 舉劍蓄力，最快在 1.17 秒
                case "spin": return new Vector2(0.50f, 1.50f);     // 旋轉斬：最快在 0.98 秒
            }
            return Vector2.zero;   // 揮拳、施法等照舊
        }

        /// <summary>
        /// 大劍連擊的播放折線：(經過秒數, 動作片段秒數)。前段慢慢舉劍、中段一瞬間揮下（3～4 倍速）、後段放慢收勢。
        /// 用劍尖速度量的：右手斜劈最快在 0.68 秒、收割揮擊 2.7 秒、蓄力上挑 1.0～1.3 秒、重錘揮動 1.53 秒砸下
        /// </summary>
        static Vector2[] SwingWarp(string kind)
        {
            switch (kind)
            {
                case "gs_slash": return new[] { new Vector2(0f, 0.30f), new Vector2(0.13f, 0.50f), new Vector2(0.21f, 0.78f), new Vector2(0.47f, 1.05f) };
                case "gs_sweep": return new[] { new Vector2(0f, 1.95f), new Vector2(0.20f, 2.50f), new Vector2(0.29f, 2.85f), new Vector2(0.54f, 3.05f) };
                case "gs_rise": return new[] { new Vector2(0f, 0.60f), new Vector2(0.20f, 0.92f), new Vector2(0.34f, 1.40f), new Vector2(0.62f, 1.70f) };
                case "gs_slam": return new[] { new Vector2(0f, 0.85f), new Vector2(0.25f, 1.42f), new Vector2(0.32f, 1.62f), new Vector2(0.64f, 1.83f) };
            }
            return null;
        }

        /// <summary>現在用大劍連擊：裝雙手大劍，而且模型有三個大劍動作</summary>
        public bool GreatswordCombo => CharacterModels.IsGreatsword(inventory.weaponId) && anim3d != null && anim3d.Has("gs_sweep") && anim3d.Has("gs_rise") && anim3d.Has("gs_slam");

        /// <summary>刀光：揮劍、劍技動作中才畫；重擊（第三段、重斬、天裂斬、亂舞斬、金龍）是金色，其他是青色</summary>
        void UpdateSwordTrail()
        {
            if (sword3d == null) { swordTrail = null; return; }
            if (swordTrail == null || swordTrail.transform != sword3d) swordTrail = SwordTrail.Add(sword3d);
            bool swing = attackAnim > 0f && atkKind != "punch" && CharacterModels.Swings(inventory.weaponId);   // 弓、法杖不畫刀光（第 4 批）
            bool gs = atkKind.StartsWith("gs_");
            if (gs)   // 大劍：只在揮下去前後那 0.22 秒畫（舉劍、收勢不畫），刀光才乾淨俐落
            {
                float d = comboStep >= 0 ? comboT - ComboHitTime(comboStep) : InSuper ? 0f : 99f;
                swing = swing && d >= -0.10f && d <= 0.12f;
            }
            bool heavy = atkKind == "heavy" || atkKind == "spin" || atkKind == "gs_rise" || atkKind == "gs_slam";
            if (InSuper && noTrail || CutKind != null) { swordTrail.SetEmitting(false, Color.white); return; }
            swordTrail.SetEmitting(swing, heavy ? BladeTone.Gold.body : BladeTone.Azure.body, gs);
        }
    }

    /// <summary>刀光拖影：記下最近 0.16 秒「劍根→劍尖」的位置，連成一道手繪刀光，越舊越窄越淡</summary>
    public class SwordTrail : MonoBehaviour
    {
        const float Keep = 0.16f, KeepWide = 0.24f;   // 拖影長度（秒）；寬刀光（大劍）留久一點
        const int Max = 160, Rows = 6;

        struct Sample { public float t; public Vector3 a, b; }
        readonly List<Sample> samples = new List<Sample>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        float baseDist, tipDist;
        bool emitting, wide;
        float keep = Keep;
        Color color = Color.white;
        GameObject strip;
        Mesh mesh;
        Renderer look;
        MaterialPropertyBlock block;
        InkKind ink;
        float seed;

        public static SwordTrail Add(Transform weapon)
        {
            var st = weapon.GetComponent<SwordTrail>();
            return st != null ? st : weapon.gameObject.AddComponent<SwordTrail>();
        }

        void Awake()
        {
            // 劍身方向 = 武器的 +y（CharacterModels.AttachWeapon 這樣擺）；用模型的範圍量出劍尖離握把多遠
            float max = 0f;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    max = Mathf.Max(max, Vector3.Dot(c - transform.position, transform.up));
                }
            }
            tipDist = max > 0.1f ? max * 0.97f : 1f;
            baseDist = tipDist * 0.3f;   // 從劍身 3 成的地方開始（不含握把）

            strip = new GameObject("FxSwordTrail");   // 放在世界座標，頂點直接用世界位置
            mesh = new Mesh { name = "FxSwordTrail" };
            mesh.MarkDynamic();
            strip.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = strip.AddComponent<MeshRenderer>();
            look = mr;
            var m = Ink.Mat(7, false);   // 跟其他刀光同一套手繪風（第 26 批）
            if (m != null) mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public void SetEmitting(bool on, Color c, bool wideTrail = false)
        {
            if (on && !emitting) { ink = Ink.Any(); seed = Random.value; }   // 每一刀換一種造型
            emitting = on;
            if (on) { color = c; wide = wideTrail; keep = wideTrail ? KeepWide : Keep; }
        }

        void LateUpdate()   // 動畫算完之後才取劍的位置
        {
            float now = Time.time;
            if (emitting)
            {
                Vector3 up = transform.up, p = transform.position;
                var cur = new Sample { t = now, a = p + up * (wide ? tipDist * 0.1f : baseDist), b = p + up * (wide ? tipDist * 1.08f : tipDist) };
                if (samples.Count > 0)
                {
                    var last = samples[samples.Count - 1];
                    Vector3 d0 = last.b - last.a, d1 = cur.b - cur.a;
                    int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Angle(d0, d1) / 8f), 1, 24);
                    for (int i = 1; i < n; i++)   // 兩幀之間每 8 度補一格，刀光才是弧線
                    {
                        float k = (float)i / n;
                        Vector3 a = Vector3.Lerp(last.a, cur.a, k);
                        samples.Add(new Sample { t = Mathf.Lerp(last.t, cur.t, k), a = a, b = a + Vector3.Slerp(d0, d1, k) });
                    }
                }
                samples.Add(cur);
                while (samples.Count > Max) samples.RemoveAt(0);
            }
            while (samples.Count > 0 && now - samples[0].t > keep) samples.RemoveAt(0);
            Rebuild(now);
        }

        void Rebuild(float now)
        {
            if (mesh == null || strip == null) return;   // 換地圖時光帶物件可能被清掉
            mesh.Clear();
            if (samples.Count < 2) return;
            verts.Clear(); cols.Clear(); uvs.Clear(); tris.Clear();
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                float k = 1f - Mathf.Clamp01((now - s.t) / keep);   // 越新越亮
                Vector3 inner = Vector3.Lerp(s.b, s.a, (wide ? 1f : 0.85f) * Mathf.Lerp(0.55f, 1f, k));   // 越舊越窄
                var c = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.6f) * color.a);
                Vector3 outer = s.b + (s.b - s.a) * 0.22f;   // 劍尖外面留給火舌和碎片
                float age = 0.04f + 0.92f * k;
                for (int r = 0; r < Rows; r++)
                {
                    float y = r / (Rows - 1f);
                    verts.Add(Vector3.Lerp(inner, outer, y)); cols.Add(c); uvs.Add(new Vector2(age, y));
                    if (i == 0 || r == 0) continue;
                    int v = i * Rows + r, p = v - Rows;
                    tris.Add(p - 1); tris.Add(p); tris.Add(v - 1);
                    tris.Add(p); tris.Add(v); tris.Add(v - 1);
                }
            }
            if (block == null) block = new MaterialPropertyBlock();
            FxInk.Dress(block, ink, BladeTone.From(color), 2f, 0f, seed, 1f, 0.4f);
            look.SetPropertyBlock(block);
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (strip != null) Destroy(strip);
            if (mesh != null) Destroy(mesh);
        }
    }
}
