using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 遊戲改名以後，第一次打開時把以前的進度和設定搬過來（只做一次，舊檔案留著不動）。
    /// 以前的代號只留「指紋」（FNV 雜湊），不用把舊名字寫在程式裡。
    /// </summary>
    public static class OldData
    {
        const string OldName = "魔物旅人", Done = "OldDataMoved";

        // 舊代號的指紋 → 新代號（怪物、道具、人物、外觀、存檔欄位）
        static readonly Dictionary<uint, string> Names = new Dictionary<uint, string>
        {
            { 4053423809u, "boar_cub" },
            { 2473958234u, "puru" },
            { 1282269177u, "meadow_rabbit" },
            { 2293348691u, "green_worm" },
            { 2299806581u, "big_fly" },
            { 3766220515u, "grasshopper" },
            { 1433584342u, "angel_puru" },
            { 3774555916u, "guide" },
            { 1623456603u, "beginner" },
            { 1433429002u, "jelly_crystal" },
            { 411317174u, "slime_goo" },
            { 1162260050u, "parry_dagger" },
            { 2725612517u, "traveler_suit" },
            { 2039341089u, "coins" },
            { 1200251286u, "sea_puru" },
            { 4076716928u, "storm_puru" },
            { 4212126226u, "ice_puru" },
            { 4152428376u, "cloud_puru" },
            { 1952725459u, "void_puru" },
            { 1848807196u, "puru_king" },
            { 97974160u, "puru_mini" },
            { 2851781177u, "mat_puru" },
            { 3106558151u, "grasshopper_elite" },
            { 1774005678u, "ai_beginner" },
            { 593533726u, "beginner_action" },
            { 245270637u, "orange_puru" },
            { 3158691195u, "Beginner" },
            { 2477569020u, "見習旅人" },
        };

        public static uint Print(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) h = (h ^ c) * 16777619;
            return h;
        }

        /// <summary>把存檔文字裡的舊代號換成新的</summary>
        public static string Convert(string json)
        {
            return Regex.Replace(json, "\"((?:[^\"\\\\]|\\\\.)*)\"", m =>
            {
                string v = m.Groups[1].Value, head = v.StartsWith("custom:") ? "custom:" : "";
                return Names.TryGetValue(Print(v.Substring(head.Length)), out string to) ? "\"" + head + to + "\"" : m.Value;
            });
        }

        /// <summary>遊戲一打開就呼叫；自動測試時不做（-bringold 是測試用）</summary>
        public static void Bring()
        {
            if (PlayerPrefs.HasKey(Done) || Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-bringold") < 0) return;
            int saves = 0, sets = 0;
            try { saves = Saves(); } catch (Exception e) { Debug.LogWarning("[Game] 搬存檔失敗：" + e.Message); }
            try { sets = Settings(); } catch (Exception e) { Debug.LogWarning("[Game] 搬設定失敗：" + e.Message); }
            PlayerPrefs.SetInt(Done, 1);
            PlayerPrefs.Save();
            Debug.Log("[Game] 以前的資料：存檔 " + saves + " 份、設定 " + sets + " 項");
        }

        // LocalLow\（任何公司名）\魔物旅人\xx_stage_save.json → 現在的資料夾
        static int Saves()
        {
            string here = Application.persistentDataPath, low = Path.GetDirectoryName(Path.GetDirectoryName(here));
            int n = 0;
            foreach (bool adventure in new[] { true, false })
            {
                string to = SaveSystem.PathOf(adventure), from = null;
                if (File.Exists(to)) continue;
                foreach (string company in Directory.GetDirectories(low))
                {
                    string dir = Path.Combine(company, OldName);
                    if (!Directory.Exists(dir)) continue;
                    foreach (string f in Directory.GetFiles(dir, adventure ? "*_stage_save.json" : "*_proto_save.json"))
                        if (from == null || File.GetLastWriteTime(f) > File.GetLastWriteTime(from)) from = f;
                }
                if (from == null) continue;
                Directory.CreateDirectory(here);
                File.WriteAllText(to, Convert(File.ReadAllText(from)));
                n++;
            }
            return n;
        }

        // 音量、按鍵、技能格：Unity 存在登錄檔 HKCU\Software\公司\遊戲名
        static int Settings()
        {
            int n = 0;
            var user = new IntPtr(unchecked((int)0x80000001));
            if (RegOpenKeyExW(user, "Software", 0, 0x20019, out IntPtr soft) != 0) return 0;
            var companies = new List<string>();
            var name = new StringBuilder(512);
            for (uint i = 0; ; i++)
            {
                uint len = 512;
                if (RegEnumKeyExW(soft, i, name, ref len, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) != 0) break;
                companies.Add(name.ToString());
            }
            RegCloseKey(soft);
            foreach (string c in companies)
            {
                if (RegOpenKeyExW(user, "Software\\" + c + "\\" + OldName, 0, 0x20019, out IntPtr k) != 0) continue;
                var data = new byte[1024];
                for (uint i = 0; ; i++)
                {
                    uint len = 512, size = 1024;
                    int r = RegEnumValueW(k, i, name, ref len, IntPtr.Zero, out uint type, data, ref size);
                    if (r == 234) continue;   // 太長的不是我們的設定
                    if (r != 0) break;
                    var m = Regex.Match(name.ToString(), "^(.+)_h\\d+$");
                    if (!m.Success) continue;
                    string key = m.Groups[1].Value;
                    if (key.StartsWith("unity", StringComparison.OrdinalIgnoreCase) || key.StartsWith("Screenmanager") || PlayerPrefs.HasKey(key)) continue;
                    if (type == 4 && size == 8) PlayerPrefs.SetFloat(key, (float)BitConverter.ToDouble(data, 0));
                    else if (type == 4) PlayerPrefs.SetInt(key, BitConverter.ToInt32(data, 0));
                    else if (type == 3 && size > 0) PlayerPrefs.SetString(key, Encoding.UTF8.GetString(data, 0, (int)size - 1));
                    else continue;
                    n++;
                }
                RegCloseKey(k);
            }
            return n;
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyExW(IntPtr key, string sub, uint opt, int access, out IntPtr result);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegEnumKeyExW(IntPtr key, uint index, StringBuilder name, ref uint len, IntPtr a, IntPtr b, IntPtr c, IntPtr d);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegEnumValueW(IntPtr key, uint index, StringBuilder name, ref uint len, IntPtr a, out uint type, byte[] data, ref uint size);
        [DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr key);
    }
}