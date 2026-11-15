#!/usr/bin/env python3
"""Read-only OBJ geometry index audit. No third-party dependencies."""
import argparse
import json
import math
import re
from pathlib import Path


FLOAT32_MAX = 3.4028234663852886e38  # IEEE-754 binary32 finite maximum

OBJ_INDEX = re.compile(r'[+-]?[0-9]+\Z')
OBJ_FLOAT = re.compile(r'[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?\Z')


def audit(text):
    counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
    issues = []
    for lineno, line in enumerate(text.splitlines(), 1):
        fields = line.partition('#')[0].split()
        if not fields:
            continue
        tag = fields[0]
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
            minimum, maximum = {'v': (3, 4), 'vt': (1, 3), 'vn': (3, 3)}[tag]
            if not minimum <= len(fields) - 1 <= maximum:
                issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
            else:
                try:
                    if not all(OBJ_FLOAT.fullmatch(value) for value in fields[1:]):
                        raise ValueError('invalid OBJ numeric token')
                    values = [float(value) for value in fields[1:]]
                    if not all(math.isfinite(value) and abs(value) <= FLOAT32_MAX for value in values):
                        raise ValueError('non-finite')
                    if tag == 'vn' and all(value == 0 for value in values):
                        raise ValueError('zero-length vertex normal')
                    if tag == 'v' and len(values) == 4 and values[3] == 0:
                        raise ValueError('zero homogeneous vertex weight')
                except ValueError:
                    issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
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
                        if not OBJ_INDEX.fullmatch(parts[index]):
                            raise ValueError('invalid OBJ index token')
                        value = int(parts[index])
                    except ValueError:
                        issues.append({'line': lineno, 'code': 'invalid_' + kind + '_index'})
                        continue
                    if kind == 'v':
                        vertex_indices.append(value if value > 0 else counts['v'] + value + 1)
                    if value == 0 or (value > 0 and value > counts[kind]) or (value < 0 and -value > counts[kind]):
                        issues.append({'line': lineno, 'code': 'out_of_range_' + kind})
            if len(vertex_indices) == len(fields) - 1 and len(set(vertex_indices)) != len(vertex_indices):
                issues.append({'line': lineno, 'code': 'degenerate_face_repeated_vertices'})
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
