using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    public sealed class LaserNativeArtImporterTests
    {
        [Test]
        public void BinaryGitSourcePartsContainOneCompleteLicensedNativePbrBundle()
        {
            byte[] data = LaserNativeArtImporter.ReadVerifiedArchive();
            Assert.That(data.Length, Is.EqualTo(LaserNativeArtImporter.BundleBytes));
            using (var sha = SHA256.Create())
            {
                var digest = BitConverter.ToString(sha.ComputeHash(data))
                    .Replace("-", "").ToLowerInvariant();
                Assert.That(digest, Is.EqualTo(LaserNativeArtImporter.BundleSha256));
            }
            using (var input = new MemoryStream(data, false))
            using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
            {
                Assert.That(zip.Entries.Count, Is.EqualTo(5));
                Assert.That(zip.GetEntry("ES_Laser_Rifle.obj"), Is.Not.Null);
                Assert.That(zip.GetEntry("ES_Laser_BaseColor.jpg"), Is.Not.Null);
                Assert.That(zip.GetEntry("ES_Laser_MetallicSmoothness.png"), Is.Not.Null);
                Assert.That(zip.GetEntry("ES_Laser_Rifle.mtl"), Is.Not.Null);
                Assert.That(zip.GetEntry("LICENSE_CC_BY_4.0.txt"), Is.Not.Null);
                var obj = zip.GetEntry("ES_Laser_Rifle.obj");
                using (var contents = new StreamReader(obj.Open()))
                {
                    string source = contents.ReadToEnd();
                    Assert.That(source.Split('\n').Count(x => x.StartsWith("f ")),
                        Is.EqualTo(LaserNativeArtImporter.Faces));
                    Assert.That(source.Split('\n').Count(x => x.StartsWith("vt ")),
                        Is.GreaterThan(6000));
                    Assert.That(source, Does.Contain("usemtl Laser_PBR_URP"));
                }
            }
        }

        [Test]
        public void RendererStateRoundTripPreservesPreviouslyHiddenMeshes()
        {
            var root = new GameObject("LaserTestRoot");
            var a = new GameObject("Visible").AddComponent<MeshRenderer>();
            var b = new GameObject("Hidden").AddComponent<MeshRenderer>();
            a.transform.SetParent(root.transform, false);
            b.transform.SetParent(root.transform, false);
            a.enabled = true;
            b.enabled = false;
            var state = root.AddComponent<ExperimentalVisualRestoreState>();
            try
            {
                state.Capture(new Renderer[] { a, b });
                state.HideCaptured();
                Assert.That(a.enabled, Is.False);
                Assert.That(b.enabled, Is.False);
                state.Restore();
                Assert.That(a.enabled, Is.True);
                Assert.That(b.enabled, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void ExperimentalGunPreviewIsNeverAnAutomaticGameBuild()
        {
            Assert.That(LaserNativeArtImporter.GeneratedPrefab,
                Does.EndWith("ES_Laser_Rifle_PBR_Experimental.prefab"));
            Assert.That(LaserNativeVisualPreview.PreviewObjectName,
                Is.EqualTo("ES_Laser_Native_PBR_Experimental"));
            Assert.That(typeof(LaserNativeVisualPreview).GetMethod("Preview"), Is.Not.Null);
            Assert.That(typeof(LaserNativeVisualPreview).GetMethod("Restore"), Is.Not.Null);
        }
    }
}
