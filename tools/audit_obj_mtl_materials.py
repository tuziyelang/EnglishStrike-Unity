#!/usr/bin/env python3
"""Audit OBJ/MTL material references; not proof of PBR quality or Unity import."""
import argparse
from pathlib import Path

def uncomment(raw: str) -> str:
    """Remove OBJ/MTL trailing comments before parsing references."""
    return raw.split('#', 1)[0].strip()

MAP_KEYS = {'map_Kd', 'map_Ks', 'map_Bump', 'bump', 'norm', 'map_Pr', 'map_Pm', 'map_Ke'}

def audit(obj: Path):
    errors, notes = [], []
    obj = obj.resolve()
    if not obj.is_file():
        return [f'missing OBJ: {obj}'], notes
    mtls, used = [], set()
    for raw in obj.read_text(encoding='utf-8-sig', errors='replace').splitlines():
        line = uncomment(raw)
        if line.startswith('mtllib '):
            mtls.extend(line.split()[1:])
        elif line.startswith('usemtl '):
            used.add(line[7:].strip())
    if not mtls:
        errors.append('OBJ has no mtllib reference')
    declared = set()
    texture_count = 0
    for name in mtls:
        path = (obj.parent / name).resolve()
        if not path.is_relative_to(obj.parent) or not path.is_file():
            errors.append(f'missing or unsafe MTL: {name}')
            continue
        for raw in path.read_text(encoding='utf-8-sig', errors='replace').splitlines():
            line = uncomment(raw)
            if not line or line.startswith('#'):
                continue
            parts = line.split(maxsplit=1)
            if parts[0] == 'newmtl' and len(parts) == 2:
                material = parts[1].strip()
                if material in declared:
                    errors.append(f'duplicate material: {material}')
                declared.add(material)
            if parts[0] in MAP_KEYS and len(parts) == 2:
                texture_count += 1
                filename = parts[1].strip()
                if filename.startswith('-'):
                    errors.append(f'texture map options require manual review: {filename}')
                    continue
                tex = (path.parent / filename).resolve()
                if not tex.is_relative_to(path.parent) or not tex.is_file():
                    errors.append(f'missing or unsafe texture: {filename}')
                elif tex.stat().st_size == 0:
                    errors.append(f'empty texture file: {filename}')
    for name in sorted(used - declared):
        errors.append(f'undefined material: {name}')
    if not texture_count:
        notes.append('no texture maps referenced; MTL colors alone do not demonstrate PBR')
    return errors, notes

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('objs', nargs='+', type=Path)
    args = parser.parse_args()
    failed = False
    for obj in args.objs:
        errors, notes = audit(obj)
        print(f'{obj}: {"FAIL" if errors else "PASS"}')
        for item in errors:
            print(f'  ERROR {item}')
        for item in notes:
            print(f'  NOTE {item}')
        failed |= bool(errors)
    return int(failed)

if __name__ == '__main__':
    raise SystemExit(main())
