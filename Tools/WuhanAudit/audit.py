#!/usr/bin/env python3
"""Independent OSM/math + metadata audit. Does NOT compile or execute C#/Unity.
Run from repository root: python3 Tools/WuhanAudit/audit.py --output <log.json>
Geometry below is a Python reference used to assess input validity; production
triangulation, persistence, rendering and physics require the Unity tests.
"""
import argparse
import collections
import hashlib
import json
import math
from pathlib import Path
import re
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
MAP = ROOT / 'Assets/EnglishStrike/WuhanMap'
SCALE_X = 111320 * math.cos(math.radians(30.5470))
EPS = 1e-5


def local(lon, lat):
    return ((lon - 114.2976) * SCALE_X, -(lat - 30.5470) * 110540)


def cross(a, b, c):
    return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def subtract(a, b):
    return tuple(x-y for x, y in zip(a, b))


def normal(a, b, c):
    u, v = subtract(b, a), subtract(c, a)
    return (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])


def on_segment(a, b, p):
    return abs(cross(a, b, p)) <= EPS and dot(subtract(p, a), subtract(p, b)) <= EPS


def intersect(a, b, c, d):
    x, y, z, w = cross(a, b, c), cross(a, b, d), cross(c, d, a), cross(c, d, b)
    return ((x > EPS and y < -EPS or x < -EPS and y > EPS) and
            (z > EPS and w < -EPS or z < -EPS and w > EPS)) or any((
                on_segment(a, b, c), on_segment(a, b, d), on_segment(c, d, a), on_segment(c, d, b)))


def triangulate_reference(ring):
    pts = []
    for p in ring:
        if not all(math.isfinite(x) for x in p):
            raise ValueError('non-finite')
        if not pts or dot(subtract(pts[-1], p), subtract(pts[-1], p)) > EPS*EPS:
            pts.append(p)
    if len(pts) > 1 and dot(subtract(pts[0], pts[-1]), subtract(pts[0], pts[-1])) <= EPS*EPS:
        pts.pop()
    changed = True
    while changed and len(pts) >= 3:
        changed = False
        for i, b in enumerate(pts):
            a, c = pts[i-1], pts[(i+1) % len(pts)]
            if abs(cross(a, b, c)) <= EPS and dot(subtract(b, a), subtract(b, c)) <= 0:
                pts.pop(i)
                changed = True
                break
    n = len(pts)
    if n < 3:
        raise ValueError('short ring')
    for i in range(n):
        for j in range(i+1, n):
            if j == (i+1) % n or i == (j+1) % n:
                continue
            if intersect(pts[i], pts[(i+1) % n], pts[j], pts[(j+1) % n]):
                raise ValueError('non-simple')
    area = sum(pts[i][0]*pts[(i+1) % n][1]-pts[(i+1) % n][0]*pts[i][1] for i in range(n))/2
    if abs(area) <= EPS/2:
        raise ValueError('zero area')
    if area < 0:
        pts.reverse()
    remaining, triangles = list(range(n)), []
    while len(remaining) > 3:
        for i, b in enumerate(remaining):
            a, c = remaining[i-1], remaining[(i+1) % len(remaining)]
            if cross(pts[a], pts[b], pts[c]) <= EPS:
                continue
            if any(all(cross(pts[u], pts[v], pts[p]) >= -EPS for u, v in ((a, b), (b, c), (c, a)))
                   for p in remaining if p not in (a, b, c)):
                continue
            triangles.append((a, c, b))
            remaining.pop(i)
            break
        else:
            raise ValueError('incomplete ear clipping')
    a, b, c = remaining
    if cross(pts[a], pts[b], pts[c]) <= EPS:
        raise ValueError('degenerate last ear')
    triangles.append((a, c, b))
    assert len(triangles) == n-2
    roof_area = sum(-cross(pts[a], pts[b], pts[c])/2 for a, b, c in triangles)
    assert math.isclose(roof_area, abs(area), rel_tol=1e-6, abs_tol=1e-4)
    return pts, triangles


def tags(element):
    return {t.get('k'): t.get('v') for t in element.findall('tag')}


