using UnityEditor;
using UnityEngine;
namespace Werewolf.Editor
{
    // Raster UI artwork stays small in memory and preserves its generated transparency.
    public sealed class HudIllustrationImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/HudIllustrations/"))return;
            var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;
            t.alphaIsTransparency=true;t.alphaSource=TextureImporterAlphaSource.FromInput;
            t.mipmapEnabled=false;t.maxTextureSize=256;t.filterMode=FilterMode.Bilinear;
            t.wrapMode=TextureWrapMode.Clamp;t.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
}
