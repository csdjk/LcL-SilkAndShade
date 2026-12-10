using UnityEngine;
using UnityEditor;
using System.IO;

public class LcLAssetProcessor : AssetPostprocessor
{
    private const int MAX_TEXTURE_SIZE_W = 4096;
    private const int MAX_TEXTURE_SIZE = 4096;
    private const int MAX_CUBE_MAP_SIZE = 4096;

    void OnPreprocessTexture()
    {
        TextureImporter texImporter = assetImporter as TextureImporter;
        var path = assetImporter.assetPath;
        if (!path.Contains("AssetsRaw"))
        {
            return;
        }
        var fileName = Path.GetFileNameWithoutExtension(path);
        texImporter.mipmapEnabled = true;
        texImporter.mipmapFilter = TextureImporterMipFilter.BoxFilter;
        texImporter.wrapMode = TextureWrapMode.Repeat;
        // texImporter.sRGBTexture = true;

        if (fileName.Contains("Ramp"))
        {
            texImporter.npotScale = TextureImporterNPOTScale.None;
            texImporter.wrapMode = TextureWrapMode.Clamp;
            texImporter.mipmapEnabled = false;
        }
        if (fileName.Contains("LightMap"))
        {
            texImporter.npotScale = TextureImporterNPOTScale.None;
            texImporter.sRGBTexture = false;
        }
        if(fileName.Contains("FaceMap"))
        {
            texImporter.wrapMode = TextureWrapMode.Repeat;
            texImporter.sRGBTexture = false;
            texImporter.mipmapEnabled = false;
        }
        if(fileName.Contains("Lut"))
        {
            texImporter.wrapMode = TextureWrapMode.Clamp;
            texImporter.sRGBTexture = false;
            texImporter.mipmapEnabled = false;
        }

        texImporter.maxTextureSize = MAX_TEXTURE_SIZE;
        texImporter.textureCompression = TextureImporterCompression.Uncompressed;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/AssetsRaw/")) return;
        ModelImporter modelImporter = assetImporter as ModelImporter;
        modelImporter.importTangents = ModelImporterTangents.Import;
        modelImporter.importNormals = ModelImporterNormals.Import;
        modelImporter.isReadable = false;
        modelImporter.importAnimation = true;
    }
}
