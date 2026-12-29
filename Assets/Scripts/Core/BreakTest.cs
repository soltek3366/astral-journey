using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 測試用（啟動參數 -breaktest rules / sound / shots / shots1）：第 22 批的破綻、普攻節奏、連擊數、每一招的聲音。
    /// shots = 一步一步截圖（存到 -out 資料夾）。全程不寫存檔，也不改技能欄。
    /// </summary>
    public class BreakTest : MonoBehaviour
    {
        static string mode, dir;
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-breaktest"), o = System.Array.IndexOf(a, "-out");
            if (i < 0 || i + 1 >= a.Length) return;
            mode = a[i + 1];
            dir = o >= 0 && o + 1 < a.Length ? a[o + 1] : ".";
            SaveSystem.Disabled = true;
            StageStory.Off = true;
            var go = new GameObject("[BreakTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<BreakTest>();
        }

        static PlayerController P { get { return PlayerController.Instance; } }
        static StageManager S { get { return StageManager.Instance; } }

        void Check(bool ok, string what)
        {
            if (ok) pass++; else fail++;
            Debug.Log("[Test] 破綻" + (ok ? "　通過：" : "　失敗：") + what);
        }

        void Update() { if (P != null && !P.IsDead) P.stats.hp = P.stats.MaxHP; }

        IEnumerator Till(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null; }

        IEnumerator Go(int no, bool hunt)
        {
            if (S != null) { StageManager.Leave(); yield return StageTest.WaitMap(MapRegistry.Town); yield return null; }
            StageManager.Enter(no, StageTask.Normal, hunt);
            yield return StageTest.WaitMap("stage" + no);
            yield return new WaitForSeconds(0.5f);
        }

        static void Unlock(int cleared)
        {
            var rank = new int[StageDatabase.Count];
            for (int i = 0; i < cleared; i++) rank[i] = 1;
            StageProgress.Import(new StageSave { unlocked = StageDatabase.Count, rank = rank });
        }

        IEnumerator ToBoss()
        {
            P.transform.position = new Vector3(S.info.restX, 0f, 0f);
            yield return Till(() => S.supplied, 5f);
            yield return new WaitForSeconds(1f);
            P.transform.position = new Vector3(S.info.bossGateX + 5f, 0f, 0f);
            yield return Till(() => S.phase == StageManager.Phase.Boss, 12f);
        }

        /// <summary>場上只留一隻：不會動、血很多的靶</summary>
        Monster Dummy(string id, Vector3 off, int hp)
        {
            foreach (var m in new List<Monster>(Monster.All)) if (m != null && !m.data.isBoss) Destroy(m.gameObject);
            var t = S.Spawn(id, P.transform.position + off);
            t.data = t.data.Copy(); t.data.hp = hp; t.hp = hp; t.data.def = 0;
            return t;
        }

        static void Skill(Monster m, int dmg, BreakKind k) { HitFrom.Kind = k; HitFrom.Hit(m, dmg, false); }
        static void Basic(Monster m, int dmg) { HitFrom.Basic = true; HitFrom.Hit(m, dmg, false); HitFrom.Basic = false; }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            TitleScreen.StartAdventure(true);
            yield return StageTest.WaitMap(MapRegistry.Town);
            yield return new WaitForSeconds(0.5f);
            P.stats.baseLevel = 40;
            P.stats.str = 60;
            P.RecalcEquip();
            Unlock(10);
            if (mode == "rules") yield return Rules();
            else if (mode == "sound") yield return Sounds();
            else yield return Shots();
            Debug.Log("[Test] 破綻測試完成（" + mode + "）：通過 " + pass + "、失敗 " + fail);
            Application.Quit();
        }

        // ───────────────────────── 破綻、普攻、連擊 ─────────────────────────

        IEnumerator Rules()
        {
            // 每一招都有決定是哪一種；三種都用得到
            var used = new HashSet<BreakKind>();
            string none = "";
            for (int i = 0; i < SkillDatabase.Count; i++) { var k = BreakInfo.Of(i); used.Add(k); if (k == BreakKind.None) none += SkillDatabase.Get(i).name.Split(' ')[0] + " "; }
            Check(used.Count == 4 && none.Trim().Split(' ').Length == 7, "三種破綻都有招式會造成；不打人的招式沒有（" + none.Trim() + "）");

            yield return Go(1, false);
            string id = S.mobs[0].data.id;

            // 倒地
            var m = Dummy(id, new Vector3(2.5f, 0f, 0f), 10000);
            yield return null;
            Skill(m, 1000, BreakKind.Down);
            yield return null;
            float bar = m.Breaking.Bar;
            Basic(m, 1000);
            float add = m.Breaking.Bar - bar;
            Check(bar > 0.3f && bar < 0.45f && add > 0.08f && add < 0.15f, "打掉一成血：技能累積 " + (bar * 100f).ToString("0") + "%，普攻累積 " + (add * 100f).ToString("0") + "%");
            Skill(m, 2000, BreakKind.Down);
            yield return null;
            yield return null;
            Check(m.Broken == BreakKind.Down && m.Weak.Count == 1, "破綻條滿了就倒地");
            Vector3 at = m.transform.position;
            int hp = m.hp;
            Skill(m, 100, BreakKind.Down); int a = hp - m.hp; hp = m.hp;
            Basic(m, 100); int b = hp - m.hp;
            Check(a == 150 && b == 150, "倒地：技能、普攻都是 1.5 倍（" + a + "、" + b + "）");
            float down = 0f;
            for (; m.Broken != BreakKind.None && down < 5f; down += Time.deltaTime) yield return null;
            Vector3 mv = m.transform.position - at; mv.y = 0f;
            Check(down > 2.0f && down < 2.8f && mv.magnitude < 0.1f, "倒在原地 " + down.ToString("0.0") + " 秒，起來以後重新累積");
            Skill(m, 2600, BreakKind.Down);
            yield return null; yield return null;
            Check(m.Broken == BreakKind.None && m.Breaking.Bar < 0.85f, "第二次要打比較多才會滿（" + (m.Breaking.Bar * 100f).ToString("0") + "%）");

            // 浮空
            m = Dummy(id, new Vector3(2.5f, 0f, 0f), 10000);
            yield return null;
            Skill(m, 2700, BreakKind.Air);
            yield return null;
            float top = 0f;
            yield return Till(() => { top = Mathf.Max(top, m.transform.position.y); return false; }, 0.8f);
            hp = m.hp; Skill(m, 100, BreakKind.Air); a = hp - m.hp; hp = m.hp; Basic(m, 100); b = hp - m.hp;
            Check(m.Broken == BreakKind.Air && top > 1f && a == 175 && b == 125, "浮空：飄到 " + top.ToString("0.0") + " 公尺，技能 1.75 倍、普攻 1.25 倍（" + a + "、" + b + "）");
            float low = m.transform.position.y;
            m.Knockback(Vector3.right, 2f, true);
            top = 0f;
            yield return Till(() => { top = Mathf.Max(top, m.transform.position.y); return false; }, 0.35f);
            Check(top > low + 0.2f, "浮空時再打重的一下，會再往上彈（" + low.ToString("0.0") + " → " + top.ToString("0.0") + "）");
            yield return Till(() => m.Broken == BreakKind.None, 4f);
            yield return null;
            Check(m.transform.position.y < 0.05f, "時間到就落回地面");

            // 重傷
            m = Dummy(id, new Vector3(2.5f, 0f, 0f), 10000);
            yield return null;
            Skill(m, 2700, BreakKind.Wound);
            yield return null; yield return null;
            hp = m.hp;
            yield return Till(() => m.Broken == BreakKind.None, 4f);
            int bled = hp - m.hp;
            Check(bled >= 1200 && bled <= 1600, "重傷：一直流血，一共扣了最大血量的 " + (bled / 100f).ToString("0") + "%");
            m.hp = 1; m.Bleed(0.5f);
            Check(m.hp == 1 && !m.IsDead, "流血不會直接打死敵人");

            // 普攻：小怪會頓一下、連擊數、節奏
            m = Dummy(id, new Vector3(1.6f, 0f, 0f), 100000);
            m.Aggro();
            yield return new WaitForSeconds(0.2f);
            P.transform.rotation = Quaternion.LookRotation(Vector3.right);
            typeof(PlayerController).GetProperty("HitCount").SetValue(null, 0);
            int hits = 0, was = m.hp; float first = 0f, last = 0f, t0 = Time.time, wall = Time.time;
            while (hits < 6 && Time.time - wall < 6f)
            {
                P.ActionAttack(false);
                yield return null;
                if (m.hp < was) { was = m.hp; hits++; if (hits == 1) first = Time.time; last = Time.time; }
            }
            float per = (last - first) / 5f;
            Check(hits == 6 && per > 0.28f && per < 0.50f, "連續揮 6 刀，平均 " + per.ToString("0.00") + " 秒一刀（原本約 0.53 秒）");
            Check(PlayerController.HitCount >= 6, "連擊數會累積（" + PlayerController.HitCount + "）");
            yield return new WaitForSeconds(3.8f);   // 最後按的那一刀還會打完
            Basic(m, 10);
            Check(PlayerController.HitCount == 1, "停下來 2.5 秒以上，連擊重新算");

            // 真的用技能打：看得到破綻條在累積
            m = Dummy(id, new Vector3(2f, 0f, 0f), 20000);
            yield return null;
            P.stats.sp = P.stats.MaxSP;
            P.skillLevels[(int)SkillId.SkyRend] = 1;
            P.UseSkill((int)SkillId.SkyRend);
            yield return Till(() => m.hp < 20000, 3f);
            yield return null;
            Debug.Log("[Test] 數字：天裂斬 剩 " + m.hp + "，種類 " + HitFrom.Kind + "，距離 " + Vector3.Distance(m.transform.position, P.transform.position).ToString("0.0"));
            float byE = m.Breaking != null ? m.Breaking.Bar : 0f;
            Check(m.hp < 20000 && byE > 0f && HitFrom.Kind == BreakKind.Down, "放出天裂斬：扣血也累積破綻條（" + (byE * 100f).ToString("0.0") + "%）");
        }

        // ───────────────────────── 聲音 ─────────────────────────

        static int Count(string n) { int c; GameAudio.Played.TryGetValue(n, out c); return c; }

        IEnumerator Sounds()
        {
            var want = new List<string> { "sk_cut", "imp_fire", "imp_ice", "imp_thunder", "imp_wind", "imp_holy", "imp_dark", "imp_blade", "imp_earth", "bas_bow", "bas_magic", "bas_dagger", "bas_axe", "bas_great", "bas_last",
                "cast_fire", "cast_ice", "cast_thunder", "cast_wind", "cast_holy", "cast_arcane", "sk_09b", "sk_15b", "sk_16b", "sk_17b", "sk_20b", "sk_27b" };
            for (int i = 0; i < SkillDatabase.Count; i++) want.Add("sk_" + i.ToString("00"));
            string lost = "";
            var len = new HashSet<int>();
            foreach (var n in want) { var l = GameAudio.ClipsOf(n); if (l.Length == 0) lost += " " + n; else if (n.StartsWith("sk_")) len.Add(l[0].samples); }
            Check(lost == "", "新音效 " + want.Count + " 種都找得到" + lost);

            yield return Go(1, false);
            // 每個職業把自己的每一招真的放一次
            int cast = 0, all = 0;
            string bad = "";
            int old = Count("skill") + Count("ult");
            for (int i = 0; i < SkillDatabase.StoryFrom; i++)
            {
                int job = -1;
                for (int j = 0; j < 6 && job < 0; j++) if (JobDatabase.Allows(j, i)) job = j;
                P.stats.job = job;
                foreach (var x in new List<Monster>(Monster.All)) if (x != null) Destroy(x.gameObject);
                yield return null;
                var m = S.Spawn(S.info.areas[0].waves[0][0], P.transform.position + new Vector3(3f, 0f, 0f));
                m.data = m.data.Copy(); m.data.hp = m.hp = 10000000; m.data.moveSpeed = 0f;
                m.data.attackRange = 0.1f;
                yield return null;
                P.skillLevels[i] = Mathf.Max(1, P.skillLevels[i]);
                P.stats.sp = 999;
                string n = "sk_" + i.ToString("00"), im = SkillSound.Impact(i);
                int c0 = Count(n), i0 = Count(im), hp = m.hp;
                all++;
                P.UseSkill(i);
                yield return Till(() => Count(n) > c0, 4f);
                bool played = Count(n) == c0 + 1;
                yield return Till(() => !P.InSuper && !P.Casting && (m.hp < hp || BreakInfo.Of(i) == BreakKind.None), 3f);
                yield return Till(() => !P.InSuper, 8f);
                bool hit = m.hp == hp || Count(im) > i0;
                if (played && hit) cast++; else bad += " " + SkillDatabase.Get(i).name.Split(' ')[0] + (played ? "（打中的聲音沒播）" : "（沒播）");
                yield return new WaitForSeconds(0.25f);
            }
            Check(cast == all, "38 招真的放一次：每一招播自己的聲音，打中播對應屬性的聲音（" + cast + "／" + all + "）" + bad);
            Check(Count("skill") + Count("ult") <= old + 4, "以前共用的施放聲不再每招都播（" + (Count("skill") + Count("ult") - old) + " 次）");
            Check(Count("sk_20b") > 0 && Count("sk_09b") > 0 && Count("sk_27b") > 0 && Count("sk_15b") > 0 && Count("sk_16b") > 0 && Count("sk_17b") > 0, "六個大招的收尾聲都有播");
            Check(Count("cast_fire") > 0 && Count("cast_ice") > 0 && Count("cast_thunder") > 0 && Count("cast_wind") > 0 && Count("cast_holy") > 0 && Count("cast_arcane") > 0, "六種屬性的詠唱聲都有播");
        }

        // ───────────────────────── 截圖 ─────────────────────────

        int shot;
        IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(dir + "/" + (++shot).ToString("00") + "_" + name + ".png", tex.EncodeToPNG());
            Destroy(tex);
            yield return null;
        }

        IEnumerator Shots()
        {
            if (mode != "shots") { yield return ShotBoss(); yield break; }
            yield return Go(4, false);
            var ids = S.info.areas[0].waves[0];
            foreach (var k in new[] { BreakKind.Down, BreakKind.Air, BreakKind.Wound })
            {
                var m = Dummy(ids[0], new Vector3(2.4f, 0f, 0f), 100000);
                P.transform.rotation = Quaternion.LookRotation(Vector3.right);
                yield return new WaitForSeconds(0.4f);
                Skill(m, 27000, k);
                yield return new WaitForSeconds(k == BreakKind.Down ? 1.1f : 0.8f);
                yield return Snap("kind_" + k);
                Skill(m, 500, k);
                yield return new WaitForSeconds(0.05f);
                yield return Snap("kind_" + k + "_hit");
            }
            {
                var m = Dummy(ids[0], new Vector3(1.8f, 0f, 0f), 100000);
                for (int i = 0; i < 24; i++) { Basic(m, 40); yield return null; }
                yield return Snap("combo");
            }
        }

        /// <summary>shots1：魔王的三種破綻</summary>
        IEnumerator ShotBoss()
        {
            yield return Go(5, true);
            yield return ToBoss();
            var b = S.boss;
            shot = 10;
            foreach (var k in new[] { BreakKind.Down, BreakKind.Air, BreakKind.Wound })
            {
                b.hp = b.MaxHP;
                b.boss.AddStun(9f, k);
                yield return Till(() => b.boss.Dizzy, 40f);
                P.transform.position = b.transform.position + Vector3.left * 3.2f;
                P.transform.rotation = Quaternion.LookRotation(Vector3.right);
                yield return new WaitForSeconds(1.4f);
                yield return Snap("boss_" + k);
                yield return Till(() => !b.boss.Dizzy, 8f);
            }
        }
    }
}
