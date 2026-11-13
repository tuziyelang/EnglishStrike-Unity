#!/usr/bin/env python3
"""Audit real OBJ geometry for invalid positions, UVs, normals and faces.

Offline and read-only; returns nonzero on failed checks.
"""
import argparse
import json
import math
from pathlib import Path


def audit(path):
    vertices, uvs, normals, problems = [], [], [], []
    triangles = 0
    for line_number, raw in enumerate(Path(path).read_text(encoding="utf-8-sig").splitlines(), 1):
        fields = raw.split("#", 1)[0].split()
        if not fields:
            continue
        kind, values = fields[0], fields[1:]
        try:
            if kind in ("v", "vt", "vn"):
                n = {"v": 3, "vt": 2, "vn": 3}[kind]
                if len(values) < n:
                    raise ValueError("incomplete coordinate")
                xyz = tuple(float(x) for x in values[:n])
                if not all(math.isfinite(x) for x in xyz):
                    raise ValueError("non-finite coordinate")
                if kind == "vn" and sum(x * x for x in xyz) <= 1e-20:
                    raise ValueError("zero-length vertex normal")
                {"v": vertices, "vt": uvs, "vn": normals}[kind].append(xyz)
            elif kind == "f":
                if len(values) < 3:
                    raise ValueError("face needs at least three corners")
                corners = []
                for token in values:
                    parts = token.split("/")
                    if len(parts) != 3 or not all(parts):
                        raise ValueError("face requires v/vt/vn")
                    indices = []
                    for part, count in zip(parts, (len(vertices), len(uvs), len(normals))):
                        index = int(part)
                        if index == 0 or abs(index) > count:
                            raise ValueError("face index out of bounds")
                        indices.append(index - 1 if index > 0 else count + index)
                    corners.append(indices)
                for i in range(1, len(corners) - 1):
                    tri = (corners[0], corners[i], corners[i + 1])
                    p = [vertices[c[0]] for c in tri]
                    a = [p[1][j] - p[0][j] for j in range(3)]
                    b = [p[2][j] - p[0][j] for j in range(3)]
                    cross = (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
                    if not all(math.isfinite(x) for x in cross) or sum(x*x for x in cross) <= 1e-20:
                        problems.append(f"line {line_number}: degenerate geometry triangle")
                    t = [uvs[c[1]] for c in tri]
                    area = (t[1][0]-t[0][0])*(t[2][1]-t[0][1])-(t[1][1]-t[0][1])*(t[2][0]-t[0][0])
                    if not math.isfinite(area) or abs(area) <= 1e-12:
                        problems.append(f"line {line_number}: degenerate UV triangle")
                    triangles += 1
        except (ValueError, OverflowError) as exc:
            problems.append(f"line {line_number}: {exc}")
    if not triangles:
        problems.append("no valid triangles")
    return {"file": str(path), "vertices": len(vertices), "uvs": len(uvs),
            "normals": len(normals), "triangles": triangles,
            "ok": not problems, "errors": problems}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("obj", nargs="+", type=Path)
    args = parser.parse_args()
    results = [audit(p) for p in args.obj]
    print(json.dumps(results, indent=2))
    raise SystemExit(0 if all(x["ok"] for x in results) else 1)
