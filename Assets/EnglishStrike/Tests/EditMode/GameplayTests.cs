using System;
using System.IO;
using NUnit.Framework;

namespace EnglishStrike.Tests
{
    public sealed class GameplayTests
    {
        string directory;
        [SetUp] public void Setup() { directory = Path.Combine(Path.GetTempPath(), "EnglishStrikeTests-" + Guid.NewGuid()); Directory.CreateDirectory(directory); }
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        [Test] public void ShotConsumesExactlyOneRound()
        { var ammo = new AmmoState(24, 24, 40); Assert.That(ammo.Fire(), Is.True); Assert.That(ammo.Magazine, Is.EqualTo(23)); Assert.That(ammo.Reserve, Is.EqualTo(40)); }
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(false, false, true)]
        [TestCase(false, true, false)]
        public void FocusChangesPauseOnlyDesktop(bool mobile, bool focus, bool expected)
        { Assert.That(GameSession.ShouldPauseForFocusChange(mobile, focus), Is.EqualTo(expected)); }
        [Test] public void EmptyMagazineCannotFireOrBecomeNegative()
        { var ammo = new AmmoState(24, 0, 0); for (int i = 0; i < 20; i++) Assert.That(ammo.Fire(), Is.False); Assert.That(ammo.Magazine, Is.Zero); }
        [Test] public void PartialReloadConservesTotalAmmo()
        { var ammo = new AmmoState(24, 7, 5); Assert.That(ammo.BeginReload(), Is.True); Assert.That(ammo.Fire(), Is.False); Assert.That(ammo.CompleteReload(), Is.EqualTo(5)); Assert.That(ammo.Magazine, Is.EqualTo(12)); Assert.That(ammo.Reserve, Is.Zero); }
        [Test] public void ReloadCannotDuplicateOrCompleteTwice()
        { var ammo = new AmmoState(24, 4, 40); ammo.BeginReload(); Assert.That(ammo.BeginReload(), Is.False); ammo.CompleteReload(); ammo.CompleteReload(); Assert.That(ammo.Magazine + ammo.Reserve, Is.EqualTo(44)); }
        [Test] public void CancelledReloadTransfersNothing()
        { var ammo = new AmmoState(24, 4, 40); ammo.BeginReload(); ammo.CancelReload(); Assert.That(ammo.CompleteReload(), Is.Zero); Assert.That(ammo.Magazine, Is.EqualTo(4)); }
        [Test] public void FullMagazineAndNoReserveRejectReload()
        { Assert.That(new AmmoState(24, 24, 40).BeginReload(), Is.False); Assert.That(new AmmoState(24, 4, 0).BeginReload(), Is.False); }
        [Test] public void SaveRoundTripPreservesProgressSettingsAndWrongAnswers()
        {
            var repository = new SaveRepository(directory);
            var data = new SaveData { experience = 75, magazine = 3, reserve = 51, x = 2, z = 3 };
            data.settings.sensitivity = .2f; data.settings.effectsVolume = .25f;
            data.defeated.Add("drone-01");
            data.english.Add(new WordProgress { id = "greeting-01", incorrect = 2, lastWrongAnswer = "Goodbye" });
            Assert.That(repository.Write(data), Is.True);
            var restored = new SaveRepository(directory).Load();
            Assert.That(restored.experience, Is.EqualTo(75)); Assert.That(restored.magazine, Is.EqualTo(3));
            Assert.That(restored.defeated, Contains.Item("drone-01"));
            Assert.That(restored.english[0].lastWrongAnswer, Is.EqualTo("Goodbye"));
            Assert.That(restored.settings.sensitivity, Is.EqualTo(.2f));
        }
        [Test] public void TruncatedPrimaryRecoversPreviousGoodSave()
        {
            var repository = new SaveRepository(directory);
            repository.Write(new SaveData { experience = 25 }); repository.Write(new SaveData { experience = 50 });
            File.WriteAllText(repository.Path, "{broken");
            Assert.That(new SaveRepository(directory).Load().experience, Is.EqualTo(25));
        }
        [Test] public void CorruptPrimaryDoesNotDestroyBackupOnNextWrite()
        {
            var repository = new SaveRepository(directory);
            repository.Write(new SaveData { experience = 25 }); repository.Write(new SaveData { experience = 50 });
            File.WriteAllText(repository.Path, "broken");
            repository.Write(new SaveData { experience = 75 }); File.WriteAllText(repository.Path, "broken-again");
            Assert.That(new SaveRepository(directory).Load().experience, Is.EqualTo(25));
        }
        [Test] public void InvalidSettingsAndAmmoAreClamped()
        {
            var data = new SaveData { magazine = -2, reserve = -4, x = float.NaN };
            data.settings.quality = 100; data.settings.sensitivity = float.NaN; data.settings.targetFps = 144;
            data.Validate(); Assert.That(data.magazine, Is.Zero); Assert.That(data.reserve, Is.Zero);
            Assert.That(data.x, Is.Zero); Assert.That(data.settings.quality, Is.EqualTo(2));
            Assert.That(data.settings.targetFps, Is.EqualTo(30)); Assert.That(data.settings.sensitivity, Is.EqualTo(.13f));
        }
    }
}
