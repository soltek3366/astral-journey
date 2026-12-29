using System.Collections;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 結局（第 12 批）：打贏諾克斯以後星核拼回去，莉娜和哥哥出現，好好說再見；
    /// 第一次回到城鎮時播尾聲（嚮導送來哥哥的信、把水晶放上記憶之碑），最後是結束畫面。
    /// </summary>
    public static class StageEnding
    {
        /// <summary>結局正在演：玩家不能動、播結局的音樂</summary>
        public static bool Busy;
        /// <summary>結束畫面播到第幾秒，負的 = 沒有在播</summary>
        public static float Credits = -1f;
        public const float PageTime = 5.2f;
        public const int Pages = 5;

        static readonly Color StarLight = new Color(1f, 0.93f, 0.70f), Blue = new Color(0.65f, 0.85f, 1f);

        public static void Reset() { Busy = false; Credits = -1f; }

        // ───────────────────────── 人物 ─────────────────────────

        /// <summary>站著說話的人（只有外型和待機動作）</summary>
        public static GameObject Person(Transform parent, string who, Vector3 pos, Vector3 lookAt)
        {
            string model = "chr_swordsman";
            Color tint = Color.white;
            float size = 1f;
            switch (who)
            {
                case "哥哥": tint = new Color(1.05f, 1.02f, 1.10f); size = 1.06f; break;
                case "莉娜": model = "chr_female_mage"; tint = new Color(1.10f, 1.06f, 0.92f); size = 0.84f; break;
                case "諾克斯": model = "chr_nox"; tint = new Color(1.7f, 1.6f, 1.8f); break;
                case "雷歐": model = "chr_mage"; tint = new Color(0.70f, 0.66f, 1.05f); break;
                case "星語嚮導": model = "chr_guide"; break;
            }
            var go = new GameObject("Ending_" + who);
            go.transform.SetParent(parent, false);
            pos.y = 0f;
            go.transform.position = pos;
            Vector3 d = lookAt - pos; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d.normalized + Vector3.back * 0.45f);   // 稍微轉向鏡頭
            var man = CharacterModels.Spawn(model, go.transform, CharacterModels.Height * size);
            if (man != null && tint != Color.white) foreach (var r in man.GetComponentsInChildren<Renderer>()) r.material.color *= tint;
            var talk = TalkPose.Attach(man, who);   // 說話時的動作（第 19 批）
            if (talk != null) talk.KeepRight = who == "莉娜";   // 右邊有提燈
            if (who == "哥哥" && man != null) Scarf(man, size);
            if (who == "莉娜") Lantern(go.transform);
            BlobShadow.Attach(go.transform, 1f);
            return go;
        }

        /// <summary>哥哥的藍圍巾：脖子一圈，後面垂下兩條</summary>
        static void Scarf(Transform man, float size)
        {
            Transform neck = null;
            foreach (var t in man.GetComponentsInChildren<Transform>()) if (t.name.ToLowerInvariant().EndsWith("neck")) neck = t;
            var s = new GameObject("Scarf").transform;
            s.SetParent(man.parent, false);
            float y = neck != null ? neck.position.y - man.parent.position.y : 1.62f * size;
            s.localPosition = new Vector3(0f, y + 0.02f, 0f);
            Color a = new Color(0.07f, 0.24f, 0.70f), b = new Color(0.10f, 0.32f, 0.82f);
            for (int i = 0; i < 40; i++)   // 兩圈疊在一起
            {
                float ang = i * 18f * Mathf.Deg2Rad, up = i < 20 ? 0.05f : -0.06f, r = i < 20 ? 0.24f : 0.29f;
                WorldBuilder.Part(PrimitiveType.Sphere, s, new Vector3(Mathf.Sin(ang) * r, up - Mathf.Cos(ang) * 0.04f, Mathf.Cos(ang) * r * 0.9f), new Vector3(0.24f, 0.17f, 0.20f), i < 20 ? b : a, Quaternion.Euler(0f, i * 18f, 0f));
            }
            foreach (float x in new[] { -0.13f, 0.12f })
                WorldBuilder.Part(PrimitiveType.Cube, s, new Vector3(x, -0.36f, -0.34f), new Vector3(0.20f, 0.74f, 0.06f), x < 0f ? a : b, Quaternion.Euler(14f, 0f, x * 60f));
            if (neck != null) s.SetParent(neck, true);
        }

        /// <summary>莉娜的提燈</summary>
        static void Lantern(Transform who)
        {
            var l = new GameObject("Lantern").transform;
            l.SetParent(who, false);
            l.localPosition = new Vector3(0.72f, 0.62f, 0.30f);
            Color gold = new Color(0.80f, 0.62f, 0.28f);
            WorldBuilder.Part(PrimitiveType.Cube, l, new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.30f, 0.24f), new Color(1f, 0.92f, 0.60f));
            WorldBuilder.Part(PrimitiveType.Cube, l, new Vector3(0f, 0.19f, 0f), new Vector3(0.32f, 0.07f, 0.32f), gold);
            WorldBuilder.Part(PrimitiveType.Cube, l, new Vector3(0f, -0.18f, 0f), new Vector3(0.32f, 0.06f, 0.32f), gold);
            var f = l.gameObject.AddComponent<ForestGlow>();
            f.range = 6f; f.day = 1.2f; f.night = 1.8f; f.color = new Color(1f, 0.84f, 0.50f);
        }

        /// <summary>從光裡出現</summary>
        static GameObject Appear(Transform parent, string who, Vector3 pos, Vector3 lookAt)
        {
            SkillFx.Flash(pos + Vector3.up * 1.5f, StarLight, 9f, 2.5f, 0.8f);
            SkillFx.Shockwave(pos, StarLight, 0.3f, 3f, 0.7f);
            SkillFx.Burst(pos + Vector3.up * 1.2f, StarLight, 30, 2.4f, 0.22f, 1.2f, -0.6f);
            GameAudio.Sfx("heal");
            return Person(parent, who, pos, lookAt);
        }

        /// <summary>化成光，回到天上</summary>
        static void Fade(GameObject who, Vector3 star)
        {
            if (who == null) return;
            Vector3 at = who.transform.position + Vector3.up * 1.4f;
            SkillFx.Burst(at, StarLight, 60, 2.2f, 0.22f, 1.6f, -1.2f);
            SkillFx.Glow(at, StarLight, 1f, 5f, 0.8f);
            SkillFx.Trail(at, star, 1.6f, StarLight, 0.9f, 1.4f);
            Object.Destroy(who);
        }

        // ───────────────────────── 道別 ─────────────────────────

        /// <summary>打贏諾克斯、看完他的記憶以後：星核拼好，莉娜和哥哥出現</summary>
        public static IEnumerator Farewell(StageManager s, Monster friend)
        {
            var P = PlayerController.Instance;
            var cc = CameraController.Instance;
            Busy = true;
            float far = cc != null ? cc.distance : 0f;
            Vector3 mid = new Vector3(s.info.bossX, 0f, 0f);   // 站到場地中間，四個人才不會擠在牆邊
            P.transform.position = mid + new Vector3(-1.6f, 0f, 0f);
            P.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, -0.45f));
            Vector3 noxAt = mid + new Vector3(1.6f, 0f, 0f), linaAt = mid + new Vector3(3.9f, 0f, 0.1f), broAt = mid + new Vector3(-4f, 0f, 0.1f);
            GameObject nox = null, lina = null, bro = null;
            if (friend != null) Object.Destroy(friend.gameObject);
            nox = Person(s.transform, "諾克斯", noxAt, linaAt);

            // 星核拼回去，天慢慢亮起來
            var look = new GameObject("EndingLook").transform;
            look.SetParent(s.transform, false);
            var core = StarCore.Now;
            var sky = StageSky.Now;
            look.position = mid + new Vector3(0f, core != null ? 6f : 0f, 3f);
            if (cc != null) { cc.target = look; cc.distance = cc.minDistance + 6f; }
            GameAudio.Sfx("levelup");
            Vector3 star = core != null ? core.transform.position : mid + Vector3.up * 16f;
            for (int i = 0; i < 10; i++) SkillFx.Trail(P.transform.position + Vector3.up * 1.5f, star, 1f + i * 0.12f, i % 2 == 0 ? StarLight : Blue, 0.7f, 1.2f);   // 十塊碎片飛上天
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01((t - 0.6f) / 2.4f);
                if (core != null) core.Mend = k;
                if (sky != null) sky.Dawn = k;
                yield return null;
            }
            if (core != null) core.Mend = 1f;
            SkillFx.Flash(star, StarLight, 60f, 3f, 1f);
            GameAudio.Sfx("break");
            if (cc != null) { look.position = mid + new Vector3(2.4f, 0f, 0f); cc.distance = cc.minDistance; }

            s.StartCoroutine(StageStory.Play(s.info.no, StageStory.Ending));
            while (StageStory.Active)
            {
                string who = StageStory.Speaker;
                if (lina == null && who == "莉娜") lina = Appear(s.transform, "莉娜", linaAt, noxAt);
                if (bro == null && lina != null && who == "旁白")
                {
                    bro = Appear(s.transform, "哥哥", broAt, P.transform.position);
                    P.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, -0.45f));
                    look.position = mid + new Vector3(-1.8f, 0f, 0f);
                }
                yield return null;
            }
            Fade(lina, star);
            Fade(bro, star);
            look.position = mid + new Vector3(0f, 4f, 2f);
            GameAudio.Sfx("heal");
            yield return new WaitForSeconds(1f);
            for (float t = 0f; t < 2f; t += Time.deltaTime)   // 星核帶著他們升回天上
            {
                if (core != null) core.transform.position = star + Vector3.up * (t * t * 5f);
                yield return null;
            }
            if (nox != null) nox.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, -0.5f));
            if (cc != null) { cc.target = P.transform; cc.distance = far; }
            Busy = false;
        }

        // ───────────────────────── 尾聲 ─────────────────────────

        static int Last { get { return StageDatabase.Count - 1; } }
        static bool SawLast(int part) { return (StageProgress.Seen[Last] & (1 << part)) != 0; }

        /// <summary>道別過了、還沒看過尾聲：下次回到城鎮就播</summary>
        public static bool WantsEpilogue { get { return !StageStory.Off && StageProgress.Top[Last] > 0 && SawLast(StageStory.Ending) && !SawLast(StageStory.Epilogue); } }
        /// <summary>故事結束了：水晶放在記憶之碑上，圖鑑可以重看道別和尾聲</summary>
        public static bool Ended { get { return StageProgress.Top[Last] > 0 && !WantsEpilogue; } }

        /// <summary>城鎮蓋好的時候呼叫：該播尾聲就放一個導演在場上</summary>
        public static void TryTown(Transform world)
        {
            Reset();   // 道別到一半就離開也不會卡住
            if (!SaveSystem.Adventure || !WantsEpilogue) return;
            var go = new GameObject("Epilogue");
            go.transform.SetParent(world, false);
            go.AddComponent<EpilogueScene>();
        }
    }

    /// <summary>尾聲：大家在記憶之碑旁邊等旅人回來</summary>
    public class EpilogueScene : MonoBehaviour
    {
        GameObject gate;   // 關卡之門剛好擋在鏡頭前面，演的時候先收起來

        void OnDestroy() { StageEnding.Reset(); if (gate != null) gate.SetActive(true); }

        IEnumerator Start()
        {
            StageEnding.Busy = true;
            while (MapTravel.Busy || TitleScreen.Active || PlayerController.Instance == null || MemoryStone.Now == null) yield return null;
            var P = PlayerController.Instance;
            var stone = MemoryStone.Now;
            gate = GameObject.Find("NPC_StageGate");
            if (gate != null) gate.SetActive(false);
            Vector3 s = stone.transform.position;
            P.transform.position = Obstacles.PushOut(s + new Vector3(3.3f, 0f, -1.5f));   // 離石碑遠一點，中間的路燈才不會擋到臉
            Vector3 p = P.transform.position;
            P.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, -0.45f));
            StageEnding.Person(transform, "諾克斯", p + new Vector3(2f, 0f, 0f), p);
            StageEnding.Person(transform, "雷歐", p + new Vector3(3.7f, 0f, 0.4f), p);
            var cc = CameraController.Instance;
            var look = new GameObject("EpilogueLook").transform;
            look.SetParent(transform, false);
            look.position = p + new Vector3(1.2f, 0f, 0f);
            float far = cc != null ? cc.distance : 0f;
            if (cc != null) { cc.target = look; cc.distance = cc.minDistance; cc.SnapToTarget(); }
            yield return new WaitForSeconds(1.2f);

            GameObject guide = null;
            bool set = false, night = false;
            StartCoroutine(StageStory.Play(StageDatabase.Count, StageStory.Epilogue));
            yield return null;
            while (StageStory.Active)
            {
                if (guide == null && StageStory.Speaker == "星語嚮導")
                {
                    guide = StageEnding.Person(transform, "星語嚮導", p + new Vector3(0.4f, 0f, 2f), p);
                    P.transform.rotation = Quaternion.LookRotation(new Vector3(0.2f, 0f, 1f));
                }
                if (!set && StageStory.Text.StartsWith("旅人把水晶"))
                {
                    set = true;
                    look.position = s + new Vector3(2.2f, 0f, 0f);
                    P.transform.rotation = Quaternion.LookRotation(s - p);
                    stone.PlaceCrystal();
                }
                if (StageStory.Text.StartsWith("那天晚上")) night = true;
                if (night && (DayCycle.Hour < 21f && DayCycle.Hour > 5f)) DayCycle.Hour = Mathf.MoveTowards(DayCycle.Hour, 21f, Time.deltaTime * 5f);   // 天色慢慢暗下來
                yield return null;
            }
            stone.PlaceCrystal();
            DayCycle.Hour = 21f;
            StageProgress.Seen[StageDatabase.Count - 1] |= 1 << StageStory.Epilogue;
            SaveSystem.Save(P);
            yield return new WaitForSeconds(1.2f);

            // 結束畫面：點一下看下一頁，Esc 直接結束
            for (StageEnding.Credits = 0f; StageEnding.Credits < StageEnding.PageTime * StageEnding.Pages; StageEnding.Credits += Time.unscaledDeltaTime)
            {
                yield return null;
                if (GameInput.KeyDown(GKey.Escape)) break;
                if (GameInput.LeftDown || GameInput.KeyDown(GKey.Space) || GameInput.KeyDown(GKey.F))
                    StageEnding.Credits = (Mathf.Floor(StageEnding.Credits / StageEnding.PageTime) + 1f) * StageEnding.PageTime;
            }
            StageEnding.Reset();
            if (cc != null) { cc.target = P.transform; cc.distance = far; }
            GameUI.Banner("謝謝你玩到這裡", "困難、極限和討伐任務還可以繼續挑戰", new Color(1f, 0.84f, 0.35f));
            Destroy(gameObject);
        }
    }
}
