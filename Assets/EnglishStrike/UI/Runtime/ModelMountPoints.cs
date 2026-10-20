// English Strike: mount points for future REAL 3D models.
// The 3D models (ES-AR01 rifle, G-03 robot) are prepared separately.
// This script marks where they attach, with the exact transform requirements,
// so importing them later is plug-and-play. It contains NO placeholder
// geometry and must NOT be used to fake the final look.
using UnityEngine;

namespace EnglishStrike.UI
{
    /// <summary>
    /// Attach to the first-person camera rig. The real rifle model will be
    /// parented under WeaponMount with the muzzle at MuzzlePoint.
    /// </summary>
    public sealed class WeaponMountPoint : MonoBehaviour
    {
        [Header("Mount (assigned in prefab/scene)")]
        [Tooltip("Empty transform where the real rifle model goes. Local pos ~ (0.28,-0.24,0.45).")]
        public Transform weaponMount;

        [Tooltip("Empty transform at the real muzzle tip. Shots originate here.")]
        public Transform muzzlePoint;

        [Header("Requirements for the future model")]
        [Tooltip("Expected model scale: ~0.75m long, grip at camera right.")]
        public Vector3 expectedModelSize = new Vector3(0.09f, 0.14f, 0.75f);

        [Tooltip("Muzzle flash + shell eject anchors must be authored in the model, not here.")]
        public bool muzzleFxAuthoredInModel = true;

        /// <summary>Called by Weapon at runtime once the real model is imported.</summary>
        public void AttachModel(GameObject realModel)
        {
            if (weaponMount == null || realModel == null) return;
            foreach (Transform c in weaponMount) Destroy(c.gameObject);
            realModel.transform.SetParent(weaponMount, false);
            realModel.transform.localPosition = Vector3.zero;
            realModel.transform.localRotation = Quaternion.identity;
        }
    }

    /// <summary>
    /// Attach to an enemy spawner / enemy root. The real robot model will be
    /// parented under ModelMount. Hit feedback and AI stay untouched.
    /// </summary>
    public sealed class EnemyMountPoint : MonoBehaviour
    {
        [Header("Mount")]
        [Tooltip("Empty transform where the real G-03 robot model goes.")]
        public Transform modelMount;

        [Tooltip("Reference height of the real model: ~3.0m per art reference 02.")]
        public float expectedHeightMeters = 3.0f;

        [Header("Weak point (red core, per art reference 02)")]
        [Tooltip("The real model must expose a 'Core' bone/object tagged WeakPoint.")]
        public string weakPointTag = "WeakPoint";

        [Tooltip("Weak-point hit multiplier, applied by existing damage code.")]
        public float weakPointMultiplier = 2.0f;

        public void AttachModel(GameObject realModel)
        {
            if (modelMount == null || realModel == null) return;
            foreach (Transform c in modelMount) Destroy(c.gameObject);
            realModel.transform.SetParent(modelMount, false);
            realModel.transform.localPosition = Vector3.zero;
            realModel.transform.localRotation = Quaternion.identity;
        }
    }
}
