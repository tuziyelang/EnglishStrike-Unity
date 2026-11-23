using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Offline, source-verified Unity-native OBJ+PBR art staging. Unlike the
    /// licensed GLB source, this derivative needs no KTX2 or glTF importer.
    /// All five files are preserved in the private Git branch in a split ZIP;
    /// its original source and CC BY 4.0 attribution are recorded in the ZIP.
    ///
    /// Default game scenes, colliders, Weapon.muzzle, English learning and
    /// first-person weapon models are deliberately NOT modified here.
    /// </summary>
    public static class LaserNativeArtImporter
    {
        public const string SourceFolder =
            "Assets/EnglishStrike/ArtSource/Combat/HighFidelityLaserNative/";
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/HighFidelityLaserNative/";
        public const string GeneratedObj =
            GeneratedFolder + "ES_Laser_Rifle.obj";
        public const string GeneratedPrefab =
            GeneratedFolder + "ES_Laser_Rifle_PBR_Experimental.prefab";
        public const string BundleSha256 =
            "5e1f9f5253763067ea3601620f2a6c0633a1aa6eacd8ee76c79bb7e5955efeda";
        public const int BundleBytes = 954921;
        public const int Parts = 6;
        public const int Faces = 8000;

        static readonly string[] Names = {
            "ES_Laser_Rifle.obj", "ES_Laser_Rifle.mtl",
            "ES_Laser_BaseColor.jpg", "ES_Laser_MetallicSmoothness.png",
            "LICENSE_CC_BY_4.0.txt"
        };
        static readonly string[] Hashes = {
            "a8a3a6de694c6bbaa25984e5bc8e38c1eb6dd3e5de4a5456b3062094432bc0ad",
            "2d57b5bc74ac05c5a38b0afd4296950df34c1ccdd65a5815bf5630b2db18b3f6",
            "125d77343e65b7c7c57dac4d47a68790b9efb99537954433fddf3ce18c87b128",
            "2031ae03dea22bcce3e05b4fd64c56f0504324512c493eed63cb711273c3bf5a",
            "d994f469a78d1cbb3ef57ddc0141d2c13d27506f38913fa85acf626fa60330d7"
        };

        [MenuItem("English Strike/Art/Experimental/Prepare Native Laser PBR Rifle (Offline, No APK)")]
        public static void PrepareMenu()
        {
            try
            {
                GameObject prefab = Prepare();
                Debug.Log("ES_LASER_NATIVE: Verified Unity-native experiment at " +
                    AssetDatabase.GetAssetPath(prefab) +
                    ". Nothing replaced in the player's Weapon model.");
            }
            catch (Exception e)
            {
                Debug.LogError("ES_LASER_NATIVE: source rejected: " + e.Message +
                    ". Original XR24 remains unchanged.");
            }
        }

        /// <summary>Reassembles exact binary Git blobs; every hash is verified
        /// before any generated asset is written to disk.</summary>
        public static byte[] ReadVerifiedArchive()
        {
            byte[] archive = new byte[BundleBytes];
            int offset = 0;
            for (int i = 1; i <= Parts; i++)
            {
                string path = Absolute(SourceFolder +
                    "ES_Laser_UnityNative_SourcePack.zip.part" + i.ToString("00"));
                byte[] part = File.ReadAllBytes(path);
                int expected = i == Parts ? 54921 : 180000;
                if (part.Length != expected || part.Length > archive.Length - offset)
                    throw new InvalidDataException("Invalid Laser native archive part " + i);
                Buffer.BlockCopy(part, 0, archive, offset, part.Length);
                offset += part.Length;
            }
            if (offset != BundleBytes || Digest(archive) != BundleSha256)
                throw new InvalidDataException("Laser native ZIP SHA256 mismatch.");
            return archive;
        }

        static Dictionary<string, byte[]> VerifiedEntries(byte[] archive)
        {
            var data = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (var stream = new MemoryStream(archive, false))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, false))
            {
                if (zip.Entries.Count != Names.Length)
                    throw new InvalidDataException("Unexpected file count in native rifle bundle.");
                for (int i = 0; i < Names.Length; i++)
                {
                    ZipArchiveEntry entry = zip.GetEntry(Names[i]);
                    if (entry == null || entry.Length > 8_000_000)
                        throw new InvalidDataException("Missing or oversized " + Names[i]);
                    using (var content = entry.Open())
                    using (var result = new MemoryStream())
                    {
                        content.CopyTo(result);
                        byte[] bytes = result.ToArray();
                        if (Digest(bytes) != Hashes[i])
                            throw new InvalidDataException("SHA mismatch: " + Names[i]);
                        data.Add(Names[i], bytes);
                    }
                }
            }
            if (!Encoding.UTF8.GetString(data["LICENSE_CC_BY_4.0.txt"])
                    .Contains("FPS Weapons Pack by Sotudios"))
                throw new InvalidDataException("Required CC BY 4.0 attribution is missing.");
            return data;
        }

        public static GameObject Prepare()
        {
            var files = VerifiedEntries(ReadVerifiedArchive());

            // Preserve the original source until all files pass integrity checks.
            string folder = Absolute(GeneratedFolder);
            Directory.CreateDirectory(folder);
            foreach (var pair in files)
                File.WriteAllBytes(Path.Combine(folder, pair.Key), pair.Value);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ImportTexture(GeneratedFolder + "ES_Laser_BaseColor.jpg", true);
            ImportTexture(GeneratedFolder + "ES_Laser_MetallicSmoothness.png", false);
            AssetDatabase.ImportAsset(GeneratedObj, ImportAssetOptions.ForceSynchronousImport);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedObj);
            if (!source)
                throw new InvalidDataException("Unity did not import native OBJ.");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidDataException("URP Lit shader unavailable.");

            var path = GeneratedFolder + "ES_Laser_Rifle_URP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = "ES_Laser_Rifle_URP" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(
                GeneratedFolder + "ES_Laser_BaseColor.jpg");
            var metallicSmoothness = AssetDatabase.LoadAssetAtPath<Texture2D>(
                GeneratedFolder + "ES_Laser_MetallicSmoothness.png");
            if (!baseColor || !metallicSmoothness)
                throw new InvalidDataException("Native Laser PBR textures failed Unity import.");
            mat.SetTexture("_BaseMap", baseColor);
            mat.SetTexture("_MetallicGlossMap", metallicSmoothness);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(mat);

            // Native source's long dimension is local X; it will require an
            // explicit +90/-90 yaw, scale and muzzle review in first-person use.
            var preview = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (!preview)
                throw new InvalidDataException("Native Laser mesh could not instantiate.");
            try
            {
                preview.name = "ES_Laser_Rifle_PBR_Experimental";
                int triangles = 0;
                int uvMeshes = 0;
                foreach (var filter in preview.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh || mesh.vertexCount == 0 || mesh.uv == null ||
                        mesh.uv.Length != mesh.vertexCount)
                        throw new InvalidDataException("Laser OBJ missing complete UV0 on an imported mesh.");
                    foreach (var uv in mesh.uv)
                    {
                        if (float.IsNaN(uv.x) || float.IsNaN(uv.y) ||
                            float.IsInfinity(uv.x) || float.IsInfinity(uv.y))
                            throw new InvalidDataException("Laser OBJ contains non-finite UV0 coordinates.");
                    }
                    var normals = mesh.normals;
                    if (normals == null || normals.Length != mesh.vertexCount)
                        throw new InvalidDataException("Laser OBJ missing complete vertex normals.");
                    foreach (var normal in normals)
                    {
                        if (float.IsNaN(normal.x) || float.IsNaN(normal.y) || float.IsNaN(normal.z) ||
                            float.IsInfinity(normal.x) || float.IsInfinity(normal.y) || float.IsInfinity(normal.z) ||
                            normal.sqrMagnitude < 0.0001f)
                            throw new InvalidDataException("Laser OBJ contains invalid vertex normals.");
                    }
                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        if (mesh.GetTopology(i) != MeshTopology.Triangles ||
                            mesh.GetIndexCount(i) % 3 != 0)
                            throw new InvalidDataException("Laser OBJ contains non-triangle topology.");
                        triangles += (int)(mesh.GetIndexCount(i) / 3);
                    }
                    uvMeshes++;
                }
                if (triangles != Faces || uvMeshes == 0)
                    throw new InvalidDataException("Laser OBJ geometry / UV mismatch: " +
                        triangles + " triangles / " + uvMeshes + " UV meshes.");
                foreach (var col in preview.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                foreach (var renderer in preview.GetComponentsInChildren<Renderer>(true))
                {
                    var slots = renderer.sharedMaterials;
                    var mapped = new Material[Mathf.Max(1, slots.Length)];
                    for (int i = 0; i < mapped.Length; i++) mapped[i] = mat;
                    renderer.sharedMaterials = mapped;
                }
                PrefabUtility.SaveAsPrefabAsset(preview, GeneratedPrefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(preview); }
            AssetDatabase.SaveAssets();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedPrefab);
            if (!prefab)
                throw new InvalidDataException("Native Laser experimental prefab missing.");
            var savedRenderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (savedRenderers.Length == 0)
                throw new InvalidDataException("Native Laser prefab has no renderers.");
            foreach (var savedRenderer in savedRenderers)
            {
                var materials = savedRenderer.sharedMaterials;
                if (materials.Length == 0)
                    throw new InvalidDataException("Native Laser renderer has no material slots.");
                foreach (var savedMaterial in materials)
                {
                    if (savedMaterial != mat ||
                        savedMaterial.GetTexture("_BaseMap") != baseColor ||
                        savedMaterial.GetTexture("_MetallicGlossMap") != metallicSmoothness)
                        throw new InvalidDataException("Native Laser prefab lost a URP PBR material binding.");
                }
            }
            return prefab;
        }

        static void ImportTexture(string path, bool srgb)
        {
            var texture = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!texture)
                throw new InvalidDataException("Missing texture importer: " + path);
            texture.textureType = TextureImporterType.Default;
            texture.sRGBTexture = srgb;
            texture.mipmapEnabled = true;
            texture.maxTextureSize = 1024;
            texture.textureCompression = TextureImporterCompression.Compressed;
            texture.SaveAndReimport();
        }

        static string Absolute(string path)
        {
            return Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                path.Replace('/', Path.DirectorySeparatorChar));
        }

        static string Digest(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data))
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}
