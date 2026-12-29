using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -chaptertest）：第 24 批。從新的冒險開始，自動走完新的第 1 章：
    /// 布丁 → 風車村 → 三個地方（推石頭、敲鈴鐺、蘑菇林）→ 橋 → 花園的燈 → 埋伏 → 營火 → 魔王 → 選擇 → 結算 → 回城鎮。
    /// 用走的、用打的，不直接改位置；卡住 20 秒就算失敗。全程不寫存檔。
    /// </summary>
    public class ChapterTest : MonoBehaviour
    {
        int pass, fail, deaths, stuck;
        bool fast;                                     // -fast：三倍速（查問題用）
        void Update() { if (fast && Time.timeScale == 1f) Time.timeScale = 3f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-chaptertest") < 0) return;
            SaveSystem.Disabled = true;
            var go = new GameObject("[ChapterTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<ChapterTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }
        static ChapterOne C { get { return ChapterOne.Now; } }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
        static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 章節" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Read()
        {
            for (int guard = 0; guard < 400 && StageStory.Active; guard++) { if (StageStory.Options != null) yield break; StageStory.Next(); yield return null; }
            yield return null;
        }

        static bool Near(float r) { foreach (var m in Monster.All) if (m != null && !m.IsDead && m.enabled && Flat(m.transform.position, P.transform.position) < r) return true; return false; }

        /// <summary>倒下了就重來（跟玩家一樣從最近的休息處）</summary>
        IEnumerator Alive()
        {
            if (P == null || !P.IsDead) yield break;
            deaths++;
            Debug.Log("[Test] 章節　倒下了（等級 " + P.stats.baseLevel + "、目標「" + C.Goal + "」）");
            yield return null; yield return null;
            StageManager.Retry();
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.3f);
            dead = true;
        }
        bool dead;

        void Hung()
        {
            string who = "";
            foreach (var m in Monster.All) if (m != null && !m.IsDead && Flat(m.transform.position, P.transform.position) < 10f) { who += " " + m.data.name + m.transform.position + " HP " + m.hp; m.TakeDamage(999999, false); }
            stuck++; Debug.Log("[Test] 章節　打了 60 秒還沒打完：人在 " + P.transform.position + who);
        }

        /// <summary>走過去；路上有劇情就看完，有怪物就打。倒下會回傳（dead = true）</summary>
        IEnumerator Walk(params Vector3[] pts)
        {
            dead = false;
            foreach (var pt in pts)
            {
                float click = 0f, still = 0f; Vector3 was = P.transform.position;
                while (Flat(P.transform.position, pt) > 0.7f)
                {
                    if (StageStory.Active) { if (StageStory.Options != null) yield break; yield return Read(); continue; }
                    if (P.IsDead) { yield return Alive(); yield break; }
                    if (StageManager.Frozen) { yield return null; continue; }
                    if (Near(8f)) { float f0 = Time.time; yield return StageTest.Fight(() => Near(10f) && !StageStory.Active, 60f); still = 0f; click = 0f; if (Time.time - f0 > 58f) { Hung(); } continue; }
                    if ((click -= Time.deltaTime) <= 0f) { P.ClickGround(pt); click = 0.4f; }
                    still += Time.deltaTime;
                    if (Flat(P.transform.position, was) > 1f) { was = P.transform.position; still = 0f; }
                    if (still > 6f) { stuck++; Debug.Log("[Test] 章節　卡住：要去 " + pt + "，停在 " + P.transform.position); P.transform.position = pt; yield return null; }
                    yield return null;
                }
            }
            yield return Read();
        }

        /// <summary>站到旁邊，看得到按 F 的提示才算數，然後按下去</summary>
        IEnumerator Use(string hint, System.Action<bool> done)
        {
            yield return null; yield return null;
            NpcShop best = null;
            foreach (var n in NpcShop.All) if (n != null && n.kind == NpcKind.Story && n.GetComponent<ChapterSpot>().hint.Contains(hint) && (best == null || Flat(n.transform.position, P.transform.position) < Flat(best.transform.position, P.transform.position))) best = n;
            bool ok = best != null && P.InteractHint != null && P.InteractHint.Contains(hint);
            if (!ok) Debug.Log("[Test] 章節　沒有提示「" + hint + "」，看到的是「" + P.InteractHint + "」，人在 " + P.transform.position);
            if (ok) GameUI.Instance.OpenNpc(best);
            yield return null; yield return null;
            yield return Read();
            yield return null;
            done(ok);
        }

        IEnumerator Till(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (StageStory.Active && StageStory.Options == null) yield return Read(); yield return null; } }
        string Lv { get { return "（等級 " + P.stats.baseLevel + "、" + StageManager.RunTime.ToString("0") + " 秒、倒下 " + deaths + " 次）"; } }

        static readonly Vector3 Cross = V(-2f, 0f), Vil = V(-30f, -1.5f);

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            fast = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fast") >= 0;
            Stones();
            Lamps();
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return null;
            Check(GameUI.Solo && Buddy.Now == null, "新的冒險用單機介面；還沒遇到布丁，城鎮裡沒有牠");
            var arg = System.Environment.GetCommandLineArgs();
            int leg = System.Array.IndexOf(arg, "-leg");
            leg = leg < 0 ? 0 : int.Parse(arg[leg + 1]);      // 分段測：1 = 從花叢開始、2 = 從花園開始
            if (leg > 0)
            {
                StageProgress.Import(new StageSave { unlocked = 1, story = StageStory.Version, seen = new[] { 1 }, chapter = leg == 1 ? 13847 : 13847 + 8 + 32 + 16384, packs = 1 + 2 + 4 + 8 + 16 + 32, stars = 3 });
                while (P.stats.baseLevel < 6) P.GainExp(50);
                StageManager.Enter(1);
                yield return StageTest.WaitMap("stage1");
                yield return new WaitForSeconds(1f);
                yield return leg == 1 ? Late() : Garden();
                yield break;
            }
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return Till2(() => StageStory.Active, 4f);
            Check(StageStory.Active && ChapterMap.On && C != null && Flat(P.transform.position, ChapterMap.Start) < 0.5f, "進入第 1 章：先說故事，人站在小路上 " + P.transform.position);
            yield return Read();
            yield return new WaitForSeconds(0.3f);
            Check(S.phase == StageManager.Phase.Area && C.Goal == "沿著小路往前走" && !StageManager.Frozen, "開場說完可以自由走動，目標：" + C.Goal);
            Clear("起點");

            bool u = false;
            yield return Walk(V(-46f, -27.6f), V(-43.6f, -26.6f));
            yield return Till(() => ChapterOne.Has(ChapterOne.Step.Met), 5f);
            Check(ChapterOne.Has(ChapterOne.Step.Met) && Buddy.Now != null, "走近就遇到布丁");
            while (!ChapterOne.Has(ChapterOne.Step.Village)) { yield return Walk(V(-40f, -20f), V(-32f, -9f), V(-30f, -3f)); if (!dead) break; }
            yield return Till(() => ChapterOne.Has(ChapterOne.Step.Village), 3f);
            Check(ChapterOne.Has(ChapterOne.Step.Village) && C.Goal.Contains("0／3") && Flat(Buddy.Now.transform.position, P.transform.position) < 9f, "到風車村遇到奶奶，布丁有跟上：" + C.Goal + Lv);
            yield return Walk(V(-29.6f, 0.9f)); yield return Use("奶奶", k => u = k); Check(u, "可以再跟奶奶說話");
            yield return Walk(V(-34.4f, -8.6f)); yield return Use("小麥", k => u = k); Check(u && ChapterOne.Has(ChapterOne.Step.Wheat), "小麥唱了少一句的歌");

            // ── 蘑菇林 ──
            for (int i = 0; i < 6 && !ChapterOne.Has(ChapterOne.Step.Nest); i++) { yield return Walk(Vil, V(-18f, -1.5f), V(-8f, 0f), Cross, V(-2f, 9f), V(-0.5f, 20f), V(0f, 28f), V(0f, 33f)); if (!dead) { yield return StageTest.Fight(() => !ChapterOne.Has(ChapterOne.Step.Nest) && Near(18f) && !StageStory.Active, 90f); yield return Till(() => ChapterOne.Has(ChapterOne.Step.Nest), 5f); } if (P.IsDead) yield return Alive(); if (!dead) break; }
            Check(ChapterOne.Has(ChapterOne.Step.Nest), "蘑菇林：打贏老蘑菇噗嚕，拿到齒輪" + Lv);
            yield return Till(() => !StageManager.Frozen, 4f); yield return new WaitForSeconds(2.6f); yield return Read();
            yield return Walk(V(-6.2f, 28.4f)); yield return Use("木碗", k => u = k); Check(u && ChapterOne.Has(ChapterOne.Step.Bowls), "看得到兩個疊在一起的木碗");
            yield return Walk(V(-3f, 36f), V(-7.4f, 40.6f)); yield return Till(() => StageManager.ChestCount >= 1, 3f); Check(StageManager.ChestCount == 1, "蘑菇林的寶箱走得到");
            yield return Walk(V(2.6f, 43.4f)); yield return Use("紙星星", k => u = k); Check(u && (StageProgress.Stars & 2) != 0, "蘑菇林的紙星星撿得到");

            // ── 舊柱子 ──
            for (int i = 0; i < 4; i++) { yield return Walk(V(0f, 30f), V(-0.5f, 20f), V(-2f, 9f), Cross, V(-8f, 0f), V(-18f, -1.5f), Vil, V(-35f, 2f), V(-37f, 9f), V(-36.6f, 17f), V(-36f, 24.6f)); if (!dead) break; }
            yield return Till(() => !Near(12f), 1f);
            yield return Walk(V(-31.4f, 28.4f)); yield return Use("柱子", k => u = k); Check(u && ChapterOne.Has(ChapterOne.Step.Heights), "看得到柱子上的身高刻痕");
            yield return Solve();
            Check(ChapterOne.Has(ChapterOne.Step.Ruins), "舊柱子：三塊石頭推得到位，拿到齒輪" + Lv);
            yield return Till(() => !StageManager.Frozen, 4f); yield return new WaitForSeconds(4.2f); yield return Read();
            yield return Walk(V(-36f, 29f), V(-44.4f, 31f), V(-44.2f, 34.6f)); yield return Till(() => StageManager.ChestCount >= 2, 3f); Check(StageManager.ChestCount == 2, "舊柱子的寶箱走得到");
            yield return Walk(V(-44.4f, 31f), V(-36f, 26f), V(-36.6f, 17f), V(-37f, 9f)); yield return Use("紙星星", k => u = k); Check(u && (StageProgress.Stars & 1) != 0, "路邊的紙星星撿得到");

            yield return Late();
        }

        IEnumerator Late()
        {
            bool u = false;
            // ── 花叢 ──
            for (int i = 0; i < 4; i++) { yield return Walk(V(-35f, 2f), Vil, V(-18f, -1.5f), V(-8f, 0f), Cross, V(-2.4f, -9f), V(-5f, -20f), V(-6f, -25.6f)); if (!dead) break; }
            yield return Bells();
            Check(ChapterOne.Has(ChapterOne.Step.Maze) && ChapterOne.Has(ChapterOne.Step.Hum), "花叢：照著歌敲鈴鐺，聽到缺的那一句，拿到第三個齒輪" + Lv);
            yield return Till(() => !StageManager.Frozen, 4f); yield return new WaitForSeconds(4.2f); yield return Read();

            // ── 橋 ──
            Check(C.Goal == "把齒輪裝回風車", "三個齒輪齊了：" + C.Goal);
            for (int i = 0; i < 4; i++) { yield return Walk(V(-6f, -25.6f), V(-5f, -20f), V(-2.4f, -9f), Cross, V(-8f, 0f), V(-18f, -1.5f), V(-24.6f, 1.2f), V(-24.6f, 2.4f)); if (!dead) break; }
            yield return Use("齒輪", k => u = k);
            yield return Till(() => ChapterOne.Has(ChapterOne.Step.Bridge) && !StageManager.Frozen, 20f); yield return new WaitForSeconds(0.5f); yield return Read();
            Check(u && ChapterMap.BridgeUp && MillBlades.Now != null && MillBlades.Now.Ready && MillBlades.Now.Speed > 10f, "風車轉起來，橋升起來了");
            for (int i = 0; i < 4; i++) { yield return Walk(V(-18f, -1.5f), V(-8f, 0f), Cross, V(5.6f, 1.0f)); if (!dead) break; }
            yield return Use("老鐸", k => u = k); Check(u, "可以跟守橋的老鐸說話");
            yield return Walk(V(7f, 0f), V(20f, 0f)); Check(P.transform.position.x > 18.6f, "走得過橋");

            yield return Garden();
        }

        IEnumerator Garden()
        {
            bool u = false;
            // ── 花園 ──
            yield return Walk(V(20f, 0f), V(23.7f, 0f), V(23.7f, 5.8f)); yield return Use("名字", k => u = k); Check(u && ChapterOne.Has(ChapterOne.Step.Names), "看得到石板上的名字");
            yield return Light4();
            yield return Till(() => ChapterOne.Has(ChapterOne.Step.Lamps), 4f);
            Check(ChapterOne.Has(ChapterOne.Step.Lamps), "四盞燈都亮了" + Lv);
            for (int i = 0; i < 6 && !ChapterOne.Has(ChapterOne.Step.Ambush); i++) { yield return Till(() => !StageManager.Frozen, 5f); for (float w = 0f; w < 60f && !ChapterOne.Has(ChapterOne.Step.Ambush) && !P.IsDead; w += 0.1f) { yield return StageTest.Fight(() => Near(30f) && !StageStory.Active, 60f); yield return Read(); yield return new WaitForSeconds(0.1f); } yield return Alive(); }
            Check(ChapterOne.Has(ChapterOne.Step.Ambush), "埋伏的兩波魔物都打退" + Lv);
            yield return Walk(V(23.7f, 0f), V(23.6f, -3.6f)); yield return Use("休息", k => u = k); yield return Till(() => ChapterOne.Has(ChapterOne.Step.Camp), 5f);
            Check(u && ChapterOne.Has(ChapterOne.Step.Camp) && S.supplied && P.stats.hp == P.stats.MaxHP, "營火邊聽布丁說完，補滿 HP" + Lv);

            // ── 倒下重來：從營火開始，進度都在 ──
            string saved = JsonUtility.ToJson(StageProgress.Export());
            StageProgress.Import(JsonUtility.FromJson<StageSave>(saved));
            Check(ChapterOne.Has(ChapterOne.Step.Camp) && StageProgress.Stars == 3, "第 1 章走到哪裡會寫進存檔");
            int lv = P.stats.baseLevel, tries = 0; float t0 = 0f;
            while (tries < 6)
            {
                tries++;
                yield return Walk(V(23.7f, 0f), V(28f, 0f));
                for (float t = 0f; t < 12f && S.phase == StageManager.Phase.Rest; t += Time.deltaTime) { P.ClickGround(V(S.info.bossGateX + 6f, 0f)); yield return null; }
                yield return Till(() => S.phase == StageManager.Phase.Boss, 15f);
                t0 = StageManager.RunTime;
                yield return StageTest.Fight(() => S != null && S.phase == StageManager.Phase.Boss, 260f);
                yield return null; yield return null;
                if (S.phase != StageManager.Phase.Fail) break;
                Debug.Log("[Test] 章節　第 " + tries + " 次挑戰國王失敗（魔王剩 " + S.boss.hp + "）");
                yield return Alive();
                Check(S.phase == StageManager.Phase.Rest && S.supplied && C.Goal == "去見國王", "被國王打倒，從營火重來");
                yield return new WaitForSeconds(1f);
            }
            Check(S.phase == StageManager.Phase.Clear, "打贏噗嚕王（第 " + tries + " 次、" + (StageManager.RunTime - t0).ToString("0") + " 秒、開打時等級 " + lv + "）");
            Check(tries <= 3 && lv >= 7, "難度合適：開打時等級 " + lv + "、試了 " + tries + " 次");
            yield return Till2(() => StageStory.Active, 6f);
            StageStory.Skip();
            Check(StageStory.Options != null && StageStory.Options.Length == 2, "跳過也會停在選擇");
            StageStory.Skip(); StageStory.Next();
            Check(StageStory.Options != null, "選擇一定要自己選，不能跳過");
            StageStory.Pick(1);
            Check(StageProgress.Choice == 1 && StageStory.Active, "選了「把那一夜還給他」，後面接著對應的台詞");
            yield return Read();
            yield return Till(() => S.showResult, 6f);
            Check(S.showResult && StageProgress.Unlocked == 2 && StageStory.HasMemory(1), "顯示「第一章　完」，開放下一段路" + Lv);
            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.3f);
            Check(Buddy.Now != null, "布丁跟著回到城鎮");
            StageManager.Enter(1);
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.5f);
            Check(ChapterMap.On && StageProgress.Chapter == 0, "再去一次：從頭開始，可以重新選");
            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            StageManager.Enter(2);
            yield return StageTest.WaitMap("stage2");
            yield return new WaitForSeconds(0.5f);
            Check(!ChapterMap.On && Buddy.Now != null, "第 2 關照原本的路線，布丁一起走");
            Check(stuck == 0, "全程沒有卡住（" + stuck + " 次）");
            Debug.Log("[Test] 章節測試完成：通過 " + pass + "、失敗 " + fail);
        }

        IEnumerator Till2(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null; }

        /// <summary>重要的點都沒有被東西擋住</summary>
        void Clear(string tag)
        {
            string bad = "";
            var pts = new List<Vector3> { ChapterMap.Start, ChapterOne.MillAt + V(0f, -1.5f), V(23.6f, -3.4f), V(3f, 0f), V(-31f, -4f) };
            pts.AddRange(ChapterOne.StarAt);
            foreach (var p in pts) { Vector3 q = Obstacles.PushOut(p); if (Flat(p, q) > 0.8f || !ChapterMap.Inside(p.x, p.z, 0f)) bad += " " + p; }
            Check(bad == "", "休息處、紙星星都在走得到的空地上" + bad);
        }

        // ───────────────────────── 機關 ─────────────────────────

        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>推石頭的解法：每一步都要人走得到石頭的另一邊</summary>
        static List<Vector3Int> Plan(Vector2Int[] begin)
        {
            var from = new Dictionary<string, KeyValuePair<string, Vector3Int>>();
            var state = new Dictionary<string, Vector2Int[]>();
            var q = new Queue<string>();
            string k0 = Key(begin) + "|" + -1; from[k0] = new KeyValuePair<string, Vector3Int>(null, default); state[k0] = begin; q.Enqueue(k0);
            while (q.Count > 0)
            {
                string k = q.Dequeue(); var s = state[k];
                int on = 0; foreach (var c in s) if (System.Array.IndexOf(StonePuzzle.Goal, c) >= 0) on++;
                if (on == 3) { var way = new List<Vector3Int>(); while (from[k].Key != null) { way.Insert(0, from[k].Value); k = from[k].Key; } return way; }
                for (int i = 0; i < 3; i++)
                    for (int d = 0; d < 4; d++)
                    {
                        var to = s[i] + Dirs[d];
                        if (to.x < 0 || to.y < 0 || to.x > 4 || to.y > 4 || System.Array.IndexOf(s, to) >= 0 || System.Array.IndexOf(StonePuzzle.Wall, to) >= 0 || Route(s, new Vector2Int(-1, 0), s[i] - Dirs[d]) == null) continue;
                        var n = (Vector2Int[])s.Clone(); n[i] = to; string nk = Key(n) + "|" + -1;
                        if (from.ContainsKey(nk)) continue;
                        from[nk] = new KeyValuePair<string, Vector3Int>(k, new Vector3Int(i, d, 0)); state[nk] = n; q.Enqueue(nk);
                    }
            }
            return null;
        }
        static string Key(Vector2Int[] s) { return s[0] + "" + s[1] + s[2]; }

        /// <summary>人在格子之間走的路（外圍一圈可以繞）</summary>
        static List<Vector2Int> Route(Vector2Int[] s, Vector2Int a, Vector2Int b)
        {
            System.Func<Vector2Int, bool> free = c => c.x >= -1 && c.y >= -1 && c.x <= 5 && c.y <= 5 && System.Array.IndexOf(s, c) < 0 && System.Array.IndexOf(StonePuzzle.Wall, c) < 0 && c != new Vector2Int(-1, 2);
            if (!free(b)) return null;
            var from = new Dictionary<Vector2Int, Vector2Int> { { a, a } }; var q = new Queue<Vector2Int>(); q.Enqueue(a);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == b) { var way = new List<Vector2Int>(); while (c != a) { way.Insert(0, c); c = from[c]; } return way; }
                foreach (var d in Dirs) if (free(c + d) && !from.ContainsKey(c + d)) { from[c + d] = c; q.Enqueue(c + d); }
            }
            return null;
        }

        void Stones() { var way = Plan(StonePuzzle.Begin); Check(way != null && way.Count >= 4 && way.Count <= 14, "石頭機關有解，最少推 " + (way == null ? -1 : way.Count) + " 下"); }

        IEnumerator Solve()
        {
            var z = FindAnyObjectByType<StonePuzzle>();
            var way = Plan(StonePuzzle.Begin); int bad = 0;
            var here = new Vector2Int(2, -1);
            yield return Walk(z.Pos(here));
            foreach (var step in way)
            {
                var s = new[] { z.Cellof(0), z.Cellof(1), z.Cellof(2) };
                var to = s[step.x] - Dirs[step.y];
                var route = Route(s, here, to);
                if (route == null) { bad++; break; }
                foreach (var c in route) yield return Walk(z.Pos(c));
                here = to;
                var was = z.Cellof(step.x); bool ok = false;
                P.transform.rotation = Quaternion.LookRotation(z.StoneAt(step.x) - P.transform.position);
                yield return Use("推石頭", k => ok = k);
                yield return new WaitForSeconds(0.55f);
                if (!ok || z.Cellof(step.x) != was + Dirs[step.y]) { bad++; Debug.Log("[Test] 章節　第 " + step.x + " 塊沒推到：" + was + "→" + z.Cellof(step.x) + "，人在 " + P.transform.position); if (z.Cellof(step.x) == was) z.TryPush(step.x, Dirs[step.y]); yield return new WaitForSeconds(0.55f); }
            }
            Check(bad == 0, "每一塊石頭都從旁邊推得動（" + way.Count + " 下，" + bad + " 次不對）");
            yield return Till(() => ChapterOne.Has(ChapterOne.Step.Ruins), 3f);
        }

        IEnumerator Bells()
        {
            // 每個鈴鐺前面的路：從北邊的缺口進去
            Vector3 m = ChapterMap.Maze;
            var way = new[] { new[] { m + V(-8.2f, 5.4f), m + V(-9.4f, 0.3f) }, new[] { m + V(-8f, 4.8f), m + V(0f, 8.2f), m + V(7.6f, 4.4f), m + V(8f, 1.6f), m + V(6.1f, -3.2f) }, new[] { m + V(5.6f, -6.4f), m + V(0.4f, -9.2f), m + V(-0.6f, -9.4f) }, new[] { m + V(0f, -7f), m + V(0f, -3.4f), m + V(-2.2f, -0.9f) } };
            int bad = 0; bool u = false;
            for (int round = 0; round < 3 && !ChapterOne.Has(ChapterOne.Step.Maze); round++)
            {
                if (round > 0) yield return Walk(m + V(0f, -3.4f), m + V(0f, -7f), m + V(-6.4f, -5.4f), m + V(-8.2f, 0f));
                for (int i = 0; i < 4; i++) { yield return Walk(way[i]); if (dead) { yield return Walk(V(-18f, -1.5f), V(-8f, 0f), Cross, V(-2.4f, -9f), V(-5f, -20f), V(-6f, -25.6f)); break; } yield return Use("敲" + BellPuzzle.Names[i], k => u = k); if (!u) bad++; yield return new WaitForSeconds(0.3f); }
                yield return Till(() => ChapterOne.Has(ChapterOne.Step.Maze), 2f);
            }
            Check(bad == 0, "四個鈴鐺都走得到、敲得到（" + bad + " 個不行）");
        }

        static int LampPress(bool[] on)
        {
            int best = 99, bits = 0;
            for (int m = 0; m < 16; m++) { var s = (bool[])on.Clone(); int n = 0; for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) { n++; s[i] = !s[i]; s[(i + 1) % 4] = !s[(i + 1) % 4]; } if (s[0] && s[1] && s[2] && s[3] && n < best) { best = n; bits = m; } }
            return best < 99 ? bits : -1;
        }
        void Lamps() { Check(LampPress(new[] { true, false, true, false }) > 0, "燈的機關有解"); }

        IEnumerator Light4()
        {
            var z = FindAnyObjectByType<LampPuzzle>(); int bits = LampPress(new[] { z.On(0), z.On(1), z.On(2), z.On(3) }), bad = 0; bool u = false;
            for (int i = 0; i < 4; i++)
            {
                if ((bits & (1 << i)) == 0) continue;
                yield return Walk(V(23.7f, 4f), LampPuzzle.Spot(i) + V(0f, -1.5f)); yield return Use("碰一下燈", k => u = k); if (!u) bad++;
            }
            Check(bad == 0, "每盞燈都碰得到");
        }
    }
}
