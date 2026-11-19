using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class SentryA1ModelImportTests
    {
        [Test]
        public void SourceObjImportsAsRealMeshAndHasNoGameplayCollider()
        {
            const string path = "Assets/EnglishStrike/ArtSource/Combat/ES_Sentry_A1.obj";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("56160e5ab87f4ee89f028b8c4abb5ce1"));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(model, Is.Not.Null, "Git-tracked OBJ must import as a Unity mesh prefab.");
            int triangleCount = 0, submeshes = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                submeshes++;
                for (int m = 0; m < filter.sharedMesh.subMeshCount; m++)
                    triangleCount += (int)(filter.sharedMesh.GetIndexCount(m) / 3);
                foreach (var p in filter.sharedMesh.vertices)
                {
                    Assert.That(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), Is.False);
                    Assert.That(float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z), Is.False);
                }
            }
            Assert.That(submeshes, Is.GreaterThan(0));
            Assert.That(triangleCount, Is.GreaterThanOrEqualTo(2000));
            Assert.That(model.GetComponentsInChildren<Collider>(true).Length, Is.Zero,
                "Only the original EnemyBrain/ProjectBuilder hitboxes are authoritative.");
        }
    }
}
