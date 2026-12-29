using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 角色被城牆、塔樓、房屋擋住時，把擋住的零件以網點方式變淡（材質要用 TownDither 才有效果）。
    /// 每個畫面從鏡頭往角色的頭和腰各拉一條線，線穿過哪個零件的外框，那個零件就變淡。
    /// 另外，站在角色前面（靠鏡頭那側）、又高過「鏡頭到角色腰部」視線的零件算前景，淡到幾乎透明。
    /// </summary>
    public class TownFader : MonoBehaviour
    {
        const float Faded = 0.3f;        // 擋住角色連線的零件，變淡後剩下的比例
        const float FadedFront = 0.12f;  // 前景零件：只剩淡淡的網點輪廓
        const float FrontSide = 8f;      // 前景範圍：鏡頭→角色連線左右各 8 公尺
        const float FrontGap = 1.5f;     // 前景零件至少要在角色前面 1.5 公尺
        const float MinHeight = 1.2f;    // 比這矮的零件不登記（地磚、花壇不會擋視線）
        const float ThinSize = 1.2f;     // 外框寬、深都小於這個 = 細零件（路燈、柱子）
        const float ThinNear = 6f;       // 細零件離鏡頭這麼近才算前景（遠一點只是畫面下方一根細柱，不擋東西）
        const float Speed = 4f;          // 每秒變化量（0.3 → 1 約 0.2 秒）

        class Item { public Renderer[] rends; public Bounds box; public bool thin; public float fade = 1f; }

        readonly List<Item> items = new List<Item>();
        MaterialPropertyBlock block;
        public int Count { get { return items.Count; } }   // 登記了幾個零件（測試、記錄用）
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        /// <summary>登記一個零件（城鎮是固定的，外框只在登記時算一次）；最高點不到 1.2 公尺的不登記</summary>
        public void Add(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;
            var box = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) box.Encapsulate(rends[i].bounds);
            if (box.max.y < MinHeight) return;
            bool thin = box.size.x < ThinSize && box.size.z < ThinSize;
            box.Expand(0.3f);
            items.Add(new Item { rends = rends, box = box, thin = thin });
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            var pc = PlayerController.Instance;
            if (cam == null || pc == null || items.Count == 0) return;
            if (block == null) block = new MaterialPropertyBlock();

            Vector3 eye = cam.transform.position;
            Vector3 head = pc.HeadPos;
            Vector3 body = pc.transform.position + Vector3.up;
            float step = Speed * Time.deltaTime;

            // 水平方向：鏡頭 → 角色（fwd）、左右（side）、角色離鏡頭多遠（reach）
            Vector3 fwd = body - eye;
            fwd.y = 0f;
            float reach = fwd.magnitude;
            if (reach > 0.01f) fwd /= reach; else fwd = Vector3.forward;
            Vector3 side = new Vector3(fwd.z, 0f, -fwd.x);

            foreach (var it in items)
            {
                float target = 1f;
                if (InFront(it.box, it.thin, eye, body, fwd, side, reach)) target = FadedFront;
                else if (Blocks(it.box, eye, head) || Blocks(it.box, eye, body)) target = Faded;
                if (it.fade == target) continue;
                it.fade = Mathf.MoveTowards(it.fade, target, step);
                foreach (var r in it.rends)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat(FadeId, it.fade);
                    r.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>
        /// 前景：外框靠角色那側在角色前面至少 1.5 公尺、左右在 8 公尺內，
        /// 而且最高點高過「鏡頭到角色腰部」的視線（在畫面上會蓋到角色那一段或更上面）。
        /// </summary>
        static bool InFront(Bounds box, bool thin, Vector3 eye, Vector3 body, Vector3 fwd, Vector3 side, float reach)
        {
            Vector3 c = box.center - eye;
            Vector3 e = box.extents;
            float along = c.x * fwd.x + c.z * fwd.z;
            if (thin && along > ThinNear) return false;   // 細零件（路燈）只有很靠近鏡頭時才淡掉
            float alongExt = Mathf.Abs(fwd.x) * e.x + Mathf.Abs(fwd.z) * e.z;
            float far = along + alongExt;   // 外框最靠近角色的那一側
            if (far < 0f || far > reach - FrontGap) return false;   // 鏡頭剛好在房子上方時也算
            float lat = c.x * side.x + c.z * side.z;
            float latExt = Mathf.Abs(side.x) * e.x + Mathf.Abs(side.z) * e.z;
            if (Mathf.Abs(lat) - latExt > FrontSide) return false;
            float sightY = Mathf.Lerp(eye.y, body.y, far / reach);   // 視線在那一側的高度
            return box.max.y > sightY;
        }

        /// <summary>鏡頭到角色的線段有沒有穿過這個外框（角色本身附近 0.5 公尺不算）</summary>
        static bool Blocks(Bounds box, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            float hit;
            return box.IntersectRay(new Ray(from, d / len), out hit) && hit < len - 0.5f;
        }
    }
}
