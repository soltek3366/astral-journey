using UnityEngine;

namespace AstralJourney
{
    /// <summary>標記可點擊移動的地面</summary>
    public class Ground : MonoBehaviour { }

    /// <summary>
    /// 用程式產生整張地圖：草原、城鎮廣場、樹木、NPC、怪物生成點、攝影機、燈光。
    /// </summary>
    public static class WorldBuilder
    {
        public const float MapHalf = 58f;
        /// <summary>太陽角度（高度 35°，斜射、影子長）；光束、天空的太陽光暈也用這個</summary>
        public static readonly Vector3 SunEuler = new Vector3(35f, -40f, 0f);
        public const float TownRadius = 12f;

        public static Vector3 ClampToMap(Vector3 p)
        {
            if (Rooms.Here(p)) return Obstacles.PushOut(p);   // 室內
            p.x = Mathf.Clamp(p.x, -MapHalf, MapHalf);
            p.z = Mathf.Clamp(p.z, -MapHalf, MapHalf);
            return Obstacles.PushOut(p);   // 不能站在房子、花盆、樹等物件裡
        }

        /// <summary>建立一個沒有碰撞體的幾何零件</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
        {
            return Part(type, parent, localPos, localScale, color, Quaternion.identity);
        }

        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
            return go;
        }

        // ── 共用材質：同顏色共用一個材質（霧面質感、可 GPU Instancing） ──
        static Material template;
        static readonly System.Collections.Generic.Dictionary<Color32, Material> matCache =
            new System.Collections.Generic.Dictionary<Color32, Material>();

