using UnityEngine;

namespace AstralJourney
{
    /// <summary>怪物外型：外部圖片 → Meshy 3D 模型 → 程式畫的紙片，依序找。</summary>
    public static class MonsterVisuals
    {
        public static Transform Build(MonsterData d, Transform parent)
        {
            // 外部素材優先：Art/Monsters/<怪物 id>（例如 puru、meadow_rabbit、wolf）
            var set = ArtLibrary.Load("Monsters", d.id);
            if (set != null)
            {
                Transform v;
                DirectionalSprite.Create(parent, set, out v);
                BlobShadow.Attach(parent, d.scale * 1.2f);
                return v;
            }

            // Meshy AI 的 3D 怪物（Resources/Meshy/mon_<怪物 id>），沒有才用程式畫的紙片
            var model = MonsterModels.Build(d, parent);
            if (model != null) return model;

            Transform visual, flip;
            Billboard.Create(parent, SpriteFactory.Monster(d), out visual, out flip);
            float shadow = d.scale * (d.model == MonsterModel.Wolf ? 1.5f : d.model == MonsterModel.Larva ? 1.3f : 1.1f);
            BlobShadow.Attach(parent, shadow);
            return visual;
        }
    }
}
