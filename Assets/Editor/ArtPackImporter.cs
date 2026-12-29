#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AstralJourney.EditorTools
{
    /// <summary>
    /// Assets/Resources/ArtPacks 底下的素材圖自動設定匯入方式：
    /// 不縮放成 2 的次方、不壓縮尺寸上限（sprite sheet 很寬）、不產生 mipmap，切格才會準確。
    /// </summary>
    public class ArtPackImporter : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            // Kenney 城鎮零件：材質在執行時統一指定（colormap 調色盤貼圖）
            string mp = assetPath.Replace('\\', '/');
            if (!mp.Contains("/Resources/Town/") && !mp.Contains("/Resources/Castle/")) return;   // 城鎮、城堡零件
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
        }

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("/Resources/Town/") || p.Contains("/Resources/Castle/"))
            {
                var tt = (TextureImporter)assetImporter;
                tt.mipmapEnabled = false;
                tt.filterMode = FilterMode.Point;
                tt.textureCompression = TextureImporterCompression.Uncompressed;
                tt.sRGBTexture = true;
                return;
            }
            if (p.Contains("/Resources/Magic/"))   // 魔法特效圖（小圖，不壓縮）
            {
                var mt = (TextureImporter)assetImporter;
                mt.textureType = TextureImporterType.Default;
                mt.npotScale = TextureImporterNPOTScale.None;
                mt.mipmapEnabled = true;
                mt.alphaIsTransparency = true;
                mt.wrapMode = TextureWrapMode.Clamp;
                mt.filterMode = FilterMode.Bilinear;
                mt.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!p.Contains("/Resources/ArtPacks/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 16384;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.isReadable = false;
        }
    }
}
#endif
