using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    /// <summary>Validates real OBJ files, not only procedural art scripts.</summary>
    public sealed class DroneAndXR24ModelImportTests
    {
        const string Root = "Assets/EnglishStrike/ArtSource/Combat/";

        [TestCase("ES_Drone_A1", "56160e5ab87f4ee89f028b8c4abb5cf0", 2200)]
        [TestCase("ES_XR24_A1", "56160e5ab87f4ee89f028b8c4abb5cf1", 900)]
        public void SourceMeshIsImportableAndKeepsOriginalGameplayColliders(
            string name, string guid, int minimumTriangles)
        {
            string path = Root + name + ".obj";
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, "OBJ must import to a real model hierarchy.");
            int triangles = 0;
            int meshes = 0;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                meshes++;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    triangles += (int)(mesh.GetIndexCount(s) / 3);
                foreach (var vertex in mesh.vertices)
                {
                    Assert.That(float.IsNaN(vertex.x) || float.IsNaN(vertex.y) || float.IsNaN(vertex.z),
                        Is.False, name + " has NaN vertices.");
                    Assert.That(float.IsInfinity(vertex.x) || float.IsInfinity(vertex.y) ||
                        float.IsInfinity(vertex.z), Is.False);
                }
            }
            Assert.That(meshes, Is.GreaterThan(0));
            Assert.That(triangles, Is.GreaterThanOrEqualTo(minimumTriangles));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero,
                "Replacement meshes are art only; they cannot redefine bullet hits.");
        }

        [Test]
        public void CombatArtReferencesBothSourceFilesAndFallbackPaths()
        {
            Assert.That(EnglishStrike.Editor.WuhanCombatSilhouettePass.ImportedDroneAsset,
                Is.EqualTo(Root + "ES_Drone_A1.obj"));
            Assert.That(EnglishStrike.Editor.WuhanCombatSilhouettePass.ImportedXR24Asset,
                Is.EqualTo(Root + "ES_XR24_A1.obj"));
            Assert.That(typeof(EnglishStrike.Editor.WuhanCombatSilhouettePass)
                .GetMethod("RestoreImportedVisuals"), Is.Not.Null);
        }
    }
}
