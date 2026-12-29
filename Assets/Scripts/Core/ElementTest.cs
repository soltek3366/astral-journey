using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>測試用（啟動參數 -elemtest）：屬性相剋的倍率、技能和魔王的屬性、實際打出來的傷害。全程不寫存檔。</summary>
    public class ElementTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-elemtest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[ElementTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<ElementTest>();
        }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 屬性" + (ok ? "　通過：" : "　失敗：") + what);
        }

        static bool Said(string t) { foreach (var e in FloatingText.Entries) if (e.text == t) return true; return false; }

        IEnumerator Start()
        {
            // ── 相剋表 ──
            Check(Elements.Mult(Element.Water, Element.Fire) == 1.5f && Elements.Mult(Element.Fire, Element.Wood) == 1.5f && Elements.Mult(Element.Wood, Element.Water) == 1.5f, "水剋火、火剋木、木剋水 ×1.5");
            Check(Elements.Mult(Element.Fire, Element.Water) == 0.7f && Elements.Mult(Element.Wood, Element.Fire) == 0.7f && Elements.Mult(Element.Water, Element.Wood) == 0.7f, "反過來打 ×0.7");
            Check(Elements.Mult(Element.Light, Element.Dark) == 1.5f && Elements.Mult(Element.Dark, Element.Light) == 1.5f, "光與闇互剋，兩邊都 ×1.5");
            bool plainOk = true;
            for (int e = 0; e < 6; e++) plainOk &= Elements.Mult(Element.None, (Element)e) == 1f && Elements.Mult((Element)e, Element.None) == 1f;
            Check(plainOk && Elements.Mult(Element.Fire, Element.Fire) == 1f && Elements.Mult(Element.Water, Element.Light) == 1f, "無屬性、同屬性、不相關的屬性都 ×1");

            // ── 技能和魔王的屬性 ──
            int[] count = new int[6];
            for (int i = 0; i < SkillDatabase.Count; i++) count[(int)Elements.OfSkill(i)]++;
            Check(Elements.OfSkill((int)SkillId.FireLance) == Element.Fire && Elements.OfSkill((int)SkillId.FrostLance) == Element.Water && Elements.OfSkill((int)SkillId.ChainLightning) == Element.Wood
                && Elements.OfSkill((int)SkillId.Nova) == Element.Light && Elements.OfSkill((int)SkillId.BunshinKen) == Element.Dark && Elements.OfSkill((int)SkillId.Omnislash) == Element.None,
                "技能分類：無 " + count[0] + "、水 " + count[1] + "、火 " + count[2] + "、木 " + count[3] + "、光 " + count[4] + "、闇 " + count[5]);
            string[] bosses = { "puru_king", "boar_king", "bug_queen", "night_shade", "silver_fang", "blight_wing", "leo", "frost_giant", "fallen_angel", "nox" };
            string text = "";
            bool all = true;
            foreach (var b in bosses) { var e = Elements.Of(MonsterDatabase.Get(b)); all &= e != Element.None; text += MonsterDatabase.Get(b).name + Elements.Tag(e) + " "; }
            Check(all, "十個魔王都有屬性：" + text);

            // ── 實際打一隻噗嚕王（水屬性）──
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return null;
            if (StageStory.Active) StageStory.Skip();
            yield return new WaitForSeconds(0.5f);
            var P = PlayerController.Instance;
            var m = StageManager.Instance.Spawn("puru_king", P.transform.position + new Vector3(3f, 0f, 0f));
            m.hp = 9999999;
            System.Func<Element, int> deal = el => { int before = m.hp; for (int k = 0; k < 40; k++) Combat.PlayerMagicHitMonster(P, m, 1f, el); return before - m.hp; };
            FloatingText.Entries.Clear();
            int wood = deal(Element.Wood), fire = deal(Element.Fire), plain = deal(Element.None);
            float r1 = (float)wood / plain, r2 = (float)fire / plain;
            Check(r1 > 1.3f && r1 < 1.7f && r2 > 0.55f && r2 < 0.85f, "木打水 " + r1.ToString("0.00") + " 倍、火打水 " + r2.ToString("0.00") + " 倍（無屬性 40 下共 " + plain + "）");
            Check(Said("弱點!") && Said("抵抗"), "剋的時候跳「弱點!」，被剋跳「抵抗」");

            FloatingText.Entries.Clear();
            Magic.Release(P, (int)SkillId.StormCall, 1, m);
            bool weak = false;
            for (float w = 0f; w < 2f && !weak; w += Time.deltaTime) { weak = Said("弱點!"); yield return null; }   // 字只停 1 秒，每幀檢查
            Check(weak, "雷擊（木）打噗嚕王（水）會跳「弱點!」");

            FloatingText.Entries.Clear();
            Combat.PlayerActionHit(P, m, 1f);
            Check(!Said("弱點!") && !Said("抵抗"), "普通攻擊是無屬性");
            Debug.Log("[Test] 屬性測試完成：通過 " + pass + "、失敗 " + fail);
        }
    }
}
