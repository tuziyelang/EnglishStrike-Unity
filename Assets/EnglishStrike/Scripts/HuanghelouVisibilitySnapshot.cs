using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike
{
    /// <summary>
    /// Serialized visibility snapshot for the reversible Huanghelou A2 visual swap.
    /// Kept on the imported model so Restore survives domain reloads and scene saves.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HuanghelouVisibilitySnapshot : MonoBehaviour
    {
        [SerializeField] private List<MeshRenderer> originalRenderers = new List<MeshRenderer>();
        [SerializeField] private List<bool> originalEnabled = new List<bool>();

        public void CaptureAndHide(Transform tower)
        {
            originalRenderers.Clear();
            originalEnabled.Clear();
            foreach (var renderer in tower.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer || renderer.transform.IsChildOf(transform)) continue;
                originalRenderers.Add(renderer);
                originalEnabled.Add(renderer.enabled);
                renderer.enabled = false;
            }
        }

        public void Restore()
        {
            int count = Mathf.Min(originalRenderers.Count, originalEnabled.Count);
            for (int i = 0; i < count; i++)
                if (originalRenderers[i])
                    originalRenderers[i].enabled = originalEnabled[i];
        }
    }
}
