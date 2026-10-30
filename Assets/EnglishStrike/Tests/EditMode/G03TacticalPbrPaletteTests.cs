using NUnit.Framework;
using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    public sealed class G03TacticalPbrPaletteTests
    {
        [Test]
        public void ActualBlenderMicroNormalPngIsPresentAndUnmodified()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            byte[] data = File.ReadAllBytes(Path.Combine(root,
                G03TacticalPbrPalette.PortableNormalPath.Replace('/', Path.DirectorySeparatorChar)));
            Assert.That(data.Length, Is.EqualTo(103807));
            Assert.That(data[0], Is.EqualTo(137));
            Assert.That(data[1], Is.EqualTo(80));
            Assert.That(data[2], Is.EqualTo(78));
            Assert.That(data[3], Is.EqualTo(71));
            using (var sha = SHA256.Create())
                Assert.That(BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant(),
                    Is.EqualTo(G03TacticalPbrPalette.PortableNormalSha256));
        }

        [Test]
        public void ExperimentalNormalIsOnlyUsedWhenMeshHasMeaningfulUv()
        {
            var mesh = new Mesh();
            try
            {
                mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
                mesh.triangles = new[] { 0, 1, 2 };
                Assert.That(SentryG03VisualPreview.HasUsableUv(mesh), Is.False);
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up };
                Assert.That(SentryG03VisualPreview.HasUsableUv(mesh), Is.True);
                mesh.uv = new[] { Vector2.zero, Vector2.zero, Vector2.zero };
                Assert.That(SentryG03VisualPreview.HasUsableUv(mesh), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void TacticalGunmetalMatchesRealBlenderRevision10()
        {
            Assert.That(G03TacticalPbrPalette.MaterialCount, Is.EqualTo(9));
            Assert.That(G03TacticalPbrPalette.TryGetSpec(
                "G03_MAT_06_G03_Gunmetal", out string name,
                out Color color, out float metal, out float smooth), Is.True);
            Assert.That(name, Is.EqualTo("06_G03_Gunmetal"));
            Assert.That(color.r, Is.EqualTo(.058f).Within(.00001f));
            Assert.That(color.g, Is.EqualTo(.075f).Within(.00001f));
            Assert.That(metal, Is.EqualTo(.82f).Within(.00001f));
            Assert.That(smooth, Is.EqualTo(.62f).Within(.00001f));
        }

        [Test]
        public void RoughnessIsInvertedForUrpSmoothness()
        {
            Assert.That(G03TacticalPbrPalette.TryGetSpec(
                "07_G03_ServiceOrange", out _, out _, out float metal,
                out float smooth), Is.True);
            Assert.That(metal, Is.EqualTo(.58f).Within(.00001f));
            Assert.That(smooth, Is.EqualTo(.63f).Within(.00001f));
        }

        [Test]
        public void UnknownOrEmissiveSourceKeepsExistingMaterialFallback()
        {
            Assert.That(G03TacticalPbrPalette.TryGetSpec(
                "09_G03_CoreEmission", out _, out _, out _, out _), Is.False);
            Assert.That(G03TacticalPbrPalette.TryGetSpec(
                "GenericDefault", out _, out _, out _, out _), Is.False);
        }
    }
}
