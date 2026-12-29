using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -feeltest）：第 10 批。按鍵記住、完美閃避、反擊、受傷回饋、十個魔王的暈眩條、
    /// 所有音效音樂和頭像都讀得到、改名字、舊存檔的名字。全程不寫存檔，也不改技能欄。
    /// </summary>
    [DefaultExecutionOrder(1000)]   // 最後才更新：量魔王的姿勢要等它擺好
    public class FeelTest : MonoBehaviour
    {
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-feeltest") < 0) return;
            SaveSystem.Disabled = true;
            StageStory.Off = true;
            var go = new GameObject("[FeelTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<FeelTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 手感" + (ok ? "　通過：" : "　失敗：") + what);
        }

        float tall = 1f;   // 魔王站著的時候多高

        /// <summary>身體最高的地方離地多高（公尺，會飛的也算進去）</summary>
        static float Span(Monster m)
        {
            float hi = 0f;
            foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var b in r.bones)
                    if (b != null) hi = Mathf.Max(hi, b.position.y);
            return hi;
        }

        void LateUpdate()
        {
            var m = S != null ? S.boss : null;
            if (m != null && m.boss != null && !m.boss.Dizzy && m.boss.DizzyCount == 0) tall = Mathf.Lerp(tall, Span(m), Time.deltaTime * 4f);   // 平常站著的平均高度
        }

        static int Count(string sfx) { int n; GameAudio.Played.TryGetValue(sfx, out n); return n; }

        IEnumerator Till(System.Func<bool> ok, float max)
        {
            for (float t = 0f; t < max && !ok(); t += Time.deltaTime) { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; yield return null; }
        }

        IEnumerator Ready() { yield return Till(() => !P.Dodging && P.DodgeCooldown <= 0f && !P.Busy, 3f); }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            Check(GameAudio.Song == "town", "城鎮播城鎮的音樂");
            Files();
            Names();

            StageProgress.Import(new StageSave { unlocked = 10, rank = new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 } });
            StageManager.Enter(1, StageTask.Normal, true);
            yield return StageTest.WaitMap("stage1");
            yield return new WaitForSeconds(0.5f);
            Check(GameAudio.Song == GameAudio.StageSong(1), "第 1 關播自己的音樂");
            P.transform.position = new Vector3(S.info.restX - 12f, 0f, 0f);
            yield return Keys();
            yield return Perfect();
            yield return Hurt();
            yield return Boss(1);
            for (int no = 2; no <= 10; no++)
            {
                StageManager.Enter(no, StageTask.Normal, true);
                yield return StageTest.WaitMap("stage" + no);
                yield return new WaitForSeconds(0.3f);
                yield return Boss(no);
            }
            StageManager.Leave();
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            Check(GameAudio.Song == "town" && Mathf.Approximately(Time.timeScale, 1f), "回到城鎮，音樂換回來、時間速度正常");
            Debug.Log("[Test] 手感測試完成：通過 " + pass + "、失敗 " + fail);
        }

        // ───────────────────────── 檔案 ─────────────────────────

        void Files()
        {
            string miss = "";
            int n = 0;
            foreach (var s in new[] { "swing", "heavy", "arrow", "hit", "cut", "crit", "slam", "boom", "roll", "hurt", "die", "slime", "roar", "fire", "ice", "thunder", "wind", "cast", "skill", "ult",
                                      "click", "chest", "pickup", "coin", "potion", "gate", "equip", "levelup", "heal", "ready", "warn", "perfect", "break" })
            {
                int k = GameAudio.ClipsOf(s).Length;
                n += k;
                if (k == 0) miss += " " + s;
            }
            var songs = new System.Collections.Generic.HashSet<string> { "title", "town", "field", "battle", "victory" };
            for (int i = 1; i <= 10; i++) { songs.Add(GameAudio.StageSong(i)); songs.Add(GameAudio.BossSong(i)); }
            foreach (var s in songs) if (Resources.Load<AudioClip>("Audio/Music/" + s) == null) miss += " 音樂" + s;
            Check(miss == "" && n == 56 && songs.Count == 25, "音效 " + n + " 個、音樂 " + songs.Count + " 首都讀得到，10 關和 10 個魔王都不一樣" + miss);
            Drops();

            miss = "";
            foreach (var j in new[] { "hero_sword", "hero_archer", "hero_mage", "hero_priest", "hero_thief", "hero_axe" }) if (GameUI.Face(j) == null) miss += " " + j;
            foreach (var j in new[] { "chr_female_mage", "chr_priest", "chr_mage", "chr_archer", "chr_thief" }) if (GameUI.Face(j) == null) miss += " " + j;
            for (int i = 1; i <= 10; i++)
            {
                var s = StageDatabase.Get(i);
                if (GameUI.Face(GameUI.SpeakerFace(s.boss)) == null) miss += " " + s.boss;
            }
            if (GameUI.Face(GameUI.SpeakerFace("旅人")) == null) miss += " 旅人";
            Check(miss == "", "六個職業、對戰隊友、十個魔王的頭像都有圖" + miss);
            Check(GameUI.SpeakerFace("旁白") == null && GameUI.SpeakerFace("盜賊的聲音") == null, "旁白和還沒露面的人沒有頭像");
        }

        void Names()
        {
            Check(P.stats.charName == "旅人", "新角色叫「旅人」");
            P.Rename("  小明  ");
            Check(P.stats.charName == "小明" && GameUI.SpeakerName("旅人") == "小明" && GameUI.SpeakerName("夜影") == "夜影", "改名字後，劇情裡也顯示新名字");
            P.Rename("一二三四五六七八九十");
            Check(P.stats.charName == "一二三四五六七八", "名字最多 8 個字");
            P.Rename("　 ");
            Check(P.stats.charName == "旅人", "空白的名字會變回「旅人」");
            P.stats.charName = "Beginner";
            string json = JsonUtility.ToJson(SaveSystem.Capture(P));
            P.ApplySave(JsonUtility.FromJson<SaveData>(json));
            Check(P.stats.charName == "旅人", "以前存檔的英文名字 Beginner 自動改成「旅人」");
            GameInput.BeginTyping();
            bool t = GameInput.Typing;
            GameInput.EndTyping();
            Check(t && !GameInput.Typing, "打字時快捷鍵先停用，打完恢復");
        }

        // ───────────────────────── 按鍵記住 ─────────────────────────

        IEnumerator Keys()
        {
            yield return Ready();
            int roll = Count("roll");
            P.Dodge(Vector3.right);
            yield return new WaitForSeconds(0.15f);
            P.ActionAttack(false);
            Check(P.Dodging && Count("roll") == roll + 1, "翻滾有聲音，翻滾中按攻擊不會打斷翻滾");
            yield return Till(() => !P.Dodging, 1f);
            yield return null; yield return null;
            int sw = Count("swing");
            Check(P.Busy, "翻完馬上接著攻擊");
            yield return new WaitForSeconds(0.4f);
            Check(Count("swing") == sw + 1 || Count("swing") == 1, "揮劍有聲音");
            yield return Ready();

            P.Dodge(Vector3.left);
            yield return Till(() => !P.Dodging && P.DodgeCooldown < 0.3f, 2f);
            P.Dodge(Vector3.left);
            bool early = P.Dodging;
            yield return Till(() => P.Dodging, 0.4f);
            Check(!early && P.Dodging, "冷卻快好時按翻滾，好了自動翻");
            yield return Till(() => !P.Dodging, 1f);
            P.Dodge(Vector3.right);   // 冷卻剛開始，0.35 秒後就忘掉
            yield return new WaitForSeconds(0.7f);
            Check(!P.Dodging, "按太早（超過 0.35 秒）就不算");
            yield return Ready();

            int sk = PlayerController.SlotSkill(0), old = P.skillLevels[sk];
            P.skillLevels[sk] = Mathf.Max(1, old);
            P.stats.sp = P.stats.MaxSP;
            P.Dodge(Vector3.left);
            yield return new WaitForSeconds(0.1f);
            bool now = P.UseSlot(0, Vector3.right);
            yield return Till(() => P.SkillCooldown(sk) > 0f, 0.6f);
            Check(!now && P.SkillCooldown(sk) > 0f, "翻滾中按技能，翻完自動放出來");
            P.skillLevels[sk] = old;
            yield return new WaitForSeconds(1.5f);
            yield return Ready();
        }

        // ───────────────────────── 完美閃避、受傷 ─────────────────────────

        Monster dummy;

        IEnumerator Perfect()
        {
            dummy = S.Spawn("boar_elite", P.transform.position + new Vector3(2f, 0f, 0f));
            yield return null;
            dummy.enabled = false;   // 不會自己動，只用來算傷害
            float ult = PlayerController.UltCharge = 0.2f;
            int hp = P.stats.hp, n = P.PerfectDodges;
            Vector3 from = P.transform.position;
            P.Dodge(Vector3.left);
            yield return null;
            Combat.MonsterActionHitPlayer(dummy, P);
            Check(P.PerfectDodges == n + 1 && P.stats.hp == hp && P.CounterReady && PlayerController.UltCharge > ult + 0.04f, "最後一刻翻滾＝完美閃避：不扣血、奧義 +5%、下一擊有加成");
            Check(Time.timeScale < 0.5f, "時間變慢（" + Time.timeScale + " 倍）");
            Combat.MonsterActionHitPlayer(dummy, P);
            Check(P.PerfectDodges == n + 1, "同一次翻滾只算一次");
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Mathf.Approximately(Time.timeScale, 1f), "慢動作結束，時間恢復");

            int full = dummy.hp;
            dummy.TakeDamage(100, false);
            int a = full - dummy.hp;
            yield return new WaitForSeconds(0.1f);
            full = dummy.hp;
            dummy.TakeDamage(100, false);
            int b = full - dummy.hp;
            Check(a == 150 && b == 100 && !P.CounterReady, "反擊 " + a + "，再下一刀恢復 " + b);

            yield return new WaitForSeconds(1f);
            yield return Ready();
            n = P.PerfectDodges;
            P.Dodge(Vector3.right);
            float t = 0f;
            while (t < 0.22f) { yield return null; t += Time.deltaTime; }
            bool safe = P.Invulnerable;
            if (safe) Combat.MonsterActionHitPlayer(dummy, P);
            Check(P.PerfectDodges == n && P.stats.hp == hp, "翻滾快結束才躲過，只是普通閃避" + (safe ? "" : "（這次來不及測）"));
            yield return Ready();
            P.transform.position = from;
            P.Dodge(Vector3.left);
            yield return new WaitForSeconds(0.12f);
            P.NearMiss(from, 1f);
            Check(P.PerfectDodges == n + 1, "站在紅圈裡最後一刻翻出去，也算完美閃避");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Ready();
            P.NearMiss(P.transform.position, 1f);
            Check(P.PerfectDodges == n + 1, "沒有翻滾就不算");
        }

        IEnumerator Hurt()
        {
            yield return new WaitForSeconds(0.6f);
            P.stats.hp = P.stats.MaxHP;
            int n = Count("hurt");
            dummy.transform.position = P.transform.position + new Vector3(1.5f, 0f, 0f);
            Vector3 p0 = P.transform.position;
            Combat.MonsterActionHitPlayer(dummy, P, 0.3f);
            float edge = P.HurtEdge;
            yield return new WaitForSeconds(0.25f);
            float d = p0.x - P.transform.position.x;
            Check(P.stats.hp < P.stats.MaxHP && Count("hurt") == n + 1 && edge > 0.4f, "受傷有聲音、畫面邊緣變紅（" + edge.ToString("0.00") + "）");
            Check(Mathf.Abs(d) < 0.05f, "被輕輕打到：站在原地，不會平移（移動 " + d.ToString("0.00") + " 公尺）");
            yield return new WaitForSeconds(0.6f);
            P.stats.hp = P.stats.MaxHP;
            p0 = P.transform.position;
            float mult = P.stats.MaxHP * 0.2f / Mathf.Max(1f, dummy.data.atk);
            Combat.MonsterActionHitPlayer(dummy, P, mult + P.stats.Def / Mathf.Max(1f, dummy.data.atk));
            var body = P.GetComponentInChildren<HitFlinch>();
            float high = 0f, bend = 0f, foot = P.Model3D != null ? P.Model3D.localPosition.y : 0f;
            for (float w = 0f; w < 0.5f; w += Time.deltaTime) { yield return null; if (P.Model3D != null) high = Mathf.Max(high, P.Model3D.localPosition.y - foot); if (body != null) bend = Mathf.Max(bend, body.Angle); }
            d = p0.x - P.transform.position.x;
            float low = P.Model3D != null ? P.Model3D.localPosition.y - foot : 0f;
            Check(d > 0.4f && d < 0.8f && high > 0.08f && Mathf.Abs(low) < 0.01f, "被重擊：往後跳 " + d.ToString("0.00") + " 公尺，離地 " + high.ToString("0.00") + "，有落地");
            Check(bend > 12f && body.Angle < bend * 0.5f, "身體往後折 " + bend.ToString("0") + " 度再彈回來");
            yield return Shoved();
            yield return new WaitForSeconds(0.5f);
            P.stats.hp = P.stats.MaxHP;
            float calm = P.HurtEdge;
            P.stats.hp = Mathf.Max(1, P.stats.MaxHP / 5);
            Check(calm <= 0.01f && P.HurtEdge > 0.15f, "紅邊會退掉；血量低時淡淡地閃");
            P.stats.hp = P.stats.MaxHP;
            dummy.TakeDamage(999999, false);
            yield return null;
        }

        /// <summary>怪物：輕打站在原地；重擊彈起來再落地</summary>
        IEnumerator Shoved()
        {
            yield return new WaitForSeconds(0.3f);
            var m = dummy;
            m.enabled = true;
            yield return null; yield return null;   // 破綻條可能已經滿了，要動起來才會倒下
            for (float w = 0f; w < 5f && m.Broken != BreakKind.None; w += Time.deltaTime) yield return null;   // 前面打出破綻的話，等牠站起來（第 22 批）
            m.Hold(1.5f);
            Vector3 a = m.transform.position;
            m.Knockback(Vector3.right, 0.4f, false);
            yield return new WaitForSeconds(0.3f);
            float light = Vector3.Distance(a, m.transform.position);
            Check(light < 0.03f, "怪物被輕輕打到：站在原地（移動 " + light.ToString("0.00") + " 公尺）");
            m.Hold(1.5f);
            a = m.transform.position;
            m.Knockback(Vector3.right, 1.6f, true);
            float top = 0f;
            for (float w = 0f; w < 0.5f; w += Time.deltaTime) { yield return null; top = Mathf.Max(top, m.transform.position.y - a.y); }
            float far = m.transform.position.x - a.x, end = m.transform.position.y - a.y;
            Check(far > 1.2f && top > 0.2f && Mathf.Abs(end) < 0.01f, "怪物被重擊：彈起來 " + top.ToString("0.00") + " 公尺、往後 " + far.ToString("0.0") + " 公尺，有落地");
            m.enabled = false;
        }

        /// <summary>怪物會掉的每一種東西都有自己的造型</summary>
        void Drops()
        {
            string bag = "";
            int n = 0;
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var id in MonsterDatabase.Ids)
                foreach (var e in MonsterDatabase.Get(id).drops)
                {
                    if (!seen.Add(e.itemId)) continue;
                    n++;
                    var it = ItemDatabase.Get(e.itemId);
                    if (it == null) { bag += " 找不到" + e.itemId; continue; }
                    var root = new GameObject("DropCheck").transform;
                    var look = DropLook.Build(it, root);
                    if (DropLook.KindOf(it) == "bag" || look.GetComponentsInChildren<Renderer>().Length == 0) bag += " " + it.name;
                    foreach (var mf in look.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null && mf.sharedMesh.name == "Cube") bag += " 方塊" + it.name;
                    Destroy(root.gameObject);
                }
            Check(n >= 15 && bag == "", "怪物會掉的 " + n + " 種東西都有自己的造型，不是方塊" + bag);
        }

        // ───────────────────────── 魔王的暈眩條 ─────────────────────────

        IEnumerator Boss(int no)
        {
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return Till(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            int roar = Count("roar");
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => S.phase == StageManager.Phase.Boss, 12f);
            yield return new WaitForSeconds(0.5f);
            string who = S.info.boss + "：";
            var m = S.boss;
            var b = m != null ? m.boss : null;
            if (b == null) { Check(false, who + "魔王沒有登場"); yield break; }
            Check(GameAudio.Song == GameAudio.BossSong(no) && Count("roar") > roar, who + "登場會吼、換成自己的音樂（" + GameAudio.Song + "）");

            float s0 = b.StunBar;
            m.TakeDamage(Mathf.Max(100, m.MaxHP / 50), false);
            Check(b.HasStunBar && b.StunBar > s0 && b.StunBar < 0.3f, who + "打到就累積暈眩條（" + (b.StunBar * 100f).ToString("0") + "%）");
            b.AddStun(2f);
            float wait = 0f;
            while (!b.Dizzy && wait < 60f) { wait += Time.deltaTime; P.stats.hp = P.stats.MaxHP; yield return null; }
            Check(b.Dizzy && b.DizzyCount == 1, who + "集滿後 " + wait.ToString("0.0") + " 秒內倒下");
            if (!b.Dizzy) yield break;
            yield return new WaitForSeconds(0.7f);
            float low = 0f, took = 0f;   // 倒下以後還會扭來扭去（巨蟲母后會整個捲起來）：量一整輪的平均，不要只看一瞬間（第 21 批）
            while (took < 1.05f) { yield return null; took += Time.deltaTime; low += Span(m) / Mathf.Max(0.1f, tall) * Time.deltaTime; }
            low /= took;
            Vector3 at = m.transform.position;
            int hp = m.hp;
            m.TakeDamage(100, false);
            int lost = hp - m.hp;
            Check(low < 0.75f, who + "真的躺在地上（剩下站著的 " + (low * 100f).ToString("0") + "% 高）");
            Check(lost == 150 || no == 3 && lost > 0, who + "倒下時打 100 變成 " + lost);
            yield return Till(() => !b.Dizzy, 6f);
            Vector3 mv = m.transform.position - at; mv.y = 0f;
            Check(!b.Dizzy && mv.magnitude < 0.3f && b.StunBar < 0.1f, who + "倒下時不動，起來後重新累積");
            float up = 0f;
            yield return Till(() => (up = Mathf.Max(up, Span(m) / Mathf.Max(0.1f, tall))) > 0.85f, 3f);
            Check(up > 0.85f, who + "站起來了（" + (up * 100f).ToString("0") + "%）");
        }
    }
}
