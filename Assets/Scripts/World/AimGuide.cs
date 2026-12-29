using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 戰鬥時畫在地上的線：技能範圍（藍色能量陣）、瞄準方向（往前跑的箭頭）、鎖定的敵人（橘色準星）、回城倒數（藍圈慢慢繞滿）
    /// </summary>
    public class AimGuide : MonoBehaviour
    {
        const int Seg = 64;
        static readonly Color Blue = new Color(0.35f, 0.75f, 1f, 0.9f), Orange = new Color(1f, 0.45f, 0.12f, 0.95f);

        Transform owner;
        FxZone range, lane;
        LineRenderer recall;
        readonly LineRenderer[] ticks = new LineRenderer[4];
        Monster locked;

        public static AimGuide Create(Transform owner)
        {
            var g = new GameObject("AimGuide").AddComponent<AimGuide>();
            g.owner = owner;
            g.range = FxZone.Circle(g.transform, owner.position, 1f, Blue, new Color(0.55f, 0.9f, 1f), 0.12f);
            g.lane = FxZone.Line(g.transform, owner.position, Vector3.forward, 1f, 1f, Blue, new Color(0.6f, 0.95f, 1f), 0.5f);
            g.range.K = g.lane.K = 1f;
            g.range.Alpha(0.6f); g.lane.Alpha(0.9f);
            g.HideAim();
            g.recall = g.Line(Blue, 0.16f);
            for (int i = 0; i < 4; i++) g.ticks[i] = g.Line(Orange, 0.13f);
            return g;
        }

        LineRenderer Line(Color c, float width)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // 平貼地面
            var l = go.AddComponent<LineRenderer>();
            l.alignment = LineAlignment.TransformZ;
            l.useWorldSpace = true;
            l.sharedMaterial = SkillFx.Mat(Texture2D.whiteTexture, false);
            l.startColor = l.endColor = c;
            l.widthMultiplier = width;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.enabled = false;
            return l;
        }

        /// <summary>從 a0 度開始畫 sweep 度的圓弧</summary>
        static void Arc(LineRenderer l, Vector3 c, float r, float a0, float sweep, int n)
        {
            l.positionCount = n + 1;
            for (int i = 0; i <= n; i++)
            {
                float a = (a0 + sweep * i / n) * Mathf.Deg2Rad;
                l.SetPosition(i, new Vector3(c.x + Mathf.Sin(a) * r, 0.07f, c.z + Mathf.Cos(a) * r));
            }
            l.enabled = true;
        }

        public void Aim(float r, Vector3 dir, float halfWidth)
        {
            Vector3 p = owner.position;
            range.Size(r, 0f);
            range.transform.position = new Vector3(p.x, 0.05f, p.z);
            lane.Size(halfWidth, r - 0.6f);
            lane.transform.SetPositionAndRotation(new Vector3(p.x, 0.06f, p.z) + dir * 0.6f, Quaternion.LookRotation(dir));
            range.gameObject.SetActive(true); lane.gameObject.SetActive(true);
        }

        public void HideAim() { range.gameObject.SetActive(false); lane.gameObject.SetActive(false); }

        public void Lock(Monster m) { locked = m; }

        /// <summary>k = 0～1 回城進度；負的 = 不顯示</summary>
        public void Recall(float k)
        {
            if (k < 0f) { recall.enabled = false; return; }
            Arc(recall, owner.position, 1.3f, 0f, Mathf.Max(5f, 360f * k), Seg);
        }

        void LateUpdate()
        {
            if (owner == null) { Destroy(gameObject); return; }
            bool on = locked != null && !locked.IsDead && PlayerController.ActionMode;
            if (!PlayerController.ActionMode) { HideAim(); recall.enabled = false; }
            for (int i = 0; i < 4; i++)
            {
                if (!on) { ticks[i].enabled = false; continue; }
                Arc(ticks[i], locked.transform.position, 0.75f + locked.data.scale * 0.35f, i * 90f + Time.time * 60f, 58f, 12);   // 四段弧線慢慢轉
            }
        }
    }
}
