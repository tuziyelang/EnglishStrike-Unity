using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EnglishStrike.WuhanMap.Tests
{
    public sealed class WuhanGeometryTests
    {
        readonly List<GameObject> objects = new List<GameObject>();
        [TearDown] public void Cleanup()
        {
            foreach (var go in objects)
            {
                if (go == null) continue;
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) UnityEngine.Object.DestroyImmediate(mf.sharedMesh);
                UnityEngine.Object.DestroyImmediate(go);
            }
            objects.Clear();
        }
        static OsmNode Node(float x, float z) => new OsmNode
        {
            lon = WuhanMapBounds.OriginLon + x / (111320 * Math.Cos(WuhanMapBounds.OriginLat * Math.PI / 180)),
            lat = WuhanMapBounds.OriginLat - z / 110540.0
        };
        static OsmBuilding Building(bool reverse = false)
        {
            var b = new OsmBuilding { osmId = 1, heightMeters = 7, outline = new List<OsmNode>
                { Node(0, 0), Node(4, 0), Node(4, 2), Node(2, 2), Node(2, 4), Node(0, 4) } };
            if (reverse) b.outline.Reverse();
            b.outline.Add(b.outline[0]); return b;
        }
        static Vector3 Normal(Mesh m, int[] t, int i)
        { var v = m.vertices; return Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); }
        [TestCase(false)] [TestCase(true)]
        public void ConcaveBuildingHasUpRoofDownBottomAndOutwardWalls(bool reverse)
        {
            var go = WuhanBuildingGenerator.Generate(Building(reverse), null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, 0f, null, null);
            objects.Add(go); Assert.That(go, Is.Not.Null);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.subMeshCount, Is.EqualTo(2));
            var caps = mesh.GetTriangles(1); int half = caps.Length / 2;
            float roofArea = 0;
            for (int i = 0; i < half; i += 3)
            { var n = Normal(mesh, caps, i); Assert.That(n.y, Is.GreaterThan(0)); roofArea += n.y / 2; }
            Assert.That(roofArea, Is.EqualTo(12).Within(.001));
            for (int i = half; i < caps.Length; i += 3) Assert.That(Normal(mesh, caps, i).y, Is.LessThan(0));
            var walls = mesh.GetTriangles(0); var vertices = mesh.vertices;
            for (int i = 0; i < walls.Length; i += 6)
            {
                // a -> c along CCW footprint; outward vector is (dz,0,-dx).
                var edge = vertices[walls[i + 2]] - vertices[walls[i]];
                var outward = new Vector3(edge.z, 0, -edge.x);
                Assert.That(Vector3.Dot(Normal(mesh, walls, i), outward), Is.GreaterThan(0));
                Assert.That(Vector3.Dot(Normal(mesh, walls, i + 3), outward), Is.GreaterThan(0));
            }
            Assert.That(go.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(mesh));
        }
        [Test] public void DuplicateAndCollinearPointsAreCleaned()
        {
            var ring = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(2, 0),
                new Vector2(2, 2), new Vector2(0, 2), new Vector2(0, 0) };
            Assert.That(WuhanPolygon.TryTriangulate(ring, out var clean, out var tris, out _), Is.True);
            Assert.That(clean.Count, Is.EqualTo(4)); Assert.That(tris.Count, Is.EqualTo(6));
        }
        [Test] public void SelfIntersectionFailsWithoutPartialTriangles()
        {
            var ring = new[] { new Vector2(0, 0), new Vector2(4, 4), new Vector2(0, 4), new Vector2(4, 0) };
            Assert.That(WuhanPolygon.TryTriangulate(ring, out _, out var tris, out _), Is.False);
            Assert.That(tris, Is.Empty);
        }
        [Test] public void NonConsecutiveDuplicateFails()
        {
            Assert.That(WuhanPolygon.TryTriangulate(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.right, Vector2.up },
                out _, out _, out _), Is.False);
        }
        [Test] public void DegenerateAndNonFiniteRingsFail()
        {
            Assert.That(WuhanPolygon.TryTriangulate(new[] { Vector2.zero, Vector2.right, Vector2.right * 2 }, out _, out _, out _), Is.False);
            Assert.That(WuhanPolygon.TryTriangulate(new[] { Vector2.zero, Vector2.right, new Vector2(float.NaN, 1) }, out _, out _, out _), Is.False);
        }
        [Test] public void HolesAreNotSilentlyFilled()
        {
            var b = Building(); b.holes.Add(new List<OsmNode> { Node(1, 1), Node(2, 1), Node(1, 2) });
            LogAssert.Expect(LogType.Warning, new Regex("holes unsupported"));
            Assert.That(WuhanBuildingGenerator.Generate(b, null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, 0f, null, null), Is.Null);
        }
        sealed class Slope : IWuhanTerrain
        {
            public float GetHeight(float x, float z) => 10 + x * .25f + z * .5f;
            public bool IsVerified(float x, float z) => false;
        }
        [Test] public void TerrainIsUsedAtBuildingFootprintAndRoofRemainsLevel()
        {
            var go = WuhanBuildingGenerator.Generate(Building(), null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, new Slope(), null, null);
            objects.Add(go); Assert.That(go, Is.Not.Null);
            var vertices = go.GetComponent<MeshFilter>().sharedMesh.vertices;
            // Prepared L ring has 6 vertices, roof then bottom then independent side vertices.
            for (int i = 0; i < 6; i++)
            {
                Assert.That(vertices[i].y, Is.EqualTo(19.5f).Within(.001));
                var p = vertices[i + 6]; Assert.That(p.y, Is.EqualTo(9.9f + p.x * .25f + p.z * .5f).Within(.001));
            }
            Assert.That(go.GetComponent<WuhanBuildingInfo>().terrainVerified, Is.False);
        }
        [TestCase(10, 0)] [TestCase(-10, 0)] [TestCase(0, 10)] [TestCase(0, -10)] [TestCase(10, 10)]
        public void RoadTrianglesFaceUpAndHaveCollider(float x, float z)
        {
            var road = new OsmRoad { osmId = 2, widthMeters = 2, points = new List<OsmNode> { Node(0, 0), Node(0, 0), Node(x, z), Node(0, 0) } };
            var go = WuhanRoadGenerator.Generate(road, null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, new Slope(), null);
            objects.Add(go); Assert.That(go, Is.Not.Null);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh; var tris = mesh.triangles;
            Assert.That(tris.Length, Is.EqualTo(12));
            for (int i = 0; i < tris.Length; i += 3) Assert.That(Normal(mesh, tris, i).y, Is.GreaterThan(0));
            Assert.That(go.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(mesh));
            foreach (var p in mesh.vertices) Assert.That(p.y, Is.EqualTo(10.05f + p.x * .25f + p.z * .5f).Within(.001));
        }
        [Test] public void RoadClippingContainsFullWidth()
        {
            var road = new OsmRoad { widthMeters = 4, points = new List<OsmNode> { Node(-300, 0), Node(300, 0) } };
            var go = WuhanRoadGenerator.Generate(road, null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, null, null, WuhanMapBounds.Playable);
            objects.Add(go); Assert.That(go, Is.Not.Null);
            foreach (var p in go.GetComponent<MeshFilter>().sharedMesh.vertices)
                Assert.That(WuhanMapBounds.Contains(WuhanMapBounds.Playable, new Vector2(p.x, p.z)), Is.True);
        }
        [Test] public void DuplicateOnlyRoadProducesNoMesh()
        {
            var road = new OsmRoad { widthMeters = 2, points = new List<OsmNode> { Node(1, 1), Node(1, 1) } };
            Assert.That(WuhanRoadGenerator.Generate(road, null, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, null, null), Is.Null);
        }
        [Test] public void ProjectionHasCorrectOriginScaleAndAxes()
        {
            GeoConverter.ToLocal(WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, out float x, out float z);
            Assert.That(x, Is.Zero); Assert.That(z, Is.Zero);
            var p = Node(100, -100);
            GeoConverter.ToLocal(p.lon, p.lat, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, out x, out z);
            Assert.That(x, Is.EqualTo(100).Within(.001)); Assert.That(z, Is.EqualTo(-100).Within(.001));
            Assert.Throws<ArgumentOutOfRangeException>(() => GeoConverter.ToLocal(double.NaN, 0, 0, 0, out _, out _));
        }
        [Test] public void SegmentClippingDoesNotBridgeAnOutsideSegment()
        {
            var a = new Vector2(-200, -200); var b = new Vector2(200, -200);
            Assert.That(WuhanMapBounds.ClipSegment(WuhanMapBounds.Playable, ref a, ref b), Is.False);
            a = new Vector2(-200, 0); b = new Vector2(200, 0);
            Assert.That(WuhanMapBounds.ClipSegment(WuhanMapBounds.Playable, ref a, ref b), Is.True);
            Assert.That(a.x, Is.EqualTo(-150)); Assert.That(b.x, Is.EqualTo(150));
        }
        const string Nodes = "<node id='1' lon='114.2976' lat='30.5470'/><node id='2' lon='114.2977' lat='30.5470'/><node id='3' lon='114.2977' lat='30.5469'/>";
        const string Ring = "<nd ref='1'/><nd ref='2'/><nd ref='3'/><nd ref='1'/>";
        [Test] public void ParserIsCultureInvariantAndKeepsHeightProvenance()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                var result = OsmParser.Parse("<osm>" + Nodes + "<way id='1'>" + Ring + "<tag k='building' v='yes'/><tag k='height' v='51.4 m'/></way></osm>");
                Assert.That(result.buildings.Count, Is.EqualTo(1)); Assert.That(result.buildings[0].heightMeters, Is.EqualTo(51.4f));
                Assert.That(result.buildings[0].heightSource, Is.EqualTo(HeightSource.Surveyed));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }
        [Test] public void MissingNodesNeverCreateShortcutBuildingsOrRoads()
        {
            var result = OsmParser.Parse("<osm>" + Nodes + "<way id='1'>" + Ring + "<nd ref='999'/><tag k='building' v='yes'/></way><way id='2'><nd ref='1'/><nd ref='999'/><nd ref='3'/><tag k='highway' v='path'/></way></osm>");
            Assert.That(result.buildings, Is.Empty); Assert.That(result.roads, Is.Empty);
            Assert.That(result.warnings.Exists(w => w.Contains("entire feature skipped")), Is.True);
        }
        [Test] public void OpenBuildingsAndBuildingNoDoNotBecomeSolids()
        {
            var result = OsmParser.Parse("<osm>" + Nodes + "<way id='1'><nd ref='1'/><nd ref='2'/><nd ref='3'/><tag k='building' v='yes'/></way><way id='2'>" + Ring + "<tag k='building' v='no'/></way></osm>");
            Assert.That(result.buildings, Is.Empty);
        }
        [Test] public void DuplicateNodeConflictInvalidatesDependentFeatures()
        {
            var result = OsmParser.Parse("<osm>" + Nodes + "<node id='1' lon='114' lat='30'/><way id='1'>" + Ring + "<tag k='building' v='yes'/></way></osm>");
            Assert.That(result.nodes.ContainsKey(1), Is.False); Assert.That(result.buildings, Is.Empty);
        }
        [Test] public void MultipolygonAndHighwayAreasAreReportedWithoutFillingHoles()
        {
            var result = OsmParser.Parse("<osm>" + Nodes + "<way id='1'>" + Ring + "<tag k='building' v='yes'/></way><way id='2'>" + Ring + "<tag k='highway' v='pedestrian'/><tag k='area' v='yes'/></way><relation id='9'><member type='way' ref='1' role='outer'/><tag k='type' v='multipolygon'/><tag k='building' v='yes'/></relation></osm>");
            Assert.That(result.buildings, Is.Empty); Assert.That(result.roads, Is.Empty);
            Assert.That(result.unsupportedBuildingRelations, Is.EqualTo(1)); Assert.That(result.skippedAreaRoads, Is.EqualTo(1));
        }
        [Test] public void XmlExternalEntitiesAreRejected()
        { Assert.Throws<System.Xml.XmlException>(() => OsmParser.Parse("<!DOCTYPE osm [<!ENTITY x SYSTEM 'file:///unused'>]><osm>&x;</osm>")); }
        [Test] public void AttributionComponentIsInRuntimeAssembly()
        {
            Assert.That(typeof(OsmAttribution).Assembly.GetName().Name, Is.EqualTo("EnglishStrike.Wuhan.Runtime"));
            var go = new GameObject("attribution"); objects.Add(go);
            Assert.That(go.AddComponent<OsmAttribution>().text, Does.Contain("OpenStreetMap"));
            Assert.That(OsmAttribution.CopyrightUrl, Is.EqualTo("https://www.openstreetmap.org/copyright"));
        }
    }
}
