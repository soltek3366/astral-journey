using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 8 方向 sprite 動畫：依「角色面向」和「鏡頭角度」選出對應方向的那一列，
    /// 再依動作（idle / walk / attack / hurt / sit / dead）播放影格。旋轉鏡頭時方向會跟著變（2.5D）。
    /// </summary>
    public class DirectionalSprite : MonoBehaviour
    {
        public SpriteSet set;
        public SpriteRenderer sr;
        public Transform owner;
        public string action = "idle";

        float t;
        string lastAction;

        // 一次性動作（攻擊、受傷）：播完才回到 action
        string oneShot;
        float oneShotT, oneShotLen;

        /// <summary>播一次某個動作（例如 attack），播完自動回到目前的 action；speed &gt; 1 會播快一點</summary>
        public void Play(string act, float maxSeconds = 0f)
        {
            if (set == null || !set.Has(act)) return;
            float len = set.Duration(act);
            float speed = maxSeconds > 0f && len > maxSeconds ? len / maxSeconds : 1f;
            oneShot = act;
            oneShotT = 0f;
            oneShotLen = len / speed;
            oneShotSpeed = speed;
        }
        float oneShotSpeed = 1f;

        public bool PlayingOneShot => oneShot != null;

        // 角度 0 = 面向鏡頭（S），每 45 度一格，順時針
        static readonly string[] Sector = { "S", "SE", "E", "NE", "N", "NW", "W", "SW" };

        /// <summary>在 owner 底下建立「面向鏡頭的 Visual → Body（SpriteRenderer + DirectionalSprite）」</summary>
        public static DirectionalSprite Create(Transform owner, SpriteSet set, out Transform visual)
        {
            Transform flip;
            var sr = Billboard.Create(owner, null, out visual, out flip);
            visual.GetComponent<Billboard>().flipRoot = null; // 翻轉由本元件處理
            var ds = sr.gameObject.AddComponent<DirectionalSprite>();
            ds.set = set;
            ds.sr = sr;
            ds.owner = owner;
            ds.Refresh(0f);
            return ds;
        }

        void LateUpdate()
        {
            if (action != lastAction) { t = 0f; lastAction = action; }
            t += Time.deltaTime;
            if (oneShot != null)
            {
                oneShotT += Time.deltaTime;
                if (oneShotT >= oneShotLen || action == "dead") oneShot = null;
            }
            if (oneShot != null) Refresh(oneShot, oneShotT * oneShotSpeed);
            else Refresh(action, t);
        }

        void Refresh(float time) { Refresh(action, time); }

        void Refresh(string act, float time)
        {
            if (set == null || sr == null || owner == null) return;
            var rows = set.Get(act);
            if (rows == null || rows.Length == 0) return;

            string dir = "S";
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 f = owner.forward; f.y = 0f;
                Vector3 cf = cam.transform.forward; cf.y = 0f; cf.Normalize();
                Vector3 cr = cam.transform.right; cr.y = 0f; cr.Normalize();
                float ang = Mathf.Atan2(Vector3.Dot(f, cr), Vector3.Dot(f, -cf)) * Mathf.Rad2Deg;
                dir = Sector[Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 45f) % 8];
            }

            bool flip = false;
            int row = IndexOf(set.rows, dir, rows.Length);
            if (row < 0 && set.cfg.mirror)
            {
                row = IndexOf(set.rows, Mirror(dir), rows.Length);
                flip = row >= 0;
            }
            if (row < 0) row = Nearest(dir, rows.Length, out flip);

            var frames = rows[row];
            if (frames == null || frames.Length == 0) return;
            float fps = set.Fps(act);
            int n = frames.Length;
            bool once = !set.Loops(act) || act == oneShot;
            int fi = once ? Mathf.Min(n - 1, (int)(time * fps)) : (int)(time * fps) % n;
            sr.sprite = frames[fi];
            sr.flipX = flip;
        }

        static int IndexOf(string[] rows, string d, int available)
        {
            for (int i = 0; i < rows.Length && i < available; i++)
                if (rows[i] == d) return i;
            return -1;
        }

        static string Mirror(string d)
        {
            var c = d.ToCharArray();
            for (int i = 0; i < c.Length; i++) c[i] = c[i] == 'E' ? 'W' : c[i] == 'W' ? 'E' : c[i];
            return new string(c);
        }

        /// <summary>找不到這個方向時，退而求其次：斜向 → 正向 → 南</summary>
        int Nearest(string d, int available, out bool flip)
        {
            flip = false;
            string[] tries = { d.Substring(0, 1), d.Length > 1 ? d.Substring(1, 1) : "S", "S" };
            foreach (var tr in tries)
            {
                int r = IndexOf(set.rows, tr, available);
                if (r >= 0) return r;
                if (set.cfg.mirror) { r = IndexOf(set.rows, Mirror(tr), available); if (r >= 0) { flip = true; return r; } }
            }
            return 0;
        }
    }
}
