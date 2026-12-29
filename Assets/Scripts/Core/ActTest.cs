using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -acttest chest1 / chest2 / people / nox1 / nox2 / nox3 / nox4 / town）：第 19、21 批。十關的寶箱有沒有卡在東西裡、走得到、打得開；
    /// 人形敵人的跑步姿勢；說話的手勢；星影身上的特效；諾克斯的「終焉」和「萬星歸墟」；第二型態「噬星魔龍」；記憶之碑和關卡之門的造型。全程不寫存檔，也不改技能欄。
    /// </summary>
    public class ActTest : MonoBehaviour
    {
        static string mode;
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-acttest");
            if (i < 0 || i + 1 >= a.Length) return;
            mode = a[i + 1];
            SaveSystem.Disabled = true;
            StageStory.Off = true;
            var go = new GameObject("[ActTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<ActTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 動作" + (ok ? "　通過：" : "　失敗：") + what);
        }

        IEnumerator Till(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        IEnumerator Go(int no, bool hunt)
        {
            StageProgress.Import(new StageSave { unlocked = 10, rank = new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 } });
            StageManager.Enter(no, StageTask.Normal, hunt);
            yield return StageTest.WaitMap("stage" + no);
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            P.stats.baseLevel = 40;
            P.RecalcEquip();
            if (mode.StartsWith("chest")) yield return Chests();
            else if (mode == "people") { yield return Talking(); yield return People(); }
            else if (mode == "nox3") yield return DragonMoves();
            else if (mode == "nox4") yield return DragonEnd();
            else if (mode == "town") yield return TownThings();
            else yield return Nox(mode == "nox2");
            Debug.Log("[Test] 動作測試完成（" + mode + "）：通過 " + pass + "、失敗 " + fail);
            Application.Quit();
        }

        // ───────────────────────── 寶箱 ─────────────────────────

        IEnumerator Chests()
        {
            for (int no = mode == "chest2" ? 6 : 1; no <= (mode == "chest1" ? 5 : StageDatabase.Count); no++)
            {
                yield return Go(no, false);
                foreach (var m in new List<Monster>(Monster.All)) if (m != null) Destroy(m.gameObject);
                typeof(StageManager).GetField("right", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(S, 55f);   // 門先不擋
                int clear = 0, reach = 0, opened = 0;
                string bad = "";
                var cs = FindObjectsByType<StageChest>(FindObjectsInactive.Exclude);
                foreach (var c in cs)
                {
                    Vector3 at = c.transform.position;
                    var box = new Bounds(at + Vector3.up * 0.65f, new Vector3(1.7f, 1.1f, 1.1f));
                    string hit = "";
                    foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                    {
                        string n = r.name;
                        if (r.transform.IsChildOf(c.transform) || n.Contains("Shaft") || n.Contains("Halo") || n.Contains("Glow") || n.Contains("Snow") || n.Contains("FxZone")) continue;
                        if (r.bounds.size.x > 26f || r.bounds.size.z > 26f || r.bounds.max.y < 0.4f || !r.bounds.Intersects(box)) continue;
                        hit += " " + n;
                    }
                    if (hit == "") clear++; else bad += " " + c.name + "：" + hit;
                    // 從路上走過去
                    P.transform.position = new Vector3(at.x, 0f, Mathf.Sign(at.z) * 3f);
                    var look = c.GetComponent<ChestLook>();
                    for (float t = 0f; t < 6f && look.Angle < 90f; t += Time.deltaTime) { P.ClickGround(at); P.stats.hp = P.stats.MaxHP; yield return null; }
                    float d = Vector3.Scale(P.transform.position - at, new Vector3(1f, 0f, 1f)).magnitude;
                    if (d < 3f) reach++;
                    if (look.Angle >= 90f) opened++;
                }
                Check(cs.Length == 3 && clear == 3, "第 " + no + " 關：三個寶箱都沒有卡在別的東西裡" + bad);
                Check(reach == 3 && opened == 3, "第 " + no + " 關：從路上走得到（" + reach + "）、蓋子打開（" + opened + "）");
                StageManager.Leave();
                yield return StageTest.WaitMap(MapRegistry.Town);
            }
        }

        // ───────────────────────── 說話 ─────────────────────────

        IEnumerator Talking()
        {
            // 所有劇情的台詞：第一個手勢有多少種
            var kinds = new Dictionary<TalkPose.G, int>();
            int all = 0;
            for (int no = 1; no <= StageDatabase.Count; no++)
                for (int part = 0; part < 5; part++)
                {
                    string[] l = null;
                    if (part < 3 || no == 10) l = StageStory.Lines(no, part);
                    if (l == null) continue;
                    foreach (var s in l)
                    {
                        if (s.StartsWith("旁白|") || s.StartsWith("記憶|")) continue;
                        var g = TalkPose.Fit(s.Substring(s.IndexOf('|') + 1))[0];
                        int n; kinds.TryGetValue(g, out n); kinds[g] = n + 1; all++;
                    }
                }
            string list = "";
            int most = 0;
            foreach (var k in kinds) { list += " " + k.Key + k.Value; most = Mathf.Max(most, k.Value); }
            Check(all > 60 && kinds.Count >= 12 && most < all * 0.3f, "劇情 " + all + " 句台詞會用到 " + kinds.Count + " 種手勢：" + list);

            var me = TalkPose.Of("旅人");
            Check(me != null, "旅人有說話的動作");
            string[] say = { "旅人|你看，天上的星星又亮了一顆！", "旅人|……我忘記他的名字了。怎麼會這樣？", "旅人|謝謝你。我一定會把哥哥帶回來。", "旅人|不是你的錯。我們往森林那裡走吧！", "旅人|太好了！終於找到了！" };
            StartCoroutine(StageStory.Talk(say));
            yield return null;
            var used = new List<TalkPose.G>();
            float weight = 0f, move = 0f;
            var hand = P.GetComponentInChildren<TalkPose>().transform;
            var bones = new List<Transform>();
            foreach (var b in hand.GetComponentsInChildren<Transform>()) if (b.name.EndsWith("Hand")) bones.Add(b);
            for (int i = 0; i < say.Length; i++)
            {
                Vector3 lo = Vector3.one * 99f, hi = -lo;
                for (float t = 0f; t < 1.6f; t += Time.deltaTime)
                {
                    weight = Mathf.Max(weight, me.Weight);
                    if (me.Now != TalkPose.G.None && (used.Count == 0 || used[used.Count - 1] != me.Now)) used.Add(me.Now);
                    foreach (var b in bones) { Vector3 q = hand.InverseTransformPoint(b.position); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                    yield return null;
                }
                move = Mathf.Max(move, (hi - lo).magnitude);
                StageStory.Next();
                if (StageStory.Active && StageStory.Index == i) StageStory.Next();
            }
            StageStory.Skip();
            Check(new HashSet<TalkPose.G>(used).Count >= 4, "連續五句話用了不同的手勢：" + string.Join("、", used));
            Check(weight > 0.9f && move > 0.25f, "手真的有舉起來（手移動了 " + move.ToString("0.00") + " 公尺）");
            yield return new WaitForSeconds(1f);
            Check(me.Weight < 0.05f, "說完以後手放下來，回到平常的站姿");

            // 城鎮的人
            int folk = 0;
            foreach (var t in FindObjectsByType<TalkPose>(FindObjectsInactive.Exclude)) if (t != me) folk++;
            Check(folk >= 5, "城鎮裡有 " + folk + " 個人會做說話的動作");
        }

        // ───────────────────────── 人形的敵人、星影 ─────────────────────────

        IEnumerator People()
        {
            string[] ids = { "bandit", "shade_knight", "shade_mage", "stray_priest", "nox", "leo", "night_shade", "frost_giant" };
            Vector3 o = P.transform.position;
            int ok = 0; string bad = "";
            foreach (var id in ids)
            {
                var g = new GameObject("M");
                var m = g.AddComponent<Monster>();
                m.Init(MonsterDatabase.Get(id), null, o + Vector3.left * 4f);
                m.enabled = false;
                for (float t = 0f; t < 1f; t += Time.deltaTime) { m.Walk(o + Vector3.right * 40f, Time.deltaTime); m.Pose(Time.deltaTime, true); yield return null; }
                if (m.Running != null && m.Running.Weight > 0.8f) ok++; else bad += " " + id + (m.Running == null ? "（沒有）" : m.Running.Weight.ToString("0.0"));
                Destroy(g);
            }
            Check(ok == ids.Length, ids.Length + " 種人形敵人走路時都用旅人的跑步姿勢" + bad);

            // 星影：每一種都有特效，倒下以後收乾淨
            string[] jobs = { "sword", "axe", "archer", "mage", "priest", "thief" };
            int fx = 0, gone = 0; bad = "";
            var colors = new HashSet<Color>();
            foreach (var j in jobs)
                foreach (var end in new[] { "", "_x" })
                {
                    var d = MonsterDatabase.Get("echo_" + j + end);
                    var g = new GameObject("M");
                    var m = g.AddComponent<Monster>();
                    m.Init(d, null, o + Vector3.left * 4f);
                    yield return new WaitForSeconds(0.15f);
                    var a = g.GetComponent<EchoAura>();
                    if (a != null && a.Orbs >= 2 && g.transform.Find("EchoFx") != null && Elements.Of(d) != Element.None) { fx++; colors.Add(a.Main); } else bad += " " + d.id;
                    m.TakeDamage(999999, false);
                    yield return null; yield return null;
                    if (g == null || g.transform.Find("EchoFx") == null) gone++;
                    if (g != null) Destroy(g, 0.5f);
                }
            Check(fx == 12 && colors.Count == 6, "六個星影（兩種強度）身上都有特效，六種顏色" + bad);
            Check(gone == 12, "星影倒下以後，身上的特效一起散掉（" + gone + "）");
            int stages = 0; bool six = false;
            for (int no = 1; no <= StageDatabase.Count; no++)
            {
                bool any = false;
                foreach (var area in StageDatabase.Get(no).areas)
                    foreach (var w in area.waves)
                    {
                        var set = new HashSet<string>();
                        foreach (var id in w) if (MonsterDatabase.Get(id).echo) set.Add(id);
                        any |= set.Count > 0; six |= no == 10 && set.Count == 6;
                    }
                if (any) stages++;
            }
            Check(stages == 7 && six, "星影出現在 " + stages + " 關，第 10 關六個一起出現");
        }

        // ───────────────────────── 諾克斯 ─────────────────────────

        IEnumerator Nox(bool dodge)
        {
            yield return Go(10, true);
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => S.phase == StageManager.Phase.Boss, 15f);
            var boss = S.boss;
            var b = boss.GetComponent<BossNox>();
            Vector3 heart = new Vector3(S.info.bossX, 0f, 0f);

            boss.TakeDamage(boss.hp - (int)(boss.MaxHP * 0.62f), false);
            yield return Till(() => b.Ending, 25f);
            Check(b.Ending && b.Lights.Count == 3, "血量 65% 以下：放魔法「終焉」，場上有三圈星光");
            NoxLight last = b.Lights.Count == 3 ? b.Lights[2] : null;
            Vector3 goal = last == null ? heart : dodge ? last.transform.position : heart - (last.transform.position - heart);
            int lit = 0;
            for (float t = 0f; t < 10f && b.Ending; t += Time.deltaTime)
            {
                P.transform.position = goal;
                P.stats.hp = P.stats.MaxHP;
                if (lit == 0 && t > 5.2f) { lit = FindObjectsByType<NoxLight>(FindObjectsInactive.Exclude).Length; Check(lit == 1, "前兩圈會熄滅，只剩最後一圈"); }
                yield return null;
            }
            int hp = P.stats.hp;
            Check(dodge ? hp == P.stats.MaxHP : hp < P.stats.MaxHP * 0.95f, dodge ? "站在最後一圈星光裡，沒有受傷" : "站在外面會受重傷（剩 " + hp + " / " + P.stats.MaxHP + "）");
            yield return new WaitForSeconds(0.3f);
            Check(FindObjectsByType<NoxDarkStar>(FindObjectsInactive.Exclude).Length == 0 && FindObjectsByType<NoxLight>(FindObjectsInactive.Exclude).Length == 0 && Mathf.Abs(boss.transform.position.y) < 0.1f, "結束以後黑色星星、星光都收掉，諾克斯回到地上");

            boss.TakeDamage(boss.hp - (int)(boss.MaxHP * 0.32f), false);
            yield return Till(() => b.Abyss, 45f);
            Check(b.Abyss, "血量 35% 以下：放最強技能「萬星歸墟」");
            // 站著不動會被吸過去；一輪五道星光
            P.transform.position = heart + new Vector3(-9f, 0f, 0f);
            yield return Till(() => FindObjectsByType<LineWarn>(FindObjectsInactive.Exclude).Length >= 5, 4f);
            float near = Vector3.Distance(P.transform.position, heart);
            Check(near < 8.3f && FindObjectsByType<LineWarn>(FindObjectsInactive.Exclude).Length >= 5, "會把人往中間吸（9 公尺變 " + near.ToString("0.0") + " 公尺），一次五道星光");
            for (float t = 0f; t < 12f && b.Abyss; t += Time.deltaTime)
            {
                P.stats.hp = P.stats.MaxHP;
                P.transform.position = heart + new Vector3(dodge ? -11f : -4f, 0f, 0f);
                yield return null;
            }
            hp = P.stats.hp;
            Check(dodge ? hp == P.stats.MaxHP : hp < P.stats.MaxHP * 0.95f, dodge ? "跑出大紅圈就不會被炸到" : "留在大紅圈裡會受重傷（剩 " + hp + " / " + P.stats.MaxHP + "）");
            yield return new WaitForSeconds(0.3f);
            Check(!b.Abyss && FindObjectsByType<NoxDarkStar>(FindObjectsInactive.Exclude).Length == 0, "放完以後收乾淨");

            // 之後還會再放
            yield return Till(() => b.Ending || b.Abyss, 70f);
            Check(b.Ending || b.Abyss, "之後會再放一次大招");
            boss.TakeDamage(999999, false);
            yield return new WaitForSeconds(0.4f);
            Check(!boss.IsDead && S.phase == StageManager.Phase.Change && FindObjectsByType<NoxDarkStar>(FindObjectsInactive.Exclude).Length == 0 && FindObjectsByType<NoxLight>(FindObjectsInactive.Exclude).Length == 0, "放到一半打倒他，大招馬上停掉，開始變身");
        }

        // ───────────────────────── 噬星魔龍（第 21 批） ─────────────────────────

        IEnumerator ToNox()
        {
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => S.phase == StageManager.Phase.Boss, 15f);
        }

        IEnumerator Transform()
        {
            S.boss.TakeDamage(9999999, false);
            yield return Till(() => S.phase == StageManager.Phase.Boss && S.boss != null && S.boss.Dragon != null, 25f);
        }

        IEnumerator DragonMoves()
        {
            yield return Go(10, true);
            yield return ToNox();
            var nox = S.boss;
            int first = nox.MaxHP;
            nox.TakeDamage(9999999, false);
            Check(!nox.IsDead && S.phase == StageManager.Phase.Change && StageManager.Frozen, "第一型態打到 0，諾克斯沒有倒下，開始變身");
            float run = StageManager.RunTime;
            int steps = 0, last = 0;
            P.stats.hp = 50;
            P.TakeDamage(30);
            bool safe = P.stats.hp == 50, quiet = GameAudio.Want() == "";
            float t = 0f;
            bool early = false;
            for (; t < 25f && S.phase == StageManager.Phase.Change; t += Time.deltaTime) { if (NoxChange.Step != last && NoxChange.Step > 0) { last = NoxChange.Step; steps++; } early |= !NoxChange.Roared && GameAudio.Want() != ""; yield return null; }
            Check(safe && Mathf.Abs(StageManager.RunTime - run) < 0.1f, "演出時不會受傷，也不算時間");
            Check(steps == 5 && t > 7f && t < 16f, "變身演完五段（" + t.ToString("0.0") + " 秒）");
            string lost = "";
            foreach (var n in new[] { "crack", "devour", "gulp", "beat1", "beat2", "beat3", "crash", "rise", "claw", "inhale", "roar" }) { int c; GameAudio.Played.TryGetValue("nox_" + n, out c); if (c < 1 || GameAudio.ClipsOf("nox_" + n).Length != 1) lost += " " + n; }
            Check(lost == "" && !early, "變身的 11 種聲音都有播，音樂等到咆哮才進來" + lost);
            var boss = S.boss;
            var b = boss != null ? boss.GetComponent<BossNoxDragon>() : null;
            Check(b != null && boss.data.id == "nox_dragon" && boss.hp == boss.MaxHP && boss.MaxHP > first * 0.8f && boss.MaxHP < first, "換成噬星魔龍，血量重新算（" + first + " → " + (boss != null ? boss.MaxHP : 0) + "）");
            Check(quiet && GameAudio.Want() == "boss_10b" && Resources.Load<AudioClip>("Audio/Music/boss_10b") != null && Resources.Load<Texture2D>("Portraits/boss_nox_dragon") != null, "變身時先安靜，魔龍出現換成第二首音樂；有自己的頭像");
            Check(P.stats.hp == P.stats.MaxHP && StarCore.Now.Eaten >= 1f && StageSky.Now.Fury >= 1f && CameraController.Instance.target == P.transform, "普通難度補滿 HP；星核被吞掉、天空變紅、鏡頭回到玩家（HP " + P.stats.hp + "／" + P.stats.MaxHP + "、" + StarCore.Now.Eaten + "、" + StageSky.Now.Fury + "）");
            P.transform.position = new Vector3(S.info.bossX, 0f, 15f);
            yield return null; yield return null;
            Check(P.transform.position.z <= 7.01f, "不能走到龍的身體裡");

            var seen = new HashSet<string>();
            var hurt = new HashSet<string>();
            for (t = 0f; t < 60f && hurt.Count < 4; t += Time.deltaTime)
            {
                if (b.Doing == "Claw" || b.Doing == "Breath" || b.Doing == "Sweep" || b.Doing == "Stars") seen.Add(b.Doing);
                P.transform.position = new Vector3(S.info.bossX, 0f, -4f);   // 站著不動：每一招都會被打到
                string now = b.Doing;
                yield return null;
                if (P.stats.hp < P.stats.MaxHP) hurt.Add(now == "Rest" ? "" : now);
                hurt.Remove("");
                P.stats.hp = P.stats.MaxHP;
            }
            Check(seen.Count == 4, "四種招式輪流用：" + string.Join("、", seen));
            Check(hurt.Count == 4, "站著不動，每一招都會受傷：" + string.Join("、", hurt));
            boss.Daze(0);
            yield return Till(() => b.Doing == "Rest", 10f);
            yield return Till(() => b.Doing == "Claw", 30f);
            Vector3 mark = Vector3.zero;
            int hit = 0;
            for (t = 0f; t < 6f && b.Doing == "Claw"; t += Time.deltaTime)
            {
                foreach (var w in FindObjectsByType<AttackWarn>(FindObjectsInactive.Exclude)) if (w.Left < 0.5f) { mark = w.transform.position; P.transform.position = new Vector3(mark.x + (mark.x > S.info.bossX ? -w.Radius - 1.5f : w.Radius + 1.5f), 0f, -6f); }
                yield return null;
                if (P.stats.hp < P.stats.MaxHP) hit++;
                P.stats.hp = P.stats.MaxHP;
            }
            Check(hit == 0, "看到紅圈跑開，爪子就打不到");
        }

        IEnumerator DragonEnd()
        {
            yield return Go(10, true);
            yield return ToNox();
            yield return Transform();
            Check(S.boss != null && S.boss.Dragon != null, "變身成噬星魔龍");
            P.TakeDamage(9999999);
            yield return null; yield return null;
            Check(P.IsDead && S.phase == StageManager.Phase.Fail, "第二型態倒下，顯示失敗畫面");
            StageManager.Retry();
            yield return StageTest.WaitMap("stage10");
            yield return new WaitForSeconds(0.5f);
            Check(S.northEnd > 90f && S.phase == StageManager.Phase.Rest && StarCore.Now.Eaten <= 0f, "重來：從補給點開始，星核還在");
            yield return ToNox();
            Check(S.boss.data.id == "nox", "重來從第一型態打起");
            yield return Transform();
            var boss = S.boss;
            var b = boss.GetComponent<BossNoxDragon>();
            boss.TakeDamage(boss.hp - (int)(boss.MaxHP * 0.49f), false);
            yield return Till(() => b.Diving, 25f);
            Check(b.Diving, "血量一半以下：飛上天，放「星墜俯衝」");
            int dives = 0, hits = 0, rifts = 0;
            LineWarn old = null;
            for (float t = 0f; t < 16f && !b.Tired; t += Time.deltaTime)
            {
                var w = FindAnyObjectByType<LineWarn>();
                if (w != null && w != old) { old = w; dives++; }
                if (w != null && w.Contains(P.transform.position, 1f))   // 往旁邊跑開
                {
                    Vector3 side = Vector3.Cross(Vector3.up, w.Dir), o = P.transform.position - w.transform.position;
                    Vector3 to = P.transform.position + side * (4.4f - Vector3.Dot(o, side));
                    if (Mathf.Abs(to.x - S.info.bossX) > 11f || to.z > 6.5f || to.z < -15f) to = P.transform.position + side * (-4.4f - Vector3.Dot(o, side));
                    P.transform.position = to;
                }
                yield return null;
                if (P.stats.hp < P.stats.MaxHP) hits++;
                P.stats.hp = P.stats.MaxHP;
                rifts = Mathf.Max(rifts, NoxDivePath.Count);
            }
            string mute = "";
            foreach (var n in new[] { "soar", "fall", "dive1", "dive2", "dive3", "flare", "land" }) { int c; GameAudio.Played.TryGetValue("nox_" + n, out c); if (c < 1 || GameAudio.ClipsOf("nox_" + n).Length != 1) mute += " " + n; }
            Check(rifts == 3 && mute == "", "三道裂縫都留到最後一起發光，俯衝的 7 種聲音都有播（" + rifts + "）" + mute);
            Check(b.Enraged && GameAudio.SongSpeed() > 1.05f, "發怒以後音樂加快");
            Check(dives == 3 && hits == 0, "俯衝三次，離開紅色長條就不會受傷（" + dives + " 次、被打到 " + hits + "）");
            int hp = boss.hp;
            boss.TakeDamage(100, false);
            Check(b.Tired && hp - boss.hp == 150, "衝完累得趴下，傷害 1.5 倍");
            yield return Till(() => !b.Tired, 8f);
            yield return Till(() => b.Doing != "Rest", 10f);
            Check(!b.Tired && Mathf.Abs(boss.transform.position.z - 7.2f) < 1.5f, "休息完回到場地北邊繼續打");
            Check(NoxDivePath.Count == 0 && FindObjectsByType<NoxDiveComet>(FindObjectsInactive.Exclude).Length == 0, "俯衝的特效都收乾淨了");
            boss.TakeDamage(9999999, false);
            yield return null; yield return null;
            Check(boss.IsDead && S.phase == StageManager.Phase.Clear && FindObjectsByType<LineWarn>(FindObjectsInactive.Exclude).Length == 0, "打倒魔龍才算過關，場上的預告收掉");
            yield return Till(() => S.showResult, 6f);
            yield return new WaitForSeconds(1f);
            Check(S.showResult && S.northEnd > 90f && StarCore.Now.Eaten <= 0f && StageSky.Now.Fury <= 0f && FindAnyObjectByType<DragonClouds>() == null, "過關：星核回來，天空和鏡頭恢復");
        }

        // ───────────────────────── 記憶之碑、關卡之門（第 21 批） ─────────────────────────

        IEnumerator TownThings()
        {
            foreach (int have in new[] { 0, 4, 10 })
            {
                var rank = new int[10];
                for (int i = 0; i < have; i++) rank[i] = 1;
                StageProgress.Import(new StageSave { unlocked = Mathf.Min(10, have + 1), rank = rank });
                MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint);
                yield return null;
                yield return StageTest.WaitMap(MapRegistry.Town);
                yield return new WaitForSeconds(0.5f);
                var stone = MemoryStone.Now;
                Check(stone != null && stone.Lit == have, "找回 " + have + " 段記憶，記憶之碑就亮 " + have + " 顆星");
                if (have != 4) continue;
                int box = 0;
                foreach (var root in new[] { stone.transform, FindAnyObjectByType<GateLook>().transform })
                    foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.name.StartsWith("Cube")) box++;
                Check(box == 0, "記憶之碑和關卡之門都沒有用方塊");
            }
        }
    }
}
