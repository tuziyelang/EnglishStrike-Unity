#!/usr/bin/env python3
"""Read-only OBJ smoothing and explicit-normal audit. No third-party dependencies."""
import argparse
import json
from pathlib import Path


def inspect_obj(path):
    normals = faces = missing = invalid = smooth = flat = 0
    smoothing = "off"
    with Path(path).open(encoding="utf-8-sig", errors="replace") as stream:
        for line in stream:
            parts = line.split("#", 1)[0].split()
            if not parts:
                continue
            kind, *args = parts
            if kind == "vn":
                normals += 1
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
                    except ValueError:
                        invalid += 1
    warnings = []
    if missing:
        warnings.append("Missing explicit corner normals: visual shading review required")
    if invalid:
        warnings.append("Invalid normal indices")
    if smooth and flat:
        warnings.append("Mixed smoothing: inspect hard-edge transitions")
    return dict(path=str(path), faces=faces, normal_records=normals, smooth_faces=smooth,
                flat_faces=flat, missing_normal_corners=missing,
                invalid_normal_references=invalid, warnings=warnings)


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
