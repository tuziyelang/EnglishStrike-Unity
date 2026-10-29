using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanCombatSilhouetteTests
    {
        [Test]
        public void BevelledArmorScriptImportsAtStableGuid()
        {
            const string path = "Assets/EnglishStrike/Editor/WuhanCombatSilhouettePass.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("a5512fa11dba4dadb6f11158f8a6a3c1"));
            Assert.That(AssetDatabase.LoadAssetAtPath<MonoScript>(path), Is.Not.Null);
        }

        [Test]
        public void HardSurfaceArmorUsesChamfersAndOutwardFacets()
        {
            var mesh = EnglishStrike.Editor.WuhanCombatSilhouettePass.BeveledBlock(
                new Vector3(.57f, .42f, .24f), .04f);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(48));
                Assert.That(mesh.triangles.Length, Is.EqualTo(84));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(.57f).Within(.0001f));
                Assert.That(mesh.bounds.size.z, Is.EqualTo(.24f).Within(.0001f));
                var tris = mesh.triangles;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = mesh.vertices[tris[i]], b = mesh.vertices[tris[i + 1]],
                        c = mesh.vertices[tris[i + 2]];
                    Vector3 actual = Vector3.Cross(b - a, c - a).normalized;
                    Vector3 authored = mesh.normals[tris[i]];
                    Assert.That(Vector3.Dot(actual, authored), Is.GreaterThan(.99f),
                        "Winding must match the face's authored normal, triangle " + (i / 3));
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void InvalidArmorDimensionsAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                EnglishStrike.Editor.WuhanCombatSilhouettePass.BeveledBlock(
                    new Vector3(0, .42f, .25f), .03f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                EnglishStrike.Editor.WuhanCombatSilhouettePass.BeveledBlock(
                    new Vector3(.5f, -.1f, .25f), .03f));
        }
    }
}
