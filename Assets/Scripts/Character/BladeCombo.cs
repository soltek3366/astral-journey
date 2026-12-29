using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 普通攻擊的揮砍（第 16 批）：一刀接一刀，上一刀收在哪一邊，下一刀就從那一邊出去，中間不回到站姿。
    /// 連續按著打是 6 刀一輪：右橫斬 → 左反手 → 迴旋斬，接高位橫掃 → 上挑 → 跳起來劈下。
    /// 每一刀：順著上一刀的勢子舉劍 → 一瞬間揮過去 → 慢慢收，刀光照著劍真正走過的路線畫。
    /// 傷害、範圍、每一刀幾秒、第幾秒打中都跟原本一樣（PlayerAction.cs、JobDatabase.cs）。
    /// </summary>
    public partial class PlayerController
    {
        static readonly string[][] Flow = { new[] { "slash", "heavy", "spin" }, new[] { "gs_sweep", "gs_rise", "gs_slam" } };
        static readonly string[] FlowFast = { "slash", "heavy", "slash2", "spin" };   // 刺客 4 刀

        int flowRound;          // 現在是第幾輪（0、1 輪流）
        string cut;             // 這一刀的動作；null = 照原本的方式播（空手、弓、法杖）
        float cutAt, cutSwing;  // 第幾秒開始揮、揮幾秒
        bool cutDrawn, cutHeavy;
        float hopNow;

        /// <summary>正在揮哪一刀（測試用）；沒有在揮是 null</summary>
        public string CutKind { get { return comboStep >= 0 ? cut : null; } }

        /// <summary>連段的第 step 刀用哪個動作</summary>
        string FlowKind(int step)
        {
            if (!HasWeapon || JobRanged || anim3d == null || !CharacterModels.Swings(inventory.weaponId)) return null;
            string k;
            if (comboJob != null) k = comboJob.kind.Length == FlowFast.Length ? FlowFast[step] : comboJob.kind[step];
            else k = step == 3 ? (comboGs ? "gs_slam" : "heavy") : Flow[flowRound][step];   // 3 = 重斬
            if (SwordCuts.Has(k) && anim3d.Has(k)) return k;
            k = step % 2 == 1 && anim3d.Has("heavy") ? "heavy" : "slash";   // 這個人物沒有那個動作：左右輪流揮
            return anim3d.Has(k) ? k : null;
        }

        /// <summary>開始一刀（StartComboStep 最後呼叫）</summary>
        void BeginCut(int step)
        {
            cut = FlowKind(step);
            cutDrawn = false;
            if (cut == null) return;
            float hit = ComboHitTime(step), total = ComboTotal(step);
            cutHeavy = step >= (comboJob != null ? comboJob.time.Length - 1 : 2);
            cutSwing = Mathf.Min(cut == "spin" ? 0.20f : cutHeavy ? 0.13f : 0.11f, hit * 0.8f);
            cutAt = Mathf.Max(0.03f, hit - cutSwing * 0.7f);   // 揮到七成（劍最快、正好在前面）的那一刻打中
            atkKind = cut;
            customAttackStarted = true;
            SwordCuts.PlayFlow(anim3d, cut, cutAt, cutSwing, total + 0.06f);
            PinHips(total + 0.25f);   // 動作本身不要把人帶走，往前踏步由程式算
        }

        /// <summary>揮出去的那一刻畫刀光（每幀呼叫）</summary>
        void UpdateCut()
        {
            if (cut == null || cutDrawn || comboT < cutAt) return;
            cutDrawn = true;
            FxBladeSwing.Spawn(transform, cut, Mathf.Max(1.6f, CharacterModels.WeaponLength(inventory.weaponId)), CutTone, 0f, cutSwing, cutHeavy ? 0.40f : 0.32f, cutHeavy ? 1.35f : 1.15f);
        }

        /// <summary>普通的刀光是淡藍色，最後一刀和重斬是金色；其他職業用職業的顏色</summary>
        BladeTone CutTone
        {
            get
            {
                BladeTone own;
                if (comboJob == null && Kit != null && WeaponFx.Tone(inventory.weaponId, out own)) return own;      // 專屬武器的刀光用武器自己的顏色（第 33 批）
                if (comboJob == null) return cutHeavy ? BladeTone.Gold : BladeTone.Azure;
                return BladeTone.From(comboJob.color);
            }
        }

        /// <summary>砍中第一隻時，牠身上閃一道跟劍同方向的斬痕</summary>
        void CutMark(Vector3 at, float size)
        {
            if (cut == null) return;
            float len = (cutHeavy ? 3.4f : 2.4f) + size * 0.5f;
            FxBladeArc.Spawn(at, SwordCuts.ScreenDeg(cut, transform.rotation), len, len * 0.36f, len * 0.10f * (Random.value < 0.5f ? 1f : -1f), CutTone, cutHeavy ? 0.30f : 0.22f);
        }

        /// <summary>跳起來劈下：人離地一下，劍劈到底時剛好落地</summary>
        float dashHop;      // 衝過去砍的時候跳多高
        void UpdateHop()
        {
            float hop = 0f;
            if (comboStep == 2 && cut == "gs_slam") hop = Mathf.Sin(Mathf.Clamp01(comboT / (cutAt + cutSwing * 0.8f)) * Mathf.PI) * 0.7f;
            else if (comboStep >= 0 && dashHop > 0f) hop = Mathf.Sin(Mathf.Clamp01(comboT / Mathf.Max(0.05f, ComboHitTime(comboStep))) * Mathf.PI) * dashHop;
            hop += PushHop;   // 被重擊往後跳（PlayerFeel.cs）
            if (hop == hopNow || model3d == null) return;
            model3d.localPosition += Vector3.up * (hop - hopNow);
            hopNow = hop;
        }
    }
}
