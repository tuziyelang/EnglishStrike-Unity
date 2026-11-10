#!/usr/bin/env python3
"""Read-only OBJ geometry index audit. No third-party dependencies."""
import argparse
import json
import math
from pathlib import Path


def audit(text):
    counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
    issues = []
    positions = [None]  # OBJ vertex indices are 1-based; invalid records keep their slots.
    for lineno, line in enumerate(text.splitlines(), 1):
        fields = line.partition('#')[0].split()
        if not fields:
            continue
        tag = fields[0]
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
            required = 3 if tag in ('v', 'vn') else 1
            coordinates = None
            if len(fields) - 1 < required:
                issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
            else:
                try:
                    values = [float(value) for value in fields[1:]]
                    if not all(math.isfinite(value) for value in values):
                        raise ValueError('non-finite')
                    if tag == 'v':
                        coordinates = tuple(values[:3])
                except ValueError:
                    issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
            if tag == 'v':
                positions.append(coordinates)
        elif tag == 'f':
            counts['f'] += 1
            if len(fields) < 4:
                issues.append({'line': lineno, 'code': 'face_too_small'})
            vertex_indices = []
            for corner in fields[1:]:
                parts = corner.split('/')
                if (len(parts) > 3 or not parts[0] or
                        (len(parts) == 2 and not parts[1]) or
                        (len(parts) == 3 and not parts[2])):
                    issues.append({'line': lineno, 'code': 'invalid_corner'})
                    continue
                for index, kind in enumerate(('v', 'vt', 'vn')):
                    if index >= len(parts) or not parts[index]:
                        continue
                    try:
                        value = int(parts[index])
                    except ValueError:
                        issues.append({'line': lineno, 'code': 'invalid_' + kind + '_index'})
                        continue
                    if kind == 'v':
                        vertex_indices.append(value if value > 0 else counts['v'] + value + 1)
                    if value == 0 or (value > 0 and value > counts[kind]) or (value < 0 and -value > counts[kind]):
                        issues.append({'line': lineno, 'code': 'out_of_range_' + kind})
            if len(vertex_indices) == len(fields) - 1 and len(set(vertex_indices)) < 3:
                issues.append({'line': lineno, 'code': 'degenerate_face_repeated_vertices'})
            # For triangles, distinguish three different indices from three non-collinear points.
            if (len(fields) == 4 and len(vertex_indices) == 3 and
                    all(0 < i < len(positions) and positions[i] is not None for i in vertex_indices)):
                a, b, c = (positions[i] for i in vertex_indices)
                u = tuple(b[k] - a[k] for k in range(3))
                v = tuple(c[k] - a[k] for k in range(3))
                lu, lv = math.hypot(*u), math.hypot(*v)
                if lu == 0 or lv == 0:
                    issues.append({'line': lineno, 'code': 'degenerate_face_zero_area'})
                elif math.isfinite(lu) and math.isfinite(lv):
                    un = tuple(x / lu for x in u)
                    vn = tuple(x / lv for x in v)
                    cross = (un[1]*vn[2] - un[2]*vn[1],
                             un[2]*vn[0] - un[0]*vn[2],
                             un[0]*vn[1] - un[1]*vn[0])
                    if math.hypot(*cross) <= 1e-12:
                        issues.append({'line': lineno, 'code': 'degenerate_face_zero_area'})
    return {'counts': counts, 'issues': issues, 'valid': not issues}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', type=Path)
    args = parser.parse_args()
    report = audit(args.obj.read_text(encoding='utf-8-sig'))
    print(json.dumps(report, indent=2))
    raise SystemExit(0 if report['valid'] else 1)


if __name__ == '__main__':
    main()
