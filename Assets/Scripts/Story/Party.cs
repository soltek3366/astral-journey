using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>一個夥伴的存檔（第 31 批）：能力、身上的裝備、學會的招式；背包和錢是大家一起用的，跟著艾倫存</summary>
    [Serializable]
    public class MemberSave
    {
        public string id;
        public bool field;                       // true = 在隊伍裡，false = 後備
        public CharacterStats stats;
        public Inventory inventory;
        public int[] skillLevels;
    }

    /// <summary>可以加入的夥伴：名字、職業、頭像、一開始的裝備和招式</summary>
    public class MemberDef
    {
        public string id, name, face, title, about, weapon, armor;
        public Job job;
        public SkillId[] knows;                  // 加入的時候就會的招式
        public int[] slots;                      // 技能欄一開始放什麼（Q、E、V、R、T）
    }

    /// <summary>
    /// 隊伍（第 31 批）：艾倫加上最多三個夥伴一起走，多的人在後備。Tab 換成操作下一個人，其他人由電腦控制（PlayerParty.cs）。
    /// 正在操作的人就是 PlayerController.Instance；只有新故事會有夥伴，舊版十關永遠只有一個人。
    /// </summary>
    public static class Party
    {
        public const int Max = 3;                // 夥伴最多幾個人上場（不含艾倫）
        const float LiftTime = 2.2f, LiftNear = 1.9f, LiftHp = 0.35f;     // 扶人：靠近多久、多近、站起來有多少血
        /// <summary>電腦控制的人打出去的傷害、受到的傷害：比自己操作的時候少一點</summary>
        public const float AllyPower = 0.7f, AllyHurt = 0.6f;

        public static readonly List<MemberDef> Known = new List<MemberDef>
        {
            new MemberDef
            {
                id = "liya", name = "莉雅", face = "hero_priest", title = "星詠魔法師", job = Job.WhiteMage, weapon = "li_staff_1", armor = "cotton_shirt",
                about = "不記得自己是誰，只記得艾倫的名字。站在後面放星光，會幫大家治療。",
                knows = new[] { SkillId.HolyLight, SkillId.Heal, SkillId.GuardLight }, slots = new[] { (int)SkillId.HolyLight, (int)SkillId.Heal, (int)SkillId.StarPrayer, (int)SkillId.GuardLight, (int)SkillId.Sanctuary },
            },
        };

        /// <summary>所有加入過的夥伴，照加入的順序</summary>
        public static readonly List<MemberSave> Roster = new List<MemberSave>();
        /// <summary>正在建立夥伴的身體：這時候不會搶走操作權</summary>
        public static bool Adding { get; private set; }

        public static MemberDef Def(string id) { return Known.Find(d => d.id == id); }
        public static MemberSave Get(string id) { return Roster.Find(m => m.id == id); }
        public static bool Has(string id) { return Get(id) != null; }

        /// <summary>艾倫（沒有夥伴的時候就是玩家自己）</summary>
        public static PlayerController Hero { get { foreach (var p in PlayerController.Members) if (p != null && p.memberId == null) return p; return PlayerController.Instance; } }
        /// <summary>這個夥伴在場上的身體；在後備就是 null</summary>
        public static PlayerController Body(string id) { foreach (var p in PlayerController.Members) if (p != null && p.memberId == id) return p; return null; }
        /// <summary>這個名字的人現在在場上哪裡（對話泡泡用）</summary>
        public static PlayerController ByName(string name) { foreach (var p in PlayerController.Members) if (p != null && p.memberId != null && p.stats.charName == name) return p; return null; }
        public static bool InField { get { return PlayerController.Members.Count > 1; } }
        public static int Fielded { get { int n = 0; foreach (var m in Roster) if (m.field) n++; return n; } }

        // ───────────────────────── 加入、上場、後備 ─────────────────────────

        /// <summary>加入隊伍：有空位就上場，滿了就進後備</summary>
        public static MemberSave Join(string id)
        {
            var d = Def(id);
            if (d == null || Has(id)) return Get(id);
            var s = new MemberSave { id = id, field = Fielded < Max, stats = new CharacterStats { charName = d.name, job = (int)d.job, jobName = d.title }, inventory = new Inventory { weaponId = d.weapon, armorId = d.armor }, skillLevels = new int[SkillDatabase.Count] };
            foreach (var k in d.knows) s.skillLevels[(int)k] = 1;
            Roster.Add(s);
            Level(s.stats, Hero.stats);
            if (s.field) { Spawn(s); s.stats.hp = s.stats.MaxHP; s.stats.sp = s.stats.MaxSP; }
            return s;
        }

        static PlayerController Spawn(MemberSave s)
        {
            var hero = Hero;
            Adding = true;
            var go = new GameObject("Member_" + s.id);
            if (PlayerController.Instance != null) go.transform.position = PlayerController.Instance.transform.position;
            var p = go.AddComponent<PlayerController>();
            Adding = false;
            s.inventory.items = hero.inventory.items;       // 背包大家一起用
            p.BeMember(Def(s.id), s);
            Beside(p);
            return p;
        }

        /// <summary>換人上場：out 的那個進後備，in 的那個上場（null = 不用換下誰）。打鬥中不能換</summary>
        public static bool Swap(string into, string outof)
        {
            var a = Get(into); var b = outof != null ? Get(outof) : null;
            if (Fighting || (into != null && (a == null || a.field)) || (outof != null && (b == null || !b.field)) || (b == null && a != null && Fielded >= Max)) return false;
            if (b != null)
            {
                var body = Body(b.id);
                if (body != null) { if (body.Mine) PlayerController.Control(Hero); PlayerController.Members.Remove(body); UnityEngine.Object.Destroy(body.gameObject); }
                b.field = false;
                if (b.stats.hp <= 0) b.stats.hp = 1;
            }
            if (a != null) { a.field = true; if (a.stats.hp <= 0) a.stats.hp = 1; Spawn(a); }
            return true;
        }

        /// <summary>有人正在打鬥</summary>
        public static bool Fighting { get { foreach (var p in PlayerController.Members) if (p != null && !p.IsDead && p.InFight) return true; return false; } }

        // ───────────────────────── 換人操作 ─────────────────────────

        /// <summary>Tab：操作下一個站著的人</summary>
        public static void Next()
        {
            var l = PlayerController.Members;
            int at = l.IndexOf(PlayerController.Instance);
            for (int i = 1; i < l.Count; i++)
            {
                var p = l[(at + i) % l.Count];
                if (p == null || p.IsDead) continue;
                PlayerController.Control(p);
                GameAudio.Sfx("ready", 0.5f);
                SkillFx.Shockwave(p.transform.position, new Color(0.60f, 0.82f, 1f), 0.3f, 2.6f, 0.35f);
                return;
            }
        }

        /// <summary>有人倒下：還有人站著就換成操作他，全部都倒下才算輸</summary>
        public static void Down(PlayerController p)
        {
            if (!InField) return;
            lift = 0f;
            foreach (var o in PlayerController.Members)
            {
                if (o == null || o.IsDead) continue;
                GameUI.Whisper(p.stats.charName + "倒下了。站到旁邊，把" + (p.memberId == null ? "他" : "她") + "扶起來。");
                if (p.Mine) PlayerController.Control(o);
                return;
            }
        }

        static float lift, calm;
        /// <summary>正在扶誰、扶了多少（0～1）：畫面上畫一圈</summary>
        public static PlayerController Lifting { get; private set; }
        public static float LiftK { get { return Mathf.Clamp01(lift / LiftTime); } }

        /// <summary>每一幀：旁邊有人站著就慢慢扶起來；打完了過一下子會自己站起來</summary>
        public static void Tick(float dt)
        {
            Lifting = null;
            if (!InField) return;
            PlayerController down = null; bool near = false, stand = false;
            foreach (var p in PlayerController.Members) { if (p == null) continue; if (p.IsDead) { if (down == null) down = p; } else stand = true; }
            if (down == null || !stand) { lift = calm = 0f; return; }
            foreach (var p in PlayerController.Members) if (p != null && !p.IsDead && Flat(p.transform.position - down.transform.position) < LiftNear) near = true;
            calm = Fighting ? 0f : calm + dt;
            lift = near ? lift + dt : Mathf.Max(0f, lift - dt * 0.5f);
            if (lift > 0f) Lifting = down;
            if (lift < LiftTime && calm < 4f) return;
            lift = calm = 0f; Lifting = null;
            down.GetUp(LiftHp);
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        // ───────────────────────── 走路、照顧大家 ─────────────────────────

        /// <summary>把這個人放到正在操作的人旁邊（換地圖、進出門、走散了）</summary>
        public static void Beside(PlayerController p)
        {
            var lead = PlayerController.Instance;
            if (lead == null || p == null || p == lead) return;
            Vector3 c = lead.transform.position;
            int k = Mathf.Max(1, PlayerController.Members.IndexOf(p)); float back = lead.transform.eulerAngles.y + 180f; if (Mathf.Abs(Mathf.DeltaAngle(back, 180f)) < 50f || Mathf.Abs(Mathf.DeltaAngle(back, 0f)) < 50f) back += 70f;      // 鏡頭在南邊：不要一前一後擋住
            for (int i = 0; i < 12; i++)
            {
                float a = back + (i + 1) / 2 * (i % 2 == 0 ? 35f : -35f) + (k - 1) * 45f;
                Vector3 q = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.7f;
                bool room = Rooms.Here(c);
                if (Obstacles.Blocked(q, 0.35f) || (room && !Rooms.Here(q))) continue;
                p.transform.position = q;
                p.transform.rotation = lead.transform.rotation;
                return;
            }
            p.transform.position = c;
        }

        /// <summary>大家都到正在操作的人旁邊</summary>
        public static void Gather() { foreach (var p in PlayerController.Members) if (p != null && !p.Mine) { p.StopForDoor(); Beside(p); } }

        /// <summary>傷得最重的人（reach 公尺內，算進自己）；大家都滿血就回傳自己</summary>
        public static PlayerController Weakest(PlayerController me, float reach)
        {
            var best = me; float low = Ratio(me);
            foreach (var p in PlayerController.Members)
            {
                if (p == null || p.IsDead || Flat(p.transform.position - me.transform.position) > reach) continue;
                float k = Ratio(p);
                if (k < low - 0.001f) { low = k; best = p; }
            }
            return best;
        }

        public static float Ratio(PlayerController p) { return (float)p.stats.hp / Mathf.Max(1, p.stats.MaxHP); }

        /// <summary>睡覺、營火：全部的人補滿，倒下的也站起來</summary>
        public static void HealAll()
        {
            foreach (var p in PlayerController.Members) { if (p == null) continue; if (p.IsDead) p.GetUp(1f); p.stats.hp = p.stats.MaxHP; p.stats.sp = p.stats.MaxSP; }
            foreach (var m in Roster) if (!m.field) { m.stats.hp = m.stats.MaxHP; m.stats.sp = m.stats.MaxSP; }
        }

        // ───────────────────────── 等級、錢 ─────────────────────────

        /// <summary>等級和經驗大家一樣：from 得到經驗以後，其他人跟上</summary>
        public static void Sync(PlayerController from)
        {
            if (from == null || !StoryMode.On) return;
            Level(Hero.stats, from.stats);
            foreach (var m in Roster) Level(m.stats, from.stats);
        }

        static void Level(CharacterStats s, CharacterStats from)
        {
            if (s == from) return;
            bool up = s.baseLevel != from.baseLevel;
            while (s.baseLevel < from.baseLevel) s.AddExp(s.ExpToNext - s.baseExp);
            s.baseLevel = from.baseLevel; s.baseExp = from.baseExp;
            if (up && s != Hero.stats) PlayerController.Spread(s, Hero.StatBudget());      // 夥伴的能力點自動照職業分配
        }

        // ───────────────────────── 存檔 ─────────────────────────

        public static MemberSave[] Export()
        {
            var l = new List<MemberSave>();
            foreach (var m in Roster)
            {
                var v = m.inventory;
                l.Add(new MemberSave { id = m.id, field = m.field, stats = m.stats, skillLevels = m.skillLevels, inventory = new Inventory { weaponId = v.weaponId, armorId = v.armorId, shoesId = v.shoesId, acc1Id = v.acc1Id, acc2Id = v.acc2Id, headId = v.headId } });
            }
            return l.ToArray();
        }

        /// <summary>全部的夥伴離開（重新開始、讀檔之前）；回傳艾倫</summary>
        public static PlayerController Clear()
        {
            var hero = Hero;
            Roster.Clear(); lift = calm = 0f; Lifting = null;
            foreach (var p in PlayerController.Members.ToArray())
            {
                if (p == null || p.memberId == null) continue;
                PlayerController.Members.Remove(p);
                UnityEngine.Object.Destroy(p.gameObject);
            }
            if (hero != null && !hero.Mine) PlayerController.Control(hero, true);
            return hero;
        }

        /// <summary>讀檔、換地圖以後：把夥伴帶回來，操作的人也一樣</summary>
        public static void Restore(StorySave d)
        {
            if (d == null || d.members == null) return;
            foreach (var m in d.members)
            {
                if (m == null || Def(m.id) == null || m.stats == null || Has(m.id)) continue;
                if (m.inventory == null) m.inventory = new Inventory();
                m.skillLevels = SkillDatabase.Upgrade(m.skillLevels);
                Roster.Add(m);
                if (m.stats.hp <= 0) m.stats.hp = 1;
                if (m.field) Spawn(m);
            }
            Sync(Hero);
            var lead = string.IsNullOrEmpty(d.lead) ? null : Body(d.lead);
            if (lead != null) PlayerController.Control(lead);
        }

        /// <summary>這件裝備隊伍裡誰能用（商店用）：先看正在操作的人</summary>
        public static PlayerController WhoCan(ItemData d)
        {
            var lead = PlayerController.Instance;
            if (d != null && d.hero != null) return d.hero == "" ? Hero : Body(d.hero);      // 專屬武器：只有本人（第 33 批）
            if (EquipDatabase.JobCan(d, lead.stats.job)) return lead;
            foreach (var p in PlayerController.Members) if (p != null && EquipDatabase.JobCan(d, p.stats.job)) return p;
            return null;
        }
    }
}
