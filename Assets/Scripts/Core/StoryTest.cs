using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -storytest）：第 11、12 批。十章劇情和記憶的內容、記憶圖鑑、記憶之碑、
    /// 居民隨進度變化的對話、以前的存檔。全程不寫存檔。
    /// </summary>
    public class StoryTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-storytest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[StoryTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<StoryTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 劇情" + (ok ? "　通過：" : "　失敗：") + what);
        }

        static NpcShop Npc(string id) { foreach (var n in NpcShop.All) if (n.npcId == id) return n; return null; }

        IEnumerator Town()
        {
            MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);
            yield return null;
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            Words();

            // ── 還沒出發 ──
            var stone = FindAnyObjectByType<MemoryStone>();
            Check(StageStory.MemoryCount == 0 && stone != null && stone.Lit == 0, "新的冒險：還沒有記憶，記憶之碑沒有亮");
            int first = 0;
            foreach (var p in TownTalk.People) yield return Talk(p, 0, ok => { if (ok) first++; });
            Check(first == 4, "廣場上四個人都能聊天，說話時角色不能動，說完恢復");

            string miss = "";
            foreach (var n in NpcShop.All)   // 走到每個人面前，按 F 都要對到他
            {
                P.transform.position = n.transform.position + (n.kind == NpcKind.Talk ? new Vector3(0f, 0f, -1.1f) : new Vector3(0f, 0f, -1.6f));
                yield return null;
                yield return null;
                if (P.InteractHint == null || !P.InteractHint.Contains(n.npcName)) miss += " " + n.npcName + "（" + P.InteractHint + "）";
            }
            Check(miss == "" && NpcShop.All.Count == 11, "站在 " + NpcShop.All.Count + " 個人和物件前面，按 F 都對到正確的那一個" + miss);

            // ── 對話泡泡（第 25 批）──
            Vector3 body;
            Check(GameUI.Instance.TalkFinds("旅人", out body) && body == P.transform.position && !GameUI.Instance.TalkFinds("信", out body) && !GameUI.Instance.TalkFinds("旁白", out body), "泡泡指著說話的人；信和旁白沒有人，不畫尖角");
            string off = "";
            foreach (var win in new[] { new Vector2(960f, 720f), new Vector2(1280f, 720f), new Vector2(1680f, 720f) })
                foreach (float all in new[] { 330f, 460f, 580f })
                    foreach (float h in new[] { 92f, 130f, 160f })
                        for (int i = 0; i < 25; i++)
                        {
                            var tip = new Vector2(win.x * (i % 5) / 4f, -160f + (win.y + 140f) * (i / 5) / 4f);
                            var c = GameUI.TalkPlace(win.x, win.y, all, h, true, tip);
                            float mid = c.y + h * 0.5f;
                            if (c.x < 0f || c.x + all > win.x || mid - 104f < 0f || mid + 84f > win.y) off += " " + win + tip + all + "x" + h;
                        }
            Check(off == "", "說話的人在畫面的哪裡，泡泡和頭像都完整留在畫面裡" + off);

            // ── 打贏 1～10 關 ──
            for (int i = 1; i <= 10; i++)
            {
                StageProgress.Clear(i, 1, 300f);
                int want = i <= 2 ? 1 : i <= 4 ? 2 : i <= 6 ? 3 : i <= 9 ? 4 : 5;
                if (TownTalk.Mood != want || StageStory.MemoryCount != i || !StageStory.HasMemory(i) || StageStory.HasMemory(i + 1)) Check(false, "打贏第 " + i + " 關後的進度不對：" + TownTalk.Mood);
            }
            Check(StageStory.MemoryCount == 10 && TownTalk.Mood == 5, "打贏十關：找回 10 段記憶，居民說到最後一段");
            yield return Town();
            stone = FindAnyObjectByType<MemoryStone>();
            Check(stone != null && stone.Lit == 10 && stone.Crystal && !StageEnding.Busy, "回到城鎮，記憶之碑亮了 10 顆、水晶放在上面");
            int last = 0;
            foreach (var p in TownTalk.People) yield return Talk(p, 5, ok => { if (ok) last++; });
            Check(last == 4, "四個人說的話都跟一開始不一樣");
            GameUI.Instance.OpenNpc(Npc("memory_stone"));
            yield return null;
            Check(!StageStory.Active && !StageManager.Frozen, "點記憶之碑打開圖鑑，不會卡住角色");

            // ── 存檔 ──
            StageProgress.Seen[0] = 7;
            string json = JsonUtility.ToJson(SaveSystem.Capture(P));
            StageProgress.Reset();
            StageProgress.Import(JsonUtility.FromJson<SaveData>(json).stage);
            Check(StageProgress.Seen[0] == 7 && StageStory.MemoryCount == 10, "新存檔：看過的劇情、找回的記憶都還在");
            StageProgress.Import(new StageSave { unlocked = 4, rank = new[] { 2, 1, 3 }, seen = new[] { 7, 7, 7 } });
            Check(StageProgress.Seen[0] == 0 && StageStory.MemoryCount == 3 && StageStory.Wants(1, StageStory.Open), "以前的存檔：打過的 3 關直接有記憶，再打主線會播新劇情");
            Debug.Log("[Test] 劇情測試完成：通過 " + pass + "、失敗 " + fail);
        }

        /// <summary>走到旁邊、聊天、聽完</summary>
        IEnumerator Talk(TownTalk.Person p, int mood, System.Action<bool> done)
        {
            var n = Npc(p.id);
            if (n == null) { done(false); yield break; }
            P.transform.position = n.transform.position + new Vector3(0f, 0f, -1.6f);
            GameUI.Instance.OpenNpc(n);
            yield return null;
            Vector3 at;
            bool ok = StageStory.Active && StageManager.Frozen && StageStory.Playing == 0 && StageStory.Speaker == p.name;
            ok &= GameUI.Instance.TalkFinds(p.name, out at) && (at - n.transform.position).magnitude < 1.5f;   // 泡泡的尖角指著他（第 25 批）
            int count = 0;
            for (int guard = 0; guard < 40 && StageStory.Active; guard++) { if (StageStory.LineDone) count++; StageStory.Next(); yield return null; }
            yield return null;
            done(ok && count == p.lines[mood].Length && !StageStory.Active && !StageManager.Frozen && (mood == 0 || p.lines[mood][0] != p.lines[0][0]));
        }

        // ───────────────────────── 內容 ─────────────────────────

        void Words()
        {
            string bad = "";
            int lines = 0;
            for (int no = 1; no <= 10; no++)
            {
                var c = StageStory.Get(no);
                if (c.memory == null || c.memory.Length != 3 || string.IsNullOrEmpty(c.memoryTitle) || string.IsNullOrEmpty(c.clue)) { bad += " 第" + no + "章沒有記憶"; continue; }
                for (int part = 0; part < 3; part++)
                    foreach (var l in StageStory.Lines(no, part)) { lines++; bad += Line(l, "旁白", "記憶", "旅人", "布丁", "選擇", "盜賊的聲音", "見習法師的聲音", StageDatabase.Get(no).boss); }
                if ((c.ending != null) != (no == 10) || (c.epilogue != null) != (no == 10)) bad += " 第" + no + "章的結局不對";
            }
            foreach (int part in new[] { StageStory.Ending, StageStory.Epilogue })
                foreach (var l in StageStory.Lines(10, part)) { lines++; bad += Line(l, "旁白", "旅人", "諾克斯", "莉娜", "哥哥", "雷歐", "星語嚮導", "信", "布丁"); }
            Check(bad == "", "十章共 " + lines + " 句：說話的人都對、長度都放得下、沒有舊用語" + bad);
            bad = "";
            foreach (var who in new[] { "哥哥", "莉娜", "諾克斯", "雷歐", "星語嚮導", "信", "霜牙巨人", "墮天使噗嚕" }) if (GameUI.Face(GameUI.SpeakerFace(who)) == null) bad += " " + who;
            Check(bad == "", "結局裡說話的人都有頭像" + bad);
            bad = "";
            int said = 0;
            var all = new System.Collections.Generic.List<string>();
            foreach (var x in typeof(ChapterScript).GetFields()) { var v = x.GetValue(null); if (v is string[]) all.AddRange((string[])v); else if (v is string[][]) foreach (var a in (string[][])v) all.AddRange(a); }
            foreach (var l in all) { if (l.IndexOf('|') < 0) continue; said++; bad += Line(l, "旁白", "旅人", "布丁", "奶奶", "小麥", "老鐸", "紙星星", "噗嚕王"); }
            foreach (var who in new[] { "布丁", "奶奶", "小麥", "老鐸", "紙星星" }) if (GameUI.Face(GameUI.SpeakerFace(who)) == null) bad += " " + who + "沒有頭像";
            Check(bad == "" && said > 60, "第 1 章路上的 " + said + " 句：說話的人都有頭像、長度都放得下" + bad);

            bad = "";
            lines = 0;
            foreach (var p in TownTalk.People)
            {
                if (p.lines.Length != TownTalk.Moods) bad += " " + p.name + "少一段";
                if (GameUI.Face(TownTalk.FaceOf(p.name)) == null) bad += " " + p.name + "沒有頭像";
                foreach (var set in p.lines) foreach (var l in set) { lines++; bad += Line(l, p.name, "旅人"); }
            }
            foreach (var id in new[] { "item_merchant", "weapon_merchant", "smith", "guide", "job_master" })
            {
                if (Npc(id) == null) bad += " 沒有" + id;
                for (int m = 0; m < TownTalk.Moods; m++) { string s = TownTalk.Shop(id, m); lines++; if (string.IsNullOrEmpty(s) || s.Length > 24) bad += " " + id + m; }
            }
            Check(bad == "", "居民 " + lines + " 句都對" + bad);
            Check(TownTalk.Shop("stage_gate", 0) == null && TownTalk.MoodOf(0) == 0 && TownTalk.MoodOf(9) == 4, "關卡之門不會說話，進度超過也不會出錯");
            Check(ItemDatabase.Get(StageTask.Shard).name == "星核碎屑", "素材改名成「星核碎屑」");
        }

        static string Line(string l, params string[] who)
        {
            if (l.Length > 1 && l[1] == '>') l = l.Substring(2);      // 只有選了那一邊才播的句子（第 24 批）
            int k = l.IndexOf('|');
            if (k <= 0) return " 格式錯：" + l;
            if (System.Array.IndexOf(who, l.Substring(0, k)) < 0) return " 不認識：" + l;
            if (l.Length - k - 1 > 62) return " 太長：" + l;
            return l.Contains("黑晶") ? " 舊用語：" + l : "";
        }
    }
}
