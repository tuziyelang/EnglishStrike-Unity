#!/usr/bin/env python3
"""Report OBJ shading readiness without claiming a Unity import or render."""
import argparse
import json
from pathlib import Path


def inspect_obj(path):
    counts = {'vertices': 0, 'uvs': 0, 'normals': 0, 'faces': 0,
              'faces_missing_uv': 0, 'faces_missing_normal': 0,
              'faces_without_material': 0}
    materials = set()
    current_material = None
    mtllibs = []
    with Path(path).open(encoding='utf-8-sig', errors='replace') as source:
        for line in source:
            parts = line.split('#', 1)[0].split()
            if not parts:
                continue
            tag, *args = parts
            if tag == 'v': counts['vertices'] += 1
            elif tag == 'vt': counts['uvs'] += 1
            elif tag == 'vn': counts['normals'] += 1
            elif tag == 'mtllib': mtllibs.extend(args)
            elif tag == 'usemtl':
                current_material = ' '.join(args) if args else None
                if current_material: materials.add(current_material)
            elif tag == 'f':
                counts['faces'] += 1
                if not current_material: counts['faces_without_material'] += 1
                if any(len(token.split('/')) < 2 or not token.split('/')[1] for token in args):
                    counts['faces_missing_uv'] += 1
                if any(len(token.split('/')) < 3 or not token.split('/')[2] for token in args):
                    counts['faces_missing_normal'] += 1
    declared = set()
    missing_libraries = []
    for library in mtllibs:
        candidate = Path(path).parent / library
        if not candidate.is_file():
            missing_libraries.append(library)
            continue
        for line in candidate.read_text(encoding='utf-8-sig', errors='replace').splitlines():
            tokens = line.split('#', 1)[0].split()
            if tokens and tokens[0] == 'newmtl' and len(tokens) > 1:
                declared.add(' '.join(tokens[1:]))
    return {'path': str(path), **counts,
            'undefined_materials': sorted(materials - declared),
            'missing_material_libraries': sorted(set(missing_libraries))}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('objects', nargs='+', type=Path)
    parser.add_argument('--strict', action='store_true', help='Fail on missing UV/normal or material references')
    args = parser.parse_args()
    results = [inspect_obj(path) for path in args.objects]
    print(json.dumps(results, indent=2, ensure_ascii=False))
    if args.strict and any(r['faces_missing_uv'] or r['faces_missing_normal'] or
                           r['faces_without_material'] or r['undefined_materials'] or
                           r['missing_material_libraries'] for r in results):
        raise SystemExit(1)


if __name__ == '__main__':
    main()
