#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AstralJourney.EditorTools
{
    /// <summary>
    /// 音效、音樂匯入時的設定（第 10 批）：音樂壓縮、邊播邊讀（不會一次佔很多記憶體）；
    /// 音效先解開放在記憶體，按下去馬上有聲音。頭像不用產生縮小版的圖，邊緣不重複。
    /// </summary>
    public class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var im = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/");
            im.forceToMono = !music;
            var s = im.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.5f : 0.7f;
            im.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Portraits/")) return;
            var im = (TextureImporter)assetImporter;
            im.mipmapEnabled = true;   // 對戰的小頭像會縮很小，沒有縮小版的圖會有鋸齒
            im.wrapMode = TextureWrapMode.Clamp;
            im.alphaIsTransparency = true;
        }
    }
}
#endif
