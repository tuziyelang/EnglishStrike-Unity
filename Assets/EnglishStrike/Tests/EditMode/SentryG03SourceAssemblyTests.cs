using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    /// <summary>
    /// Checks actual binary Git asset parts in the Unity editor, not a concept
    /// image or a hardcoded triangle count with no source behind it.
    /// These are EditMode test DEFINITIONS; they do not run automatically.
    /// </summary>
    public sealed class SentryG03SourceAssemblyTests
    {
        [Test]
        public void GitPartsReassembleWithExactCompressedAndRawHashes()
        {
            byte[] compressed = SentryG03SourceAssembly.ReadVerifiedParts();
            Assert.That(compressed.Length, Is.EqualTo(715679));
            Assert.That(SentryG03SourceAssembly.Sha256(compressed),
                Is.EqualTo(SentryG03SourceAssembly.CompressedSha256));
            byte[] raw;
            using (var input = new MemoryStream(compressed))
            using (var gz = new GZipStream(input, CompressionMode.Decompress))
            using (var result = new MemoryStream())
            {
                gz.CopyTo(result);
                raw = result.ToArray();
            }
            Assert.That(raw.Length, Is.EqualTo(SentryG03SourceAssembly.RawBytes));
            Assert.That(SentryG03SourceAssembly.Sha256(raw),
                Is.EqualTo(SentryG03SourceAssembly.SourceSha256));

            string batched = SentryG03SourceAssembly.BatchByMaterial(
                Encoding.UTF8.GetString(raw), out int faces, out int groups);
            Assert.That(faces, Is.EqualTo(SentryG03SourceAssembly.RawFaces));
            Assert.That(groups, Is.GreaterThanOrEqualTo(8));
            Assert.That(groups, Is.LessThanOrEqualTo(24));
            Assert.That(batched, Does.Contain("mtllib ES_Sentry_G03.mtl"));
            Assert.That(batched, Does.Contain("usemtl 01_G03_SoftIvoryPaint"));
        }

        [Test]
        public void MaterialBatchKeepsFaceIndicesAndCombinesRepeatedAssignments()
        {
            const string source =
                "mtllib source.mtl\n" +
                "v 0 0 0\nv 1 0 0\nv 0 1 0\n" +
                "vn 0 0 1\n" +
                "o Front\nusemtl Metallic\nf 1//1 2//1 3//1\n" +
                "o Other\nusemtl Metallic\nf 1//1 3//1 2//1\n" +
                "o Trim\nusemtl Ceramic\nf 1//1 2//1 3//1\n";
            var output = SentryG03SourceAssembly.BatchByMaterial(
                source, out int faces, out int groups);
            Assert.That(faces, Is.EqualTo(3));
            Assert.That(groups, Is.EqualTo(2));
            Assert.That(output, Does.Contain("f 1//1 2//1 3//1"));
            Assert.That(output, Does.Contain("f 1//1 3//1 2//1"));
            Assert.That(output, Does.Contain("vn 0 0 1"));
        }

        [Test]
        public void RejectedMalformedFaceDoesNotCreateGeneratedAssets()
        {
            const string source =
                "v 0 0 0\nv 1 0 0\nv 0 1 0\n" +
                "usemtl Test\nf 1 2 3 4\n";
            Assert.Throws<InvalidDataException>(() =>
                SentryG03SourceAssembly.BatchByMaterial(
                    source, out int ignoredFaces, out int ignoredGroups));
        }
    }
}
