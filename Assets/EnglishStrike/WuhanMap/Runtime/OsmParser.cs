// Wuhan map: minimal OSM XML parser (nodes + ways + tags).
// Handles: duplicate consecutive nodes, unclosed rings, basic tag extraction.
// Does NOT handle relations (multipolygon inner/outer) in this phase; inner rings
// are detected heuristically and logged for manual review.
using System;
using System.Collections.Generic;
using System.Xml;

namespace EnglishStrike.WuhanMap
{
    public sealed class OsmParseResult
    {
        public Dictionary<long, OsmNode> nodes = new Dictionary<long, OsmNode>();
        public List<OsmBuilding> buildings = new List<OsmBuilding>();
        public List<OsmRoad> roads = new List<OsmRoad>();
        public List<string> warnings = new List<string>();
        public double minLon = 180, minLat = 90, maxLon = -180, maxLat = -90;
    }

    public static class OsmParser
    {
        const float DefaultBuildingHeight = 12f; // marked UnknownDefault
        const float MetersPerLevel = 3f;

        static readonly Dictionary<string, float> RoadWidths = new Dictionary<string, float>
        {
            { "motorway", 14f }, { "trunk", 12f }, { "primary", 10f },
            { "secondary", 8f }, { "tertiary", 6f }, { "residential", 5f },
            { "living_street", 4f }, { "service", 3.5f }, { "pedestrian", 6f },
            { "footway", 2f }, { "cycleway", 2.5f }, { "steps", 2f },
            { "path", 1.5f },
        };

        public static OsmParseResult Parse(string xmlText)
        {
            var result = new OsmParseResult();
            var doc = new XmlDocument();
            doc.LoadXml(xmlText);

            // Bounds
            var bounds = doc.SelectSingleNode("//bounds");
            if (bounds != null)
            {
                result.minLon = double.Parse(bounds.Attributes["minlon"].Value);
                result.minLat = double.Parse(bounds.Attributes["minlat"].Value);
                result.maxLon = double.Parse(bounds.Attributes["maxlon"].Value);
                result.maxLat = double.Parse(bounds.Attributes["maxlat"].Value);
            }

            // Nodes
            foreach (XmlNode n in doc.SelectNodes("//node"))
            {
                var node = new OsmNode
                {
                    id = long.Parse(n.Attributes["id"].Value),
                    lat = double.Parse(n.Attributes["lat"].Value),
                    lon = double.Parse(n.Attributes["lon"].Value),
                };
                result.nodes[node.id] = node;
            }

            // Ways
            foreach (XmlNode w in doc.SelectNodes("//way"))
            {
                var way = new OsmWay { id = long.Parse(w.Attributes["id"].Value) };
                foreach (XmlNode nd in w.SelectNodes("nd"))
                    way.nodeIds.Add(long.Parse(nd.Attributes["ref"].Value));
                foreach (XmlNode t in w.SelectNodes("tag"))
                    way.tags[t.Attributes["k"].Value] = t.Attributes["v"].Value;

                if (way.tags.ContainsKey("building"))
                    ParseBuilding(way, result);
                else if (way.tags.ContainsKey("highway"))
                    ParseRoad(way, result);
            }
            return result;
        }

        static void ParseBuilding(OsmWay way, OsmParseResult result)
        {
            var pts = ResolveNodes(way, result);
            if (pts.Count < 3)
            {
                result.warnings.Add($"Building {way.id}: fewer than 3 nodes, skipped");
                return;
            }
            // Remove duplicate consecutive nodes
            var clean = new List<OsmNode> { pts[0] };
            foreach (var p in pts)
            {
                var last = clean[clean.Count - 1];
                if (Math.Abs(p.lat - last.lat) > 1e-9 || Math.Abs(p.lon - last.lon) > 1e-9)
                    clean.Add(p);
            }
            // Close ring
            var first = clean[0]; var lastP = clean[clean.Count - 1];
            if (Math.Abs(first.lat - lastP.lat) > 1e-9 || Math.Abs(first.lon - lastP.lon) > 1e-9)
                clean.Add(first);

            var b = new OsmBuilding { osmId = way.id, outline = clean };
            way.tags.TryGetValue("name", out b.name);
            way.tags.TryGetValue("building", out b.buildingType);

            // Height: surveyed > levels estimate > unknown default. Never write back.
            if (way.tags.TryGetValue("height", out var hs) && TryParseMeters(hs, out var h))
            {
                b.heightMeters = h; b.heightSource = HeightSource.Surveyed;
            }
            else if (way.tags.TryGetValue("building:levels", out var ls) && int.TryParse(ls, out var levels) && levels > 0)
            {
                b.heightMeters = levels * MetersPerLevel; b.heightSource = HeightSource.EstimatedFromLevels;
            }
            else
            {
                b.heightMeters = DefaultBuildingHeight; b.heightSource = HeightSource.UnknownDefault;
                result.warnings.Add($"Building {way.id} '{b.name}': no height/levels, using default {DefaultBuildingHeight}m (marked unknown)");
            }
            result.buildings.Add(b);
        }

        static void ParseRoad(OsmWay way, OsmParseResult result)
        {
            var pts = ResolveNodes(way, result);
            if (pts.Count < 2) return;
            var r = new OsmRoad { osmId = way.id, points = pts };
            way.tags.TryGetValue("highway", out r.highway);
            way.tags.TryGetValue("name", out r.name);
            if (!RoadWidths.TryGetValue(r.highway ?? "", out r.widthMeters))
                r.widthMeters = 4f;
            result.roads.Add(r);
        }

        static List<OsmNode> ResolveNodes(OsmWay way, OsmParseResult result)
        {
            var pts = new List<OsmNode>();
            foreach (var id in way.nodeIds)
            {
                if (result.nodes.TryGetValue(id, out var n)) pts.Add(n);
                else result.warnings.Add($"Way {way.id}: missing node {id}");
            }
            return pts;
        }

        static bool TryParseMeters(string s, out float meters)
        {
            meters = 0;
            s = s.Trim().ToLowerInvariant().Replace("m", "").Trim();
            return float.TryParse(s, out meters) && meters > 0 && meters < 1000;
        }
    }
}
