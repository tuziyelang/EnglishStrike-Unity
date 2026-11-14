using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Optional, hash-checked THIRD-PARTY art candidate from the independently
    /// licensed Sotudios Humanoid Robot Pack (CC BY 4.0, attribution required).
    /// Nothing downloads until a developer invokes the explicit menu command.
    /// Nothing in this file edits main, invokes Unity Build Automation, or
    /// changes any EnemyBrain/EnglishTarget/Weapon gameplay component.
    /// </summary>
    public static class MaulPbrArtImporter
    {
        public const string ProviderUrl =
            "https://sotudios.com/Assets/Humanoid-RobotPack/downloads/humanoid-robot-pack-v1.0.0.zip";
        public const string ProviderPage = "https://sotudios.com/Assets/Humanoid-RobotPack/";
        public const string LicenseUrl = "https://creativecommons.org/licenses/by/4.0/";
        public const string ArchiveSha256 =
            "4808a040170c25c2bc01e6dc3b3235f6de89571e21776f7d260687b198013911";
        public const string NestedObjZipSha256 =
            "9c41299c5cab306a0f049e94d29e955846a24783879d9117ec29a31b0628957f";
        public const string ObjSha256 =
            "484239d987dff8f2abc9ac83ecf5c8aa0f68b0707416d43e09b5c40dcd81bc52";
        public const string GeneratedFolder =
            "Assets/EnglishStrike/Generated/HighFidelityMaul/";
        public const string PrefabPath = GeneratedFolder + "ES_Maul_PBR_Experimental.prefab";
        public const string PreviewNodeName = "ES_Maul_PBR_Experimental";
        const string PackPrefix = "humanoid-robot-pack-v1.0.0/";
        const string ModelPath = GeneratedFolder + "maul-mixamo-ready.obj";
        const string MtlPath = GeneratedFolder + "ES_Maul_URP_Lit.mat";
        const int ArchiveBytes = 188688046;

        static readonly string[] TextureNames = {
            "maul_basecolor.png", "maul_normal.png",
            "maul_metallic.png", "maul_roughness.png"
        };
        public static string FileDigest(string filename)
        {
            using (var file = File.OpenRead(filename))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(file))
                    .Replace("-", "").ToLowerInvariant();
        }
        static string ByteDigest(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data))
                    .Replace("-", "").ToLowerInvariant();
        }
        static string Absolute(string assetPath)
        {
            return Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        [MenuItem("English Strike/Art/Experimental/Install Maul PBR Robot (CC BY 4.0, 180 MB download)")]
        public static void InstallFromMenu()
        {
            if (!EditorUtility.DisplayDialog("安装写实机器人候选资源",
                "下载Sotudios原版约180MB的免费CC BY 4.0资源包，并提取Maul机器人和2K PBR纹理。" +
                "资源将保存为实验性Prefab；不会自动替换任何游戏敌人，也不会调用Unity Cloud。",
                "确认下载并安装", "取消")) return;
            try
            {
                GameObject prefab = Install();
                Debug.Log("ES_MAUL: CC BY 4.0 candidate installed: " +
                    AssetDatabase.GetAssetPath(prefab) +
                    ". Visual quality and gameplay import still require human inspection.");
            }
            catch (Exception e)
            {
                Debug.LogError("ES_MAUL: safe import rejected: " + e.Message);
            }
        }

        public static GameObject Install()
        {
            string archive = DownloadAndVerify();
            Directory.CreateDirectory(Absolute(GeneratedFolder));
            using (var zip = ZipFile.OpenRead(archive))
            {
                var nested = ReadEntry(zip, PackPrefix +
                    "mixamo-ready/maul-mixamo-ready.zip", NestedObjZipSha256);
                using (var stream = new MemoryStream(nested))
                using (var source = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    WriteVerified(source, "maul-mixamo-ready.obj", ModelPath, ObjSha256);
                    WriteVerified(source, "maul-mixamo-ready.mtl",
                        GeneratedFolder + "maul-mixamo-ready.mtl",
                        "90ba1a037f12ba9d8ee77942b686718c30bcd712fbb03c4842b52add4bb1f811");
                }
                string dir = PackPrefix + "characters/maul/textures/";
                for (int i = 0; i < TextureNames.Length; i++)
                    WriteVerified(zip, dir + TextureNames[i],
                        GeneratedFolder + TextureNames[i], GetSourceTextureHash(i));
                WriteVerified(zip, PackPrefix + "LICENSE.md",
                    GeneratedFolder + "LICENSE-Sotudios-CC-BY-4.0.md",
                    "2d0ca5f35ad6b1e6b512a9ca883b60d86b0e772380fce92b3416b0c1510d02e6");
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureImage(GeneratedFolder + TextureNames[0], TextureImporterType.Default, true, 1024);
            ConfigureImage(GeneratedFolder + TextureNames[1], TextureImporterType.NormalMap, false, 1024);
            // Leave the source monochrome textures readable for an explicit
            // RGBA mask with URP Lit: R=metallic, A=1-roughness.
            ConfigureImage(GeneratedFolder + TextureNames[2], TextureImporterType.Default, false, 2048, true);
            ConfigureImage(GeneratedFolder + TextureNames[3], TextureImporterType.Default, false, 2048, true);
            string maskPath = GeneratedFolder + "maul_URP_MetallicSmoothness.png";
            BuildMask(maskPath);
            ConfigureImage(maskPath, TextureImporterType.Default, false, 1024);

            // URP normal maps need a tangent basis. Do not rely on Unity's
            // project-dependent OBJ importer defaults: calculate MikkTSpace
            // tangents from the verified UV0 and imported vertex normals.
            var modelImporter = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (modelImporter == null)
                throw new InvalidDataException("Maul OBJ has no ModelImporter.");
            modelImporter.importNormals = ModelImporterNormals.Import;
            modelImporter.importTangents = ModelImporterTangents.CalculateMikk;
            modelImporter.SaveAndReimport();
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!imported)
                throw new InvalidDataException("OBJ did not import into a Unity model asset.");

            // Do not create or mutate a material until mesh validation succeeds.
            var root = PrefabUtility.InstantiatePrefab(imported) as GameObject;
            if (!root) throw new InvalidDataException("Could not instantiate Maul OBJ.");
            try
            {
                root.name = "ES_Maul_PBR_Experimental";
                int totalTriangles = 0;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh) continue;
                    for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                        totalTriangles += (int)(filter.sharedMesh.GetIndexCount(i) / 3);
                }
                if (totalTriangles < 24000 || totalTriangles > 26000)
                    throw new InvalidDataException("Unexpected Maul OBJ triangle count " +
                        totalTriangles + "; refuse to install wrong source.");
                // A normal-map PBR preview is invalid without a UV channel on every
                // renderable mesh. Reject the source rather than displaying misleading
                // flat/garbled shading or saving a broken experimental prefab.
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh) continue;
                    if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount)
                        throw new InvalidDataException("Maul mesh lacks complete UV0: " +
                            filter.name + " (" + mesh.vertexCount + " vertices).");
                    // Reject invalid positions before PBR material creation: a single
                    // NaN/Infinity vertex can corrupt bounds, culling and lighting.
                    var positions = mesh.vertices;
                    if (positions == null || positions.Length != mesh.vertexCount)
                        throw new InvalidDataException("Maul mesh lacks vertex positions: " +
                            filter.name + ".");
                    for (int vertex = 0; vertex < positions.Length; vertex++)
                    {
                        Vector3 p = positions[vertex];
                        if (float.IsNaN(p.x) || float.IsInfinity(p.x) ||
                            float.IsNaN(p.y) || float.IsInfinity(p.y) ||
                            float.IsNaN(p.z) || float.IsInfinity(p.z))
                            throw new InvalidDataException("Maul mesh has non-finite position: " +
                                filter.name + " vertex " + vertex + ".");
                    }
                    var normals = mesh.normals;
                    if (normals == null || normals.Length != mesh.vertexCount)
                        throw new InvalidDataException("Maul mesh lacks vertex normals: " +
                            filter.name + ".");
                    // Normal maps require finite, nonzero vertex normals. Merely
                    // checking the array length accepts zero/NaN normals and can
                    // produce undefined lighting even when UVs are valid.
                    for (int vertex = 0; vertex < normals.Length; vertex++)
                    {
                        Vector3 n = normals[vertex];
                        float lengthSquared = n.sqrMagnitude;
                        if (float.IsNaN(lengthSquared) || float.IsInfinity(lengthSquared) ||
                            lengthSquared < 1e-12f)
                            throw new InvalidDataException("Maul mesh has invalid normal: " +
                                filter.name + " vertex " + vertex + ".");
                    }
                    // MikkTSpace must produce a valid tangent basis for URP normal maps.
                    // A valid normal and UV array alone does not guarantee this.
                    var tangents = mesh.tangents;
                    if (tangents == null || tangents.Length != mesh.vertexCount)
                        throw new InvalidDataException("Maul mesh lacks complete tangents: " +
                            filter.name + ".");
                    for (int vertex = 0; vertex < tangents.Length; vertex++)
                    {
                        Vector4 t = tangents[vertex];
                        float tangentLengthSquared = t.x * t.x + t.y * t.y + t.z * t.z;
                        if (float.IsNaN(tangentLengthSquared) || float.IsInfinity(tangentLengthSquared) ||
                            tangentLengthSquared < 1e-12f ||
                            float.IsNaN(t.w) || float.IsInfinity(t.w) ||
                            Mathf.Abs(Mathf.Abs(t.w) - 1f) > 0.01f)
                            throw new InvalidDataException("Maul mesh has invalid tangent: " +
                                filter.name + " vertex " + vertex + ".");
                    }
                    // Reject non-finite UV coordinates even when another triangle
                    // has positive area. NaN/Infinity UVs can corrupt normal-map
                    // sampling on otherwise valid geometry.
                    var uv0 = mesh.uv;
                    for (int vertex = 0; vertex < uv0.Length; vertex++)
                    {
                        Vector2 coord = uv0[vertex];
                        if (float.IsNaN(coord.x) || float.IsInfinity(coord.x) ||
                            float.IsNaN(coord.y) || float.IsInfinity(coord.y))
                            throw new InvalidDataException("Maul mesh has non-finite UV0: " +
                                filter.name + " vertex " + vertex + ".");
                    }
                    // Complete UV arrays may still contain collapsed islands.
                    // Require at least one textured triangle with measurable UV area
                    // per mesh, rather than accepting all-(0,0) placeholder UVs.
                    // A valid UV island in one material slot cannot compensate
                    // for a different submesh with entirely collapsed UVs.
                    // Check each nonempty submesh independently before material creation.
                    var uv = mesh.uv;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        if (mesh.GetTopology(sub) != MeshTopology.Triangles)
                            throw new InvalidDataException("Maul submesh is not triangles: " +
                                filter.name + " submesh " + sub + ".");
                        var indices = mesh.GetTriangles(sub);
                        if (indices.Length == 0) continue;
                        if (indices.Length % 3 != 0)
                            throw new InvalidDataException("Maul submesh has incomplete triangles: " +
                                filter.name + " submesh " + sub + ".");
                        // Validate indices before dereferencing UVs. A corrupt mesh must
                        // fail with a source-specific diagnostic before material mutation.
                        foreach (int index in indices)
                            if (index < 0 || index >= uv.Length)
                                throw new InvalidDataException("Maul submesh UV index out of range: " +
                                    filter.name + " submesh " + sub + " index " + index + ".");
                        bool hasUvArea = false;
                        for (int t = 0; t + 2 < indices.Length; t += 3)
                        {
                            Vector2 a = uv[indices[t]];
                            Vector2 b = uv[indices[t + 1]];
                            Vector2 c = uv[indices[t + 2]];
                            float area2 = (b.x - a.x) * (c.y - a.y) -
                                (b.y - a.y) * (c.x - a.x);
                            if (!float.IsNaN(area2) && !float.IsInfinity(area2) &&
                                Mathf.Abs(area2) > 1e-10f)
                            {
                                hasUvArea = true;
                                break;
                            }
                        }
                        if (!hasUvArea)
                            throw new InvalidDataException("Maul submesh has no usable UV triangle area: " +
                                filter.name + " submesh " + sub + ".");
                    }
                }
                // Preflight every renderer before touching the persistent .mat asset.
                // Otherwise a later missing mesh can leave an updated material behind
                // even though the experimental prefab installation is rejected.
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                // An OBJ with no renderable components must not produce an
                // empty experimental prefab or mutate the persistent URP material.
                if (renderers.Length == 0)
                    throw new InvalidDataException("Maul OBJ has no renderers.");
                foreach (var renderer in renderers)
                {
                    var meshRenderer = renderer as MeshRenderer;
                    var filter = meshRenderer ? meshRenderer.GetComponent<MeshFilter>() : null;
                    var skinned = renderer as SkinnedMeshRenderer;
                    var candidate = filter && filter.sharedMesh
                        ? filter.sharedMesh
                        : skinned ? skinned.sharedMesh : null;
                    if (!candidate || candidate.subMeshCount < 1)
                        throw new InvalidDataException("Maul renderer has no usable mesh: " +
                            renderer.name + ".");
                    // MeshFilter geometry was validated above; a skinned renderer
                    // needs the same UV0 guarantee before any persistent material
                    // is created. Otherwise a valid static mesh can mask a broken
                    // skinned mesh in the same imported model.
                    if (skinned)
                    {
                        var skinnedUv = candidate.uv;
                        if (skinnedUv == null || skinnedUv.Length != candidate.vertexCount)
                            throw new InvalidDataException("Maul skinned mesh lacks complete UV0: " +
                                renderer.name + ".");
                        for (int vertex = 0; vertex < skinnedUv.Length; vertex++)
                        {
                            Vector2 coord = skinnedUv[vertex];
                            if (float.IsNaN(coord.x) || float.IsInfinity(coord.x) ||
                                float.IsNaN(coord.y) || float.IsInfinity(coord.y))
                                throw new InvalidDataException("Maul skinned mesh has non-finite UV0: " +
                                    renderer.name + " vertex " + vertex + ".");
                        }
                        for (int sub = 0; sub < candidate.subMeshCount; sub++)
                        {
                            if (candidate.GetTopology(sub) != MeshTopology.Triangles)
                                throw new InvalidDataException("Maul skinned submesh is not triangles: " +
                                    renderer.name + " submesh " + sub + ".");
                            var triangles = candidate.GetTriangles(sub);
                            if (triangles.Length == 0) continue;
                            bool validUvTriangle = false;
                            for (int t = 0; t < triangles.Length; t += 3)
                            {
                                if (t + 2 >= triangles.Length)
                                    throw new InvalidDataException("Maul skinned submesh has incomplete triangles.");
                                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                                if (a < 0 || b < 0 || c < 0 ||
                                    a >= skinnedUv.Length || b >= skinnedUv.Length || c >= skinnedUv.Length)
                                    throw new InvalidDataException("Maul skinned UV index out of range.");
                                Vector2 ab = skinnedUv[b] - skinnedUv[a];
                                Vector2 ac = skinnedUv[c] - skinnedUv[a];
                                float area = ab.x * ac.y - ab.y * ac.x;
                                if (!float.IsNaN(area) && !float.IsInfinity(area) &&
                                    Mathf.Abs(area) > 1e-10f) validUvTriangle = true;
                            }
                            if (!validUvTriangle)
                                throw new InvalidDataException("Maul skinned submesh lacks usable UV area: " +
                                    renderer.name + " submesh " + sub + ".");
                        }
                    }
                }
                Material mat = CreateMaterial(maskPath);
                foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var renderer in renderers)
                {
                    // The OBJ importer may create fewer material slots than mesh
                    // submeshes. Assign one URP material per actual submesh so
                    // no geometry falls back to a missing/default material.
                    var meshRenderer = renderer as MeshRenderer;
                    var filter = meshRenderer ? meshRenderer.GetComponent<MeshFilter>() : null;
                    var skinned = renderer as SkinnedMeshRenderer;
                    var mesh = filter && filter.sharedMesh
                        ? filter.sharedMesh
                        : skinned ? skinned.sharedMesh : null;
                    // A renderer without mesh geometry is not a valid imported OBJ
                    // candidate. Falling back to material count hides broken links.
                    if (!mesh)
                        throw new InvalidDataException("Maul renderer lacks a mesh: " +
                            renderer.name + ".");
                    int slots = mesh.subMeshCount;
                    if (slots < 1)
                        throw new InvalidDataException("Maul renderer has no material slots: " +
                            renderer.name + ".");
                    var arr = new Material[slots];
                    for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                    renderer.sharedMaterials = arr;
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) throw new InvalidDataException("URP preview Prefab failed.");
            return prefab;
        }

        static string DownloadAndVerify()
        {
            string cache = Path.Combine(Path.GetFullPath(
                Path.Combine(Application.dataPath, "..")),
                "Library", "EnglishStrikeArtCache", "humanoid-robot-pack-v1.0.0.zip");
            Directory.CreateDirectory(Path.GetDirectoryName(cache));
            if (File.Exists(cache) && new FileInfo(cache).Length == ArchiveBytes &&
                FileDigest(cache) == ArchiveSha256)
                return cache;
            string temporary = cache + ".partial";
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(ProviderUrl);
                request.Timeout = 600000;
                request.ReadWriteTimeout = 600000;
                using (var response = request.GetResponse())
                using (var input = response.GetResponseStream())
                using (var output = File.Create(temporary))
                {
                    var buffer = new byte[131072];
                    long bytes = 0;
                    int n;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, n);
                        bytes += n;
                        if (EditorUtility.DisplayCancelableProgressBar(
                            "Downloading CC BY 4.0 Maul original (once)",
                            (bytes / 1048576f).ToString("F1") + " / 180 MiB",
                            Mathf.Clamp01(bytes / (float)ArchiveBytes)))
                            throw new OperationCanceledException("Download canceled.");
                    }
                }
                if (new FileInfo(temporary).Length != ArchiveBytes ||
                    FileDigest(temporary) != ArchiveSha256)
                    throw new InvalidDataException("Provider ZIP source SHA256 failed.");
                if (File.Exists(cache)) File.Delete(cache);
                File.Move(temporary, cache);
                return cache;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        static byte[] ReadEntry(ZipArchive zip, string entry, string sha256)
        {
            var item = zip.GetEntry(entry);
            if (item == null) throw new InvalidDataException("Missing fixed archive entry: " + entry);
            using (var input = item.Open())
            using (var output = new MemoryStream())
            {
                input.CopyTo(output);
                byte[] bytes = output.ToArray();
                if (ByteDigest(bytes) != sha256)
                    throw new InvalidDataException("Entry SHA256 mismatch: " + entry);
                return bytes;
            }
        }

        static void WriteVerified(ZipArchive archive, string entry, string path, string sha)
        {
            byte[] bytes = ReadEntry(archive, entry, sha);
            string target = Absolute(path);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllBytes(target, bytes);
        }

        static string GetSourceTextureHash(int index)
        {
            // Exact SHA256 values independently checked against the original
            // version 1.0.0 archive, not against any promotional image.
            switch (index)
            {
                case 0: return "0dbeab1a8fe841e5f7b9beec846aaee34361945dd0668ca5c6f02d512b5dcded";
                case 1: return "d033a683b623e7adfef9e88363870673d8f2836603b9f54197f77d9f9476d76c";
                case 2: return "dd700d9b5cc376453b2246a926b893ccb1bec116e217946114ddf0a2ec8ade1e";
                case 3: return "9ad201028214c8185b756a7b7e06e521bf5c8b7b0b6c5d13fb31b0dab93602d6";
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        static void ConfigureImage(string path, TextureImporterType type, bool srgb, int size,
            bool readable = false)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidDataException("Texture import failed: " + path);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.isReadable = readable;
            // Metallic and roughness source pixels feed PackMetalSmoothness.
            // Keep those readable source maps lossless; compressing them before
            // GetPixels32 can permanently alter the packed mask's channels.
            importer.textureCompression = readable
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.Compressed;
            // Explicit Android override avoids platform-default texture formats
            // silently changing the normal-map or metallic/smoothness alpha.
            // ASTC 6x6 is intended for modern Android GPUs; device support and
            // visual quality still require Unity Editor and hardware testing.
            var android = importer.GetPlatformTextureSettings("Android");
            android.name = "Android";
            // Source metal/roughness maps are read on the CPU by GetPixels32.
            // Do not apply an ASTC Android override to those inputs: on an
            // Android-active Editor the platform override could re-compress
            // them despite the default Uncompressed importer setting.
            android.overridden = !readable;
            android.maxTextureSize = size;
            if (!readable)
                android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Pure conversion method for EditMode tests. Source images are R-only:
        /// URP metallic lives in R, roughness is inverted into smoothness A.
        /// </summary>
        public static Color32[] PackMetalSmoothness(Color32[] metallic, Color32[] roughness)
        {
            if (metallic == null || roughness == null || metallic.Length != roughness.Length)
                throw new ArgumentException("Metal and roughness buffers must match.");
            var pixels = new Color32[metallic.Length];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(metallic[i].r, 255, 255,
                    (byte)(255 - roughness[i].r));
            return pixels;
        }

        static void BuildMask(string targetPath)
        {
            var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(
                GeneratedFolder + TextureNames[2]);
            var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(
                GeneratedFolder + TextureNames[3]);
            if (!metal || !rough || metal.width != rough.width || metal.height != rough.height)
                throw new InvalidDataException("Source metal/roughness map sizes do not match.");
            int w = metal.width, h = metal.height;
            var pixels = PackMetalSmoothness(metal.GetPixels32(), rough.GetPixels32());
            var packed = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            try
            {
                packed.SetPixels32(pixels);
                packed.Apply(false, false);
                File.WriteAllBytes(Absolute(targetPath), ImageConversion.EncodeToPNG(packed));
            }
            finally { UnityEngine.Object.DestroyImmediate(packed); }
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        static Texture2D RequireTexture(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
                throw new InvalidDataException("Required PBR texture missing or not imported: " + path);
            return texture;
        }

        static Material CreateMaterial(string maskPath)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidDataException("URP/Lit shader not installed.");
            // Validate all dependencies before creating or mutating the material.
            // A missing texture must not leave a newly created partial .mat asset,
            // nor overwrite a previously valid experimental material's shader.
            var baseMap = RequireTexture(GeneratedFolder + TextureNames[0]);
            var normalMap = RequireTexture(GeneratedFolder + TextureNames[1]);
            var metallicSmoothness = RequireTexture(maskPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MtlPath);
            if (!material)
            {
                material = new Material(shader) { name = "ES_Maul_PBR_URP" };
                AssetDatabase.CreateAsset(material, MtlPath);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", baseMap);
            material.SetTexture("_BumpMap", normalMap);
            material.SetTexture("_MetallicGlossMap", metallicSmoothness);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
