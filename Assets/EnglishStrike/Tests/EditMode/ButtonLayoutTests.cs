using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class ButtonLayoutTests
    {
        string original;
        bool existed;
        [SetUp] public void Setup()
        {
            existed = PlayerPrefs.HasKey(ButtonLayoutManager.PreferenceKey);
            original = existed ? PlayerPrefs.GetString(ButtonLayoutManager.PreferenceKey) : null;
        }
        [TearDown] public void Cleanup()
        {
            if (existed) PlayerPrefs.SetString(ButtonLayoutManager.PreferenceKey, original);
            else PlayerPrefs.DeleteKey(ButtonLayoutManager.PreferenceKey);
            PlayerPrefs.Save();
        }
        [Test] public void InvalidAndMissingEntriesCannotHideOrRemoveRequiredControls()
        {
            var bad = new ButtonLayoutData();
            bad.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "Fire", x = float.NaN, y = -20, size = 8, alpha = -1 });
            bad.buttons.Add(new ButtonLayoutData.ButtonEntry { id = "unknown", x = 0, y = 0 });
            var clean = ButtonLayoutManager.Sanitize(bad);
            Assert.That(clean.buttons.Count, Is.EqualTo(6));
            var fire = clean.buttons.Find(b => b.id == "Fire");
            Assert.That(float.IsNaN(fire.x), Is.False);
            Assert.That(fire.y, Is.EqualTo(.1f).Within(.0001f));
            Assert.That(fire.size, Is.EqualTo(.2f)); Assert.That(fire.alpha, Is.EqualTo(.2f));
            Assert.That(clean.buttons.Exists(b => b.id == "unknown"), Is.False);
        }
        [Test] public void CorruptOrNullPreferencesFallBackToSixDefaults()
        {
            foreach (var json in new[] { "{broken", "null", "{}", "{\"buttons\":null}" })
            {
                PlayerPrefs.SetString(ButtonLayoutManager.PreferenceKey, json);
                Assert.That(ButtonLayoutManager.Load().buttons.Count, Is.EqualTo(6), json);
            }
        }
        [Test] public void SizeOpacityAndPositionRoundTripAndReset()
        {
            var layout = ButtonLayoutManager.Defaults();
            layout.buttons[0].x = .6f; layout.buttons[0].size = .12f; layout.buttons[0].alpha = .35f;
            ButtonLayoutManager.Save(layout);
            var loaded = ButtonLayoutManager.Load().buttons[0];
            Assert.That(loaded.x, Is.EqualTo(.6f)); Assert.That(loaded.size, Is.EqualTo(.12f)); Assert.That(loaded.alpha, Is.EqualTo(.35f));
            ButtonLayoutManager.ResetToDefaults();
            Assert.That(ButtonLayoutManager.Load().buttons[0].x, Is.EqualTo(.865f));
        }
    }
}
