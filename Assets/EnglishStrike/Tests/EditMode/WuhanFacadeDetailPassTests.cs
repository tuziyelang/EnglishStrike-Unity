using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanFacadeDetailPassTests
    {
        [Test]
        public void FacadeGeneratorEditorScriptImportsAtStableGuid()
        {
            const string source = "Assets/EnglishStrike/Editor/WuhanFacadeDetailPass.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(source),
                Is.EqualTo("71b163ac54ae4c5c8915326c935fdcf8"));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(source);
            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(),
                Is.EqualTo(typeof(EnglishStrike.Editor.WuhanFacadeDetailPass)));
        }

        [Test]
        public void FacadeGeneratorExposesVisualRootBuildOnly()
        {
            var method = typeof(EnglishStrike.Editor.WuhanFacadeDetailPass).GetMethod("Build");
            Assert.That(method, Is.Not.Null);
            Assert.That(method.GetParameters().Length, Is.EqualTo(1));
            Assert.That(method.GetParameters()[0].ParameterType, Is.EqualTo(typeof(Transform)));
        }

        [Test]
        public void BatchedFacadeTrimDoesNotNeedColliderOrSeparateTransformsPerDetail()
        {
            var meshBuilder = new EnglishStrike.Editor.WuhanStreetPolish.BoxMeshBatch();
            for (int i = 0; i < 12; i++)
                meshBuilder.AddBox(new Vector3(0, 2 + i * .09f, -1), new Vector3(.06f, .03f, .80f), Quaternion.identity);
            var mesh = meshBuilder.Finish();
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(12 * 24));
                Assert.That(mesh.triangles.Length, Is.EqualTo(12 * 36));
                foreach (var index in mesh.triangles)
                    Assert.That(index, Is.InRange(0, mesh.vertexCount - 1));
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
