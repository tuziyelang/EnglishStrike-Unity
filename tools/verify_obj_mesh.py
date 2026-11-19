#!/usr/bin/env python3
"""Check OBJ face indices, UV/normal presence, finite coordinates and triangle area.

Usage: python tools/verify_obj_mesh.py model.obj --require-uv --require-normal
"""
import argparse
import math
from pathlib import Path

def inspect(path, require_uv=False, require_normal=False):
    vertices, uvs, normals = [], [], []
    faces = triangles = 0
    errors = []
    for line_no, raw in enumerate(Path(path).read_text(encoding='utf-8-sig').splitlines(), 1):
        s = raw.split('#', 1)[0].strip()
        if not s:
            continue
        parts = s.split()
        kind, vals = parts[0], parts[1:]
        try:
            if kind == 'v':
                if len(vals) < 3: raise ValueError('vertex needs 3 coordinates')
                p = tuple(map(float, vals[:3]))
                if not all(map(math.isfinite, p)): raise ValueError('nonfinite vertex')
                if len(vals) >= 4:
                    w = float(vals[3])
                    if not math.isfinite(w) or w == 0: raise ValueError('invalid homogeneous vertex weight')
                vertices.append(p)
            elif kind == 'vt':
                if len(vals) < 2: raise ValueError('UV needs 2 coordinates')
                uv = tuple(map(float, vals[:2]))
                if not all(map(math.isfinite, uv)): raise ValueError('nonfinite UV')
                if len(vals) >= 3 and not math.isfinite(float(vals[2])):
                    raise ValueError('nonfinite UV depth')
                uvs.append(uv)
            elif kind == 'vn':
                if len(vals) < 3: raise ValueError('normal needs 3 coordinates')
                n = tuple(map(float, vals[:3]))
                if not all(map(math.isfinite, n)) or not math.isfinite(sum(t*t for t in n)) or sum(t*t for t in n) < 1e-16:
                    raise ValueError('invalid normal')
                normals.append(n)
            elif kind == 'f':
                if len(vals) < 3: raise ValueError('face needs 3 corners')
                indices = []
                for corner in vals:
                    fields = corner.split('/')
                    if len(fields) > 3: raise ValueError('invalid face corner')
                    for k, array, required in ((0, vertices, True), (1, uvs, require_uv), (2, normals, require_normal)):
                        token = fields[k] if k < len(fields) else ''
                        if not token:
                            if required: raise ValueError(('vertex', 'UV', 'normal')[k] + ' missing')
                            continue
                        index = int(token)
                        if index == 0: raise ValueError('OBJ indices cannot be zero')
                        resolved = index-1 if index > 0 else len(array)+index
                        if not 0 <= resolved < len(array): raise ValueError('index out of range')
                        if k == 0: indices.append(resolved)
                for j in range(1, len(indices)-1):
                    a, b, c = (vertices[indices[k]] for k in (0, j, j+1))
                    ab = [b[k]-a[k] for k in range(3)]
                    ac = [c[k]-a[k] for k in range(3)]
                    cross = (ab[1]*ac[2]-ab[2]*ac[1], ab[2]*ac[0]-ab[0]*ac[2], ab[0]*ac[1]-ab[1]*ac[0])
                    if not all(math.isfinite(x) for x in cross): raise ValueError('triangle area overflow')
                    area_sq = sum(x*x for x in cross)
                    if not math.isfinite(area_sq): raise ValueError('triangle area overflow')
                    if area_sq <= 1e-20: raise ValueError('degenerate triangle')
                    triangles += 1
                faces += 1
        except (ValueError, OverflowError) as exc:
            errors.append(f'{line_no}: {exc}')
    if not vertices: errors.append('no vertices')
    if not faces: errors.append('no faces')
    return {'vertices': len(vertices), 'uvs': len(uvs), 'normals': len(normals),
            'faces': faces, 'triangles': triangles, 'errors': errors}

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('obj', type=Path)
    p.add_argument('--require-uv', action='store_true')
    p.add_argument('--require-normal', action='store_true')
    args = p.parse_args()
    result = inspect(args.obj, args.require_uv, args.require_normal)
    print(result)
    return int(bool(result['errors']))

if __name__ == '__main__':
    raise SystemExit(main())
