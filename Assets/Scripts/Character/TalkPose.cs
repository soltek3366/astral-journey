using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 說話時的動作（第 19 批）：看台詞的意思選手勢——攤手、指前面、手放胸口、想事情、搖頭、握拳、鞠躬、揮手、抬頭看天空……
    /// 同一個人不會連續用一樣的，長的句子中間會換動作。沒在說話的人轉頭看著說話的人，偶爾點點頭。
    /// 直接加在待機動畫上面，每個人形角色都能用；手上拿著武器時用另一隻手。
    /// </summary>
    [DefaultExecutionOrder(-48)]   // 動畫、貼地、跑步姿勢之後
    public class TalkPose : MonoBehaviour
    {
        public enum G { None, Explain, Open, Point, Think, Heart, Shrug, Refuse, Fist, Sad, Surprise, Wave, Bow, Cheer, Scratch, Sky, Proud, Threat, Offer, Nod }

        static readonly List<TalkPose> all = new List<TalkPose>();

        string who;
        WeaponGrip[] grip = new WeaponGrip[2];
        readonly Transform[] arm = new Transform[2], fore = new Transform[2], hand = new Transform[2];
        readonly List<Transform> spine = new List<Transform>();
        Transform neck, head;
        Transform[] bones;
        Quaternion[] was, wrote;
        bool written;
        /// <summary>右手拿著東西（莉娜的提燈），不要動</summary>
        public bool KeepRight;

        // 目標和現在的姿勢：x = 往身體外側、y = 上、z = 前。用彈簧追上去，動作才會有輕重
        class Arm { public Vector3 up, fore, palm, fing, vUp, vFore, vPalm, vFing; public float w, vw; }
        class Aim { public Vector3 up, fore, palm, fing; public float w; }
        readonly Arm[] now = { new Arm(), new Arm() };
        readonly Aim[] aim = { new Aim(), new Aim() };
        Vector3 body, bodyV, bodyTo, face, faceV, faceTo;   // 身體、頭：x = 低頭、y = 轉頭、z = 歪頭

        // 這一句話
        int line = -1;
        string said;
        readonly List<G> plan = new List<G>();
        float t, segment = 2.4f, chatLeft, nodIn = 1.5f, nodT = -1f, clock;
        G last, last2;
        int main;                      // 這個手勢用哪一隻手

        /// <summary>現在做的手勢（測試用）</summary>
        public G Now { get; private set; }
        public string Who { get { return who; } }
        /// <summary>頭頂離腳底多高（Q 版的頭很大：頭的骨頭大約在一半的高度），對話泡泡用（第 25 批）</summary>
        public float High { get { return head != null ? (head.position.y - transform.position.y) * 1.85f + 0.35f : 2.6f; } }
        /// <summary>手臂用了多少手勢（0～1，測試用）</summary>
        public float Weight { get { return Mathf.Max(now[0].w, now[1].w); } }

        public static TalkPose Attach(Transform model, string who)
        {
            if (model == null) return null;
            var p = model.GetComponent<TalkPose>();
            if (p != null) { p.who = who; return p; }
            p = model.gameObject.AddComponent<TalkPose>();
            p.who = who;
            if (p.Find()) return p;
            Destroy(p);
            return null;
        }

        /// <summary>正在說話的人；新故事的艾倫就是主角自己（身上的名字是「旅人」，第 31 批）</summary>
        static string Speaking { get { return StoryMode.On && StageStory.Speaker == StoryMode.Hero ? "旅人" : StageStory.Speaker; } }

        /// <summary>這個人的說話動作；沒有就是 null</summary>
        public static TalkPose Of(string who) { foreach (var p in all) if (p.who == who) return p; return null; }

        void OnEnable() { all.Add(this); clock = Random.Range(0f, 20f); }
        void OnDisable() { all.Remove(this); }

        bool Find()
        {
            foreach (var x in GetComponentsInChildren<Transform>())
            {
                string n = x.name;
                int k = n.LastIndexOf(':');
                if (k >= 0) n = n.Substring(k + 1);
                if (n == "Spine" || n == "Spine1" || n == "Spine2" || n == "Spine01" || n == "Spine02") spine.Add(x);
                else if (n == "Neck" || n == "neck") neck = x;
                else if (n == "Head") head = x;
                else for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "Left" : "Right";
                    if (n == side + "Arm") arm[i] = x; else if (n == side + "ForeArm") fore[i] = x; else if (n == side + "Hand") hand[i] = x;
                }
            }
            grip[0] = WeaponGrip.Of(transform, true); grip[1] = WeaponGrip.Of(transform, false);
            var l = new List<Transform>(spine) { neck, head, arm[0], arm[1], fore[0], fore[1], hand[0], hand[1] };
            if (spine.Count == 0 || l.Contains(null) || grip[0] == null || grip[1] == null) return false;
            bones = l.ToArray();
            was = new Quaternion[bones.Length]; wrote = new Quaternion[bones.Length];
            return true;
        }

        // ───────────────────────── 選手勢 ─────────────────────────

        static bool Any(string s, params string[] keys) { foreach (var k in keys) if (s.Contains(k)) return true; return false; }

        /// <summary>這句話適合的手勢，越前面越適合</summary>
        public static List<G> Fit(string s)
        {
            var l = new List<G>();
            if (Any(s, "謝謝", "多謝", "對不起", "抱歉", "拜託")) { l.Add(G.Bow); l.Add(G.Heart); }
            if (Any(s, "再見", "早安", "歡迎", "去吧", "走吧", "回來了")) { l.Add(G.Wave); l.Add(G.Offer); }
            if (Any(s, "！！", "不准", "不會放手", "回去吧", "別想", "可惡")) { l.Add(G.Threat); l.Add(G.Fist); }
            if (Any(s, "哈哈", "太好了", "終於", "想起來了", "一個字都沒忘", "成功")) { l.Add(G.Cheer); l.Add(G.Proud); }
            if (Any(s, "星星", "天空", "天上", "星核", "碎片", "你看", "看到")) { l.Add(G.Sky); l.Add(G.Point); }
            if (Any(s, "忘記", "忘了", "想不起", "答不出", "奇怪", "分不出")) { l.Add(G.Scratch); l.Add(G.Think); }
            if (Any(s, "難過", "哭", "沒有醒來", "離開", "不在了", "害怕", "好痛", "認輸") || s.StartsWith("……")) { l.Add(G.Sad); l.Add(G.Heart); }
            if (Any(s, "好大", "好快", "咦", "什麼！", "……！")) { l.Add(G.Surprise); l.Add(G.Open); }
            if (Any(s, "一定", "保證", "我會", "記住", "約定", "加油", "先讓")) { l.Add(G.Fist); l.Add(G.Heart); }
            if (Any(s, "？")) { l.Add(G.Shrug); l.Add(G.Think); l.Add(G.Offer); }
            if (Any(s, "不是", "沒有", "不能", "不會", "不用", "別")) { l.Add(G.Refuse); l.Add(G.Explain); }
            if (Any(s, "往", "那裡", "前面", "就在", "東邊", "森林", "港口", "山")) l.Add(G.Point);
            if (Any(s, "我")) l.Add(G.Heart);
            if (Any(s, "你")) l.Add(G.Offer);
            l.Add(G.Explain); l.Add(G.Open); l.Add(G.Nod); l.Add(G.Proud);
            return l;
        }

        G Choose(string s, int salt)
        {
            var l = Fit(s);
            l.RemoveAll(g => g == last || g == last2);
            G pick = l.Count == 0 ? G.Explain : l[l.Count > 2 && salt % 3 == 2 ? 1 : 0];
            last2 = last; last = pick;
            return pick;
        }

        void Begin(string s, int salt)
        {
            said = s; t = 0f;
            plan.Clear();
            int n = Mathf.Clamp(1 + s.Length / 17, 1, 4);   // 長的句子換好幾個動作
            for (int i = 0; i < n; i++)
            {
                int from = s.Length * i / n;
                plan.Add(Choose(s.Substring(from, s.Length * (i + 1) / n - from), salt + i));
            }
            segment = Mathf.Clamp(s.Length / 32f / n + 0.9f, 1.7f, 2.6f);
            SetHand();
        }

        /// <summary>城鎮裡的店家：走近、打開商店時說一句話</summary>
        public static void Chat(Transform npc, string s)
        {
            var p = npc != null ? npc.GetComponentInChildren<TalkPose>() : null;
            if (p == null || p.chatLeft > 0f && p.said == s) return;
            p.chatLeft = 6.5f;
            p.Begin(s, Time.frameCount);
        }

        /// <summary>指定手勢（測試、拍照用）</summary>
        public void Show(G g) { said = ""; plan.Clear(); plan.Add(g); t = 0f; segment = 3f; chatLeft = 3f; SetHand(); }

        void SetHand()
        {
            bool right = Free(1), left = Free(0);
            main = right && left ? (Random.value < 0.62f ? 1 : 0) : right ? 1 : 0;
        }

        bool Free(int i) { return !grip[i].enabled && !(i == 1 && KeepRight); }

        // ───────────────────────── 每一格 ─────────────────────────

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            clock += dt;
            foreach (var a in aim) a.w = 0f;
            bodyTo = faceTo = Vector3.zero;
            Now = G.None;

            bool story = StageStory.Active, mine = story && Speaking == who;
            if (mine && (line != StageStory.Index || said == null)) { line = StageStory.Index; Begin(StageStory.Full, line); }
            if (!mine) { line = -1; if (story || chatLeft <= 0f) said = null; }
            chatLeft = Mathf.Max(0f, chatLeft - dt);
            if (said != null && (mine || chatLeft > 0f))
            {
                t += dt;
                int k = Mathf.FloorToInt(t / segment);
                if (k < plan.Count)
                {
                    if (k != Mathf.FloorToInt((t - dt) / segment)) SetHand();
                    Now = plan[k];
                    Make(Now, t - k * segment);
                }
                else if (mine && t > plan.Count * segment + 3f) { t = 0f; plan.Clear(); plan.Add(Choose(said, line + 1)); segment = 2.4f; SetHand(); }   // 玩家還沒按下一句：過一下再換個小動作
                Look(Nearest(), 0.7f);
            }
            else if (story) Listen(dt);

            Move(dt);
            Apply();
        }

        /// <summary>聽別人說話：看著他，偶爾點頭</summary>
        void Listen(float dt)
        {
            var o = Of(Speaking);
            if (o != null) Look(o.transform, 1f);
            else faceTo.x += 3f;   // 旁白、回憶：低頭聽
            nodIn -= dt;
            if (nodIn <= 0f && nodT < 0f && o != null) { nodT = 0f; nodIn = Random.Range(2.2f, 4.5f); }
            if (nodT < 0f) return;
            nodT += dt;
            faceTo.x += 9f * Mathf.Sin(nodT * 9f) * Mathf.Clamp01(1.1f - nodT);
            if (nodT > 1.1f) nodT = -1f;
        }

        Transform Nearest()
        {
            Transform best = null; float d = 9f;
            foreach (var p in all) { if (p == this) continue; float k = (p.transform.position - transform.position).magnitude; if (k < d) { d = k; best = p.transform; } }
            return best;
        }

        void Look(Transform o, float k)
        {
            if (o == null) return;
            Vector3 d = transform.InverseTransformDirection(o.position - transform.position);
            float y = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -50f, 50f) * k;
            faceTo.y += y * 0.8f;
            bodyTo.y += y * 0.22f;
        }

        void Set(int i, Vector3 up, Vector3 fo, Vector3 palm, Vector3? fing = null, float w = 1f)
        {
            if (!Free(i)) return;
            var a = aim[i];
            a.up = up.normalized; a.fore = fo.normalized; a.palm = palm.normalized; a.fing = (fing ?? fo).normalized; a.w = w;
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>每個手勢的樣子；u = 做了幾秒</summary>
        void Make(G g, float u)
        {
            int m = main, o = 1 - main;
            float side = m == 1 ? 1f : -1f;
            float beat = Mathf.Sin(u * 7.2f) * Mathf.Exp(-u * 0.45f), slow = Mathf.Sin(u * 3.1f);   // 說話的節奏：越來越輕
            bool both = Free(o);
            switch (g)
            {
                case G.Explain:
                    Set(m, V(0.28f, -0.82f, 0.45f), V(0.42f + 0.14f * slow, 0.30f + 0.20f * beat, 0.80f), V(0f, 1f, 0.15f));
                    faceTo += V(3f * beat, 0f, 3f * side); bodyTo += V(2f, 5f * side * slow, 0f);
                    break;
                case G.Open:
                    for (int i = 0; i < 2; i++) Set(i, V(0.42f, -0.78f, 0.36f), V(0.62f + 0.12f * beat, 0.34f + 0.14f * beat, 0.66f), V(-0.1f, 1f, 0.1f));
                    faceTo += V(-2f + 2.5f * beat, 0f, 0f); bodyTo += V(-2f, 0f, 0f);
                    break;
                case G.Point:
                {
                    float k = Mathf.Clamp01(u / 0.22f);
                    Set(m, V(0.16f, -0.30f, 0.92f * k + 0.1f), V(0.02f, 0.06f + 0.05f * beat, 1f), V(0f, -1f, 0f));
                    faceTo += V(1f, 0f, 0f); bodyTo += V(4f, -9f * side, 0f);
                    break;
                }
                case G.Think:
                    Set(m, V(0.02f, -0.62f, 0.72f), V(-0.42f, 0.86f, 0.12f), V(-0.35f, 0.1f, -0.9f), V(-0.5f, 0.75f, -0.35f));
                    Set(o, V(0.12f, -0.88f, 0.40f), V(-0.86f, 0.12f, 0.45f), V(0f, 0.9f, -0.4f));
                    faceTo += V(7f + 1.5f * slow, 0f, -9f * side); bodyTo += V(3f, 0f, -2f * side);
                    break;
                case G.Heart:
                    Set(m, V(0.22f, -0.86f, 0.42f), V(-0.84f, 0.34f + 0.05f * beat, 0.42f), V(-0.3f, 0f, -0.95f), V(-0.95f, 0.25f, 0.05f));
                    faceTo += V(5f + 1.5f * slow, 0f, 4f * side); bodyTo += V(2f, 0f, 0f);
                    break;
                case G.Shrug:
                {
                    float k = Mathf.Clamp01(u / 0.3f) * (0.55f + 0.45f * Mathf.Clamp01((1.5f - u) * 2f));
                    for (int i = 0; i < 2; i++) Set(i, V(0.42f, -0.86f, 0.12f), V(0.80f, 0.30f + 0.25f * k, 0.44f), V(0f, 1f, 0.1f), V(0.9f, 0.05f, 0.4f));
                    faceTo += V(1f, 0f, 9f * side); bodyTo += V(-3f * k, 0f, 2f * side);
                    break;
                }
                case G.Refuse:
                    Set(m, V(0.30f, -0.52f, 0.72f), V(0.05f + 0.42f * Mathf.Sin(u * 8f) * Mathf.Exp(-u * 0.6f), 0.62f, 0.66f), V(0f, 0.1f, 1f), V(0.1f, 0.95f, 0.2f));
                    faceTo += V(1f, 15f * Mathf.Sin(u * 7.5f) * Mathf.Exp(-u * 0.9f), 0f); bodyTo += V(-2f, 0f, 0f);
                    break;
                case G.Fist:
                    Set(m, V(0.22f, -0.60f, 0.70f), V(-0.10f, 0.88f + 0.10f * beat, 0.46f - 0.25f * beat), V(-0.9f, 0f, -0.4f));
                    faceTo += V(2f + 4f * beat, 0f, 0f); bodyTo += V(3f, -5f * side, 0f);
                    break;
                case G.Sad:
                    for (int i = 0; i < 2; i++) Set(i, V(0.10f, -0.95f, 0.26f), V(-0.50f, -0.42f, 0.70f), V(-0.4f, 0.2f, -0.9f), V(-0.8f, -0.35f, 0.4f), 0.9f);
                    faceTo += V(17f + 1.5f * slow, 4f * slow, 3f * side); bodyTo += V(8f, 0f, 0f);
                    break;
                case G.Surprise:
                {
                    float k = Mathf.Exp(-Mathf.Max(0f, u - 0.7f) * 1.6f);
                    for (int i = 0; i < 2; i++) Set(i, V(0.45f, -0.45f - 0.3f * (1f - k), 0.72f), V(0.22f, 0.35f + 0.55f * k, 0.42f), V(0f, 0.1f, 1f), V(0.15f, 0.95f, 0.1f), 0.35f + 0.65f * k);
                    faceTo += V(-7f * k, 0f, 0f); bodyTo += V(-10f * k, 0f, 0f);
                    break;
                }
                case G.Wave:
                    Set(m, V(0.80f, 0.12f, 0.45f), V(0.20f + 0.45f * Mathf.Sin(u * 9.5f), 0.95f, 0.20f), V(0f, 0f, 1f));
                    faceTo += V(-1f, 0f, 6f * side); bodyTo += V(0f, 0f, 2.5f * side);
                    break;
                case G.Bow:
                {
                    float k = Mathf.Sin(Mathf.Clamp01(u / 1.7f) * Mathf.PI);
                    Set(m, V(0.18f, -0.88f, 0.42f), V(-0.84f, 0.26f, 0.45f), V(-0.3f, 0f, -0.95f), V(-0.95f, 0.15f, 0.1f));
                    faceTo += V(16f * k, 0f, 0f); bodyTo += V(27f * k, 0f, 0f);
                    break;
                }
                case G.Cheer:
                {
                    float k = Mathf.Abs(Mathf.Sin(u * 5.4f)) * Mathf.Exp(-u * 0.35f);
                    for (int i = 0; i < 2; i++) if (i == m || both) Set(i, V(0.62f, 0.25f + 0.5f * k, 0.42f), V(0.12f, 0.95f, 0.16f), V(-0.7f, 0f, 0.7f));
                    faceTo += V(-5f, 0f, 3f * slow); bodyTo += V(-5f - 3f * k, 0f, 0f);
                    break;
                }
                case G.Scratch:
                    Set(m, V(0.88f, 0.18f, 0.34f), V(-0.40f + 0.06f * Mathf.Sin(u * 15f), 0.88f, -0.10f), V(-0.8f, -0.2f, -0.3f), V(-0.75f, 0.55f, -0.2f));
                    faceTo += V(6f, 0f, -8f * side); bodyTo += V(0f, 0f, -2f * side);
                    break;
                case G.Sky:
                    Set(m, V(0.36f, 0.42f, 0.82f), V(0.16f + 0.10f * slow, 0.86f, 0.50f), V(-0.2f, 0.4f, -0.8f));
                    faceTo += V(-17f, 6f * side, 0f); bodyTo += V(-5f, 5f * side, 0f);
                    break;
                case G.Proud:
                    for (int i = 0; i < 2; i++) if (i == m || both) Set(i, V(0.74f, -0.66f, -0.10f), V(-0.72f, -0.40f, 0.42f), V(-0.9f, 0f, -0.3f), V(-0.55f, -0.55f, 0.5f));
                    faceTo += V(-4f + 2f * beat, 0f, 3f * slow); bodyTo += V(-4f, 0f, 0f);
                    break;
                case G.Threat:
                {
                    float k = Mathf.Clamp01(u / 0.35f);
                    Set(m, V(0.62f, -0.12f, 0.72f), V(Mathf.Lerp(-0.5f, 0.55f, k * k * (3f - 2f * k)), 0.22f, 0.80f), V(0f, -0.8f, 0.5f));
                    faceTo += V(5f + 3f * beat, 0f, 0f); bodyTo += V(10f, 8f * side * (1f - 2f * k), 0f);
                    break;
                }
                case G.Offer:
                    Set(m, V(0.16f, -0.52f, 0.82f), V(0.06f, 0.12f + 0.06f * slow, 1f), V(0f, 1f, 0f));
                    faceTo += V(3f, 0f, 5f * side); bodyTo += V(5f, -5f * side, 0f);
                    break;
                case G.Nod:
                    Set(m, V(0.24f, -0.90f, 0.32f), V(0.24f, 0.05f + 0.10f * beat, 0.95f), V(-0.8f, 0.4f, 0f), null, 0.8f);
                    faceTo += V(4f + 10f * Mathf.Max(0f, Mathf.Sin(u * 6.2f)) * Mathf.Exp(-u * 0.5f), 0f, 0f);
                    break;
            }
        }

        static void Spring(ref Vector3 x, ref Vector3 v, Vector3 to, float hz, float damp, float dt)
        {
            float w = 2f * Mathf.PI * hz;
            for (int i = 0; i < 2; i++) { v += (w * w * (to - x) - 2f * damp * w * v) * dt * 0.5f; x += v * dt * 0.5f; }
        }

        void Move(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var a = now[i]; var b = aim[i];
                if (b.w > 0f)
                {
                    if (a.w < 0.02f)   // 手從身體旁邊舉起來
                    {
                        a.up = V(0.25f, -1f, 0.05f); a.fore = V(0.10f, -0.95f, 0.25f); a.palm = V(-1f, 0f, 0f); a.fing = V(0f, -1f, 0.2f);
                        a.vUp = a.vFore = a.vPalm = a.vFing = Vector3.zero;
                    }
                    Spring(ref a.up, ref a.vUp, b.up, 1.9f, 0.72f, dt);
                    Spring(ref a.fore, ref a.vFore, b.fore, 2.3f, 0.66f, dt);
                    Spring(ref a.palm, ref a.vPalm, b.palm, 2.2f, 0.85f, dt);
                    Spring(ref a.fing, ref a.vFing, b.fing, 2.4f, 0.70f, dt);
                }
                a.w = Mathf.MoveTowards(a.w, b.w, dt * (b.w > a.w ? 4.2f : 2.6f));
            }
            Spring(ref body, ref bodyV, bodyTo, 1.5f, 0.80f, dt);
            Spring(ref face, ref faceV, faceTo, 2.2f, 0.78f, dt);
        }

        void Apply()
        {
            // 這一幀動畫沒有重新擺骨頭（打擊停頓）：先還原，角度才不會越加越多
            if (written) for (int i = 0; i < bones.Length; i++) if (IdlePose.Same(bones[i].localRotation, wrote[i])) bones[i].localRotation = was[i];
            written = false;
            if (now[0].w <= 0.001f && now[1].w <= 0.001f && body.sqrMagnitude < 0.01f && face.sqrMagnitude < 0.01f) return;
            for (int i = 0; i < bones.Length; i++) was[i] = bones[i].localRotation;

            Transform r = transform;
            foreach (var b in spine) Twist(b, body / spine.Count);
            Twist(neck, face * 0.45f);
            Twist(head, face * 0.55f);
            for (int i = 0; i < 2; i++)
            {
                var a = now[i];
                if (a.w <= 0.001f) continue;
                float w = Mathf.SmoothStep(0f, 1f, a.w), s = i == 1 ? 1f : -1f;
                Vector3 up = World(a.up, s), fo = World(a.fore, s), pa = World(a.palm, s), fi = World(a.fing, s);
                Turn(arm[i], fore[i].position - arm[i].position, up, w);
                Turn(fore[i], hand[i].position - fore[i].position, fo, w);
                // 手心的方向：前臂轉一半、手腕轉一半，袖子才不會扭成一團
                Vector3 axis = (hand[i].position - fore[i].position).normalized;
                Vector3 p0 = Vector3.ProjectOnPlane(grip[i].Palm, axis), p1 = Vector3.ProjectOnPlane(pa, axis);
                if (p0.sqrMagnitude > 0.001f && p1.sqrMagnitude > 0.001f) fore[i].rotation = Quaternion.AngleAxis(Vector3.SignedAngle(p0, p1, axis) * 0.5f * w, axis) * fore[i].rotation;
                Turn(hand[i], grip[i].Fingers, Vector3.Slerp(axis, fi, 0.75f), w);
                Vector3 f = grip[i].Fingers;
                p0 = Vector3.ProjectOnPlane(grip[i].Palm, f); p1 = Vector3.ProjectOnPlane(pa, f);
                if (p0.sqrMagnitude > 0.001f && p1.sqrMagnitude > 0.001f) hand[i].rotation = Quaternion.AngleAxis(Vector3.SignedAngle(p0, p1, f) * w, f) * hand[i].rotation;
            }
            for (int i = 0; i < bones.Length; i++) wrote[i] = bones[i].localRotation;
            written = true;
        }

        Vector3 World(Vector3 v, float side) { return transform.right * (v.x * side) + transform.up * v.y + transform.forward * v.z; }

        void Twist(Transform b, Vector3 e)
        {
            b.rotation = Quaternion.AngleAxis(e.y, transform.up) * Quaternion.AngleAxis(e.x, transform.right) * Quaternion.AngleAxis(-e.z, transform.forward) * b.rotation;
        }

        static void Turn(Transform b, Vector3 from, Vector3 to, float w)
        {
            if (to.sqrMagnitude < 0.0001f) return;
            b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), w) * b.rotation;
        }
    }
}
