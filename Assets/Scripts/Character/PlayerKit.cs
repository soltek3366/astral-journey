using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 新故事裡每個人自己的能力（第 33 批）：艾倫的星魂和覺醒、莉雅的星辰循環（按 C），護盾、一直有效的被動，
    /// 以及新的招式：疾風斬、旋風劍舞、星魂護盾、終焉星爆、時間緩速、生命復甦、星辰祈願。技能表在 HeroKits.cs。
    /// </summary>
    public partial class PlayerController
    {
        HeroKit kitNow; string kitFor; bool kitStory;
        /// <summary>這個人的技能表；舊版十關、還沒有技能表的夥伴是 null</summary>
        public HeroKit Kit
        {
            get
            {
                if (kitStory != StoryMode.On || kitFor != memberId || kitNow == null) { kitStory = StoryMode.On; kitFor = memberId; kitNow = HeroKits.Of(memberId); }
                return kitNow;
            }
        }
        bool Alen { get { return memberId == null && Kit != null; } }
        bool Liya { get { return memberId == "liya" && Kit != null; } }

        /// <summary>第 k 個被動的等級到了沒</summary>
        public bool Passive(int k) { return Kit != null && stats.baseLevel >= Kit.passives[k].level; }
        bool Holds(string weapon) { return inventory.weaponId == weapon; }

        // ───────────────────────── 星魂、覺醒（艾倫） ─────────────────────────

        public const float SoulMax = 100f, AwakeTime = 15f, StarGap = 1.2f;
        /// <summary>星魂有多少（0～100）；換地圖不會歸零</summary>
        public static float Soul;
        float awakeT, starCd;
        FxAwake awakeFx;
        /// <summary>覺醒還剩幾秒</summary>
        public float AwakeLeft { get { return Mathf.Max(0f, awakeT); } }
        /// <summary>現在是黑星（莉雅）</summary>
        public bool DarkStar { get; private set; }

        /// <summary>專屬能力能不能用了：艾倫要等手上出現印記以後，莉雅一開始就會</summary>
        public bool PowerKnown { get { return Liya || (Alen && StoryMode.Now >= StoryMode.Step.Road); } }
        /// <summary>畫面上要不要畫星魂：會用星魂護盾、或是能覺醒以後</summary>
        public bool SoulShown { get { return Alen && (PowerKnown || skillLevels[(int)SkillId.StarShield] > 0); } }

        void GainSoul(float v)
        {
            if (!SoulShown || awakeT > 0f) return;
            if (Passive(3)) v *= 1.3f;
            float old = Soul;
            Soul = Mathf.Min(SoulMax, Soul + v);
            if (old < SoulMax && Soul >= SoulMax && PowerKnown && Mine) { GameAudio.Sfx("ready"); FloatingText.Spawn(HeadPos + Vector3.up * 0.4f, "星魂滿了", KitFx.Soul, true); }
        }

        /// <summary>按 C：艾倫覺醒、莉雅換星</summary>
        public void UsePower()
        {
            if (!PowerKnown || IsDead || InSuper || StoryMode.Sheathed()) return;
            if (Liya) { SwitchStar(); return; }
            if (awakeT > 0f) return;
            if (Soul < SoulMax) { FloatingText.Spawn(HeadPos, "星魂 " + Mathf.FloorToInt(Soul) + "%", KitFx.Soul); return; }
            Soul = 0f;
            awakeT = AwakeTime;
            KitFx.AwakeBurst(transform.position);
            if (Mine) HitStop.Slow(0.3f, 0.35f);
            if (awakeFx != null) awakeFx.End();
            awakeFx = FxAwake.Spawn(this);
            GameAudio.Sfx("sk_awake");
            FloatingText.Spawn(HeadPos + Vector3.up * 0.4f, "星魂覺醒！", KitFx.Soul, true);
            foreach (var m in MonstersNear(transform.position, 4f)) m.Knockback(Flat(m.transform.position - transform.position), 1.2f, true);
        }

        /// <summary>覺醒的時候，每一劍都多飛出一道（星界聖劍兩道）星光劍氣</summary>
        void StarWaves()
        {
            if (awakeT <= 0f || !Alen) return;
            int n = Holds("al_sword_5") ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                float yaw = n == 1 ? 0f : k == 0 ? -9f : 9f;
                Vector3 d = Quaternion.Euler(0f, yaw, 0f) * transform.forward, o = transform.position;
                const float len = 7.5f, fly = 0.30f;
                KitFx.StarWave(o + Vector3.up * 1.1f + d * 0.8f, d, len, fly, cut == "heavy" || cut == "slash2" ? 35f : -35f);
                foreach (var m in MonstersInLine(o, d, len, 0.9f))
                {
                    var mm = m;
                    SpellVfx.After(fly * Mathf.Clamp01(Vector3.Dot(Flat(m.transform.position - o), d) / len), () =>
                    {
                        if (this == null || mm == null || mm.IsDead) return;
                        HitFrom.Basic = true;
                        SwordHit(mm, 0.6f, d, 0.2f, false, Element.Light);
                        HitFrom.Basic = false;
                    });
                }
            }
        }

        // ───────────────────────── 星辰循環（莉雅） ─────────────────────────

        bool starFresh;          // 剛換過星，還沒放招
        float starBoost = 1f;    // 這一招的加成（星辰共鳴）

        void SwitchStar()
        {
            if (starCd > 0f) return;
            starCd = StarGap;
            DarkStar = !DarkStar;
            starFresh = true;
            KitFx.StarTurn(transform, DarkStar);
            GameAudio.Sfx(DarkStar ? "sk_star_b" : "sk_star_w", Mine ? 1f : 0.35f);
            FloatingText.Spawn(HeadPos + Vector3.up * 0.3f, DarkStar ? "黑星" : "白星", DarkStar ? KitFx.Dark : PaleStar);
        }

        /// <summary>開始放第 i 招（UseSkill 呼叫）</summary>
        void KitBegin(int i)
        {
            if (!Liya) return;
            starBoost = starFresh && Passive(2) ? 1.2f : 1f;
            bool twin = starFresh && Holds("li_staff_5");
            starFresh = false;
            if (!twin) return;
            bool heals = Heals(i);
            SpellVfx.After(0.4f, () =>
            {
                if (this == null || IsDead) return;
                if (!heals) { Mend(Party.Weakest(this, 14f), Mathf.RoundToInt(stats.MaxHP * 0.12f)); return; }
                var near = MonstersNear(transform.position, 9f);
                for (int k = 0; k < near.Count && k < 3; k++) { var m = near[k]; KitMissile.Spawn(ChestPos, m, 0.35f, k * 0.08f, KitFx.Dark, 0.4f, () => Combat.PlayerMagicHitMonster(this, m, 1.5f, Element.Light)); }
            });
        }

        /// <summary>神聖淨化：解除夥伴身上的異常，回復 8% HP</summary>
        public void Cleanse(float reach)
        {
            foreach (var p in Members)
            {
                if (p == null || p.IsDead || FlatDist(p.transform.position, transform.position) > reach) continue;
                p.slowT = 0f;
                Mend(p, Mathf.RoundToInt(p.stats.MaxHP * 0.08f));
                SkillFx.Burst(p.transform.position + Vector3.up * 0.3f, new Color(0.70f, 0.92f, 1f), 14, 2.6f, 0.13f, 0.9f, -0.5f, true);
            }
        }

        static bool Heals(int i) { switch ((SkillId)i) { case SkillId.Heal: case SkillId.GuardLight: case SkillId.Sanctuary: case SkillId.Revive: case SkillId.StarPrayer: return true; } return false; }

        /// <summary>治療的加成：治療精通、白星、星辰共鳴</summary>
        float MendPower { get { return !Liya ? 1f : (Passive(0) ? 1.2f : 1f) * (DarkStar ? 1f : 1.25f) * starBoost; } }

        float mendT; int mendBit;      // 永恆之杖：慢慢回復
        /// <summary>治療 who；永恆之杖會再慢慢回復 5 秒</summary>
        void Mend(PlayerController who, int amount)
        {
            if (who == null || who.IsDead) return;
            int v = Mathf.Max(1, Mathf.RoundToInt(amount * MendPower));
            who.HealHp(v);
            if (Holds("li_staff_4")) { who.mendT = 5f; who.mendBit = Mathf.Max(1, Mathf.RoundToInt(v * 0.08f)); }
        }

        // ───────────────────────── 護盾 ─────────────────────────

        float shieldT, shieldLit; int shieldHp, shieldMax;
        Transform shieldFx;
        /// <summary>胸口的位置（特效從這裡飛出去）</summary>
        public Vector3 ChestAt { get { return ChestPos; } }
        /// <summary>護盾還能擋多少（跟最大 HP 比，0～1）</summary>
        public float ShieldPart { get { return shieldT > 0f ? shieldHp / (float)Mathf.Max(1, stats.MaxHP) : 0f; } }

        void GiveShield(int hp, float time, Color col)
        {
            if (hp < shieldHp && shieldT > 0f) { shieldT = Mathf.Max(shieldT, time); return; }
            DropShield(false);
            shieldHp = shieldMax = hp; shieldT = time; shieldLit = 1.6f;
            shieldFx = PowerFx.Shield(transform, col, 1.25f, Vector3.up * 1.0f);
            KitFx.ShieldOn(transform.position, col);
        }
        [System.NonSerialized] public WeaponFx weaponFx;      // 專屬武器一直纏著的特效
        /// <summary>正在揮劍、詠唱、放大招：武器的特效變強</summary>
        public bool Swinging { get { return comboStep >= 0 || Casting || InSuper || awakeT > 0f; } }
        public void DropShieldForTest() { DropShield(false); }

        void DropShield(bool broken)
        {
            if (shieldFx != null)
            {
                if (broken) { KitFx.ShieldBreak(transform.position + Vector3.up); GameAudio.SfxAt("sk_shieldbreak", transform.position); }
                Destroy(shieldFx.gameObject);
            }
            shieldFx = null; shieldT = 0f; shieldHp = 0;
        }

        /// <summary>護盾先擋：回傳還會扣多少血</summary>
        int Absorb(int dmg)
        {
            if (shieldT <= 0f || shieldHp <= 0) return dmg;
            int eat = Mathf.Min(dmg, shieldHp);
            shieldHp -= eat;
            FloatingText.Spawn(HeadPos, "擋下 " + eat, KitFx.Soul);
            KitFx.ShieldHit(transform.position + Vector3.up); shieldLit = Mathf.Max(shieldLit, 0.9f);
            if (shieldHp <= 0) DropShield(true);
            return dmg - eat;
        }

        // ───────────────────────── 每幀、打中、被動 ─────────────────────────

        float enchantT, guardAt = -99f, watchT;
        ParticleSystem enchantFx;
        bool finisher = true, sunder;      // 重擊是連打的第四下（不是破甲重擊）；這一下會破甲

        /// <summary>普通攻擊快多少：武器的攻速、覺醒</summary>
        public float AtkSpeed { get { return Kit == null ? 1f : 1f + (stats.equipAspd + (awakeT > 0f ? 25 : 0)) / 100f; } }
        /// <summary>重擊的倍率：連打的第四下固定 2.2 倍，破甲重擊看技能等級</summary>
        float HeavyMult { get { return Kit == null ? 1f + 0.3f * heavyLv : finisher ? 2.2f : HeroKits.Mult((int)SkillId.HeavySlash, heavyLv); } }
        float KitAtk { get { return Alen && Passive(0) ? 1.08f : 1f; } }
        int KitCdr { get { return Liya && Passive(1) ? 8 : 0; } }
        int KitCast { get { return Liya && Passive(4) ? 20 : 0; } }

        void KitTick(float dt)
        {
            stats.kitCrit = Alen && Passive(2) ? 8 : 0;
            if (IsDead || Kit == null)
            {
                if (awakeT > 0f || shieldT > 0f || enchantT > 0f) KitOff();
                return;
            }
            starCd -= dt;
            if (awakeT > 0f && (awakeT -= dt) <= 0f) { if (awakeFx != null) awakeFx.End(); awakeFx = null; }
            if (shieldT > 0f && (shieldT -= dt) <= 0f) DropShield(false);
            else if (shieldFx != null)      // 平常淡淡的，才看得到人；剛張開、被打中、快消失的時候才亮
            {
                shieldLit = Mathf.Max(0f, shieldLit - dt * 1.6f);
                var mat = shieldFx.GetComponent<FxOwnMat>().mat; var v = mat.GetVector("_State");
                v.x = Mathf.Max(0.16f, Mathf.Clamp01(shieldLit), shieldT < 2f ? 0.22f + 0.18f * Mathf.Sin(shieldT * 14f) : 0f); mat.SetVector("_State", v);
            }
            if (enchantT > 0f && (enchantT -= dt) <= 0f) StopEnchant();
            if (mendT > 0f) { float was = mendT; mendT -= dt; if (Mathf.Ceil(was) != Mathf.Ceil(mendT)) HealHp(mendBit); }
            if (!Liya || !Passive(5)) return;
            watchT -= dt;
            if (watchT > 0f) return;
            watchT = 0.4f;
            foreach (var p in Members)      // 生命守護
            {
                if (p == null || p.IsDead || Party.Ratio(p) >= 0.3f || Time.time - p.guardAt < 60f || FlatDist(p.transform.position, transform.position) > 16f) continue;
                p.guardAt = Time.time;
                Mend(p, Mathf.RoundToInt(p.stats.MaxHP * 0.2f));
                SkillFx.Heal(p.transform.position);
            }
        }

        void KitOff()
        {
            awakeT = mendT = 0f;
            if (awakeFx != null) awakeFx.End();
            awakeFx = null;
            DropShield(false);
            StopEnchant();
        }

        /// <summary>打到敵人之前：專屬能力、被動的加成</summary>
        public int KitDamage(Monster m, int dmg)
        {
            if (Kit == null) return dmg;
            float k = 1f;
            if (Alen)
            {
                if (awakeT > 0f && !HitFrom.Basic) k *= 1.3f;
                if (Passive(1) && Mine && HitCount >= 10 && Time.unscaledTime - HitAt <= HitKeep) k *= 1.1f;
                if (Passive(5) && stats.hp < stats.MaxHP * 0.3f) k *= 1.25f;
            }
            else if (Liya) k *= (DarkStar ? 1.25f : 1f) * (HitFrom.Basic ? 1f : starBoost);
            return Mathf.Max(1, Mathf.RoundToInt(dmg * k));
        }

        /// <summary>打到敵人之後：星魂、熟練、燃燒、破甲</summary>
        public void KitHit(Monster m)
        {
            if (Kit == null) return;
            HeroWeapons.Hit(this);
            if (weaponFx != null) weaponFx.Struck(m);
            if (Alen)
            {
                GainSoul((HitFrom.Basic ? 3f : 1.5f) + (Holds("al_sword_5") ? 2f : 0f));
                if (m == null || m.IsDead) return;
                if (HitFrom.Basic && (enchantT > 0f || Holds("al_sword_3"))) MonsterStatus.On(m).Burn(this, Mathf.Max(1, Mathf.RoundToInt(stats.Atk * (enchantT > 0f ? 0.16f : 0.08f))), 3f);
                if (sunder) MonsterStatus.On(m).Sunder(0.3f, 8f);
            }
            else if (Liya && DarkStar && !HitFrom.Basic && m != null && !m.IsDead) MonsterStatus.On(m).Sunder(0.15f, 5f);
        }

        /// <summary>完美閃避：多得到星魂；月影之劍會有分身還擊</summary>
        void KitPerfect()
        {
            if (!Alen) return;
            GainSoul(15f);
            var m = NearestMonster(5f);
            if (Holds("al_sword_4") && m != null) StartCoroutine(ShadowCounter(m));
        }

        IEnumerator ShadowCounter(Monster m)
        {
            Vector3 at = Flat(m.transform.position), side = Quaternion.Euler(0f, 70f, 0f) * Flat(transform.position - at).normalized;
            if (side.sqrMagnitude < 0.1f) side = Vector3.right;
            Vector3 p = SafeSpot(at + side * (1.4f + m.data.scale * 0.4f));
            SwordArtsFx.CloneIn(p);
            var c = MakeClone(p, at - p);
            if (c != null) c.Cut("slash2", 0.12f, 0.10f, 0.25f, BladeTone.Moon, 1.3f, 0.36f);
            yield return new WaitForSeconds(0.18f);
            if (m != null && !m.IsDead) { SwordArtsFx.CutHit(BodyPos(m), 30f, 1.2f, BladeTone.Moon, true); SwordHit(m, 1.8f, -side, 0.8f, true); }
            yield return new WaitForSeconds(0.3f);
            if (c != null) c.Vanish();
        }

        // ───────────────────────── 新的招式 ─────────────────────────

        /// <summary>烈焰附魔：time 秒內普通攻擊帶火</summary>
        void Enchant(float time)
        {
            StopEnchant();
            enchantT = time;
            enchantFx = SkillFx.Sparkle(sword3d != null ? sword3d : transform, new Color(1f, 0.48f, 0.14f), 0.5f, 26f, 0.22f);
        }

        void StopEnchant()
        {
            enchantT = 0f;
            if (enchantFx != null) Destroy(enchantFx.gameObject);
            enchantFx = null;
        }

        /// <summary>倒下的夥伴裡最近的一個（reach 公尺內）</summary>
        PlayerController Fallen(float reach)
        {
            PlayerController best = null; float near = reach;
            foreach (var p in Members)
            {
                if (p == null || !p.IsDead) continue;
                float d = FlatDist(p.transform.position, transform.position);
                if (d <= near) { near = d; best = p; }
            }
            return best;
        }

        /// <summary>新故事專用的招式；不是這幾招回傳 false，照原本的放</summary>
        bool UseKitSkill(int i, int lv, float mult, Vector3 dir, SkillInfo info)
        {
            Vector3 o = transform.position;
            switch ((SkillId)i)
            {
                case SkillId.GaleSlash: StartCoroutine(Gale(dir, info.reach, info.radius, mult)); return true;
                case SkillId.BladeDance: StartCoroutine(BladeSpin(mult, info.radius)); return true;
                case SkillId.StarBurst: StartCoroutine(StarBurst(lv, mult, info.radius)); return true;
                case SkillId.StarShield:
                {
                    atkKind = "heavy"; attackAnim = 0.4f;
                    float pay = Mathf.Min(30f, Soul);
                    Soul -= pay;
                    GiveShield(Mathf.RoundToInt(stats.MaxHP * (0.15f + 0.005f * pay) * (1f + 0.04f * (lv - 1))), 10f, KitFx.Soul);
                    return true;
                }
                case SkillId.GuardLight:
                {
                    atkKind = "cast"; attackAnim = 0.5f;
                    float part = (0.16f + 0.02f * lv) * MendPower * (Passive(3) ? 1.3f : 1f);
                    KitFx.Moon(o);
                    foreach (var p in Members) if (p != null && !p.IsDead && FlatDist(p.transform.position, o) <= 12f) p.GiveShield(Mathf.RoundToInt(p.stats.MaxHP * part), 12f, Star);
                    return true;
                }
                case SkillId.TimeSlow:
                {
                    atkKind = "cast"; attackAnim = 0.5f;
                    float magic = SkillDatabase.MagicMultiplier(i, lv);
                    KitFx.Clock(o, info.radius, 6f);
                    foreach (var m in MonstersNear(o, info.radius))
                    {
                        MonsterStatus.On(m).Slow(m.data.isBoss || m.boss != null ? 0.75f : 0.5f, 6f);
                        Combat.PlayerMagicHitMonster(this, m, magic);
                    }
                    return true;
                }
                case SkillId.Revive:
                {
                    atkKind = "cast"; attackAnim = 0.6f;
                    var who = Fallen(14f);
                    KitFx.Rise(who.transform.position);
                    SpellVfx.After(0.55f, () => { if (who != null && who.IsDead) who.GetUp((0.4f + 0.05f * lv) * Mathf.Min(1.4f, MendPower)); });
                    return true;
                }
                case SkillId.StarPrayer:
                {
                    atkKind = "cast"; attackAnim = 0.8f;
                    KitFx.Prayer(o);
                    float part = 0.5f + 0.1f * lv;
                    SpellVfx.After(0.9f, () =>
                    {
                        if (this == null) return;
                        foreach (var p in Members)
                        {
                            if (p == null || FlatDist(p.transform.position, o) > 24f) continue;
                            KitFx.Rise(p.transform.position);
                            if (p.IsDead) p.GetUp(Mathf.Min(1f, part)); else Mend(p, Mathf.RoundToInt(p.stats.MaxHP * part));
                            p.guardT = 10f;
                        }
                    });
                    return true;
                }
            }
            return false;
        }

        static readonly BladeTone Gust = new BladeTone(new Color(0.94f, 1f, 0.98f), new Color(0.30f, 0.92f, 0.74f), new Color(0.05f, 0.40f, 0.42f));

        /// <summary>疾風斬：壓低身體衝過敵人，停下來的時候，三道斬痕才在牠身上一道一道裂開</summary>
        IEnumerator Gale(Vector3 dir, float len, float wide, float mult)
        {
            BeginSuper(0.75f);
            Vector3 from = Flat(transform.position);
            const float wind = 0.07f, run = 0.13f;
            SuperCut("slash", wind, run, 0.30f, Gust, 1.35f, 0.42f);
            SkillFx.Shockwave(from, Gust.body, 0.3f, 2.4f, 0.25f);
            yield return SuperWait(wind);
            float ghost = 0f;
            for (float t = 0f; t < run && !SuperStop; )
            {
                float step = Mathf.Min(Time.deltaTime, run - t);      // 畫面卡一下也會衝完整段
                MoveFree(dir, len * step / run);
                t += Mathf.Max(step, 0.0001f);
                ghost -= Time.deltaTime;
                if (ghost <= 0f) { ghost = 0.035f; SwordArtsFx.Afterimage(model3d, new Color(0.45f, 1f, 0.85f)); }
                yield return null;
            }
            Vector3 to = Flat(transform.position);
            float gone = FlatDist(from, to);
            if (gone < len * 0.7f) { to = from + dir * len; gone = len; }      // 人被石頭、路燈擋住：風刃還是會往前飛完
            FxBladeDash.Spawn(from + Vector3.up, to + Vector3.up, 1.5f, Gust, 0.05f, 0.5f);
            KitFx.GaleTrail(from, to);
            var hit = MonstersInLine(from - dir * 0.4f, dir, gone + 1.6f, wide);
            yield return SuperWait(0.05f);
            float[] deg = { 24f, -38f, 82f };
            for (int k = 0; k < 3 && !SuperStop; k++)
            {
                foreach (var m in hit)
                {
                    if (m == null || m.IsDead) continue;
                    SwordArtsFx.CutHit(BodyPos(m), deg[k], 1.0f + k * 0.15f, Gust, k == 2);
                    SwordHit(m, mult, dir, k == 2 ? 0.9f : 0.1f, k == 2);
                }
                if (hit.Count > 0) HitStop.Freeze(k == 2 ? 0.06f : 0.03f);
                yield return SuperWait(0.075f);
            }
            EndSuper();
        }

        /// <summary>旋風劍舞：原地轉六圈，一圈比一圈快、比一圈大，把敵人捲過來，最後一圈一起彈開</summary>
        IEnumerator BladeSpin(float mult, float radius)
        {
            const int turns = 6;
            BeginSuper(1.9f);
            Vector3 o = Flat(transform.position);
            KitFx.Gale(o, radius, 1.35f);
            for (int k = 0; k < turns && !SuperStop; k++)
            {
                bool last = k == turns - 1;
                float beat = Mathf.Lerp(0.27f, 0.17f, k / (float)(turns - 1)) + (last ? 0.10f : 0f);
                BladeTone tone = last ? BladeTone.Gold : k % 2 == 0 ? BladeTone.Azure : Gust;
                SuperCut("spin", last ? 0.08f : 0.01f, beat * 0.72f, last ? 0.30f : 0.01f, tone, 1.1f + 0.07f * k, last ? 0.46f : 0.32f);
                KitFx.SpinRing(o, radius * (0.62f + 0.38f * k / (turns - 1)), 0.55f + 0.22f * (k % 3), tone, last);
                GameAudio.Sfx(last ? "heavy" : "swing", 0.6f);
                yield return SuperWait(beat * 0.6f);
                if (last) { SkillFxEx.DanceFinish(o + transform.forward * 0.3f); SkillSound.Finish(SkillId.BladeDance, o); }
                bool any = false;
                foreach (var m in MonstersNear(o, radius))
                {
                    Vector3 away = Flat(m.transform.position - o);
                    SwordArtsFx.CutHit(BodyPos(m), Random.Range(-20f, 20f) + (k % 2) * 180f, 0.8f, tone, last);
                    if (last) SwordHit(m, mult * 2f, away, 2.6f, true);
                    else SwordHit(m, mult, -away, away.magnitude > 1.7f ? 0.45f : 0f, false);
                    any = true;
                }
                if (any) HitStop.Freeze(last ? 0.09f : 0.02f);
                yield return SuperWait(beat * 0.4f + (last ? 0.26f : 0f));
            }
            EndSuper();
        }

        /// <summary>
        /// 終焉星爆：地上亮起星圖、人升到半空 → 三輪劍氣往四面八方飛 → 劍舉高，天上的星星被叫過來 → 全部一起落下
        /// </summary>
        IEnumerator StarBurst(int lv, float mult, float radius)
        {
            BeginSuper(5f);
            Vector3 o = Flat(transform.position);
            duel = FxDuelDim.Spawn(o, 4.6f);
            KitFx.StarMap(o, radius, 4.0f);
            foreach (var m in MonstersNear(o, radius + 1f)) m.Hold(3.6f);
            SuperPose("gs_rise", 0.35f, 0.5f);
            for (float t = 0f; t < 0.42f && !SuperStop; t += Time.deltaTime) { transform.position = o + Vector3.up * Mathf.SmoothStep(0f, 2.5f, t / 0.42f); yield return null; }
            for (int k = 0; k < 3 && !SuperStop; k++)
            {
                BladeTone tone = k == 0 ? BladeTone.Azure : k == 1 ? BladeTone.Moon : BladeTone.Violet;
                SuperCut("spin", 0.05f, 0.20f, 0.12f, tone, 1.6f, 0.42f);
                yield return SuperWait(0.14f);
                KitFx.StarRing(transform.position + Vector3.up * 0.9f, o, radius, k, tone);
                GameAudio.Sfx("sk_07", 0.7f);
                foreach (var m in MonstersNear(o, radius))
                {
                    var mm = m; Vector3 away = Flat(m.transform.position - o);
                    SpellVfx.After(0.32f * Mathf.Clamp01(away.magnitude / radius), () => { if (mm != null && !mm.IsDead) { SkillFxEx.WaveHit(BodyPos(mm)); SwordHit(mm, mult, away, 0.2f, false, Element.Light); } });
                }
                yield return SuperWait(0.24f);
            }
            SuperPose("gs_slam", 0.22f, 0.85f);
            KitFx.StarCall(transform.position + Vector3.up * 2.4f, 0.75f);
            yield return SuperWait(0.70f);
            KitFx.StarRain(o, radius);
            SuperCut("gs_slam", 0.05f, 0.16f, 0.5f, BladeTone.Gold, 1.8f, 0.6f);
            for (float t = 0f; t < 0.30f && !SuperStop; t += Time.deltaTime) { transform.position = o + Vector3.up * Mathf.Lerp(2.5f, 0f, (t / 0.30f) * (t / 0.30f)); yield return null; }
            transform.position = o;
            KitFx.StarEnd(o, radius);
            SkillSound.Finish(SkillId.StarBurst, o);
            HitStop.Freeze(0.12f);
            foreach (var m in MonstersNear(o, radius)) SwordHit(m, HeroKits.StarFall(lv), Flat(m.transform.position - o), 3f, true, Element.Light);
            yield return SuperWait(0.55f);
            EndSuper();
        }

        // ───────────────────────── 電腦控制 ─────────────────────────

        /// <summary>電腦控制的人什麼時候用專屬能力：艾倫滿了就覺醒；莉雅有人受傷換白星，沒有就換黑星</summary>
        void KitThink()
        {
            if (enemy == null || !PowerKnown) return;
            if (Alen) { if (Soul >= SoulMax && awakeT <= 0f) UsePower(); return; }
            bool hurt = Party.Ratio(Party.Weakest(this, 14f)) < 0.65f;
            if (hurt == DarkStar) SwitchStar();
        }

        /// <summary>照顧人的招式：電腦控制的時候不會隨便放（Care 決定）</summary>
        static bool Support(SkillId s) { return s == SkillId.Heal || s == SkillId.GuardLight || s == SkillId.Revive || s == SkillId.StarShield; }
    }
}
