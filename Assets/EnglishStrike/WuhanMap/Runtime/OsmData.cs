// Wuhan map: OSM data structures.
// License: OSM data © OpenStreetMap contributors (ODbL). Code is project-owned.
using System;
using System.Collections.Generic;

namespace EnglishStrike.WuhanMap
{
    /// <summary>How a building's height was determined. Never fabricate.</summary>
    public enum HeightSource
    {
        /// <summary>From OSM 'height' tag (meters); provenance is not independently verified.</summary>
        Surveyed, // Legacy enum name/value retained for serialized compatibility; not proof of a survey.
        /// <summary>From OSM 'building:levels' × 3m. Estimated, marked.</summary>
        EstimatedFromLevels,
        /// <summary>No height info. Uses district default, marked unknown.</summary>
        UnknownDefault,
    }

    [Serializable]
    public sealed class OsmNode
    {
        public long id;
        public double lat, lon;
    }

    [Serializable]
    public sealed class OsmWay
    {
        public long id;
        public List<long> nodeIds = new List<long>();
        public Dictionary<string, string> tags = new Dictionary<string, string>();
    }

    [Serializable]
    public sealed class OsmBuilding
    {
        public long osmId;
        public List<OsmNode> outline = new List<OsmNode>();   // outer ring, closed
        public List<List<OsmNode>> holes = new List<List<OsmNode>>(); // inner rings
        public string name;
        public float heightMeters;
        public HeightSource heightSource;
        public string buildingType; // tower, pavilion, yes, etc.
    }

    [Serializable]
    public sealed class OsmRoad
    {
        public long osmId;
        public List<OsmNode> points = new List<OsmNode>();
        public string highway; // primary, secondary, residential, footway, steps, etc.
        public string name;
        public float widthMeters;
    }

    /// <summary>
    /// Map extent bookkeeping. Preserves raw lat/lon so the map can be extended later.
    /// </summary>
    [Serializable]
    public sealed class WuhanMapExtent
    {
        // Raw download boundary (WGS84)
        public double rawMinLon, rawMinLat, rawMaxLon, rawMaxLat;
        // Playable area boundary (WGS84) - subset of raw
        public double playMinLon, playMinLat, playMaxLon, playMaxLat;
        // Unity conversion origin (WGS84) - all local coords relative to this
        public double originLon, originLat;
        // Approximate size in meters (for documentation)
        public double rawWidthMeters, rawHeightMeters;
        public double playWidthMeters, playHeightMeters;
    }
}
