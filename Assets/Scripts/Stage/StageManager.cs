using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 一關的流程：小怪區 → 小怪區 → 補給點 → 魔王登場 → 魔王戰 → 過關／失敗。
    /// 路線由西往東（+x）。只在關卡地圖存在，換地圖就消失；這次挑戰的時間、受傷次數跨重來保留（static）。
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        public const float HalfWidth = 21f;   // 路線南北各幾公尺
        const float WestEnd = -54f, EastEnd = 56f;

        public static StageManager Instance { get; private set; }
        public static bool Active { get { return Instance != null; } }
        public static bool InStage { get { return MapRegistry.Current != null && MapRegistry.Current.stage > 0; } }
        /// <summary>標題畫面、魔王登場、過關時：玩家不能動</summary>
        public static bool Frozen { get { return TitleScreen.Active || StageStory.Active || StoryShow.Busy || StageEnding.Busy || (Active && (Instance.Hold || Instance.phase == Phase.Intro || Instance.phase == Phase.Change || Instance.phase == Phase.Clear)); } }

        public enum Phase { Area, Rest, Intro, Boss, Clear, Fail, Change }   // Change = 最終魔王變身的演出（第 21 批）

        // ── 這次挑戰的紀錄（從魔王前重來時不歸零） ──
        public static float RunTime;
        public static int RunHits, RunDeaths;
        public static bool Blessing;          // 旅人的祝福：受傷減少 30%
        static int fromArea;                  // 重來時從第幾區開始（等於區數 = 從補給點開始）
        public static int Diff;               // 難度：0 普通、1 困難、2 極限
        public static bool Hunt;              // 討伐任務：沒有小怪，直接打魔王
        public static int RunChests;          // 打開過的寶箱（重來時不會再出現）

        public StageInfo info;
        public Phase phase = Phase.Area;
        public int area, wave;                // 目前是第幾區、第幾波（0 開始）
        public int rank;
        public bool firstClear, showResult, supplied;
        public Monster boss;
        public readonly List<Monster> mobs = new List<Monster>();
        public int Weak;                                           // 這次魔王戰利用弱點幾次
        public readonly bool[] goals = new bool[3];                // 三個額外目標有沒有達成
        public List<InvItem> loot = new List<InvItem>();           // 這次拿到的素材
        public readonly List<string> lootEquip = new List<string>();   // 這次掉的裝備、終極裝備、飾品
        public string opened = "";                                 // 結算畫面：新開放了什麼

        Transform gate, bossGate;
        float left = WestEnd, right;
        public bool Hold;                     // 演出中（橋升起來，第 24 批）：玩家和怪物都先停著
        ChapterOne chapter;                   // 第 1 章的新流程；null = 一波一波打的關卡
        public float northEnd = 99f;          // 魔龍盤在場地北邊，玩家不能走到牠身體裡（第 21 批）

        static PlayerController P { get { return PlayerController.Instance; } }

        public int MobsLeft { get { int n = 0; foreach (var m in mobs) if (m != null && !m.IsDead) n++; return n; } }

        // ───────────────────────── 進出關卡 ─────────────────────────

        /// <summary>路線中間不放樹和石頭</summary>
        public static bool OpenField(float x, float z, float margin)
        {
            if (ChapterMap.On) return ChapterMap.Inside(x, z, 3.2f + margin) || ChapterMap.InRiver(x, 1.4f + margin) || (x > 27f && Mathf.Abs(z) < HalfWidth + 1f + margin);   // 第 24 批
            return Mathf.Abs(z) < HalfWidth + 1f + margin;
        }

        public static void Enter(int no, int diff = 0, bool hunt = false)
        {
            var s = StageDatabase.Get(no);
            if (s == null || !s.Ready || !StageProgress.Open(no, diff) || (hunt && StageProgress.Top[no - 1] == 0) || P == null || P.IsDead || MapTravel.Busy) return;
            Diff = diff; Hunt = hunt; RunChests = 0;
            RunTime = 0f; RunHits = 0; RunDeaths = 0; Blessing = false; fromArea = hunt ? s.areas.Length : 0;
            MapTravel.Go(s.mapId, no == 1 && diff == 0 && !hunt && !StageStory.Off ? ChapterOne.StartPos : MapRegistry.Get(s.mapId).start);   // 第 1 章有自己的起點（第 24 批）
        }

        /// <summary>重來：從目前這一區開始；到過補給點就從補給點開始。打完的區不用重打</summary>
        public static void Retry()
        {
            if (!Active || MapTravel.Busy) return;
            fromArea = Instance.area;
            MapTravel.Go(Instance.info.mapId, Instance.StartPos());
        }

        public static void Leave() { if (InStage) MapTravel.Go(MapRegistry.Town, GameManager.SpawnPoint); }

        public static void Create(Transform world, int no)
        {
            var go = new GameObject("Stage");
            go.transform.SetParent(world, false);
            Instance = go.AddComponent<StageManager>();
            Instance.info = StageDatabase.Get(no);
            if (ChapterMap.On) { ChapterMap.Build(go.transform); Instance.chapter = ChapterOne.Create(Instance); }   // 第 24 批
            else StageDecor.Build(go.transform, no);
        }

        Vector3 StartPos()
        {
            if (ChapterMap.On) return ChapterOne.StartPos;
            if (fromArea >= info.areas.Length) return new Vector3(info.restX - 2.5f, 0f, 0f);
            return fromArea > 0 ? new Vector3(info.areas[fromArea - 1].gateX + 1.5f, 0f, 0f) : MapRegistry.Get(info.mapId).start;
        }

        void Start()
        {
            Vector3 fire = chapter != null ? ChapterMap.Camp : new Vector3(info.restX, 0f, 5f);
            MeshyProps.Spawn("campfire", transform, fire, 0f, new Vector3(0f, 1.2f, 0f), false);
            Obstacles.AddCircle(fire.x, fire.z, 0.6f);
            if (chapter == null) GroundRing.Create(transform, new Vector3(info.restX, 0f, 0f), 3f, new Color(0.45f, 1f, 0.6f), 0.2f, 0.18f);
            bossGate = Barrier(info.bossGateX);
            if (P != null)
            {
                P.transform.position = StartPos();
                P.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                P.stats.hp = P.stats.MaxHP;
                P.stats.sp = P.stats.MaxSP;
                if (CameraController.Instance != null) CameraController.Instance.SnapToTarget();
            }
            area = fromArea;
            if (!Hunt) StageChest.CreateAll(transform, info);
            if (chapter != null) { right = EastEnd; StartCoroutine(OpenChapter()); return; }
            if (!Hunt && Diff == 0 && StageProgress.Choice > 0 && !StageStory.Off) Buddy.Create(transform, StartPos() + new Vector3(-1.8f, 0f, -0.6f));   // 布丁跟著來了
            if (area >= info.areas.Length)
            {
                phase = Phase.Rest;
                right = info.bossGateX - 1f;
                if (Hunt && RunDeaths == 0) GameUI.Banner("討伐　" + info.boss, "難度：" + StageTask.Names[Diff], StageTask.Colors[Diff]);
                return;
            }
            StartCoroutine(Opening());
        }

        /// <summary>第一次進關先播劇情，再開始打</summary>
        IEnumerator Opening()
        {
            right = info.areas[area].gateX - 1f;
            if (area == 0 && StageStory.Wants(info.no, StageStory.Open))
            {
                phase = Phase.Intro;
                while (MapTravel.Busy) yield return null;
                yield return StageStory.Play(info.no, StageStory.Open);
                phase = Phase.Area;
            }
            BeginArea();
            var ch = StageStory.Get(info.no);
            if (GameUI.Solo && Diff == 0) GameUI.Chapter(ch.title.Split('　')[0] + "・" + info.place, ch.title.Substring(ch.title.IndexOf('　') + 1));   // 第 24 批
            else GameUI.Banner("第 " + info.no + " 關　" + info.place, Diff > 0 ? "難度：" + StageTask.Names[Diff] : "打倒所有魔物，往右前進", StageTask.Colors[Diff]);
        }

        /// <summary>第 1 章：第一次進來先說故事，之後由 ChapterOne 帶著走</summary>
        IEnumerator OpenChapter()
        {
            if (StageProgress.Chapter == 0 && StageStory.Wants(info.no, StageStory.Open))
            {
                phase = Phase.Intro;
                while (MapTravel.Busy) yield return null;
                yield return StageStory.Play(info.no, StageStory.Open);
            }
            if (phase == Phase.Intro) phase = Phase.Area;
            if (!supplied) GameUI.Chapter("第一章", "忘記名字的國王");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var cc = CameraController.Instance;
            if (cc != null) cc.Wide(0f, 0f, 0f);
            if (cc != null && P != null && phase == Phase.Change) cc.target = P.transform;   // 演到一半離開關卡
            StageStory.Stop();
        }

        /// <summary>打開寶箱：強化石在過關時領取，第三個箱子多兩瓶藥水</summary>
        public void OpenChest(int i)
        {
            RunChests |= 1 << i;
            GameAudio.Sfx("chest");
            GameAudio.Sfx("coin");
            if (i == 2) P.inventory.Add("orange_potion", 2);
            if (GameUI.Solo) { GameUI.Whisper("箱子裡有強化石 x" + ChestStones + (i == 2 ? "，還有兩瓶橙色藥水。" : "。")); return; }   // 第 24 批
            GameUI.Banner("找到寶箱！", "強化石 x" + ChestStones + (i == 2 ? "、橙色藥水 x2" : "") + "　強化石過關時領取", new Color(1f, 0.84f, 0.35f));
        }

        const int ChestStones = 2;
        public static int ChestCount { get { int n = 0; for (int i = 0; i < 8; i++) if ((RunChests & (1 << i)) != 0) n++; return n; } }

        // ───────────────────────── 每幀 ─────────────────────────

        void Update()
        {
            if (P == null || MapTravel.Busy) return;
            if (phase == Phase.Clear || phase == Phase.Fail || phase == Phase.Change) return;
            if (P.IsDead) { Fail(); return; }
            if (phase != Phase.Intro) RunTime += Time.deltaTime;
            Vector3 p = P.transform.position;
            if (Rooms.Here(p)) return;   // 在屋子裡：外面的流程先停著（第 27 批）

            if (phase == Phase.Area && chapter != null) return;   // 第 1 章：ChapterOne.cs
            if (phase == Phase.Area)
            {
                foreach (var m in mobs) if (m != null && !m.IsDead && Flat(m.transform.position - p) < 8f) m.Aggro();
                if (MobsLeft > 0) return;
                if (++wave < info.areas[area].waves.Length) { BeginWave(); return; }
                if (gate != null) { StartCoroutine(Sink(gate)); gate = null; }
                area++;
                if (area < info.areas.Length) { BeginArea(); if (GameUI.Solo) GameUI.Whisper("路通了。"); else GameUI.Banner("結界打開了", "倒下會從這裡重來，繼續往右前進", new Color(0.45f, 0.9f, 0.6f)); }
                else { phase = Phase.Rest; right = info.bossGateX - 1f; if (GameUI.Solo) GameUI.Whisper("前面有火光。"); else GameUI.Banner("前面是補給點", "在營火旁邊休息一下", new Color(0.45f, 0.9f, 0.6f)); }
            }
            else if (phase == Phase.Rest)
            {
                if (!supplied && Mathf.Abs(p.x - info.restX) < 3.5f) Supply();
                if (supplied && p.x > info.bossGateX + 3f) StartCoroutine(Intro());
            }
            else if (phase == Phase.Boss && (boss == null || boss.IsDead)) StartCoroutine(Win());
        }

        void LateUpdate()   // 玩家走完才限制範圍：結界、路線南北邊
        {
            if (P == null) return;
            Vector3 p = P.transform.position;
            if (Rooms.Here(p)) return;
            if (chapter != null && (phase == Phase.Area || phase == Phase.Rest || (phase == Phase.Intro && boss == null))) { Vector3 q = ChapterMap.Keep(p); if (q != p) P.transform.position = q; return; }   // 第 24 批
            float x = Mathf.Clamp(p.x, left, right), z = Mathf.Clamp(p.z, -HalfWidth, Mathf.Min(info.north, northEnd));
            if (x != p.x || z != p.z) P.transform.position = new Vector3(x, p.y, z);
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        void BeginArea()
        {
            right = info.areas[area].gateX - 1f;
            gate = Barrier(info.areas[area].gateX);
            wave = 0;
            BeginWave();
        }

        void BeginWave()
        {
            var a = info.areas[area];
            var ids = a.waves[wave];
            mobs.Clear();
            int echoes = 0;
            for (int k = 0; k < ids.Length; k++)
            {
                float ang = (k + wave * 0.5f) * Mathf.PI * 2f / ids.Length;
                var m = Spawn(ids[k], new Vector3(a.centerX + Mathf.Cos(ang) * 7f, 0f, Mathf.Sin(ang) * 9f));
                mobs.Add(m);
                if (wave > 0) SkillFx.Shockwave(m.transform.position, new Color(0.62f, 0.28f, 0.95f), 0.2f, 1.8f, 0.4f);   // 第二波以後從黑晶石的光圈出現
                if (m.data.echo) echoes++;
                if (m.data.elite) GameUI.Banner(GameUI.Solo ? m.data.name : "小頭目　" + m.data.name, GameUI.Solo ? "" : "打倒牠就到補給點了", new Color(1f, 0.5f, 0.2f));
            }
            if (echoes > 0) GameUI.Banner(echoes >= 6 ? "六個星影一起出現了！" : "星影出現了！", "碎片記住了旅人們的樣子，變成影子站在路上", new Color(0.65f, 0.85f, 1f));   // 第 19 批
        }

        public Monster Spawn(string id, Vector3 pos)
        {
            var d = StageTask.Scale(MonsterDatabase.Get(id), info, Diff);   // 困難、極限的怪物比較強
            var go = new GameObject(d.name);
            go.transform.SetParent(transform, true);
            var m = go.AddComponent<Monster>();
            m.Init(d, null, WorldBuilder.ClampToMap(pos));
            if (d.caster > 0) { m.boss = go.AddComponent<MageMob>(); m.boss.Setup(m, this); }   // 會丟火球的小怪
            return m;
        }

        public void Supply()
        {
            supplied = true;
            phase = Phase.Rest;
            P.stats.hp = P.stats.MaxHP;
            P.stats.sp = P.stats.MaxSP;
            int need = 5 - P.inventory.Count("red_potion");
            if (need > 0) P.inventory.Add("red_potion", need);   // 不夠 5 瓶才補，不能一直刷
            SkillFx.Heal(P.transform.position);
            StartCoroutine(Sink(bossGate));
            right = EastEnd;
            if (chapter == null && GameUI.Solo) GameUI.Whisper("休息好了。" + info.boss + "就在前面。"); else if (chapter == null) GameUI.Banner("補給完成", "往右走，挑戰魔王", new Color(0.45f, 0.9f, 0.6f));
        }

        // ───────────────────────── 魔王 ─────────────────────────

        IEnumerator Intro()
        {
            phase = Phase.Intro;
            left = info.bossGateX + 1f;
            bossGate = Barrier(info.bossGateX);   // 後面關起來
            Vector3 c = new Vector3(info.bossX, 0f, 0f);
            boss = Spawn(info.bossId, c);
            boss.boss = StageBoss.Attach(boss);
            boss.boss.Setup(boss, this);
            boss.enabled = false;                 // 登場時先不打、也打不到
            boss.transform.rotation = Quaternion.LookRotation(Vector3.left + Vector3.back);
            var cc = CameraController.Instance;
            var look = new GameObject("BossLook").transform;
            look.SetParent(transform, false);
            look.position = c;
            if (cc != null) cc.target = look;
            GameUI.Banner(GameUI.Solo ? info.boss : "魔王　" + info.boss, info.hint, new Color(0.75f, 0.3f, 1f));
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                boss.transform.position = boss.boss.RunsIn ? c + Vector3.right * (12f * (1f - k)) : c + Vector3.up * (16f * (1f - k * k));   // 從旁邊跑進來，或從天上掉下來
                boss.Pose(Time.deltaTime, boss.boss.RunsIn);
                yield return null;
            }
            boss.transform.position = c;
            GameAudio.Sfx("slam");
            GameAudio.Sfx("roar");
            SkillFx.Shockwave(c, new Color(1f, 0.55f, 0.75f), 0.5f, 8f, 0.7f);
            SkillFx.Shake(0.4f, 0.5f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime) { boss.Pose(Time.deltaTime, false); yield return null; }
            if (StageStory.Wants(info.no, StageStory.Boss))
            {
                StartCoroutine(StageStory.Play(info.no, StageStory.Boss));
                while (StageStory.Active) { boss.Pose(Time.deltaTime, false); yield return null; }
            }
            if (cc != null && P != null) cc.target = P.transform;
            yield return new WaitForSeconds(0.5f);
            boss.enabled = true;
            phase = Phase.Boss;
        }

        /// <summary>最終魔王變身（第 21 批）：演出時玩家不能動、不會受傷、不算時間；演完換成第二型態繼續打</summary>
        public void Change(Monster old)
        {
            if (phase != Phase.Boss) return;
            phase = Phase.Change;
            StartCoroutine(NoxChange.Play(this, old));
        }

        /// <summary>玩家受傷前（PlayerController.TakeDamage）：過關後不再受傷；回傳 false = 這一下不算</summary>
        public bool OnPlayerHurt(ref int dmg)
        {
            if (phase == Phase.Clear || phase == Phase.Intro || phase == Phase.Change || Hold) return false;
            if (Blessing) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.7f));
            RunHits++;
            return true;
        }

        void Fail()
        {
            phase = Phase.Fail;
            RunDeaths++;
        }

        IEnumerator Win()
        {
            phase = Phase.Clear;
            goals[0] = RunTime <= StageTask.Par(info, Hunt, Diff);
            goals[1] = RunHits <= 5;
            goals[2] = Weak >= StageTask.GoalCount(info.no);
            Vector3 at = boss != null ? boss.transform.position : new Vector3(info.bossX, 0f, 0f);
            foreach (var m in GetComponentsInChildren<Monster>()) if (m != boss && !m.IsDead) m.TakeDamage(99999, false);
            HitStop.Freeze(0.25f);
            SkillFx.Shake(0.4f, 0.6f);
            if (northEnd < 99f) StartCoroutine(NoxChange.Calm(this));   // 魔龍倒下：星核回來、天色和鏡頭恢復（第 21 批）

            rank = RunDeaths > 0 ? 1 : goals[0] && goals[1] ? 3 : 2;
            if (!Hunt && Diff == 0) firstClear = StageProgress.Clear(info.no, rank, RunTime);
            if (chapter != null) StageProgress.RestartChapter();   // 下次再來是從頭開始（第 24 批）
            bool firstDiff = StageProgress.ClearMore(info.no, Diff, rank, Hunt);
            if (firstClear) opened = "開放了討伐任務和困難難度";
            else if (firstDiff && Diff == StageTask.Hard) opened = "開放了極限難度";
            TakeLoot();
            int coins = (firstClear ? info.rewardCoins : StageTask.Coins(Diff)) + (rank == 3 ? 200 : 0);
            P.stats.coins += coins;
            rewardText = coins + " 金幣";
            foreach (var id in lootEquip) rewardText += "、" + (EquipDatabase.IsUltimate(ItemDatabase.Get(id)) ? "終極裝備" : "") + "「" + ItemDatabase.Get(id).name + "」";
            string drag = "";   // 沒有空格子的新技能：要自己拖
            foreach (int k in info.rewardSkills)
            {
                if (P.skillLevels[k] > 0) continue;
                P.skillLevels[k] = 1;
                var sk = SkillDatabase.Get(k);
                string n = sk.name.Split(' ')[0];
                rewardText += (rewardText.Contains("新技能") ? "" : "、新技能") + "「" + n + "」";
                int slot = P.AutoSlot(k);   // 有一格放的是沒學會的技能，就自動放進去
                if (slot < 0 && !PlayerController.IsUltimate(k)) { drag += (drag == "" ? "" : "、") + n; continue; }
                string key = slot == PlayerController.SlotQ ? "Q" : slot == PlayerController.SlotE ? "E" : slot == PlayerController.SlotR ? "R（集滿氣）" : "K 拖到 R";
                rewardHint += (rewardHint == "" ? "" : "，") + n + "按 " + key;
            }
            if (drag != "") rewardHint += (rewardHint == "" ? "" : "，") + drag + "：按 K 拖到 Q 或 E";
            int jobNew = JobDatabase.UnlockByStage(P.skillLevels);   // 弓箭手、白魔法師、刺客、斧師對應的技能
            if (jobNew > 0) rewardText += "、其他職業的新技能 " + jobNew + " 招";
            if (firstClear && info.rewardItem != null)
            {
                var it = ItemDatabase.Get(info.rewardItem);
                P.inventory.Add(it.id, 1);
                rewardText += "、" + it.name;
                if (P.Better(it.id)) P.Equip(it.id);   // 能裝、又比身上的好就直接換上（PlayerEquip.cs）
            }
            SaveSystem.Save(P);
            yield return new WaitForSeconds(1.8f);
            if (StageStory.Wants(info.no, StageStory.After)) { yield return Awaken(at); SaveSystem.Save(P); }
            if (StageStory.Wants(info.no, StageStory.Ending)) { yield return StageEnding.Farewell(this, friend); SaveSystem.Save(P); }   // 第 10 關：星核拼好，好好說再見
            showResult = true;
        }

        /// <summary>素材：基本掉落＋達成的目標＋寶箱，四分之一機會多一個魔王素材</summary>
        void TakeLoot()
        {
            loot = StageTask.Base(info.no, Diff, Hunt);
            int done = 0;
            foreach (bool g in goals) if (g) done++;
            loot[0].count += done + ChestCount * ChestStones;
            if (loot.Count > 1) loot[1].count += (done == 3 ? 1 : 0) + (Random.value < 0.25f ? 1 : 0);
            foreach (var it in loot) P.inventory.Add(it.id, it.count);
            lootEquip.Clear();
            float luck = PlayerController.Luck;   // 盜賊手套 ×1.3
            string[] drops =
            {
                EquipDatabase.StageDrop(info.no, Diff, Hunt, rank, P.stats.job, luck),   // 一般裝備：難度越高、評價越好，掉越好的
                EquipDatabase.UltimateDrop(info.no, Diff, rank, luck),                   // 終極裝備：只有極限
                EquipDatabase.AccessoryDrop(info.no, Diff, luck),                        // 這一關的飾品
            };
            foreach (var id in drops)
            {
                if (id == null) continue;
                lootEquip.Add(id);
                P.inventory.Add(id, 1);
                if (EquipDatabase.IsUltimate(ItemDatabase.Get(id))) GameUI.Banner("終極裝備", ItemDatabase.Get(id).name, new Color(1f, 0.82f, 0.3f));
            }
        }

        /// <summary>打贏以後：魔王變回原本的大小站在旅人面前說話</summary>
        Monster friend;   // 清醒以後站在旁邊說話的魔王

        IEnumerator Awaken(Vector3 at)
        {
            if (boss != null) Destroy(boss.gameObject);
            var d = MonsterDatabase.Get(info.bossId).Copy();
            d.scale *= d.character != null ? Mathf.Min(0.8f, 1.2f / d.scale) : 0.45f;   // 霜牙巨人很高，縮小一點才看得到臉
            Vector3 p = P.transform.position;
            at = new Vector3(Mathf.Clamp(p.x + (at.x < p.x ? -3f : 3f), info.bossGateX + 2f, EastEnd - 3f), 0f, p.z);
            var go = new GameObject(d.name);
            go.transform.SetParent(transform, true);
            var npc = go.AddComponent<Monster>();
            npc.Init(d, null, at);
            npc.enabled = false;   // 只站著，不會打人也打不到
            friend = npc;
            npc.transform.rotation = Quaternion.LookRotation(new Vector3(p.x - at.x, 0f, -1.5f));
            P.transform.rotation = Quaternion.LookRotation(new Vector3(at.x - p.x, 0f, -1.5f));
            SkillFx.Heal(at);
            var look = new GameObject("TalkLook").transform;
            look.SetParent(transform, false);
            look.position = (p + at) * 0.5f;
            var cc = CameraController.Instance;
            float far = cc != null ? cc.distance : 0f;
            if (cc != null) { cc.target = look; cc.distance = cc.minDistance; }
            StartCoroutine(StageStory.Play(info.no, StageStory.After));
            while (StageStory.Active) { npc.Pose(Time.deltaTime, false); yield return null; }
            if (cc != null) { cc.target = P.transform; cc.distance = far; }
            yield return null;
        }

        public string rewardText = "", rewardHint = "";

        // ───────────────────────── 黑晶石結界 ─────────────────────────

        /// <summary>一道紫色的六角光牆，夾著一叢一叢的結晶，擋住整條路</summary>
        Transform Barrier(float x)
        {
            return PowerFx.Wall(transform, x, -HalfWidth, Mathf.Min(HalfWidth, info.north + 1f), PowerFx.Violet);
        }

        IEnumerator Sink(Transform t)
        {
            GameAudio.Sfx("gate");
            SkillFx.Shake(0.12f, 0.4f);
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / 0.8f)
            {
                t.position = new Vector3(t.position.x, -3.5f * k * k, 0f);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }
    }
}