def source_indices(filename, list_name, variables):
    """Evaluate only literal Add index arithmetic read from the real source.
    This checks winding expressions, not the C# control flow or Unity normals.
    """
    source = (MAP / 'Runtime' / filename).read_text()
    expressions = re.findall(r'\b' + list_name + r'\.Add\(([sabc](?:\s*\+\s*\d+)?)\)', source)
    return [eval(expr, {'__builtins__': {}}, variables) for expr in expressions]


class IndependentChecks(unittest.TestCase):
    def test_source_road_index_winding_for_multiple_headings(self):
        indices = source_indices('WuhanRoadGenerator.cs', 'tris', {'s': 0})
        self.assertEqual(len(indices), 6)
        for dx, dz in ((10, 0), (-10, 0), (0, 10), (0, -10), (10, 10)):
            size = math.hypot(dx, dz)
            sx, sz = -dz/size, dx/size
            points = [(-sx, -sz), (sx, sz), (dx-sx, dz-sz), (dx+sx, dz+sz)]
            v = [(x, 10+x*.25+z*.5, z) for x, z in points]
            for i in range(0, 6, 3):
                self.assertGreater(normal(*(v[j] for j in indices[i:i+3]))[1], 0)

    def test_source_wall_index_winding(self):
        indices = source_indices('WuhanBuildingGenerator.cs', 'walls', {'s': 0})
        self.assertEqual(len(indices), 6)
        v = [(0, 0, 0), (4, 1, 0), (4, 8, 0), (0, 8, 0)]
        for i in range(0, 6, 3):
            self.assertGreater(dot(normal(*(v[j] for j in indices[i:i+3])), (0, 0, -1)), 0)

    def test_source_ear_index_winding(self):
        indices = source_indices('WuhanPolygon.cs', 'upwardTriangles', {'a': 0, 'b': 1, 'c': 2})
        self.assertEqual(len(indices), 3)
        self.assertGreater(normal(*([(0, 7, 0), (2, 7, 0), (2, 7, 2)][i] for i in indices))[1], 0)

    def test_reference_concave_both_orientations(self):
        ring = [(0, 0), (4, 0), (4, 2), (2, 2), (2, 4), (0, 4)]
        for r in (ring, ring[::-1]):
            p, t = triangulate_reference(r)
            self.assertEqual(len(t), 4)
            self.assertAlmostEqual(sum(-cross(p[a], p[b], p[c])/2 for a, b, c in t), 12)

    def test_reference_rejects_bowtie(self):
        with self.assertRaises(ValueError):
            triangulate_reference([(0, 0), (4, 4), (0, 4), (4, 0)])

    def test_reference_rejects_degenerate(self):
        with self.assertRaises(ValueError):
            triangulate_reference([(0, 0), (1, 0), (2, 0)])

    def test_reference_cleans_duplicates_collinear(self):
        p, t = triangulate_reference([(0, 0), (1, 0), (1, 0), (2, 0), (2, 2), (0, 2), (0, 0)])
        self.assertEqual((len(p), len(t)), (4, 2))

    def test_coordinate_axis_and_dimensions(self):
        self.assertEqual(local(114.2976, 30.5470), (0, 0))
        self.assertGreater(local(114.2986, 30.5470)[0], 0)
        self.assertLess(local(114.2976, 30.5480)[1], 0)
        self.assertAlmostEqual(SCALE_X*.0054, 517.6989684172777)
        self.assertAlmostEqual(110540*.0054, 596.916)


