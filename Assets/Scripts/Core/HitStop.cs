using UnityEngine;

namespace AstralJourney
{
    /// <summary>打中時整個畫面停頓一下下（幾十毫秒），讓攻擊有「砍到東西」的手感。</summary>
    public class HitStop : MonoBehaviour
    {
        static HitStop inst;
        float left, slowLeft, slowScale = 1f;

        static HitStop Get()
        {
            if (inst == null)
            {
                var go = new GameObject("HitStop");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<HitStop>();
            }
            return inst;
        }

        public static void Freeze(float seconds)
        {
            if (seconds <= 0f || PlayerController.Quiet) return;   // 電腦控制的夥伴打中時不停頓（第 31 批）
            Get().left = Mathf.Max(Get().left, seconds);
            Time.timeScale = 0.05f;
        }

        /// <summary>慢動作：真實時間 seconds 秒內，遊戲用 scale 倍的速度跑（完美閃避用）</summary>
        public static void Slow(float scale, float seconds)
        {
            if (PlayerController.Quiet) return;
            var h = Get();
            h.slowScale = scale;
            h.slowLeft = seconds;
            if (h.left <= 0f) Time.timeScale = scale;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;   // 用真實時間計時，不受停頓影響
            if (left > 0f)
            {
                left -= dt;
                if (left <= 0f) Time.timeScale = slowLeft > 0f ? slowScale : 1f;   // 停頓完，慢動作還沒結束就接著慢
                return;
            }
            if (slowLeft <= 0f) return;
            slowLeft -= dt;
            if (slowLeft <= 0f) Time.timeScale = 1f;
        }

        void OnDestroy() { if (inst == this) { inst = null; Time.timeScale = 1f; } }
    }
}
