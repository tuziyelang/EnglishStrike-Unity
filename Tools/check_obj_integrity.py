"""Read-only OBJ integrity audit. Does not validate Unity rendering or PBR quality."""
import argparse
from pathlib import Path


def audit(path):
    counts = {"v": 0, "vt": 0, "vn": 0, "f": 0}
    errors = []
    uv = normals = 0
    for number, line in enumerate(Path(path).read_text(encoding="utf-8-sig").splitlines(), 1):
        parts = line.split()
        if not parts or parts[0].startswith("#"):
            continue
        kind = parts[0]
        if kind in ("v", "vt", "vn"):
            counts[kind] += 1
        elif kind == "f":
            counts["f"] += 1
            if len(parts) < 4:
                errors.append(f"{number}: face has fewer than three corners")
            for corner in parts[1:]:
                indices = corner.split("/")
                if len(indices) > 3:
                    errors.append(f"{number}: malformed corner {corner}")
                    continue
                for i, key in enumerate(("v", "vt", "vn")):
                    if i >= len(indices) or not indices[i]:
                        continue
                    try:
                        index = int(indices[i])
                        if index == 0 or abs(index) > counts[key]:
                            errors.append(f"{number}: invalid {key} index {index}")
                        if i == 1:
                            uv += 1
                        if i == 2:
                            normals += 1
                    except ValueError:
                        errors.append(f"{number}: nonnumeric {key} index")
    return counts, uv, normals, errors


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("objs", type=Path, nargs="+")
    args = parser.parse_args()
    invalid = False
    for path in args.objs:
        counts, uv, normals, errors = audit(path)
        print(f"{path}: {counts}, UV corners={uv}, normal corners={normals}, errors={len(errors)}")
        if not uv:
            print("  WARNING: no UV corners; textured PBR mapping not established")
        if not normals:
            print("  WARNING: no explicit normals; importer must generate normals")
        for error in errors[:20]:
            print("  ERROR:", error)
        invalid |= bool(errors) or not counts["f"]
    raise SystemExit(1 if invalid else 0)


if __name__ == "__main__":
    main()
