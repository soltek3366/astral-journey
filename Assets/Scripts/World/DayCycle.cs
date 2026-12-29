using System.Globalization;
using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 日夜循環：遊戲內一天 16 分鐘，啟動時早上 9 點，換地圖不會重來（不存檔）。
    /// 算出時段色調（後製用乘法套上）、太陽顏色與亮度、環境光、夜晚程度（路燈、窗戶、螢火蟲、bloom 用）。
    /// 測試：-time 20 固定在晚上 8 點。
    /// </summary>
    public class DayCycle : MonoBehaviour
    {
        public const float DayLength = 960f;   // 真實秒數
        public static float Hour = 9f;
        static bool frozen, argsRead;

        /// <summary>現在顯示的時間：關卡可以固定在某個時間（例如黃昏），不影響遊戲時間</summary>
        public static float Now { get { return !frozen && MapRegistry.Current != null && MapRegistry.Current.hour > 0f ? MapRegistry.Current.hour : Hour; } }

        public static float Night { get; private set; }
        public static Color Tint { get; private set; } = Color.white;
        public static Color SunColor { get; private set; } = Color.white;

        // 時段色調（乘法）
        static readonly float[] TintHours = { 0f, 4.5f, 6f, 8f, 12f, 16f, 18f, 19.5f, 21f, 24f };
        static readonly Color[] TintCols =
        {
            new Color(0.72f, 0.77f, 0.95f), new Color(0.72f, 0.77f, 0.95f), new Color(1.00f, 0.86f, 0.80f),
            new Color(1.00f, 0.98f, 0.95f), Color.white, new Color(1.00f, 0.97f, 0.92f),
            new Color(1.00f, 0.90f, 0.80f), new Color(0.84f, 0.78f, 0.86f), new Color(0.72f, 0.77f, 0.95f),
            new Color(0.72f, 0.77f, 0.95f),
        };
        // 太陽（月光）顏色
        static readonly float[] SunHours = { 0f, 5f, 6.5f, 9f, 16f, 18.5f, 20f, 24f };
        static readonly Color[] SunCols =
        {
            new Color(0.55f, 0.65f, 1.00f), new Color(0.55f, 0.65f, 1.00f), new Color(1.00f, 0.75f, 0.60f),
            new Color(1.00f, 0.96f, 0.88f), new Color(1.00f, 0.95f, 0.85f), new Color(1.00f, 0.80f, 0.60f),
            new Color(0.55f, 0.65f, 1.00f), new Color(0.55f, 0.65f, 1.00f),
        };

        Light sun;
        Color ambSky, ambEq, ambGround, fog;

        /// <summary>WorldBuilder 建好世界（含 SetupAtmosphere）之後呼叫</summary>
        public static void Create()
        {
            ReadArgs();
            var d = new GameObject("DayCycle").AddComponent<DayCycle>();
            var l = GameObject.Find("Directional Light");
            d.sun = l != null ? l.GetComponent<Light>() : null;
            d.ambSky = RenderSettings.ambientSkyColor;
            d.ambEq = RenderSettings.ambientEquatorColor;
            d.ambGround = RenderSettings.ambientGroundColor;
            d.fog = RenderSettings.fogColor;
            d.Apply();
        }

        static void ReadArgs()
        {
            if (argsRead) return;
            argsRead = true;
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] == "-time" && float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float h))
                {
                    Hour = Mathf.Repeat(h, 24f);
                    frozen = true;
                }
        }

        void Update()
        {
            if (!frozen) Hour = Mathf.Repeat(Hour + Time.deltaTime * 24f / DayLength, 24f);
            Apply();
        }

        void Apply()
        {
            Night = NightAt(Now);
            Tint = Sample(TintHours, TintCols, Now);
            SunColor = Sample(SunHours, SunCols, Now);
            if (sun != null)
            {
                sun.color = SunColor;
                sun.intensity = Mathf.Lerp(1.15f, 0.5f, Night);
                sun.shadowStrength = Mathf.Lerp(0.65f, 0.35f, Night);
            }
            // 環境光：夜晚變暗、偏藍（最暗約白天的 60%）
            Color k = Color.Lerp(Color.white, new Color(0.80f, 0.88f, 1.15f), Night) * Mathf.Lerp(1f, 0.7f, Night);
            RenderSettings.ambientSkyColor = ambSky * k;
            RenderSettings.ambientEquatorColor = ambEq * k;
            RenderSettings.ambientGroundColor = ambGround * k;
            // 夜晚：霧和天空一起變暗
            RenderSettings.fogColor = Color.Lerp(fog, new Color(0.18f, 0.22f, 0.32f), Night);
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Night")) RenderSettings.skybox.SetFloat("_Night", Night);
        }

        /// <summary>夜晚程度：18:00 開始變暗，20:30 全黑，4:30 開始變亮，6:30 天亮</summary>
        static float NightAt(float h)
        {
            if (h >= 18f && h < 20.5f) return Mathf.SmoothStep(0f, 1f, (h - 18f) / 2.5f);
            if (h >= 20.5f || h < 4.5f) return 1f;
            if (h < 6.5f) return 1f - Mathf.SmoothStep(0f, 1f, (h - 4.5f) / 2f);
            return 0f;
        }

        static Color Sample(float[] hours, Color[] cols, float h)
        {
            for (int i = 0; i < hours.Length - 1; i++)
                if (h >= hours[i] && h <= hours[i + 1])
                    return Color.Lerp(cols[i], cols[i + 1], Mathf.InverseLerp(hours[i], hours[i + 1], h));
            return cols[0];
        }
    }
}
