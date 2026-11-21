#!/usr/bin/env python3
"""Detect non-planar OBJ polygons before Unity/Blender triangulation.

Usage: python tools/check_obj_nonplanar.py path/to/model.obj
Exit 1 if any polygon fails; this is geometry validation, not a render test.
"""
import argparse
import math
from pathlib import Path


def audit(path, tolerance=1e-4):
    vertices, findings = [], []
    for line_no, raw in enumerate(Path(path).read_text(encoding="utf-8-sig").splitlines(), 1):
        parts = raw.split("#", 1)[0].split()
        if not parts:
            continue
        if parts[0] == "v":
            try:
                point = tuple(float(x) for x in parts[1:4])
                if len(point) != 3 or not all(math.isfinite(x) for x in point):
                    raise ValueError("invalid vertex")
            except ValueError:
                findings.append((line_no, "invalid vertex"))
                vertices.append(None)
            else:
                vertices.append(point)
        elif parts[0] == "f" and len(parts) >= 5:
            try:
                ids = [int(token.split("/")[0]) for token in parts[1:]]
            except ValueError:
                findings.append((line_no, "invalid vertex index"))
                continue
            if any(i == 0 or abs(i) > len(vertices) for i in ids):
                findings.append((line_no, "invalid vertex index"))
                continue
            p = [vertices[i - 1 if i > 0 else len(vertices) + i] for i in ids]
            if any(point is None for point in p):
                findings.append((line_no, "face references invalid vertex"))
                continue
            base = p[0]
            normal = None
            for j in range(1, len(p)-1):
                a = [p[j][k]-base[k] for k in range(3)]
                b = [p[j+1][k]-base[k] for k in range(3)]
                n = (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
                mag = math.sqrt(sum(x*x for x in n))
                if not math.isfinite(mag):
                    findings.append((line_no, "nonfinite polygon geometry"))
                    normal = "invalid"
                    break
                if mag > 1e-12:
                    normal = tuple(x/mag for x in n)
                    break
            if normal == "invalid":
                continue
            if normal is None:
                findings.append((line_no, "degenerate polygon"))
                continue
            scale = max(math.dist(base, point) for point in p)
            if not math.isfinite(scale):
                findings.append((line_no, "nonfinite polygon geometry"))
                continue
            distances = [abs(sum(normal[k]*(point[k]-base[k]) for k in range(3))) for point in p]
            if not all(math.isfinite(d) for d in distances):
                findings.append((line_no, "nonfinite polygon geometry"))
                continue
            if scale and max(distances) > tolerance*scale:
                findings.append((line_no, "nonplanar polygon"))
    return findings


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("obj", nargs="+", type=Path)
    parser.add_argument("--tolerance", type=float, default=1e-4)
    args = parser.parse_args()
    if not math.isfinite(args.tolerance) or args.tolerance < 0:
        parser.error("tolerance must be finite and nonnegative")
    count = 0
    for path in args.obj:
        for line, reason in audit(path, args.tolerance):
            print(f"{path}:{line}: {reason}")
            count += 1
    return 1 if count else 0


if __name__ == "__main__":
    raise SystemExit(main())
