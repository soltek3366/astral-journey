using UnityEngine;

namespace AstralJourney
{
    /// <summary>
    /// 掛在主攝影機上的畫面後製：移軸景深＋時段色調＋自然色系調色＋bloom＋暗角（Resources/PostFx.shader）。
    /// 找不到或不支援 PostFx 時，改用原本的 ColorGrade（調色＋暗角）。介面（OnGUI）不受影響。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ScreenGrade : MonoBehaviour
    {
        public static bool TiltShift = true, Bloom = true;

        // 自然色系（原本 ColorGrade：飽和 1.12、對比 1.08、暖色濾鏡 1.04/1/0.93、暗角 0.45）
        // 運河城鎮的暖金色調：暖色濾鏡、對比高一點、四角明顯變暗
        const float Saturation = 1.05f, Contrast = 1.10f, Brightness = 1.0f, Vignette = 0.55f;
        static readonly Color Grade = new Color(1.05f, 1.0f, 0.90f);

        Material mat;   // 備用：原本的調色
        Material fx;    // PostFx

        void Awake()
        {
            var sh = Resources.Load<Shader>("PostFx");
            if (sh != null && sh.isSupported) { fx = new Material(sh); return; }
            Debug.LogWarning("[PostFx] 找不到或不支援 PostFx shader，改用原本的調色");
            var src = Resources.Load<Material>("ColorGrade");
            if (src != null) mat = new Material(src);
            else enabled = false;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (fx == null)
            {
                if (mat == null) { Graphics.Blit(source, destination); return; }
                Graphics.Blit(source, destination, mat);
                return;
            }
            int w = Mathf.Max(1, source.width / 4), h = Mathf.Max(1, source.height / 4);
            var blur = RenderTexture.GetTemporary(w, h, 0, source.format);
            var bloom = RenderTexture.GetTemporary(w, h, 0, source.format);
            var tmp = RenderTexture.GetTemporary(w, h, 0, source.format);
            blur.filterMode = bloom.filterMode = tmp.filterMode = FilterMode.Bilinear;
            float night = DayCycle.Night;

            // 1. 模糊層（移軸用）：縮小再模糊
            Graphics.Blit(source, blur, fx, 0);
            Blur(blur, tmp);
            // 2. bloom：抽出亮處再模糊（夜晚門檻低一點，燈光比較會溢光）
            fx.SetFloat("_Threshold", Mathf.Lerp(0.90f, 0.70f, night));   // 白天陽光照到的亮處微微溢光
            Graphics.Blit(source, bloom, fx, 2);
            Blur(bloom, tmp);
            // 3. 合成
            fx.SetTexture("_BlurTex", blur);
            fx.SetTexture("_BloomTex", bloom);
            // 清楚的範圍跟著鏡頭遠近：拉近時寬（上下各 30%），拉遠時窄（20%），更像微縮模型
            var cc = CameraController.Instance;
            float zoom = cc != null ? Mathf.InverseLerp(cc.minDistance, cc.maxDistance, cc.distance) : 0.35f;
            fx.SetFloat("_Tilt", TiltShift ? 0.85f : 0f);   // 模糊層最多混 85%，邊緣不會糊成一片
            fx.SetFloat("_FocusY", 0.5f);
            fx.SetFloat("_FocusHalf", Mathf.Lerp(0.24f, 0.16f, zoom));
            fx.SetFloat("_FocusFade", 0.30f);
            fx.SetFloat("_BloomIntensity", Bloom ? Mathf.Lerp(0.15f, 0.60f, night) : 0f);
            fx.SetColor("_TimeTint", DayCycle.Tint);
            fx.SetColor("_Grade", Grade);
            fx.SetFloat("_Saturation", Saturation);
            fx.SetFloat("_Contrast", Contrast);
            fx.SetFloat("_Brightness", Brightness);
            fx.SetFloat("_Vignette", Vignette);
            Graphics.Blit(source, destination, fx, 3);

            RenderTexture.ReleaseTemporary(blur);
            RenderTexture.ReleaseTemporary(bloom);
            RenderTexture.ReleaseTemporary(tmp);
        }

        /// <summary>水平、垂直高斯模糊各兩次（第二次間距加倍，模糊得更開）</summary>
        void Blur(RenderTexture rt, RenderTexture tmp)
        {
            for (int i = 1; i <= 3; i++)
            {
                fx.SetVector("_Dir", new Vector4(i, 0f, 0f, 0f));
                Graphics.Blit(rt, tmp, fx, 1);
                fx.SetVector("_Dir", new Vector4(0f, i, 0f, 0f));
                Graphics.Blit(tmp, rt, fx, 1);
            }
        }
    }
}
