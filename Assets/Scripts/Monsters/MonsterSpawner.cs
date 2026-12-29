using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>在一個環形區域內維持固定數量的怪物，死亡後延遲重生。</summary>
    public class MonsterSpawner : MonoBehaviour
    {
        public string monsterId;
        public int count = 5;
        public float minRadius = 0f;
        public float maxRadius = 10f;
        public float respawnTime = 10f;

        MonsterData data;

        void Start()
        {
            data = MonsterDatabase.Get(monsterId);
            if (data == null)
            {
                Debug.LogWarning("找不到怪物資料：" + monsterId);
                return;
            }
            for (int i = 0; i < count; i++) SpawnOne();
        }

        void SpawnOne()
        {
            var go = new GameObject(data.name);
            go.transform.SetParent(transform, true);
            var m = go.AddComponent<Monster>();
            m.Init(data, this, RandomPoint());
        }

        Vector3 RandomPoint()
        {
            for (int tries = 0; tries < 20; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(minRadius, maxRadius);
                Vector3 p = transform.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                p = WorldBuilder.ClampToMap(p);
                if (!TownLayout.InTown(p.x, p.z, 4f) && !MapRegistry.NearPortal(p, 10f)) return p;   // 城牆外 4 公尺以上、離傳送點 10 公尺以上
            }
            return WorldBuilder.ClampToMap(transform.position + new Vector3(0f, 0f, -maxRadius));   // 試 20 次都不行：放在南邊
        }

        public void NotifyDeath(Monster m)
        {
            StartCoroutine(RespawnLater());
        }

        IEnumerator RespawnLater()
        {
            yield return new WaitForSeconds(respawnTime);
            SpawnOne();
            if (data.isBoss)
                GameManager.Log("【首領】" + data.name + " 出現了！", new Color(1f, 0.6f, 1f));
        }
    }
}
