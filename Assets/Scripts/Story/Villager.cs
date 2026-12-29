using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 會走動的村民（第 28 批）：照時段走固定的地方，繞開房子、攤位、玩家和其他人；
    /// 玩家走近就停下來轉過去，說完話繼續走。該在屋子裡的時候走到門口就進去。
    /// </summary>
    public class Villager : MonoBehaviour
    {
        public static readonly List<Villager> All = new List<Villager>();
        public StoryFolk who;
        /// <summary>在屋子裡（看不到、不能說話）</summary>
        public bool Inside { get; private set; }
        /// <summary>這一段時間總共走了多遠（測試用）</summary>
        public float Walked { get; private set; }
        public bool Moving { get; private set; }
        public string Bubble; public float BubbleLeft;
        public Vector3 HeadPos { get { return transform.position + Vector3.up * (pose != null ? pose.High : who.height + 0.4f); } }
        /// <summary>正在跟玩家說話</summary>
        public bool Talking;
        /// <summary>正在演出（第 31 批）：不照平常的作息走，站在戲裡安排的地方</summary>
        public bool Acting { get; private set; }
        Vector3? goal; float pace;

        const float Body = 0.42f, Near = 1.15f;     // 身體半徑；跟玩家中心至少隔多遠
        MonsterAnim anim; TalkPose pose; NpcShop npc; Transform man; CapsuleCollider col;
        readonly Obstacles.Detour way = new Obstacles.Detour { maxNodes = 40000 };
        DayPart part; int at; float wait, stuck, quiet; bool started, chatted;
        string playing;

        public static Villager Of(string id) { foreach (var v in All) if (v.who.id == id) return v; return null; }

        public static Villager Create(Transform world, StoryFolk f, DayPart part)
        {
            var go = new GameObject("Villager_" + f.id);
            go.transform.SetParent(world, false);
            var v = go.AddComponent<Villager>();
            v.who = f; v.part = part;
            v.col = go.AddComponent<CapsuleCollider>(); v.col.center = new Vector3(0f, f.height * 0.5f, 0f); v.col.height = f.height; v.col.radius = 0.5f;
            v.npc = go.AddComponent<NpcShop>(); v.npc.npcId = "folk_" + f.id; v.npc.npcName = f.name; v.npc.kind = NpcKind.Story;
            var spot = go.AddComponent<ChapterSpot>(); spot.hint = "跟" + f.name + "說話"; spot.use = () => StoryTown.TalkTo(f, v);
            v.man = CharacterModels.Spawn(f.model, go.transform, f.height);
            if (v.man != null)
            {
                Dress(v.man, f);
                v.anim = v.man.GetComponentInChildren<MonsterAnim>();
                v.pose = TalkPose.Attach(v.man, f.name);
                if (v.anim != null) { v.anim.SetLoopSpeed("walk", Mathf.Clamp(f.speed / (1.45f * f.height / CharacterModels.Height), 0.6f, 1.5f)); v.anim.SetLoopSpeed("run", Mathf.Clamp(f.speed / (3.6f * f.height / CharacterModels.Height), 0.7f, 1.4f)); }
            }
            BlobShadow.Attach(go.transform, f.height * 0.42f);
            v.Place();
            return v;
        }

        /// <summary>換一張貼圖（米可用小麥的模型，衣服顏色不同）</summary>
        public static void Dress(Transform man, StoryFolk f)
        {
            if (string.IsNullOrEmpty(f.skin)) return;
            var tex = Resources.Load<Texture2D>("Meshy/" + f.skin + "/" + f.skin + "_albedo");
            if (tex == null) return;
            foreach (var r in man.GetComponentsInChildren<Renderer>()) { var ms = r.materials; foreach (var m in ms) m.mainTexture = tex; }
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        StoryFolk.Act[] Plan { get { return who.Plan(part); } }

        /// <summary>直接放到這個時段該在的地方（剛進地圖、玩家看不到的時候）</summary>
        void Place()
        {
            started = true;
            var p = Plan;
            if (p == null) { Hide(true); transform.position = who.door; return; }
            Hide(false);
            at = Random.Range(0, p.Length);
            Vector3 q = new Vector3(p[at].x, 0f, p[at].z);
            transform.position = Obstacles.PushOut(q);
            transform.rotation = Quaternion.Euler(0f, p[at].yaw, 0f);
            wait = p[at].wait * Random.Range(0.2f, 0.8f); chatted = true;
            Play("idle");
        }

        /// <summary>演出：站到 at，面向 yaw</summary>
        public void Act(Vector3 at, float yaw)
        {
            Acting = true; goal = null; BubbleLeft = 0f; Hide(false);
            transform.position = at; transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Play("idle");
        }
        /// <summary>演出：走過去</summary>
        public void ActGo(Vector3 to, float speed) { Acting = true; goal = to; pace = speed; }
        /// <summary>演完了：回到這個時段該在的地方</summary>
        public void ActEnd(bool snap) { Acting = false; goal = null; at = 0; wait = 0f; chatted = true; if (snap) Place(); }
        /// <summary>時間直接跳過去：馬上換到新的位置</summary>
        public void Snap(DayPart p) { part = p; if (!Acting) Place(); }

        void Hide(bool on)
        {
            Inside = on;
            if (man != null) man.gameObject.SetActive(!on);
            foreach (Transform t in transform) if (t != man) t.gameObject.SetActive(!on);
            npc.enabled = !on; col.enabled = !on;
            if (!on) playing = null;
        }

        /// <summary>時段變了：看得到的就走過去，看不到的直接換位置</summary>
        public void Change(DayPart p)
        {
            if (p == part) return;
            if (Acting) { part = p; return; }
            part = p; at = 0; wait = 0f; chatted = false;
            var pl = PlayerController.Instance;
            bool seen = pl != null && !Rooms.Here(pl.transform.position) && (pl.transform.position - transform.position).sqrMagnitude < 28f * 28f;
            if (!seen) { Place(); return; }
            if (Plan != null && Inside) { transform.position = who.door; Hide(false); }
        }

        void Play(string k)
        {
            if (anim == null || playing == k) return;
            if (!anim.Has(k)) k = k == "run" && anim.Has("walk") ? "walk" : "idle";
            if (playing == k) return;
            playing = k; anim.Loop(k);
        }

        public void Say(string text, float sec = 3.2f)
        {
            Bubble = text; BubbleLeft = sec;
            TalkPose.Chat(transform, text);
        }

        /// <summary>轉過去看玩家</summary>
        public void Look(Vector3 to, float dt)
        {
            Vector3 d = to - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 420f * dt);
        }

        void Update()
        {
            if (!started) return;
            float dt = Time.deltaTime;
            BubbleLeft -= dt; quiet -= dt; Moving = false;
            if (Acting)
            {
                if (goal == null) { Play("idle"); return; }
                Vector3 g = goal.Value - transform.position; g.y = 0f;
                if (g.magnitude < 0.1f) { goal = null; return; }
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(g), 640f * dt);
                transform.position += g.normalized * Mathf.Min(g.magnitude, pace * dt * Mathf.Clamp((110f - Vector3.Angle(transform.forward, g)) / 75f, 0.08f, 1f));
                Play(pace > 2.6f ? "run" : "walk");
                return;
            }
            if (Inside) return;
            var p = PlayerController.Instance;
            Vector3 me = transform.position, hero = p != null ? p.transform.position : Vector3.one * 999f;
            float far = new Vector2(hero.x - me.x, hero.z - me.z).magnitude;

            if (Talking) { Look(hero, dt); Play("idle"); return; }
            // 玩家站到旁邊、面對著他：停下來看他
            bool facing = p != null && Vector3.Dot(p.transform.forward, (me - hero).normalized) > 0.2f;
            if (far < 2.3f && facing && !TitleScreen.Active) { Look(hero, dt); Play("idle"); return; }

            var plan = Plan;
            Vector3 to; float yaw = 180f; bool home = plan == null;
            if (home) to = who.door; else { at = Mathf.Clamp(at, 0, plan.Length - 1); to = new Vector3(plan[at].x, 0f, plan[at].z); yaw = plan[at].yaw; }
            float left = new Vector2(to.x - me.x, to.z - me.z).magnitude;
            if (left < 0.45f || (stuck > 2.5f && left < 2.2f))
            {
                stuck = 0f;
                if (home) { Hide(true); return; }
                if (!chatted)
                {
                    chatted = true; wait = plan[at].wait;
                    if (plan[at].say != null && quiet <= 0f && far < 24f && !StageStory.Active) { Say(plan[at].say); quiet = 9f; }
                }
                if (wait > 0f) { wait -= dt; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 240f * dt); Play("idle"); return; }
                at = (at + 1) % plan.Length; chatted = false;
                return;
            }
            Vector3 q = Obstacles.Step(me, to, who.speed * dt, way);
            // 不穿過玩家和其他人：擋在前面就從旁邊繞
            q = Keep(q, hero, Near, dt);
            foreach (var o in PlayerController.Members) if (o != null && !o.Mine) q = Keep(q, o.transform.position, Near, dt);      // 夥伴（第 31 批）
            foreach (var o in All) if (o != this && !o.Inside) q = Keep(q, o.transform.position, Body * 2f, dt);
            if (Obstacles.Blocked(q, 0.4f)) q = me;
            Vector3 d = q - me; d.y = 0f;
            float turn = d.sqrMagnitude > 1e-8f ? Vector3.Angle(transform.forward, d) : 0f;      // 先轉身再走，不會側著滑出去（第 31 批）
            if (turn > 35f) d *= Mathf.Clamp((110f - turn) / 75f, 0.08f, 1f);
            d = Vector3.ClampMagnitude(d, who.speed * 1.4f * dt); q = me + d;      // 被人擠到也是慢慢讓開，不會一下子跳走
            float moved = d.magnitude;
            Walked += moved;
            stuck = moved < who.speed * dt * 0.3f ? stuck + dt : Mathf.Max(0f, stuck - dt);
            if (stuck > 6f && !home) { at = (at + 1) % plan.Length; stuck = 0f; chatted = false; }     // 真的過不去：換下一個地方
            transform.position = new Vector3(q.x, 0f, q.z);
            if (moved > who.speed * dt * 0.03f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 480f * dt); Play(who.speed > 2.6f ? "run" : "walk"); Moving = true; }
            else Play("idle");
        }

        /// <summary>離 c 至少 r 公尺；正對著走過去時往右邊讓</summary>
        Vector3 Keep(Vector3 q, Vector3 c, float r, float dt)
        {
            float x = q.x - c.x, z = q.z - c.z, d = Mathf.Sqrt(x * x + z * z);
            if (d >= r || d < 0.001f) return q;
            Vector3 n = new Vector3(x / d, 0f, z / d), side = new Vector3(n.z, 0f, -n.x);
            return new Vector3(c.x, 0f, c.z) + n * r + side * who.speed * dt * 0.8f;
        }

        /// <summary>玩家要走到 q：碰到村民就沿著邊滑開（PlayerAction.MoveFree 呼叫）</summary>
        public static Vector3 Bump(Vector3 q)
        {
            foreach (var v in All)
            {
                if (v.Inside) continue;
                float x = q.x - v.transform.position.x, z = q.z - v.transform.position.z, d = Mathf.Sqrt(x * x + z * z), r = Body * 2f;
                if (d >= r) continue;
                if (d < 0.01f) { x = 0f; z = -1f; d = 1f; }
                q = new Vector3(v.transform.position.x + x / d * r, q.y, v.transform.position.z + z / d * r);
            }
            return q;
        }
    }
}
