using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Unity URP Lit translation of the actual Blender G03 revision 10
    /// tactical material look-dev. Material-only candidate: original mesh
    /// and AI/colliders remain unchanged. No texture-bake claim.
    /// </summary>
    public static class G03TacticalPbrPalette
    {
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/HighDetailG03/Materials";
        public const int MaterialCount = 9;
        public const string PortableNormalPath =
            "Assets/EnglishStrike/ArtSource/Combat/HighDetailG03/ES_G03_TileableMicroNormal_256.png";
        public const string PortableNormalSha256 =
            "04a8e10311df59e6db795235c3b368200fbcb631c56a461e2ecf5da077b69a95";

        // Source: Higgsfield 3D Jutsu G03 rev10 (2026-10-29), Blender 5.2.
        // R/G/B values are Blender Principled BSDF Base Color inputs.
        // Unity URP smoothness = 1 - Blender roughness.
        static readonly string[] Names = {
            "01_G03_SoftIvoryPaint", "02_G03_HighlightPorcelain",
            "03_G03_SideWornCeramic", "04_G03_CarbonJoint",
            "05_G03_MachinedSteel", "06_G03_Gunmetal",
            "07_G03_ServiceOrange", "08_G03_ActuatorBrass",
            "12_G03_DarkPanelWells"
        };
        static readonly float[,] Values = {
            { .16f, .205f, .225f, .64f, .37f },
            { .28f, .33f, .35f, .56f, .31f },
            { .10f, .14f, .15f, .65f, .47f },
            { .021f, .027f, .031f, .58f, .44f },
            { .16f, .19f, .21f, .87f, .30f },
            { .058f, .075f, .084f, .82f, .38f },
            { .48f, .075f, .022f, .58f, .37f },
            { .32f, .24f, .14f, .83f, .32f },
            { .029f, .039f, .043f, .42f, .66f }
        };

        public static bool TryGetSpec(string semantic, out string sourceName,
            out Color baseColor, out float metallic, out float smoothness)
        {
            sourceName = null;
            baseColor = Color.white;
            metallic = 0f;
            smoothness = .5f;
            if (string.IsNullOrEmpty(semantic)) return false;
            for (int i = 0; i < Names.Length; i++)
            {
                if (semantic.IndexOf(Names[i], StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                sourceName = Names[i];
                baseColor = new Color(Values[i, 0], Values[i, 1], Values[i, 2], 1f);
                metallic = Values[i, 3];
                smoothness = 1f - Values[i, 4];
                return true;
            }
            return false;
        }

        public static Material GetOrCreate(string semantic)
        {
            return GetOrCreate(semantic, false);
        }

        public static Material GetOrCreate(string semantic, bool usePortableNormal)
        {
            if (!TryGetSpec(semantic, out string sourceName,
                    out Color color, out float metal, out float smooth))
                return null;
            // Verify the actual Git-tracked image before touching generated assets.
            Texture2D normalMap = usePortableNormal ? LoadVerifiedMicroNormal() : null;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("G03 tactical URP Lit shader missing.");
            string parent = "Assets/EnglishStrike/Generated/HighDetailG03";
            if (!AssetDatabase.IsValidFolder(parent))
                throw new InvalidOperationException(
                    "Prepare G03 source before creating tactical materials.");
            if (!AssetDatabase.IsValidFolder(GeneratedFolder))
                AssetDatabase.CreateFolder(parent, "Materials");
            string path = GeneratedFolder + "/" + sourceName +
                (usePortableNormal ? "_Tactical_MicroNormal_URP.mat" : "_Tactical_URP.mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) { name = sourceName + "_Tactical_URP" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smooth);
            // Original Blender Noise/Bump nodes were NOT baked. The optional
            // portable micro-normal is a newly generated image texture;
            // no metallic, roughness or emission texture maps are supplied.
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            if (normalMap)
            {
                material.SetTexture("_BumpMap", normalMap);
                material.SetFloat("_BumpScale", .24f);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Git-verified real PNG from Blender G03 rev11; not a
        /// fake normal map or a procedural shader-only promise.</summary>
        static Texture2D LoadVerifiedMicroNormal()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string absolute = Path.Combine(root,
                PortableNormalPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(absolute))
                throw new InvalidDataException("G03 portable normal map missing.");
            byte[] bytes = File.ReadAllBytes(absolute);
            string digest;
            using (var sha = SHA256.Create())
                digest = BitConverter.ToString(sha.ComputeHash(bytes))
                    .Replace("-", "").ToLowerInvariant();
            if (digest != PortableNormalSha256)
                throw new InvalidDataException("G03 portable normal PNG hash mismatch.");

            var importer = AssetImporter.GetAtPath(PortableNormalPath) as TextureImporter;
            if (!importer)
                throw new InvalidDataException("G03 portable normal texture importer missing.");
            if (importer.textureType != TextureImporterType.NormalMap ||
                importer.sRGBTexture || !importer.mipmapEnabled ||
                importer.maxTextureSize != 256)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 256;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PortableNormalPath);
            if (!texture)
                throw new InvalidDataException("G03 portable normal PNG did not import.");
            return texture;
        }
    }
}
