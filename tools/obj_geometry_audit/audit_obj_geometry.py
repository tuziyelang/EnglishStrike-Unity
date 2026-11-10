#!/usr/bin/env python3
"""Read-only OBJ geometry index audit. No third-party dependencies."""
import argparse
import json
import math
from pathlib import Path


def audit(text):
    counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
    issues = []
    for lineno, line in enumerate(text.splitlines(), 1):
        source = line.partition('#')[0].rstrip()
        if source.endswith('\\'):
            issues.append({'line': lineno, 'code': 'unsupported_line_continuation'})
        fields = source.split()
        if not fields:
            continue
        tag = fields[0]
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
            required = 3 if tag in ('v', 'vn') else 1
            if len(fields) - 1 < required:
                issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
            else:
                try:
                    values = [float(value) for value in fields[1:]]
                    if not all(math.isfinite(value) for value in values):
                        raise ValueError('non-finite')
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
                    token = parts[index]
                    digits = token.lstrip('+-')
                    if not digits or not digits.isascii() or not digits.isdecimal():
                        issues.append({'line': lineno, 'code': 'invalid_' + kind + '_index'})
                        continue
                    try:
                        value = int(token)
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
