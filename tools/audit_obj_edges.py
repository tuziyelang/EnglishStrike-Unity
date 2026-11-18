#!/usr/bin/env python3
"""Read-only OBJ edge topology audit. Boundaries may be intentional."""
import argparse
import collections
import json
from pathlib import Path

def audit(text):
    vertices = 0
    edges = collections.Counter()
    directed = collections.Counter()
    triangles = 0
    invalid = []
    for line_no, raw in enumerate(text.splitlines(), 1):
        fields = raw.split('#', 1)[0].split()
        if not fields:
            continue
        if fields[0] == 'v':
            vertices += 1
        elif fields[0] == 'f':
            corners = []
            try:
                for token in fields[1:]:
                    index = int(token.split('/')[0])
                    index = vertices + index + 1 if index < 0 else index
                    if not 1 <= index <= vertices:
                        raise ValueError('vertex index out of range')
                    corners.append(index)
                if len(corners) < 3 or len(set(corners)) != len(corners):
                    raise ValueError('degenerate or repeated face corner')
            except (ValueError, IndexError) as exc:
                invalid.append({'line': line_no, 'error': str(exc)})
                continue
            for i in range(1, len(corners) - 1):
                tri = (corners[0], corners[i], corners[i + 1])
                for j in range(3):
                    a, b = tri[j], tri[(j + 1) % 3]
                    edges[tuple(sorted((a, b)))] += 1
                    directed[(a, b)] += 1
                triangles += 1
    winding_conflicts = sum(
        n == 2 and (directed[(a, b)] == 2 or directed[(b, a)] == 2)
        for (a, b), n in edges.items()
    )
    return {'vertices': vertices, 'triangles': triangles,
            'boundary_edges': sum(n == 1 for n in edges.values()),
            'nonmanifold_edges': sum(n > 2 for n in edges.values()),
            'winding_conflict_edges': winding_conflicts,
            'invalid_faces': invalid}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', type=Path)
    args = parser.parse_args()
    result = audit(args.obj.read_text(encoding='utf-8-sig', errors='replace'))
    print(json.dumps(result, ensure_ascii=False, indent=2))
    raise SystemExit(2 if result['invalid_faces'] or result['nonmanifold_edges'] or result['winding_conflict_edges'] else 0)

if __name__ == '__main__':
    main()
