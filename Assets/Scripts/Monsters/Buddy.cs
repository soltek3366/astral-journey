using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 跟著旅人走的小噗嚕「布丁」（第 24 批）：不會打架、不會受傷，也沒有技能。
    /// 平常跟在後面，附近有敵人就躲遠一點發抖；魔王戰時躲到場邊；偶爾說一句話（頭上的小泡泡）。
    /// </summary>
    public class Buddy : MonoBehaviour
    {
        public static Buddy Now;
        public Monster body;
        /// <summary>不跟著人：站在這裡（null = 跟著走）</summary>
        public Vector3? Stay;
        public string Bubble { get; private set; }
        public float BubbleLeft { get; private set; }
        public Vector3 HeadPos { get { return transform.position + Vector3.up * 1.5f; } }
        float tremble;

        static PlayerController P { get { return PlayerController.Instance; } }

        public static Buddy Create(Transform parent, Vector3 pos)
        {
            var d = MonsterDatabase.Get("pudding").Copy();
            var go = new GameObject("布丁");
            go.transform.SetParent(parent, true);
            var m = go.AddComponent<Monster>();
            m.Init(d, null, pos);
            m.enabled = false;                       // 不在怪物名單裡：打不到、也不會打人
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            BlobShadow.Attach(go.transform, 0.7f);
            var b = go.AddComponent<Buddy>();
            b.body = m;
            Now = b;
            return b;
        }

        /// <summary>頭上冒出一句話</summary>
        public void Say(string text, float time = 4.5f) { Bubble = text; BubbleLeft = time; }

        public void Jump(Vector3 pos) { transform.position = new Vector3(pos.x, 0f, pos.z); }

        void Update()
        {
            if (P == null) return;
            float dt = Time.deltaTime;
            if (BubbleLeft > 0f) BubbleLeft -= dt;
            var s = StageManager.Instance;
            bool fight = s != null && s.phase == StageManager.Phase.Boss, danger = false;
            foreach (var m in Monster.All) if (m != null && !m.IsDead && (m.transform.position - P.transform.position).sqrMagnitude < 64f) { danger = true; break; }
            Vector3 p = P.transform.position, me = transform.position, want;
            if (fight) want = new Vector3(s.info.bossGateX + 2.6f, 0f, -Mathf.Min(16f, s.info.north));
            else if (Stay != null) want = Stay.Value;
            else
            {
                Vector3 back = me - p; back.y = 0f;
                back = back.sqrMagnitude > 0.05f ? back.normalized : -P.transform.forward;
                want = p + back * (danger ? 4.2f : 2.1f);
            }
            Vector3 to = want - me; to.y = 0f;
            float dist = to.magnitude;
            if (Stay == null && !fight && (p - me).magnitude > 15f)   // 跟丟了：蹦一下出現在旁邊
            {
                Jump(WorldBuilder.ClampToMap(p - P.transform.forward * 2f));
                SkillFx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.85f, 0.5f), 10, 1.8f, 0.2f, 0.5f);
                dist = 0f;
            }
            bool move = dist > (Stay != null || fight ? 0.25f : 0.9f);
            if (move)
            {
                body.data.moveSpeed = fight ? 7f : Mathf.Clamp(dist * 2.4f, 2.4f, 8.5f);
                body.Walk(want, dt);
            }
            else if (StageStory.Active || !danger) { Vector3 look = p - me; look.y = 0f; if (look.sqrMagnitude > 0.1f) body.LookAt(p); }
            tremble = Mathf.MoveTowards(tremble, danger && !move ? 1f : 0f, dt * 3f);
            body.Pose(dt, move);
            if (tremble > 0f && body.Visual != null) body.Visual.localPosition += new Vector3(Mathf.Sin(Time.time * 46f) * 0.022f * tremble, 0f, 0f);
        }

        void OnDestroy() { if (Now == this) Now = null; }
    }
}
