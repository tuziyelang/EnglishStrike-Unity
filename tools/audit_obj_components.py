#!/usr/bin/env python3
"""Report disconnected OBJ vertex islands; multiple islands are not automatically errors."""
import argparse
import json
import math
from collections import defaultdict
from pathlib import Path

def audit(text):
    parent = {}
    coords = []
    vertices = faces = degenerate_faces = zero_length_edges = 0
    used = set()
    def root(x):
        parent.setdefault(x, x)
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x
    def union(a, b):
        a, b = root(a), root(b)
        if a != b:
            parent[b] = a
    for line_no, line in enumerate(text.splitlines(), 1):
        s = line.split('#', 1)[0].strip().split()
        if not s:
            continue
        if s[0] == 'v':
            if len(s) < 4:
                raise ValueError(f'line {line_no}: vertex needs three coordinates')
            try:
                xyz = tuple(float(x) for x in s[1:4])
            except ValueError as e:
                raise ValueError(f'line {line_no}: invalid vertex coordinates') from e
            if not all(math.isfinite(x) for x in xyz):
                raise ValueError(f'line {line_no}: non-finite vertex coordinates')
            coords.append(xyz)
            vertices += 1
        elif s[0] == 'f':
            if len(s) < 4:
                raise ValueError(f'line {line_no}: face needs at least 3 corners')
            ids = []
            for token in s[1:]:
                try:
                    raw = int(token.split('/')[0])
                except ValueError as e:
                    raise ValueError(f'line {line_no}: invalid vertex index') from e
                idx = raw if raw > 0 else vertices + raw + 1
                if raw == 0 or not 1 <= idx <= vertices:
                    raise ValueError(f'line {line_no}: vertex index out of range')
                ids.append(idx)
            if len(set(ids)) != len(ids):
                degenerate_faces += 1
            zero_length_edges += sum(coords[a - 1] == coords[b - 1] for a, b in zip(ids, ids[1:] + ids[:1]))
            for idx in ids[1:]:
                union(ids[0], idx)
            used.update(ids)
            faces += 1
    groups = defaultdict(set)
    for v in used:
        groups[root(v)].add(v)
    return {'vertices': vertices, 'faces': faces, 'degenerate_faces': degenerate_faces, 'zero_length_face_edges': zero_length_edges, 'used_vertices': len(used),
            'unused_vertices': vertices - len(used), 'islands': len(groups),
            'island_vertex_counts': sorted((len(g) for g in groups.values()), reverse=True)}

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('obj', type=Path)
    args = p.parse_args()
    print(json.dumps(audit(args.obj.read_text(encoding='utf-8-sig')), indent=2))

if __name__ == '__main__':
    main()
