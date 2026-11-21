"""Read-only OBJ integrity audit. Does not validate Unity rendering or PBR quality."""
import argparse
import math
from pathlib import Path


def audit(path, include_coverage=False):
    counts = {"v": 0, "vt": 0, "vn": 0, "f": 0}
    errors = []
    invalid_positions = set()
    uv = normals = corners = 0
    for number, line in enumerate(Path(path).read_text(encoding="utf-8-sig").splitlines(), 1):
        parts = line.split()
        if not parts or parts[0].startswith("#"):
            continue
        kind = parts[0]
        if kind in ("v", "vt", "vn"):
            counts[kind] += 1
            if kind == "v":
                try:
                    if len(parts) < 4 or not all(math.isfinite(float(x)) for x in parts[1:4]):
                        raise ValueError("invalid coordinates")
                except ValueError:
                    invalid_positions.add(counts["v"])
                    errors.append(f"{number}: invalid vertex coordinates")
        elif kind == "f":
            counts["f"] += 1
            corners += len(parts) - 1
            if len(parts) < 4:
                errors.append(f"{number}: face has fewer than three corners")
            for corner in parts[1:]:
                indices = corner.split("/")
                if len(indices) > 3:
                    errors.append(f"{number}: malformed corner {corner}")
                    continue
                valid = [False, False, False]
                for i, key in enumerate(("v", "vt", "vn")):
                    if i >= len(indices) or not indices[i]:
                        continue
                    try:
                        index = int(indices[i])
                        if index == 0 or abs(index) > counts[key]:
                            errors.append(f"{number}: invalid {key} index {index}")
                            continue
                        if key == "v" and (index if index > 0 else counts["v"] + index + 1) in invalid_positions:
                            errors.append(f"{number}: face references invalid vertex {index}")
                            continue
                        valid[i] = True
                    except ValueError:
                        errors.append(f"{number}: nonnumeric {key} index")
                # UV/normal coverage requires a usable position vertex too.
                if valid[0] and valid[1]:
                    uv += 1
                if valid[0] and valid[2]:
                    normals += 1
    if include_coverage:
        return counts, uv, normals, corners, errors
    return counts, uv, normals, errors


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("objs", type=Path, nargs="+")
    args = parser.parse_args()
    invalid = False
    for path in args.objs:
        counts, uv, normals, corners, errors = audit(path, include_coverage=True)
        print(f"{path}: {counts}, valid UV corners={uv}/{corners}, valid normal corners={normals}/{corners}, errors={len(errors)}")
        if uv < corners:
            print(f"  WARNING: {corners - uv} face corners lack valid UVs; textured PBR mapping is incomplete")
        if normals < corners:
            print(f"  WARNING: {corners - normals} face corners lack valid explicit normals; importer must generate normals")
        for error in errors[:20]:
            print("  ERROR:", error)
        invalid |= bool(errors) or not counts["f"]
    raise SystemExit(1 if invalid else 0)


if __name__ == "__main__":
    main()
