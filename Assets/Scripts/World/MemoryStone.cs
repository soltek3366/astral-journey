using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 記憶之碑（第 11 批）：城鎮廣場上的石碑，刻著十顆星。每找回一段記憶就亮一顆，點它或按 F 打開記憶圖鑑。
    /// </summary>
    public class MemoryStone : MonoBehaviour
    {
        public static readonly Color Warm = new Color(1f, 0.80f, 0.36f);

        public static MemoryStone Now { get; private set; }

        /// <summary>亮了幾顆（測試用）</summary>
        public int Lit { get; private set; }
        /// <summary>旅人的水晶放上去了沒有（尾聲）</summary>
        public bool Crystal { get; private set; }

        Transform shard;
        float t;

        public static void Create(Transform world)
        {
            Vector3 pos = Obstacles.PushOut(new Vector3(-4.6f, 0f, -6.6f));
            var go = new GameObject("NPC_MemoryStone");
            go.transform.SetParent(world, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 14f, 0f);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.4f, 0f);
            col.height = 3f;
            col.radius = 0.9f;
            Obstacles.AddCircle(pos.x, pos.z, 0.9f);
            var npc = go.AddComponent<NpcShop>();
            npc.npcId = "memory_stone";
            npc.npcName = "記憶之碑";
            npc.kind = NpcKind.Memory;
            go.AddComponent<MemoryStone>().Build();
        }

        void Build()
        {
            Color stone = new Color(0.62f, 0.64f, 0.75f), deep = new Color(0.38f, 0.40f, 0.53f), night = new Color(0.11f, 0.13f, 0.32f), off = new Color(0.40f, 0.43f, 0.62f), blue = new Color(0.62f, 0.88f, 1f);
            Material gold = DropLook.Shiny(new Color(0.96f, 0.76f, 0.34f)), sky = DropLook.Shiny(night), dim = WorldBuilder.GetMaterial(off), warm = TownLook.Glowing(transform, new Color(1f, 0.92f, 0.55f)), moon = DropLook.Shiny(new Color(0.98f, 0.88f, 0.62f));

            // 八角形的兩層底座，中間夾一條金線
            var turn = new Vector3(0f, 22.5f, 0f);
            Put(DropLook.Lathe("stone_step", 8, true, 0f, 0f, 1.28f, 0f, 1.28f, 0.13f, 1.18f, 0.22f, 0f, 0.22f), WorldBuilder.GetMaterial(deep), Vector3.zero, turn, new Vector3(1f, 1f, 0.78f));
            Put(DropLook.Lathe("stone_step2", 8, true, 0f, 0.20f, 1.04f, 0.20f, 1.04f, 0.33f, 0.95f, 0.42f, 0f, 0.42f), WorldBuilder.GetMaterial(stone), Vector3.zero, turn, new Vector3(1f, 1f, 0.72f));
            Put(DropLook.Lathe("stone_line", 8, true, 1.03f, 0.20f, 1.08f, 0.22f, 1.03f, 0.25f), gold, Vector3.zero, turn, new Vector3(1f, 1f, 0.73f));

            // 圓拱形的碑身：石頭、金框、夜空色的凹面
            Put(TownLook.Arch("stone_body", 0.74f, 0.40f, 1.78f, 0.40f, 0.10f), WorldBuilder.GetMaterial(stone), Vector3.zero);
            Put(TownLook.Arch("stone_back", 0.80f, 0.40f, 1.78f, 0.22f, 0.12f), WorldBuilder.GetMaterial(deep), Vector3.zero);
            Put(TownLook.Arch("stone_frame", 0.645f, 0.74f, 1.78f, 0.45f), gold, Vector3.zero);
            Put(TownLook.Arch("stone_night", 0.595f, 0.79f, 1.78f, 0.48f), sky, Vector3.zero);
            Put(DropLook.Plate("stone_name", 0.50f, -0.36f, 0.50f, -0.42f, 0.57f, -0.36f, 0.64f, 0.36f, 0.64f, 0.42f, 0.57f, 0.36f, 0.50f), gold, Vector3.zero);
            for (int i = 0; i < 16; i++)   // 夜空裡的小星點
            {
                float a = i * 2.4f, r = Mathf.Sqrt((i + 0.5f) / 16f);
                Put(TownLook.Star, dim, new Vector3(Mathf.Cos(a) * r * 0.50f, 1.52f + Mathf.Sin(a) * r * 0.66f, -0.236f), new Vector3(0f, 0f, i * 31f), Vector3.one * (0.016f + i % 3 * 0.006f));
            }

            // 十顆星連成一個星座；找回一段記憶就亮一顆，前後都亮時中間的線也會亮
            for (int i = 0; i < StageDatabase.Count; i++)
            {
                bool on = StageStory.HasMemory(i + 1), next = i + 1 < StageDatabase.Count && on && StageStory.HasMemory(i + 2);
                if (on) Lit++;
                Vector3 p = Spot(i);
                float size = i == StageDatabase.Count - 1 ? 0.15f : 0.105f;
                Put(TownLook.Star, on ? warm : dim, p, new Vector3(0f, 0f, i % 2 == 0 ? 8f : -8f), new Vector3(size, size, size * 0.8f) * (on ? 1f : 0.74f));
                if (on) TownLook.Halo(transform, p + Vector3.back * 0.05f, size * 5f, new Color(1f, 0.70f, 0.28f, 0.75f));
                if (i + 1 < StageDatabase.Count) TownLook.Rod(transform, p + Vector3.forward * 0.015f, Spot(i + 1) + Vector3.forward * 0.015f, next ? 0.011f : 0.006f, next ? warm : dim);
            }

            // 頂上一彎金色的月牙，托著一顆水晶
            Mesh horn = DropLook.Horn("stone_horn", 8, 0.98f, 0.115f, 0.02f, 88f);
            Put(horn, moon, new Vector3(-0.36f, 2.30f, 0f), new Vector3(0f, 0f, 46f));
            Put(horn, moon, new Vector3(0.36f, 2.30f, 0f), new Vector3(0f, 180f, 46f));
            Put(DropLook.Lathe("stone_seat", 8, true, 0f, 0f, 0.20f, 0f, 0.24f, 0.10f, 0.12f, 0.16f, 0f, 0.16f), gold, new Vector3(0f, 2.46f, 0f), turn);
            Put(TownLook.Star, gold, new Vector3(0f, 2.44f, -0.20f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.16f));
            shard = Put(DropLook.Lathe("stone_shard", 6, true, 0f, -0.50f, 0.27f, -0.12f, 0.27f, 0.14f, 0f, 0.50f), Lit > 0 ? TownLook.Glowing(transform, new Color(0.36f, 0.76f, 1f)) : dim, Vector3.zero, Vector3.zero, Vector3.one * 0.50f);

            if (Lit > 0) TownLook.Halo(shard, Vector3.zero, 2.6f, new Color(0.45f, 0.78f, 1f, 0.45f));

            // 底座兩邊的小水晶燈和星星花
            foreach (float x in new[] { -1f, 1f })
            {
                Put(DropLook.Lathe("stone_lamp", 8, true, 0f, 0f, 0.11f, 0f, 0.11f, 0.05f, 0.055f, 0.10f, 0.05f, 0.26f, 0.10f, 0.32f, 0f, 0.32f), WorldBuilder.GetMaterial(deep), new Vector3(x * 0.84f, 0.22f, -0.42f), turn);
                Put(PowerFx.GemMesh, Lit > 0 ? warm : dim, new Vector3(x * 0.84f, 0.52f, -0.42f), Vector3.zero, new Vector3(0.36f, 0.22f, 0.36f));
                TownLook.Tuft(transform, new Vector3(x * 0.60f, 0.40f, -0.36f), x < 0f ? new Color(0.66f, 0.84f, 1f) : new Color(1f, 0.88f, 0.58f), x < 0f ? 1 : 4);
            }
            TownLook.Tuft(transform, new Vector3(-1.04f, 0.06f, -0.55f), new Color(1f, 0.88f, 0.58f), 2);
            TownLook.Tuft(transform, new Vector3(1.06f, 0.06f, 0.35f), new Color(0.66f, 0.84f, 1f), 3);
            GroundRing.Create(transform, transform.position, 1.7f, Lit > 0 ? Warm : new Color(0.6f, 0.62f, 0.75f), 0.10f, 0.10f + 0.02f * Lit);
            Now = this;
            if (StageEnding.Ended) PlaceCrystal();
        }

        void OnDestroy() { if (Now == this) Now = null; }

        /// <summary>尾聲：旅人把水晶放上石碑，飄在尖頂上面發光</summary>
        public void PlaceCrystal()
        {
            if (Crystal) return;
            Crystal = true;
            Color blue = new Color(0.62f, 0.88f, 1f);
            shard.localScale = Vector3.one * 0.86f;
            var glow = new GameObject("CrystalGlow").AddComponent<ForestGlow>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 3.1f, -0.8f);
            glow.range = 9f; glow.day = 0.8f; glow.night = 2f; glow.color = blue;
            SkillFx.Sparkle(transform, blue, 0.7f, 10f, 0.3f).transform.localPosition = new Vector3(0f, 3.2f, 0f);
            SkillFx.Shockwave(transform.position, blue, 0.4f, 6f, 0.9f);
            SkillFx.Flash(shard.position, blue, 12f, 3f, 0.8f);
            GameAudio.Sfx("levelup");
        }

        /// <summary>第 i 顆星刻在哪裡：從左下往上繞，最後一顆在最上面</summary>
        static Vector3 Spot(int i)
        {
            return new Vector3(Stars[i * 2], Stars[i * 2 + 1], -0.262f);
        }
        static readonly float[] Stars = { -0.36f, 0.96f, -0.08f, 1.10f, 0.28f, 0.98f, 0.41f, 1.32f, 0.08f, 1.42f, -0.31f, 1.36f, -0.42f, 1.72f, -0.08f, 1.80f, 0.33f, 1.72f, 0.02f, 2.14f };

        Transform Put(Mesh mesh, Material mat, Vector3 pos, Vector3 rot = default(Vector3), Vector3? scale = null) { return TownLook.Put(transform, mesh, mat, pos, rot, scale ?? Vector3.one); }

        void Update()   // 最上面的水晶慢慢轉，偶爾飄出一點光
        {
            shard.localRotation = Quaternion.Euler(0f, Time.time * 50f, 0f);
            shard.localPosition = new Vector3(0f, (Crystal ? 3.20f : 2.92f) + Mathf.Sin(Time.time * 1.7f) * 0.03f, 0f);
            if (Lit == 0) return;
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 1.4f;
            SkillFx.Glow(shard.position, new Color(1f, 0.85f, 0.5f), 0.5f, 1.3f, 0.8f);
        }
    }
}