        public static Material NewMaterial()
        {
            if (template == null)
            {
                var sh = Shader.Find("Standard");
                if (sh != null) template = new Material(sh);
                else
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    template = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                    Object.DestroyImmediate(tmp);
                }
                template.SetFloat("_Glossiness", 0.12f);
                template.SetFloat("_Metallic", 0f);
                template.enableInstancing = true;
            }
            return new Material(template);
        }

        public static Material GetMaterial(Color color)
        {
            Color32 key = color;
            if (!matCache.TryGetValue(key, out var m) || m == null)
            {
                m = NewMaterial();
                m.color = color;
                m.name = "Col_" + key.r + "_" + key.g + "_" + key.b;
                matCache[key] = m;
            }
            return m;
        }

        public static PlayerController Build()
        {
            var map = MapRegistry.Current ?? MapRegistry.Select(MapRegistry.Town);
            var world = new GameObject("World").transform;
            ArtLibrary.Report();
            ChapterMap.Decide();   // 第 1 章用不用新地圖（第 24 批）
            Obstacles.Clear();
            Rooms.Clear();        // 上一張地圖的門（第 27 批）
            TownLights.Clear();   // 上一張地圖的路燈、窗戶、煙囪登記

            SetupLight();

            // ── 地面（草地貼圖、泥土小路、石板廣場都畫在同一張程式產生的貼圖上） ──
            EnvironmentArt.BuildGround(world);

            // ── 城鎮：Kenney 城鎮素材（木骨架房屋、兩層噴水池、路燈、攤位）；沒有素材時用簡易版 ──
            if (map.town) { if (!TownBuilder.Build(world)) BuildSimplePlaza(world); }
            else if (map.scene == HarborScene.Id) HarborScene.Build(world);   // 燈塔港：碼頭、房子、棧橋、船、燈塔
            else if (map.scene == ForestScene.Id) ForestScene.Build(world);   // 森林樹屋村：大樹、樹屋、吊橋、營火
            else if (map.scene == MountainScene.Id) MountainScene.Build(world);   // 山上石屋村：梯田、石屋、岩壁、瀑布、雪山
            else TownBuilder.Footprints.Clear();   // 沒有城鎮的地圖：清掉上一張地圖的房屋佔地
            if (StoryScene.On) StoryScene.Build(world);   // 新故事：星落村、村外小徑（第 28 批）

            // ── 自然景物：四周岩壁、樹、灌木、石頭、草叢、花、池塘 ──
            EnvironmentArt.BuildNature(world);
            BuildNpcsAndSpawners(world, map);
            if (map.id == MatchManager.ArenaId) MatchManager.Create(world);   // 得分區、草叢、電腦訓練家
            if (map.stage > 0) StageManager.Create(world, map.stage);          // 闖關

            // ── 傳送點 ──
            for (int i = 0; i < map.portals.Length && !SaveSystem.Adventure; i++)   // 闖關時用關卡之門，不能走去其他地圖
            {
                var to = MapRegistry.Get(map.portals[i].toMap);
                if (to != null) MapPortal.Create(world, MapRegistry.PortalPos(map, i), to.id, map.portals[i].toPortal, to.name);
            }
            Rooms.Create(world);                               // 房子的門和室內（第 27 批）
            var player = BuildPlayerAndCamera();
            if (StoryScene.On) StoryTown.Create(world);        // 村民、時段、路口（第 28 批）
            if (map.town && SaveSystem.Adventure && StageProgress.Choice > 0 && !StageStory.Off) Buddy.Create(world, player.transform.position + new Vector3(-1.8f, 0f, -0.6f));   // 布丁（第 24 批）
            DayCycle.Create();                                 // 時段色調、太陽、環境光（要在 SetupAtmosphere 之後）
            AmbientFx.Create(world, map, player.transform);    // 光束、浮塵、落葉、噴泉水花、煙囪的煙
            return player;
        }

        static void BuildSimplePlaza(Transform world)
        {
            Obstacles.AddCircle(0f, 3f, 1.5f);
            Part(PrimitiveType.Cylinder, world, new Vector3(0f, 0.25f, 3f), new Vector3(3f, 0.25f, 3f), new Color(0.7f, 0.7f, 0.72f));
            Part(PrimitiveType.Cylinder, world, new Vector3(0f, 0.45f, 3f), new Vector3(2.5f, 0.06f, 2.5f), new Color(0.35f, 0.6f, 0.95f));
            Part(PrimitiveType.Cylinder, world, new Vector3(0f, 1.0f, 3f), new Vector3(0.4f, 0.8f, 0.4f), new Color(0.75f, 0.75f, 0.78f));
            // 路燈柱
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (TownRadius - 1f);
                Part(PrimitiveType.Cylinder, world, p + Vector3.up * 1.2f, new Vector3(0.15f, 1.2f, 0.15f), new Color(0.25f, 0.22f, 0.2f));
                Part(PrimitiveType.Sphere, world, p + Vector3.up * 2.5f, Vector3.one * 0.4f, new Color(1f, 0.95f, 0.7f));
                Obstacles.AddCircle(p.x, p.z, 0.2f);
            }
        }

        static void BuildNpcsAndSpawners(Transform world, MapDef map)
        {
            // ── NPC（只有城鎮有） ──
            if (map.town)
            {
                CreateNpc(world, "item_merchant", "阿茉的雜貨鋪", NpcKind.Shop, new Vector3(-5f, 0f, 5f), new Color(0.3f, 0.5f, 0.9f),
                    new[] { "red_potion", "orange_potion", "yellow_potion", "blue_potion", "apple" });
                CreateNpc(world, "weapon_merchant", "伯恩的武器行", NpcKind.Shop, new Vector3(5f, 0f, 5f), new Color(0.6f, 0.35f, 0.25f),
                    EquipDatabase.ShopStock().ToArray());   // 13 種裝備的第 1～5 件（Lv20 以下），更好的要打關卡掉
                CreateNpc(world, "guide", "星語嚮導", NpcKind.Guide, new Vector3(0f, 0f, 8f), new Color(0.15f, 0.15f, 0.2f), null);
                CreateNpc(world, "job_master", "席拉的練武場", NpcKind.Job, new Vector3(3.2f, 0f, 8.2f), new Color(0.85f, 0.75f, 0.35f), null);   // 嚮導右邊
                CreateNpc(world, "smith", "老葛的鐵匠鋪", NpcKind.Smith, new Vector3(-3.2f, 0f, 8.2f), new Color(0.45f, 0.3f, 0.2f), null);   // 嚮導左邊
                CreateTownsfolk(world);
                if (SaveSystem.Adventure) { CreateStageGate(world); MemoryStone.Create(world); }
                StageEnding.TryTown(world);
            }

            // ── 怪物生成點（寫在 MapRegistry；落在城牆內、傳送點旁的點會被 MonsterSpawner 排除） ──
            foreach (var s in map.spawns)
                AddSpawner(world, s.monster, s.count, new Vector3(s.x, 0f, s.z), s.minR, s.maxR, s.respawn);
        }

        static PlayerController BuildPlayerAndCamera()
        {
            // ── 點擊標記 ──
            new GameObject("ClickMarker").AddComponent<ClickMarker>();

            // ── 玩家 ──
            var playerGo = new GameObject("Player");
            playerGo.transform.position = GameManager.SpawnPoint;
            var player = playerGo.AddComponent<PlayerController>();

            // ── 攝影機 ──
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            EnvironmentArt.SetupAtmosphere(cam);
            var cc = cam.GetComponent<CameraController>();
            if (cc == null) cc = cam.gameObject.AddComponent<CameraController>();
            cc.target = playerGo.transform;
            cc.SnapToTarget();

            return player;
        }

        static void SetupLight()
        {
            var existing = GameObject.Find("Directional Light");
            Light light;
            if (existing != null && existing.GetComponent<Light>() != null)
            {
                light = existing.GetComponent<Light>();
            }
            else
            {
                var go = new GameObject("Directional Light");
                light = go.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.transform.rotation = Quaternion.Euler(SunEuler);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.65f;
            light.color = new Color(1f, 0.95f, 0.85f);
        }

        static void CreateNpc(Transform world, string id, string name, NpcKind kind, Vector3 pos, Color clothes, string[] stock)
        {
            var go = new GameObject("NPC_" + name);
            go.transform.SetParent(world, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-pos.normalized + Vector3.back * 0.5f);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, CharacterModels.Height * 0.5f, 0f);
            col.height = CharacterModels.Height;
            col.radius = 0.5f;
            Obstacles.AddCircle(pos.x, pos.z, 0.35f);
            var npc = go.AddComponent<NpcShop>();
            npc.npcId = id;
            npc.npcName = name;
            npc.kind = kind;
            npc.stock = stock ?? new string[0];

            // 2D 紙片人外觀
            var look = new HumanLook { shirt = clothes, pants = Color.Lerp(clothes, Color.black, 0.5f), weapon = WeaponType.None };
            if (kind == NpcKind.Guide)
            {
                look.hair = new Color(0.55f, 0.32f, 0.16f);
                look.hairStyle = 1;
                look.robe = clothes;
                look.trim = Color.white;
                look.apron = Color.white;
                look.hat = HatType.Headband;
                look.hatColor = Color.white;
                look.eyes = new Color(0.2f, 0.3f, 0.5f);
            }
            else if (name.Contains("武器"))
            {
                look.hair = new Color(0.25f, 0.2f, 0.18f);
                look.hat = HatType.Bandana;
                look.hatColor = new Color(0.8f, 0.25f, 0.2f);
                look.apron = new Color(0.45f, 0.35f, 0.25f);
                look.armor = new Color(0.6f, 0.6f, 0.65f);
            }
            else
            {
                look.hair = new Color(0.85f, 0.65f, 0.3f);
                look.hat = HatType.Cap;
                look.hatColor = new Color(0.35f, 0.55f, 0.35f);
                look.apron = new Color(0.95f, 0.9f, 0.75f);
            }
            string npcFolder = kind == NpcKind.Job ? "priest" : kind == NpcKind.Smith ? "merchant" : kind == NpcKind.Guide ? "guide" : name.Contains("武器") ? "weapon_merchant" : "item_merchant";   // 轉職官用牧師的模型、鐵匠用商人的
            // Meshy 3D 人物優先：Resources/Meshy/chr_<item_merchant | weapon_merchant | guide>
            var man = CharacterModels.Spawn("chr_" + npcFolder, go.transform, CharacterModels.Height);
            if (man != null)
            {
                TalkPose.Attach(man, name);   // 說話時的動作（第 19 批）
                BlobShadow.Attach(go.transform, 1.0f);
                return;
            }
            // 其次是外部素材：Art/NPCs/<item_merchant | weapon_merchant | guide>
            var npcSet = ArtLibrary.Load("NPCs", npcFolder);
            // 武器商人用參考圖裡的金髮戰士
            if (npcSet == null && name.Contains("武器")) npcSet = ArtLibrary.Load("Characters", "chibi_fighter");
            Transform v, f;
            if (npcSet != null) DirectionalSprite.Create(go.transform, npcSet, out v);
            else Billboard.Create(go.transform, SpriteFactory.Human("npc_" + name, look)[0], out v, out f);
            BlobShadow.Attach(go.transform, 1.0f);
        }

        /// <summary>關卡之門：紫水晶的拱門，點它或按 F 打開關卡地圖</summary>
        static void CreateStageGate(Transform world)
        {
            Vector3 pos = Obstacles.PushOut(new Vector3(0f, 0f, -9.5f));
            var go = new GameObject("NPC_StageGate");
            go.transform.SetParent(world, false);
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.height = 2.8f;
            col.radius = 0.9f;
            GateLook.Build(go.transform);   // 水晶拱門、星空漩渦、故事書（TownLook.cs，第 21 批）
            GroundRing.Create(go.transform, pos, 1.6f, new Color(0.66f, 0.34f, 1f), 0.12f, 0.25f);
            Obstacles.AddCircle(pos.x, pos.z, 0.95f);
            var npc = go.AddComponent<NpcShop>();
            npc.npcId = "stage_gate";
            npc.npcName = "星之門";
            npc.kind = NpcKind.Stage;
        }

        /// <summary>廣場上閒晃的冒險者（純裝飾，跟參考圖一樣：劍士、法師、弓手、見習旅人）</summary>
        static void CreateTownsfolk(Transform world)
        {
            string[] chr = { "chr_thief", "chr_female_mage", "chr_archer", "chr_priest" };      // Meshy 3D 人物
            string[] ids = { "chibi_swordsman", "chibi_mage", "chibi_archer", "ai_beginner" };   // 沒有 3D 模型時用的 2D 素材
            Vector3[] pos = { new Vector3(-3.4f, 0f, -1.2f), new Vector3(2.6f, 0f, -2.4f), new Vector3(4.6f, 0f, 0.4f), new Vector3(-6.2f, 0f, 1.8f) };
            float[] yaw = { 160f, 200f, 230f, 150f };
            for (int i = 0; i < ids.Length; i++)
            {
                bool has3d = MeshyProps.Has(chr[i]);
                var set = has3d ? null : ArtLibrary.Load("Characters", ids[i]);
                if (!has3d && set == null) continue;
                var go = new GameObject("Townsfolk_" + (has3d ? chr[i] : ids[i]));
                go.transform.SetParent(world, false);
                go.transform.position = pos[i];
                go.transform.rotation = Quaternion.Euler(0f, yaw[i], 0f);
                Obstacles.AddCircle(pos[i].x, pos[i].z, 0.35f);
                var who = SaveSystem.Adventure ? TownTalk.ByModel(chr[i]) : null;   // 闖關模式：可以聊天（TownTalk.cs）
                if (who != null)
                {
                    var col = go.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0f, CharacterModels.Height * 0.5f, 0f);
                    col.height = CharacterModels.Height;
                    col.radius = 0.5f;
                    var npc = go.AddComponent<NpcShop>();
                    npc.npcId = who.id;
                    npc.npcName = who.name;
                    npc.kind = NpcKind.Talk;
                }
                if (has3d)
                {
                    var man = CharacterModels.Spawn(chr[i], go.transform, CharacterModels.Height);
                    if (who != null) TalkPose.Attach(man, who.name);   // 說話時的動作（第 19 批）
                }
                else DirectionalSprite.Create(go.transform, set, out _);
                BlobShadow.Attach(go.transform, 1.0f);
            }
        }

        static void AddSpawner(Transform world, string id, int count, Vector3 center, float minR, float maxR, float respawn)
        {
            var go = new GameObject("Spawner_" + id);
            go.transform.SetParent(world, false);
            go.transform.position = center;
            var sp = go.AddComponent<MonsterSpawner>();
            sp.monsterId = id;
            sp.count = count;
            sp.minRadius = minR;
            sp.maxRadius = maxR;
            sp.respawnTime = respawn;
        }
    }
}
