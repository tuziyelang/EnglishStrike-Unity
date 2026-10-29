using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanRoofSilhouetteTests
    {
        [Test]
        public void RoofSilhouetteScriptImportsWithStableGuid()
        {
            const string path = "Assets/EnglishStrike/Editor/WuhanRoofSilhouettePass.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("237f05572a174e6c80ca3d10599f38b6"));
            Assert.That(AssetDatabase.LoadAssetAtPath<MonoScript>(path), Is.Not.Null);
        }

        [Test]
        public void CurvedTileRibsAreOneMeshPerLevelWithValidUpwardTriangles()
        {
            var mesh = EnglishStrike.Editor.WuhanRoofSilhouettePass.BuildTileRibs(14.05f, 16.65f);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(4 * 17 * 19 * 3));
                Assert.That(mesh.triangles.Length, Is.EqualTo(4 * 17 * 18 * 12));
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(30f));
                Assert.That(mesh.bounds.size.z, Is.GreaterThan(30f));
                foreach (var index in mesh.triangles)
                    Assert.That(index, Is.InRange(0, mesh.vertexCount - 1));
                // Every tile rib is raised above its corresponding lofted roof
                // sample; never create answer-collision or physics volumes.
                var reference = EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(
                    14.05f, 16.65f, 0, .5f, .5f);
                var offset = EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(
                    14.05f, 16.65f, 0, .5f, .5f, .1f);
                Assert.That(offset.y - reference.y, Is.EqualTo(.1f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void FourHipRidgesShareACompactMeshAndStayWithinBoundaries()
        {
            var mesh = EnglishStrike.Editor.WuhanRoofSilhouettePass.BuildHipRidges(14.05f, 16.65f);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(4 * 25 * 7));
                Assert.That(mesh.triangles.Length, Is.EqualTo(4 * 24 * 6 * 6));
                Assert.That(mesh.bounds.size.y, Is.GreaterThan(2f));
                Assert.That(mesh.bounds.size.x, Is.LessThan(35f));
                foreach (var index in mesh.triangles)
                    Assert.That(index, Is.InRange(0, mesh.vertexCount - 1));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void RoofPointClampsCurveAndRejectsInvalidTierDimensions()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(8f, 7f, 0, .5f, .3f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(14f, 16f, 5, .5f, .3f));
            var edgeMid = EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(
                14.05f, 16.65f, 0, .5f, 1f);
            var edgeCorner = EnglishStrike.Editor.WuhanRoofSilhouettePass.RoofPoint(
                14.05f, 16.65f, 0, 0f, 1f);
            Assert.That(edgeCorner.y, Is.GreaterThan(edgeMid.y + 1.5f));
        }
    }
}
