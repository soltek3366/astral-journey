using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 2.5D 斜俯視角：3D 場景＋面向鏡頭的 2D 角色。
    /// 右鍵拖曳 / Z、X 鍵 / 畫面按鈕旋轉視角，滾輪縮放，Home 回到預設角度。旋轉會平滑過渡。
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public Transform target;
        public float yaw = 0f;
        public float pitch = 16f;          // 俯角跟著遠近自動算（見 Apply）：拉近時低、看得到天空，拉遠時高、看得清戰鬥
        public float minPitch = 12f;       // 拉最近時的俯角
        public float maxPitch = 36f;       // 拉最遠時的俯角
        public float distance = 20f;
        public float minDistance = 14f;
        public float maxDistance = 48f;

        float targetYaw;
        Vector3 focus;
        Camera cam;
        float shakeAmp, shakeTime, shakeLeft;   // 鏡頭震動（技能特效用）

        /// <summary>震動 amp 公尺、time 秒，越來越小。正在震的比較大就不蓋掉</summary>
        public void Shake(float amp, float time)
        {
            float now = shakeLeft > 0f ? shakeAmp * shakeLeft / shakeTime : 0f;
            if (amp < now) return;
            shakeAmp = amp;
            shakeTime = shakeLeft = Mathf.Max(0.01f, time);
        }

        float liftUp, liftBack, liftPitch, liftIn, liftLen, liftT = -1f;

        /// <summary>
        /// 大招的鏡頭：time 秒內暫時往上移 up 公尺、拉遠 back 公尺、俯角少 lower 度（ease 秒慢慢移過去，最後慢慢回來）。
        /// 不會改到玩家自己調的遠近。
        /// </summary>
        public void Lift(float up, float back, float lower, float ease, float time)
        {
            liftUp = up; liftBack = back; liftPitch = lower;
            liftIn = Mathf.Max(0.01f, ease); liftLen = Mathf.Max(liftIn * 2f, time); liftT = 0f;
        }

        bool dueling;
        Vector3 duelAt;
        float duelNear, duelLower, duelBack, duelPitch;

        /// <summary>
        /// 大招的近鏡頭（第 16 批）：對準 at、離 near 公尺、俯角少 lower 度，直到 EndDuel。
        /// 玩家本來就拉得更近的話不會變遠；不會改到玩家自己調的遠近。
        /// </summary>
        public void Duel(Vector3 at, float near, float lower) { dueling = true; duelAt = at; duelNear = near; duelLower = lower; }
        public void EndDuel() { dueling = false; }

        float wideBack, wideNorth, wideLower, wideB, wideN, wideL;

        /// <summary>
        /// 一直拉遠（第 21 批，打很大的魔王）：多退 back 公尺、往北邊多看 north 公尺、俯角少 lower 度；全部給 0 就慢慢恢復。
        /// 不會改到玩家自己調的遠近。
        /// </summary>
        public void Wide(float back, float north, float lower) { wideBack = back; wideNorth = north; wideLower = lower; }

        bool shot; Vector3 shotAt; float shotDist, shotPitch, shotYaw, shotK, shotSpeed, shotT;
        Vector3 shotPos; Quaternion shotRot = Quaternion.identity;
        /// <summary>
        /// 演出的鏡頭（第 31 批）：對準 at、離 dist 公尺、俯角 down 度（負的 = 往上看天空）、轉 turn 度，sec 秒慢慢移過去；EndShot 以後慢慢回到玩家身上。
        /// </summary>
        public void Shot(Vector3 at, float dist, float down, float turn = 0f, float sec = 1.2f, bool cut = false)
        {
            if (!shot || cut) { shotPos = cut ? at - Quaternion.Euler(down, turn, 0f) * Vector3.forward * dist : transform.position; shotRot = cut ? Quaternion.Euler(down, turn, 0f) : transform.rotation; }
            shot = true; shotT = 0f; shotAt = at; shotDist = dist; shotPitch = down; shotYaw = turn; shotSpeed = 3.2f / Mathf.Max(0.05f, sec); if (cut || shotK <= 0f) shotK = 1f;
        }
        public void EndShot(bool cut = false) { shot = false; if (cut) shotK = 0f; }
        public bool InShot { get { return shot; } }

        float arriveT = 9f;
        const float ArriveTime = 2.8f;
        /// <summary>走到新地圖（第 32 批）：先放低、遠一點，看得到前面的風景，再慢慢靠到主角身上</summary>
        public void Arrive() { SnapToTarget(); arriveT = 0f; Apply(); }

        Vector3 talkAt;
        /// <summary>跟誰說話就看向兩個人中間，不是只看主角（第 32 批）</summary>
        Vector3 TalkMid()
        {
            foreach (var v in Villager.All) if (v != null && v.Talking) { Vector3 d = (v.transform.position - target.position) * 0.5f; d.y = 0f; return Vector3.ClampMagnitude(d, 2f); }
            return Vector3.zero;
        }

        float talkIn;   // 對話時的鏡頭（第 25 批）：0～1；只靠近一點點，鏡頭放低，看得到人和後面的風景（第 32 批）。魔王戰前和結局有自己的鏡頭
        static bool Talking { get { return StageStory.Active && GameUI.Solo && !StageEnding.Busy && !(StageManager.Active && StageManager.Instance.phase == StageManager.Phase.Boss); } }

        void Awake() { Instance = this; targetYaw = yaw; }

        static int battleView = -1;
        /// <summary>野外戰鬥視角（系統選單可以關；存在 PlayerPrefs）</summary>
        public static bool BattleView
        {
            get { if (battleView < 0) battleView = PlayerPrefs.GetInt("BattleView", 1); return battleView == 1; }
            set { battleView = value ? 1 : 0; PlayerPrefs.SetInt("BattleView", battleView); PlayerPrefs.Save(); }
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            focus = target.position;
            targetYaw = yaw;
            Apply();
        }

        /// <summary>每次轉 45 度（介面按鈕用）</summary>
        public void RotateStep(float deg) { targetYaw += deg; }
        public void ResetView() { targetYaw = Mathf.Round(targetYaw / 360f) * 360f; }

        void LateUpdate()
        {
            if (target == null) return;

            if (!GameUI.IsPointerOverUI())
            {
                if (GameInput.RightHeld) targetYaw += GameInput.MouseDeltaX * 3f;
                distance = Mathf.Clamp(distance - GameInput.Scroll * 2f, minDistance, maxDistance);
            }
            if (GameInput.KeyHeld(GKey.Z)) targetYaw -= 90f * Time.deltaTime;
            if (GameInput.KeyHeld(GKey.X)) targetYaw += 90f * Time.deltaTime;
            if (GameInput.KeyDown(GKey.Home)) ResetView();

            if (shakeLeft > 0f) shakeLeft -= Time.unscaledDeltaTime;   // 用真實時間：打擊停頓時不會震更久
            if (liftT >= 0f) { liftT += Time.deltaTime; if (liftT >= liftLen) liftT = -1f; }
            yaw = Mathf.Lerp(yaw, targetYaw, 1f - Mathf.Exp(-12f * Time.deltaTime));
            float ease = 1f - Mathf.Exp(-9f * Time.deltaTime);
            duelBack = Mathf.Lerp(duelBack, dueling ? Mathf.Min(0f, duelNear - distance) : 0f, ease);
            duelPitch = Mathf.Lerp(duelPitch, dueling ? duelLower : 0f, ease);
            float slow = 1f - Mathf.Exp(-2.6f * Time.deltaTime);
            wideB = Mathf.Lerp(wideB, wideBack, slow); wideN = Mathf.Lerp(wideN, wideNorth, slow); wideL = Mathf.Lerp(wideL, wideLower, slow);
            talkIn = Mathf.Lerp(talkIn, Talking ? 1f : 0f, 1f - Mathf.Exp(-2.4f * Time.deltaTime)); talkAt = Vector3.Lerp(talkAt, Talking ? TalkMid() : Vector3.zero, 1f - Mathf.Exp(-2.4f * Time.deltaTime)); arriveT += Time.deltaTime;
            focus = Vector3.Lerp(focus, dueling ? duelAt : target.position, 1f - Mathf.Exp(-10f * Time.deltaTime));
            Apply();
        }

        void Apply()
        {
            bool battle = BattleView && PlayerController.ActionMode && MapRegistry.Current != null && !MapRegistry.Current.town && MapRegistry.Current.id != StoryScene.Village;
            pitch = Mathf.Lerp(battle ? 42f : minPitch, battle ? 56f : maxPitch, Mathf.InverseLerp(minDistance, maxDistance, distance));
            float lift = liftT < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(liftT, liftLen - liftT) / liftIn));
            pitch -= liftPitch * lift + duelPitch + wideL + talkIn * 5.5f;
            float far = arriveT < ArriveTime ? 1f - Mathf.SmoothStep(0f, 1f, arriveT / ArriveTime) : 0f;      // 剛走進來
            pitch = battle ? Mathf.Lerp(pitch, 20f, far) : pitch + far * 3f;
            Quaternion rot = Quaternion.Euler(pitch, yaw + talkIn * Mathf.Sin(Time.time * 0.22f) * 1.6f, 0f);      // 說話時鏡頭很慢地移動
            Vector3 look = focus + Vector3.up * (1.2f + liftUp * lift + talkIn * 0.9f + far * 0.6f) + Vector3.forward * wideN + talkAt;
            transform.position = look + rot * new Vector3(0f, 0f, -distance + talkIn * Mathf.Min(1.6f, distance * 0.08f) - far * 7f - liftBack * lift - duelBack - wideB);
            transform.rotation = rot;
            if (shot || shotK > 0f)
            {
                if (shot)
                {
                    shotT += Time.unscaledDeltaTime; float slowly = 1f - Mathf.Exp(-shotT * 0.12f);      // 停著的時候也很慢地移動，像電影一樣（第 32 批）
                    Quaternion want = Quaternion.Euler(shotPitch, shotYaw + 2.4f * slowly, 0f);
                    float e = 1f - Mathf.Exp(-shotSpeed * Time.unscaledDeltaTime);
                    shotPos = Vector3.Lerp(shotPos, shotAt - want * Vector3.forward * (shotDist * (1f + 0.07f * slowly)), e); shotRot = Quaternion.Slerp(shotRot, want, e);
                }
                else shotK = Mathf.MoveTowards(shotK, 0f, Time.unscaledDeltaTime / 0.9f);
                float k = Mathf.SmoothStep(0f, 1f, shotK);
                transform.position = Vector3.Lerp(transform.position, shotPos, k); transform.rotation = Quaternion.Slerp(transform.rotation, shotRot, k); rot = transform.rotation;
            }
            if (shakeLeft > 0f)
                transform.position += rot * new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * (shakeAmp * shakeLeft / shakeTime);

            // 2D 圖片（角色、怪物、特效）依「離鏡頭的水平距離」前後排序 = 依腳底位置排序，
            // 高的角色不會因為圖片中心比較高就蓋住站在前面的矮怪物
            if (cam == null) cam = GetComponent<Camera>();
            if (cam != null)
            {
                Vector3 f = rot * Vector3.forward;
                f.y = 0f;
                cam.transparencySortMode = TransparencySortMode.CustomAxis;
                cam.transparencySortAxis = f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
            }
        }
    }
}
