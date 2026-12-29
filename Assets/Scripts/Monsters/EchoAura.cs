using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 星影身上的特效（第 19 批）：腳下一圈屬性的光陣、身體周圍往上燒的氣場、繞著身體轉的結晶、武器後面拖著的光，
    /// 六個職業的顏色、數量、轉法都不一樣；霧隱行者跑的時候會留下殘影，花庭祈者頭上有光環。被打倒時一起散開。
    /// </summary>
    public class EchoAura : MonoBehaviour
    {
        Monster m;
        Color main, second;
        Transform[] orbs;
        float orbR, orbY, orbWave, spin, t, trail;
        Transform root, halo, weapon;
        Vector3 last;
        FxZone zone;
        bool gone;

        /// <summary>繞著身體轉的結晶有幾顆（測試用）</summary>
        public int Orbs { get { return orbs != null ? orbs.Length : 0; } }
        public Color Main { get { return main; } }

        public static void Attach(Monster m)
        {
            var a = m.gameObject.AddComponent<EchoAura>();
            a.m = m;
            a.Build(m.data.character);
        }

        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        void Build(string who)
        {
            int count = 3; float size = 0.34f, flame = 0.75f, h = m.Height;
            orbR = 1.05f; orbY = h * 0.45f; orbWave = 0.25f; spin = 95f;
            switch (who)
            {
                case "hero_sword": main = C(0.45f, 0.72f, 1f); second = C(1f, 0.86f, 0.45f); count = 4; size = 0.42f; break;                                   // 星光：四顆星晶
                case "hero_axe": main = C(1f, 0.38f, 0.10f); second = C(1f, 0.78f, 0.25f); count = 5; size = 0.30f; orbY = h * 0.25f; orbR = 1.2f; flame = 1f; spin = 60f; break;   // 熔岩：腳邊的火石
                case "hero_archer": main = C(0.35f, 1f, 0.55f); second = C(0.85f, 1f, 0.60f); count = 6; size = 0.22f; orbWave = 0.7f; spin = 170f; flame = 0.55f; break;            // 風：一圈快速轉的風刃
                case "hero_mage": main = C(0.62f, 0.30f, 1f); second = C(1f, 0.55f, 0.95f); count = 3; size = 0.52f; orbY = h * 0.72f; orbR = 1.15f; spin = 70f; break;              // 月蝕：三顆大紫晶
                case "hero_priest": main = C(1f, 0.62f, 0.78f); second = C(1f, 0.92f, 0.62f); count = 6; size = 0.20f; orbY = h * 0.55f; orbWave = 0.5f; spin = 55f; flame = 0.6f; break;   // 花瓣和光環
                default: main = C(0.30f, 0.78f, 1f); second = C(0.62f, 0.55f, 1f); count = 2; size = 0.36f; spin = 210f; orbWave = 0.45f; flame = 0.65f; break;                      // 霧：兩把繞得很快的影刃
            }
            root = new GameObject("EchoFx").transform;
            root.SetParent(transform, false);
            zone = FxZone.Circle(root, transform.position, 1.15f, main, second, 0f);
            zone.K = 1f; zone.Alpha(0.60f);
            PowerFx.Shroud(root, main, 0.72f, h * 0.62f, flame * 0.75f);
            var ps = SkillFx.Sparkle(root, Color.Lerp(main, second, 0.5f), 0.65f, 12f, 0.15f);
            ps.transform.localPosition = Vector3.up * h * 0.35f;

            var own = root.gameObject.AddComponent<FxOwnMat>();
            own.mat = PowerFx.Mat(3, main, PowerFx.Hot(second));
            orbs = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var o = new GameObject("Orb" + i).transform;
                o.SetParent(root, false);
                PowerFx.Add(o, PowerFx.GemMesh, own.mat, Vector3.down * size * 0.5f, Quaternion.identity, new Vector3(size * 1.2f, size, size * 1.2f));
                PowerFx.Tail(o, i % 2 == 0 ? main : second, size * 0.62f, 0.38f, 0.75f);
                orbs[i] = o;
            }
            if (who == "hero_priest")   // 頭上的光環
            {
                halo = new GameObject("EchoHalo").transform;
                halo.SetParent(root, false);
                halo.localPosition = Vector3.up * (h + 0.22f);
                var hm = halo.gameObject.AddComponent<FxOwnMat>();
                hm.mat = PowerFx.Mat(3, second, Color.white);
                PowerFx.Add(halo, DropLook.Lathe("echo_halo", 28, false, 0.46f, 0f, 0.52f, 0.035f, 0.58f, 0f, 0.52f, -0.035f, 0.46f, 0f), hm.mat, Vector3.zero, Quaternion.identity, Vector3.one);
            }
            // 武器：尖端拖著光，刀身附近冒亮點
            float len = CharacterModels.WeaponLength(m.data.weapon);
            foreach (var r in m.Visual.GetComponentsInChildren<MeshRenderer>()) { var w = r.transform; while (w != null && w.parent != null && !w.parent.name.EndsWith("Hand")) w = w.parent; if (w != null && w.parent != null) { weapon = w; break; } }   // 掛在手上的那一把
            if (weapon != null)
            {
                var tip = new GameObject("EchoTip").transform;
                tip.SetParent(root, false);
                PowerFx.Tail(tip, main, 0.34f, 0.16f, 0.7f);
                var follow = tip.gameObject.AddComponent<EchoTip>();
                follow.weapon = weapon; follow.along = len * 0.8f;
                var s = SkillFx.Sparkle(tip, second, 0.2f, 9f, 0.10f);
                s.transform.localPosition = Vector3.zero;
            }
            last = transform.position;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (gone) return;
            if (m == null || m.IsDead) { Scatter(); return; }
            float dt = Time.deltaTime;
            t += dt;
            for (int i = 0; i < orbs.Length; i++)
            {
                float a = (t * spin + i * 360f / orbs.Length) * Mathf.Deg2Rad;
                orbs[i].localPosition = new Vector3(Mathf.Cos(a) * orbR, orbY + Mathf.Sin(t * 2.3f + i * 2.1f) * orbWave, Mathf.Sin(a) * orbR);
                orbs[i].localRotation = Quaternion.Euler(18f, -a * Mathf.Rad2Deg, t * 60f + i * 50f);
            }
            if (halo != null) { halo.localPosition = Vector3.up * (m.Height + 0.22f + Mathf.Sin(t * 2f) * 0.04f); halo.localRotation = Quaternion.Euler(8f, t * 50f, 0f); }
            if (m.data.character == "hero_thief" && (trail -= dt) <= 0f)   // 跑過的地方留下一團霧
            {
                trail = 0.09f;
                if ((transform.position - last).sqrMagnitude > 0.02f) SkillFx.Glow(last + Vector3.up * m.Height * 0.45f, main, 1.5f, 0.5f, 0.4f);
                last = transform.position;
            }
        }

        /// <summary>被打倒：結晶往外飛散，光慢慢暗掉</summary>
        void Scatter()
        {
            gone = true;
            Vector3 c = transform.position + Vector3.up * m.Height * 0.45f;
            foreach (var o in orbs) SkillFx.Trail(o.position, c + (o.position - c).normalized * 3.2f + Vector3.up * 1.2f, 0.5f, main, 0.4f, 3f);
            SkillFx.Burst(c, second, 22, 3.6f, 0.2f, 0.9f, -0.5f);
            SkillFx.Shockwave(transform.position, main, 0.3f, 2.6f, 0.5f);
            Destroy(root.gameObject);
        }
    }

    /// <summary>跟著武器的尖端（等手的姿勢都擺好再對位置）</summary>
    [DefaultExecutionOrder(200)]
    public class EchoTip : MonoBehaviour
    {
        public Transform weapon;
        public float along;
        void LateUpdate() { if (weapon != null) transform.position = weapon.position + weapon.up * along; }
    }
}
