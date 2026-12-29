using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 戰鬥手感（第 10 批）：
    /// 1. 按鍵記住：翻滾、冷卻快好時按的攻擊、技能、翻滾會記 0.35 秒，一能動就自動做，不會白按。
    /// 2. 完美閃避：快被打到的前一刻翻滾，時間變慢一下，3 秒內下一擊傷害 1.5 倍。
    /// 3. 受傷：畫面震一下、邊緣變紅、往後退一小步。
    /// </summary>
    public partial class PlayerController
    {
        // ───────────────────────── 按鍵記住 ─────────────────────────

        enum Kept { None, Attack, Dodge, Slot }
        const float KeepTime = 0.35f;
        Kept kept;
        float keptAt;
        int keptSlot;
        Vector3 keptDir;

        void Keep(Kept what, int slot, Vector3 dir)
        {
            if (!ActionMode) return;
            kept = what; keptSlot = slot; keptDir = dir; keptAt = Time.time;
        }

        /// <summary>每幀：記住的按鍵可以做了就做</summary>
        void UpdateKept()
        {
            if (kept == Kept.None) return;
            if (Time.time - keptAt > KeepTime) { kept = Kept.None; return; }
            if (Dodging || Casting || InSuper) return;
            switch (kept)
            {
                case Kept.Attack:
                    kept = Kept.None;
                    ActionAttack(false);
                    break;
                case Kept.Dodge:
                    if (dodgeCdT > 0f) return;
                    kept = Kept.None;
                    StartDodge(keptDir);
                    break;
                case Kept.Slot:
                    if (keptSlot != SlotR && skillCd[SlotSkill(keptSlot)] > 0f) return;
                    kept = Kept.None;
                    UseSlot(keptSlot, keptDir);
                    break;
            }
        }

        // ───────────────────────── 完美閃避 ─────────────────────────

        /// <summary>翻滾開始後幾秒內躲過攻擊才算完美（整段無敵是 0.28 秒）</summary>
        public const float PerfectWindow = 0.2f;
        public const float CounterMult = 1.5f, CounterTime = 3f;
        const float PerfectGap = 1f;   // 一次攻擊打好幾下，只算一次

        Vector3 dodgeFrom;
        float perfectAt = -99f, counterUntil = -99f, counterHitUntil = -99f;

        /// <summary>完美閃避了幾次（測試用）</summary>
        public int PerfectDodges { get; private set; }
        /// <summary>下一擊有加成</summary>
        public bool CounterReady { get { return Time.time < counterUntil; } }
        /// <summary>這一下就是加成的那一擊</summary>
        public bool Countering { get { return Time.time < counterHitUntil; } }

        /// <summary>攻擊落下時人在翻滾：來得及算完美閃避就回傳 true</summary>
        public bool TryPerfect()
        {
            if (!Mine || IsDead || !Dodging || dodgeT > PerfectWindow || Time.time - perfectAt < PerfectGap) return false;
            perfectAt = Time.time;
            counterUntil = Time.time + CounterTime;
            PerfectDodges++;
            AddUlt(0.05f);
            KitPerfect();      // 星魂、月影之劍的分身（PlayerKit.cs）
            HitStop.Slow(0.3f, 0.4f);
            Color c = new Color(0.45f, 0.95f, 1f);
            SkillFx.Shockwave(transform.position, c, 0.4f, 5f, 0.4f);
            SkillFx.Glow(ChestPos, c, 0.8f, 3.4f, 0.25f);
            FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, "完美閃避！", c, true);
            GameAudio.Sfx("perfect");
            return true;
        }

        /// <summary>範圍攻擊落下、人已經翻出圈外：原本站在圈裡而且是最後一刻才翻，也算完美閃避</summary>
        public void NearMiss(Vector3 center, float radius)
        {
            if (Dodging && FlatDist(dodgeFrom, center) <= radius) TryPerfect();
        }

        /// <summary>打到怪物時：有完美閃避的加成就用掉（同一刀砍到的怪都算）</summary>
        public int CounterDamage(int dmg)
        {
            if (!Countering)
            {
                if (!CounterReady) return dmg;
                counterUntil = -99f;
                counterHitUntil = Time.time + 0.06f;
                FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, "反擊！", new Color(1f, 0.85f, 0.3f), true);
                SkillFx.Shake(0.2f, 0.2f);
            }
            return Mathf.RoundToInt(dmg * (Alen && Passive(4) ? 2f : CounterMult));
        }

        /// <summary>打中的聲音：刀劍多一聲割開的聲音，爆擊、反擊比較響</summary>
        public void HitSound(Vector3 at, bool crit)
        {
            if (HitFrom.Skill) { GameAudio.SfxAt(HitFrom.Sound, at); GameAudio.SfxAt("hit", at, 0.45f); }   // 技能：照屬性（第 22 批）
            else
            {
                GameAudio.SfxAt("hit", at);
                if (!JobRanged && HasWeapon) GameAudio.SfxAt("cut", at);
            }
            if (crit || Countering) GameAudio.SfxAt("crit", at);
        }

        /// <summary>揮武器的聲音：弓和法術是短的咻聲，最後一下比較重</summary>
        void SwingSound(int step)
        {
            int end = comboJob != null ? comboJob.time.Length - 1 : 2;
            string s = SkillSound.Swing(comboJob, comboGs, step >= end);   // 每種武器自己的聲音（第 22 批）
            GameAudio.Sfx(s ?? "swing");
            if (step >= end && !JobRanged) GameAudio.Sfx("heavy", 0.6f);
        }

        // ───────────────────────── 受傷 ─────────────────────────

        float hurtAt = -99f, hurtPower, pushT = 1f, hurtShare;   // pushT：0～1，1 = 沒有在退；hurtShare：這一下扣掉多少血（0～1）
        Vector3 pushDir;
        const float PushTime = 0.28f, PushDist = 0.6f, PushHigh = 0.18f, BigHit = 0.12f;

        /// <summary>畫面邊緣有多紅（0～1）；血量低於四分之一時會一直淡淡地閃</summary>
        public float HurtEdge
        {
            get
            {
                float k = Mathf.Clamp01(1f - (Time.unscaledTime - hurtAt) / 0.5f) * hurtPower;
                if (!IsDead && stats.hp < stats.MaxHP / 4) k = Mathf.Max(k, 0.32f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f));
                return k;
            }
        }

        void HurtFeel(int dmg)
        {
            float k = Mathf.Clamp01((float)dmg / Mathf.Max(1, stats.MaxHP) * 4f);   // 一下扣掉四分之一血量 = 最大
            hurtShare = (float)dmg / Mathf.Max(1, stats.MaxHP);
            if (!Mine) { GameAudio.SfxAt("hurt", transform.position, 0.35f); return; }   // 夥伴受傷：畫面不震、不變紅（第 31 批）
            hurtAt = Time.unscaledTime;
            hurtPower = 0.45f + 0.55f * k;
            SkillFx.Shake(0.10f + 0.25f * k, 0.18f + 0.1f * k);
            GameAudio.Sfx("hurt", 0.7f + 0.3f * k);
        }

        /// <summary>
        /// 被打到（第 17 批）：身體往後折，腳站在原地，跑步、揮刀都不會中斷。
        /// 扣血超過 12% 的重擊，而且當時站著沒在做事，才會往後跳一小步（跳起來再落地，不是平移）
        /// </summary>
        public void PushedFrom(Vector3 from)
        {
            if (!ActionMode || IsDead || Dodging || InSuper) return;
            Vector3 d = Flat(transform.position - from);
            if (d.sqrMagnitude < 0.01f) d = -transform.forward;
            d.Normalize();
            bool big = hurtShare >= BigHit;
            var f = model3d != null ? model3d.GetComponent<HitFlinch>() : null;
            if (f != null) f.Hit(d, big ? 1f : 0.6f);
            if (!big || comboStep >= 0 || attackAnim > 0f || walkHold > 0f) return;
            pushDir = d;
            pushT = 0f;
        }

        void UpdatePush(float dt)
        {
            if (pushT >= 1f) return;
            if (Dodging) { pushT = 1f; return; }
            float a = 1f - pushT;
            pushT = Mathf.Min(1f, pushT + dt / PushTime);
            float b = 1f - pushT;
            bool moved = movedThisFrame;
            MoveFree(pushDir, PushDist * (a * a - b * b));
            movedThisFrame = moved;   // 不算在走路，不會播跑步動作
        }

        /// <summary>往後跳的時候離地多高（BladeCombo 的 UpdateHop 會加上去）</summary>
        float PushHop { get { return pushT >= 1f || IsDead ? 0f : 4f * PushHigh * pushT * (1f - pushT); } }
    }
}
