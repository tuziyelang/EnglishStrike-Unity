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
        fields = line.partition('#')[0].split()
        if not fields:
            continue
        tag = fields[0]
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
            required = 3 if tag in ('v', 'vn') else 1
            components = len(fields) - 1
            if (components < required or
                    (tag == 'v' and components > 4) or
                    (tag == 'vn' and components != 3) or
                    (tag == 'vt' and components > 3)):
                issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
            else:
                try:
                    values = [float(value) for value in fields[1:]]
                    if not all(math.isfinite(value) for value in values):
                        raise ValueError('non-finite')
                    if tag == 'v' and len(values) == 4 and values[3] == 0:
                        raise ValueError('zero homogeneous w')
                except ValueError:
                    issues.append({'line': lineno, 'code': 'invalid_' + tag + '_coordinates'})
        elif tag == 'f':
            counts['f'] += 1
            if len(fields) < 4:
                issues.append({'line': lineno, 'code': 'face_too_small'})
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
                        value = int(parts[index])
                    except ValueError:
                        issues.append({'line': lineno, 'code': 'invalid_' + kind + '_index'})
                        continue
                    if value == 0 or (value > 0 and value > counts[kind]) or (value < 0 and -value > counts[kind]):
                        issues.append({'line': lineno, 'code': 'out_of_range_' + kind})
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
