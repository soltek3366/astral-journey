using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 22 批的介面：連擊數、小怪頭上的破綻條。</summary>
    public partial class GameUI
    {
        /// <summary>右邊：連續打中幾下，每打一下跳一下；越多顏色越亮</summary>
        void DrawHits(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            int n = PlayerController.HitCount;
            float t = Time.unscaledTime - PlayerController.HitAt, a = Mathf.Clamp01((PlayerController.HitKeep - t) / 0.5f);
            if (n < 3 || a <= 0f) return;
            Color c = n >= 60 ? new Color(1f, 0.42f, 0.36f) : n >= 30 ? new Color(1f, 0.70f, 0.24f) : n >= 10 ? new Color(1f, 0.92f, 0.45f) : Color.white;
            c.a = a;
            int size = Mathf.RoundToInt((n >= 30 ? 50f : n >= 10 ? 44f : 38f) * (1f + 0.35f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.14f), 2f)));
            float x = W - 292f, y = H * (StoryMode.On ? 0.47f : 0.36f);   // 劇情模式右邊多了一排按鈕，往下移（第 31 批）
            float w = n.ToString().Length * size * 0.62f;   // 數字靠右，貼著「連擊」
            Num(new Rect(x + 122f - w, y - 34f, w + 40f, 68f), n.ToString(), c, size);
            Num(new Rect(x + 128f, y - 6f, 90f, 30f), "連擊", new Color(1f, 1f, 1f, a), 19);
            Fill(new Rect(x + 60f, y + 32f, 130f, 3f), new Color(0f, 0f, 0f, 0.5f * a));
            Fill(new Rect(x + 60f, y + 32f, 130f * Mathf.Clamp01(1f - t / PlayerController.HitKeep), 3f), c);
        }

        /// <summary>小怪血條下面的破綻條；露出破綻時寫出是哪一種</summary>
        void BreakTag(Vector2 g, Monster m)
        {
            var b = m.Breaking;
            if (b == null || (b.Bar < 0.02f && !b.On)) return;
            float w = m.data.isBoss ? 90f : 56f;
            Rect r = new Rect(g.x - w * 0.5f + 8f, g.y + 6f, w, 3f);
            Color c = b.On ? BreakInfo.Col(b.Kind) : Amber;
            Fill(new Rect(r.x - 2f, r.y, r.width + 4f, r.height + 2f), new Color(0f, 0f, 0f, 0.7f));
            Fill(new Rect(r.x, r.y, r.width * b.Bar, r.height), c);
            if (b.On) Num(new Rect(r.x - 40f, r.y + 4f, w + 80f, 20f), BreakInfo.Name(b.Kind), c, 14);
        }
    }
}
