using System;
using NUnit.Framework;
using UnityEngine;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    /// <summary>
    /// Offline source/mask tests: must never download the 180MB pack or create
    /// a scene automatically from an EditMode test.
    /// </summary>
    public sealed class MaulPbrArtImporterTests
    {
        [Test]
        public void LicenseAndSourceHaveFixedNonBlankProvenance()
        {
            Assert.That(MaulPbrArtImporter.ProviderUrl,
                Does.StartWith("https://sotudios.com/Assets/Humanoid-RobotPack/"));
            Assert.That(MaulPbrArtImporter.LicenseUrl,
                Does.Contain("/by/4.0/"));
            Assert.That(MaulPbrArtImporter.ArchiveSha256.Length, Is.EqualTo(64));
            Assert.That(MaulPbrArtImporter.NestedObjZipSha256.Length, Is.EqualTo(64));
            Assert.That(MaulPbrArtImporter.ObjSha256.Length, Is.EqualTo(64));
            Assert.That(MaulPbrArtImporter.PrefabPath,
                Does.EndWith("ES_Maul_PBR_Experimental.prefab"));
        }

        [Test]
        public void UrpMaskStoresMetallicInRedAndInvertsRoughnessToAlpha()
        {
            var metal = new Color32[] {
                new Color32(255,0,0,255), new Color32(128,0,0,255),
                new Color32(0,0,0,255)
            };
            var rough = new Color32[] {
                new Color32(0,0,0,255), new Color32(150,0,0,255),
                new Color32(255,0,0,255)
            };
            var mask = MaulPbrArtImporter.PackMetalSmoothness(metal, rough);
            Assert.That(mask.Length, Is.EqualTo(3));
            Assert.That(mask[0].r, Is.EqualTo(255));
            Assert.That(mask[0].a, Is.EqualTo(255));
            Assert.That(mask[1].r, Is.EqualTo(128));
            Assert.That(mask[1].a, Is.EqualTo(105));
            Assert.That(mask[2].r, Is.EqualTo(0));
            Assert.That(mask[2].a, Is.EqualTo(0));
            Assert.That(mask[2].b, Is.EqualTo(255));
        }

        [Test]
        public void MaskGenerationRejectsNonMatchingBuffers()
        {
            Assert.Throws<ArgumentException>(() =>
                MaulPbrArtImporter.PackMetalSmoothness(
                    new[] { new Color32(0, 0, 0, 255) },
                    new Color32[0]));
        }

        [Test]
        public void ExperimentalPreviewIsOptIn()
        {
            Assert.That(MaulPbrVisualPreview.ImportedNodeName,
                Is.EqualTo("ES_Maul_PBR_Experimental"));
            Assert.That(typeof(MaulPbrVisualPreview).GetMethod("Preview"), Is.Not.Null);
            Assert.That(typeof(MaulPbrVisualPreview).GetMethod("Restore"), Is.Not.Null);
        }
    }
}
