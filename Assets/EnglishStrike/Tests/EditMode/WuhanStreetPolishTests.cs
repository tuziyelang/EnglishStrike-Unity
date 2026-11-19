using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanStreetPolishTests
    {
        [Test]
        public void SmoothSnakeHillMeshHasUpwardNormalsAndValidIndices()
        {
            var mesh = EnglishStrike.Editor.WuhanStreetPolish.BuildHillMesh(12, 9);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(13 * 10));
                Assert.That(mesh.triangles.Length, Is.EqualTo(12 * 9 * 6));
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(90f));
                Assert.That(mesh.bounds.size.z, Is.GreaterThan(35f));
                foreach (var normal in mesh.normals)
                    Assert.That(normal.y, Is.GreaterThan(0f), "Hillside should not face downward.");
                foreach (var triangle in mesh.triangles)
                    Assert.That(triangle, Is.InRange(0, mesh.vertexCount - 1));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void BatchedRoofDetailsHaveSixOutwardOrientedFaces()
        {
            var batch = new EnglishStrike.Editor.WuhanStreetPolish.BoxMeshBatch();
            batch.AddBox(Vector3.zero, new Vector3(1.5f, .5f, 2f), Quaternion.Euler(0, 25, 0));
            var mesh = batch.Finish();
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(24));
                Assert.That(mesh.triangles.Length, Is.EqualTo(36));
                for (int face = 0; face < 6; face++)
                {
                    int start = face * 6;
                    var triangles = mesh.triangles;
                    Vector3 a = mesh.vertices[triangles[start]];
                    Vector3 b = mesh.vertices[triangles[start + 1]];
                    Vector3 c = mesh.vertices[triangles[start + 2]];
                    Vector3 windingNormal = Vector3.Cross(b - a, c - a).normalized;
                    Vector3 suppliedNormal = mesh.normals[face * 4];
                    Assert.That(Vector3.Dot(windingNormal, suppliedNormal),
                        Is.GreaterThan(.99f), "Face " + face + " winding must match its normal.");
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void StreetPolishScriptHasStableGuid()
        {
            const string path = "Assets/EnglishStrike/Editor/WuhanStreetPolish.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("7a64b3ce511a48e290b0798d60191f4e"));
            Assert.That(AssetDatabase.LoadAssetAtPath<MonoScript>(path), Is.Not.Null);
        }

        [Test]
        public void LegacyVisualToggleDoesNotModifyOrDestroyCollision()
        {
            // Isolate a temporary faux graybox in the test runner scene.
            // Only renderer.enabled should change; no Player/scene loading.
            var previous = GameObject.Find("GRAYBOX_A_NotFinalArt");
            if (previous) Assert.Ignore("Standalone mock needs no existing generated CombatLab graybox.");
            var root = new GameObject("GRAYBOX_A_NotFinalArt");
            var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.name = "CeilingBeam_Simulation";
            barrier.transform.SetParent(root.transform);
            var collider = barrier.GetComponent<Collider>();
            var renderer = barrier.GetComponent<MeshRenderer>();
            try
            {
                int count = EnglishStrike.Editor.WuhanStreetVisualPass.SetLegacyVisualsVisible(false);
                Assert.That(count, Is.GreaterThanOrEqualTo(1));
                Assert.That(renderer.enabled, Is.False);
                Assert.That(collider, Is.Not.Null);
                Assert.That(collider.enabled, Is.True);
                EnglishStrike.Editor.WuhanStreetVisualPass.SetLegacyVisualsVisible(true);
                Assert.That(renderer.enabled, Is.True);
                Assert.That(collider.enabled, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
