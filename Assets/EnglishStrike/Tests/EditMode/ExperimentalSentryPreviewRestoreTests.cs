using NUnit.Framework;
using UnityEngine;
using EnglishStrike.Editor;

namespace EnglishStrike.Tests
{
    /// <summary>
    /// Offline editor regression: an optional 3D model preview must not
    /// resurrect graybox meshes hidden by an earlier Wuhan art pass.
    /// No prefab download, scene build, network or Unity Cloud is required.
    /// </summary>
    public sealed class ExperimentalSentryPreviewRestoreTests
    {
        [Test]
        public void MaulRestorePreservesMixedOriginalVisibility()
        {
            VerifyRestore(MaulPbrVisualPreview.ImportedNodeName, false);
        }

        [Test]
        public void G03RestorePreservesMixedOriginalVisibility()
        {
            VerifyRestore(SentryG03VisualPreview.ImportedNodeName, true);
        }

        static void VerifyRestore(string previewName, bool g03)
        {
            var root = new GameObject("SentryVisualRoot");
            try
            {
                var visible = new GameObject("A1Visible").AddComponent<MeshRenderer>();
                visible.transform.SetParent(root.transform, false);
                visible.enabled = true;
                var hidden = new GameObject("OldGrayboxHidden").AddComponent<MeshRenderer>();
                hidden.transform.SetParent(root.transform, false);
                hidden.enabled = false;

                var imported = new GameObject(previewName);
                imported.transform.SetParent(root.transform, false);
                var candidateRenderer = imported.AddComponent<MeshRenderer>();
                candidateRenderer.enabled = true;
                var state = imported.AddComponent<ExperimentalVisualRestoreState>();
                state.Capture(new Renderer[] { visible, hidden });
                Assert.That(state.HideCaptured(), Is.EqualTo(2));
                Assert.That(visible.enabled, Is.False);
                Assert.That(hidden.enabled, Is.False);

                int restored = g03
                    ? SentryG03VisualPreview.Restore(root.transform)
                    : MaulPbrVisualPreview.Restore(root.transform);
                Assert.That(restored, Is.EqualTo(1));
                Assert.That(root.transform.Find(previewName), Is.Null);
                Assert.That(visible.enabled, Is.True);
                Assert.That(hidden.enabled, Is.False,
                    "Restoring the experiment must never reveal hidden graybox.");
                Assert.That(g03
                    ? SentryG03VisualPreview.Restore(root.transform)
                    : MaulPbrVisualPreview.Restore(root.transform), Is.EqualTo(0));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
