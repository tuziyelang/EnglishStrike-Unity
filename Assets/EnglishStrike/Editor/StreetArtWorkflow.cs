using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class StreetArtWorkflow
    {
        const string Art = "Assets/EnglishStrike/ArtSource/StreetArt/";
        const string Materials = Art + "Materials/";
        const string ScenePath = "Assets/EnglishStrike/Generated/WindowsStreetArt.unity";
        const float Start = -34, End = 66;
        const string Notices = "\nPoly Haven CC0: Modular Urban Apartments Facade, Concrete Road Barrier, Utility Box 02, Street Lamp 01, Shrub 01, Worn Asphalt, Herringbone Pavement, Plastered Wall and Overcast Soil (Pure Sky). https://polyhaven.com/\n";

        [MenuItem("English Strike/Windows Local/Prepare Street Art and Build")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(LocalWindowsWorkflow.ReviewScene);
            var hud = UnityEngine.Object.FindFirstObjectByType<GameHud>();
            if (!hud) throw new InvalidOperationException("Game HUD missing");
            var serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("preferDesktopLayout").boolValue = true;
            serializedHud.ApplyModifiedPropertiesWithoutUndo();
            var session = new SerializedObject(hud.session);
            session.FindProperty("walkableStreetZ").vector2Value = new Vector2(Start, End);
            session.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            var old = GameObject.Find(WuhanStreetVisualPass.RootName);
            if (!old) throw new InvalidOperationException("Original street root missing");
            foreach (var name in new[] { "Wuhan_EastRoad_TrainingStreet", "Wuhan_Facade_StreetLevel", "Wuhan_Distant_Urban_Canyon", "Urban_Trees" })
            {
                var child = old.transform.Find(name);
                if (child) child.gameObject.SetActive(false);
            }
            var polish = old.transform.Find("Wuhan_Visual_Polish");
            if (polish)
                foreach (Transform child in polish)
                {
                    if (child.name == "SnakeHill_Mesh_Surface") child.position += Vector3.forward * 16;
                    else if (child.name.StartsWith("RoundCrown_") || child.name.StartsWith("PlanterGreen_") ||
                        child.name.StartsWith("FarShrub_") || child.name.StartsWith("Zebra_")) child.gameObject.SetActive(false);
                }
            var street = new GameObject("Street Art - 100m").transform;
            BuildStreet(street);
            BuildFrontages(street);
            AddVegetationAndLights(street);
            ReplaceCover(street);
            SetLighting();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath, true)) throw new IOException("Street art scene save failed");
            AssetDatabase.SaveAssets();
            var shotFolder = "BuildArtifacts/WindowsStreetArt";
            Directory.CreateDirectory(shotFolder);
            var camera = Camera.main;
            Shot(camera, camera.transform.position, camera.transform.rotation, shotFolder + "/street-editor.png");
            var view = camera.transform;
            var original = view.position;
            var rotation = view.rotation;
            var nearFacade = new Vector3(-9, 1.7f, -15);
            var viewTarget = new Vector3(-16, 2.6f, -3);
            try { Shot(camera, nearFacade, Quaternion.LookRotation(viewTarget - nearFacade), shotFolder + "/facade-editor.png"); }
            finally { view.SetPositionAndRotation(original, rotation); }
            LocalWindowsWorkflow.BuildWindows(ScenePath, "Builds/WindowsStreetArt", "English Strike Street Art", Notices);
        }

        static void BuildStreet(Transform parent)
        {
            const float length = End - Start;
            float centre = (Start + End) * .5f;
            var asphalt = Lit("Asphalt", "worn_asphalt-color.jpg", "worn_asphalt-normal.jpg", new Color(.73f,.79f,.86f), .18f, new Vector2(10, 50));
            asphalt.SetFloat("_BumpScale", .4f);
            var pavement = Lit("Pavement", "herringbone_pavement-color.jpg", "herringbone_pavement-normal.jpg", new Color(.86f,.85f,.8f), .24f, new Vector2(1.8f, 50));
            var curb = Lit("Kerb", "plastered_wall-color.jpg", "plastered_wall-normal.jpg", new Color(.38f,.38f,.36f), .15f);
            var paint = Lit("Lane paint", null, null, new Color(.56f,.54f,.46f), .2f);
            Quad("Asphalt surface", parent, new Vector3(0,.008f,centre), new Vector2(20,length), asphalt);
            Block("Continuous ground", parent, new Vector3(0,-.25f,centre), new Vector3(34,.5f,length), null);
            foreach (var side in new[] { -1, 1 })
            {
                Quad("Paved sidewalk", parent, new Vector3(side*13.2f,.115f,centre), new Vector2(6.35f,length), pavement);
                Block("Sidewalk collision", parent, new Vector3(side*13.2f,.048f,centre), new Vector3(6.35f,.13f,length), null);
                Block("Stone curb", parent, new Vector3(side*10.03f,.065f,centre), new Vector3(.21f,.13f,length), curb, false);
                Block("Outer wall collision", parent, new Vector3(side*16.66f,2,centre), new Vector3(.28f,4,length), null);
                Quad("Edge paint", parent, new Vector3(side*8.15f,.015f,centre), new Vector2(.095f,length - 5), paint);
            }
            for (float z = Start + 3; z < End - 3; z += 7.4f)
                if (Mathf.Abs(z - 15) > 4)
                    Quad("Centre dash", parent, new Vector3(.05f,.016f,z), new Vector2(.105f,3), paint);
            for (int i = -7; i <= 7; i++)
                Quad("Crosswalk", parent, new Vector3(i*1.1f,.017f,15), new Vector2(.46f,2.7f), paint);
            foreach (float z in new[] { Start, End })
                Block("Street boundary", parent, new Vector3(0,2,z), new Vector3(34,4,.25f), null);
            var arena = GameObject.Find("GRAYBOX_A_NotFinalArt");
            foreach (var name in new[] { "SouthWall", "NorthWall", "DoorWall_Left", "DoorWall_Right", "DoorLintel", "Floor" })
            {
                var wall = arena ? arena.transform.Find(name) : null;
                if (wall) wall.gameObject.SetActive(false);
            }
        }

        static void AddVegetationAndLights(Transform parent)
        {
            const string foliagePath = "shrub_01/ColorWithAlpha.png";
            var color = new Texture2D(2,2,TextureFormat.RGBA32,false);
            var mask = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if (!ImageConversion.LoadImage(color, File.ReadAllBytes(Art + "shrub_01/Diffuse.jpg")) ||
                    !ImageConversion.LoadImage(mask, File.ReadAllBytes(Art + "shrub_01/Alpha.png")) ||
                    color.width != mask.width || color.height != mask.height) throw new IOException("Shrub map dimensions differ");
                var pixels = color.GetPixels32();
                var opacity = mask.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i].a = opacity[i].r;
                var packed = new Texture2D(color.width,color.height,TextureFormat.RGBA32,false);
                try { packed.SetPixels32(pixels); packed.Apply(); File.WriteAllBytes(Art + foliagePath, packed.EncodeToPNG()); }
                finally { UnityEngine.Object.DestroyImmediate(packed); }
            }
            finally { UnityEngine.Object.DestroyImmediate(color); UnityEngine.Object.DestroyImmediate(mask); }
            AssetDatabase.ImportAsset(Art + foliagePath, ImportAssetOptions.ForceSynchronousImport);
            var foliage = Lit("Shrub foliage", foliagePath, "shrub_01/nor_gl.jpg", new Color(.68f,.76f,.68f), .22f);
            foliage.SetFloat("_AlphaClip",1);
            foliage.SetFloat("_Cutoff",.48f);
            foliage.SetFloat("_Cull",(float)CullMode.Off);
            foliage.EnableKeyword("_ALPHATEST_ON");
            foliage.SetOverrideTag("RenderType", "TransparentCutout");
            foliage.renderQueue = (int)RenderQueue.AlphaTest;
            var lamp = Lit("Street lamp", "street_lamp_01/Diffuse.jpg", "street_lamp_01/nor_gl.jpg", Color.white, .28f);
            var mast = Lit("Street lamp mast", null, null, new Color(.23f,.25f,.25f), .38f);
            for (int side = -1; side <= 1; side+=2)
            {
                for (int i = 0; i < 8; i++)
                {
                    var shrub = Model("shrub_01/shrub_01.fbx", parent);
                    ForAllMaterials(shrub, foliage);
                    shrub.transform.SetPositionAndRotation(new Vector3(side * (14.9f + (i%2)*.25f), .12f, -25 + i*11.1f + (side > 0 ? 3f : 0f)), Quaternion.Euler(0, i*53, 0));
                    var bounds = BoundsOf(shrub);
                    shrub.transform.localScale *= (1.05f + (i%3)*.19f) / bounds.size.y;
                    shrub.transform.position += Vector3.up * (.12f - BoundsOf(shrub).min.y);
                }
                for (int i = 0; i < 5; i++)
                {
                    float z = -26 + i*19 + (side>0 ? 6 : 0);
                    var head = Model("street_lamp_01/street_lamp_01.fbx", parent);
                    ForAllMaterials(head, lamp);
                    head.transform.rotation = Quaternion.Euler(0, side*90, 0);
                    var bounds = BoundsOf(head);
                    head.transform.localScale *= .58f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    head.transform.position += new Vector3(side*10.59f, 5.68f, z) - BoundsOf(head).center;
                    Mast("Lamp post", parent, new Vector3(side*10.95f,.12f,z), new Vector3(side*10.95f,5.62f,z), .12f, mast);
                    Mast("Lamp bracket", parent, new Vector3(side*10.95f,5.62f,z), new Vector3(side*10.59f,5.68f,z), .08f, mast);
                }
            }
        }

        static void Mast(string name, Transform parent, Vector3 start, Vector3 end, float diameter, Material material)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.SetPositionAndRotation((start+end)*.5f, Quaternion.FromToRotation(Vector3.up, end-start));
            cylinder.transform.localScale = new Vector3(diameter, Vector3.Distance(start,end)*.5f, diameter);
            UnityEngine.Object.DestroyImmediate(cylinder.GetComponent<Collider>());
            cylinder.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void BuildFrontages(Transform parent)
        {
            const string folder = "modular_urban_apartments_facade/";
            var walls = new[] {
                Lit("Facade plaster", folder + "plaster_diff.jpg", folder + "plaster_nor_gl.jpg", Color.white, .27f),
                Lit("Facade sand plaster", folder + "plaster_diff.jpg", folder + "plaster_nor_gl.jpg", new Color(1.12f, 1.11f, 1.05f), .26f),
                Lit("Facade cool plaster", folder + "plaster_diff.jpg", folder + "plaster_nor_gl.jpg", new Color(.85f, .95f, 1.16f), .25f)
            };
            var trimOne = Lit("Facade trim 1", folder + "trim_01_diff.jpg", folder + "trim_01_nor_gl.jpg", Color.white, .29f);
            var trimTwo = Lit("Facade trim 2", folder + "trim_02_diff.jpg", folder + "trim_02_nor_gl.jpg", Color.white, .29f);
            var window = Lit("Facade joinery", folder + "objects_diff.jpg", folder + "objects_nor_gl.jpg", Color.white, .33f);
            var glass = Lit("Facade glass", null, null, new Color(.1f,.12f,.125f), .79f);
            var backing = Lit("Facade sides", "plastered_wall-color.jpg", "plastered_wall-normal.jpg", new Color(.63f,.6f,.55f), .18f, new Vector2(3,4));
            var utility = Lit("Utility box", "utility_box_02/Diffuse.jpg", "utility_box_02/nor_gl.jpg", Color.white, .32f);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 10; i++)
            {
                int variant = (i*2 + (side > 0 ? 2 : 0) + i/3) % 3;
                float z = -29 + 10.2f*i + (side > 0 ? 2f : 0f);
                float x = side * (16.22f + (i%3)*.16f);
                float height = new[] { 9, 6, 12 }[variant];
                var building = Model(folder + $"building_{variant+1}.fbx", parent);
                building.transform.SetPositionAndRotation(new Vector3(x, .12f, z), Quaternion.Euler(0, side * -90, 0));
                foreach (var mesh in building.GetComponentsInChildren<Renderer>())
                {
                    var slots = mesh.sharedMaterials;
                    for (int j = 0; j < slots.Length; j++)
                    {
                        string n = slots[j] ? slots[j].name : string.Empty;
                        slots[j] = n.EndsWith("_glass") ? glass : n.EndsWith("_objects") ? window :
                            n.EndsWith("_trim_01") ? trimOne : n.EndsWith("_trim_02") ? trimTwo : walls[(variant + i/2) % walls.Length];
                    }
                    mesh.sharedMaterials = slots;
                }
                Block("Building mass", parent, new Vector3(x + side*3.55f,height*.5f + .12f,z), new Vector3(6, height, 8.96f), backing, false);
                if (i % 3 == (side > 0 ? 2 : 0))
                {
                    var box = Model("utility_box_02/utility_box_02.fbx", parent);
                    box.transform.SetPositionAndRotation(new Vector3(side * 15.05f,.12f,z + 2.7f), Quaternion.Euler(0,side * 90,0));
                    ForAllMaterials(box, utility);
                }
            }
        }

        static void ReplaceCover(Transform parent)
        {
            var concrete = Lit("Concrete barrier", "concrete_road_barrier/Diffuse.jpg", "concrete_road_barrier/nor_gl.jpg", Color.white, .22f);
            var original = GameObject.Find("GRAYBOX_A_NotFinalArt");
            if (!original) return;
            foreach (var mesh in original.GetComponentsInChildren<MeshRenderer>())
            {
                if (mesh.name == "CoverBand") { mesh.enabled = false; continue; }
                if (mesh.name != "Cover") continue;
                var barrier = Model("concrete_road_barrier/concrete_road_barrier.fbx", parent);
                ForAllMaterials(barrier, concrete);
                var source = BoundsOf(barrier);
                var cover = mesh.bounds;
                bool acrossX = source.size.x >= source.size.z;
                if (!acrossX) barrier.transform.rotation = Quaternion.Euler(0, 90, 0);
                source = BoundsOf(barrier);
                barrier.transform.localScale = new Vector3(1.12f,1.12f,1.12f);
                source = BoundsOf(barrier);
                barrier.transform.position += new Vector3(cover.center.x-source.center.x, cover.min.y-source.min.y, cover.center.z-source.center.z);
                // Match visible barrier to the original baked obstacle envelope.
                var collision = mesh.GetComponent<BoxCollider>();
                if (collision)
                {
                    var bounds = BoundsOf(barrier);
                    var scale = mesh.transform.lossyScale;
                    collision.center = mesh.transform.InverseTransformPoint(bounds.center);
                    collision.size = new Vector3(bounds.size.x / scale.x, bounds.size.y / scale.y, bounds.size.z / scale.z);
                }
                mesh.enabled = false;
            }
        }

        static Bounds BoundsOf(GameObject item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("Model has no renderers: " + item.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        static GameObject Model(string path, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + path);
            if (!asset) throw new FileNotFoundException(path);
            return (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        }

        static void ForAllMaterials(GameObject item, Material material)
        {
            foreach (var renderer in item.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
            }
        }

        static void Quad(string name, Transform parent, Vector3 position, Vector2 scale, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(position, Quaternion.Euler(90,0,0));
            quad.transform.localScale = new Vector3(scale.x,scale.y,1);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider = true)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.SetPositionAndRotation(position, Quaternion.identity);
            cube.transform.localScale = scale;
            var renderer = cube.GetComponent<Renderer>();
            if (material) renderer.sharedMaterial = material;
            else UnityEngine.Object.DestroyImmediate(renderer);
            if (!collider) UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
        }

        static Material Lit(string name, string colorPath, string normalPath, Color color, float smoothness, Vector2 tiling = default)
        {
            var material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (colorPath != null) material.SetTexture("_BaseMap", Texture(colorPath));
            if (normalPath != null)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + normalPath);
                if (importer.textureType != TextureImporterType.NormalMap)
                { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
                material.SetTexture("_BumpMap", Texture(normalPath));
                material.SetFloat("_BumpScale", .85f);
                material.EnableKeyword("_NORMALMAP");
            }
            material.SetTextureScale("_BaseMap", tiling == default ? Vector2.one : tiling);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Texture(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + path);
            if (!texture) throw new FileNotFoundException(path);
            return texture;
        }

        static Material MaterialAsset(string name, string shader)
        {
            var path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        static void SetLighting()
        {
            var sky = MaterialAsset("Overcast sky", "Skybox/Panoramic");
            sky.SetTexture("_MainTex", Texture("sky.hdr"));
            sky.SetFloat("_Exposure", .85f);
            RenderSettings.skybox = sky;
            EditorUtility.SetDirty(sky);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.58f,.62f,.68f);
            RenderSettings.ambientEquatorColor = new Color(.39f,.41f,.42f);
            RenderSettings.ambientGroundColor = new Color(.22f,.22f,.2f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.59f,.63f,.66f);
            RenderSettings.fogDensity = .0052f;
            if (RenderSettings.sun)
            {
                RenderSettings.sun.color = new Color(.96f,.97f,1f);
                RenderSettings.sun.intensity = .85f;
                RenderSettings.sun.shadowStrength = .57f;
            }
            Camera.main.clearFlags = CameraClearFlags.Skybox;
        }

        static void Shot(Camera camera, Vector3 position, Quaternion rotation, string file)
        {
            var previous = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1280,720,24);
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            var old = camera.targetTexture;
            try
            {
                camera.transform.SetPositionAndRotation(position,rotation);
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                image.Apply();
                File.WriteAllBytes(file,image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
