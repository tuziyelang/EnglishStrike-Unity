#!/usr/bin/env python3
"""Offline Wavefront MTL duplicate-name and numeric-value audit (stdlib only)."""
import argparse
import math
from pathlib import Path


def audit_mtl(text):
    errors = []
    seen = set()
    current = None
    numeric = {"Ka": 3, "Kd": 3, "Ks": 3, "Ke": 3, "Ns": 1, "Ni": 1, "d": 1, "Tr": 1}
    for line_no, raw in enumerate(text.splitlines(), 1):
        line = raw.split("#", 1)[0].strip()
        if not line:
            continue
        parts = line.split()
        tag, values = parts[0], parts[1:]
        if tag == "newmtl":
            if len(values) != 1:
                errors.append(f"{line_no}: newmtl requires exactly one name")
                current = None
            else:
                current = values[0]
                if current in seen:
                    errors.append(f"{line_no}: duplicate material name {current}")
                seen.add(current)
        elif tag in numeric:
            if current is None:
                errors.append(f"{line_no}: {tag} precedes newmtl")
            if len(values) != numeric[tag]:
                errors.append(f"{line_no}: {tag} requires {numeric[tag]} numeric values")
                continue
            try:
                numbers = [float(v) for v in values]
            except ValueError:
                errors.append(f"{line_no}: {tag} contains nonnumeric value")
                continue
            if not all(math.isfinite(n) for n in numbers):
                errors.append(f"{line_no}: {tag} contains nonfinite value")
            if not all(math.isfinite(n) for n in numbers):
                continue
            if tag in {"Ka", "Kd", "Ks", "Ke", "d", "Tr"} and any(n < 0 or n > 1 for n in numbers):
                errors.append(f"{line_no}: {tag} outside [0,1]")
            if tag == "Ns" and not 0 <= numbers[0] <= 1000:
                errors.append(f"{line_no}: Ns outside Wavefront [0,1000]")
            if tag == "Ni" and numbers[0] <= 0:
                errors.append(f"{line_no}: Ni must be positive")
    if not seen:
        errors.append("no materials declared")
    return errors


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("files", nargs="+", type=Path)
    args = parser.parse_args()
    failed = False
    for path in args.files:
        problems = audit_mtl(path.read_text(encoding="utf-8"))
        for problem in problems:
            print(f"{path}: {problem}")
        failed |= bool(problems)
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
