using NUnit.Framework;
using UnityEngine;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    public sealed class G03TacticalPbrPaletteTests
    {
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
