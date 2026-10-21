using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EnglishStrike.Editor.ArtReview
{
    // Explicit menu only. No InitializeOnLoad, asset callback, build hook or network.
    public static class HuanghelouRoofBayReview
    {
        const string Source = "Docs/ArtDirection/WuhanSouthGate/UnityPreparation/Unpacked";
        const string Output = "Assets/EnglishStrike/ArtStaging/HuanghelouRoofBayV7";
        static readonly string[] Names = { "glaze", "ridge", "timber", "lacquer", "bracket", "shade" };

        [Serializable] public sealed class FileEntry { public string path; public string sha256; public int bytes; }
        [Serializable] public sealed class MaterialEntry { public string name; public float normalScale; public bool doubleSided; }
        [Serializable] public sealed class Manifest
        {
            public int schema;
            public string status;
            public FileEntry[] files;
            public MaterialEntry[] materials;
        }

        [MenuItem("English Strike/Art Review/Create Huanghelou Roof Bay V7 Preview")]
        public static void CreatePreview()
        {
            // Refuse repeat writes. An existing review is user-owned, even if incomplete.
            if (Directory.Exists(Output))
                throw new IOException("Review folder already exists; inspect or move it before creating another: " + Output);
            var manifest = VerifySources();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is unavailable. Configure URP before review.");
            if (!(GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))
                throw new InvalidOperationException("No active render pipeline. This review requires the project's URP configuration.");

            // Decode every mesh BEFORE creating assets, to catch corrupt/unknown inputs.
            var meshes = new List<Mesh[]>();
            for (int lod = 0; lod < 3; lod++)
                meshes.Add(ReadMeshes(Path.Combine(Source, "RoofBayV7_LOD" + lod + ".bytes")));

            Directory.CreateDirectory(Output + "/Textures");
            Directory.CreateDirectory(Output + "/Materials");
            Directory.CreateDirectory(Output + "/Meshes");
            AssetDatabase.Refresh();
            var materials = new Material[Names.Length];
            for (int m = 0; m < Names.Length; m++)
            {
                string name = Names[m];
                var color = CopyTexture(name + "_BaseColor.png", false, true);
                var normal = CopyTexture(name + "_Normal.png", true, false);
                var mask = CopyTexture(name + "_MetallicSmoothness.png", false, false);
                var mat = new Material(shader) { name = "RoofBayV7_" + name };
                mat.SetFloat("_WorkflowMode", 1f); // Metallic workflow
                mat.SetTexture("_BaseMap", color);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", manifest.materials[m].normalScale);
                mat.SetTexture("_MetallicGlossMap", mask);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic alpha
                mat.SetFloat("_Cull", manifest.materials[m].doubleSided ? 0f : 2f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                AssetDatabase.CreateAsset(mat, Output + "/Materials/" + name + ".mat");
                materials[m] = mat;
            }

            // Additive scene: existing unsaved scenes stay loaded and unchanged.
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("CANDIDATE Roof Bay V7 - NOT FULL TOWER");
                var group = root.AddComponent<LODGroup>();
                var levels = new LOD[3];
                float[] thresholds = { .45f, .18f, .04f }; // Review values, not Android tuning
                for (int lod = 0; lod < 3; lod++)
                {
                    var holder = new GameObject("LOD" + lod);
                    holder.transform.SetParent(root.transform, false);
                    var renderers = new Renderer[Names.Length];
                    for (int m = 0; m < Names.Length; m++)
                    {
                        var mesh = meshes[lod][m];
                        AssetDatabase.CreateAsset(mesh, Output + "/Meshes/LOD" + lod + "_" + Names[m] + ".asset");
                        var child = new GameObject(Names[m]);
                        child.transform.SetParent(holder.transform, false);
                        child.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = child.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = materials[m];
                        renderers[m] = renderer;
                    }
                    levels[lod] = new LOD(thresholds[lod], renderers);
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/RoofBayV7_Candidate.prefab");
                var sun = new GameObject("Review daylight").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.3f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.28f, .31f, .36f);
                AddCamera("Three quarter review - geometry only", new Vector3(16f, 10f, -18f), new Vector3(0, 4, 3), true);
                AddCamera("1.7m FPS height - local study, NOT site location", new Vector3(0, 1.7f, -13f), new Vector3(0, 5, 3), false);
                if (!EditorSceneManager.SaveScene(scene, Output + "/RoofBayV7_Review.unity"))
                    throw new IOException("Could not save the candidate review scene");
                AssetDatabase.SaveAssets();
                // Close the temporary additive scene so its camera/light cannot
                // interfere with the user's currently loaded gameplay scenes.
                EditorSceneManager.CloseScene(scene, true);
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(Output + "/RoofBayV7_Review.unity");
                Debug.Log("Created isolated RoofBayV7 review. No build settings, gameplay scene, GIS placement, colliders or APK changed. " +
                          "Open the saved review scene alone; inspect all 3 LODs and normal-map lighting before acceptance.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        static Manifest VerifySources()
        {
            string path = Path.Combine(Source, "manifest.json");
            if (!File.Exists(path)) throw new FileNotFoundException("Run python3 Tools/Art/unpack_roofbay_unity.py first", path);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            if (manifest == null || manifest.schema != 1 || manifest.status != "CANDIDATE_ROOF_BAY_NOT_FULL_TOWER" ||
                manifest.materials == null || manifest.materials.Length != 6 || manifest.files == null || manifest.files.Length != 21)
                throw new InvalidDataException("Unknown roof-bay manifest");
            for (int m = 0; m < Names.Length; m++)
                if (manifest.materials[m].name != Names[m]) throw new InvalidDataException("Material order changed");
            var expected = new HashSet<string>();
            for (int lod = 0; lod < 3; lod++) expected.Add("RoofBayV7_LOD" + lod + ".bytes");
            foreach (string name in Names)
                foreach (string suffix in new[] { "BaseColor", "Normal", "MetallicSmoothness" })
                    expected.Add("Textures/" + name + "_" + suffix + ".png");
            foreach (var entry in manifest.files)
            {
                if (!expected.Remove(entry.path)) throw new InvalidDataException("Unexpected/duplicate source path");
                byte[] raw = File.ReadAllBytes(Path.Combine(Source, entry.path));
                using (var sha = SHA256.Create())
                {
                    string hash = BitConverter.ToString(sha.ComputeHash(raw)).Replace("-", "").ToLowerInvariant();
                    if (raw.Length != entry.bytes || hash != entry.sha256) throw new InvalidDataException("Source checksum: " + entry.path);
                }
            }
            if (expected.Count != 0) throw new InvalidDataException("Missing source entries");
            return manifest;
        }

        static Texture2D CopyTexture(string name, bool normal, bool srgb)
        {
            string target = Output + "/Textures/" + name;
            File.Copy(Path.Combine(Source, "Textures", name), target, false);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.flipGreenChannel = false; // G already inverted for the UV-V conversion
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 512;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // Diagnostic quality first
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }

        static Mesh[] ReadMeshes(string path)
        {
            using (var input = new BinaryReader(File.OpenRead(path)))
            {
                if (Encoding.ASCII.GetString(input.ReadBytes(8)) != "ESMESH01" || input.ReadInt32() != 6)
                    throw new InvalidDataException("Unknown mesh format");
                var meshes = new Mesh[6];
                for (int m = 0; m < meshes.Length; m++)
                {
                    int length = input.ReadInt32();
                    if (length < 1 || length > 32) throw new InvalidDataException("Mesh name length");
                    string name = Encoding.UTF8.GetString(input.ReadBytes(length));
                    int count = input.ReadInt32(), indexCount = input.ReadInt32();
                    if (name != Names[m] || count < 1 || count > 65535 || indexCount < 3 || indexCount > 200000 || indexCount % 3 != 0)
                        throw new InvalidDataException("Invalid mesh counts/name");
                    var positions = ReadVectors(input, count);
                    var normals = ReadVectors(input, count);
                    var uv = new Vector2[count];
                    for (int v = 0; v < count; v++) uv[v] = new Vector2(Finite(input), Finite(input));
                    var indices = new int[indexCount];
                    for (int i = 0; i < indices.Length; i++)
                    {
                        indices[i] = input.ReadInt32();
                        if (indices[i] < 0 || indices[i] >= count) throw new InvalidDataException("Mesh index out of range");
                    }
                    var mesh = new Mesh { name = "RoofBayV7_" + name, indexFormat = IndexFormat.UInt16 };
                    mesh.vertices = positions;
                    mesh.normals = normals;
                    mesh.uv = uv;
                    mesh.triangles = indices;
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    meshes[m] = mesh;
                }
                if (input.BaseStream.Position != input.BaseStream.Length) throw new InvalidDataException("Trailing mesh data");
                return meshes;
            }
        }

        static Vector3[] ReadVectors(BinaryReader input, int count)
        {
            var vectors = new Vector3[count];
            for (int i = 0; i < count; i++) vectors[i] = new Vector3(Finite(input), Finite(input), Finite(input));
            return vectors;
        }
        static float Finite(BinaryReader input)
        {
            float value = input.ReadSingle();
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("Nonfinite mesh data");
            return value;
        }
        static void AddCamera(string name, Vector3 position, Vector3 target, bool active)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.fieldOfView = 60f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 150f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.16f, .20f, .28f);
            camera.enabled = active;
        }
    }
}
