using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 三個大劍技，由弱到強：分身劍 → 黃龍劍 → 超究武神斬（奧義）。
    /// 施放中不能操作、也不會受傷（superT）。遇到過關、倒下或換場景會馬上收招，人一定會回到地面。
    /// </summary>
    public partial class PlayerController
    {
        float superT;   // 大劍技還剩幾秒

        /// <summary>正在放大劍技：無敵，不能操作</summary>
        public bool InSuper => superT > 0f;

        bool SuperStop => IsDead || StageManager.Frozen || MapTravel.Busy;

        /// <summary>c 周圍 range 公尺內：first 還活著就是牠，不然找最近的</summary>
        Monster SuperTarget(Monster first, float range)
        {
            if (first != null && !first.IsDead) return first;
            return NearestMonster(range);
        }

        void BeginSuper(float time)
        {
            ClearActions();
            StopClick();
            recallT = -1f;
            superT = time;
        }

        void EndSuper()
        {
            superT = 0f;
            noTrail = false;
            foe = null;
            if (duel != null) { duel.Release(); duel = null; }
            if (CameraController.Instance != null) CameraController.Instance.EndDuel();
            Vector3 p = transform.position;
            p.y = 0f;
            transform.position = SafeSpot(p);
        }

        void FaceNow(Vector3 at)
        {
            Vector3 d = Flat(at - transform.position);
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        // ───────────────────────── 揮劍動作 ─────────────────────────

        /// <summary>沒有大劍動作的模型、武器：改用一般的揮劍動作</summary>
        string SwingKind(string gs)
        {
            if (GreatswordCombo) return gs;
            return gs == "gs_slash" ? "slash" : gs == "gs_slam" ? "heavy" : "slash2";
        }

        /// <summary>在 len 秒內揮一劍。quick = 只播劍揮下去的那一段（連砍用）</summary>
        static void PlaySwing(MonsterAnim a, string kind, float len, bool quick)
        {
            if (a == null) return;
            Vector2[] w = SwingWarp(kind);
            if (w != null && a.Has(kind))
            {
                Vector2[] pts;
                if (quick)
                    pts = new[] { new Vector2(0f, w[1].y), new Vector2(len * 0.5f, w[2].y), new Vector2(len, Mathf.Lerp(w[2].y, w[3].y, 0.35f)) };
                else
                {
                    float k = len / w[w.Length - 1].x;
                    pts = new Vector2[w.Length];
                    for (int i = 0; i < w.Length; i++) pts[i] = new Vector2(w[i].x * k, w[i].y);
                }
                a.OnceWarp(kind, pts);
                return;
            }
            Vector2 seg = SwingRange(kind);
            if (seg.y > 0f && a.Has(kind)) a.OnceRange(kind, seg.x, seg.y, len);
            else a.Once(a.Has(kind) ? kind : "slash", len);
        }



        void SuperSwing(string gs, float len, bool quick)
        {
            atkKind = SwingKind(gs);
            attackAnim = len;
            customAttackStarted = anim3d != null;   // 3D 人物的動作由這裡播，Animate3D 不要再播一次
            PlaySwing(anim3d, atkKind, len, quick);
            var h = FindHips();
            if (h != null) { if (hipsPinT <= 0f) hipsPin = h.localPosition; hipsPinT = len + 0.25f; }   // 動作本身不要把人帶走
        }

        // ───────────────────────── 分身劍、超究共用（第 16 批） ─────────────────────────

        bool noTrail;       // 這兩招的刀光照劍的路線另外畫（FxBladeSwing），劍上不再畫一層
        Monster foe;        // 正在砍誰
        Vector3 foeAt;      // 牠站在哪（地面）
        float foeSize = 1f, foeWide = 0.6f;   // 特效放多大、身體多寬（公尺，大魔王要站遠一點砍，才不會被身體擋住）
        FxDuelDim duel;     // 大招時變暗的背景

        /// <summary>更新正在砍的敵人：倒下或消失了就換附近最近的，都沒有回傳 false</summary>
        bool FindFoe()
        {
            foe = SuperTarget(foe, 8f);
            if (foe == null) return false;
            foeAt = Flat(foe.transform.position);
            foeSize = foe.data.scale;
            foeWide = Mathf.Max(foeSize * 0.6f, foe.Soft != null ? foe.Soft.Girth : 0f);
            foreach (var m in MonstersNear(foeAt, 10f)) m.Hold(0.7f);   // 旁邊的小怪被氣勢壓住，不出手、不亮紅圈（魔王照樣會動）
            if (duel != null) duel.Move(foeAt);
            return true;
        }

        Vector3 FoeBody { get { return foe != null ? BodyPos(foe) + Vector3.up * MonsterPop.Of(foe) : foeAt + Vector3.up; } }

        float BladeLen { get { return Mathf.Max(1.5f, CharacterModels.WeaponLength(inventory.weaponId)); } }

        /// <summary>大招的鏡頭：對準 at、拉近、放低，背景變暗</summary>
        void DuelView(Vector3 at, float near)
        {
            if (CameraController.Instance != null) CameraController.Instance.Duel(at, near, 13f);
        }

        void PinHips(float time)
        {
            var h = FindHips();
            if (h != null) { if (hipsPinT <= 0f) hipsPin = h.localPosition; hipsPinT = time; }   // 動作本身不要把人帶走
        }

        /// <summary>擺好姿勢不動（蓄勢）</summary>
        void SuperPose(string kind, float at, float time)
        {
            if (anim3d == null || !anim3d.Has(kind)) return;
            atkKind = kind; attackAnim = time; customAttackStarted = true;
            SwordCuts.Pose(anim3d, kind, at, time);
            PinHips(time + 0.1f);
        }

        /// <summary>乾脆的一刀：wind 秒蓄勢 → swing 秒揮過去 → 停 hold 秒，刀光照劍的路線畫</summary>
        void SuperCut(string kind, float wind, float swing, float hold, BladeTone tone, float big, float life)
        {
            if (anim3d == null || !anim3d.Has(kind)) kind = "slash";
            atkKind = kind; attackAnim = wind + swing + hold;
            customAttackStarted = anim3d != null;
            SwordCuts.Play(anim3d, kind, wind, swing, hold);
            PinHips(attackAnim + 0.1f);
            FxBladeSwing.Spawn(transform, kind, BladeLen, tone, wind, swing, life, big);
        }

        IEnumerator SuperWait(float time)
        {
            for (float t = 0f; t < time && !SuperStop; t += Time.deltaTime) yield return null;
        }

        /// <summary>做一個跟主角一樣的分身（沒有 3D 模型時回傳 null，只有劍光）</summary>
        SwordClone MakeClone(Vector3 at, Vector3 face)
        {
            return model3d == null ? null : SwordClone.Spawn(model3d.name, inventory.weaponId, at, face);
        }

        // ───────────────────────── 分身劍 ─────────────────────────

        static readonly string[] BunshinKinds = { "slash", "heavy", "slash2", "gs_sweep", "gs_rise" };
        static readonly float[] BunshinGap = { 0.26f, 0.23f, 0.20f, 0.18f, 0.18f };

        /// <summary>
        /// 劍化成 5 把光劍，飛出去圍住敵人 → 本人先拿一把，斬過敵人；其他 4 把旁邊各出現一個分身，接著一個一個斬過去，斬完停在對面
        /// → 5 個人一起蓄勢，同時穿過敵人，背對敵人停住 → 安靜一拍，五道斬痕一起裂開
        /// </summary>
        IEnumerator BunshinKen(Monster first, Vector3 dir, float mult)
        {
            const int bodies = 5;
            BeginSuper(4.5f);
            Vector3 o = Flat(transform.position);
            foe = first; foeAt = o + dir * 3.5f; foeSize = 1f;
            FindFoe();
            Vector3 center = foeAt;
            float size = foeSize, ring = 2.6f + foeWide;
            float a0 = Mathf.Atan2(o.z - center.z, o.x - center.x);
            noTrail = true;
            duel = FxDuelDim.Spawn(center, 4.5f);
            DuelView(center, 9.6f + foeWide * 1.8f);

            // 舉劍，光劍飛出去圍成一圈
            FaceNow(center);
            SuperPose("gs_slam", 1.47f, 0.42f);
            var pos = new Vector3[bodies];
            var swords = new FxLightSword[bodies];
            var clones = new SwordClone[bodies];   // 0 號是本人
            for (int i = 0; i < bodies; i++)
            {
                float a = a0 + i * Mathf.PI * 2f / bodies;
                pos[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring;   // 相對敵人的位置
            }
            SwordArtsFx.BunshinOpen(o);
            for (int i = 0; i < bodies; i++) swords[i] = FxLightSword.Fly(o + Vector3.up * 2f, center + pos[i], 0.10f + i * 0.03f, 1.9f, BladeTone.Moon, BladeTone.Azure);
            for (float t = 0f; t < 0.44f && !SuperStop; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(o, SafeSpot(center + pos[0]), Mathf.SmoothStep(0f, 1f, (t - 0.26f) / 0.16f));   // 走到第一把劍旁邊
                FaceNow(center);
                yield return null;
            }

            // 一個接一個，拿起劍斬過敵人，停在正對面
            for (int n = 0; n < bodies && !SuperStop; n++)
            {
                int i = n * 2 % bodies;   // 隔一個人輪一次，左右交錯
                if (FindFoe()) center = foeAt;   // 敵人移動了：整圈跟過去
                for (int q = 0; q < bodies; q++) if (swords[q] != null) swords[q].MoveTo(center + pos[q]);
                DuelView(center, 9.6f + foeWide * 1.8f);
                Vector3 from = i == 0 ? Flat(transform.position) : center + pos[i], to = center - pos[i];
                float gap = BunshinGap[n], pass = 0.13f, lead = 0.05f;
                string kind = BunshinKinds[n];
                if (swords[i] != null) swords[i].Release();
                if (i == 0) { FaceNow(to); SuperCut(kind, lead + pass * 0.25f, 0.07f, 0.9f, BladeTone.Moon, 1.35f, 0.42f); }
                else
                {
                    clones[i] = MakeClone(from, to - from);
                    SwordArtsFx.CloneIn(from);
                    if (clones[i] != null) { clones[i].Move(from, to, pass, 0f, lead); clones[i].Cut(kind, lead + pass * 0.25f, 0.07f, 1.4f, BladeTone.Moon, 1.35f, 0.42f); }
                }
                FxBladeDash.Spawn(from + Vector3.up * 1.0f, to + Vector3.up * 1.0f, 0.75f, BladeTone.Moon, pass + lead, 0.42f);
                bool cut = false;
                for (float t = 0f; t < gap && !SuperStop; t += Time.deltaTime)
                {
                    if (i == 0) transform.position = Vector3.Lerp(from, SafeSpot(to), Mathf.Clamp01((t - lead) / pass));
                    if (!cut && t >= lead + pass * 0.5f) { cut = true; BunshinCut(kind, to - from, mult); }   // 經過敵人身邊的那一刻砍到
                    yield return null;
                }
                if (SuperStop) break;
                if (!cut) BunshinCut(kind, to - from, mult);   // 這一格跑太慢，剛好跳過了那一刻：補上
                if (i == 0) transform.position = SafeSpot(to);
            }

            // 5 個人一起轉身蓄勢，停一拍
            if (!SuperStop)
            {
                if (FindFoe()) center = foeAt;
                FaceNow(center);
                SuperPose("heavy", 0.94f, 0.34f);
                for (int i = 1; i < bodies; i++) if (clones[i] != null) clones[i].Pose(center, "heavy", 0.94f, 0.34f);
                DuelView(center, 8.8f + foeWide * 1.8f);
                SwordArtsFx.BunshinGather(center);
                FxFocusLines.Spawn(center + Vector3.up, new Color(0.62f, 0.82f, 1f), 0.5f, 0.32f);
                yield return SuperWait(0.30f);
            }
            // 同時穿過敵人，背對著敵人停住
            if (!SuperStop)
            {
                const float pass = 0.11f;
                if (FindFoe()) center = foeAt;
                Vector3 from = Flat(transform.position), to = SafeSpot(center + (center - from).normalized * (ring + 0.4f));
                FaceNow(to);
                SuperCut("heavy", 0.03f, 0.08f, 1.0f, BladeTone.Moon, 1.35f, 0.3f);
                FxBladeDash.Spawn(from + Vector3.up, to + Vector3.up, 0.6f, BladeTone.Moon, pass, 0.34f);
                for (int i = 1; i < bodies; i++)
                {
                    if (clones[i] == null) continue;
                    Vector3 p = Flat(clones[i].transform.position), e = center + (center - p).normalized * (ring + 0.4f);
                    clones[i].Move(p, e, pass, 0f, 0f);
                    clones[i].Cut("heavy", 0.03f, 0.08f, 1.0f, BladeTone.Moon, 1.35f, 0.3f);
                    FxBladeDash.Spawn(p + Vector3.up, e + Vector3.up, 0.6f, BladeTone.Moon, pass, 0.34f);
                }
                GameAudio.SfxAt("swing", center);
                for (float t = 0f; t < pass && !SuperStop; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / pass); yield return null; }
                if (!SuperStop) transform.position = to;
                yield return SuperWait(0.30f);   // 安靜一拍
            }
            // 斬痕一起裂開
            if (!SuperStop)
            {
                if (FindFoe()) center = foeAt;
                SwordArtsFx.BunshinBurst(center, FoeBody, size);
                foreach (var m in MonstersNear(center, 2.8f))
                    SwordHit(m, mult * SkillDatabase.BunshinFinal, Flat(m.transform.position - center), 1.5f, true, Element.Dark);
                yield return SuperWait(0.07f);
                if (!SuperStop) HitStop.Freeze(0.10f);
                yield return SuperWait(0.20f);
                for (int i = 1; i < bodies; i++) if (clones[i] != null) { clones[i].Vanish(); clones[i] = null; }
                yield return SuperWait(0.25f);
            }
            foreach (var w in swords) if (w != null) w.Release();
            foreach (var c in clones) if (c != null) c.Vanish();
            EndSuper();
        }

        void BunshinCut(string kind, Vector3 way, float mult)
        {
            if (!FindFoe()) return;
            SwordArtsFx.CutHit(FoeBody, SwordCuts.ScreenDeg(kind, Quaternion.LookRotation(Flat(way))), foeSize, BladeTone.Moon, false);
            SwordHit(foe, mult, way, 0.02f, true, Element.Dark);   // 0.02 = 幾乎不退，只讓小怪停在原地挨打
        }

        // ───────────────────────── 黃龍劍 ─────────────────────────

        /// <summary>
        /// 舉劍，光全部集中到劍上（0.6 秒）→ 跳過去，帶著殘影往下劈（0.45 秒），敵人頭上浮出盤龍紋章 → 劍打到的那一刻一次爆發：
        /// 紋章砸到地上、三道龍爪痕、龍珠繞著敵人收進去、敵人變成金色，傷害也全部在這一下。
        /// </summary>
        IEnumerator HuangLongKen(Monster first, Vector3 dir, float mult)
        {
            const float charge = 0.6f, leap = 0.45f;
            BeginSuper(2.2f);
            Vector3 o = transform.position, goal = first != null ? Flat(first.transform.position) : o + dir * 4f;
            FaceNow(goal);
            SwordArtsFx.HuangCharge(o);
            var power = FxBladePower.Spawn(sword3d, CharacterModels.WeaponLength(inventory.weaponId), transform);
            SuperSwing("gs_rise", 0.75f, false);
            for (float t = 0f; t < charge && !SuperStop; t += Time.deltaTime)
            {
                power.Power = t / charge;
                yield return null;
            }

            // 跳到敵人面前，劍往下劈（動作演到一半的時候剛好劈到地上）
            power.Power = 1f;
            first = SuperTarget(first, 9f);
            if (first != null) goal = Flat(first.transform.position);
            Vector3 from = Flat(transform.position), to = from;
            if (!SuperStop) SuperSwing("gs_slam", leap * 2f, false);
            if (!SuperStop && CameraController.Instance != null) CameraController.Instance.Lift(1.2f, 3f, 6f, leap, leap + 1.6f);   // 鏡頭拉遠一點，紋章和整道爪痕才看得到
            float ghost = 0f, high = first != null ? Mathf.Max(1.6f, first.Height) : 2f;   // 敵人多高：特效大小跟著敵人
            FxDragonSeal seal = null;
            for (float t = 0f; t < leap && !SuperStop; t += Time.deltaTime)
            {
                if (first != null && !first.IsDead) goal = Flat(first.transform.position);   // 敵人跑開了：跟上去
                float gap = 1.7f + (first != null ? first.data.scale * 0.4f : 0f);
                to = SafeSpot(Vector3.Distance(from, goal) < gap ? from : goal - (goal - from).normalized * gap);
                FaceNow(goal);
                float k = Mathf.Clamp01(t / leap);
                if (seal == null && k > 0.5f) seal = FxDragonSeal.Spawn(goal, high);   // 跳過最高點才出現，不會擋住人
                if (seal != null) seal.At = goal;
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * 2.6f * 4f * k * (1f - k);
                ghost -= Time.deltaTime;
                if (ghost <= 0f) { ghost = 0.07f; SwordArtsFx.GoldGhost(model3d); }
                yield return null;
            }
            if (power != null) power.Release();
            if (seal != null) seal.Hit();
            if (!SuperStop)
            {
                transform.position = to;
                SwordArtsFx.HuangImpact(goal, first, high);
                SwordArtsFx.HuangGold(first, 1.1f);
                foreach (var m in MonstersNear(goal, 3.5f)) if (m != first) SwordArtsFx.HuangGold(m, 0.6f);
                SwordHit(first, mult * (1f + SkillDatabase.HuangSlash), dir, 0f, true);
                foreach (var m in MonstersNear(goal, 3.5f))
                    if (m != first) SwordHit(m, mult * 0.5f, Flat(m.transform.position - goal), 2.5f, true);
                for (float t = 0f; t < 0.24f && !SuperStop; t += Time.deltaTime) yield return null;
                if (!SuperStop) HitStop.Freeze(0.14f);   // 紋章、爪痕、龍珠都出來的那一刻定格一下
                for (float t = 0f; t < 0.3f && !SuperStop; t += Time.deltaTime) yield return null;
            }
            EndSuper();
        }

        // ───────────────────────── 超究武神斬 ─────────────────────────

        /// <summary>
        /// 連砍 14 刀，照「3 刀 → 3 刀 → 4 刀 → 1 刀 → 3 刀」的節奏，貼著敵人一刀一刀砍清楚（第 16 批）：
        /// 右邊 3 刀 → 閃到左邊 3 刀 → 繞著敵人 4 刀 → 拉開距離蓄勢，一刀穿過去、把敵人挑上天 → 追到空中 3 刀
        /// → 跳得更高，舉劍停一拍 → 直直劈下來，連人帶敵人砸到地上，大地裂開
        /// </summary>
        IEnumerator Omnislash(Monster first, float mult)
        {
            BeginSuper(7f);
            Vector3 o = Flat(transform.position);
            foe = first;
            FindFoe();
            noTrail = true;
            duel = FxDuelDim.Spawn(foeAt, 7f);
            float near = 7.2f + foeWide * 1.7f;
            DuelView(foeAt, near);
            float side = Vector3.Dot(o - foeAt, BladeArt.Right) >= 0f ? 0f : 180f;   // 先從離自己近的那一邊開始（畫面的右邊 = 0、左邊 = 180），從側面看揮劍最清楚
            float other = 180f - side;
            bool big = foeWide > 1.2f;   // 大魔王：不要繞到牠後面砍，會被擋住看不到

            // 集氣：劍收在身後，光往劍上集中
            SwordArtsFx.OmniCharge(o);
            FaceNow(foeAt);
            SuperPose("heavy", 0.94f, 0.62f);
            FxFocusLines.Spawn(foeAt + Vector3.up, new Color(0.62f, 0.9f, 1f), 0.4f, 0.5f);
            yield return SuperWait(0.56f);

            BladeTone blue = BladeTone.Azure, gold = BladeTone.Gold;
            // 3 刀：橫斬、反手、上挑
            yield return OmniCut("slash", side, 0.9f, 0.08f, 0.07f, mult, blue, 0f, 0f, false);
            yield return OmniCut("heavy", side, 0.9f, 0.05f, 0.06f, mult, blue, 0f, 0f, false);
            yield return OmniCut("gs_rise", side, 0.9f, 0.05f, 0.12f, mult, blue, 0f, 0f, true);
            // 3 刀：閃到另一邊，高位橫掃、斜斬、當頭劈下
            yield return OmniCut("gs_sweep", other, 0.9f, 0.08f, 0.06f, mult, blue, 0f, 0f, false);
            yield return OmniCut("slash2", other, 0.9f, 0.05f, 0.06f, mult, blue, 0f, 0f, false);
            yield return OmniCut("gs_slam", other, 0.9f, 0.07f, 0.13f, mult, blue, 0f, 0f, true);
            // 4 刀：繞著敵人，四個角各一刀，越來越快
            yield return OmniCut("slash", big ? 330f : 40f, 1.2f, 0.06f, 0.03f, mult, blue, 0f, 0f, false);
            yield return OmniCut("heavy", big ? 210f : 220f, 1.2f, 0.05f, 0.03f, mult, blue, 0f, 0f, false);
            yield return OmniCut("slash2", big ? 345f : 140f, 1.2f, 0.05f, 0.02f, mult, blue, 0f, 0f, false);
            yield return OmniCut("slash", big ? 195f : 320f, 1.2f, 0.05f, 0.05f, mult, blue, 0f, 0f, false);
            // 1 刀：拉開、蓄勢、穿過去
            yield return OmniPierce(side, mult);
            // 3 刀：追到空中，鏡頭跟著抬高
            DuelView(foeAt + Vector3.up * 1.5f, near + 1f);
            yield return OmniCut("gs_rise", other, 0.9f, 0.08f, 0.05f, mult, gold, 0.5f, 1.3f, false);
            yield return OmniCut("slash", side, 0.9f, 0.05f, 0.05f, mult, gold, 1.4f, 1.7f, false);
            yield return OmniCut("spin", other, 0.9f, 0.05f, 0.10f, mult, gold, 1.8f, 2.1f, true);
            // 最後一劍
            yield return OmniFinal(side, near, mult);
            EndSuper();
        }

        /// <summary>
        /// 超究的一刀：移到敵人的 deg 方向（畫面上的角度）、離身體 dist 公尺 → 蓄勢 wind 秒 → 往前踏一步揮過去 → 停 hold 秒。
        /// y0、y1 = 揮之前、揮之後離地多高
        /// </summary>
        IEnumerator OmniCut(string kind, float deg, float dist, float wind, float hold, float mult, BladeTone tone, float y0, float y1, bool strong)
        {
            if (SuperStop || !FindFoe()) yield break;
            float swing = kind == "spin" ? 0.13f : 0.07f, len = wind + swing + hold, move = Mathf.Max(0.04f, wind * 0.8f);
            Vector3 from = transform.position, goal = Flat(SafeSpot(foeAt + BladeArt.Ground(deg) * (dist + foeWide)));
            if (Vector3.Distance(from, goal + Vector3.up * y0) > 1.6f)   // 換位置：留下殘影和一道光
            {
                SwordArtsFx.Afterimage(model3d, tone.body);
                FxBladeDash.Spawn(from + Vector3.up, goal + Vector3.up * (1f + y0), 0.4f, tone, move, 0.26f);
            }
            Vector3 step = Flat(foeAt - goal).normalized * 0.4f;
            FaceNow(foeAt);
            SuperCut(kind, wind, swing, hold, tone, strong ? 1.5f : 1.3f, strong ? 0.36f : 0.28f);
            bool hit = false;
            for (float t = 0f; t < len && !SuperStop; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / move), s = Mathf.Clamp01((t - wind) / (swing + 0.03f));
                transform.position = Vector3.Lerp(from, goal + Vector3.up * y0, k * (2f - k)) + (step + Vector3.up * (y1 - y0)) * s;
                FaceNow(foeAt);
                if (!hit && t >= wind + swing * 0.85f) { hit = true; OmniHit(kind, mult, tone, strong); }
                yield return null;
            }
            if (!hit && !SuperStop) OmniHit(kind, mult, tone, strong);   // 這一格跑太慢，剛好跳過了那一刻：補上
        }

        void OmniHit(string kind, float mult, BladeTone tone, bool strong)
        {
            if (!FindFoe()) return;   // 目標可能剛好倒下或消失（夜影的分身），附近也沒有別人了
            Vector3 way = Flat(foeAt - transform.position);
            SwordArtsFx.CutHit(FoeBody, SwordCuts.ScreenDeg(kind, transform.rotation), foeSize, tone, strong);
            SwordHit(foe, mult, way, 0.02f, true);   // 0.02 = 幾乎不退，只讓小怪停在原地挨打
            foreach (var m in MonstersNear(foeAt, 2.4f))
                if (m != foe) SwordHit(m, mult * 0.4f, Flat(m.transform.position - foeAt), 0.3f, false);
            if (strong) HitStop.Freeze(0.05f);
        }

        /// <summary>第 11 刀：退到 deg 那一邊的遠處蓄勢 → 一口氣穿過敵人、停在另一邊 → 敵人被挑到空中</summary>
        IEnumerator OmniPierce(float deg, float mult)
        {
            if (SuperStop || !FindFoe()) yield break;
            const float back = 0.12f, wait = 0.22f, pass = 0.09f;
            Vector3 way = BladeArt.Ground(deg), a = transform.position, from = Flat(SafeSpot(foeAt + way * (3.2f + foeWide)));
            SwordArtsFx.Afterimage(model3d, BladeTone.Azure.body);
            SuperPose("heavy", 0.94f, back + wait);
            FxFocusLines.Spawn(foeAt + Vector3.up, new Color(0.7f, 0.92f, 1f), 0.6f, back + wait);
            for (float t = 0f; t < back + wait && !SuperStop; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / back);
                transform.position = Vector3.Lerp(a, from, k) + Vector3.up * 0.5f * 4f * k * (1f - k);
                FaceNow(foeAt);
                yield return null;
            }
            if (SuperStop || !FindFoe()) yield break;
            Vector3 to = Flat(SafeSpot(foeAt - way * (2.4f + foeWide)));
            FaceNow(to);
            SuperCut("heavy", pass * 0.25f, 0.04f, 0.3f, BladeTone.Azure, 1.6f, 0.4f);   // 經過敵人身邊的那一刻揮出去
            FxBladeDash.Spawn(from + Vector3.up, to + Vector3.up, 1.0f, BladeTone.Azure, pass, 0.42f);
            for (float t = 0f; t < pass && !SuperStop; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / pass); yield return null; }
            if (SuperStop) yield break;
            transform.position = to;
            OmniHit("heavy", mult, BladeTone.Azure, false);
            HitStop.Freeze(0.09f);
            if (foe != null) MonsterPop.Up(foe, 1.7f, 2.2f);
            yield return SuperWait(0.14f);
        }

        /// <summary>最後一劍：跳到敵人斜上方，劍高舉、光包住整把劍，停一拍 → 直直劈下來</summary>
        IEnumerator OmniFinal(float deg, float near, float mult)
        {
            if (SuperStop) yield break;
            const float up = 4.4f, rise = 0.24f, wait = 0.36f, fall = 0.11f;
            FindFoe();
            Vector3 center = foeAt, from = transform.position, aside = BladeArt.Ground(deg) * (1.3f + foeWide * 0.9f);
            SwordArtsFx.Afterimage(model3d, BladeTone.Gold.body);
            SuperPose("gs_slam", 1.30f, rise + wait);
            DuelView(center + Vector3.up * 3.9f, near + 2.2f);   // 鏡頭跟著抬高，舉劍的整個人都看得到
            for (float t = 0f; t < rise && !SuperStop; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / rise);
                transform.position = Vector3.Lerp(from, center + aside + Vector3.up * up, k * (2f - k));
                FaceNow(center);
                yield return null;
            }
            if (SuperStop) yield break;
            transform.position = center + aside + Vector3.up * up;
            SwordArtsFx.OmniApex(transform.position);
            FxFocusLines.Spawn(transform.position + Vector3.up, new Color(0.8f, 0.94f, 1f), 0.75f, wait);
            var blade = sword3d != null ? FxLightSword.Hold(sword3d, BladeLen * 1.9f, BladeTone.Gold, BladeTone.Azure) : null;
            yield return SuperWait(wait);
            if (SuperStop) { if (blade != null) blade.Release(); yield break; }

            Vector3 top = transform.position;
            if (FindFoe() && Vector3.Distance(center, foeAt) < 6f) center = foeAt;   // 敵人移動了：往新的位置劈
            Vector3 land = Flat(SafeSpot(center + aside));
            DuelView(center, near + 1.5f);
            SuperCut("gs_slam", 0.02f, fall, 0.75f, BladeTone.Gold, 1.9f, 0.5f);
            for (float t = 0f; t < fall && !SuperStop; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / fall);
                transform.position = Vector3.Lerp(top, land, k * k);
                yield return null;
            }
            if (SuperStop) { if (blade != null) blade.Release(); yield break; }
            transform.position = land;
            MonsterPop.Down(foe);
            SwordArtsFx.OmniFinish(center, -Flat(aside).normalized, foeSize);
            foreach (var m in MonstersNear(center, 5f))
            {
                bool main = m == foe || Vector3.Distance(Flat(m.transform.position), center) < 1.5f;
                SwordHit(m, mult * SkillDatabase.OmniFinal * (main ? 1f : 0.5f), Flat(m.transform.position - center), 3f, true);
            }
            yield return SuperWait(0.05f);
            if (!SuperStop) HitStop.Freeze(0.16f);   // 劍劈到底、地面裂開的那一刻定格
            if (blade != null) blade.Release();
            yield return SuperWait(0.50f);
        }
    }
}
