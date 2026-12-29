using UnityEngine;

namespace AstralJourney
{
    /// <summary>第 12 批的介面：結束畫面（五頁，慢慢淡入淡出，後面是星空）</summary>
    public partial class GameUI
    {
        void DrawEnding(float W, float H)
        {
            Reg(new Rect(0f, 0f, W, H));
            if (Event.current.type != EventType.Repaint) return;
            float t = StageEnding.Credits;
            int page = Mathf.Clamp((int)(t / StageEnding.PageTime), 0, StageEnding.Pages - 1);
            float k = t - page * StageEnding.PageTime;
            float a = Mathf.Clamp01(k / 0.8f) * Mathf.Clamp01((StageEnding.PageTime - k) / 0.6f);
            Fill(new Rect(0f, 0f, W, H), new Color(0.03f, 0.03f, 0.09f, Mathf.Clamp01(t / 1.2f) * 0.94f));
            for (int i = 0; i < 90; i++)   // 星空：每顆星自己一閃一閃
            {
                float x = Mathf.Repeat(i * 0.6180f, 1f) * W, y = Mathf.Repeat(i * 0.3247f + 0.11f, 1f) * H, tw = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * (0.5f + i % 7 * 0.13f) + i));
                float s = i % 11 == 0 ? 4f : i % 4 == 0 ? 2.6f : 1.7f;
                Fill(new Rect(x, y, s, s), new Color(1f, 0.95f, 0.82f, tw * Mathf.Clamp01(t / 2f) * 0.85f));
            }
            Color gold = new Color(1f, 0.84f, 0.40f, a), white = new Color(1f, 1f, 1f, a), dim = new Color(0.78f, 0.80f, 0.95f, a);
            float cy = H * 0.5f;
            if (page == 0)
            {
                ShadowLabel(new Rect(0f, cy - 70f, W, 80f), "星之旅詩", gold, shadowStyle, 60);
                ShadowLabel(new Rect(0f, cy + 18f, W, 30f), "第五章　星之彼岸　完", white, shadowStyle, 22);
            }
            else if (page == 1)
            {
                ShadowLabel(new Rect(0f, cy - 190f, W, 34f), "找回的十段記憶", gold, shadowStyle, 24);
                for (int i = 0; i < StageDatabase.Count; i++)
                {
                    float x = W * 0.5f + (i % 2 == 0 ? -330f : 20f), y = cy - 136f + (i / 2) * 58f;
                    if (a > 0.5f) DrawFace(new Vector2(x + 24f, y + 22f), 21f, "boss_" + StageDatabase.Get(i + 1).bossId, gold);
                    ShadowLabel(new Rect(x + 58f, y, 260f, 24f), "〈" + StageStory.Get(i + 1).memoryTitle + "〉", white, shadowLeft, 18);
                    ShadowLabel(new Rect(x + 60f, y + 23f, 260f, 20f), StageDatabase.Get(i + 1).boss, dim, shadowLeft, 13);
                }
            }
            else if (page == 2)
            {
                ShadowLabel(new Rect(0f, cy - 62f, W, 34f), "忘記了，也沒關係。", white, shadowStyle, 26);
                ShadowLabel(new Rect(0f, cy - 14f, W, 34f), "只要有人還記得，", white, shadowStyle, 26);
                ShadowLabel(new Rect(0f, cy + 34f, W, 34f), "就沒有誰真的不見。", white, shadowStyle, 26);
            }
            else if (page == 3)
            {
                ShadowLabel(new Rect(0f, cy - 70f, W, 40f), (P.stats.charName == "旅人" ? "旅人" : "旅人　" + P.stats.charName), gold, shadowStyle, 32);
                ShadowLabel(new Rect(0f, cy - 14f, W, 30f), P.stats.jobName + "　等級 " + P.stats.baseLevel, white, shadowStyle, 20);
                ShadowLabel(new Rect(0f, cy + 26f, W, 30f), "謝謝你，一路走到這裡。", white, shadowStyle, 22);
            }
            else
            {
                ShadowLabel(new Rect(0f, cy - 40f, W, 70f), "完", gold, shadowStyle, 56);
                ShadowLabel(new Rect(0f, cy + 60f, W, 24f), "最終魔王音樂　Colossal Boss Battle Theme　作者 Matthew Pablo（CC BY 3.0，調整過音量）", dim, shadowStyle, 14);
            }
            ShadowLabel(new Rect(W - 330f, H - 40f, 310f, 24f), "點一下看下一頁　Esc 結束", new Color(1f, 1f, 1f, 0.45f), shadowRight, 13);
        }
    }
}
