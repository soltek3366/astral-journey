using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>任務的難度、怪物數值、額外目標和素材掉落</summary>
    public static class StageTask
    {
        public const int Normal = 0, Hard = 1, Extreme = 2;
        public static readonly string[] Names = { "普通", "困難", "極限" };
        public static readonly string[] Levels = { "", "建議 35 級以上", "建議 40 級以上" };
        public static readonly Color[] Colors = { new Color(0.55f, 0.85f, 1f), new Color(1f, 0.72f, 0.3f), new Color(1f, 0.38f, 0.45f) };

        public const string Stone = "enhance_stone", Shard = "dark_shard";

        // 每一關：魔王素材、弱點目標、要做幾次
        static readonly string[] mats = { "mat_puru", "mat_boar", "mat_queen", "mat_shade", "mat_fang", "mat_wing", "mat_leo", "mat_frost", "mat_feather", "mat_star" };
        static readonly string[] goals = { "打倒 3 隻吐出來的小噗嚕", "引蠻牙撞石頭 2 次", "打破 3 顆蛋", "識破夜影的真身", "趁銀牙喘氣時打中 10 下", "趁蝕翼掉下來時打中 10 下", "打斷雷歐的詠唱", "完全躲過暴風雪 2 次", "撿光之羽毛打破護盾", "把大流星打回去 2 次" };
        static readonly int[] goalCount = { 3, 2, 3, 1, 10, 10, 1, 2, 1, 2 };

        public static string Mat(int no) { return no >= 1 && no <= mats.Length ? mats[no - 1] : null; }
        public static string Goal(int no) { return no >= 1 && no <= goals.Length ? goals[no - 1] : "打倒魔王"; }
        public static int GoalCount(int no) { return no >= 1 && no <= goalCount.Length ? goalCount[no - 1] : 0; }
        public static float Par(StageInfo s, bool hunt, int diff) { return hunt ? 180f + 30f * diff + (s.no == 10 ? 90f : 0f) : s.parTime; }   // 第 10 關要打兩個型態（第 21 批）
        /// <summary>暈眩條要打多久才會滿：困難多兩成、極限多四成</summary>
        public static float StunNeed(int diff) { return 1f + 0.2f * diff; }

        // ───────────────────────── 怪物數值 ─────────────────────────

        // 困難、極限時魔王的血量和攻擊（第 13 批重新量過：越後面的關卡越久、越痛）
        static readonly int[,] bossHp =
        {
            { 72000, 84000, 48000, 80000, 86000, 84000, 100000, 72000, 88000, 70000 },
            { 108000, 136000, 62000, 116000, 126000, 120000, 132000, 104000, 114000, 98000 },
        };
        static readonly int[,] bossAtk =
        {
            { 84, 92, 110, 100, 100, 78, 104, 106, 102, 104 },
            { 116, 126, 138, 132, 126, 88, 118, 126, 112, 122 },
        };
        // 小怪的血量、攻擊是普通的幾倍（跟以前一樣，不跟著魔王改）
        static readonly float[,] mobHp =
        {
            { 12f, 4.84f, 4f, 3.69f, 2.94f, 2.48f, 1.82f, 1.67f, 1.70f, 1.78f },
            { 15.3f, 8.42f, 5f, 6.15f, 4.47f, 3.81f, 2.94f, 2.74f, 2.72f, 2.96f },
        };
        static readonly float[,] mobAtk =
        {
            { 2.71f, 2.65f, 2.20f, 1.92f, 1.75f, 1.70f, 1.55f, 1.47f, 1.42f, 1.37f },
            { 3.41f, 3.65f, 2.55f, 2.60f, 2.11f, 1.96f, 2.03f, 1.92f, 1.84f, 1.78f },
        };
        static readonly int[] bossExp = { 0, 8000, 12000 };

        /// <summary>依照難度調整怪物；普通難度回傳原本的資料</summary>
        public static MonsterData Scale(MonsterData d, StageInfo s, int diff)
        {
            if (diff <= 0 || s == null || s.no > bossHp.GetLength(1)) return d;
            var b = MonsterDatabase.Get(s.bossId);
            var c = d.Copy();
            c.hp = d.isBoss ? bossHp[diff - 1, s.no - 1] : Mathf.RoundToInt(d.hp * mobHp[diff - 1, s.no - 1]);   // 夜影的分身也算魔王
            c.atk = d.isBoss ? bossAtk[diff - 1, s.no - 1] : Mathf.RoundToInt(d.atk * mobAtk[diff - 1, s.no - 1]);
            if (d.id == "nox_dragon") { c.hp = Mathf.RoundToInt(c.hp * 0.9f); c.atk = Mathf.RoundToInt(c.atk * 1.05f); }   // 諾克斯的第二型態：血量是第一型態的九成，打得比較痛（第 21 批）
            c.exp = Mathf.RoundToInt(d.exp * Mathf.Max((float)bossExp[diff] / b.exp, diff == Hard ? 1.2f : 1.6f));   // 第 8 關以後的經驗本來就多：困難至少 1.2 倍、極限 1.6 倍
            c.level = Mathf.Max(diff == Hard ? 35 : 45, d.level + (diff == Hard ? 3 : 8));
            return c;
        }

        // ───────────────────────── 素材 ─────────────────────────

        static readonly int[,] stones = { { 4, 7, 11 }, { 2, 4, 7 } };        // 主線／討伐，普通、困難、極限
        static readonly int[,] shards = { { 0, 1, 3 }, { 0, 1, 2 } };
        static readonly int[] coins = { 100, 300, 600 };

        public static int Coins(int diff) { return coins[diff]; }

        /// <summary>過關固定拿到的素材（還沒算額外目標和寶箱）</summary>
        public static List<InvItem> Base(int no, int diff, bool hunt)
        {
            int h = hunt ? 1 : 0;
            var l = new List<InvItem> { new InvItem(Stone, stones[h, diff]) };
            if (Mat(no) != null) l.Add(new InvItem(Mat(no), diff + 1));
            if (shards[h, diff] > 0) l.Add(new InvItem(Shard, shards[h, diff]));
            return l;
        }

        /// <summary>「強化石 x4、獠牙 x1」</summary>
        public static string Describe(List<InvItem> l)
        {
            string s = "";
            foreach (var it in l) s += (s == "" ? "" : "、") + ItemDatabase.Get(it.id).name + " x" + it.count;
            return s;
        }
    }

    /// <summary>主線路上的寶箱：走到旁邊就打開。一區一個，拿到的強化石在過關時領取。造型在 ChestLook.cs</summary>
    public class StageChest : MonoBehaviour
    {
        int index;
        ChestLook look;
        bool open;

        // ───────────────────────── 位置（第 19 批：避開樹、香菇、石頭、水晶） ─────────────────────────

        static StageInfo spotsOf;
        static Vector3[] spots;

        /// <summary>第 i 區的寶箱在哪裡</summary>
        public static Vector3 Spot(StageInfo s, int i) { return spotsOf == s && spots != null ? spots[i] : Wish(s, i); }

        /// <summary>原本想放的位置：路線的南邊、北邊輪流</summary>
        static Vector3 Wish(StageInfo s, int i) { return new Vector3(s.areas[i].centerX, 0f, i % 2 == 0 ? -14f : Mathf.Min(13f, s.north - 2.5f)); }

        /// <summary>場景都擺好以後呼叫：先幫每一區找空位，再把寶箱放上去</summary>
        public static void CreateAll(Transform parent, StageInfo s)
        {
            var things = Scenery();
            var at = new Vector3[s.areas.Length];
            for (int i = 0; i < at.Length; i++) at[i] = ChapterMap.On ? ChapterOne.ChestAt[i] : Find(s, i, things);   // 第 1 章：藏在三個地方的角落（第 24 批）
            spotsOf = s; spots = at;
            for (int i = 0; i < at.Length; i++)
            {
                var go = new GameObject("Chest" + i);
                go.transform.SetParent(parent, false);
                go.transform.position = at[i];
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                go.AddComponent<StageChest>().Build(i, s.no);
            }
        }

        /// <summary>場景裡看得到、會擋住寶箱的東西（地板、光、雪花、小草不算）</summary>
        static List<Bounds> Scenery()
        {
            var l = new List<Bounds>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r is SpriteRenderer || r is SkinnedMeshRenderer) continue;
                string n = r.name;
                if (n.Contains("Shaft") || n.Contains("Halo") || n.Contains("Glow") || n.Contains("Snow") || n.Contains("FxZone")) continue;
                var b = r.bounds;
                if (b.size.x > 26f || b.size.z > 26f || b.max.y < 0.4f || b.min.y > 14f) continue;
                l.Add(b);
            }
            return l;
        }

        /// <summary>從原本的位置一圈一圈往外找，找到四周 1.5 公尺都沒有東西、鏡頭也看得到的地方</summary>
        static Vector3 Find(StageInfo s, int i, List<Bounds> things)
        {
            Vector3 wish = Wish(s, i), best = wish;
            float west = i > 0 ? s.areas[i - 1].gateX + 3f : s.areas[i].centerX - 9f, east = s.areas[i].gateX - 3f, bestCost = float.MaxValue;
            Vector3 toCam = new Vector3(0f, 0.75f, -0.66f);
            for (float r = 0f; r <= 14f && r < bestCost; r += 0.5f)
                for (int k = 0; k < (r < 0.1f ? 1 : 24); k++)
                {
                    float a = k * Mathf.PI / 12f;
                    Vector3 q = wish + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (q.x < west || q.x > east || q.z < -StageManager.HalfWidth + 3f || q.z > s.north - 2.5f || Obstacles.Blocked(q, 1.5f)) continue;
                    float cost = r + (Mathf.Abs(q.z) < 8f ? 4f : 0f);   // 盡量放在路旁邊，不要在路中間
                    var room = new Bounds(q + Vector3.up * 0.8f, new Vector3(2.5f, 1.5f, 2.1f));
                    bool hit = false;
                    foreach (var b in things)
                    {
                        if (b.Intersects(room)) { hit = true; break; }
                        if (b.max.y > 1.6f && b.IntersectRay(new Ray(q + Vector3.up * 0.7f, toCam))) cost = Mathf.Max(cost, r + 7f);   // 被樹擋住視線：真的沒別的地方才放
                    }
                    if (!hit && cost < bestCost) { bestCost = cost; best = q; }
                }
            return best;
        }

        // ───────────────────────── 打開 ─────────────────────────

        void Build(int i, int stage)
        {
            index = i;
            Obstacles.AddBox(transform.position.x, transform.position.z, 0f, 0.92f, 0.62f);
            open = (StageManager.RunChests & (1 << i)) != 0;
            look = ChestLook.Build(transform, stage, i == 2, open);
        }

        void Update()
        {
            var p = PlayerController.Instance;
            var s = StageManager.Instance;
            if (open || p == null || s == null || p.IsDead || StageManager.Frozen) return;
            Vector3 d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > 2.4f) return;
            open = true;
            s.OpenChest(index);
            look.Open();
        }
    }
}
