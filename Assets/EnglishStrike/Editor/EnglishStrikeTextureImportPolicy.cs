#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

// Scoped to game-owned textures: never silently rewrites imported third-party packages.
public sealed class EnglishStrikeTextureImportPolicy : AssetPostprocessor
{
    private const string Root = "Assets/EnglishStrike/Textures/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) return;
        var importer = assetImporter as TextureImporter;
        if (importer == null) return;

        bool normal = assetPath.IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      assetPath.IndexOf("_n.", StringComparison.OrdinalIgnoreCase) >= 0;
        bool masks = assetPath.IndexOf("mask", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     assetPath.IndexOf("metallic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     assetPath.IndexOf("roughness", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     assetPath.IndexOf("occlusion", StringComparison.OrdinalIgnoreCase) >= 0;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal && !masks;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = assetPath.IndexOf("/Environment/", StringComparison.OrdinalIgnoreCase) >= 0 ? 512 : 1024;

        var android = importer.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = importer.maxTextureSize;
        android.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
    }
}
#endif
