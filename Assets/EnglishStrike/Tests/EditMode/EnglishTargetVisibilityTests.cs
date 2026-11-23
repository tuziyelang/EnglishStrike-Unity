using NUnit.Framework;
using UnityEngine;

namespace EnglishStrike.Tests
{
    public sealed class EnglishTargetVisibilityTests
    {
        [Test]
        public void RepeatedListeningRoundsDoNotResurrectHiddenLegacyArt()
        {
            var root = new GameObject("SentryVisibilityFixture");
            root.SetActive(false); // suppresses EnemyBrain.Start and real AI navigation
            try
            {
                var enemy = root.AddComponent<EnemyBrain>();
                var visual = new GameObject("RobotVisual").transform;
                visual.SetParent(root.transform, false);
                enemy.visual = visual;

                var legacy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                legacy.name = "Original_Graybox_Model";
                legacy.transform.SetParent(visual, false);
                var legacyRenderer = legacy.GetComponent<MeshRenderer>();
                var legacyCollider = legacy.GetComponent<Collider>();
                legacyRenderer.enabled = false; // hidden by art replacement

                var imported = GameObject.CreatePrimitive(PrimitiveType.Cube);
                imported.name = "Replacement_Visual";
                imported.transform.SetParent(visual, false);
                Object.DestroyImmediate(imported.GetComponent<Collider>());
                var newRenderer = imported.GetComponent<MeshRenderer>();

                var target = root.AddComponent<EnglishTarget>();
                target.Bind(null, "question-01", "yes", "Good morning!");
                Assert.That(legacyRenderer.enabled, Is.False,
                    "Restoring a new round must not reveal old box geometry");
                Assert.That(newRenderer.enabled, Is.True);

                target.SetSolved(true);
                Assert.That(legacyRenderer.enabled, Is.False);
                Assert.That(newRenderer.enabled, Is.False);
                Assert.That(legacyCollider.enabled, Is.False);

                target.SetSolved(false);
                Assert.That(legacyRenderer.enabled, Is.False);
                Assert.That(newRenderer.enabled, Is.True);
                Assert.That(legacyCollider.enabled, Is.True);

                // The same robot can serve a subsequent question without
                // changing which visual mesh is authoritative.
                target.Bind(null, "question-02", "yes", "Hello!");
                Assert.That(legacyRenderer.enabled, Is.False);
                Assert.That(newRenderer.enabled, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
