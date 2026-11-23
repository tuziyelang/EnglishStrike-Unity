using UnityEngine;

namespace EnglishStrike.UI
{
    /// <summary>Empty visual socket. Existing muzzle, effects and collision remain independent.</summary>
    public sealed class WeaponMountPoint : MonoBehaviour
    {
        public Transform weaponMount, muzzlePoint;
        public Vector3 expectedModelSize = new Vector3(.09f, .14f, .75f);
        [SerializeField] GameObject attachedModel;
        public void Initialize(Transform visual, Transform muzzle)
        {
            muzzlePoint = muzzle;
            if (!weaponMount && visual)
            {
                weaponMount = new GameObject("ImportedWeaponMount").transform;
                weaponMount.SetParent(visual, false);
                weaponMount.gameObject.layer = visual.gameObject.layer;
            }
        }
        public bool AttachModel(GameObject realModel)
        {
            if (!weaponMount || !realModel || realModel == weaponMount.gameObject || weaponMount.IsChildOf(realModel.transform)) return false;
            if (attachedModel == realModel) return true;
            // Manage only the previously attached visual, never every child (muzzle/anchors).
            if (attachedModel) { attachedModel.SetActive(false); Destroy(attachedModel); }
            attachedModel = realModel;
            realModel.transform.SetParent(weaponMount, false);
            realModel.transform.localPosition = Vector3.zero; realModel.transform.localRotation = Quaternion.identity;
            return true;
        }
    }
}
