#!/usr/bin/env python3
"""Read-only offline OBJ topology gate for extracted licensed laser rifle.

Usage: python3 tools/verify_laser_obj.py path/to/ES_Laser_Rifle.obj
No external dependencies, Unity, network or paid services.
"""
import argparse
import math
from pathlib import Path

EXPECTED_FACES = 8000



def triangle_has_area(positions, indices):
    """Scale-relative cross-product test; works for tiny and large OBJ units."""
    a, b, c = (positions[i - 1] for i in indices)
    u = [b[k] - a[k] for k in range(3)]
    v = [c[k] - a[k] for k in range(3)]
    cross = (u[1] * v[2] - u[2] * v[1],
             u[2] * v[0] - u[0] * v[2],
             u[0] * v[1] - u[1] * v[0])
    scale = max(sum(t * t for t in u), sum(t * t for t in v),
                sum((c[k] - b[k]) ** 2 for k in range(3)))
    return scale > 0 and sum(x * x for x in cross) > 1e-20 * scale * scale

def validate_obj(path: Path, expected_faces: int = EXPECTED_FACES):
    positions, uvs, normals = [], [], []
    faces = 0
    materials = set()
    active_material = None
    with path.open("r", encoding="utf-8-sig") as stream:
        for line_number, raw in enumerate(stream, 1):
            line = raw.strip()
            if not line or line.startswith("#"):
                continue
            tokens = line.split()
            tag, args = tokens[0], tokens[1:]
            if tag in ("v", "vt", "vn"):
                count = {"v": 3, "vt": 2, "vn": 3}[tag]
                if len(args) < count:
                    raise ValueError(f"line {line_number}: incomplete {tag}")
                vals = tuple(float(x) for x in args[:count])
                if not all(math.isfinite(x) for x in vals):
                    raise ValueError(f"line {line_number}: nonfinite {tag}")
                {"v": positions, "vt": uvs, "vn": normals}[tag].append(vals)
            elif tag == "usemtl":
                material = " ".join(args)
                if not material:
                    raise ValueError(f"line {line_number}: empty material")
                active_material = material
            elif tag == "f":
                if active_material is None:
                    raise ValueError(f"line {line_number}: face without material assignment")
                if len(args) != 3:
                    raise ValueError(f"line {line_number}: expected triangle")
                position_indices = []
                for corner in args:
                    fields = corner.split("/")
                    if len(fields) != 3 or not all(fields):
                        raise ValueError(f"line {line_number}: missing position/UV/normal")
                    position_indices.append(int(fields[0]))
                    for idx, collection in zip(fields, (positions, uvs, normals)):
                        value = int(idx)
                        if value <= 0 or value > len(collection):
                            raise ValueError(f"line {line_number}: invalid index {value}")
                if not triangle_has_area(positions, position_indices):
                    raise ValueError(f"line {line_number}: zero-area or degenerate triangle")
                materials.add(active_material)
                faces += 1
    if faces != expected_faces:
        raise ValueError(f"face count {faces}, expected {expected_faces}")
    if not positions or not uvs or not normals:
        raise ValueError("missing position, UV, or normal records")
    if not materials:
        raise ValueError("no material assignment")
    return {"faces": faces, "vertices": len(positions), "uvs": len(uvs),
            "normals": len(normals), "materials": sorted(materials)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("obj", type=Path)
    parser.add_argument("--faces", type=int, default=EXPECTED_FACES)
    args = parser.parse_args()
    print(validate_obj(args.obj, args.faces))


if __name__ == "__main__":
    main()
