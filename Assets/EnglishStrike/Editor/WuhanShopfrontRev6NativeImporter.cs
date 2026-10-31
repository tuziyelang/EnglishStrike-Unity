using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Opt-in, offline import of the real Blender rev6 Wuhan shopfront candidate.
    /// It does not modify CombatLab, NavMesh, targets, colliders, HUD or main scenes.
    /// Unity 6.3 URP is required. Generated assets are isolated and reversible.
    /// </summary>
    public static class WuhanShopfrontRev6NativeImporter
    {
        public const string SourceFolder =
            "Assets/EnglishStrike/ArtSource/WuhanArchitecture/ShopfrontRev6Native/";
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/WuhanShopfrontRev6Native/";
        public const string GeneratedPrefab =
            GeneratedFolder + "ES_Wuhan_Shopfront_Rev6_PBR_Experimental.prefab";
        public const string ArchiveSha256 =
            "c775ef5ebe942d4793d8d5b4a50bcf388790fa55910759210fc4724e2881aedd";
        public const int ArchiveBytes = 829563;
        public const int ArchiveParts = 5;
        public const int ExpectedTriangles = 13794;
        public const int ExpectedMaterials = 16;
        const string ObjName = "ES_Wuhan_Shopfront.obj";
        const string ManifestName = "ES_Wuhan_Shopfront.manifest.json";
        const string ArchivePrefix = "ES_Wuhan_Shopfront_rev6_UnityNative.zip.part";

        [Serializable]
        public sealed class MaterialSpec
        {
            public string name;
            public float[] baseColorFactor;
            public float metallicFactor;
            public float roughnessFactor;
            public string baseColor;
            public string normal;
            public float normalScale = 1f;
            public string metalSmooth;
        }

        [Serializable]
        public sealed class MeshCounts
        {
            public int vertices;
            public int normals;
            public int uv;
            public int faces;
            public int meshes;
            public int materials;
        }

        [Serializable]
        public sealed class ShopfrontManifest
        {
            public int revision;
            public string sourceGlbSha256;
            public MeshCounts meshCounts;
            public MaterialSpec[] materials;
        }

        [MenuItem("English Strike/Art/Experimental/Prepare Wuhan Shopfront Rev6 Native PBR (Offline)")]
        public static void PrepareMenu()
        {
            try
            {
                GameObject prefab = Prepare();
                Debug.Log("ES_WUHAN_SHOPFRONT: experimental native PBR prefab prepared: " +
                    AssetDatabase.GetAssetPath(prefab) + ". Default gameplay unchanged.");
            }
            catch (Exception e)
            {
                Debug.LogError("ES_WUHAN_SHOPFRONT: safe import refused: " + e.Message +
                    ". Default Wuhan street visuals remain unchanged.");
            }
        }

        public static byte[] ReadVerifiedArchive()
        {
            byte[] archive = new byte[ArchiveBytes];
            int offset = 0;
            for (int i = 1; i <= ArchiveParts; i++)
            {
                string path = Absolute(SourceFolder + ArchivePrefix + i.ToString("00"));
                byte[] part = File.ReadAllBytes(path);
                int expected = i == ArchiveParts ? 109563 : 180000;
                if (part.Length != expected || part.Length > archive.Length - offset)
                    throw new InvalidDataException("Invalid native shopfront ZIP part " + i);
                Buffer.BlockCopy(part, 0, archive, offset, part.Length);
                offset += part.Length;
            }
            if (offset != ArchiveBytes || Digest(archive) != ArchiveSha256)
                throw new InvalidDataException("Native shopfront ZIP SHA256 mismatch.");
            return archive;
        }

        public static ShopfrontManifest ParseManifest(string json)
        {
            var manifest = JsonUtility.FromJson<ShopfrontManifest>(json);
            if (manifest == null || manifest.revision != 6 ||
                manifest.meshCounts == null ||
                manifest.meshCounts.faces != ExpectedTriangles ||
                manifest.meshCounts.meshes != 25 ||
                manifest.materials == null ||
                manifest.materials.Length != ExpectedMaterials ||
                manifest.materials.Any(m => m == null || string.IsNullOrEmpty(m.name)))
                throw new InvalidDataException("Wrong shopfront manifest revision / geometry / materials.");
            return manifest;
        }

        static Dictionary<string, byte[]> VerifiedEntries(byte[] archive)
        {
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (var input = new MemoryStream(archive, false))
            using (var zip = new ZipArchive(input, ZipArchiveMode.Read, false))
            {
                if (zip.Entries.Count != 16)
                    throw new InvalidDataException("Unexpected native shopfront file count.");
                long total = 0;
                foreach (var entry in zip.Entries)
                {
                    // The source ZIP has only flat files; never extract a path.
                    if (entry.FullName != Path.GetFileName(entry.FullName) ||
                        entry.FullName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 ||
                        entry.Length > 4_000_000 || entry.Length < 1)
                        throw new InvalidDataException("Unsafe native entry: " + entry.FullName);
                    total += entry.Length;
                    if (total > 5_000_000)
                        throw new InvalidDataException("Native archive decompression cap exceeded.");
                    using (var stream = entry.Open())
                    using (var output = new MemoryStream())
                    {
                        stream.CopyTo(output);
                        if (files.ContainsKey(entry.FullName))
                            throw new InvalidDataException("Duplicate native entry.");
                        files.Add(entry.FullName, output.ToArray());
                    }
                }
            }
            if (!files.ContainsKey(ObjName) ||
                !files.ContainsKey("ES_Wuhan_Shopfront.mtl") ||
                !files.ContainsKey(ManifestName) ||
                !files.ContainsKey("PROVENANCE.txt"))
                throw new InvalidDataException("Missing required native source.");
            var manifest = ParseManifest(Encoding.UTF8.GetString(files[ManifestName]));
            foreach (var spec in manifest.materials)
            {
                foreach (var file in new[] { spec.baseColor, spec.normal, spec.metalSmooth })
                    if (!string.IsNullOrEmpty(file) && !files.ContainsKey(file))
                        throw new InvalidDataException("Missing PBR map: " + file);
            }
            return files;
        }

        public static GameObject Prepare()
        {
            // Validate all ZIP entries before writing anything to the project.
            var files = VerifiedEntries(ReadVerifiedArchive());
            var manifest = ParseManifest(Encoding.UTF8.GetString(files[ManifestName]));
            string dir = Absolute(GeneratedFolder);
            Directory.CreateDirectory(dir);
            foreach (var file in files)
                File.WriteAllBytes(Path.Combine(dir, file.Key), file.Value);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var spec in manifest.materials)
            {
                if (!string.IsNullOrEmpty(spec.baseColor)) ImportTexture(spec.baseColor, true, false);
                if (!string.IsNullOrEmpty(spec.normal)) ImportTexture(spec.normal, false, true);
                if (!string.IsNullOrEmpty(spec.metalSmooth)) ImportTexture(spec.metalSmooth, false, false);
            }
            string objPath = GeneratedFolder + ObjName;
            AssetDatabase.ImportAsset(objPath, ImportAssetOptions.ForceSynchronousImport);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (!source) throw new InvalidDataException("Unity did not import native shopfront OBJ.");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidDataException("URP Lit shader unavailable.");

            var mapped = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
            foreach (var spec in manifest.materials)
            {
                string path = GeneratedFolder + spec.name + "_URP.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(shader) { name = spec.name + "_URP" };
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                var c = spec.baseColorFactor;
                mat.SetColor("_BaseColor", c != null && c.Length >= 4 ?
                    new Color(c[0], c[1], c[2], c[3]) : Color.white);
                mat.SetTexture("_BaseMap", Load(spec.baseColor));
                mat.SetTexture("_BumpMap", Load(spec.normal));
                mat.SetTexture("_MetallicGlossMap", Load(spec.metalSmooth));
                mat.SetFloat("_BumpScale", spec.normalScale > 0f ? spec.normalScale : 1f);
                if (!string.IsNullOrEmpty(spec.normal)) mat.EnableKeyword("_NORMALMAP");
                else mat.DisableKeyword("_NORMALMAP");
                if (!string.IsNullOrEmpty(spec.metalSmooth))
                {
                    mat.SetFloat("_Metallic", 1f);
                    mat.SetFloat("_Smoothness", 1f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    mat.SetFloat("_Metallic", spec.metallicFactor);
                    mat.SetFloat("_Smoothness", 1f - spec.roughnessFactor);
                    mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                }
                EditorUtility.SetDirty(mat);
                mapped.Add(spec.name, mat);
            }

            var preview = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (!preview) throw new InvalidDataException("Native shopfront prefab could not instantiate.");
            try
            {
                preview.name = "ES_Wuhan_Shopfront_Rev6_PBR_Experimental";
                int triangles = 0, uvMeshes = 0;
                foreach (var filter in preview.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh) continue;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        triangles += (int)(mesh.GetIndexCount(i) / 3);
                    if (mesh.uv != null && mesh.uv.Length == mesh.vertexCount) uvMeshes++;
                }
                if (triangles != ExpectedTriangles || uvMeshes == 0)
                    throw new InvalidDataException("OBJ face/UV mismatch: " + triangles + "/" + uvMeshes);

                var sourceByObject = ObjectMaterialMap(Encoding.UTF8.GetString(files[ObjName]));
                foreach (var renderer in preview.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var old = renderer.sharedMaterials;
                    var replacements = new Material[old.Length];
                    for (int i = 0; i < old.Length; i++)
                    {
                        string name = old[i] ? old[i].name : "";
                        if (!mapped.TryGetValue(name, out replacements[i]) &&
                            !sourceByObject.TryGetValue(renderer.gameObject.name, out name))
                            throw new InvalidDataException("Unknown OBJ material: " + renderer.gameObject.name);
                        if (!replacements[i] && !mapped.TryGetValue(name, out replacements[i]))
                            throw new InvalidDataException("Unmapped OBJ material: " + name);
                    }
                    renderer.sharedMaterials = replacements;
                }
                foreach (var col in preview.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                PrefabUtility.SaveAsPrefabAsset(preview, GeneratedPrefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(preview); }
            AssetDatabase.SaveAssets();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedPrefab);
            if (!prefab) throw new InvalidDataException("Native shopfront experimental prefab missing.");
            return prefab;
        }

        static Dictionary<string, string> ObjectMaterialMap(string obj)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string current = null;
            using (var reader = new StringReader(obj))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("o ", StringComparison.Ordinal))
                        current = line.Substring(2).Trim();
                    if (current != null && line.StartsWith("usemtl ", StringComparison.Ordinal))
                        map[current] = line.Substring(7).Trim();
                }
            }
            return map;
        }

        static Texture2D Load(string name)
        {
            return string.IsNullOrEmpty(name) ? null :
                AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedFolder + name);
        }

        static void ImportTexture(string name, bool srgb, bool normal)
        {
            string path = GeneratedFolder + name;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidDataException("Missing texture: " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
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
