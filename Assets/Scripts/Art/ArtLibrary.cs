using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>每個角色資料夾裡的 config.json（全部欄位都可省略，用預設值）</summary>
    [Serializable]
    public class SheetConfig
    {
        public string displayName;          // 在遊戲裡顯示的名字（職業外觀選單）
        public int frameWidth = 64;         // 每一格的寬（像素）
        public int frameHeight = 96;        // 每一格的高（像素）
        public int directions = 8;          // 1、4、5 或 8 個方向（= 圖片的列數）
        public string[] rowOrder;           // 每一列是哪個方向，例如 ["S","SW","W","NW","N","NE","E","SE"]
        public bool mirror = true;          // 缺少的方向是否用左右翻轉補齊（E↔W）
        public float worldHeight = 2.7f;    // 一格在遊戲裡多高（公尺）
        public float pivotY = 4f;           // 腳底距離格子底部幾像素
        public float fps = 8f;              // 一般動作每秒幾格
        public float attackFps = 12f;       // 攻擊動作每秒幾格
        public bool pixelArt = true;        // true = 像素風（不模糊）
        public float pixelsPerUnit;         // >0 時用「幾像素 = 1 公尺」，取代 worldHeight（各動作格子大小不同時用）
        public ActionSpec[] actionSpecs;    // 個別動作的設定（素材包每個動作格子大小不同時用）
    }

    /// <summary>單一動作的設定。pivotX / pivotY 是「腳底」距離格子左上角的像素（多數素材包的寫法）</summary>
    [Serializable]
    public class ActionSpec
    {
        public string name;                 // 遊戲動作：idle / walk / attack / hurt / sit / dead
        public string file;                 // 圖檔名稱（不含 .png），例如 death、run
        public int frameWidth, frameHeight; // 0 = 用整體設定
        public float pivotX = -1f, pivotY = -1f;
        public int frames;                  // 每列幾格（0 = 自動偵測）
        public float fps;                   // 0 = 用整體設定
        public bool loop = true;            // false = 播一次停在最後一格
    }

    /// <summary>一個角色的所有動作：action → [方向列][影格]</summary>
    public class SpriteSet
    {
        public string id;
        public SheetConfig cfg;
        public string[] rows;
        public readonly Dictionary<string, Sprite[][]> actions = new Dictionary<string, Sprite[][]>();
        public readonly Dictionary<string, float> fps = new Dictionary<string, float>();
        public readonly Dictionary<string, bool> loop = new Dictionary<string, bool>();

        public bool Has(string action) { return actions.ContainsKey(action); }

        public Sprite[][] Get(string action)
        {
            if (actions.TryGetValue(action, out var a)) return a;
            if (action != "idle" && actions.TryGetValue("idle", out a)) return a;
            foreach (var kv in actions) return kv.Value;
            return null;
        }

        public float Fps(string action)
        {
            if (fps.TryGetValue(action, out var f) && f > 0f) return f;
            return action == "attack" ? cfg.attackFps : cfg.fps;
        }

        public bool Loops(string action)
        {
            if (loop.TryGetValue(action, out var l)) return l;
            return action != "dead";
        }

        /// <summary>這個動作播一輪要幾秒</summary>
        public float Duration(string action)
        {
            var rows = Get(action);
            if (rows == null || rows.Length == 0 || rows[0] == null) return 0f;
            return rows[0].Length / Mathf.Max(1f, Fps(action));
        }
    }

    /// <summary>
    /// 外部美術素材讀取：把圖片放進 exe 旁邊的 Art 資料夾（或專案的 StreamingAssets/Art）就會自動套用，
    /// 沒放的部分繼續使用程式繪製的預設美術。格式說明見「素材規格說明.md」。
    /// </summary>
    public static class ArtLibrary
    {
        public static readonly string[] Actions = { "idle", "walk", "attack", "hurt", "sit", "dead" };

        static List<string> roots;
        static readonly Dictionary<string, SpriteSet> cache = new Dictionary<string, SpriteSet>();

        /// <summary>exe 旁邊的 Art 資料夾（編輯器中是專案根目錄的 Art）</summary>
        public static string ExternalArtFolder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Art");

        static List<string> Roots()
        {
            if (roots != null) return roots;
            roots = new List<string>();
            TryAdd(ExternalArtFolder);
            TryAdd(Path.Combine(Application.streamingAssetsPath, "Art"));
            return roots;
        }

        static void TryAdd(string p)
        {
            try { if (Directory.Exists(p) && !roots.Contains(p)) roots.Add(p); } catch (Exception) { }
        }

        // ───────────────────────── 角色 / 怪物 / NPC ─────────────────────────

        public static SpriteSet Load(string category, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = category + "/" + id;
            if (cache.TryGetValue(key, out var s)) return s;
            s = null;
            foreach (var r in Roots())
            {
                string dir = Path.Combine(r, category, id);
                if (!Directory.Exists(dir)) continue;
                s = LoadDir(dir, id);
                if (s != null) break;
            }
            if (s == null) s = LoadPacked(category, id); // 打包在遊戲裡的素材（Assets/Resources/ArtPacks）
            cache[key] = s;
            return s;
        }

        // ───────────────── 打包在遊戲裡的素材（授權要求不能以散檔發佈時用） ─────────────────

        const string PackRoot = "ArtPacks";
        static List<string> packIndex;

        /// <summary>Resources/ArtPacks/index.json 列出所有打包素材，例如 "Characters/beginner_action"</summary>
        static List<string> PackIndex()
        {
            if (packIndex != null) return packIndex;
            packIndex = new List<string>();
            var idx = Resources.Load<TextAsset>(PackRoot + "/index");
            if (idx != null)
                foreach (var line in idx.text.Split('\n'))
                {
                    string l = line.Trim().Trim('"', ',', '[', ']', ' ');
                    if (l.Length > 0 && l.Contains("/")) packIndex.Add(l);
                }
            return packIndex;
        }

        static SpriteSet LoadPacked(string category, string id)
        {
            if (!PackIndex().Contains(category + "/" + id)) return null;
            string basePath = PackRoot + "/" + category + "/" + id + "/";
            var cfgAsset = Resources.Load<TextAsset>(basePath + "config");
            return LoadSet("(內建) " + category + "/" + id, id, cfgAsset != null ? cfgAsset.text : null,
                file => Resources.Load<Texture2D>(basePath + file));
        }

        /// <summary>列出某類別底下的所有素材資料夾（底線開頭的會被忽略，例如 _範本）</summary>
        public static List<string> List(string category)
        {
            var list = new List<string>();
            foreach (var r in Roots())
            {
                string dir = Path.Combine(r, category);
                if (!Directory.Exists(dir)) continue;
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    string name = Path.GetFileName(sub);
                    if (name.StartsWith("_") || list.Contains(name)) continue;
                    list.Add(name);
                }
            }
            foreach (var entry in PackIndex())
            {
                if (!entry.StartsWith(category + "/")) continue;
                string name = entry.Substring(category.Length + 1);
                if (!list.Contains(name)) list.Add(name);
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        public static string[] DefaultRows(int d)
        {
            switch (d)
            {
                case 1: return new[] { "S" };
                case 4: return new[] { "S", "W", "N", "E" };
                case 5: return new[] { "S", "SW", "W", "NW", "N" };
                default: return new[] { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
            }
        }

        static SpriteSet LoadDir(string dir, string id)
        {
            string cj = Path.Combine(dir, "config.json");
            string cfgText = File.Exists(cj) ? File.ReadAllText(cj) : null;
            return LoadSet(dir, id, cfgText, file =>
            {
                string f = Path.Combine(dir, file + ".png");
                if (!File.Exists(f)) return null;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                return tex.LoadImage(File.ReadAllBytes(f)) ? tex : null;
            });
        }

        /// <summary>共用的讀取流程：設定 → 每個動作找圖 → 依格子大小切成 [方向列][影格]</summary>
        static SpriteSet LoadSet(string label, string id, string cfgText, Func<string, Texture2D> loadTex)
        {
            try
            {
                var cfg = new SheetConfig();
                if (!string.IsNullOrEmpty(cfgText)) JsonUtility.FromJsonOverwrite(cfgText, cfg);
                cfg.frameWidth = Mathf.Max(1, cfg.frameWidth);
                cfg.frameHeight = Mathf.Max(1, cfg.frameHeight);
                cfg.worldHeight = Mathf.Max(0.1f, cfg.worldHeight);

                var set = new SpriteSet { id = id, cfg = cfg };
                set.rows = cfg.rowOrder != null && cfg.rowOrder.Length > 0 ? cfg.rowOrder : DefaultRows(cfg.directions);

                foreach (var act in Actions)
                {
                    ActionSpec spec = null;
                    if (cfg.actionSpecs != null)
                        foreach (var sp in cfg.actionSpecs) if (sp != null && sp.name == act) { spec = sp; break; }

                    var tex = loadTex(spec != null && !string.IsNullOrEmpty(spec.file) ? spec.file : act);
                    if (tex == null) continue;
                    tex.filterMode = cfg.pixelArt ? FilterMode.Point : FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;

                    int fw = spec != null && spec.frameWidth > 0 ? spec.frameWidth : cfg.frameWidth;
                    int fh = spec != null && spec.frameHeight > 0 ? spec.frameHeight : cfg.frameHeight;
                    fw = Mathf.Min(fw, tex.width); fh = Mathf.Min(fh, tex.height);
                    int cols = Mathf.Max(1, tex.width / fw), rowCount = Mathf.Max(1, tex.height / fh);
                    if (spec != null && spec.frames > 0) cols = Mathf.Min(cols, spec.frames);
                    int useRows = Mathf.Min(rowCount, set.rows.Length);
                    float ppu = cfg.pixelsPerUnit > 0f ? cfg.pixelsPerUnit : fh / cfg.worldHeight;
                    Vector2 pivot = spec != null && spec.pivotX >= 0f && spec.pivotY >= 0f
                        ? new Vector2(spec.pivotX / fw, 1f - spec.pivotY / fh)        // 左上角起算 → Unity 左下角起算
                        : new Vector2(0.5f, Mathf.Clamp01(cfg.pivotY / fh));
                    bool canScan = tex.isReadable && (spec == null || spec.frames <= 0);

                    var arr = new Sprite[useRows][];
                    for (int r = 0; r < useRows; r++)
                    {
                        var frames = new List<Sprite>();
                        for (int c = 0; c < cols; c++)
                        {
                            var rect = new Rect(c * fw, tex.height - (r + 1) * fh, fw, fh);
                            if (c > 0 && canScan && IsEmpty(tex, rect)) break; // 空白格 = 這列的影格到此為止
                            frames.Add(Sprite.Create(tex, rect, pivot, ppu, 0, SpriteMeshType.FullRect));
                        }
                        arr[r] = frames.ToArray();
                    }
                    set.actions[act] = arr;
                    if (spec != null)
                    {
                        if (spec.fps > 0f) set.fps[act] = spec.fps;
                        set.loop[act] = spec.loop;
                    }
                }
                if (set.actions.Count == 0) return null;
                Debug.Log("[Art] 已載入 " + label + "（動作 " + string.Join(",", new List<string>(set.actions.Keys)) + "）");
                return set;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Art] 讀取失敗 " + label + "：" + e.Message);
                return null;
            }
        }

        static bool IsEmpty(Texture2D t, Rect r)
        {
            var px = t.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
            for (int i = 0; i < px.Length; i += 3)
                if (px[i].a > 0.02f) return false;
            return true;
        }

        // ───────────────────────── 玩家可選的外觀清單 ─────────────────────────

        static string[] outfitIds, outfitNames;

        /// <summary>內建 7 套＋Art/Characters 裡的自訂角色（id 以 custom: 開頭）</summary>
        public static void Outfits(out string[] ids, out string[] names)
        {
            if (outfitIds == null)
            {
                var il = new List<string>(SpriteFactory.OutfitIds);
                var nl = new List<string>(SpriteFactory.OutfitNames);
                foreach (var folder in List("Characters"))
                {
                    var set = Load("Characters", folder);
                    if (set == null) continue;
                    il.Add("custom:" + folder);
                    nl.Add(string.IsNullOrEmpty(set.cfg.displayName) ? folder : set.cfg.displayName);
                }
                outfitIds = il.ToArray();
                outfitNames = nl.ToArray();
            }
            ids = outfitIds;
            names = outfitNames;
        }

        // ───────────────────────── 場景素材 ─────────────────────────

        public static Texture2D LoadEnvTexture(string fileNameNoExt, bool repeat = true)
        {
            foreach (var r in Roots())
            {
                string f = Path.Combine(r, "Environment", fileNameNoExt + ".png");
                if (!File.Exists(f)) continue;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!tex.LoadImage(File.ReadAllBytes(f))) continue;
                tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 8;
                Debug.Log("[Art] 已載入場景貼圖 " + f);
                return tex;
            }
            return null;
        }

        /// <summary>讀取 Environment/子資料夾 裡所有 PNG 做成 Sprite（樹、草叢等）</summary>
        public static List<Sprite> LoadEnvSprites(string subFolder)
        {
            var list = new List<Sprite>();
            foreach (var r in Roots())
            {
                string dir = Path.Combine(r, "Environment", subFolder);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.png"))
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (!tex.LoadImage(File.ReadAllBytes(f))) continue;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.02f), tex.height, 0, SpriteMeshType.FullRect));
                }
                if (list.Count > 0) { Debug.Log("[Art] 已載入 " + list.Count + " 張 " + subFolder); break; }
            }
            return list;
        }

        /// <summary>啟動時在記錄檔列出偵測到的素材，方便確認有沒有放對地方</summary>
        public static void Report()
        {
            var r = Roots();
            Debug.Log("[Art] 素材資料夾：" + (r.Count == 0 ? "（沒有外部資料夾）" : string.Join(" | ", r)) +
                      "  內建素材包 " + PackIndex().Count +
                      "  角色 " + List("Characters").Count + "、怪物 " + List("Monsters").Count + "、NPC " + List("NPCs").Count);
        }
    }
}
