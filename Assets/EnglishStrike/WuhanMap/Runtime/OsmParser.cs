using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;

namespace EnglishStrike.WuhanMap
{
    public sealed class OsmParseResult
    {
        public Dictionary<long, OsmNode> nodes = new Dictionary<long, OsmNode>();
        public List<OsmBuilding> buildings = new List<OsmBuilding>();
        public List<OsmRoad> roads = new List<OsmRoad>();
        public List<string> warnings = new List<string>();
        public int multipolygonCount, unsupportedBuildingRelations, unsupportedAreaRelations, skippedAreaRoads;
        public double minLon = 180, minLat = 90, maxLon = -180, maxLat = -90;
    }

    public static class OsmParser
    {
        static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        static readonly Dictionary<string, float> RoadWidths = new Dictionary<string, float>
        {
            { "motorway", 14 }, { "trunk", 12 }, { "primary", 10 }, { "secondary", 8 },
            { "tertiary", 6 }, { "residential", 5 }, { "living_street", 4 }, { "service", 3.5f },
            { "pedestrian", 6 }, { "footway", 2 }, { "cycleway", 2.5f }, { "steps", 2 }, { "path", 1.5f }
        };
        public static OsmParseResult Parse(string xmlText)
        {
            var result = new OsmParseResult();
            var doc = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(xmlText), new XmlReaderSettings
                { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            bool hasBounds = false;
            var bounds = doc.SelectSingleNode("/osm/bounds");
            if (bounds != null && Number(bounds, "minlon", out double minLon) && Number(bounds, "maxlon", out double maxLon) &&
                Number(bounds, "minlat", out double minLat) && Number(bounds, "maxlat", out double maxLat) &&
                minLon >= -180 && maxLon <= 180 && minLat >= -90 && maxLat <= 90 && minLon < maxLon && minLat < maxLat)
            { result.minLon = minLon; result.maxLon = maxLon; result.minLat = minLat; result.maxLat = maxLat; hasBounds = true; }
            var conflicts = new HashSet<long>();
            foreach (XmlNode n in doc.SelectNodes("/osm/node"))
            {
                if (!Id(n, "id", out long id) || !Number(n, "lon", out double lon) || !Number(n, "lat", out double lat) ||
                    lon < -180 || lon > 180 || lat < -90 || lat > 90)
                { result.warnings.Add("Invalid node, skipped"); continue; }
                if (conflicts.Contains(id)) continue;
                if (result.nodes.TryGetValue(id, out var previous))
                {
                    result.warnings.Add($"Duplicate node id {id}");
                    if (previous.lat != lat || previous.lon != lon) { result.nodes.Remove(id); conflicts.Add(id); }
                    continue;
                }
                result.nodes.Add(id, new OsmNode { id = id, lat = lat, lon = lon });
            }
            if (!hasBounds)
            {
                result.warnings.Add("Missing/invalid bounds: using node extent");
                foreach (var n in result.nodes.Values)
                {
                    result.minLon = Math.Min(result.minLon, n.lon); result.maxLon = Math.Max(result.maxLon, n.lon);
                    result.minLat = Math.Min(result.minLat, n.lat); result.maxLat = Math.Max(result.maxLat, n.lat);
                }
            }
            // Do not invent solid roofs for relation buildings with unresolved outer/inner rings.
            var unsupportedMembers = new HashSet<long>();
            foreach (XmlNode rel in doc.SelectNodes("/osm/relation"))
            {
                var tags = Tags(rel);
                if (!tags.TryGetValue("type", out var type) || type != "multipolygon") continue;
                result.multipolygonCount++;
                if (tags.TryGetValue("building", out var building) && building != "no")
                {
                    result.unsupportedBuildingRelations++;
                    foreach (XmlNode member in rel.SelectNodes("member"))
                        if (member.Attributes?["type"]?.Value == "way" && Id(member, "ref", out long memberId)) unsupportedMembers.Add(memberId);
                }
                else result.unsupportedAreaRelations++;
                result.warnings.Add($"Multipolygon relation {rel.Attributes?["id"]?.Value}: unsupported; area/holes not generated");
            }
            var seenWays = new HashSet<long>();
            foreach (XmlNode w in doc.SelectNodes("/osm/way"))
            {
                if (!Id(w, "id", out long id) || !seenWays.Add(id)) { result.warnings.Add("Invalid/duplicate way id, skipped"); continue; }
                var tags = Tags(w);
                bool building = tags.TryGetValue("building", out var bt) && bt != "no";
                bool road = tags.ContainsKey("highway");
                if (!building && !road) continue;
                if (unsupportedMembers.Contains(id)) { result.warnings.Add($"Way {id}: member of unsupported building relation, skipped"); continue; }
                var points = new List<OsmNode>();
                bool missing = false;
                foreach (XmlNode nd in w.SelectNodes("nd"))
                {
                    if (!Id(nd, "ref", out long nodeId) || !result.nodes.TryGetValue(nodeId, out var node)) { missing = true; continue; }
                    if (points.Count == 0 || points[points.Count - 1].lon != node.lon || points[points.Count - 1].lat != node.lat) points.Add(node);
                }
                // Never bridge a missing node by silently connecting its neighbours.
                if (missing) { result.warnings.Add($"Way {id}: missing/invalid node, entire feature skipped"); continue; }
                tags.TryGetValue("name", out var name);
                if (building)
                {
                    if (points.Count < 4 || points[0].lon != points[points.Count - 1].lon || points[0].lat != points[points.Count - 1].lat)
                    { result.warnings.Add($"Building {id}: open/short ring, skipped"); continue; }
                    var b = new OsmBuilding { osmId = id, outline = points, name = name, buildingType = bt };
                    if (tags.TryGetValue("height", out var hs) && TryParseMeters(hs, out float height))
                    { b.heightMeters = height; b.heightSource = HeightSource.Surveyed; }
                    else if (tags.TryGetValue("building:levels", out var ls) && Positive(ls, out float levels) && levels < 334)
                    { b.heightMeters = levels * 3; b.heightSource = HeightSource.EstimatedFromLevels; }
                    else
                    { b.heightMeters = 12; b.heightSource = HeightSource.UnknownDefault; result.warnings.Add($"Building {id}: unknown height; placeholder 12m"); }
                    result.buildings.Add(b);
                }
                else
                {
                    if (tags.TryGetValue("area", out var area) && area == "yes")
                    { result.skippedAreaRoads++; result.warnings.Add($"Highway area {id}: unsupported polygon, not a road centreline"); continue; }
                    if (points.Count < 2) { result.warnings.Add($"Road {id}: short/duplicate-only centreline, skipped"); continue; }
                    string highway = tags["highway"];
                    if (!RoadWidths.TryGetValue(highway, out float width)) width = 4;
                    if (tags.TryGetValue("width", out var ws) && TryParseMeters(ws, out float taggedWidth) && taggedWidth < 100) width = taggedWidth;
                    result.roads.Add(new OsmRoad { osmId = id, points = points, name = name, highway = highway, widthMeters = width });
                }
            }
            return result;
        }
        static Dictionary<string, string> Tags(XmlNode n)
        {
            var tags = new Dictionary<string, string>();
            foreach (XmlNode t in n.SelectNodes("tag"))
                if (t.Attributes?["k"] != null && t.Attributes?["v"] != null) tags[t.Attributes["k"].Value] = t.Attributes["v"].Value;
            return tags;
        }
        static bool Id(XmlNode n, string key, out long id) => long.TryParse(n.Attributes?[key]?.Value, NumberStyles.Integer, Culture, out id);
        static bool Number(XmlNode n, string key, out double value) =>
            double.TryParse(n.Attributes?[key]?.Value, NumberStyles.Float, Culture, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
        static bool Positive(string s, out float value) =>
            float.TryParse(s, NumberStyles.Float, Culture, out value) && !float.IsNaN(value) && !float.IsInfinity(value) && value > 0;
        static bool TryParseMeters(string s, out float meters)
        {
            s = s.Trim();
            if (s.EndsWith("m", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 1).Trim();
            return Positive(s, out meters) && meters < 1000;
        }
    }
}
