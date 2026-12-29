using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 挑技能（動作模式的技能視窗上半部）：所有學會的技能排成圖示，
    /// 按住拖到視窗裡的 Q、E、R 三格，或直接拖到右下角的技能鈕，放開就換好。
    /// </summary>
    public partial class GameUI
    {
        const float TileR = 22f, StripR = 28f;
        static int dragSkill = -1;
        /// <summary>正在拖技能（這時候滑鼠不會讓角色走路、攻擊）</summary>
        public static bool DraggingSkill => dragSkill >= 0;

        static string SlotNames(int k) { return PlayerController.SlotName(k); }
        readonly Vector2[] stripPos = new Vector2[5], hudSlotPos = new Vector2[5];
        readonly float[] hudSlotR = new float[5];
        readonly List<int> learned = new List<int>();
        int hoverSkill = -1;
        Vector2 dragAt;

        static string ShortName(int i) { return SkillDatabase.Get(i).name.Split(' ')[0]; }

        static Color SkillColor(int i)
        {
            var info = SkillDatabase.Get(i);
            return PlayerController.IsUltimate(i) ? Amber : info.element != null ? Magic.ElementColor(info.element) : Violet;
        }

        // 技能圖示：深色圓底＋彩色外圈
        void SkillTile(Vector2 c, float r, int i, bool bright)
        {
            Color col = SkillColor(i);
            if (bright) UIArt.DrawCircle(c, r * 1.4f, new Color(col.r, col.g, col.b, 0.8f), UIArt.Glow);
            UIArt.DrawCircle(c, r, Dark, UIArt.CircleFlat);
            UIArt.DrawCircle(c, r - 3f, new Color(col.r * 0.42f, col.g * 0.42f, col.b * 0.42f, 0.95f), UIArt.CircleFlat);
            float s = r * 0.66f;
            Icon(SkillIcons[i], new Rect(c.x - s, c.y - s, s * 2f, s * 2f), Color.Lerp(col, Color.white, 0.65f));
            UIArt.DrawCircle(c, r, col, UIArt.Ring);
        }

        // 空的技能格：只有一圈淡淡的外框
        static void EmptySlot(Vector2 c, float r, bool bright)
        {
            if (bright) UIArt.DrawCircle(c, r * 1.4f, new Color(Amber.r, Amber.g, Amber.b, 0.8f), UIArt.Glow);
            UIArt.DrawCircle(c, r, new Color(Dark.r, Dark.g, Dark.b, 0.55f), UIArt.CircleFlat);
            UIArt.DrawCircle(c, r, new Color(0.75f, 0.75f, 0.82f, 0.55f), UIArt.Ring);
        }

        // 圖示上按下滑鼠 = 開始拖
        void GrabTile(Vector2 c, float r, int i)
        {
            var e = Event.current;
            bool on = Vector2.Distance(e.mousePosition, c) <= r + 2f;
            if (on && e.type == EventType.Repaint) hoverSkill = i;
            if (!on || e.type != EventType.MouseDown || e.button != 0) return;
            dragSkill = i;
            e.Use();
        }

        /// <summary>技能視窗上半部：目前的 Q、E、R ＋ 學會的技能</summary>
        void SkillPicker()
        {
            bool rp = Event.current.type == EventType.Repaint;
            if (rp) hoverSkill = -1;
            GUILayout.Label("按住技能圖示，拖到下面的格子或右下角的技能鈕，放開就換好", small);

            Rect r = GUILayoutUtility.GetRect(10f, 82f, GUILayout.ExpandWidth(true));
            int cells = PlayerController.SkillSlots;
            for (int n = 0; n < cells; n++)
            {
                int k = SlotOrder(n, cells), i = PlayerController.SlotSkill(k);
                Vector2 c = new Vector2(r.x + r.width * (cells == 5 ? 0.13f + 0.195f * n : 0.2f + 0.3f * n), r.y + 32f);
                if (rp) stripPos[k] = c + skillRect.position;   // 只有 Repaint 的位置是對的
                if (StoryMode.On && P.skillLevels[i] <= 0)      // 新故事：還沒學會任何招式的格子是空的（第 30 批）
                {
                    if (!rp) continue;
                    EmptySlot(c, StripR, DraggingSkill && PlayerController.CanSlot(k, dragSkill));
                    ShadowLabel(new Rect(c.x - (cells == 5 ? 50f : 62f), c.y - 32f, 30f, 24f), SlotNames(k), Amber, shadowStyle, 18);
                    continue;
                }
                GrabTile(c, StripR, i);
                if (!rp) continue;
                SkillTile(c, StripR, i, DraggingSkill && PlayerController.CanSlot(k, dragSkill));
                ShadowLabel(new Rect(c.x - (cells == 5 ? 50f : 62f), c.y - 32f, 30f, 24f), SlotNames(k), Amber, shadowStyle, 18);
                ShadowLabel(new Rect(c.x - 60f, c.y + StripR, 120f, 18f), ShortName(i) + (P.skillLevels[i] > 0 ? "" : "（未學）"), Color.white, shadowStyle, 12);
            }

            learned.Clear();
            for (int i = 0; i < SkillDatabase.Count; i++) if (P.skillLevels[i] > 0 && JobDatabase.Allows(P.stats.job, i)) learned.Add(i);
            const int cols = 7;
            r = GUILayoutUtility.GetRect(10f, Mathf.CeilToInt(learned.Count / (float)cols) * 62f + 4f, GUILayout.ExpandWidth(true));
            for (int n = 0; n < learned.Count; n++)
            {
                int i = learned[n];
                Vector2 c = new Vector2(r.x + r.width * (n % cols + 0.5f) / cols, r.y + 24f + n / cols * 62f);
                GrabTile(c, TileR, i);
                if (!rp) continue;
                SkillTile(c, TileR, i, hoverSkill == i && !DraggingSkill);
                ShadowLabel(new Rect(c.x - 30f, c.y + TileR - 2f, 60f, 16f), SkillDatabase.Get(i).bar, Color.white, shadowStyle, 11);
            }
            bool tale = StoryMode.On;
            string ult = PlayerController.SlotName(PlayerController.SlotR), rest = tale ? "Q、E、R、T" : "Q 或 E";
            string tip = "金色外圈是" + PlayerController.UltWord + "，只能放 " + ult + "；其他技能放 " + rest;
            if (hoverSkill >= 0) tip = ShortName(hoverSkill) + "　Lv " + P.skillLevels[hoverSkill] + (PlayerController.IsUltimate(hoverSkill) ? "　放 " + ult : "　放 " + rest + "，冷卻 " + PlayerController.SlotCooldown(hoverSkill).ToString("0.#") + " 秒");
            GUILayout.Label(tip, small);
        }

        /// <summary>滑鼠放開的位置是哪一格（-1 = 都不是）。視窗蓋住的技能鈕不算</summary>
        int SlotAt(Vector2 g)
        {
            for (int k = 0; k < PlayerController.SkillSlots; k++) if (Vector2.Distance(g, stripPos[k]) <= StripR + 8f) return k;
            if (skillRect.Contains(g)) return -1;
            for (int k = 0; k < PlayerController.SkillSlots; k++) if (Vector2.Distance(g, hudSlotPos[k]) <= hudSlotR[k] + 6f) return k;
            return -1;
        }

        static string SlotError(int slot) { string u = PlayerController.SlotName(PlayerController.SlotR); return slot == PlayerController.SlotR ? u + " 只能放" + PlayerController.UltWord : PlayerController.UltWord + "只能放 " + u; }

        /// <summary>畫面上的順序：主動技能先排，終極技能放最後（5 格的時候是 Q、E、R、T、V）</summary>
        static int SlotOrder(int n, int cells) { return cells < 5 ? n : n < 2 ? n : n == 4 ? PlayerController.SlotR : n + 1; }

        // 拖的時候圖示跟著滑鼠（用最上層的視窗畫，才不會被技能視窗蓋住）；放開就放進那一格
        void UpdateSkillDrag()
        {
            if (!DraggingSkill) return;
            if (!showSkills || !PlayerController.ActionMode) { dragSkill = -1; return; }
            Vector2 m = Event.current.mousePosition;
            if (Event.current.type == EventType.Repaint && !GameInput.LeftHeld)
            {
                int i = dragSkill, slot = SlotAt(m);
                dragSkill = -1;
                if (slot < 0) return;
                if (!PlayerController.CanSlot(slot, i)) { GameManager.Log(SlotError(slot), new Color(1f, 0.6f, 0.4f)); return; }
                PlayerController.SetSlot(slot, i);
                GameManager.Log(ShortName(i) + " 放進 " + SlotNames(slot), new Color(1f, 0.9f, 0.5f));
                return;
            }
            dragAt = m;
            GUI.Window(90, new Rect(m.x - 70f, m.y - 50f, 140f, 100f), DragWindow, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(90);
        }

        void DragWindow(int id)
        {
            if (!DraggingSkill || Event.current.type != EventType.Repaint) return;
            Vector2 c = new Vector2(70f, 50f);
            int slot = SlotAt(dragAt);
            bool ok = slot >= 0 && PlayerController.CanSlot(slot, dragSkill);
            SkillTile(c, 26f, dragSkill, ok);
            string text = slot < 0 ? ShortName(dragSkill) : ok ? "放進 " + SlotNames(slot) : SlotError(slot);
            ShadowLabel(new Rect(0f, 2f, 140f, 20f), text, slot < 0 ? Color.white : ok ? Amber : new Color(1f, 0.5f, 0.4f), shadowStyle, 13);
        }
    }
}
