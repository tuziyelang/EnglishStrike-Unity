using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    public sealed class WuhanShopfrontRev6NativeImporterTests
    {
        [Test]
        public void RealNativeSourceHasVerifiedZipAndExpectedGeometry()
        {
            byte[] bytes = WuhanShopfrontRev6NativeImporter.ReadVerifiedArchive();
            Assert.That(bytes.Length, Is.EqualTo(WuhanShopfrontRev6NativeImporter.ArchiveBytes));
            using (var sha = SHA256.Create())
                Assert.That(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(),
                    Is.EqualTo(WuhanShopfrontRev6NativeImporter.ArchiveSha256));
            using (var input = new MemoryStream(bytes, false))
            using (var zip = new ZipArchive(input, ZipArchiveMode.Read, false))
            {
                Assert.That(zip.Entries.Count, Is.EqualTo(16));
                var manifest = WuhanShopfrontRev6NativeImporter.ParseManifest(
                    new StreamReader(zip.GetEntry("ES_Wuhan_Shopfront.manifest.json").Open(), Encoding.UTF8).ReadToEnd());
                Assert.That(manifest.materials.Length, Is.EqualTo(16));
                Assert.That(manifest.meshCounts.faces, Is.EqualTo(13794));
                Assert.That(manifest.meshCounts.meshes, Is.EqualTo(25));
                string obj = new StreamReader(zip.GetEntry("ES_Wuhan_Shopfront.obj").Open()).ReadToEnd();
                Assert.That(obj.Split('\n').Count(x => x.StartsWith("f ")),
                    Is.EqualTo(WuhanShopfrontRev6NativeImporter.ExpectedTriangles));
                Assert.That(obj.Split('\n').Count(x => x.StartsWith("vt ")), Is.GreaterThan(25000));
                Assert.That(obj, Does.Contain("usemtl MAT_Aged_Wood"));
            }
        }

        [Test]
        public void CandidateIsIsolatedFromRuntimeAndMainScene()
        {
            Assert.That(WuhanShopfrontRev6NativeImporter.GeneratedPrefab,
                Does.EndWith("_Experimental.prefab"));
            Assert.That(WuhanShopfrontRev6NativeImporter.GeneratedFolder,
                Does.Contain("Generated/WuhanShopfrontRev6Native"));
        }
    }
}
