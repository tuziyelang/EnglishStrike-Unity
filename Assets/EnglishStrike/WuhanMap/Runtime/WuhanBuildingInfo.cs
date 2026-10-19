using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    // Must have its own matching script filename to serialize as a scene component.
    public sealed class WuhanBuildingInfo : MonoBehaviour
    {
        public long osmId;
        public string buildingName;
        public float heightMeters;
        public HeightSource heightSource;
        public bool isLandmark;
        public bool terrainVerified;
        public string HeightLabel => heightSource == HeightSource.Surveyed ? "OSM height tag (unverified)"
            : heightSource == HeightSource.EstimatedFromLevels ? "estimated(levels)" : "unknown(default)";
    }
}
