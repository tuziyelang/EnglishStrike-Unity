using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class FabRifleReview
    {
        const string Art = "Assets/EnglishStrike/ArtSource/FabRifleReview/";
        const string BaseScene = "Assets/EnglishStrike/Generated/WindowsStreetArt.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsFabRifleReview.unity";
        const string Notices = "\nFPS Guns 4K - Rifle 1 by Heart State Games, licensed under the Fab Standard License:\nhttps://www.fab.com/listings/a7e70f32-2091-416c-8da9-1546b4dff1bb\nhttps://www.fab.com/eula\nAdaptation: batched mesh groups, URP materials, 2K texture import and first-person presentation.\n";

        [MenuItem("English Strike/Windows Local/Prepare Fab Rifle Review and Build")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(BaseScene);
            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapon>();
            if (!weapon || !weapon.model || !weapon.muzzle) throw new InvalidOperationException("Missing existing view model");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "FabRifleView.fbx");
            if (!asset) throw new FileNotFoundException("FBX import missing");
            var oldRenderers = weapon.model.GetComponentsInChildren<Renderer>(true);
            var view = (GameObject)PrefabUtility.InstantiatePrefab(asset, weapon.model);
            view.name = "FabRifle_ViewModel";
            ConfigureGeometry(view.transform, weapon);
            var renderers = view.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length != 4) throw new InvalidOperationException("Expected four imported surface groups, found " + renderers.Length);
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = renderer.name switch {
                    "Body" => Surface("Body", 2048),
                    "Stock" => Surface("Stock", 2048),
                    "MagazineDetail" => Surface("Bullet", 1024),
                    "Optic" => Optic(),
                    _ => throw new InvalidOperationException("Unexpected surface group: " + renderer.name)
                };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var original in oldRenderers) original.enabled = false;
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHud>();
            var hudSettings = new SerializedObject(hud);
            hudSettings.FindProperty("weaponDisplayName").stringValue = "RIFLE 01";
            hudSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException("Fab review scene save failed");
            AssetDatabase.SaveAssets();
            var triangles = view.GetComponentsInChildren<MeshFilter>().Sum(filter => (long)filter.sharedMesh.GetIndexCount(0) / 3);
            Debug.Log("ES_FAB_VIEWMODEL: " + renderers.Length + " groups, " + triangles + " triangles");
            LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsFabRifle", "English Strike Fab Rifle Review", Notices);
        }

        internal static void ConfigureGeometry(Transform view, Weapon weapon)
        {
            var source = view.GetComponentsInChildren<Transform>(true);
            var origin = source.Single(node => node.name == "PreviewOrigin");
            var forward = source.Single(node => node.name == "PreviewForward");
            var up = source.Single(node => node.name == "PreviewUp");
            var tip = source.Single(node => node.name == "PreviewTip");
            var frame = Quaternion.LookRotation(view.InverseTransformVector(forward.position - origin.position),
                view.InverseTransformVector(up.position - origin.position));
            view.localPosition = Vector3.zero;
            view.localRotation = Quaternion.Inverse(frame);
            view.localScale = Vector3.one * .87f;
            view.localPosition += weapon.muzzle.localPosition - weapon.model.InverseTransformPoint(tip.position);
            foreach (var child in source) child.gameObject.layer = weapon.model.Find("Receiver").gameObject.layer;
            var settings = new SerializedObject(weapon);
            settings.FindProperty("aimModelPosition").vector3Value = new Vector3(0, -.073f, .40f);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material Surface(string prefix, int maxSize)
        {
            var material = Lit(prefix);
            material.SetColor("_BaseColor", new Color(1.08f, 1.08f, 1.08f));
            material.SetTexture("_BaseMap", Import(prefix + "_Base_Color.png", maxSize, true));
            material.SetTexture("_BumpMap", Import(prefix + "_Normal_OpenGL.png", maxSize, false, normal: true));
            material.SetFloat("_BumpScale", .78f);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_OcclusionMap", Import(prefix + "_Mixed_AO.png", maxSize, false));
            material.SetFloat("_OcclusionStrength", .45f);
            material.EnableKeyword("_OCCLUSIONMAP");
            material.SetTexture("_MetallicGlossMap", PackMask(prefix, maxSize));
            material.SetFloat("_Smoothness", prefix == "Stock" ? .53f : .64f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Optic()
        {
            var mat = Lit("Optic");
            mat.SetTexture("_BaseMap", Import("Scope_Glass_Base_Color.png", 1024, true));
            mat.SetColor("_BaseColor", new Color(.50f, .74f, .82f, .10f));
            mat.SetFloat("_Smoothness", .58f);
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D PackMask(string prefix, int maxSize)
        {
            string target = prefix + "_MetallicSmoothness.png";
            if (File.Exists(Art + target)) return Import(target, maxSize, false);
            var metal = Import(prefix + "_Metallic.png", maxSize, false, readable: true);
            var rough = Import(prefix + "_Roughness.png", maxSize, false, readable: true);
            var pixels = metal.GetPixels32();
            var roughPixels = rough.GetPixels32();
            if (pixels.Length != roughPixels.Length) throw new InvalidOperationException("Metallic and roughness sizes differ");
            for (int i = 0; i < pixels.Length; i++) pixels[i].a = (byte)(255 - roughPixels[i].r);
            var output = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, false, true);
            try { output.SetPixels32(pixels); output.Apply(); File.WriteAllBytes(Art + target, output.EncodeToPNG()); }
            finally { UnityEngine.Object.DestroyImmediate(output); }
            Import(prefix + "_Metallic.png", maxSize, false);
            Import(prefix + "_Roughness.png", maxSize, false);
            return Import(target, maxSize, false);
        }

        static Texture2D Import(string filename, int maxSize, bool srgb, bool normal = false, bool readable = false)
        {
            string path = Art + filename;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) throw new FileNotFoundException(path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var compression = readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            if (importer.textureType != type || importer.maxTextureSize != maxSize || importer.sRGBTexture != srgb ||
                importer.isReadable != readable || importer.textureCompression != compression)
            {
                importer.textureType = type;
                importer.maxTextureSize = maxSize;
                importer.sRGBTexture = srgb;
                importer.isReadable = readable;
                importer.textureCompression = compression;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Lit(string name)
        {
            string path = Art + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
