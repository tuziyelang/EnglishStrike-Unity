using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class HudResourceTests
    {
        [TestCase("CombatHud", "7e5530e93920407dafb8612b6bbcf990")]
        [TestCase("ListeningCardUI", "eb69b744f01d43c28a8a5173e1cc201c")]
        [TestCase("TouchControls", "3abfd828be5443af9d98c50b2c3e4336")]
        [TestCase("WeaponMountPoint", "33c88d301e904c59a21b38a0b3f14bbb")]
        [TestCase("EnemyMountPoint", "40c74c334d414998a7670df0c2a64974")]
        public void ImportedComponentsHaveMatchingScriptNamesAndStableGuids(string name, string guid)
        {
            string path = "Assets/EnglishStrike/Runtime/UI/" + name + ".cs";
            Assert.That(File.Exists(path + ".meta"), Is.True);
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(), Is.Not.Null, "Unity must compile the MonoBehaviour");
            Assert.That(script.GetClass().Name, Is.EqualTo(name));
            Assert.That(script.GetClass().Assembly.GetName().Name, Is.EqualTo("EnglishStrike.Runtime"));
        }

        [Test] public void TacticalPaletteKeepsUiTextVisibleAboveOpaquePanels()
        {
            Assert.That(UI.TacticalPalette.Cyan.a, Is.EqualTo(1).Within(.001f));
            Assert.That(UI.TacticalPalette.Text.grayscale - UI.TacticalPalette.Night.grayscale,
                Is.GreaterThan(.5f), "HUD text must contrast with its panel");
        }

        [Test] public void TacticalButtonStylesKeepExistingClickComponent()
        {
            var owner = new GameObject("TacticalButtonStyleTest", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            try
            {
                var button = owner.GetComponent<UnityEngine.UI.Button>();
                var original = button;
                UI.TacticalPalette.StyleButton(button, Color.white);
                Assert.That(button, Is.SameAs(original));
                Assert.That(button.transition, Is.EqualTo(UnityEngine.UI.Selectable.Transition.ColorTint));
                Assert.That(button.colors.pressedColor, Is.Not.EqualTo(button.colors.normalColor));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase(true, false, false, true)]
        [TestCase(true, true, false, false)]
        [TestCase(true, false, true, false)]
        [TestCase(false, false, false, false)]
        public void TitleBootGateOnlyOpensOnFreshAndroidLaunch(bool mobile, bool completed,
            bool freshRunAlreadySelected, bool expected)
        {
            Assert.That(GameSession.ShouldShowCoverOnBoot(mobile, completed, freshRunAlreadySelected),
                Is.EqualTo(expected));
        }

        [Test] public void FrontEndRuntimeAssetHasStableMetaGuid()
        {
            const string path = "Assets/EnglishStrike/Runtime/UI/FrontEndScreens.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo("7e901bc71bdf4a36982046f9f022e35a"));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(), Is.EqualTo(typeof(UI.FrontEndScreens)));
        }

        [Test] public void CloudPreExportRejectsMissingOrUnimportedListeningAssets()
        {
            // The same asset gate that UBA calls; no cloud build or player export.
            Assert.DoesNotThrow(EnglishStrike.Editor.CloudBuildPrepare.ValidateListeningAssets);
        }

        [Test] public void ListeningDeckStillResolvesEveryRealVoiceClip()
        {
            var deck = JsonUtility.FromJson<ListeningDeck>(Resources.Load<TextAsset>("listening-rounds").text);
            var owner = new GameObject("VoiceResourceTest");
            try
            {
                var dialogue = owner.AddComponent<EnglishDialogue>(); dialogue.Load();
                foreach (var round in deck.rounds)
                {
                    var phrase = dialogue.GetPhrase(round.voicePhraseId);
                    Assert.That(phrase, Is.Not.Null, round.voicePhraseId);
                    var clip = Resources.Load<AudioClip>(Path.ChangeExtension(phrase.audioPath, null));
                    Assert.That(clip, Is.Not.Null, phrase.audioPath);
                    Assert.That(clip.length, Is.GreaterThan(.1f));
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }

    }
}
