using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 終極裝備的光暈（第 4 批）：身上有終極武器、衣服或鞋子時，人物周圍一直冒金色光點、胸口有一圈一明一暗的暖光；
    /// 拿終極武器時，武器附近也冒光點。掛在玩家底下跟著走；都沒有了就自己刪掉。
    /// </summary>
    public class UltimateAura : MonoBehaviour
    {
        ParticleSystem bodyFx, weaponFx;
        Light glow;
        Transform weapon;
        float weaponLen;

        /// <summary>依目前的裝備開關光暈：body = 身上有終極裝備；weapon = 終極武器的模型（不是終極武器就給 null）</summary>
        public static void Set(Transform owner, bool body, Transform weapon, float weaponLen)
        {
            var a = owner.GetComponentInChildren<UltimateAura>();
            if (!body && weapon == null)
            {
                if (a != null) Destroy(a.gameObject);
                return;
            }
            if (a == null)
            {
                var go = new GameObject("UltimateAura");
                go.transform.SetParent(owner, false);
                a = go.AddComponent<UltimateAura>();
            }
            a.Apply(body, weapon, weaponLen);
        }

        /// <summary>現在有沒有光暈（測試用）</summary>
        public static bool BodyOn(Transform owner) { var a = owner.GetComponentInChildren<UltimateAura>(); return a != null && a.bodyFx != null; }
        public static bool WeaponOn(Transform owner) { var a = owner.GetComponentInChildren<UltimateAura>(); return a != null && a.weaponFx != null && a.weapon != null; }

        void Apply(bool body, Transform w, float len)
        {
            if (body && bodyFx == null)
            {
                bodyFx = SkillFx.Sparkle(transform, OutfitLook.Gold, 0.75f, 12f, 0.16f);
                bodyFx.transform.localPosition = new Vector3(0f, CharacterModels.Height * 0.45f, 0f);
                glow = new GameObject("AuraLight").AddComponent<Light>();
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = new Vector3(0f, CharacterModels.Height * 0.5f, 0f);
                glow.type = LightType.Point;
                glow.color = OutfitLook.Gold;
                glow.range = 4f;
                glow.intensity = 1.2f;
                glow.shadows = LightShadows.None;
            }
            else if (!body && bodyFx != null)
            {
                Destroy(bodyFx.gameObject); bodyFx = null;
                if (glow != null) { Destroy(glow.gameObject); glow = null; }
            }
            weapon = w;
            weaponLen = len;
            if (w != null && weaponFx == null) weaponFx = SkillFx.Sparkle(transform, OutfitLook.Gold, Mathf.Max(0.15f, len * 0.22f), 16f, 0.09f);
            else if (w == null && weaponFx != null) { Destroy(weaponFx.gameObject); weaponFx = null; }
            LateUpdate();
        }

        void LateUpdate()
        {
            // 武器的光點跟著武器（模型的原點在握把底端，+y = 劍身方向），放在劍身中間偏上
            if (weaponFx != null && weapon != null) weaponFx.transform.position = weapon.position + weapon.up * (weaponLen * 0.6f);
            if (glow != null) glow.intensity = 1.0f + 0.3f * Mathf.Sin(Time.time * 3f);
        }
    }
}
