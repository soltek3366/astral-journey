using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>地上的掉落物，點擊後角色會走過去撿起。</summary>
    public class ItemDrop : MonoBehaviour
    {
        public static readonly List<ItemDrop> All = new List<ItemDrop>();

        public string itemId;
        public int count = 1;
        float life = 90f;
        float t, turn, scale = 1f;
        Transform vis, glow;
        Vector3 from, to;
        bool fly;
        const float FlyTime = 0.42f;

        /// <summary>已經落地（可以撿了）</summary>
        public bool Landed { get { return !fly || t >= FlyTime; } }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public string DisplayName
        {
            get
            {
                var d = ItemDatabase.Get(itemId);
                return (d != null ? d.name : itemId) + (count > 1 ? " x" + count : "");
            }
        }

        /// <summary>from = 從哪裡彈出來（怪物身上），沒給就直接出現在地上</summary>
        public static ItemDrop Spawn(string id, int count, Vector3 pos, Vector3? from = null)
        {
            var data = ItemDatabase.Get(id);
            if (data == null) return null;
            var go = new GameObject("Drop_" + id);
            go.transform.position = WorldBuilder.ClampToMap(new Vector3(pos.x, 0f, pos.z));
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 0.9f, 0.9f);
            col.center = new Vector3(0f, 0.45f, 0f);
            var drop = go.AddComponent<ItemDrop>();
            drop.itemId = id;
            drop.count = count;
            drop.vis = DropLook.Build(data, go.transform);
            drop.turn = Random.Range(0f, 360f);
            drop.to = go.transform.position;
            drop.from = from ?? drop.to;
            drop.fly = from != null;
            drop.glow = new GameObject("GlowRoot").transform;
            drop.glow.SetParent(go.transform, false);
            DropLook.Glow(data, drop.glow);
            drop.Pose();
            return drop;
        }

        void Update()
        {
            t += Time.deltaTime;
            life -= Time.deltaTime;
            Pose();
            if (life <= 0f) Destroy(gameObject);
        }

        /// <summary>先從怪物身上彈出來，落地壓扁彈兩下，之後浮在地上慢慢轉；快消失時縮小</summary>
        void Pose()
        {
            if (vis == null) return;
            float air = 0f, squash = 0f, hover = 0f, rest = fly ? t - FlyTime : t + 1f;
            if (fly && rest < 0f)
            {
                float k = t / FlyTime;
                transform.position = Vector3.Lerp(new Vector3(from.x, 0f, from.z), to, k);
                air = Mathf.Lerp(from.y, 0f, k) + 4f * 0.9f * k * (1f - k);
                turn += 540f * Time.deltaTime;
            }
            else
            {
                if (fly) transform.position = to;
                if (rest < 0.45f)   // 彈兩下，一下比一下低
                {
                    float k = rest < 0.28f ? rest / 0.28f : (rest - 0.28f) / 0.17f;
                    air = 4f * (rest < 0.28f ? 0.26f : 0.08f) * k * (1f - k);
                    squash = 0.28f * Mathf.Exp(-rest * 9f) * Mathf.Cos(rest * 22f);
                }
                hover = Mathf.Clamp01((rest - 0.45f) / 0.6f);
                turn += 70f * hover * Time.deltaTime;
            }
            scale = Mathf.Clamp01(life / 0.8f) * (fly ? Mathf.Clamp01(0.4f + t / FlyTime) : 1f);
            vis.localPosition = new Vector3(0f, air + hover * (0.12f + Mathf.Sin(t * 2.6f) * 0.05f), 0f);
            vis.localRotation = Quaternion.Euler(0f, turn, 0f);
            vis.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f) * scale * 1.15f;
            if (glow != null) glow.localScale = Vector3.one * Mathf.Clamp01(rest * 4f) * Mathf.Clamp01(life / 0.8f);
        }
    }
}
