#!/usr/bin/env python3
"""Audit OBJ triangle UV orientation for tangent-space normal map readiness."""
import argparse
import json
import math
from pathlib import Path


def audit(text):
    uv = []
    counts = dict(positive=0, negative=0, degenerate=0, missing_uv=0,
                  invalid_index=0, non_triangle=0)
    for raw in text.splitlines():
        parts = raw.strip().split()
        if not parts or parts[0].startswith('#'):
            continue
        if parts[0] == 'vt':
            try:
                values = tuple(float(v) for v in parts[1:3])
                if len(values) != 2 or not all(math.isfinite(v) for v in values):
                    raise ValueError()
                uv.append(values)
            except ValueError:
                uv.append(None)
        if parts[0] != 'f':
            continue
        if len(parts) != 4:
            counts['non_triangle'] += 1
            continue
        try:
            indices = []
            for corner in parts[1:]:
                fields = corner.split('/')
                if len(fields) < 2 or not fields[1]:
                    raise KeyError()
                index = int(fields[1])
                index = index - 1 if index > 0 else len(uv) + index
                if index < 0 or index >= len(uv) or uv[index] is None:
                    raise IndexError()
                indices.append(uv[index])
            a, b, c = indices
            area2 = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
            counts['degenerate' if abs(area2) <= 1e-12 else
                   ('positive' if area2 > 0 else 'negative')] += 1
        except KeyError:
            counts['missing_uv'] += 1
        except (IndexError, ValueError):
            counts['invalid_index'] += 1
    counts['mixed_orientation'] = counts['positive'] > 0 and counts['negative'] > 0
    return counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', type=Path)
    args = parser.parse_args()
    result = audit(args.obj.read_text(encoding='utf-8', errors='replace'))
    print(json.dumps(result, indent=2))
    return int(bool(result['missing_uv'] or result['invalid_index'] or
                    result['degenerate'] or result['non_triangle']))


if __name__ == '__main__':
    raise SystemExit(main())
