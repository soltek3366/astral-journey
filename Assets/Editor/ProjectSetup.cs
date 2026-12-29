#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AstralJourney.EditorTools
{
    /// <summary>
    /// 第一次打開專案時自動建立 Main 場景並加入 Build Settings，
    /// 並提供選單「星之旅詩 → 建置 Windows 執行檔」一鍵輸出 .exe。
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BuildDir = "Build";
        const string ExeName = "星之旅詩.exe";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureScene;
        }

        static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
                Debug.Log("[Game] 已建立場景 " + ScenePath + "，按 Play 即可開始遊戲。");
            }

            // 確保場景在 Build Settings 裡
            var scenes = EditorBuildSettings.scenes;
            bool found = false;
            foreach (var s in scenes) if (s.path == ScenePath) found = true;
            if (!found)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // 如果目前是空的未命名場景，就自動開啟 Main
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(ScenePath);

            PlayerSettings.productName = "星之旅詩";
            PlayerSettings.companyName = "AstralJourney";
            PlayerSettings.WSA.packageName = "AstralJourney";
            PlayerSettings.WSA.applicationDescription = "Astral Journey";
            EnsureRuntimeMaterials();
        }

        /// <summary>
        /// 執行時才開啟的 shader 關鍵字（葉片鏤空、地面細節貼圖）在建置時會被剔除；
        /// 先存成 Resources 裡的材質素材，Unity 才會把這些變體打包進 exe。
        /// </summary>
        public static void EnsureRuntimeMaterials()
        {
            Directory.CreateDirectory("Assets/Resources");
            var std = Shader.Find("Standard");

            var leafShader = Shader.Find("AstralJourney/LeafCutout");
            var leaf = GetOrCreateMat("Assets/Resources/LeafCutout.mat", leafShader != null ? leafShader : std);
            if (leafShader != null) leaf.shader = leafShader;
            leaf.SetFloat("_Cutoff", 0.5f);
            leaf.enableInstancing = true;
            EditorUtility.SetDirty(leaf);

            var ground = GetOrCreateMat("Assets/Resources/GroundDetail.mat", std);
            ground.SetFloat("_Glossiness", 0.04f);
            ground.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(ground);

            var splatShader = Shader.Find("AstralJourney/GroundSplat");
            if (splatShader != null) { var m = GetOrCreateMat("Assets/Resources/GroundSplat.mat", splatShader); m.shader = splatShader; EditorUtility.SetDirty(m); }
            var gradeShader = Shader.Find("Hidden/AstralJourney/ColorGrade");
            if (gradeShader != null) { var m = GetOrCreateMat("Assets/Resources/ColorGrade.mat", gradeShader); m.shader = gradeShader; EditorUtility.SetDirty(m); }

            AssetDatabase.SaveAssets();
        }

        static Material GetOrCreateMat(string path, Shader sh)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        [MenuItem("星之旅詩/輸出角色總覽圖", false, 31)]
        public static void ExportCharacterSheet()
        {
            Directory.CreateDirectory("Assets/Art");
            var t = AstralJourney.SpriteFactory.CharacterSheet(3);
            File.WriteAllBytes("Assets/Art/CharacterSheet.png", t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset("Assets/Art/CharacterSheet.png");
        }

        /// <summary>在 exe 旁邊建立 Art 資料夾結構＋說明檔（已存在的素材不會被動到）</summary>
        public static void PrepareArtFolder()
        {
            string art = Path.Combine(BuildDir, "Art");
            foreach (var sub in new[] { "Characters", "Monsters", "NPCs", "Environment", "Environment/trees", "Environment/bushes" })
                Directory.CreateDirectory(Path.Combine(art, sub));
            if (File.Exists(DocPath)) File.Copy(DocPath, Path.Combine(art, "素材規格說明.md"), true);
        }

        const string DocPath = "素材規格說明.md";

        /// <summary>輸出範本素材到 Build/Art/_範本（底線開頭的資料夾遊戲不會讀，複製到 Characters 才會生效）</summary>
        [MenuItem("星之旅詩/輸出範本素材（素材格式示範）", false, 32)]
        public static void ExportSampleArt()
        {
            string dir = Path.Combine(BuildDir, "Art", "_範本", "Characters", "sample_swordsman");
            Directory.CreateDirectory(dir);
            var look = AstralJourney.SpriteFactory.Outfit("swordsman");
            WritePng(Path.Combine(dir, "idle.png"), AstralJourney.SpriteFactory.DirectionalSheet(look, new[] { 0 }));
            WritePng(Path.Combine(dir, "walk.png"), AstralJourney.SpriteFactory.DirectionalSheet(look, new[] { 0, 1, 0, 1 }));
            WritePng(Path.Combine(dir, "attack.png"), AstralJourney.SpriteFactory.DirectionalSheet(look, new[] { 1, 0 }));
            File.WriteAllText(Path.Combine(dir, "config.json"),
                "{\n  \"displayName\": \"範本劍士\",\n  \"frameWidth\": 64,\n  \"frameHeight\": 96,\n  \"directions\": 8,\n" +
                "  \"rowOrder\": [\"S\",\"SW\",\"W\",\"NW\",\"N\",\"NE\",\"E\",\"SE\"],\n  \"worldHeight\": 2.7,\n  \"pivotY\": 3,\n" +
                "  \"fps\": 6,\n  \"attackFps\": 8,\n  \"pixelArt\": true\n}\n");
            Debug.Log("[Game] 範本素材已輸出到 " + Path.GetFullPath(dir));
        }

        static void WritePng(string path, Texture2D t)
        {
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        const string IconPath = "Assets/Art/GameIcon.png";

        /// <summary>用程式畫「星之旅詩」圖示存成 PNG，並設成 exe / 視窗 / 工作列圖示</summary>
        [MenuItem("星之旅詩/重新產生遊戲圖示", false, 30)]
        public static void EnsureIcon()
        {
            Directory.CreateDirectory("Assets/Art");
            var tex = AstralJourney.SpriteFactory.GameIcon(4); // 64x64 像素放大成 256x256
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);

            var imp = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("星之旅詩/開啟遊戲場景", false, 1)]
        static void OpenMainScene()
        {
            EnsureScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("星之旅詩/建置 Windows 執行檔 (.exe)", false, 20)]
        static void BuildWindows()
        {
            if (Build() == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                string path = Path.Combine(BuildDir, ExeName);
                Debug.Log("[Game] 建置完成：" + Path.GetFullPath(path));
                EditorUtility.RevealInFinder(path);
            }
            else EditorUtility.DisplayDialog("建置失敗", "請看 Console 的錯誤訊息。\n（需要安裝 Windows Build Support 模組）", "OK");
        }

        /// <summary>
        /// 命令列建置用：Unity.exe -batchmode -quit -projectPath ... -executeMethod AstralJourney.EditorTools.ProjectSetup.BuildWindowsCLI
        /// </summary>
        public static void BuildWindowsCLI()
        {
            var result = Build();
            Debug.Log("[Game] CLI build result: " + result);
            if (Application.isBatchMode) EditorApplication.Exit(result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>選單和命令列共用的建置流程</summary>
        static UnityEditor.Build.Reporting.BuildResult Build()
        {
            EnsureScene();
            EnsureIcon();
            EnsureRuntimeMaterials();
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;   // 第一次打開是全螢幕，遊戲裡可以換（DisplayMode.cs）
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(BuildDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) PrepareArtFolder();
            return report.summary.result;
        }

        [MenuItem("星之旅詩/打開存檔資料夾", false, 40)]
        static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }
    }
}
#endif
