#!/usr/bin/env python3
"""Offline OBJ PBR source gate; stdlib only. Does not modify assets."""
import argparse
import json
import math
from pathlib import Path


def _zero_area(vertices):
    """Detect exactly collinear OBJ face corners without scale-dependent tolerance."""
    if len(vertices) < 3:
        return True
    origin = vertices[0]
    for i in range(1, len(vertices) - 1):
        a = [vertices[i][j] - origin[j] for j in range(3)]
        b = [vertices[i + 1][j] - origin[j] for j in range(3)]
        cross = (a[1]*b[2] - a[2]*b[1],
                 a[2]*b[0] - a[0]*b[2],
                 a[0]*b[1] - a[1]*b[0])
        if any(component != 0 for component in cross):
            return False
    return True


def inspect_obj(text):
    positions = texcoords = normals = faces = 0
    missing_uv = missing_normal = invalid_indices = degenerate = 0
    material_faces = {}
    vertex_positions = []
    invalid_coordinates = 0
    active_material = '(unset)'
    for raw in text.splitlines():
        line = raw.split('#', 1)[0].strip()
        if not line or line.startswith('#'):
            continue
        parts = line.split()
        op = parts[0]
        if op in ('v', 'vt', 'vn'):
            expected = {'v': 3, 'vt': 1, 'vn': 3}[op]
            values = []
            try:
                values = [float(value) for value in parts[1:]]
                if len(values) < expected or not all(math.isfinite(value) for value in values):
                    invalid_coordinates += 1
            except ValueError:
                invalid_coordinates += 1
            if op == 'v':
                positions += 1
                vertex_positions.append(tuple(values[:3]) if len(values) >= 3 and all(math.isfinite(v) for v in values[:3]) else None)
            elif op == 'vt': texcoords += 1
            else: normals += 1
        elif op == 'usemtl': active_material = ' '.join(parts[1:]) or '(empty)'
        elif op == 'f':
            faces += 1
            material_faces[active_material] = material_faces.get(active_material, 0) + 1
            vertices = parts[1:]
            if len(vertices) < 3: degenerate += 1
            ids = []
            face_missing_uv = face_missing_normal = False
            for token in vertices:
                fields = token.split('/')
                # Reject malformed references beyond v/vt/vn.
                if len(fields) > 3:
                    invalid_indices += 1
                for i, count in ((0, positions), (1, texcoords), (2, normals)):
                    value = fields[i] if i < len(fields) else ''
                    if not value:
                        if i == 0: invalid_indices += 1
                        if i == 1: face_missing_uv = True
                        if i == 2: face_missing_normal = True
                        continue
                    try:
                        index = int(value)
                        if index == 0 or (index > 0 and index > count) or (index < 0 and -index > count):
                            invalid_indices += 1
                        if i == 0 and index != 0 and ((index > 0 and index <= count) or (index < 0 and -index <= count)):
                            ids.append(index if index > 0 else count + index + 1)
                    except ValueError: invalid_indices += 1
            if len(ids) != len(set(ids)):
                degenerate += 1
            elif len(ids) >= 3 and all(vertex_positions[idx - 1] is not None for idx in ids):
                corners = [vertex_positions[idx - 1] for idx in ids]
                # A zero-length polygon edge breaks triangulation even if its total area is nonzero.
                if any(corners[i] == corners[(i + 1) % len(corners)] for i in range(len(corners))) or _zero_area(corners):
                    degenerate += 1
            missing_uv += face_missing_uv
            missing_normal += face_missing_normal
    return dict(positions=positions, texcoords=texcoords, normals=normals, faces=faces,
                faces_missing_uv=missing_uv, faces_missing_normals=missing_normal,
                invalid_indices=invalid_indices, invalid_coordinates=invalid_coordinates, degenerate_faces=degenerate,
                material_faces=material_faces,
                uv_ready=faces > 0 and missing_uv == 0 and invalid_indices == 0 and invalid_coordinates == 0 and degenerate == 0)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', nargs='+', type=Path)
    parser.add_argument('--fail-on-missing-uv', action='store_true')
    parser.add_argument('--fail-on-missing-normals', action='store_true',
                        help='Require a normal reference on every face corner')
    args = parser.parse_args()
    failed = False
    for path in args.obj:
        report = inspect_obj(path.read_text(encoding='utf-8', errors='replace'))
        print(json.dumps({'file': str(path), **report}, ensure_ascii=False, sort_keys=True))
        failed |= report['faces'] == 0 or report['invalid_indices'] > 0 or report['invalid_coordinates'] > 0 or report['degenerate_faces'] > 0
        failed |= args.fail_on_missing_uv and not report['uv_ready']
        failed |= args.fail_on_missing_normals and (report['faces'] == 0 or report['faces_missing_normals'] > 0)
    raise SystemExit(1 if failed else 0)


if __name__ == '__main__': main()
