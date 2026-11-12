#!/usr/bin/env python3
"""Validate OBJ face indices against declarations available at each face."""
import argparse
import json
from pathlib import Path


def inspect_indices(path):
    """OBJ indices are 1-based; negative indices are relative to preceding declarations."""
    sizes = {'v': 0, 'vt': 0, 'vn': 0}
    invalid = {'vertex': 0, 'uv': 0, 'normal': 0}
    for line in Path(path).read_text(encoding='utf-8-sig', errors='replace').splitlines():
        parts = line.split('#', 1)[0].split()
        if not parts:
            continue
        if parts[0] in sizes:
            sizes[parts[0]] += 1
        elif parts[0] == 'f':
            for token in parts[1:]:
                fields = token.split('/')
                for index, (key, label) in enumerate((('v', 'vertex'), ('vt', 'uv'), ('vn', 'normal'))):
                    if index >= len(fields) or not fields[index]:
                        continue
                    raw = fields[index]
                    try:
                        if not raw.lstrip('-').isascii() or not raw.lstrip('-').isdigit():
                            raise ValueError
                        value = int(raw)
                    except ValueError:
                        invalid[label] += 1
                        continue
                    if value == 0 or (value > 0 and value > sizes[key]) or (value < 0 and -value > sizes[key]):
                        invalid[label] += 1
    return invalid


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('objects', nargs='+', type=Path)
    parser.add_argument('--strict', action='store_true')
    args = parser.parse_args()
    results = {str(path): inspect_indices(path) for path in args.objects}
    print(json.dumps(results, indent=2))
    if args.strict and any(any(counts.values()) for counts in results.values()):
        raise SystemExit(1)


if __name__ == '__main__':
    main()
