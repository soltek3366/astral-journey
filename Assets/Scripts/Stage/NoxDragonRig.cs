using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 噬星魔龍的樣子和動作（第 21 批，諾克斯的第二型態）：巨大的龍頭、胸口和星空翅膀從地上的漩渦探出來，
    /// 兩隻大爪子撐在前面，會抬起來拍、從旁邊掃過去。頭後面有十顆被吃掉的星星排成一圈。
    /// 模型是 Meshy 做的（boss_nox_dragon、boss_nox_claw），沒有骨架：頭、翅膀、手指在 StarDragon.shader 裡彎。
    /// 由 BossNoxDragon 和變身演出決定要去哪裡、做什麼，自己只負責動得順。
    /// </summary>
    public class NoxDragonRig : MonoBehaviour
    {
        public const float Tall = 10.4f, Hand = 6.0f;           // 龍多高、爪子（到手肘）多高
        const float Back = 3.0f;                               // 身體中心在「臉的地面位置」後面幾公尺，玩家才站得到胸口前面

        public static readonly Color Gold = new Color(1f, 0.80f, 0.36f), Violet = new Color(0.62f, 0.32f, 1f), Rose = new Color(1f, 0.36f, 0.78f);

        /// <summary>臉的位置（地面）、面向哪裡、抬多高、往前傾幾度</summary>
        public Vector3 Face;
        public float Yaw = 180f, High, Pitch;
        /// <summary>從漩渦裡探出來多少：0 = 整隻在地下、1 = 全部出來</summary>
        public float Rise = 1f;
        /// <summary>翅膀張開多少</summary>
        public float Spread = 1f;
        /// <summary>1 = 只剩黑影和發亮的眼睛</summary>
        public float Veil;
        /// <summary>飛起來：身體放平、爪子往前伸</summary>
        public bool Fly;
        /// <summary>倒下、累了：趴在地上</summary>
        public bool Down;
        public float Rate = 1f;                                // 動作快幾倍（跳過演出時）
        public float Glow;                                     // 發怒：0～1

        class Claw
        {
            public Transform hand; public Renderer look; public TrailRenderer[] trail;
            public float side, t = -1f, warn, slide, shown, curl; public Vector3 to, from, end; public bool hit; public System.Action done;
        }

        Transform body, crown, pool;
        SpriteRenderer swirlA, swirlB, dark;
        readonly Transform[] orbit = new Transform[10], eye = new Transform[2];
        Renderer skin;
        readonly Claw[] claws = new Claw[2];
        Quaternion headNow = Quaternion.identity, headRot = Quaternion.identity;
        Vector3 last, speed;
        float yawNow = 180f, headYaw, tiltNow, flyNow, downK, t, roar, fade = 1f, glowNow, rear, poolNow, flap, leanNow;

        /// <summary>爪子有沒有在動作（測試用）</summary>
        public bool Clawing { get { return claws[0].t >= 0f || claws[1].t >= 0f; } }
        public Vector3 Mouth { get { return HeadPoint(new Vector3(0f, 0.43f, 0.32f)); } }
        public Vector3 HeadAt { get { return HeadPoint(new Vector3(0f, 0.56f, 0f)); } }
        public Vector3 HandAt(int i) { return claws[i].hand.position; }
        /// <summary>漩渦的中心（地面）</summary>
        public Vector3 Root { get { return pool.position; } }

        static readonly Vector3 Neck = new Vector3(0f, 0.36f, -0.02f);
        /// <summary>頭上的一點現在在哪裡（跟著色器彎的一樣）</summary>
        Vector3 HeadPoint(Vector3 unit) { return body.TransformPoint(Neck + headRot * (unit - Neck)); }

        public static NoxDragonRig Build(Transform parent, Vector3 at)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<NoxDragonRig>();
            r.Face = at;
            r.Make();
            r.Snap();
            return r;
        }

        // ───────────────────────── 造型 ─────────────────────────

        void Make()
        {
            Shader.SetGlobalFloat("_DragonGlow", 0f);
            Shader.SetGlobalFloat("_DragonFade", 1f);
            Material gold = DropLook.Shiny(new Color(1f, 0.80f, 0.40f)), hot = TownLook.Glowing(transform, new Color(1f, 0.84f, 0.44f));

            // 地上的漩渦：黑底＋兩層往反方向轉的星雲
            pool = new GameObject("Pool").transform;
            pool.SetParent(transform, false);
            dark = Flat(AmbientFx.SoftDotSprite, false, 1.7f, 0.006f, new Color(0.03f, 0f, 0.07f, 1f));
            var swirl = Sprite.Create(TownLook.Swirl, new Rect(0f, 0f, TownLook.Swirl.width, TownLook.Swirl.height), new Vector2(0.5f, 0.5f), TownLook.Swirl.width);
            swirlA = Flat(swirl, true, 1.45f, 0.009f, new Color(0.66f, 0.30f, 1f, 1f));
            swirlB = Flat(swirl, true, 1.05f, 0.012f, new Color(1f, 0.42f, 0.80f, 1f));

            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            skin = Load("boss_nox_dragon", body, Tall, 0);
            for (int i = 0; i < 2; i++) eye[i] = TownLook.Halo(transform, Vector3.zero, 1.7f, new Color(1f, 0.25f, 0.72f, 0.75f)).transform;

            // 頭後面一圈被吃掉的十顆星
            crown = new GameObject("Crown").transform;
            crown.SetParent(transform, false);
            for (int i = 0; i < orbit.Length; i++)
            {
                orbit[i] = TownLook.Put(crown, TownLook.Star, i % 2 == 0 ? hot : gold, Vector3.zero, Vector3.zero, Vector3.one * (i % 2 == 0 ? 0.42f : 0.28f));
                TownLook.Halo(orbit[i], Vector3.zero, 4.5f, new Color(1f, 0.74f, 0.36f, 0.40f));
            }

            for (int i = 0; i < 2; i++)
            {
                var c = claws[i] = new Claw { side = i == 0 ? -1f : 1f, shown = 1f };
                c.hand = new GameObject("Hand").transform;
                c.hand.SetParent(transform, false);
                var m = new GameObject("Unit").transform;
                m.SetParent(c.hand, false);
                c.look = Load("boss_nox_claw", m, Hand, 1);
                m.localPosition = new Vector3(0f, 0f, -0.14f * Hand);   // 掌心對準原點
                m.localScale = new Vector3(-c.side, 1f, 1f) * Hand;     // 右手 = 左手鏡射
                Vector3[] tip = { new Vector3(0.36f, 0.05f, 0.34f), new Vector3(0.13f, 0.03f, 0.47f), new Vector3(-0.11f, 0.03f, 0.47f), new Vector3(-0.31f, 0.05f, 0.36f) };
                c.trail = new TrailRenderer[tip.Length];
                for (int k = 0; k < tip.Length; k++)   // 每根爪尖拖一道光
                {
                    var g = new GameObject("Tip").transform;
                    g.SetParent(m, false); g.localPosition = tip[k];
                    c.trail[k] = PowerFx.Tail(g, k % 2 == 0 ? Rose : Gold, 0.85f, 0.26f, 0.9f);
                    c.trail[k].emitting = false;
                }
            }

            var glow = new GameObject("DragonGlow").AddComponent<ForestGlow>();   // 臉前面的光，黑夜裡才看得清楚
            glow.transform.SetParent(body, false);
            glow.transform.localPosition = new Vector3(0f, 0.72f, 0.95f);
            glow.range = 13f; glow.day = 0.20f; glow.night = 0.25f; glow.color = new Color(1f, 0.86f, 0.95f);
        }

        /// <summary>放模型，單位換成「高 = 1、底部中心 = 原點」，再換成魔龍的著色器</summary>
        Renderer Load(string name, Transform unit, float size, int mode)
        {
            var sh = Resources.Load<Shader>("StarDragon");
            var m = sh != null ? new Material(sh) : WorldBuilder.NewMaterial();
            m.name = "StarDragon" + mode;
            m.SetFloat("_Mode", mode);
            m.mainTexture = Resources.Load<Texture2D>("Meshy/" + name + "/" + name + "_albedo");
            var own = new GameObject("Mat");
            own.transform.SetParent(transform, false);
            own.AddComponent<FxOwnMat>().mat = m;
            var o = MeshyProps.Spawn(name, unit, Vector3.zero, 0f, new Vector3(0f, size, 0f), false);
            unit.localScale = Vector3.one * size;
            if (o == null) return null;
            o.transform.SetParent(unit, false);
            o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; o.transform.localScale = Vector3.one * (o.transform.localScale.x / size);
            var r = o.GetComponentInChildren<Renderer>();
            Matrix4x4 to = unit.worldToLocalMatrix * r.transform.localToWorldMatrix;
            m.SetMatrix("_ToUnit", to); m.SetMatrix("_FromUnit", to.inverse);
            r.sharedMaterial = m;
            var b = r.localBounds; b.Expand(b.size.magnitude); r.localBounds = b;   // 翅膀張開會超出原本的範圍
            return r;
        }

        /// <summary>改著色器的數值。怪物受傷閃白會把材質換成自己的一份，所以每次都從模型上拿</summary>
        static void Set(Renderer r, string name, Vector4 v) { if (r != null) r.sharedMaterial.SetVector(name, v); }
        static void Set(Renderer r, string name, float v) { if (r != null) r.sharedMaterial.SetFloat(name, v); }

        SpriteRenderer Flat(Sprite sp, bool add, float size, float y, Color c)
        {
            var r = new GameObject("Swirl").AddComponent<SpriteRenderer>();
            r.sprite = sp;
            r.sharedMaterial = AmbientFx.Mat(AmbientFx.SoftDot, add);
            r.color = c;
            r.transform.SetParent(pool, false);
            r.transform.localPosition = Vector3.up * y;
            r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            r.transform.localScale = Vector3.one * size;
            return r;
        }

        // ───────────────────────── 給魔王和演出用 ─────────────────────────

        /// <summary>立刻到定位（剛出現時）</summary>
        public void Snap()
        {
            yawNow = Mathf.LerpAngle(180f, Yaw, 0.35f); flyNow = Fly ? 1f : 0f; last = Face; speed = Vector3.zero; poolNow = Rise > 0f && !Fly ? 1f : 0f;
            foreach (var c in claws) { c.t = -1f; c.hand.position = Rest(c); }
            Step(0f);
        }

        /// <summary>整隻瞬間放到別的地方（飛行用）：在 at、朝 dir 飛</summary>
        public void PutAt(Vector3 at, float high, Vector3 dir)
        {
            dir.y = 0f;
            Face = last = new Vector3(at.x, 0f, at.z); High = high; speed = Vector3.zero;
            Yaw = yawNow = Quaternion.LookRotation(dir).eulerAngles.y;
            Fly = true; flyNow = 1f;
            foreach (var c in claws) c.t = -1f;
        }

        /// <summary>回到漩渦下面，等 Rise 往上加再探出來</summary>
        public void Sink(Vector3 at)
        {
            Fly = false; flyNow = 0f; Rise = 0f; High = 0f; Yaw = yawNow = 180f; headYaw = 0f;
            Face = last = new Vector3(at.x, 0f, at.z); speed = Vector3.zero;
            foreach (var c in claws) { c.t = -1f; c.hand.position = Rest(c); }   // 直接到地下，不會從天上飄回來
        }

        /// <summary>爪子先藏在地下，等第一次拍下去才出現（變身時用）</summary>
        public void HideHands() { foreach (var c in claws) { c.shown = 0f; c.hand.position = Rest(c); } }

        /// <summary>抬起一隻爪子（0 = 左、1 = 右），time 秒後拍在 at；拍下去的瞬間呼叫 done</summary>
        public void Slam(int which, Vector3 at, float time, System.Action done)
        {
            var c = claws[which];
            c.t = 0f; c.warn = Mathf.Max(0.3f, time); c.slide = 0f; c.to = new Vector3(at.x, 0f, at.z); c.from = c.hand.position; c.hit = false; c.done = done;
        }

        /// <summary>一隻爪子伸到場地外面，time 秒後從 from 掃到 to，掃 slide 秒</summary>
        public void Sweep(int which, Vector3 from, Vector3 to, float time, float slide)
        {
            var c = claws[which];
            c.t = 0f; c.warn = Mathf.Max(0.3f, time); c.slide = slide; c.to = new Vector3(from.x, 0f, from.z); c.end = new Vector3(to.x, 0f, to.z); c.from = c.hand.position; c.hit = false; c.done = null;
        }

        /// <summary>仰頭吼叫、吸氣 time 秒</summary>
        public void Roar(float time) { roar = time; }
        /// <summary>頭往後縮，準備往前噴（0～1）</summary>
        public void Rear(float k) { rear = k; }

        /// <summary>倒下：趴到地上，然後整隻碎成星光</summary>
        public IEnumerator Die()
        {
            Down = true; Fly = false; Rate = 1f; Veil = 0f;
            foreach (var c in claws) { c.t = -1f; foreach (var r in c.trail) r.emitting = false; }
            SkillFx.Shake(0.5f, 0.8f);
            for (float w = 0f; w < 0.7f; w += Time.deltaTime) yield return null;
            float next = 0f;
            for (float w = 0f; w < 1.0f; w += Time.deltaTime)
            {
                fade = 1f - w;
                if (w >= next)
                {
                    next += 0.07f;
                    Vector3 p = body.TransformPoint(new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.1f, 0.9f), 0f));   // 星光往天上飄
                    SkillFx.Burst(p, Random.value < 0.5f ? Gold : BossNox.Star, 12, 5f, 0.32f, 1.2f, -0.4f);
                    SkillFx.Burst(HandAt(Random.value < 0.5f ? 0 : 1) + Vector3.up * 2f, Rose, 6, 4f, 0.28f, 1.1f, -0.4f);
                }
                yield return null;
            }
        }

        void OnDestroy() { Shader.SetGlobalFloat("_DragonFade", 1f); Shader.SetGlobalFloat("_DragonGlow", 0f); }

        // ───────────────────────── 動作 ─────────────────────────

        void LateUpdate() { Step(Time.deltaTime * Rate); }

        void Step(float dt)
        {
            t += dt;
            glowNow = Mathf.MoveTowards(glowNow, Glow, dt * 1.5f);
            Shader.SetGlobalFloat("_DragonGlow", Mathf.Clamp01(glowNow + (roar > 0f ? 0.35f : 0f)));
            Shader.SetGlobalFloat("_DragonFade", fade);
            roar = Mathf.Max(0f, roar - dt);
            downK = Mathf.MoveTowards(downK, Down ? 1f : 0f, dt * 2.6f);
            flyNow = Mathf.MoveTowards(flyNow, Fly ? 1f : 0f, dt * 2.8f);
            float e = 1f - Mathf.Exp(-6f * dt), fly = Mathf.SmoothStep(0f, 1f, flyNow), down = Mathf.SmoothStep(0f, 1f, downK), quiet = (1f - down) * (1f - fly);
            if (dt > 0.0001f) { speed = Vector3.Lerp(speed, (Face - last) / dt, 1f - Mathf.Exp(-4f * dt)); last = Face; }

            // 身體：跟著方向轉一點，左右移動時會斜；抬爪子的時候往另一邊讓開
            yawNow = Mathf.LerpAngle(yawNow, Fly ? Yaw : 180f + Mathf.DeltaAngle(180f, Yaw) * 0.35f, Fly ? 1f - Mathf.Exp(-14f * dt) : e);
            float reach = 0f;
            foreach (var c in claws) if (c.t >= 0f) reach += c.side * (c.t < c.warn ? -5f : 6f);
            leanNow = Mathf.Lerp(leanNow, reach - Mathf.Clamp(speed.x * 1.6f, -8f, 8f), e);
            tiltNow = Mathf.Lerp(tiltNow, -16f + Pitch - rear * 9f - (roar > 0f ? 5f : 0f) + down * 20f, e);
            float roll = (leanNow + Mathf.Sin(t * 0.9f) * 1.6f) * quiet, tilt = Mathf.Lerp(tiltNow + Mathf.Sin(t * 1.3f) * 1.2f * quiet, 68f + Pitch, fly);
            Quaternion rot = Quaternion.Euler(tilt, yawNow, roll);
            Vector3 f = Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward;
            Vector3 stand = Face - f * Back + Vector3.up * (High + Mathf.Sin(t * 1.5f) * 0.16f * quiet - (1f - Rise) * Tall * 1.12f - down * 1.5f - 1.35f);   // 底下埋在漩渦裡，看不到切口
            Vector3 air = Face + Vector3.up * High - rot * new Vector3(0f, 0.55f * Tall, 0f);
            body.SetPositionAndRotation(Vector3.Lerp(stand, air, fly), rot);

            // 頭：看著玩家、呼吸、吼叫時發抖
            headYaw = Mathf.Lerp(headYaw, Fly ? 0f : Mathf.DeltaAngle(yawNow, Yaw), e);
            float shake = roar > 0f ? Mathf.Sin(t * 44f) * 2.4f : 0f;
            float nod = Mathf.Lerp(7f - rear * 20f - (roar > 0f ? 13f : 0f) + down * 6f + Mathf.Sin(t * 1.3f + 0.8f) * 2f, -34f, fly);
            headNow = Quaternion.Slerp(headNow, Quaternion.Euler(nod, headYaw + Mathf.Sin(t * 0.8f) * 3f * quiet, Mathf.Sin(t * 1.1f) * 3f * quiet + down * 10f), 1f - Mathf.Exp(-9f * dt - (dt <= 0f ? 99f : 0f)));
            headRot = headNow * Quaternion.Euler(0f, shake, 0f);
            Vector3 h = headRot.eulerAngles * Mathf.Deg2Rad;
            for (int i = 0; i < 3; i++) if (h[i] > Mathf.PI) h[i] -= Mathf.PI * 2f;
            Set(skin, "_Head", new Vector4(h.x, h.y, h.z, 0f));

            // 翅膀：慢慢拍；飛的時候拍得快，累了垂下來
            flap += dt * Mathf.Lerp(1.9f, 7.5f, fly);
            float beat = Mathf.Sin(flap), open = Spread * (1f - down * 0.75f);
            Set(skin, "_Wing", new Vector4(Mathf.Lerp(-0.35f, -0.12f, open) + beat * Mathf.Lerp(0.07f, 0.34f, fly) + (roar > 0f ? 0.16f : 0f), Mathf.Lerp(-0.55f, 0.10f, open) + Mathf.Cos(flap) * 0.07f, Mathf.Lerp(-0.30f, 0.80f, open), Mathf.Sin(t * 1.3f) * 0.018f));
            Set(skin, "_Veil", Veil);
            Set(skin, "_Cut", fly);

            for (int i = 0; i < 2; i++)
            {
                eye[i].position = HeadPoint(new Vector3(i == 0 ? -0.115f : 0.115f, 0.545f, 0.26f));
                eye[i].localScale = Vector3.one * (1.25f + Veil * 1.1f + glowNow * 0.7f) * Mathf.Clamp01(fade * 2f - 1f) * Mathf.Clamp01(Rise * 3f - 1.2f);
            }

            // 頭後面那一圈星星
            crown.SetPositionAndRotation(HeadPoint(new Vector3(0f, 0.60f, -0.26f)), rot * headRot);
            for (int i = 0; i < orbit.Length; i++)
            {
                float a = t * 0.35f + i * Mathf.PI / 5f, r = 5.0f + Mathf.Sin(t * 1.3f + i * 1.7f) * 0.12f;
                orbit[i].localPosition = new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f);
                orbit[i].localRotation = Quaternion.Euler(0f, 180f, a * Mathf.Rad2Deg * 0.5f);
            }
            crown.localScale = Vector3.one * Mathf.Clamp01(fade * 1.5f - 0.5f) * Mathf.Lerp(0.2f, 1f, Spread) * Mathf.Clamp01(Rise * 2f - 1f) * (1f - Veil);

            // 漩渦
            poolNow = Mathf.MoveTowards(poolNow, Fly ? 0f : 1f, dt * 1.6f);
            pool.position = new Vector3(Face.x, 0f, Face.z) - Quaternion.Euler(0f, 180f, 0f) * Vector3.forward * Back;
            pool.localScale = Vector3.one * 12.5f * Mathf.SmoothStep(0f, 1f, poolNow) * Mathf.Lerp(0.3f, 1f, fade);
            swirlA.transform.localRotation = Quaternion.Euler(90f, 0f, t * 34f); swirlB.transform.localRotation = Quaternion.Euler(90f, 0f, t * 58f + 90f);

            foreach (var c in claws) Move(c, dt, fly, rot);
        }

        Vector3 Rest(Claw c)
        {
            Vector3 p = new Vector3(Face.x + c.side * (6.6f + downK * 0.7f), 0f, Face.z + 0.2f - downK * 1.2f);
            p.y = -Hand * 1.2f * (1f - Mathf.Min(c.shown, Rise)) + Mathf.Max(0f, Mathf.Sin(t * 1.5f + c.side)) * 0.12f * (1f - downK);
            return p;
        }

        void Move(Claw c, float dt, float fly, Quaternion rot)
        {
            Vector3 p = c.hand.position;
            float tilt = 0f, roll = 0f, curl = Mathf.Sin(t * 1.7f + c.side * 1.3f) * 0.06f, yaw = 180f + c.side * -9f;
            bool streak = false;
            const float Fall = 0.13f, Stay = 0.5f, Home = 0.55f, Up = 5.2f;
            if (c.t < 0f) p = Vector3.Lerp(p, Rest(c), dt <= 0f ? 1f : 1f - Mathf.Exp(-6f * dt));
            else
            {
                c.t += dt;
                if (c.t < c.warn - Fall)   // 舉起來，停在要拍的地方上面；要掃的話先伸到場地外面
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(c.t / (c.warn * 0.55f)));
                    Vector3 over = c.slide > 0f ? c.to + new Vector3(0f, 2.6f, 0f) : c.to + new Vector3(0f, Up + Mathf.Sin(t * 9f) * 0.10f, 1.6f);
                    p = Vector3.Lerp(c.from, over, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
                    tilt = -30f * k; roll = c.slide > 0f ? -c.side * 26f * k : 0f; curl = -0.45f * k;
                }
                else if (c.t < c.warn)
                {
                    float k = (c.t - c.warn + Fall) / Fall;
                    p = Vector3.Lerp(c.slide > 0f ? c.to + new Vector3(0f, 2.6f, 0f) : c.to + new Vector3(0f, Up, 1.6f), c.to, k * k);
                    tilt = Mathf.Lerp(-30f, 6f, k); roll = c.slide > 0f ? -c.side * 26f : 0f; curl = Mathf.Lerp(-0.45f, 0.22f, k);
                    streak = c.slide <= 0f;
                    c.shown = 1f;
                }
                else
                {
                    if (!c.hit) { c.hit = true; if (c.done != null) c.done(); }
                    float w = c.t - c.warn;
                    if (w < c.slide)   // 掃過去
                    {
                        p = Vector3.Lerp(c.to, c.end, w / c.slide) + Vector3.up * 0.25f;
                        roll = -c.side * 26f; curl = 0.30f; streak = true;
                    }
                    else
                    {
                        float k = Mathf.Clamp01((w - c.slide - (c.slide > 0f ? 0f : Stay)) / (c.slide > 0f ? 0.8f : Home));
                        p = Vector3.Lerp(c.slide > 0f ? c.end : c.to, Rest(c), Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (c.slide > 0f ? 6f : 1.8f);
                        roll = c.slide > 0f ? -c.side * 26f * (1f - k) : 0f; curl = 0.22f * (1f - k);
                        if (k >= 1f) c.t = -1f;
                    }
                }
            }
            foreach (var r in c.trail) if (r.emitting != streak) { r.emitting = streak; if (streak) r.Clear(); }
            c.curl = Mathf.Lerp(c.curl, curl + downK * 0.05f, 1f - Mathf.Exp(-16f * dt));
            Quaternion q = Quaternion.Euler(tilt, yaw, roll);
            if (fly > 0f)   // 飛的時候往前伸，像要抓人
            {
                p = Vector3.Lerp(p, body.position + rot * new Vector3(c.side * 3.4f, 0.80f * Tall, 0.9f), fly);
                q = Quaternion.Slerp(q, Quaternion.Euler(-12f, yawNow - c.side * 8f, 0f), fly);
            }
            c.hand.SetPositionAndRotation(p, q);
            Set(c.look, "_Head", new Vector4(c.curl, 0f, 0f, 0f));
            Set(c.look, "_Veil", Veil * 0.7f);
        }
    }
}
