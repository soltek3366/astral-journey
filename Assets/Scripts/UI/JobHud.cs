using UnityEngine;

namespace AstralJourney
{
    /// <summary>轉職官的視窗（城鎮的 NPC）：六個職業的特色、被動、技能，按「轉職」馬上換（會自動存檔）。</summary>
    public partial class GameUI
    {
        Rect jobRect = new Rect(0, 0, 460, 500);
        Vector2 jobScroll;

        void DrawJobWindow(float W, float H)
        {
            if (jobRect.x == 0) jobRect.position = new Vector2(W / 2 - 230, H / 2 - 250);
            jobRect = Reg(GUI.Window(8, jobRect, JobWindow, activeNpc.npcName));
        }

        void JobWindow(int id)
        {
            int cur = P.stats.job;
            GUILayout.Label("想換什麼職業？等級共用；能力點、技能點每個職業各一份，換回來時都還在。", wrapSmall);
            GUILayout.Label("目前：" + JobDatabase.Names[cur] + "　Lv " + P.stats.baseLevel, bold);
            jobScroll = GUILayout.BeginScrollView(jobScroll, GUILayout.Height(370));
            for (int j = 0; j < JobDatabase.Count; j++)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.BeginVertical();
                Color old = GUI.color;
                GUI.color = Color.Lerp(JobDatabase.Colors[j], Color.white, 0.4f);
                GUILayout.Label(JobDatabase.Names[j] + (j == cur ? "（目前）" : ""), bold);
                GUI.color = old;
                string sk = "";
                foreach (int s in JobDatabase.Skills(j)) sk += (sk == "" ? "" : "、") + SkillDatabase.Get(s).name.Split(' ')[0];
                GUILayout.Label(JobDatabase.Roles[j] + "\n被動：" + JobDatabase.Passives[j] + "\n技能：" + sk, wrapSmall);
                GUILayout.EndVertical();
                GUI.enabled = j != cur && !P.IsDead && !P.InSuper;
                if (GUILayout.Button("轉職", GUILayout.Width(64), GUILayout.Height(40)) && P.ChangeJob(j)) SaveSystem.Save(P);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("離開")) activeNpc = null;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }
    }
}
