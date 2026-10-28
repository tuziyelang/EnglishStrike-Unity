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
                var imported = new GameObject(
                    EnglishStrike.Editor.WuhanHuanghelouModelPass.ImportedObject);
                imported.transform.SetParent(tower.transform, false);
                Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.Restore(tower.transform),
                    Is.EqualTo(1));
                Assert.That(oldMesh.enabled, Is.True);
                Assert.That(tower.transform.Find(
                    EnglishStrike.Editor.WuhanHuanghelouModelPass.ImportedObject), Is.Null);
                Assert.That(EnglishStrike.Editor.WuhanHuanghelouModelPass.Restore(tower.transform),
                    Is.Zero);
            }
            finally { Object.DestroyImmediate(visual); }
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
