using System.Collections.Generic;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 音效和音樂（第 10 批）。音效放在 Resources/Audio/Sfx（同一種有好幾個就叫 hit_1、hit_2…，每次隨機挑一個），
    /// 音樂放在 Resources/Audio/Music，會看現在在哪裡、打不打魔王自己換，換的時候慢慢淡入淡出。
    /// 十個關卡、十個魔王各有自己的曲子（第 17 批）。
    /// 音量存在 PlayerPrefs，不寫進存檔。自動測試時不會發出聲音。
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        const int Voices = 20;
        const float FadeTime = 1.2f;

        static GameAudio inst;
        static readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        /// <summary>每種音效播過幾次（測試用）</summary>
        public static readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        /// <summary>現在播的音樂（測試用）；"" = 安靜</summary>
        public static string Song { get; private set; }

        readonly AudioSource[] voice = new AudioSource[Voices];
        int next;
        AudioSource song, oldSong;
        float check, fade = 1f;

        // ───────────────────────── 音量 ─────────────────────────

        static float musicVol = -1f, sfxVol = -1f;
        public static float MusicVol
        {
            get { if (musicVol < 0f) musicVol = PlayerPrefs.GetFloat("MusicVol", 0.5f); return musicVol; }
            set { if (Mathf.Approximately(value, MusicVol)) return; musicVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("MusicVol", musicVol); }
        }
        public static float SfxVol
        {
            get { if (sfxVol < 0f) sfxVol = PlayerPrefs.GetFloat("SfxVol", 0.8f); return sfxVol; }
            set { if (Mathf.Approximately(value, SfxVol)) return; sfxVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("SfxVol", sfxVol); }
        }

        /// <summary>每種音效原本錄的大小聲不一樣，在這裡調平</summary>
        static float Gain(string name)
        {
            if (name.StartsWith("nox_")) return 0.9f;   // 魔王變身（第 22 批）：做的時候就調好大小聲了
            if (name.StartsWith("sk_cut")) return 0.6f;   // 出招（第 22 批）
            if (name.StartsWith("sk_")) return 0.8f;
            if (name.StartsWith("imp_")) return 0.55f;
            if (name.StartsWith("bas_") || name.StartsWith("cast_")) return 0.5f;
            switch (name)
            {
                case "swing": case "arrow": return 0.45f;
                case "heavy": return 0.6f;
                case "hit": return 0.7f;
                case "cut": return 0.4f;
                case "crit": return 0.6f;
                case "slam": case "boom": return 0.8f;
                case "roll": return 0.7f;
                case "hurt": return 0.9f;
                case "die": case "slime": return 0.55f;
                case "roar": return 0.65f;
                case "warn": return 0.35f;
                case "perfect": case "break": return 0.8f;
                case "levelup": return 0.6f;
                case "heal": case "ready": return 0.45f;
                case "cast": case "skill": return 0.5f;
                case "ult": return 0.8f;
                case "click": return 0.4f;
                case "fire": case "wind": return 0.6f;
                case "ice": return 0.55f;
                case "gate": return 0.7f;
            }
            return 0.6f;
        }

        // ───────────────────────── 音效 ─────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            bool quiet = Application.isBatchMode;   // 自動測試、截圖時不出聲
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a.EndsWith("test") || a == "-shot") quiet = true;
            AudioListener.volume = quiet ? 0f : 1f;
            Song = "";
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<GameAudio>();
        }

        void Awake()
        {
            for (int i = 0; i < Voices; i++) voice[i] = NewSource();
            song = NewSource();
            oldSong = NewSource();
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // 斜上方的鏡頭離人很遠，3D 音效會太小聲：左右和遠近自己算
            return s;
        }

        /// <summary>這種音效的所有檔案：name，或 name_1、name_2…</summary>
        public static AudioClip[] ClipsOf(string name)
        {
            AudioClip[] list;
            if (clips.TryGetValue(name, out list)) return list;
            var found = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Audio/Sfx/" + name);
            if (one != null) found.Add(one);
            else
                for (int i = 1; i < 10; i++)
                {
                    one = Resources.Load<AudioClip>("Audio/Sfx/" + name + "_" + i);
                    if (one == null) break;
                    found.Add(one);
                }
            if (found.Count == 0) Debug.LogWarning("[Audio] 找不到音效 " + name);
            clips[name] = list = found.ToArray();
            return list;
        }

        /// <summary>播一個音效。gap 秒內重複叫同一種就只播一次（一刀砍到五隻怪也只響一下）</summary>
        public static void Sfx(string name, float vol = 1f, float gap = 0.06f, float pan = 0f)
        {
            if (inst == null) return;
            float t;
            if (last.TryGetValue(name, out t) && Time.unscaledTime - t < gap && Time.unscaledTime >= t) return;
            var list = ClipsOf(name);
            if (list.Length == 0) return;
            last[name] = Time.unscaledTime;
            int n;
            Played.TryGetValue(name, out n);
            Played[name] = n + 1;
            if (SfxVol <= 0f || vol <= 0f) return;
            inst.Play(list[Random.Range(0, list.Length)], Gain(name) * vol * SkillSound.Under(name) * SfxVol, pan);
        }

        /// <summary>在某個位置發出的音效：離玩家越遠越小聲，在畫面左邊就偏左邊</summary>
        public static void SfxAt(string name, Vector3 pos, float vol = 1f, float gap = 0.06f)
        {
            var p = PlayerController.Instance;
            if (p == null) return;
            Vector3 d = pos - p.transform.position;
            d.y = 0f;
            float near = 1f - Mathf.Clamp01((d.magnitude - 8f) / 22f);
            if (near <= 0f) return;
            var cam = CameraController.Instance;
            float pan = cam != null ? Mathf.Clamp(Vector3.Dot(cam.transform.right, d) / 16f, -0.7f, 0.7f) : 0f;
            Sfx(name, vol * near, gap, pan);
        }

        void Play(AudioClip clip, float vol, float pan)
        {
            AudioSource s = null;
            for (int i = 0; i < Voices; i++)   // 先找沒在播的，都在播就蓋掉最舊的
            {
                next = (next + 1) % Voices;
                if (!voice[next].isPlaying) { s = voice[next]; break; }
            }
            if (s == null) { next = (next + 1) % Voices; s = voice[next]; }
            s.clip = clip;
            s.volume = vol;
            s.pitch = clip.name.StartsWith("nox_") ? 1f : clip.name.StartsWith("sk_") ? Random.Range(0.98f, 1.02f) : Random.Range(0.94f, 1.06f);   // 變身、出招的聲音要對準畫面；其他每次高低音差一點點，連打才不會像機器
            s.panStereo = pan;
            s.Play();
        }

        // ───────────────────────── 音樂 ─────────────────────────

        /// <summary>現在該播哪一首</summary>
        public static string Want()
        {
            if (TitleScreen.Active || StageEnding.Busy) return "title";   // 道別和尾聲也用這首，比較安靜
            if (MapRegistry.Current == null) return Song;
            if (StoryMode.On && StoryShow.Music != null) return StoryShow.Music;   // 演出自己選的曲子（第 31 批）
            var s = StageManager.Instance;
            if (StageManager.Active && s != null)
                switch (s.phase)
                {
                    case StageManager.Phase.Boss: return s.boss != null && s.boss.Dragon != null ? "boss_10b" : BossSong(s.info.no);
                    case StageManager.Phase.Change: return NoxChange.Roared ? "boss_10b" : "";   // 變身時先安靜，魔龍吼出來那一刻才進第二首（第 22 批）
                    case StageManager.Phase.Intro: return s.boss != null ? BossSong(s.info.no) : StageSong(s.info.no);
                    case StageManager.Phase.Clear: return "victory";
                    case StageManager.Phase.Fail: return "";
                    default: return StageSong(s.info.no);   // 打小怪、補給點都是這一關的曲子，不會一直換
                }
            if (MatchManager.Active) return "battle";
            if (StoryMode.On && MapRegistry.Current.id == StoryScene.Village && StoryMode.Now >= StoryMode.Step.Practice && StoryMode.Now <= StoryMode.Step.Lantern) return "festival";   // 星辰祭（第 31 批）
            return MapRegistry.Current.town || MapRegistry.Current.id == StoryScene.Village ? "town" : "field";
        }

        /// <summary>第 no 關的曲子</summary>
        public static string StageSong(int no) { return "stage_" + no.ToString("00"); }
        /// <summary>第 no 關魔王的曲子（巨蟲母后、霜牙巨人用原本就有的兩首）</summary>
        public static string BossSong(int no) { return no == 3 ? "boss" : no == 8 ? "boss2" : "boss_" + no.ToString("00"); }

        /// <summary>每首錄的大小聲不一樣，在這裡調平（量過整首的平均音量）</summary>
        static float SongGain(string name)
        {
            switch (name)
            {
                case "stage_03": return 1.25f;
                case "stage_06": return 1.25f;
                case "stage_09": return 1.15f;
                case "stage_10": case "boss_09": return 0.80f;
                case "boss_06": return 0.90f;
                case "boss_10": return 0.66f;
                case "boss_10b": return 0.85f;
                case "boss2": return 0.55f;
            }
            return 1f;
        }

        /// <summary>魔龍發怒以後，音樂慢慢加快 6%，越打越緊張（第 23 批）</summary>
        public static float SongSpeed()
        {
            var s = StageManager.Instance;
            var d = Song == "boss_10b" && s != null && s.boss != null && !s.boss.IsDead ? s.boss.boss as BossNoxDragon : null;
            return d != null && d.Enraged ? 1.06f : 1f;
        }

        /// <summary>有些曲子不是做成循環的，結尾會收掉：播到這一秒就淡出，同時從頭淡入。0 = 頭尾接得起來，照一般循環</summary>
        static float SongEnd(string name)
        {
            switch (name)
            {
                case "stage_02": return 162.5f;
                case "stage_03": return 66.5f;
                case "stage_07": return 60.2f;
                case "stage_09": return 49.6f;
                case "boss_02": return 63.6f;
                case "boss_09": return 123.6f;
            }
            return 0f;
        }

        void Update()
        {
            check -= Time.unscaledDeltaTime;
            if (check <= 0f)
            {
                check = 0.25f;
                string want = Want();
                if (want != Song) Change(want);
            }
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / FadeTime);
            float end = SongEnd(Song);
            if (end > 0f && fade >= 1f && song.isPlaying && song.time >= end) Swap(song.clip);   // 接回開頭
            song.volume = Mathf.Clamp01(MusicVol * SongGain(Song)) * fade;
            song.pitch = Mathf.MoveTowards(song.pitch, SongSpeed(), Time.unscaledDeltaTime * 0.04f);   // 慢慢加快，聽不出接點
            oldSong.volume = Mathf.Min(oldSong.volume, oldTop * (1f - fade));
            if (fade >= 1f && oldSong.isPlaying) oldSong.Stop();
        }

        void Change(string name)
        {
            var clip = name == "" ? null : Resources.Load<AudioClip>("Audio/Music/" + name);
            if (name != "" && clip == null) Debug.LogWarning("[Audio] 找不到音樂 " + name);
            Song = name;
            Swap(clip);
            song.loop = name != "victory";   // 過關的音樂只播一次
        }

        float oldTop = 1f;

        /// <summary>現在的曲子淡出，clip 從頭淡入</summary>
        void Swap(AudioClip clip)
        {
            var t = oldSong; oldSong = song; song = t;
            oldTop = oldSong.volume;
            fade = 0f;
            song.Stop();
            song.clip = clip;
            song.pitch = 1f;
            song.loop = true;
            song.volume = 0f;
            if (clip != null) song.Play();
        }
    }
}