def audit_data():
    path = MAP / 'Data/wuhan-sample-300m.osm'
    content = path.read_bytes()
    tree = ET.fromstring(content)
    node_elements = tree.findall('node')
    nodes = {n.get('id'): (float(n.get('lon')), float(n.get('lat'))) for n in node_elements}
    ways, relations = tree.findall('way'), tree.findall('relation')
    buildings = [w for w in ways if tags(w).get('building') not in (None, 'no')]
    roads = [w for w in ways if 'highway' in tags(w)]
    multi = [r for r in relations if tags(r).get('type') == 'multipolygon']
    valid, invalid, crossings, triangle_count = [], [], [], 0
    for w in buildings:
        try:
            ring = [local(*nodes[nd.get('ref')]) for nd in w.findall('nd')]
            if w.findall('nd')[0].get('ref') != w.findall('nd')[-1].get('ref'):
                raise ValueError('open ring')
            p, tris = triangulate_reference(ring)
            valid.append(w.get('id'))
            triangle_count += len(tris)*2+len(p)*2
            if any(not(-.0027*SCALE_X <= x <= .0027*SCALE_X and -.0027*110540 <= z <= .0027*110540) for x, z in ring):
                crossings.append(w.get('id'))
        except (ValueError, KeyError, AssertionError) as e:
            invalid.append({'id': w.get('id'), 'error': str(e)})
    missing = [(w.get('id'), nd.get('ref')) for w in ways for nd in w.findall('nd') if nd.get('ref') not in nodes]
    return {
        'source_git_blob_sha1': hashlib.sha1(b'blob '+str(len(content)).encode()+b'\0'+content).hexdigest(),
        'source_sha256': hashlib.sha256(content).hexdigest(),
        'nodes': len(nodes), 'duplicate_node_ids': len(node_elements)-len(nodes), 'ways': len(ways), 'relations': len(relations),
        'missing_way_node_refs': missing, 'building_ways': len(buildings), 'reference_triangulatable_buildings': len(valid),
        'invalid_buildings': invalid, 'reference_building_triangles': triangle_count,
        'complete_buildings_crossing_download_bounds': crossings,
        'highway_ways': len(roads), 'highway_area_ways_skipped': sum(tags(w).get('area') == 'yes' for w in roads),
        'centreline_road_candidates_before_clipping': sum(tags(w).get('area') != 'yes' for w in roads),
        'multipolygons': [{'id': r.get('id'), 'tags': tags(r), 'members': [m.attrib for m in r.findall('member')]} for r in multi],
        'building_multipolygons': sum(tags(r).get('building') not in (None, 'no') for r in multi),
        'building_height_tags': sum('height' in tags(w) for w in buildings),
        'building_level_tags': sum('building:levels' in tags(w) for w in buildings),
        'raw_size_metres': [SCALE_X*.0054, 110540*.0054], 'playable_size_metres': [300, 300]
    }


def audit_metadata():
    guids = collections.defaultdict(list)
    malformed, missing = [], []
    for p in (ROOT/'Assets').rglob('*.meta'):
        match = re.search(r'^guid: ([a-f0-9]{32})$', p.read_text(), re.M)
        if not match:
            malformed.append(str(p.relative_to(ROOT)))
        else:
            guids[match[1]].append(str(p.relative_to(ROOT)))
    for p in list(MAP.rglob('*')) + [MAP]:
        if p.suffix != '.meta' and not Path(str(p)+'.meta').exists():
            missing.append(str(p.relative_to(ROOT)))
    duplicates = {g: paths for g, paths in guids.items() if len(paths) > 1}
    return {'meta_files_checked': sum(map(len, guids.values())), 'duplicate_guids': duplicates,
            'malformed_meta': malformed, 'missing_map_meta': missing}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    result = unittest.TextTestRunner(verbosity=2).run(unittest.defaultTestLoader.loadTestsFromTestCase(IndependentChecks))
    data, meta = audit_data(), audit_metadata()
    failed = not result.wasSuccessful() or bool(data['invalid_buildings'] or data['missing_way_node_refs'] or
                                              meta['duplicate_guids'] or meta['missing_map_meta'] or meta['malformed_meta'])
    report = {'scope': 'Python independent data/reference-math and source-index audit; not C# or Unity execution',
              'unity_editor_executed': False, 'csharp_compiled': False, 'reference_checks_run': result.testsRun,
              'reference_failures': len(result.failures), 'reference_errors': len(result.errors),
              'status': 'failed' if failed else 'passed', 'osm': data, 'metadata': meta}
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, indent=2, ensure_ascii=False)+'\n')
    print(json.dumps(report, ensure_ascii=False, indent=2))
    raise SystemExit(1 if failed else 0)


if __name__ == '__main__':
    main()
