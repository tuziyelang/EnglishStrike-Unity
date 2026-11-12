#!/usr/bin/env python3
"""Add flat OBJ face normals to assets lacking normals; preserve UV/material references."""
import argparse
import math
from pathlib import Path

def repair(text):
    vertices, output, normals = [], [], []
    repaired = 0
    for lineno, line in enumerate(text.splitlines(keepends=True), 1):
        parts = line.split('#', 1)[0].split()
        if parts and parts[0] == 'v':
            if len(parts) < 4:
                raise ValueError(f'line {lineno}: invalid vertex')
            vertices.append(tuple(float(x) for x in parts[1:4]))
        if not parts or parts[0] != 'f':
            output.append(line)
            continue
        if len(parts) < 4:
            raise ValueError(f'line {lineno}: invalid face')
        corners = [x.split('/') for x in parts[1:]]
        if any(len(x) > 3 or not x[0] for x in corners):
            raise ValueError(f'line {lineno}: invalid corner')
        if all(len(x) == 3 and x[2] for x in corners):
            output.append(line)
            continue
        if any(len(x) == 3 and x[2] for x in corners):
            raise ValueError(f'line {lineno}: mixed normals')
        indices = []
        for c in corners:
            n = int(c[0])
            i = n - 1 if n > 0 else len(vertices) + n
            if n == 0 or not 0 <= i < len(vertices):
                raise ValueError(f'line {lineno}: vertex out of range')
            indices.append(i)
        nx = ny = nz = 0.0
        for a, b in zip(indices, indices[1:] + indices[:1]):
            x1, y1, z1 = vertices[a]
            x2, y2, z2 = vertices[b]
            nx += (y1-y2)*(z1+z2)
            ny += (z1-z2)*(x1+x2)
            nz += (x1-x2)*(y1+y2)
        length = math.sqrt(nx*nx+ny*ny+nz*nz)
        if not math.isfinite(length) or length < 1e-12:
            raise ValueError(f'line {lineno}: degenerate face')
        normals.append((nx/length, ny/length, nz/length))
        normal_index = sum(1 for l in output if l.lstrip().startswith('vn ')) + len(normals)
        revised = []
        for c in corners:
            if len(c) >= 2 and c[1]:
                revised.append(f'{c[0]}/{c[1]}/{normal_index}')
            else:
                revised.append(f'{c[0]}//{normal_index}')
        output.append('f ' + ' '.join(revised) + '\n')
        repaired += 1
    existing = sum(1 for l in output if l.lstrip().startswith('vn '))
    if existing and repaired:
        raise ValueError('existing normals: use a dedicated geometry editor for mixed assets')
    first_face = next((i for i, l in enumerate(output) if l.lstrip().startswith('f ')), len(output))
    output[first_face:first_face] = [f'vn {x:.9g} {y:.9g} {z:.9g}\n' for x,y,z in normals]
    return ''.join(output), repaired

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('source', type=Path)
    p.add_argument('destination', type=Path)
    args = p.parse_args()
    if args.source.resolve() == args.destination.resolve():
        p.error('destination must differ from source')
    result, count = repair(args.source.read_text(encoding='utf-8-sig'))
    args.destination.write_text(result, encoding='utf-8')
    print(f'Repaired {count} faces; output {args.destination}')

if __name__ == '__main__':
    main()
