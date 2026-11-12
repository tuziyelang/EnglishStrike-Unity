#if UNITY_INCLUDE_TESTS
using System;
using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Editor.Tests
{
    // EditMode regression coverage for URP Lit's metallic(R)/smoothness(A) packing.
    // Does not download the third-party robot or require a GPU.
    public sealed class MaulPbrMaskTests
    {
        [Test]
        public void PacksMetallicRedAndInvertedRoughnessRed()
        {
            var metallic = new[] {
                new Color32(0, 10, 20, 30),
                new Color32(127, 10, 20, 30),
                new Color32(255, 10, 20, 30)
            };
            var roughness = new[] {
                new Color32(0, 99, 99, 99),
                new Color32(64, 99, 99, 99),
                new Color32(255, 99, 99, 99)
            };
            var result = MaulPbrArtImporter.PackMetalSmoothness(metallic, roughness);
            Assert.AreEqual(3, result.Length);
            Assert.AreEqual(0, result[0].r);
            Assert.AreEqual(255, result[0].a);
            Assert.AreEqual(127, result[1].r);
            Assert.AreEqual(191, result[1].a);
            Assert.AreEqual(255, result[2].r);
            Assert.AreEqual(0, result[2].a);
            foreach (var pixel in result)
            {
                Assert.AreEqual(255, pixel.g);
                Assert.AreEqual(255, pixel.b);
            }
        }

        [Test]
        public void RejectsNullAndMismatchedBuffers()
        {
            var one = new[] { new Color32(1, 2, 3, 4) };
            Assert.Throws<ArgumentException>(() => MaulPbrArtImporter.PackMetalSmoothness(null, one));
            Assert.Throws<ArgumentException>(() => MaulPbrArtImporter.PackMetalSmoothness(one, null));
            Assert.Throws<ArgumentException>(() => MaulPbrArtImporter.PackMetalSmoothness(one, new Color32[0]));
        }

        [Test]
        public void EmptyMatchingBuffersAreSupported()
        {
            Assert.AreEqual(0, MaulPbrArtImporter.PackMetalSmoothness(
                new Color32[0], new Color32[0]).Length);
        }
    }
}
#endif
