using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class HuanghelouA2ModelImportTests
    {
        const string File = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj";

        [Test]
        public void RealFiveTierSourceImportsAsRenderableAsset()
        {
            Assert.That(AssetDatabase.AssetPathToGUID(File),
                Is.EqualTo("8476eadee6124fcc8b8adcc1dcb160f0"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(File);
            Assert.That(prefab, Is.Not.Null, "A2 OBJ is a real Git-tracked art source.");
            int triangles = 0, meshes = 0;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                meshes++;
                var mesh = filter.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    triangles += (int)(mesh.GetIndexCount(i) / 3);
                foreach (var v in mesh.vertices)
                {
                    Assert.That(float.IsNaN(v.y) || float.IsInfinity(v.y), Is.False);
                    var point = filter.transform.TransformPoint(v);
                    minY = Mathf.Min(minY, point.y);
                    maxY = Mathf.Max(maxY, point.y);
                }
            }
            Assert.That(meshes, Is.GreaterThanOrEqualTo(5));
            Assert.That(triangles, Is.GreaterThan(16000));
            Assert.That(maxY - minY, Is.EqualTo(51.4f).Within(.8f));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
        }

        [Test]
        public void ArtImporterHasIdentifiedFallbackAndRestoration()
        {
            Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.SourceModelPath,
                Is.EqualTo(File));
            var visual = new GameObject("A2ImporterTests");
            try
            {
                var tower = new GameObject(
                    EnglishStrike.Editor.WuhanHuanghelouModelPass.VisualRoot);
                tower.transform.SetParent(visual.transform, false);
                var old = GameObject.CreatePrimitive(PrimitiveType.Cube);
                old.transform.SetParent(tower.transform, false);
                var oldMesh = old.GetComponent<MeshRenderer>();
                oldMesh.enabled = false;
                var visible = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visible.transform.SetParent(tower.transform, false);
                var visibleMesh = visible.GetComponent<MeshRenderer>();
                Assert.That(visibleMesh.enabled, Is.True);
                var imported = new GameObject(
                    EnglishStrike.Editor.WuhanHuanghelouModelPass.ImportedObject);
                imported.transform.SetParent(tower.transform, false);
                var snapshot = imported.AddComponent<EnglishStrike.HuanghelouVisibilitySnapshot>();
                snapshot.CaptureAndHide(tower.transform);
                Assert.That(oldMesh.enabled, Is.False);
                Assert.That(visibleMesh.enabled, Is.False);
                Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.Restore(tower.transform),
                    Is.EqualTo(1));
                // A pre-hidden renderer must stay hidden; an originally visible
                // renderer must return to visible after restoring the old tower.
                Assert.That(oldMesh.enabled, Is.False);
                Assert.That(visibleMesh.enabled, Is.True);
                Assert.That(tower.transform.Find(
                    EnglishStrike.Editor.WuhanHuanghelouModelPass.ImportedObject), Is.Null);
                Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.Restore(tower.transform),
                    Is.Zero);
            }
            finally { Object.DestroyImmediate(visual); }
        }

        [TestCase("GOLD_GLAZE", "Tier1_ImportedMesh", "Tower_GlazedGold")]
        [TestCase("GOLD_DETAILS", "", "Tower_GlazedGold")]
        [TestCase("", "Tier3_CurvedGlazedRoof", "Tower_GlazedGold")]
        [TestCase("DARK_TIMBER", "Tier5_ImportedMesh", "Tower_Roof_Underside")]
        [TestCase("RED_LACQUER", "Tier3_Pillars", "Tower_Red_Lacquer")]
        [TestCase("WINDOW_GLASS", "Tier2_Galleries", "Shop_Window_Glass")]
        [TestCase("", "Tier1_WindowMullions", "Tower_Red_Lacquer")]
        [TestCase("BLACK_SIGN", "FrontNameboard", "Metal_Dark")]
        public void ImportMaterialClassificationWorksWithoutGeneratedAssets(
            string importedName, string objectName, string expected)
        {
            Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.ClassifyMaterial(
                importedName, objectName), Is.EqualTo(expected));
        }

        [Test]
        public void EmptyAndIncorrectlyScaledTowerKeepExistingLandmark()
        {
            Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.ValidateSource(
                null, out int absentTriangles, out float absentHeight, out string absentReason),
                Is.False);
            Assert.That(absentReason, Does.Contain("Missing"));

            var root = new GameObject("IncorrectScaleTower");
            var mesh = new Mesh();
            var child = new GameObject("IncorrectMesh");
            child.transform.SetParent(root.transform, false);
            var filter = child.AddComponent<MeshFilter>();
            child.AddComponent<MeshRenderer>();
            mesh.vertices = new[] {
                new Vector3(-1,0,-1), new Vector3(1,0,-1),
                new Vector3(0,2,1) };
            mesh.triangles = new[] {0,1,2};
            filter.sharedMesh = mesh;
            try
            {
                bool valid = EnglishStrike.Editor.WuhanHuanghelouModelPass.ValidateSource(
                    root, out int triangles, out float height, out string reason);
                Assert.That(valid, Is.False);
                Assert.That(triangles, Is.EqualTo(1));
                Assert.That(reason, Does.Contain("triangles"));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ArchitectureImporterScriptHasStableGuid()
        {
            const string path = "Assets/EnglishStrike/Editor/WuhanHuanghelouModelPass.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("8476eadee6124fcc8b8adcc1dcb160f3"));
        }
    }
}
