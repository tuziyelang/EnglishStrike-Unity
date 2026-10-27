using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class WuhanStreetVisualTests
    {
        [Test]
        public void VisualPassEditorScriptImportsWithStableGuid()
        {
            const string path = "Assets/EnglishStrike/Editor/WuhanStreetVisualPass.cs";
            Assert.That(AssetDatabase.AssetPathToGUID(path),
                Is.EqualTo("28c0cc67adbe4b03a56a742a685c1e62"));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            Assert.That(script, Is.Not.Null);
            Assert.That(script.GetClass(), Is.EqualTo(typeof(EnglishStrike.Editor.WuhanStreetVisualPass)));
        }

        [Test]
        public void VisualPassExportsManualAndGeneratedSceneEntryPoints()
        {
            // No editor scene is modified by this import/API contract test.
            var type = typeof(EnglishStrike.Editor.WuhanStreetVisualPass);
            Assert.That(type.GetMethod("BuildVisuals"), Is.Not.Null);
            Assert.That(type.GetMethod("ApplyToCombatLab"), Is.Not.Null);
            Assert.That(EnglishStrike.Editor.WuhanStreetVisualPass.RootName,
                Is.EqualTo("WUHAN_STREET_ALPHA_VISUAL_PASS"));
        }
    }
}
