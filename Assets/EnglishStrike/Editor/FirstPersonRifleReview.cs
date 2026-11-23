using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class FirstPersonRifleReview
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsFabRifleReview.unity";
        internal const string Scene = "Assets/EnglishStrike/Generated/WindowsFirstPersonReview.unity";
        const string Folder = "Assets/EnglishStrike/ArtSource/FirstPersonReview/";
        const string FabMaterials = "Assets/EnglishStrike/ArtSource/FabRifleReview/";
        internal const string Notices =
            "\nFPS Guns 4K - Rifle 1 by Heart State Games, Fab Standard License.\n" +
            "https://www.fab.com/listings/a7e70f32-2091-416c-8da9-1546b4dff1bb\nhttps://www.fab.com/eula\n" +
            "FPS Arms (rigged only) by para, based on MakeHuman, CC0 1.0.\n" +
            "https://opengameart.org/content/fps-arms-rigged-only\n" +
            "Glove and sleeve variant by kter1 in FPS Mode, based on the CC0 arms above.\n" +
            "https://github.com/kter1/fps-mode-public/blob/main/THIRD_PARTY_NOTICES.md\n" +
            "Adaptations include FBX conversion, arm texture baking, and original Unity poses.\n" +
            "Poly Haven CC0 street assets: https://polyhaven.com/\n";

        [MenuItem("English Strike/Windows Local/Prepare and Build First Person Review")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapon>();
            if (!weapon || !weapon.model || !weapon.muzzle)
                throw new InvalidOperationException("The review scene has no weapon mount");

            var previous = weapon.model.Find("FabRifle_ViewModel");
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            weapon.model.localPosition = new Vector3(.185f, -.207f, .48f);
            int layer = weapon.model.Find("Receiver").gameObject.layer;
            var model = LoadModel("FirstPersonRifle.fbx", weapon.model);
            PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            FabRifleReview.ConfigureGeometry(model, weapon);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.name switch
                {
                    "Magazine" or "Action" => "Body",
                    "MagazineDetail" => "Bullet",
                    _ => renderer.name
                };
                renderer.sharedMaterial = name == "Body" ? ReceiverMaterial()
                    : AssetDatabase.LoadAssetAtPath<Material>(FabMaterials + name + ".mat");
                if (!renderer.sharedMaterial) throw new InvalidOperationException("No rifle material for " + name);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var rig = LoadModel("FirstPersonArms.fbx", weapon.model.parent);
            rig.localScale *= 1.19f;
            foreach (var node in rig.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = layer;
            var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || skin.bones.Length < 30) throw new InvalidOperationException("The imported arm skin is missing its bones");
            skin.sharedMaterials = skin.sharedMaterials
                .Select(slot => ArmsMaterial(slot.name.Contains("Glove", StringComparison.OrdinalIgnoreCase))).ToArray();
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;

            var magazine = Find(model, "MagazineSocket");
            var children = magazine.Cast<Transform>().ToArray();
            var spent = MagazineVariant(magazine, "Seated or spent magazine");
            foreach (var part in children) part.SetParent(spent, true);
            var incoming = UnityEngine.Object.Instantiate(spent.gameObject, magazine);
            incoming.name = "Replacement magazine";
            incoming.SetActive(false);
            var view = weapon.gameObject.AddComponent<FirstPersonRiflePresentation>();
            view.Configure(rig, weapon.model, Find(model, "OpticCentre"),
                Find(model, "RightWrist"), Find(model, "SupportWrist"), Find(model, "MagazineWrist"),
                magazine, Find(model, "Action"), spent.gameObject, incoming, MakeFlash(weapon.muzzle, layer));
            var fx = weapon.muzzleFlash;
            if (fx)
            {
                var main = fx.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .45f, .09f), new Color(1f, .85f, .50f));
                main.startLifetime = new ParticleSystem.MinMaxCurve(.022f, .045f);
                main.startSizeMultiplier *= .8f;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException("First-person review scene save failed");
            AssetDatabase.SaveAssets();
            Debug.Log($"ES_FIRST_PERSON_ASSETS: skin={skin.sharedMesh.vertexCount} bones={skin.bones.Length} magazineParts={children.Length}");
            Build();
        }

        [MenuItem("English Strike/Windows Local/Build First Person Review")]
        public static void Build() => LocalWindowsWorkflow.BuildWindows(
            Scene, "Builds/WindowsFirstPersonReview", "English Strike First Person Review", Notices, BuildOptions.None);

        static Transform LoadModel(string filename, Transform parent)
        {
            string path = Folder + filename;
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) throw new FileNotFoundException(path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!source) throw new FileNotFoundException(path);
            return ((GameObject)PrefabUtility.InstantiatePrefab(source, parent)).transform;
        }

        static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).Single(node => node.name == name);

        static Transform MagazineVariant(Transform parent, string name)
        {
            var obj = new GameObject(name) { layer = parent.gameObject.layer };
            obj.transform.SetParent(parent, false);
            return obj.transform;
        }

        static Transform MakeFlash(Transform muzzle, int layer)
        {
            const string texturePath = Folder + "MuzzleBurst.png";
            const string materialPath = Folder + "MuzzleBurst.mat";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!texture)
            {
                const int size = 128;
                var source = new Texture2D(size, size);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 p = new Vector2((x + .5f) / size, (y + .5f) / size) * 2 - Vector2.one;
                        float angle = Mathf.Atan2(p.y, p.x);
                        float ray = Mathf.Pow(Mathf.Max(0, Mathf.Cos(angle * 6 + .3f * Mathf.Cos(angle * 7))), 8);
                        float r = p.magnitude;
                        float core = Mathf.Exp(-r * r * 23);
                        float sparks = Mathf.Max(0, 1 - r) * Mathf.SmoothStep(.24f, 1, ray);
                        float alpha = Mathf.Clamp01(core + sparks * .65f);
                        var tint = Color.Lerp(new Color(1, .29f, .054f), new Color(1, .96f, .71f), core);
                        tint.a = alpha;
                        source.SetPixel(x, y, tint);
                    }
                File.WriteAllBytes(texturePath, source.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(source);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetTexture("_BaseMap", texture);
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetFloat("_Surface", 1);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.One);
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.SetFloat("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flash.name = "Muzzle burst";
            flash.layer = layer;
            flash.transform.SetParent(muzzle, false);
            flash.transform.localPosition = Vector3.forward * .015f;
            UnityEngine.Object.DestroyImmediate(flash.GetComponent<Collider>());
            var renderer = flash.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            flash.SetActive(false);
            return flash.transform;
        }

        static Material ArmsMaterial(bool glove)
        {
            string file = Folder + (glove ? "Gloves.mat" : "Sleeves.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, file);
            }
            string normalPath = Folder + "ArmsWeave.tga";
            var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            if (normal.textureType != TextureImporterType.NormalMap)
            {
                normal.textureType = TextureImporterType.NormalMap;
                normal.SaveAndReimport();
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "ArmsColor.tga"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.SetFloat("_BumpScale", glove ? .19f : .40f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", glove ? .33f : .21f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material ReceiverMaterial()
        {
            const string path = Folder + "Receiver.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(FabMaterials + "Body.mat"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", new Color(.86f, .86f, .86f));
            mat.SetFloat("_Smoothness", .46f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
