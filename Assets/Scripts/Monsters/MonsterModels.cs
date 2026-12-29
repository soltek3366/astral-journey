using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// Meshy AI 做的 3D 怪物（Assets/Resources/Meshy/mon_怪物id/）。
    /// 外面包一層 Visual（Monster 會改它的位置、縮放做彈跳和死亡壓扁），裡面是等比例縮放好的模型。
    /// 模型有動畫片段（綁了骨架）就掛 MonsterAnim 播動畫。找不到模型回傳 null。
    /// </summary>
    public static class MonsterModels
    {
        /// <summary>每種怪物的高度（乘上怪物的 scale）與正面修正角度</summary>
        static readonly Dictionary<string, Vector2> Sizes = new Dictionary<string, Vector2>
        {
            // 配合 3D 人物（2.75 公尺）放大，讓大小跟玩家相稱
            { "puru",      new Vector2(1.33f, 0f) },   // × 0.9 = 1.2 公尺
            { "orange_puru",       new Vector2(1.33f, 0f) },   // × 0.9 = 1.2
            { "angel_puru",    new Vector2(1.45f, 0f) },   // × 2   = 2.9（首領）
            { "meadow_rabbit",     new Vector2(1.62f, 0f) },   // × 0.8 = 1.3（含耳朵）
            { "green_worm",       new Vector2(1.19f, 0f) },   // × 0.8 = 0.95
            { "big_fly",    new Vector2(1.43f, 0f) },   // × 0.7 = 1.0
            { "boar_cub", new Vector2(1.56f, 0f) },   // × 0.9 = 1.4
            { "grasshopper",      new Vector2(1.6f,  0f) },   // × 1   = 1.6
            { "wolf",        new Vector2(1.55f, 0f) },   // × 1.1 = 1.7
            { "pudding",       new Vector2(1.28f, 0f) },   // × 0.86 = 1.1（第 24 批）
            { "shroom_puru",   new Vector2(1.62f, 0f) },   // × 0.9 = 1.45
            { "flower_rabbit", new Vector2(1.72f, 0f) },   // × 0.92 = 1.6（含耳朵）
            { "rock_boar",     new Vector2(1.70f, 0f) },   // × 1.05 = 1.8（含背上的石頭）
        };

        /// <summary>3D 模型的實際高度（公尺）；這隻怪物沒有 3D 模型時回傳 0</summary>
        public static float HeightOf(MonsterData d)
        {
            if (d.character != null) return CharacterModels.Height * d.scale;
            if (d.look == "egg") return 1.5f * d.scale;
            Vector2 sz;
            if (!Sizes.TryGetValue(d.look ?? d.id, out sz) || !MeshyProps.Has("mon_" + (d.look ?? d.id))) return 0f;
            return sz.x * d.scale;
        }

        /// <summary>模型的名稱（查 GroundTable 用）</summary>
        public static string NameOf(MonsterData d) { return d.character ?? "mon_" + (d.look ?? d.id); }

        public static Transform Build(MonsterData d, Transform parent)
        {
            if (d.character != null)   // 電腦訓練家、人形怪物
            {
                var man = CharacterModels.Spawn(d.character, parent, CharacterModels.Height * d.scale);
                if (man == null) return null;
                if (d.tint != Color.white) foreach (var r in man.GetComponentsInChildren<Renderer>()) r.material.color *= d.tint;
                CharacterModels.AttachWeapon(man, d.weapon);
                return man;
            }
            if (d.id == "nox_dragon") return NoxDragonRig.Build(parent, parent.position).transform;   // 諾克斯的第二型態（第 21 批）
            if (d.look == "egg")   // 蟲卵：一顆大蛋加幾個斑點
            {
                var egg = new GameObject("Visual").transform;
                egg.SetParent(parent, false);
                WorldBuilder.Part(PrimitiveType.Sphere, egg, new Vector3(0f, 0.72f, 0f) * d.scale, new Vector3(1.15f, 1.5f, 1.15f) * d.scale, d.color);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad, y = 0.55f + (i % 3) * 0.25f;
                    WorldBuilder.Part(PrimitiveType.Sphere, egg, new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f) * d.scale, Vector3.one * 0.22f * d.scale, new Color(0.55f, 0.35f, 0.70f));
                }
                return egg;
            }
            string name = "mon_" + (d.look ?? d.id);
            if (!MeshyProps.Has(name)) return null;

            Vector2 sz;
            if (!Sizes.TryGetValue(d.look ?? d.id, out sz)) sz = new Vector2(1f, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(parent, false);
            var go = MeshyProps.Spawn(name, visual, parent.position, 0f, new Vector3(0f, sz.x * d.scale, 0f), false);
            if (go == null) { Object.Destroy(visual.gameObject); return null; }
            if (d.tint != Color.white) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.material.color *= d.tint;
            go.transform.localPosition = Vector3.zero;                         // Spawn 設的是世界座標，改回貼著怪物腳下
            go.transform.localRotation = Quaternion.Euler(0f, sz.y, 0f);       // 跟著怪物本體轉向

            var clips = Resources.LoadAll<AnimationClip>("Meshy/" + name + "/" + name);
            var animator = go.GetComponentInChildren<Animator>();
            // Meshy 模型匯入時沒有 Animator（匯入設定是「沒有 Avatar」），自己加在模型最外層，動畫才播得出來
            if (animator == null && clips.Length > 0 && go.transform.childCount > 0)
                animator = go.transform.GetChild(0).gameObject.AddComponent<Animator>();
            if (clips.Length > 0 && animator != null)
            {
                visual.gameObject.AddComponent<MonsterAnim>().Setup(animator, clips);
                FootPlant.Attach(go.transform, name, sz.x * d.scale);
            }
            else SoftRig.Build(d.look ?? d.id, visual, go.transform, sz.x * d.scale);   // 本來沒有骨架的：裝上軟骨頭（第 16 批）
            return visual;
        }
    }
}
