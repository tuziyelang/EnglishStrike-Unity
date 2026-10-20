using UnityEngine;

namespace EnglishStrike.UI
{
    /// <summary>Visual import hook. Does not change EnglishTarget shot validation or hitboxes.</summary>
    public sealed class EnemyMountPoint : MonoBehaviour
    {
        public Transform modelMount;
        public float expectedHeightMeters = 1.9f;
        [SerializeField] GameObject attachedModel;
        public void Initialize(Transform visual)
        {
            if (!modelMount && visual)
            {
                modelMount = new GameObject("ImportedRobotMount").transform;
                modelMount.SetParent(visual, false);
                modelMount.gameObject.layer = visual.gameObject.layer;
            }
        }
        public bool AttachModel(GameObject realModel)
        {
            if (!modelMount || !realModel || realModel == modelMount.gameObject || modelMount.IsChildOf(realModel.transform)) return false;
            if (attachedModel == realModel) return true;
            if (attachedModel) { attachedModel.SetActive(false); Destroy(attachedModel); }
            attachedModel = realModel;
            realModel.transform.SetParent(modelMount, false);
            realModel.transform.localPosition = Vector3.zero; realModel.transform.localRotation = Quaternion.identity;
            return true;
        }
    }
}
