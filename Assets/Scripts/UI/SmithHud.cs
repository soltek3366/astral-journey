using UnityEngine;

namespace AstralJourney
{
    /// <summary>鐵匠的視窗（城鎮的 NPC）：用強化石、黑晶石碎片、魔王素材和金幣打造終極裝備和飾品。</summary>
    public partial class GameUI
    {
        Rect smithRect = new Rect(0, 0, 480, 560);
        Vector2 smithScroll;
        int smithTab;   // 0 終極裝備、1 飾品
        static readonly Color UltColor = new Color(1f, 0.82f, 0.3f);

        void DrawSmithWindow(float W, float H)
        {
            if (smithRect.x == 0) smithRect.position = new Vector2(W / 2 - 240, H / 2 - 280);
            smithRect = Reg(GUI.Window(9, smithRect, SmithWindow, activeNpc.npcName));
        }

        void SmithWindow(int id)
        {
            var s = P.stats;
            var inv = P.inventory;
            GUILayout.Label("帶魔王素材和強化石來，我幫你打造。終極裝備在極限難度的魔王身上也撿得到。", wrapSmall);
            GUILayout.Label("持有金幣：" + s.coins.ToString("N0") + "　強化石 " + inv.Count(StageTask.Stone) + "　星核碎屑 " + inv.Count(StageTask.Shard), bold);
            smithTab = GUILayout.Toolbar(smithTab, new[] { "終極裝備", "飾品" });
            smithScroll = GUILayout.BeginScrollView(smithScroll, GUILayout.Height(390));
            ItemData made = null;
            foreach (var d in EquipDatabase.Craftable(smithTab == 0))
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.BeginVertical();
                Color old = GUI.color;
                if (smithTab == 0) GUI.color = UltColor;
                GUILayout.Label(d.name + "（" + EquipDatabase.ClassNames[(int)d.cls] + "）　持有 " + (inv.Count(d.id) + P.Wearing(d.id)), bold);
                GUI.color = old;
                GUILayout.Label(d.desc, wrapSmall);
                NeedLine(d);
                string mats = "";
                foreach (var m in EquipDatabase.Recipe(d))
                    mats += (mats == "" ? "" : "、") + ItemDatabase.Get(m.id).name + " " + inv.Count(m.id) + "/" + m.count;
                mats += "、金幣 " + EquipDatabase.RecipeCoins(d).ToString("N0");
                bool can = EquipDatabase.CanCraft(d, s, inv);
                if (!can) GUI.color = CantColor;
                GUILayout.Label("材料：" + mats, wrapSmall);
                GUI.color = old;
                GUILayout.EndVertical();
                GUI.enabled = can;
                if (GUILayout.Button("打造", GUILayout.Width(60), GUILayout.Height(40))) made = d;
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("離開")) activeNpc = null;

            if (made != null && EquipDatabase.Craft(made, s, inv))
            {
                GameManager.Log("打造了「" + made.name + "」！", UltColor);
                if (EquipDatabase.IsUltimate(made)) Banner("終極裝備", made.name, UltColor);
                SkillFx.Burst(P.transform.position + Vector3.up, UltColor, 30, 5f, 0.18f, 0.7f, -0.3f, true);
                SaveSystem.Save(P);
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }
    }
}
