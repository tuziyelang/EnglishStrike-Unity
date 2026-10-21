using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EnglishStrike.WuhanArtReview.Tests
{
    public sealed class RoofBayV7ReviewTests
    {
        static string Data => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Docs/ArtDirection/WuhanSouthGate/UnityReview/RoofBayV7/Data");

        [TestCase(0, 31720)]
        [TestCase(1, 11476)]
        [TestCase(2, 6372)]
        public void ActualPayloadCreatesMeshesAndFiniteTangents(int lod, int expected)
        {
            RoofBayV7ReviewBuilder.MeshPayload p;
            using (var stream = File.OpenRead(Path.Combine(Data, "LOD" + lod + ".mesh.json.gz")))
            using (var zip = new GZipStream(stream, CompressionMode.Decompress))
            using (var text = new StreamReader(zip))
                p = JsonUtility.FromJson<RoofBayV7ReviewBuilder.MeshPayload>(text.ReadToEnd());
            RoofBayV7ReviewBuilder.ValidatePayload(p,
                new RoofBayV7ReviewBuilder.LodEntry { triangles = expected, meshCount = 6 }, lod, 6);
            int triangles = 0;
            foreach (var entry in p.meshes)
            {
                var mesh = RoofBayV7ReviewBuilder.CreateMesh(entry);
                try
                {
                    Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount));
                    Assert.That(mesh.tangents.All(t => t.sqrMagnitude > 0.5f), Is.True);
                    Assert.That(mesh.normals.All(n => Mathf.Abs(n.magnitude - 1) < 0.001f), Is.True);
                    Assert.That(mesh.bounds.size.sqrMagnitude, Is.GreaterThan(0));
                    triangles += mesh.triangles.Length / 3;
                }
                finally { Object.DestroyImmediate(mesh); }
            }
            Assert.That(triangles, Is.EqualTo(expected));
        }

        [Test]
        public void ActualManifestIsValid()
        {
            var m = JsonUtility.FromJson<RoofBayV7ReviewBuilder.Manifest>(File.ReadAllText(Path.Combine(Data, "manifest.json")));
            Assert.DoesNotThrow(() => RoofBayV7ReviewBuilder.ValidateManifest(m));
            m.files[0].path = "../outside.png";
            Assert.Throws<InvalidDataException>(() => RoofBayV7ReviewBuilder.ValidateManifest(m));
        }

        [Test]
        public void InvalidIndicesAreRejectedBeforeMeshCreation()
        {
            var p = new RoofBayV7ReviewBuilder.MeshPayload
            {
                schema = 1, lod = 0,
                meshes = new[] { new RoofBayV7ReviewBuilder.MeshEntry {
                    name = "bad", material = 0, positions = new float[9], normals = new float[9],
                    uv = new float[6], triangles = new[] { 0, 1, 3 } } }
            };
            Assert.Throws<InvalidDataException>(() => RoofBayV7ReviewBuilder.ValidatePayload(p,
                new RoofBayV7ReviewBuilder.LodEntry { triangles = 1, meshCount = 1 }, 0, 1));
        }
    }
}
