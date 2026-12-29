using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 能量對戰的介面：上方比分、倒數、兩隊頭像；下方身上的能量和得分鈕；得分區的標示；比賽結果；入場視窗（M）。
    /// </summary>
    public partial class GameUI
    {
        bool showMatch;
        Rect matchRect = new Rect(0, 0, 400, 370);
        static readonly Color EnergyCol = new Color(1f, 0.85f, 0.25f);

        static MatchManager Match { get { return MatchManager.Instance; } }

        void DrawMatchHud(float W, float H)
        {
            if (!MatchManager.Active) return;
            DrawMatchScore(W);
            DrawEnergy(W, H);
            if (Event.current.type == EventType.Repaint)
            {
                if (Match.phase == MatchManager.Phase.Countdown) Num(new Rect(W * 0.5f - 100f, H * 0.16f, 200f, 90f), Mathf.Max(1, Mathf.CeilToInt(Match.countdown)).ToString(), Color.white, 80);
                if (Match.PlayerHidden) ShadowLabel(new Rect(W * 0.5f - 100f, H * 0.5f + 64f, 200f, 24f), "躲藏中：對手看不到你", new Color(0.85f, 1f, 0.7f), shadowStyle, 17);
            }
            if (Match.phase == MatchManager.Phase.Over) DrawResult(W, H);
        }

        // 上方中央：藍隊分數｜倒數｜橘隊分數，兩邊是隊員
        void DrawMatchScore(float W)
        {
            if (Event.current.type != EventType.Repaint) return;
            float c = W * 0.5f;
            Color b = MatchManager.TeamColor[0], o = MatchManager.TeamColor[1];
            Fill(new Rect(c - 150f, 6f, 104f, 34f), new Color(b.r * 0.6f, b.g * 0.6f, b.b * 0.6f, 0.9f));
            Fill(new Rect(c + 46f, 6f, 104f, 34f), new Color(o.r * 0.7f, o.g * 0.6f, o.b * 0.6f, 0.9f));
            Fill(new Rect(c - 46f, 2f, 92f, 42f), new Color(0.06f, 0.06f, 0.12f, 0.92f));
            Num(new Rect(c - 150f, 8f, 104f, 30f), Match.score[0].ToString(), Color.white, 24);
            Num(new Rect(c + 46f, 8f, 104f, 30f), Match.score[1].ToString(), Color.white, 24);
            int t = Mathf.CeilToInt(Match.timeLeft);
            Num(new Rect(c - 46f, 6f, 92f, 34f), (t / 60) + ":" + (t % 60).ToString("00"), Match.DoubleScore ? Amber : Color.white, 24);
            if (Match.DoubleScore && Match.Playing) ShadowLabel(new Rect(c - 60f, 42f, 120f, 16f), "得分加倍", Amber, shadowStyle, 12);

            Portrait(new Vector2(c - 172f, 23f), P.stats.charName, PlayerFace, 0, P.IsDead ? 0f : (float)P.stats.hp / P.stats.MaxHP, Match.playerRespawn);
            int nb = 1, no = 0;
            foreach (var s in Match.slots)
            {
                float x = s.team == 0 ? c - 172f - 40f * nb++ : c + 172f + 40f * no++;
                Portrait(new Vector2(x, 23f), s.name, s.model, s.team, s.trainer != null ? s.trainer.Hp : 0f, s.respawn);
            }
        }

        // 隊員圓圈：名字第一個字，底下小血條；倒下時變灰，顯示幾秒後復活
        void Portrait(Vector2 c, string name, string face, int team, float hp, float respawn)
        {
            Color col = MatchManager.TeamColor[team];
            UIArt.DrawCircle(c, 16f, hp > 0f ? new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f) : new Color(0.15f, 0.15f, 0.18f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, 16f, hp > 0f ? col : new Color(0.45f, 0.45f, 0.5f), UIArt.Ring);
            if (hp > 0f)
            {
                if (!DrawFace(c, 16f, face, col)) ShadowLabel(new Rect(c.x - 16f, c.y - 11f, 32f, 22f), name.Substring(0, 1), Color.white, shadowStyle, 14);
                Fill(new Rect(c.x - 14f, c.y + 18f, 28f, 4f), new Color(0f, 0f, 0f, 0.7f));
                Fill(new Rect(c.x - 14f, c.y + 18f, 28f * hp, 4f), team == 0 ? Leaf : Foe);
            }
            else Num(new Rect(c.x - 16f, c.y - 11f, 32f, 22f), Mathf.Max(1, Mathf.CeilToInt(respawn)).ToString(), Color.white, 15);
        }

        // 下方：身上的能量；站在對方得分區裡時出現大大的得分鈕
        void DrawEnergy(float W, float H)
        {
            bool rp = Event.current.type == EventType.Repaint;
            Vector2 c = new Vector2(W * 0.5f + 146f, H - 56f);
            if (rp)
            {
                UIArt.DrawCircle(c, 30f, Dark, UIArt.CircleFlat);
                UIArt.DrawCircle(c, 30f, EnergyCol, UIArt.Ring);
                Num(new Rect(c.x - 30f, c.y - 18f, 60f, 26f), Match.energy.ToString(), EnergyCol, 22);
                ShadowLabel(new Rect(c.x - 30f, c.y + 5f, 60f, 14f), "/ " + MatchManager.MaxEnergy, Color.white, tinyCenter, 10);
                ShadowLabel(new Rect(c.x - 30f, c.y + 29f, 60f, 18f), "能量", Color.white, shadowStyle, 12);
            }
            if (P.IsDead || !Match.Playing || Match.energy <= 0 || Match.GoalAt(MatchManager.Blue, P.transform.position) == null) return;
            Vector2 s = new Vector2(W * 0.5f, H - 150f);
            if (BattleButton(s, 40f, EnergyCol, "match", "得分 " + Match.energy, "T", 0f, 0f, true, true)) Match.ToggleScore();
            if (rp && Match.Scoring) UIArt.RoundBar(new Rect(s.x - 90f, s.y - 62f, 180f, 10f), Match.ScoringProgress, EnergyCol);
        }

        // 世界座標：得分區裝了多少、隊友的血條
        void DrawMatchTags(Camera cam)
        {
            if (!MatchManager.Active) return;
            Vector2 g;
            foreach (var z in Match.goals)
            {
                if (z.Broken || !WorldToGUI(cam, z.transform.position + Vector3.up * 4.6f, out g)) continue;
                bool open = Match.IsOpen(z);
                string t = z.capacity > 0 ? z.filled + " / " + z.capacity : open ? "主得分區" : "主得分區（未打開）";
                Num(new Rect(g.x - 90f, g.y - 12f, 180f, 24f), t, open ? MatchManager.TeamColor[z.team] : Color.gray, 16);
            }
            foreach (var t in Trainer.All)
            {
                if (t == null || !WorldToGUI(cam, t.transform.position + Vector3.up * (CharacterModels.Height + 0.4f), out g)) continue;
                if (t.slot.team == MatchManager.Blue && t.Hp > 0f) Tag(g, P.stats.baseLevel, t.slot.name, t.Hp, Sky, 56f, -1f);
                if (!t.Hidden && t.energy > 0) ShadowLabel(new Rect(g.x + 42f, g.y - 10f, 50f, 18f), "◆" + t.energy, EnergyCol, shadowLeft, 12);
                if (!t.Hidden && t.Scoring) ShadowLabel(new Rect(g.x - 50f, g.y - 44f, 100f, 18f), "得分中！", EnergyCol, shadowStyle, 13);
            }
        }

        // 小地圖：得分區、能量球、隊友
        void DrawMatchMap(Rect m)
        {
            if (!MatchManager.Active) return;
            foreach (var z in Match.goals)
            {
                Color c = z.Broken ? new Color(0.4f, 0.4f, 0.4f) : MatchManager.TeamColor[z.team];
                UIArt.DrawCircle(MapPos(m, z.transform.position), 8f, new Color(c.r, c.g, c.b, 0.45f), UIArt.CircleFlat);
                UIArt.DrawCircle(MapPos(m, z.transform.position), 8f, c, UIArt.Ring);
            }
            foreach (var o in Match.orbs) if (o != null) UIArt.DrawCircle(MapPos(m, o.transform.position), 2f, EnergyCol, UIArt.CircleFlat);
            foreach (var t in Trainer.All)
                if (t != null && !t.Hidden) UIArt.DrawCircle(MapPos(m, t.transform.position), 5f, MatchManager.TeamColor[t.slot.team], UIArt.CircleFlat);
        }

        // ───────────────────────── 結果、入場 ─────────────────────────

        void DrawResult(float W, float H)
        {
            Rect r = Reg(new Rect(W * 0.5f - 230f, H * 0.5f - 190f, 460f, 380f));
            GUI.Box(r, "");
            int res = Match.Result;
            ShadowText(new Rect(r.x, r.y + 14f, r.width, 40f), res > 0 ? "勝利！" : res < 0 ? "落敗" : "平手", res > 0 ? Amber : res < 0 ? new Color(0.7f, 0.8f, 1f) : Color.white, shadowStyle, 32);
            ShadowText(new Rect(r.x, r.y + 58f, r.width, 26f), "藍隊 " + Match.score[0] + "　：　" + Match.score[1] + " 橘隊", Color.white, shadowStyle, 18);
            float y = r.y + 98f;
            ShadowText(new Rect(r.x + 250f, y, 80f, 20f), "得分", Color.gray, shadowStyle, 12);
            ShadowText(new Rect(r.x + 340f, y, 80f, 20f), "擊倒", Color.gray, shadowStyle, 12);
            y += 22f;
            ResultRow(r, ref y, P.stats.charName + "（你）", 0, Match.playerScored, Match.playerKos);
            foreach (var s in Match.slots) ResultRow(r, ref y, s.name, s.team, s.scored, s.kos);
            ShadowText(new Rect(r.x, y + 8f, r.width, 20f), "獎勵：經驗值 " + Match.rewardExp + (res > 0 ? "、紅色藥水 x3" : ""), EnergyCol, shadowStyle, 13);
            if (GUI.Button(new Rect(r.x + 50f, r.yMax - 52f, 160f, 36f), "再來一場")) MatchManager.Restart();
            if (GUI.Button(new Rect(r.x + 250f, r.yMax - 52f, 160f, 36f), "離開競技場")) MatchManager.Leave();
        }

        void ResultRow(Rect r, ref float y, string name, int team, int scored, int kos)
        {
            Color c = MatchManager.TeamColor[team];
            if (Event.current.type == EventType.Repaint) Fill(new Rect(r.x + 24f, y, r.width - 48f, 24f), new Color(c.r, c.g, c.b, 0.22f));
            ShadowText(new Rect(r.x + 40f, y, 200f, 24f), name, Color.white, shadowLeft, 14);
            ShadowText(new Rect(r.x + 250f, y, 80f, 24f), scored.ToString(), Color.white, shadowStyle, 15);
            ShadowText(new Rect(r.x + 340f, y, 80f, 24f), kos.ToString(), Color.white, shadowStyle, 15);
            y += 27f;
        }

        void MatchWindow(int id)
        {
            GUILayout.Space(34);
            GUILayout.Label("3 對 3，5 分鐘，能量分數多的隊伍贏", bold);
            GUILayout.Space(4);
            GUILayout.Label("• 打倒怪物和對手會掉能量球，走過去就撿起來（最多帶 50）\n" +
                            "• 站進橘色得分區按 T，把能量送進去；走動或被打到會中斷\n" +
                            "• 外圍得分區裝滿 60 就擊破，之後主得分區才打開\n" +
                            "• 躲進高草叢，對手就看不到你；攻擊會現身\n" +
                            "• 自己的得分區和基地會補血，B 回基地\n" +
                            "• 剩 2 分 30 秒中央出現頭目，最後 1 分鐘得分加倍\n" +
                            "• 被打倒不會扣經驗值，會掉一半能量", wrapSmall);
            GUILayout.Space(6);
            GUILayout.Label("戰績：" + PlayerPrefs.GetInt("MatchWin", 0) + " 勝 " + PlayerPrefs.GetInt("MatchLose", 0) + " 敗 " + PlayerPrefs.GetInt("MatchDraw", 0) + " 平手", small);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(MatchManager.InArena ? "離開競技場（這場不算）" : "開始對戰", GUILayout.Height(34)))
            {
                showMatch = false;
                if (MatchManager.InArena) MatchManager.Leave(); else MatchManager.Enter();
            }
            if (GUILayout.Button("關閉")) showMatch = false;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }
    }
}
