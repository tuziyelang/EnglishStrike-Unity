using NUnit.Framework;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    /// <summary>
    /// Must remain offline. Source checks do not download, import or mutate
    /// the first-person Weapon component.
    /// </summary>
    public sealed class LicensedLaserRifleSourceStageTests
    {
        [Test]
        public void LicenseAndPinnedSourceAreDocumented()
        {
            Assert.That(LicensedLaserRifleSourceStage.ProviderPage,
                Does.StartWith("https://sotudios.com/Assets/FPS-WeaponsPack/"));
            Assert.That(LicensedLaserRifleSourceStage.LicenseUrl,
                Does.Contain("/by/4.0/"));
            Assert.That(LicensedLaserRifleSourceStage.OriginalPackSha256.Length, Is.EqualTo(64));
            Assert.That(LicensedLaserRifleSourceStage.LaserGlbSha256.Length, Is.EqualTo(64));
            Assert.That(LicensedLaserRifleSourceStage.GeneratedGlb,
                Does.EndWith("Sotudios_Laser_Rifle_CC_BY_4.glb"));
        }

        [Test]
        public void ImportIsOnlyAnExplicitEditorMenuEntry()
        {
            Assert.That(typeof(LicensedLaserRifleSourceStage)
                .GetMethod("StageMenu"), Is.Not.Null);
            Assert.That(typeof(LicensedLaserRifleSourceStage)
                .GetMethod("StageSource"), Is.Not.Null);
            Assert.That(typeof(LicensedLaserRifleSourceStage)
                .GetMethod("Start"), Is.Null);
            Assert.That(typeof(LicensedLaserRifleSourceStage)
                .GetMethod("Build"), Is.Null);
        }
    }
}
