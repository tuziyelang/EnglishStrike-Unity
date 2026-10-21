using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EnglishStrike.WuhanArtReview
{
    // Explicit menu only. No InitializeOnLoad, AssetPostprocessor, build hook or runtime code.
    public static class RoofBayV7ReviewBuilder
    {
        const string DataPath = "Docs/ArtDirection/WuhanSouthGate/UnityReview/RoofBayV7/Data";
        const string OutputParent = "Assets/EnglishStrike/ArtReview";

        [Serializable] public sealed class FileEntry { public string path; public string sha256; public int bytes; }
        [Serializable] public sealed class MaterialEntry { public string name; public float normalScale; public bool doubleSided; }
        [Serializable] public sealed class LodEntry { public string file; public int triangles; public int meshCount; }
        [Serializable] public sealed class Manifest
        {
            public int schema;
            public string sourceCommit;
            public float[] lodScreenHeights;
            public MaterialEntry[] materials;
            public LodEntry[] lods;
            public FileEntry[] files;
        }
        [Serializable] public sealed class MeshEntry
        {
            public string name;
            public int material;
            public float[] positions;
            public float[] normals;
            public float[] uv;
            public int[] triangles;
        }
        [Serializable] public sealed class MeshPayload { public int schema; public int lod; public MeshEntry[] meshes; }

        static string Source => Path.Combine(Directory.GetParent(Application.dataPath).FullName, DataPath);

        [MenuItem("English Strike/Art Review/Create Huanghelou V7 Review Assets")]
        public static void CreateReviewAssets()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Exit Play Mode and wait for compilation before art review.");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is unavailable. No files were written.");
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(Source, "manifest.json")));
            ValidateManifest(manifest);
            // Verify and decode ALL inputs before writing any Assets. Reject damaged transfers.
            foreach (var file in manifest.files)
            {
                string full = Path.Combine(Source, file.path);
                var bytes = File.ReadAllBytes(full);
                if (bytes.Length != file.bytes || Hash(bytes) != file.sha256)
                    throw new InvalidDataException("Art source checksum mismatch: " + file.path);
            }
            var payloads = new MeshPayload[3];
            for (int lod = 0; lod < 3; lod++)
            {
                using (var input = File.OpenRead(Path.Combine(Source, manifest.lods[lod].file)))
                using (var gzip = new GZipStream(input, CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip))
                    payloads[lod] = JsonUtility.FromJson<MeshPayload>(reader.ReadToEnd());
                ValidatePayload(payloads[lod], manifest.lods[lod], lod, manifest.materials.Length);
            }

            Directory.CreateDirectory(OutputParent);
            AssetDatabase.Refresh();
            string output = AssetDatabase.GenerateUniqueAssetPath(OutputParent + "/HuanghelouRoofBayV7");
            Directory.CreateDirectory(output + "/Textures");
            Directory.CreateDirectory(output + "/Meshes");
            Directory.CreateDirectory(output + "/Materials");
            AssetDatabase.Refresh();
            GameObject root = null;
            Scene preview = default;
            var previousActive = SceneManager.GetActiveScene();
            try
            {
                foreach (var file in manifest.files.Where(f => f.path.EndsWith(".png", StringComparison.Ordinal)))
                {
                    string dest = output + "/Textures/" + file.path;
                    File.Copy(Path.Combine(Source, file.path), dest, false);
                    AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceSynchronousImport);
                    ConfigureTexture(dest);
                }
                var mats = new Material[manifest.materials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var entry = manifest.materials[i];
                    var mat = new Material(shader) { name = "V7_Study_" + entry.name };
                    mat.SetTexture("_BaseMap", LoadTexture(output, entry.name + "_BaseColor.png"));
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetTexture("_BumpMap", LoadTexture(output, entry.name + "_Normal.png"));
                    mat.SetFloat("_BumpScale", entry.normalScale);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_MetallicGlossMap", LoadTexture(output, entry.name + "_MetallicSmoothness.png"));
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                    mat.SetFloat("_SmoothnessTextureChannel", 0);
                    mat.SetFloat("_Smoothness", 1); // Mask alpha already contains 1 - G * roughnessFactor.
                    mat.SetFloat("_Metallic", 1); // Mask R already contains B * metallicFactor (all zero for this ceramic/wood study).
                    mat.SetFloat("_Cull", entry.doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
                    mat.doubleSidedGI = entry.doubleSided;
                    AssetDatabase.CreateAsset(mat, output + "/Materials/" + mat.name + ".mat");
                    mats[i] = mat;
                }
                // Preview scene is additive and closed after saving. Existing scene content is never edited.
                preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(preview);
                root = new GameObject("Huanghelou RoofBay V7 — STUDY ONLY");
                SceneManager.MoveGameObjectToScene(root, preview);
                var lods = new LOD[3];
                for (int lod = 0; lod < 3; lod++)
                {
                    var lodRoot = new GameObject("LOD" + lod);
                    lodRoot.transform.SetParent(root.transform, false);
                    var renderers = new List<Renderer>();
                    foreach (var entry in payloads[lod].meshes)
                    {
                        var mesh = CreateMesh(entry);
                        AssetDatabase.CreateAsset(mesh, output + "/Meshes/LOD" + lod + "_" + entry.name + ".asset");
                        var part = new GameObject(entry.name);
                        part.transform.SetParent(lodRoot.transform, false);
                        part.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = part.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = mats[entry.material];
                        renderers.Add(renderer);
                    }
                    lods[lod] = new LOD(manifest.lodScreenHeights[lod], renderers.ToArray());
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
                if (PrefabUtility.SaveAsPrefabAsset(root, output + "/RoofBayV7_Study.prefab") == null)
                    throw new IOException("Prefab save failed.");
                AddPreviewRig(preview);
                if (!EditorSceneManager.SaveScene(preview, output + "/RoofBayV7_Review.unity"))
                    throw new IOException("Review scene save failed.");
                File.WriteAllText(output + "/REVIEW_STATUS.txt",
                    "SOURCE " + manifest.sourceCommit + "\nV7 roof-bay geometry study, NOT the complete Yellow Crane Tower.\n" +
                    "Generated assets/prefab and isolated review scene. This log is NOT proof of rendering or Android testing.\n" +
                    "No colliders, NavMesh, gameplay references, geographic placement, lightmap bake or build settings changes.\n" +
                    "Use existing URP pipeline. Inspect normals, underside lighting, LOD transitions and 1.7m eye-level view.\n");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(output + "/RoofBayV7_Study.prefab");
                Debug.Log("V7 study assets generated: " + output + ". Visual/Android acceptance remains pending.");
            }
            catch (Exception ex)
            {
                Debug.LogError("V7 review generation failed. Partial NEW output retained for inspection at " + output + ": " + ex.Message);
                throw;
            }
            finally
            {
                if (preview.IsValid() && preview.isLoaded) EditorSceneManager.CloseScene(preview, true);
                if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            }
        }

        public static Mesh CreateMesh(MeshEntry e)
        {
            var mesh = new Mesh { name = e.name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = Triples(e.positions);
            mesh.normals = Triples(e.normals); // Preserve source hard edges; do not recalculate normals.
            var uv = new Vector2[e.uv.Length / 2];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(e.uv[i * 2], e.uv[i * 2 + 1]);
            mesh.uv = uv;
            mesh.triangles = e.triangles; // Already converted once by prepare_roofbay_v7.py.
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (mesh.tangents.Length != mesh.vertexCount || mesh.tangents.Any(t => !Finite(t.x) || !Finite(t.y) || !Finite(t.z) || !Finite(t.w)))
                throw new InvalidDataException("Invalid tangents in " + e.name);
            return mesh;
        }

        static Vector3[] Triples(float[] f)
        {
            var result = new Vector3[f.Length / 3];
            for (int i = 0; i < result.Length; i++) result[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
            return result;
        }
        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static bool SafeName(string s) => !string.IsNullOrEmpty(s) && s.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '-');
        static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        public static void ValidateManifest(Manifest m)
        {
            if (m == null || m.schema != 1 || m.lods == null || m.lods.Length != 3 || m.materials == null || m.materials.Length != 6 ||
                m.files == null || m.files.Length != 21 || m.lodScreenHeights == null || m.lodScreenHeights.Length != 3)
                throw new InvalidDataException("Invalid V7 manifest.");
            var expected = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                if (m.lods[i].file != "LOD" + i + ".mesh.json.gz" || m.lods[i].meshCount != 6 ||
                    !Finite(m.lodScreenHeights[i]) || m.lodScreenHeights[i] <= 0 || m.lodScreenHeights[i] >= (i == 0 ? 1 : m.lodScreenHeights[i - 1]))
                    throw new InvalidDataException("Invalid V7 LOD configuration.");
                expected.Add(m.lods[i].file);
            }
            foreach (var material in m.materials)
            {
                if (!SafeName(material.name) || !Finite(material.normalScale) || material.normalScale < 0)
                    throw new InvalidDataException("Invalid material entry.");
                foreach (var suffix in new[] { "_BaseColor.png", "_Normal.png", "_MetallicSmoothness.png" })
                    if (!expected.Add(material.name + suffix)) throw new InvalidDataException("Duplicate material entry.");
            }
            foreach (var f in m.files)
                if (!SafeName(f.path) || f.bytes <= 0 || f.sha256 == null || f.sha256.Length != 64 || !expected.Remove(f.path))
                    throw new InvalidDataException("Invalid/duplicate source file: " + f.path);
            if (expected.Count != 0) throw new InvalidDataException("Missing source file.");
        }
        public static void ValidatePayload(MeshPayload p, LodEntry lod, int index, int materialCount)
        {
            if (p == null || p.schema != 1 || p.lod != index || p.meshes == null || p.meshes.Length != lod.meshCount)
                throw new InvalidDataException("Invalid mesh payload.");
            int triangles = 0;
            var names = new HashSet<string>();
            foreach (var e in p.meshes)
            {
                if (!SafeName(e.name) || !names.Add(e.name) || e.material < 0 || e.material >= materialCount ||
                    e.positions == null || e.normals == null || e.uv == null || e.triangles == null || e.positions.Length == 0 ||
                    e.positions.Length % 3 != 0 || e.normals.Length != e.positions.Length || e.uv.Length != e.positions.Length / 3 * 2 ||
                    e.triangles.Length == 0 || e.triangles.Length % 3 != 0 ||
                    e.positions.Any(f => !Finite(f)) || e.normals.Any(f => !Finite(f)) || e.uv.Any(f => !Finite(f)) ||
                    e.triangles.Any(t => t < 0 || t >= e.positions.Length / 3))
                    throw new InvalidDataException("Invalid vertex/index data.");
                triangles += e.triangles.Length / 3;
            }
            if (triangles != lod.triangles) throw new InvalidDataException("Triangle count mismatch.");
        }
        static void ConfigureTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = path.EndsWith("_Normal.png", StringComparison.Ordinal) ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.convertToNormalmap = false;
            importer.flipGreenChannel = false;
            importer.sRGBTexture = path.EndsWith("_BaseColor.png", StringComparison.Ordinal);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            // Uncompressed review avoids introducing another normal/mask compression artefact.
            // Android ASTC budget/compression is a later, measured acceptance step.
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
        static Texture2D LoadTexture(string output, string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(output + "/Textures/" + name);
            if (texture == null) throw new InvalidDataException("Texture import failed: " + name);
            return texture;
        }
        static void AddPreviewRig(Scene scene)
        {
            var cameraObject = new GameObject("Review camera — not gameplay");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(15, 10, -17);
            cameraObject.transform.LookAt(new Vector3(0, 4, 3));
            camera.fieldOfView = 48;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.33f, 0.40f, 0.48f);
            var lightObject = new GameObject("Review directional light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(40, -35, 0);
        }
    }
}
