using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 任務系統：讀取任務資料、判斷狀態、接受與回報、更新進度、存讀檔。
    /// 遊戲其他地方只需要呼叫 Notify（發生事件）與 Accept／TurnIn（玩家操作）。
    /// </summary>
    public static class QuestManager
    {
        public static readonly Color QuestColor = new Color(1f, 0.85f, 0.45f);
        static readonly string[] SkillKeys = { "heavy", "flame_burst", "heal", "fire_lance", "frost_lance", "storm_call", "wind_cutter",
                                               "sword_wave", "sky_rend", "blade_dance", "golden_dragon",
                                               "glacial_spike", "chain_lightning", "meteor", "final_nova", "bunshin_ken", "huanglong_ken", "omnislash" };   // 對應 SkillId 的順序

        static List<QuestData> list;
        static readonly Dictionary<string, QuestData> byId = new Dictionary<string, QuestData>();
        static readonly Dictionary<string, QuestSave> saves = new Dictionary<string, QuestSave>();

        public static IList<QuestData> All { get { Ensure(); return list; } }

        public static string SkillKey(int skill) { return skill >= 0 && skill < SkillKeys.Length ? SkillKeys[skill] : ""; }

        public static QuestData Get(string id)
        {
            Ensure();
            QuestData q;
            return id != null && byId.TryGetValue(id, out q) ? q : null;
        }

        // ───────────────────────── 讀取與檢查 ─────────────────────────

        static void Ensure()
        {
            if (list != null) return;
            list = new List<QuestData>();
            var asset = Resources.Load<TextAsset>("Quests/quests");
            if (asset == null) { Debug.LogWarning("[Quest] 找不到 Resources/Quests/quests.json"); return; }
            QuestFile file;
            try { file = JsonUtility.FromJson<QuestFile>(asset.text); }
            catch (System.Exception e) { Debug.LogWarning("[Quest] quests.json 格式錯誤：" + e.Message); return; }
            if (file == null || file.quests == null) return;
            foreach (var q in file.quests)
            {
                if (q == null || string.IsNullOrEmpty(q.id)) { Debug.LogWarning("[Quest] 有任務沒有 id，已略過"); continue; }
                if (byId.ContainsKey(q.id)) { Debug.LogWarning("[Quest] 任務 id 重複：" + q.id); continue; }
                if (q.prereq == null) q.prereq = new string[0];
                if (q.objectives == null) q.objectives = new QuestObjective[0];
                if (q.dialog == null) q.dialog = new QuestDialog();
                if (q.rewards == null) q.rewards = new QuestReward();
                if (q.rewards.items == null) q.rewards.items = new QuestItemReward[0];
                byId[q.id] = q;
                list.Add(q);
            }
            int problems = Validate();
            Debug.Log("[Quest] 已載入 " + list.Count + " 個任務" + (problems > 0 ? "，有 " + problems + " 個問題（見上方 [Quest] 警告）" : ""));
        }

        /// <summary>檢查代號有沒有打錯，問題寫進記錄檔（不會讓遊戲停止）</summary>
        static int Validate()
        {
            int n = 0;
            System.Action<QuestData, string> warn = (q, msg) => { n++; Debug.LogWarning("[Quest] " + q.id + "：" + msg); };
            foreach (var q in list)
            {
                if (string.IsNullOrEmpty(q.title)) warn(q, "沒有 title");
                if (string.IsNullOrEmpty(q.giver) || string.IsNullOrEmpty(q.turnIn)) warn(q, "沒有 giver 或 turnIn");
                if (q.objectives.Length == 0) warn(q, "沒有任何目標");
                foreach (var p in q.prereq) if (!byId.ContainsKey(p)) warn(q, "找不到前置任務 " + p);
                foreach (var o in q.objectives)
                {
                    if (o.count < 1) warn(q, "目標數量要至少 1");
                    switch (o.kind)
                    {
                        case "kill": if (MonsterDatabase.Get(o.target) == null) warn(q, "找不到怪物 " + o.target); break;
                        case "collect": if (ItemDatabase.Get(o.target) == null) warn(q, "找不到道具 " + o.target); break;
                        case "use": if (System.Array.IndexOf(SkillKeys, o.target) < 0 && ItemDatabase.Get(o.target) == null) warn(q, "找不到技能或道具 " + o.target); break;
                        case "reach": if (!string.IsNullOrEmpty(o.map) && MapRegistry.Get(o.map) == null) warn(q, "找不到地圖 " + o.map); break;
                        case "talk": case "level": break;
                        default: warn(q, "不認得的目標種類 " + o.kind); break;
                    }
                }
                foreach (var it in q.rewards.items) if (ItemDatabase.Get(it.id) == null) warn(q, "找不到獎勵道具 " + it.id);
            }
            return n;
        }

        // ───────────────────────── 狀態與進度 ─────────────────────────

        public static QuestState GetState(QuestData q)
        {
            Ensure();
            QuestSave s;
            if (saves.TryGetValue(q.id, out s))
            {
                if (s.state == QuestState.Done) return QuestState.Done;
                if (s.state == QuestState.Active) return AllDone(q) ? QuestState.ReadyToTurnIn : QuestState.Active;
            }
            return CanAccept(q) ? QuestState.Available : QuestState.Locked;
        }

        static bool CanAccept(QuestData q)
        {
            var p = PlayerController.Instance;
            if (p == null || p.stats.baseLevel < q.levelReq) return false;
            foreach (var id in q.prereq)
            {
                QuestSave s;
                if (!saves.TryGetValue(id, out s) || s.state != QuestState.Done) return false;
            }
            return true;
        }

        /// <summary>第 i 個目標目前的進度（最多到 count）</summary>
        public static int Progress(QuestData q, int i)
        {
            var o = q.objectives[i];
            var p = PlayerController.Instance;
            if (o.kind == "collect") return p == null ? 0 : Mathf.Min(o.count, p.inventory.Count(o.target));
            if (o.kind == "level") return p == null ? 0 : Mathf.Min(o.count, p.stats.baseLevel);
            QuestSave s;
            if (!saves.TryGetValue(q.id, out s) || i >= s.progress.Length) return 0;
            return Mathf.Min(o.count, s.progress[i]);
        }

        static bool AllDone(QuestData q)
        {
            for (int i = 0; i < q.objectives.Length; i++) if (Progress(q, i) < q.objectives[i].count) return false;
            return true;
        }

        /// <summary>目標的顯示文字，例如「打倒 噗嚕」</summary>
        public static string Label(QuestObjective o)
        {
            if (!string.IsNullOrEmpty(o.label)) return o.label;
            switch (o.kind)
            {
                case "kill": { var m = MonsterDatabase.Get(o.target); return "打倒 " + (m != null ? m.name : o.target); }
                case "collect": { var d = ItemDatabase.Get(o.target); return "收集 " + (d != null ? d.name : o.target); }
                case "talk": return "和 " + NpcName(o.target) + " 說話";
                case "use":
                {
                    int k = System.Array.IndexOf(SkillKeys, o.target);
                    if (k >= 0) return "使用 " + SkillDatabase.Get(k).name;
                    var d = ItemDatabase.Get(o.target);
                    return "使用 " + (d != null ? d.name : o.target);
                }
                case "reach": return "前往指定地點";
                case "level": return "達到等級";
            }
            return o.kind + " " + o.target;
        }

        public static string NpcName(string npcId)
        {
            foreach (var n in NpcShop.All) if (n.npcId == npcId) return n.npcName;
            return npcId;
        }

        /// <summary>每個目標一行，例如「打倒 噗嚕 3/5」</summary>
        public static string ProgressText(QuestData q)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append("・").Append(Label(q.objectives[i])).Append(' ').Append(Progress(q, i)).Append('/').Append(q.objectives[i].count);
            }
            return sb.ToString();
        }

        /// <summary>這個 NPC 現在可以接的任務，以及要回報給他的進行中任務</summary>
        public static List<QuestData> ForNpc(string npcId)
        {
            Ensure();
            var result = new List<QuestData>();
            if (string.IsNullOrEmpty(npcId)) return result;
            foreach (var q in list)
            {
                var st = GetState(q);
                if (st == QuestState.Available && q.giver == npcId) result.Add(q);
                else if ((st == QuestState.Active || st == QuestState.ReadyToTurnIn) && q.turnIn == npcId) result.Add(q);
            }
            return result;
        }

        // ───────────────────────── 玩家操作 ─────────────────────────

        public static bool Accept(QuestData q)
        {
            if (GetState(q) != QuestState.Available) return false;
            saves[q.id] = new QuestSave { id = q.id, state = QuestState.Active, progress = new int[q.objectives.Length] };
            GameManager.Log("【任務】接受：" + q.title, QuestColor);
            if (AllDone(q)) GameManager.Log("【任務】「" + q.title + "」已經可以回報了", QuestColor);   // 例如背包裡本來就有收集品
            return true;
        }

        public static bool TurnIn(QuestData q)
        {
            if (GetState(q) != QuestState.ReadyToTurnIn) return false;
            var p = PlayerController.Instance;
            foreach (var o in q.objectives)
                if (o.kind == "collect") p.inventory.Remove(o.target, o.count);
            saves[q.id].state = QuestState.Done;
            GameManager.Log("【任務】完成：" + q.title, QuestColor);
            GiveRewards(p, q.rewards);
            return true;
        }

        static void GiveRewards(PlayerController p, QuestReward r)
        {
            foreach (var it in r.items)
            {
                var d = ItemDatabase.Get(it.id);
                if (d == null) continue;
                p.inventory.Add(it.id, it.count);
                GameManager.Log("獲得 " + d.name + " x" + it.count, QuestColor);
            }
            if (r.coins > 0) { p.stats.coins += r.coins; GameManager.Log("獲得 " + r.coins + " 金幣", QuestColor); }
            if (r.skillPoints > 0) { p.stats.skillPoints += r.skillPoints; GameManager.Log("獲得技能點數 " + r.skillPoints, QuestColor); }
            if (r.exp > 0) { GameManager.Log("獲得 " + r.exp + " 經驗值", QuestColor); p.GainExp(r.exp); }   // 最後給經驗，升級訊息才會排在最後
        }

        // ───────────────────────── 遊戲事件 ─────────────────────────

        /// <summary>遊戲發生事件時呼叫，例如 Notify("kill", "puru")</summary>
        public static void Notify(string kind, string target, int amount = 1)
        {
            Ensure();
            foreach (var q in list)
            {
                QuestSave s;
                if (!saves.TryGetValue(q.id, out s) || s.state != QuestState.Active) continue;
                bool wasReady = AllDone(q);
                for (int i = 0; i < q.objectives.Length; i++)
                {
                    var o = q.objectives[i];
                    if (o.kind != kind || o.target != target || i >= s.progress.Length || s.progress[i] >= o.count) continue;
                    s.progress[i] = Mathf.Min(o.count, s.progress[i] + amount);
                    GameManager.Log("【任務】" + q.title + "：" + Label(o) + " " + s.progress[i] + "/" + o.count, QuestColor);
                }
                if (!wasReady && AllDone(q)) GameManager.Log("【任務】「" + q.title + "」可以回報了", QuestColor);
            }
        }

        /// <summary>檢查「到達」目標（玩家每 0.25 秒呼叫一次）</summary>
        public static void CheckReach(Vector3 pos)
        {
            if (list == null || saves.Count == 0) return;
            foreach (var q in list)
            {
                QuestSave s;
                if (!saves.TryGetValue(q.id, out s) || s.state != QuestState.Active) continue;
                for (int i = 0; i < q.objectives.Length && i < s.progress.Length; i++)
                {
                    var o = q.objectives[i];
                    if (o.kind != "reach" || s.progress[i] >= o.count) continue;
                    if (MapRegistry.Current != null && MapRegistry.Normalize(o.map) != MapRegistry.Current.id) continue;   // 不在這張地圖
                    float dx = pos.x - o.x, dz = pos.z - o.z;
                    if (dx * dx + dz * dz > o.radius * o.radius) continue;
                    s.progress[i] = o.count;
                    GameManager.Log("【任務】" + q.title + "：" + Label(o) + " 完成", QuestColor);
                    if (AllDone(q)) GameManager.Log("【任務】「" + q.title + "」可以回報了", QuestColor);
                }
            }
        }

        // ───────────────────────── 存讀檔 ─────────────────────────

        public static QuestSave[] Export()
        {
            Ensure();
            return new List<QuestSave>(saves.Values).ToArray();
        }

        /// <summary>讀檔。任務資料改過時：刪掉的任務略過、目標數量變少時進度自動縮小</summary>
        public static void Import(QuestSave[] data)
        {
            Ensure();
            saves.Clear();
            if (data == null) return;
            foreach (var s in data)
            {
                QuestData q;
                if (s == null || string.IsNullOrEmpty(s.id) || !byId.TryGetValue(s.id, out q)) continue;
                if (s.state != QuestState.Active && s.state != QuestState.Done) continue;
                var pr = new int[q.objectives.Length];
                for (int i = 0; i < pr.Length && s.progress != null && i < s.progress.Length; i++)
                    pr[i] = Mathf.Clamp(s.progress[i], 0, q.objectives[i].count);
                saves[s.id] = new QuestSave { id = s.id, state = s.state, progress = pr };
            }
        }

        /// <summary>新角色：清空所有任務進度</summary>
        public static void Reset()
        {
            Ensure();
            saves.Clear();
        }
    }
}
