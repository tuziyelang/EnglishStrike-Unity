using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EnglishStrike.Editor
{
    public static class LandmarkVocabularyReview
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsStreetCombat.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanVocabulary.unity";
        const string Art = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/LandmarkVocabulary/";

        [MenuItem("English Strike/Windows Local/Prepare and Build Wuhan Vocabulary")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var tower = GameObject.Find(WuhanHuanghelouModelPass.VisualRoot).transform;
            var hall = tower.Find("Huanghelou_First_Floor");
            foreach (var text in hall.GetComponentsInChildren<TextMesh>())
                if (text.text.Contains("YELLOW CRANE") || text.text.Contains("EXHIBITION HALL"))
                    UnityEngine.Object.DestroyImmediate(text.gameObject);
            Plaque(hall, "黄鹤楼", "TowerPlaque", new Vector3(0, 5.74f, -14.77f), new Vector2(6.42f, 1.41f));
            Plaque(hall, "黄鹤楼 · 一楼展厅", "TowerHallPlaque", new Vector3(0, 6.52f, 11.43f), new Vector2(8.81f, 2.35f));

            var exterior = tower.Find("Huanghelou Exterior");
            foreach (var renderer in exterior.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name.StartsWith("FrontNameboard_BLACK_SIGN", StringComparison.Ordinal))
                    renderer.enabled = false;
                if (renderer.name.Contains("RoofUnderPanel"))
                {
                    Vector3 scale = renderer.transform.localScale;
                    renderer.transform.localScale = Vector3.Scale(scale, new Vector3(.79f, 1f, .79f));
                }
                if (renderer.name.Contains("RoofSpine")) renderer.enabled = false;
            }
            var tiles = TileMaterial();
            foreach (var roof in exterior.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("CurvedGlazedRoof")))
                roof.sharedMaterial = tiles;
            AddEaveBrackets(tower);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException("Vocabulary scene save failed");
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanVocabulary",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Poly Haven CC0 interior materials: https://polyhaven.com/a/wood_floor_worn and https://polyhaven.com/a/wood_table\n" +
            "Tower architecture reference: https://www.wuchang.gov.cn/sghjjrfwz/bjww/202307/t20230704_2226374.html\n",
            BuildOptions.None);

        static void Plaque(Transform parent, string title, string texture, Vector3 position, Vector2 dimensions)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = title;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(dimensions.x, dimensions.y, 1);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + texture + ".png");
            if (!map) throw new FileNotFoundException(texture);
            var mat = MaterialAsset(texture, "Universal Render Pipeline/Unlit");
            mat.SetTexture("_BaseMap", map);
            EditorUtility.SetDirty(mat);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Material TileMaterial()
        {
            const string diffuse = "GoldenTiles.png", normal = "GoldenTilesNormal.png";
            if (!File.Exists(Art + diffuse) || !File.Exists(Art + normal))
            {
                const int size = 512;
                var color = new Texture2D(size, size);
                var bump = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size, v = (y + .5f) / size;
                    float tile = u * 6f, row = v * 9f;
                    float curve = Mathf.Sin(tile * Mathf.PI * 2);
                    float broad = .50f + .50f * Mathf.Cos(tile * Mathf.PI * 2);
                    float seam = Mathf.SmoothStep(.48f, 1, 1 - Mathf.Repeat(row, 1) * 7);
                    float variation = Mathf.Sin(Mathf.Floor(tile) * 8.7f + Mathf.Floor(row) * 4.7f) * .045f;
                    color.SetPixel(x, y, Color.Lerp(new Color(.47f, .235f, .062f), new Color(.92f, .65f, .275f),
                        Mathf.Clamp01(.27f + broad * .68f - seam * .20f + variation)));
                    Vector3 direction = new Vector3(curve * .53f, -seam * .21f, 1).normalized;
                    bump.SetPixel(x, y, new Color(direction.x * .5f + .5f, direction.y * .5f + .5f, direction.z * .5f + .5f));
                }
                File.WriteAllBytes(Art + diffuse, color.EncodeToPNG());
                File.WriteAllBytes(Art + normal, bump.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(color);
                UnityEngine.Object.DestroyImmediate(bump);
                AssetDatabase.ImportAsset(Art + diffuse, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(Art + normal, ImportAssetOptions.ForceSynchronousImport);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + normal);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            var mat = MaterialAsset("Glazed eave tiles", "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + diffuse));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + normal));
            mat.SetFloat("_BumpScale", .65f);
            mat.SetFloat("_Smoothness", .43f);
            mat.SetFloat("_Cull", 0);
            mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AddEaveBrackets(Transform tower)
        {
            var timber = new WuhanStreetPolish.BoxMeshBatch();
            var gilt = new WuhanStreetPolish.BoxMeshBatch();
            float[] halfWidths = { 13.65f, 12.18f, 10.91f, 9.28f, 8.17f };
            for (int tier = 0; tier < halfWidths.Length; tier++)
            for (int side = 0; side < 4; side++)
            {
                float half = halfWidths[tier], y = 8.84f + tier * 8.25f;
                Quaternion angle = Quaternion.Euler(0, side * 90, 0);
                timber.AddBox(angle * new Vector3(0, y + .22f, half), new Vector3(half * 1.85f, .34f, .43f), angle);
                for (int i = -4; i <= 4; i++)
                for (int layer = 0; layer < 3; layer++)
                {
                    float x = i * half * .207f;
                    float depth = half + layer * .31f;
                    Vector3 p = angle * new Vector3(x, y - .46f + layer * .21f, depth);
                    timber.AddBox(p, new Vector3(.35f + .27f * layer, .18f, .68f), angle);
                    gilt.AddBox(p + angle * Vector3.forward * .345f, new Vector3(.27f + .24f * layer, .09f, .035f), angle);
                }
            }
            MeshDetail(tower, "Stacked timber brackets", timber.Finish(), "Tower_Red_Lacquer");
            MeshDetail(tower, "Gilt bracket ends", gilt.Finish(), "Tower_GlazedGold");
        }

        static void MeshDetail(Transform parent, string name, Mesh mesh, string material)
        {
            string path = Art + name + ".asset";
            mesh.name = name;
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored)
            {
                EditorUtility.CopySerialized(mesh, stored);
                EditorUtility.SetDirty(stored);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = stored;
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/EnglishStrike/Generated/WuhanLookDev/" + material + ".mat");
        }

        static Material MaterialAsset(string name, string shader)
        {
            string path = Art + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var created = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
