using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AstralJourney
{
    /// <summary>
    /// 播放 Meshy 綁骨架怪物的動畫片段（不用 Animator Controller，直接用 Playables）。
    /// 片段依名稱分成 idle、walk、run、attack、dead；Loop 循環播放，Once 播一次（攻擊、死亡）。
    /// </summary>
    public class MonsterAnim : MonoBehaviour
    {
        const float FadeTime = 0.2f;    // 換動作時淡入淡出的秒數（原本瞬間切換，看起來很僵硬）

        PlayableGraph graph;
        AnimationPlayableOutput output;
        AnimationMixerPlayable mixer;   // 0 號輸入 = 目前的動作，1 號輸入 = 正在淡出的上一個動作
        AnimationClipPlayable cur, prev;
        float fade = 1f, fadeTime = FadeTime;   // fadeTime：這次換動作花幾秒（連砍的時候要很短，姿勢才清楚）
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        string curName;
        bool curLoop;
        float oneShotLeft;
        readonly Dictionary<string, float> loopSpeed = new Dictionary<string, float>();     // 循環動作的播放速度（沒設定 = 1）
        readonly Dictionary<string, Vector2> loopRange = new Dictionary<string, Vector2>(); // 循環動作只在這段時間（秒）來回播
        float rangePhase, rangeSpeed = 1f;
        Vector2[] warp;     // OnceWarp：(經過秒數, 片段秒數) 的折線；null = 照一般速度播
        float warpT;

        public void Setup(Animator animator, AnimationClip[] all)
        {
            animator.applyRootMotion = false;   // 位置由怪物 AI 控制
            foreach (var c in all)
            {
                string k = Kind(c.name);
                if (k != null && !clips.ContainsKey(k)) clips[k] = c;
            }
            if (clips.ContainsKey("dead")) clips["lie"] = clips["dead"];   // 同一個動作：dead 倒了就不起來，lie 可以爬起來
            graph = PlayableGraph.Create("MonsterAnim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            output = AnimationPlayableOutput.Create(graph, "anim", animator);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            output.SetSourcePlayable(mixer);
            graph.Play();
            Loop("idle");
            // 待機從隨機的時間點開始，一群怪物（或廣場上的人）才不會動作完全同步
            if (cur.IsValid() && curName != null) cur.SetTime(Random.Range(0f, clips[curName].length));
        }

        static string Kind(string n)
        {
            n = n.ToLowerInvariant();
            // 人物的攻擊技（要在下面 attack 的判斷之前：Axe_Spin_Attack 也含有 attack）
            if (n.Contains("jab") || n.Contains("punch")) return "punch";
            if (n.Contains("roll") || n.Contains("dodge")) return "roll";   // 翻滾（動作模式的閃避）
            if (n.Contains("upward_slash")) return "gs_rise";                // 大劍連擊：蓄力上挑
            if (n.Contains("reaping")) return "gs_sweep";                    // 大劍連擊：收割橫掃
            if (n.Contains("hammer_swing")) return "gs_slam";                // 大劍連擊：重錘下砸
            if (n.Contains("left_slash")) return "slash2";                   // 左劈：動作模式連擊的第二段（反手砍）
            if (n.Contains("ground_slam")) return "attack";                  // 霜牙巨人：蓄力砸地
            if (n.Contains("charged_slash")) return "heavy";
            if (n.Contains("spin_attack")) return "spin";
            if (n.Contains("dead") || n.Contains("death")) return "dead";
            if (n.Contains("skill") || n.Contains("attack")) return "attack";
            if (n.Contains("run") || n.Contains("gallop")) return "run";
            if (n.Contains("walk")) return "walk";
            if (n.Contains("idle")) return "idle";
            // 人物（Meshy 人形骨架）的動作
            if (n.Contains("slash")) return "slash";
            if (n.Contains("archery")) return "shoot";
            if (n.Contains("cast")) return "cast";
            if (n.Contains("hit_reaction")) return "hurt";
            if (n.Contains("sit")) return "sit";
            if (n.Contains("wave")) return "wave";
            return null;
        }

        public bool Has(string k) { return clips.ContainsKey(k); }
        /// <summary>現在是不是正在循環播這個動作（跑步姿勢用，第 14 批）</summary>
        public bool Looping(string k) { return curLoop && curName == k; }
        /// <summary>這個循環動作有沒有設定只播一段（測試用）</summary>
        public bool Ranged(string k) { return loopRange.ContainsKey(k); }

        /// <summary>循環動作的播放速度（例如跑步加快，腳步才跟得上移動速度）</summary>
        public void SetLoopSpeed(string k, float speed)
        {
            loopSpeed[k] = speed;
            if (curName == k && curLoop) { curName = null; Loop(k); }   // 正在播就重新開始套用
        }

        /// <summary>循環動作只在 from～to 秒之間來回播（to 可以超過片段長度，超過的部分接回開頭）。例如待機只取安靜站著那段</summary>
        public void SetLoopRange(string k, float from, float to, float speed)
        {
            if (to - from < 0.05f) return;
            loopRange[k] = new Vector2(from, to);
            loopSpeed[k] = speed;
            if (curName == k && curLoop) { curName = null; Loop(k); }
        }

        /// <summary>只播片段裡 from～to 秒那一段，在 duration 秒內播完（比 duration 長就加快）。翻滾去掉蹲下、左劈只取揮刀</summary>
        public void OnceRange(string k, float from, float to, float duration)
        {
            if (!clips.ContainsKey(k) || curName == "dead") return;
            float len = clips[k].length;
            from = Mathf.Clamp(from, 0f, len);
            to = Mathf.Clamp(to, from + 0.05f, len);
            float seg = to - from;
            float speed = duration > 0f && seg > duration ? seg / duration : 1f;
            Begin(k, false, speed);
            cur.SetTime(from);
            oneShotLeft = seg / speed;
        }
        /// <summary>
        /// 照折線播一次：pts 是 (經過秒數, 片段秒數)，由小到大。
        /// 例如前段慢慢舉劍、中段一瞬間揮下、後段放慢收勢（商業 ARPG 的揮砍節奏）
        /// </summary>
        public void OnceWarp(string k, Vector2[] pts, float blend = FadeTime)
        {
            if (!clips.ContainsKey(k) || curName == "dead" || pts == null || pts.Length < 2) return;
            Begin(k, false, 0f);   // 片段本身不前進，Update 裡照折線設定時間
            fadeTime = Mathf.Max(0.01f, blend);
            warp = pts;
            warpT = 0f;
            cur.SetTime(pts[0].y);
            oneShotLeft = pts[pts.Length - 1].x;
        }

        static float WarpEval(Vector2[] pts, float t)
        {
            for (int i = 1; i < pts.Length; i++)
                if (t <= pts[i].x)
                {
                    float span = pts[i].x - pts[i - 1].x;
                    return Mathf.Lerp(pts[i - 1].y, pts[i].y, span > 0f ? (t - pts[i - 1].x) / span : 1f);
                }
            return pts[pts.Length - 1].y;
        }

        public float Length(string k) { AnimationClip c; return clips.TryGetValue(k, out c) ? c.length : 0f; }
        bool Busy { get { return oneShotLeft > 0f || curName == "dead"; } }

        /// <summary>循環播放（攻擊、死亡播放中不打斷）</summary>
        public void Loop(string k)
        {
            if (Busy) return;
            if (!clips.ContainsKey(k)) k = k == "run" ? "walk" : k == "walk" ? "run" : k;
            if (!clips.ContainsKey(k) || k == curName) return;
            float sp;
            Begin(k, true, loopSpeed.TryGetValue(k, out sp) ? sp : 1f);
        }

        /// <summary>播一次（攻擊、受傷、死亡）。duration > 0 時，動作比這個秒數長就加快播放</summary>
        public void Once(string k, float duration = 0f)
        {
            if (!clips.ContainsKey(k) || curName == "dead") return;
            float len = clips[k].length;
            float speed = duration > 0f && len > duration ? len / duration : 1f;
            Begin(k, false, speed);
            oneShotLeft = len / speed;
        }

        /// <summary>從死亡（或任何動作）回到待機，例如玩家復活</summary>
        public void Restart()
        {
            oneShotLeft = 0f;
            pose = 0;
            curName = null;
            Loop("idle");
        }

        void Begin(string k, bool loop, float speed = 1f)
        {
            warp = null;
            fadeTime = FadeTime;
            // 上一個動作還在淡出就直接丟掉，目前的動作改成淡出
            if (prev.IsValid()) { graph.Disconnect(mixer, 1); prev.Destroy(); }
            if (cur.IsValid())
            {
                graph.Disconnect(mixer, 0);
                prev = cur;
                graph.Connect(prev, 0, mixer, 1);
            }
            cur = AnimationClipPlayable.Create(graph, clips[k]);
            cur.SetSpeed(speed);
            Vector2 r;
            if (loop && loopRange.TryGetValue(k, out r))
            {
                // 只播一段：自己算時間（Update 裡來回播），片段本身不前進
                rangeSpeed = speed;
                rangePhase = Random.Range(0f, (r.y - r.x) * 2f);   // 從那段裡隨機的位置開始（一群人才不會同步，第 5 批）
                cur.SetSpeed(0f);
                cur.SetTime(r.x % clips[k].length);
            }
            graph.Connect(cur, 0, mixer, 0);
            fade = prev.IsValid() ? 0f : 1f;
            ApplyWeights();
            curName = k;
            curLoop = loop;
            fading = playing; playing = k; release = 0f;
        }

        void ApplyWeights()
        {
            float w = Mathf.SmoothStep(0f, 1f, fade);
            mixer.SetInputWeight(0, w);
            mixer.SetInputWeight(1, prev.IsValid() ? 1f - w : 0f);
        }

        void Update()
        {
            if (!cur.IsValid()) return;
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.deltaTime / fadeTime);
                ApplyWeights();
                if (fade >= 1f && prev.IsValid()) { graph.Disconnect(mixer, 1); prev.Destroy(); }
            }
            if (curLoop && curName != null)
            {
                double len = clips[curName].length;
                Vector2 r;
                if (len > 0.0 && loopRange.TryGetValue(curName, out r))
                {
                    // 在 r.x～r.y 之間來回播（不會從結尾跳回開頭），到兩端先慢下來再折返，才不會抽一下（第 21 批）
                    rangePhase += Time.deltaTime * rangeSpeed;
                    float span = r.y - r.x;
                    cur.SetTime((r.x + span * (0.5f - 0.5f * Mathf.Cos(rangePhase / span * Mathf.PI))) % len);
                }
                else if (len > 0.0 && cur.GetTime() >= len) cur.SetTime(cur.GetTime() % len);
            }
            else if (oneShotLeft > 0f)
            {
                if (warp != null) { warpT += Time.deltaTime; cur.SetTime(WarpEval(warp, warpT)); }
                oneShotLeft -= Time.deltaTime;
                if (oneShotLeft <= 0f)
                {
                    if (curName == "dead") cur.Pause();          // 停在倒地的最後一格
                    else { curName = null; Loop("idle"); }
                }
            }
        }

        // ───────────────────────── 有節奏的攻擊、倒下（第 16 批） ─────────────────────────

        string playing, fading;     // 正在播、正在淡出的動作名稱（腳貼地要查表用）
        int pose;                   // 0 = 一般、1 = 跪著、2 = 躺著
        float release;              // 這次攻擊打出去的時間，過了以後可以提早收招

        /// <summary>現在播什麼、播到第幾秒，以及正在淡出的上一個動作；w = 目前動作佔多少</summary>
        public void Playing(out string a, out float ta, out string b, out float tb, out float w)
        {
            a = cur.IsValid() ? playing : null; ta = a != null ? (float)cur.GetTime() : 0f;
            b = prev.IsValid() ? fading : null; tb = b != null ? (float)prev.GetTime() : 0f;
            w = Mathf.SmoothStep(0f, 1f, fade);
        }

        /// <summary>走路、跑步的快慢跟著真正的移動速度，腳才不會在地上滑</summary>
        public void LoopRate(string k, float rate) { if (Looping(k) && !loopRange.ContainsKey(k)) cur.SetSpeed(rate); }

        /// <summary>每種攻擊動作的時間點（一格一格看出來的）：從第幾秒開始、蓄力到哪、真正打出去的那一刻、收招</summary>
        bool Beat(string k, out Vector4 b)
        {
            b = Vector4.zero;
            float len = Length(k);
            if (k == "attack") b = len > 3.1f ? new Vector4(0.50f, 1.12f, 1.29f, 1.33f) : new Vector4(0.15f, 1.35f, 1.82f, 2.95f);   // 野獸撲擊／巨人砸地
            else if (k == "cast") b = len > 2.5f ? new Vector4(0.10f, 1.20f, 1.85f, 2.60f) : new Vector4(0.15f, 0.42f, 0.72f, 1.70f); // 諾克斯／法師、祭司舉手施法
            else if (k == "slash") b = new Vector4(0.15f, 0.42f, 0.57f, 1.25f);
            else return false;
            return b.w <= len + 0.01f;
        }

        /// <summary>出招：慢慢蓄力，剛好在第 hit 秒打出去，再收招。armed = 手上有武器，優先用揮砍；snap = 揮出去那一段幾秒（0 = 自動）。沒有合適的動作回傳 false</summary>
        public bool Strike(float hit, float total, bool armed, float snap = 0f)
        {
            string[] order = armed ? new[] { "attack", "slash", "cast", "shoot", "punch" } : new[] { "attack", "cast", "shoot", "slash", "punch" };
            foreach (var k in order)
            {
                if (!Has(k)) continue;
                Vector4 b;
                if (!Beat(k, out b)) { Once(k, total); return true; }
                hit = Mathf.Max(0.12f, hit);
                total = Mathf.Max(total, hit + 0.32f);
                if (snap <= 0f) snap = Mathf.Min(0.16f, hit * 0.4f);   // 最後這一小段一口氣揮出去
                OnceWarp(k, new[] { new Vector2(0f, b.x), new Vector2((hit - snap) * 0.7f, Mathf.Lerp(b.x, b.y, 0.92f)), new Vector2(hit - snap, b.y), new Vector2(hit, b.z), new Vector2(hit + 0.10f, Mathf.Lerp(b.z, b.w, 0.12f)), new Vector2(total, b.w) });
                release = hit + 0.12f;
                return true;
            }
            return false;
        }

        /// <summary>持續放招：舉起手（狼 = 仰頭嚎叫）停在那裡輕輕動，快結束時放下。沒有合適的動作回傳 false</summary>
        public bool Channel(float total)
        {
            string k = Has("cast") ? "cast" : Has("attack") && Length("attack") < 3.1f ? "attack" : Has("lie") && Length("lie") < 1.5f ? "lie" : null;
            if (k == null) return false;
            float a, c, start, end;
            if (k == "cast" && Length(k) > 2.5f) { start = 0.10f; a = 0.95f; c = 1.35f; end = 2.40f; }
            else if (k == "cast") { start = 0.15f; a = 0.70f; c = 1.00f; end = 1.60f; }
            else if (k == "attack") { start = 0.15f; a = 0.85f; c = 1.30f; end = 0.30f; }
            else { start = 0.05f; a = 0.36f; c = 0.56f; end = 0.05f; }
            var pts = new List<Vector2> { new Vector2(0f, start), new Vector2(0.35f, a) };
            float t = 0.35f; bool up = true;
            while (t + 0.6f < total - 0.35f) { t += 0.6f; pts.Add(new Vector2(t, up ? c : a)); up = !up; }
            pts.Add(new Vector2(Mathf.Max(t + 0.1f, total), end));
            OnceWarp(k, pts.ToArray());
            return true;
        }

        const float Hold = 600f;

        /// <summary>跪下來撐著（人形才有），直到 GetUp</summary>
        public bool Kneel()
        {
            if (!Has("lie") || Length("lie") < 2.5f || curName == "dead") return false;
            var pts = new List<Vector2> { new Vector2(0f, 1.40f), new Vector2(0.35f, 1.72f) };
            for (int i = 1; i < 16; i++) pts.Add(new Vector2(0.35f + i * 0.8f, i % 2 == 1 ? 1.66f : 1.76f));
            pts.Add(new Vector2(Hold, 1.72f));
            OnceWarp("lie", pts.ToArray(), 0.15f);
            pose = 1;
            return true;
        }

        /// <summary>倒在地上（人形：跪下 → 趴倒；狼：往後仰再趴下；豬：側躺），直到 GetUp</summary>
        public bool Lie()
        {
            if (!Has("lie") || curName == "dead") return false;
            float len = Length("lie") * 0.998f;
            if (len > 2.5f) OnceWarp("lie", new[] { new Vector2(0f, pose == 1 ? 1.70f : 1.40f), new Vector2(0.22f, 1.72f), new Vector2(0.38f, 1.86f), new Vector2(0.66f, 2.32f), new Vector2(1.0f, len), new Vector2(Hold, len) }, 0.12f);
            else if (len < 1.5f) OnceWarp("lie", new[] { new Vector2(0f, 0.10f), new Vector2(0.30f, 0.45f), new Vector2(0.60f, 0.80f), new Vector2(0.85f, len), new Vector2(Hold, len) }, 0.12f);
            else OnceWarp("lie", new[] { new Vector2(0f, 0f), new Vector2(Hold, 0.05f) }, 0.28f);
            pose = 2;
            return true;
        }

        /// <summary>從跪著、躺著慢慢站起來</summary>
        public void GetUp()
        {
            if (pose == 0 || curName == "dead") return;
            float len = Length("lie");
            if (len > 2.5f && pose == 2) OnceWarp("lie", new[] { new Vector2(0f, 2.90f), new Vector2(0.35f, 2.25f), new Vector2(0.62f, 1.74f), new Vector2(0.90f, 1.42f) }, 0.12f);
            else if (len > 2.5f) OnceWarp("lie", new[] { new Vector2(0f, 1.72f), new Vector2(0.35f, 1.42f) }, 0.12f);
            else if (len < 1.5f) OnceWarp("lie", new[] { new Vector2(0f, len * 0.95f), new Vector2(0.30f, 0.86f) }, 0.12f);
            else { oneShotLeft = 0f; curName = null; Loop("idle"); fadeTime = 0.35f; }
            pose = 0;
        }

        /// <summary>被打倒：比原本的動作俐落（省掉中間站著不動的那段），回傳幾秒倒好</summary>
        public float Die()
        {
            float len = Length("dead") * 0.998f;
            if (pose == 2) { OnceWarp("dead", new[] { new Vector2(0f, len), new Vector2(0.3f, len) }, 0.05f); return 0.3f; }
            if (len < 2.5f) { Once("dead"); fadeTime = 0.12f; return Mathf.Min(len, 1.2f); }
            OnceWarp("dead", new[] { new Vector2(0f, 0.05f), new Vector2(0.20f, 0.26f), new Vector2(0.45f, 1.45f), new Vector2(0.70f, 1.74f), new Vector2(0.85f, 1.88f), new Vector2(1.12f, 2.32f), new Vector2(1.45f, len) }, 0.10f);
            return 1.45f;
        }

        /// <summary>
        /// 被打到：很快縮一下，再慢慢站直。原本的「受傷」動作會一路往後走 1.3 公尺，播完又瞬間回到原位，
        /// 只有前 0.22 秒腳是站在原地的，所以只來回播那一段
        /// </summary>
        public bool Flinch()
        {
            if (!Has("hurt") || curName == "dead" || pose != 0) return false;
            OnceWarp("hurt", new[] { new Vector2(0f, 0.02f), new Vector2(0.07f, 0.20f), new Vector2(0.16f, 0.22f), new Vector2(0.42f, 0.02f) }, 0.06f);
            return true;
        }

        /// <summary>已經打出去、正在收招</summary>
        public bool Recovering { get { return release > 0f && warp != null && warpT > release; } }
        /// <summary>正在爬起來</summary>
        public bool Rising { get { return pose == 0 && curName == "lie"; } }

        /// <summary>中途停下攻擊、施法的動作（要走路了、被打斷），下一個 Loop 會接著混合過去</summary>
        public void Stop() { if (curLoop || curName == "dead" || pose != 0) return; oneShotLeft = 0f; curName = null; warp = null; }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
