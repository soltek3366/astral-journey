using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>傳送點：地上發光的圓圈和旋轉的小方塊，玩家走進去就換到另一張地圖</summary>
    public class MapPortal : MonoBehaviour
    {
        public static readonly List<MapPortal> All = new List<MapPortal>();

        public string toMap;
        public int toPortal;
        public string label;          // 顯示在傳送點上方的目的地名稱

        const float Radius = 1.4f;    // 走進這個距離就傳送
        bool armed;                   // 玩家要先離開一次才會觸發（剛傳送過來時不會馬上又被傳走）
        Transform spin;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static MapPortal Create(Transform parent, Vector3 pos, string toMap, int toPortal, string label)
        {
            var go = new GameObject("Portal_" + toMap);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<MapPortal>();
            p.toMap = toMap;
            p.toPortal = toPortal;
            p.label = label;

            // 地上的能量陣，中間慢慢轉的魔法陣，六顆結晶繞著飄
            Color blue = new Color(0.35f, 0.75f, 1f);
            FxZone.Circle(go.transform, pos, 1.7f, blue, new Color(0.7f, 0.95f, 1f), 0.7f).K = 1f;
            p.spin = new GameObject("Spin").transform;
            p.spin.SetParent(go.transform, false);
            var own = p.spin.gameObject.AddComponent<FxOwnMat>();
            own.mat = PowerFx.Mat(3, blue, new Color(0.9f, 0.98f, 1f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 at = new Vector3(Mathf.Cos(a) * 1.5f, 0.9f + (i % 2) * 0.5f, Mathf.Sin(a) * 1.5f);
                PowerFx.Add(p.spin, PowerFx.GemMesh, own.mat, at, Quaternion.identity, new Vector3(0.6f, 0.34f, 0.6f));
                PowerFx.Add(p.spin, PowerFx.GemMesh, own.mat, at, Quaternion.Euler(180f, 0f, 0f), new Vector3(0.6f, 0.26f, 0.6f));   // 上下兩頭尖
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        void Update()
        {
            if (spin != null) spin.Rotate(0f, 60f * Time.deltaTime, 0f);
            var pc = PlayerController.Instance;
            if (pc == null || pc.IsDead || MapTravel.Busy) return;
            Vector3 d = pc.transform.position - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > Radius + 1.5f) armed = true;
            else if (armed && dist < Radius)
            {
                armed = false;
                MapTravel.Go(toMap, toPortal);
            }
        }
    }
}
