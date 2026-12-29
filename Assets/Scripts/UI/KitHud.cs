using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新故事的技能視窗（第 33 批）：每個人只有自己的技能。
    /// 上面拖技能到 Q、E、R、T、V，下面依序是專屬能力、主動技能、終極技能、被動技能、專屬武器。
    /// </summary>
    public partial class GameUI
    {
        static readonly Color KitGold = new Color(1f, 0.86f, 0.45f), KitDim = new Color(0.72f, 0.72f, 0.80f), KitBlue = new Color(0.66f, 0.88f, 1f);

        void KitLine(string text, GUIStyle st, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUILayout.Label(text, st);
            GUI.color = old;
        }

        void KitWindow()
        {
            var kit = P.Kit;
            GUILayout.Label(P.stats.charName + "　" + kit.title, bold);
            SkillPicker();
            skillScroll = GUILayout.BeginScrollView(skillScroll);

            KitLine("專屬能力", bold, KitGold);
            if (P.PowerKnown) { KitLine("C　" + kit.power, bold, KitBlue); GUILayout.Label(kit.powerDesc, wrapSmall); }
            else KitLine("還沒有想起來。", wrapSmall, KitDim);
            GUILayout.Space(6);

            KitLine("主動技能", bold, KitGold);
            int hidden = 0;
            foreach (var a in kit.actives) if (!KitSkill((int)a)) hidden++;
            if (hidden > 0) KitLine("還有 " + hidden + " 招沒有想起來。", wrapSmall, KitDim);
            GUILayout.Space(6);

            KitLine("終極技能", bold, KitGold);
            hidden = 0;
            foreach (var u in kit.ultimates) if (!KitSkill((int)u)) hidden++;
            if (hidden > 0) KitLine(hidden == kit.ultimates.Length ? "還沒有想起來。" : "還有一招，藏在很深的地方。", wrapSmall, KitDim);
            GUILayout.Space(6);

            KitLine("被動技能（自己會生效）", bold, KitGold);
            foreach (var p in kit.passives)
            {
                bool on = P.stats.baseLevel >= p.level;
                KitLine(p.name + (on ? "" : "　Lv " + p.level), bold, on ? Color.white : KitDim);
                if (on) GUILayout.Label(p.desc, wrapSmall);
            }
            GUILayout.Space(6);

            KitLine("專屬武器　" + kit.weaponWord, bold, KitGold);
            GUILayout.Label("拿著武器就能用裡面的招式；常常用、熟練到 100%，換了武器也不會忘記。", wrapSmall);
            string holding = P.SlotAt(0);
            foreach (var id in kit.weapons)
            {
                if (!HeroWeapons.Owned(id)) continue;
                var w = HeroWeapons.Get(id);
                KitLine(w.item.name + "（" + HeroWeapons.Quality[w.quality] + "）" + (id == holding ? "　拿在手上" : ""), bold, HeroWeapons.Tone(w.item, false, Color.white));
                GUILayout.Label((string.IsNullOrEmpty(w.effect) ? "" : w.effect + "\n") + "武器裡的招式：" + SkillDatabase.Get((int)w.teaches).name + (P.stats.baseLevel < w.teachLevel ? "（Lv " + w.teachLevel + "）" : "") + "　熟練 " + Mathf.FloorToInt(HeroWeapons.Mastery(id) * 100f) + "%", wrapSmall);
            }
            GUILayout.EndScrollView();
            GUILayout.Label(StorySkills.Hint(), wrapSmall);
            if (GUILayout.Button("關閉")) showSkills = false;
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        /// <summary>一招的說明；還沒學會就不畫，回傳 false</summary>
        bool KitSkill(int i)
        {
            int lv = P.skillLevels[i];
            if (lv <= 0) return false;
            var info = SkillDatabase.Get(i);
            string at = "";
            for (int k = 0; k < PlayerController.SkillSlots; k++) if (PlayerController.SlotSkill(k) == i) at = "　【" + PlayerController.SlotName(k) + "】";
            GUILayout.BeginHorizontal();
            KitLine(info.name.Split(' ')[0] + at + (HeroWeapons.Lent(i) ? "　（武器裡的招式）" : ""), bold, at != "" ? KitBlue : Color.white);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Lv " + lv + "/" + info.maxLevel, GUILayout.Width(62));
            GUI.enabled = P.stats.skillPoints > 0 && lv < info.maxLevel && StageProgress.CanLearn(lv);
            if (P.stats.skillPoints > 0 && GUILayout.Button("+", GUILayout.Width(28))) { P.stats.skillPoints--; P.skillLevels[i]++; }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            string wait = PlayerController.IsUltimate(i) ? "集氣滿了就能用" : "冷卻 " + PlayerController.SlotCooldown(i).ToString("0.#") + " 秒";
            GUILayout.Label("【" + Elements.Names[(int)Elements.OfSkill(i)] + "】" + info.desc + "　" + wait, wrapSmall);
            GUILayout.Space(3);
            return true;
        }
    }
}
