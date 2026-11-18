#!/usr/bin/env python3
"""Flag collapsed UV triangles in OBJ meshes; no third-party dependencies."""
import argparse
from pathlib import Path


def audit(text):
    uvs = []
    bad = []
    for lineno, raw in enumerate(text.splitlines(), 1):
        s = raw.partition('#')[0].strip().split()
        if not s:
            continue
        if s[0] == 'vt' and len(s) >= 3:
            uvs.append((float(s[1]), float(s[2])))
        elif s[0] == 'f' and len(s) >= 4:
            indices = []
            for corner in s[1:]:
                parts = corner.split('/')
                if len(parts) < 2 or not parts[1]:
                    indices = []
                    break
                k = int(parts[1]); idx = k - 1 if k > 0 else len(uvs) + k
                if idx < 0 or idx >= len(uvs):
                    bad.append((lineno, 'invalid UV index'))
                    indices = []
                    break
                indices.append(idx)
            if len(indices) < 3:
                continue
            # OBJ polygon fan triangulation, same interpretation as common importers.
            for i in range(1, len(indices) - 1):
                a, b, c = (uvs[indices[j]] for j in (0, i, i + 1))
                area2 = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
                if abs(area2) <= 1e-12:
                    bad.append((lineno, 'collapsed UV triangle'))
    return bad


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('files', nargs='+', type=Path)
    args = p.parse_args()
    failures = 0
    for path in args.files:
        issues = audit(path.read_text(encoding='utf-8-sig', errors='replace'))
        for line, reason in issues:
            print(f'{path}:{line}: {reason}')
        failures += len(issues)
    return bool(failures)


if __name__ == '__main__':
    raise SystemExit(main())
