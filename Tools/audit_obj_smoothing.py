#!/usr/bin/env python3
"""Read-only OBJ smoothing and explicit-normal audit. No third-party dependencies."""
import argparse
import json
import math
from pathlib import Path


def inspect_obj(path):
    normals = faces = missing = invalid = smooth = flat = 0
    smoothing = "off"
    vertices = 0
    normal_vectors = []
    seen_corners = {}
    discontinuities = set()
    with Path(path).open(encoding="utf-8-sig", errors="replace") as stream:
        for line in stream:
            parts = line.split("#", 1)[0].split()
            if not parts:
                continue
            kind, *args = parts
            if kind == "v":
                vertices += 1
            elif kind == "vn":
                normals += 1
                try:
                    normal_vectors.append(tuple(float(x) for x in args[:3]))
                except ValueError:
                    normal_vectors.append(None)
            elif kind == "s":
                smoothing = args[0].lower() if args else "off"
            elif kind == "f":
                faces += 1
                smooth += smoothing not in ("off", "0")
                flat += smoothing in ("off", "0")
                for corner in args:
                    fields = corner.split("/")
                    if len(fields) < 3 or not fields[2]:
                        missing += 1
                        continue
                    try:
                        index = int(fields[2])
                        if index == 0 or (index > 0 and index > normals) or (index < 0 and -index > normals):
                            invalid += 1
                        elif smoothing not in ("off", "0"):
                            vertex_index = int(fields[0])
                            if vertex_index == 0 or (vertex_index > 0 and vertex_index > vertices) or (vertex_index < 0 and -vertex_index > vertices):
                                continue
                            vertex_key = vertex_index if vertex_index > 0 else vertices + vertex_index + 1
                            normal = normal_vectors[index - 1 if index > 0 else index]
                            if normal is None or len(normal) != 3 or not all(math.isfinite(x) for x in normal):
                                continue
                            length = math.sqrt(sum(x * x for x in normal))
                            if length == 0:
                                continue
                            key = (smoothing, vertex_key)
                            unit = tuple(x / length for x in normal)
                            for prior in seen_corners.get(key, ()):
                                if sum(a * b for a, b in zip(prior, unit)) < 0.5:
                                    discontinuities.add(key)
                                    break
                            seen_corners.setdefault(key, []).append(unit)
                    except (ValueError, IndexError):
                        invalid += 1
    warnings = []
    if missing:
        warnings.append("Missing explicit corner normals: visual shading review required")
    if invalid:
        warnings.append("Invalid normal indices")
    if smooth and flat:
        warnings.append("Mixed smoothing: inspect hard-edge transitions")
    if discontinuities:
        warnings.append("Divergent explicit normals within a smoothing group: inspect UV seams and shading")
    return dict(path=str(path), faces=faces, normal_records=normals, smooth_faces=smooth,
                flat_faces=flat, missing_normal_corners=missing,
                invalid_normal_references=invalid, divergent_smooth_vertices=len(discontinuities), warnings=warnings)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="+", type=Path)
    parser.add_argument("--strict", action="store_true")
    args = parser.parse_args()
    files = [p for path in args.paths for p in
             (sorted(path.rglob("*.obj")) if path.is_dir() else [path])]
    results = [inspect_obj(p) for p in files]
    print(json.dumps(results, indent=2))
    return int(args.strict and any(r["invalid_normal_references"] for r in results))


if __name__ == "__main__":
    raise SystemExit(main())
