using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike
{
    /// <summary>
    /// Captures exact renderer enabled states for an editor-only experimental
    /// visual substitution. Stores serialized references in the preview object
    /// so removing the experiment can restore disabled and enabled renderers
    /// without touching Weapon, muzzle, collisions, AI or gameplay.
    /// </summary>
    public sealed class ExperimentalVisualRestoreState : MonoBehaviour
    {
        [SerializeField] List<Renderer> originals = new List<Renderer>();
        [SerializeField] List<bool> previousEnabled = new List<bool>();

        public void Capture(Renderer[] renderers)
        {
            originals.Clear();
            previousEnabled.Clear();
            if (renderers == null) return;
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                originals.Add(renderer);
                previousEnabled.Add(renderer.enabled);
            }
        }

        public int HideCaptured()
        {
            int count = 0;
            foreach (var renderer in originals)
            {
                if (!renderer) continue;
                renderer.enabled = false;
                count++;
            }
            return count;
        }

        public int Restore()
        {
            int count = 0;
            for (int i = 0; i < originals.Count && i < previousEnabled.Count; i++)
            {
                if (!originals[i]) continue;
                originals[i].enabled = previousEnabled[i];
                count++;
            }
            return count;
        }
    }
}
