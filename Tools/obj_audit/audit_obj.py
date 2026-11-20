#!/usr/bin/env python3
"""Offline OBJ/MTL integrity audit; no Unity Editor required."""
import argparse
import math
from pathlib import Path

def audit(path):
    errors = []
    counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
    libraries, used, defined = set(), set(), set()
    for number, line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(), 1):
        parts = line.strip().split()
        if not parts or parts[0].startswith('#'):
            continue
        tag, *args = parts
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
            required = {'v': 3, 'vt': 1, 'vn': 3}[tag]
            if len(args) < required:
                errors.append(f'line {number}: {tag} has too few components')
            else:
                try:
                    if any(not math.isfinite(float(value)) for value in args):
                        errors.append(f'line {number}: non-finite {tag} coordinate')
                except ValueError:
                    errors.append(f'line {number}: invalid {tag} coordinate')
        elif tag == 'mtllib':
            libraries.update(args)
        elif tag == 'usemtl' and args:
            used.add(' '.join(args))
        elif tag == 'f':
            counts['f'] += 1
            if len(args) < 3:
                errors.append(f'line {number}: face has fewer than three corners')
            for corner in args:
                indices = corner.split('/')
                if (len(indices) > 3 or not indices[0]
                        or (len(indices) == 2 and not indices[1])
                        or (len(indices) == 3 and not indices[2])):
                    errors.append(f'line {number}: malformed corner {corner}')
                    continue
                for value, key in zip(indices, ('v', 'vt', 'vn')):
                    if not value:
                        continue
                    try:
                        index = int(value)
                    except ValueError:
                        errors.append(f'line {number}: invalid {key} index {value}')
                        continue
                    count = counts[key]
                    if index == 0 or (index > 0 and index > count) or (index < 0 and -index > count):
                        errors.append(f'line {number}: out-of-range {key} index {index}')
    for library in sorted(libraries):
        if Path(library).is_absolute() or '..' in Path(library).parts:
            errors.append(f'unsafe material library path: {library}')
            continue
        mtl = path.parent / library
        if not mtl.is_file():
            errors.append(f'missing material library: {library}')
            continue
        for line in mtl.read_text(encoding='utf-8-sig').splitlines():
            parts = line.strip().split(maxsplit=1)
            if len(parts) == 2 and parts[0] == 'newmtl':
                defined.add(parts[1])
    for material in sorted(used - defined):
        errors.append(f'undefined material: {material}')
    if not counts['f']:
        errors.append('no faces')
    return errors, counts

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', nargs='+', type=Path)
    args = parser.parse_args()
    failed = False
    for path in args.obj:
        if not path.is_file():
            print(f'{path}: missing OBJ')
            failed = True
            continue
        errors, counts = audit(path)
        print(f'{path}: {counts}; {len(errors)} issue(s)')
        for error in errors:
            print('  ' + error)
        failed |= bool(errors)
    return int(failed)

if __name__ == '__main__':
    raise SystemExit(main())
