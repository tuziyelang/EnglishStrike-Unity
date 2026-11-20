#!/usr/bin/env python3
"""Offline OBJ face/UV/normal index audit; no third-party dependencies."""
import argparse
import math
from pathlib import Path

def inspect(path):
    counts = {"v": 0, "vt": 0, "vn": 0, "f": 0, "triangles": 0}
    issues = []
    with Path(path).open(encoding="utf-8-sig", errors="replace") as stream:
        for line_number, line in enumerate(stream, 1):
            parts = line.split('#', 1)[0].split()
            if not parts or parts[0] == "#":
                continue
            kind = parts[0]
            if kind in ("v", "vt", "vn"):
                counts[kind] += 1
                required = {"v": 3, "vt": 2, "vn": 3}[kind]
                maximum = {"v": 4, "vt": 3, "vn": 3}[kind]
                if len(parts) - 1 > maximum:
                    issues.append(f"{line_number}: {kind} has more than {maximum} components")
                    continue
                if len(parts) - 1 < required:
                    issues.append(f"{line_number}: {kind} has fewer than {required} components")
                    continue
                try:
                    values = [float(value) for value in parts[1:]]
                    if not all(math.isfinite(value) for value in values):
                        raise ValueError("non-finite component")
                    if kind == "v" and len(values) == 4 and values[3] == 0:
                        raise ValueError("zero homogeneous weight")
                    if kind == "vn" and all(component == 0 for component in values):
                        raise ValueError("zero-length normal")
                except ValueError as error:
                    issues.append(f"{line_number}: invalid {kind} components ({error})")
            elif kind == "f":
                counts["f"] += 1
                if len(parts) < 4:
                    issues.append(f"{line_number}: face has fewer than three vertices")
                    continue
                counts["triangles"] += len(parts) - 3
                # Normalize OBJ negative indices to detect repeated positions.
                seen_positions = set()
                for corner in parts[1:]:
                    try:
                        raw = int(corner.split("/", 1)[0])
                    except ValueError:
                        continue  # Invalid indices are reported below.
                    position = raw if raw > 0 else counts["v"] + raw + 1
                    if position in seen_positions:
                        issues.append(f"{line_number}: repeated vertex position {position} in face")
                    seen_positions.add(position)
                for token in parts[1:]:
                    fields = token.split("/")
                    if len(fields) > 3:
                        issues.append(f"{line_number}: malformed face corner {token}")
                        continue
                    for index, key in enumerate(("v", "vt", "vn")):
                        if index >= len(fields) or not fields[index]:
                            issues.append(f"{line_number}: missing {key} index")
                            continue
                        try:
                            value = int(fields[index])
                        except ValueError:
                            issues.append(f"{line_number}: invalid {key} index")
                            continue
                        if value == 0 or (value > 0 and value > counts[key]) or (value < 0 and -value > counts[key]):
                            issues.append(f"{line_number}: out-of-range {key} index {value}")
    if not counts["f"]:
        issues.append("no faces")
    if not counts["vt"]:
        issues.append("no UV coordinates")
    if not counts["vn"]:
        issues.append("no vertex normals")
    return counts, issues

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("models", nargs="+", type=Path)
    args = parser.parse_args()
    failed = False
    for path in args.models:
        try:
            counts, issues = inspect(path)
        except OSError as error:
            print(f"{path}: ERROR {error}")
            failed = True
            continue
        print(f"{path}: {counts}")
        for issue in issues:
            print(f"  ERROR {issue}")
        failed |= bool(issues)
    return int(failed)

if __name__ == "__main__":
    raise SystemExit(main())
