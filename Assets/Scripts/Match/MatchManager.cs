using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 能量對戰（3 對 3，5 分鐘）：打怪、打倒對手會掉能量球，撿起來送進對方的得分區。
    /// 外圍得分區裝滿就會被擊破，擊破任何一個之後對方的主得分區才打開。剩 2 分 30 秒中央出現頭目，最後 1 分鐘得分加倍。
    /// 只在「對戰競技場」這張地圖存在；離開後回到原本的地方，存檔不會記在競技場裡。
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public const string ArenaId = "arena";
        public const float MatchTime = 300f, FinalTime = 60f, BossTime = 150f;
        public const int MaxEnergy = 50, OuterCapacity = 60;
        public const int Blue = 0, Orange = 1;   // 玩家是藍隊
        public static readonly Color[] TeamColor = { new Color(0.30f, 0.62f, 1f), new Color(1f, 0.52f, 0.14f) };

        public static MatchManager Instance { get; private set; }
        public static bool Active { get { return Instance != null; } }

        public enum Phase { Countdown, Playing, Over }

        /// <summary>離開競技場時回到哪裡（進場前的地圖和位置）</summary>
        public static string ReturnMap = MapRegistry.Town;
        public static Vector3 ReturnPos = GameManager.SpawnPoint;

        /// <summary>隊伍裡的一個位置；打倒後過幾秒會用同一個設定重新出場</summary>
        public class Slot
        {
            public int team, index;
            public string name, model;
            public Trainer.Kind kind;
            public Trainer trainer;
            public float respawn;
            public int scored, kos;
        }

        public Phase phase = Phase.Countdown;
        public float timeLeft = MatchTime, countdown = 3.5f, playerRespawn;
        public readonly int[] score = new int[2];
        public readonly List<GoalZone> goals = new List<GoalZone>();
        public readonly List<EnergyOrb> orbs = new List<EnergyOrb>();
        public readonly List<TallGrass> grass = new List<TallGrass>();
        public readonly List<Slot> slots = new List<Slot>();
        public int energy, playerScored, playerKos, rewardExp;
        public Monster boss;

        bool bossCame, finalCalled;
        float channel = -1f, playerReveal, healT;

        public bool Playing { get { return phase == Phase.Playing; } }
        public bool DoubleScore { get { return timeLeft <= FinalTime; } }
        public bool Scoring { get { return channel >= 0f; } }
        public float ScoringProgress { get { return Scoring ? Mathf.Clamp01(channel / ScoreTime(energy)) : 0f; } }
        public bool PlayerHidden { get; private set; }

        static PlayerController P { get { return PlayerController.Instance; } }

        public static Vector3 BasePos(int team) { return new Vector3(team == Blue ? -50f : 50f, 0f, 0f); }

        // ───────────────────────── 地圖 ─────────────────────────

        public static bool InArena { get { return MapRegistry.Current != null && MapRegistry.Current.id == ArenaId; } }

        /// <summary>競技場中間是空曠的戰場，樹和石頭只放在南北兩側</summary>
        public static bool OpenField(float x, float z, float margin) { return Mathf.Abs(z) < 36f + margin; }

        public static void Enter()
        {
            if (InArena || StageManager.InStage || P == null || P.IsDead) return;
            ReturnMap = MapRegistry.Current != null ? MapRegistry.Current.id : MapRegistry.Town;
            ReturnPos = P.transform.position;
            MapTravel.Go(ArenaId, BasePos(Blue));
        }

        public static void Leave() { if (InArena) MapTravel.Go(ReturnMap, ReturnPos); }
        public static void Restart() { if (InArena) MapTravel.Go(ArenaId, BasePos(Blue)); }

        public static void Create(Transform world)
        {
            var go = new GameObject("Match");
            go.transform.SetParent(world, false);
            Instance = go.AddComponent<MatchManager>();
            Instance.Build();
        }

        void Build()
        {
            for (int t = 0; t < 2; t++)
            {
                float s = t == Blue ? -1f : 1f;
                goals.Add(GoalZone.Create(transform, t, new Vector3(22f * s, 0f, 21f), 4.2f, OuterCapacity));
                goals.Add(GoalZone.Create(transform, t, new Vector3(22f * s, 0f, -21f), 4.2f, OuterCapacity));
                goals.Add(GoalZone.Create(transform, t, new Vector3(37f * s, 0f, 0f), 4.8f, 0));   // 主得分區：沒有上限
                GroundRing.Create(transform, BasePos(t), 4.5f, TeamColor[t], 0.3f, 0.22f);
            }
            foreach (var g in new[] { new Vector2(0f, 14f), new Vector2(0f, -14f), new Vector2(12f, 30f), new Vector2(-12f, 30f), new Vector2(12f, -30f), new Vector2(-12f, -30f), new Vector2(27f, 9f), new Vector2(-27f, -9f), new Vector2(27f, -9f), new Vector2(-27f, 9f) })
                grass.Add(TallGrass.Create(transform, new Vector3(g.x, 0f, g.y), 3.4f));

            AddSlot(Blue, 0, "米拉", "chr_female_mage", Trainer.Kind.Ice);
            AddSlot(Blue, 1, "諾亞", "chr_priest", Trainer.Kind.Wind);
            AddSlot(Orange, 0, "凱恩", "chr_mage", Trainer.Kind.Fire);
            AddSlot(Orange, 1, "薇拉", "chr_archer", Trainer.Kind.Thunder);
            AddSlot(Orange, 2, "洛克", "chr_thief", Trainer.Kind.Blade);
        }

        void AddSlot(int team, int index, string n, string model, Trainer.Kind kind)
        {
            slots.Add(new Slot { team = team, index = index, name = n, model = model, kind = kind });
        }

        void Start()
        {
            if (P != null)
            {
                P.transform.position = BasePos(Blue);
                P.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                P.stats.hp = P.stats.MaxHP;
                P.stats.sp = P.stats.MaxSP;
                PlayerController.UltCharge = 0f;
                if (CameraController.Instance != null) CameraController.Instance.SnapToTarget();
            }
            foreach (var s in slots) Trainer.Spawn(s);
            GameUI.Banner("能量對戰", "撿能量球，送進橘隊的得分區", TeamColor[Blue]);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ───────────────────────── 每幀 ─────────────────────────

        void Update()
        {
            if (P == null) return;
            float dt = Time.deltaTime;
            if (phase == Phase.Countdown)
            {
                countdown -= dt;
                if (countdown <= 0f) { phase = Phase.Playing; GameUI.Banner("開始！", "先得分，再守住自己的得分區", TeamColor[Blue]); }
                return;
            }
            if (phase == Phase.Over) return;

            timeLeft -= dt;
            if (!bossCame && timeLeft <= BossTime) SpawnBoss();
            if (!finalCalled && timeLeft <= FinalTime)
            {
                finalCalled = true;
                GameUI.Banner("最後 1 分鐘", "得分加倍！", new Color(1f, 0.75f, 0.15f));
            }
            if (timeLeft <= 0f) { timeLeft = 0f; Finish(); return; }

            foreach (var s in slots)
            {
                if (s.trainer != null) continue;
                s.respawn -= dt;
                if (s.respawn <= 0f) Trainer.Spawn(s);
            }
            UpdatePlayer(dt);
        }

        void UpdatePlayer(float dt)
        {
            playerReveal -= dt;
            if (P.IsDead)
            {
                PlayerHidden = false;
                playerRespawn -= dt;
                if (playerRespawn <= 0f) P.Respawn();
                return;
            }
            Vector3 pos = P.transform.position;
            PlayerHidden = playerReveal <= 0f && HiddenAt(pos, Blue);

            for (int i = orbs.Count - 1; i >= 0; i--)
                if (energy < MaxEnergy && Flat(orbs[i].transform.position - pos) < 1.9f)
                {
                    energy = Mathf.Min(MaxEnergy, energy + orbs[i].value);
                    FloatingText.Spawn(P.HeadPos, "能量 +" + orbs[i].value, new Color(1f, 0.9f, 0.35f));
                    Take(orbs[i]);
                }

            // 自己的得分區、基地：慢慢補血
            float heal = HealRate(Blue, pos);
            if (heal > 0f && P.stats.hp < P.stats.MaxHP)
            {
                healT += dt;
                if (healT >= 0.5f) { healT = 0f; P.stats.hp = Mathf.Min(P.stats.MaxHP, P.stats.hp + Mathf.CeilToInt(P.stats.MaxHP * heal * 0.5f)); }
            }

            if (!Scoring) return;
            if (P.Busy || energy <= 0 || GoalAt(Blue, pos) == null) { channel = -1f; return; }   // 走動、攻擊、離開就取消
            channel += dt;
            if (channel < ScoreTime(energy)) return;
            channel = -1f;
            int n = energy;
            energy = 0;
            playerScored += Score(Blue, GoalAt(Blue, pos), n, P.stats.charName, pos);
        }

        /// <summary>按 T 或得分鈕：站在打開的對方得分區裡，開始把能量送進去</summary>
        public void ToggleScore()
        {
            if (Scoring) { channel = -1f; return; }
            if (!Playing || P.IsDead) return;
            if (energy <= 0) { GameManager.Log("身上沒有能量：先打倒怪物，撿起能量球", Color.gray); return; }
            if (GoalAt(Blue, P.transform.position) == null) { GameManager.Log("要站在橘隊打開的得分區裡才能得分", Color.gray); return; }
            channel = 0f;
        }

        // ───────────────────────── 得分 ─────────────────────────

        /// <summary>能量越多，送進去要越久</summary>
        public static float ScoreTime(int e) { return 0.6f + e * 0.05f; }

        /// <summary>這個位置是不是在「對方」打開的得分區裡；不是就回傳 null</summary>
        public GoalZone GoalAt(int team, Vector3 pos)
        {
            foreach (var g in goals) if (g.team != team && IsOpen(g) && Flat(g.transform.position - pos) <= g.radius) return g;
            return null;
        }

        /// <summary>外圍得分區沒被擊破就是打開的；主得分區要先擊破一個外圍才會打開</summary>
        public bool IsOpen(GoalZone g)
        {
            if (g.Broken) return false;
            if (g.capacity > 0) return true;
            foreach (var o in goals) if (o.team == g.team && o.capacity > 0 && o.Broken) return true;
            return false;
        }

        public GoalZone NearestGoal(int team, Vector3 pos)
        {
            GoalZone best = null;
            foreach (var g in goals)
                if (g.team != team && IsOpen(g) && (best == null || Flat(g.transform.position - pos) < Flat(best.transform.position - pos))) best = g;
            return best;
        }

        /// <summary>把能量送進得分區，回傳實際加了幾分</summary>
        public int Score(int team, GoalZone g, int amount, string who, Vector3 at)
        {
            if (!Playing || g == null || amount <= 0) return 0;
            int pts = DoubleScore ? amount * 2 : amount;
            score[team] += pts;
            SkillFx.Shockwave(g.transform.position, TeamColor[team], 1f, g.radius + 2f, 0.6f);
            SkillFx.Burst(g.transform.position + Vector3.up, TeamColor[team], 30, 6f, 0.25f, 0.8f);
            FloatingText.Spawn(at + Vector3.up * 3.4f, "+" + pts, TeamColor[team], true);
            GameManager.Log(who + " 得了 " + pts + " 分", TeamColor[team]);
            if (g.Fill(amount)) GameUI.Banner(g.team == Blue ? "藍隊得分區被擊破" : "擊破橘隊得分區！", "主得分區打開了", TeamColor[team]);
            return pts;
        }

        public float HealRate(int team, Vector3 pos)
        {
            if (Flat(BasePos(team) - pos) < 4.5f) return 0.25f;
            foreach (var g in goals) if (g.team == team && !g.Broken && Flat(g.transform.position - pos) <= g.radius) return 0.05f;
            return 0f;
        }

        // ───────────────────────── 能量球、擊倒 ─────────────────────────

        public void Drop(Vector3 pos, int amount)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(amount / 5f), 1, 5);
            for (int i = 0; i < n; i++)
            {
                int v = amount / n + (i < amount % n ? 1 : 0);
                float a = (i * 360f / n + Random.Range(0f, 60f)) * Mathf.Deg2Rad, r = n == 1 ? 0.4f : 1.4f;
                orbs.Add(EnergyOrb.Create(transform, WorldBuilder.ClampToMap(new Vector3(pos.x + Mathf.Cos(a) * r, 0f, pos.z + Mathf.Sin(a) * r)), v));
            }
        }

        public void Take(EnergyOrb o)
        {
            orbs.Remove(o);
            if (o != null) Destroy(o.gameObject);
        }

        /// <summary>怪物或訓練家倒下（Monster.Die 呼叫）。killer = null 代表是玩家打倒的</summary>
        public void OnDown(Monster m, Trainer killer)
        {
            if (!Playing) return;
            if (m.brain != null)
            {
                var s = m.brain.slot;
                s.trainer = null;
                s.respawn = RespawnTime();
                Drop(m.transform.position, m.brain.energy / 2 + 3);
                if (killer != null) { killer.slot.kos++; GameManager.Log(killer.slot.name + " 擊倒了 " + s.name, TeamColor[killer.slot.team]); }
                else playerKos++;
            }
            else Drop(m.transform.position, m.data.isBoss ? 30 : 2 + m.data.level / 3);
            if (m == boss) GameUI.Banner("中央頭目被擊倒", "能量球掉在中央，快去搶！", new Color(1f, 0.6f, 1f));
        }

        float RespawnTime() { return 6f + (MatchTime - timeLeft) / 60f; }   // 越後面等越久

        /// <summary>玩家倒下（PlayerController.Die 呼叫）：掉一半能量，過幾秒在基地復活</summary>
        public void OnPlayerDown(Trainer killer)
        {
            channel = -1f;
            playerRespawn = RespawnTime();
            if (Playing && energy / 2 > 0) Drop(P.transform.position, energy / 2);
            energy -= energy / 2;
            if (killer != null) { killer.slot.kos++; GameManager.Log(killer.slot.name + " 擊倒了你", TeamColor[Orange]); }
        }

        /// <summary>玩家受傷（PlayerController.TakeDamage 呼叫）：得分中斷、從草叢現身。比賽結束後不再受傷（回傳 false）</summary>
        public bool OnPlayerHurt()
        {
            if (phase == Phase.Over) return false;
            channel = -1f;
            RevealPlayer();
            return true;
        }

        public void RevealPlayer() { playerReveal = 1.5f; }

        void SpawnBoss()
        {
            bossCame = true;
            var d = MonsterDatabase.Get("angel_puru");
            var go = new GameObject(d.name);
            go.transform.SetParent(transform, true);
            boss = go.AddComponent<Monster>();
            boss.Init(d, null, Vector3.zero);
            GameUI.Banner("中央頭目出現", "打倒牠會掉 30 能量", new Color(1f, 0.6f, 1f));
        }

        // ───────────────────────── 草叢 ─────────────────────────

        TallGrass GrassAt(Vector3 pos)
        {
            foreach (var g in grass) if (Flat(g.transform.position - pos) <= g.radius) return g;
            return null;
        }

        /// <summary>team 隊的人站在這裡會不會躲起來：在高草叢裡、同一叢沒有對手、對手也不在 3 公尺內</summary>
        public bool HiddenAt(Vector3 pos, int team)
        {
            var g = GrassAt(pos);
            if (g == null) return false;
            foreach (var t in Trainer.All)
                if (t != null && t.slot.team != team && (GrassAt(t.transform.position) == g || Flat(t.transform.position - pos) < 3f)) return false;
            if (team != Blue && !P.IsDead && (GrassAt(P.transform.position) == g || Flat(P.transform.position - pos) < 3f)) return false;
            return true;
        }

        // ───────────────────────── 結束 ─────────────────────────

        public int Result { get { return score[Blue].CompareTo(score[Orange]); } }   // 1 贏、0 平手、-1 輸

        void Finish()
        {
            phase = Phase.Over;
            channel = -1f;
            if (P.IsDead) P.Respawn();
            rewardExp = Mathf.Max(1, (int)(P.stats.ExpToNext / (Result > 0 ? 10 : 25)));
            P.GainExp(rewardExp);
            if (Result > 0) P.inventory.Add("red_potion", 3);
            if (!SaveSystem.Disabled)
            {
                string k = Result > 0 ? "MatchWin" : Result < 0 ? "MatchLose" : "MatchDraw";
                PlayerPrefs.SetInt(k, PlayerPrefs.GetInt(k, 0) + 1);
                PlayerPrefs.Save();
            }
            GameManager.Log("比賽結束：藍隊 " + score[Blue] + " 比 橘隊 " + score[Orange], Color.white);
        }

        /// <summary>兩點的水平距離</summary>
        public static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
    }
}
