#!/usr/bin/env python3
"""Read-only OBJ geometry preflight (stdlib only). Checks vertex indices and zero-area fan triangles."""
import argparse
import math
from pathlib import Path

def audit(path):
    vertices, issues, faces = [], [], 0
    with open(path, encoding="utf-8-sig", errors="replace") as stream:
        for lineno, line in enumerate(stream, 1):
            parts = line.split("#", 1)[0].split()
            if not parts:
                continue
            if parts[0] == "v":
                try:
                    coords = [float(x) for x in parts[1:]]
                    if len(coords) not in (3, 4) or not all(math.isfinite(x) for x in coords):
                        raise ValueError()
                    # OBJ homogeneous vertices use x/w, y/w, z/w; w=0 is invalid.
                    w = coords[3] if len(coords) == 4 else 1.0
                    if w == 0.0:
                        raise ValueError()
                    xyz = tuple(v / w for v in coords[:3])
                    if not all(math.isfinite(x) for x in xyz):
                        raise ValueError()
                    vertices.append(xyz)
                except ValueError:
                    issues.append(f"{lineno}: invalid vertex")
            elif parts[0] == "f":
                faces += 1
                try:
                    indices = []
                    for token in parts[1:]:
                        i = int(token.split("/")[0])
                        if i == 0 or (i > 0 and i > len(vertices)) or (i < 0 and -i > len(vertices)):
                            raise ValueError()
                        indices.append(i - 1 if i > 0 else len(vertices) + i)
                    if len(indices) < 3 or len(set(indices)) < 3:
                        raise ValueError()
                    a = vertices[indices[0]]
                    for j in range(1, len(indices) - 1):
                        b, c = vertices[indices[j]], vertices[indices[j + 1]]
                        ab = [b[k] - a[k] for k in range(3)]
                        ac = [c[k] - a[k] for k in range(3)]
                        cross = (ab[1]*ac[2]-ab[2]*ac[1], ab[2]*ac[0]-ab[0]*ac[2], ab[0]*ac[1]-ab[1]*ac[0])
                        area2 = sum(x*x for x in cross)
                        if not math.isfinite(area2) or area2 < 1e-20:
                            raise ValueError()
                except (ValueError, IndexError):
                    issues.append(f"{lineno}: invalid or degenerate face")
    return len(vertices), faces, issues

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="+", type=Path)
    args = parser.parse_args()
    failed = False
    for root in args.paths:
        for path in ([root] if root.is_file() else sorted(root.rglob("*.obj"))):
            vertices, faces, issues = audit(path)
            print(f"{path}: {vertices} vertices, {faces} faces, {len(issues)} issues")
            for issue in issues[:20]:
                print("  " + issue)
            failed |= bool(issues)
    return int(failed)

if __name__ == "__main__":
    raise SystemExit(main())
