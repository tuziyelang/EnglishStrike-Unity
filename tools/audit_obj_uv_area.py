#!/usr/bin/env python3
"""Read-only OBJ UV-area audit. Degenerate UVs can break tangent-space normal mapping."""
import argparse
import json
import math
from pathlib import Path

def uv_index(token, count):
    if not token or not token.lstrip('+-').isascii() or not token.lstrip('+-').isdigit():
        raise ValueError("invalid UV index")
    n = int(token)
    if not n or abs(n) > count:
        raise ValueError("UV index out of range")
    return n - 1 if n > 0 else count + n

def audit(text, epsilon=1e-12):
    uvs = []
    result = dict(faces=0, triangles=0, missing_uv_faces=0,
                  degenerate_uv_triangles=0, invalid_faces=0, example_lines=[])
    for lineno, line in enumerate(text.splitlines(), 1):
        parts = line.split('#', 1)[0].split()
        if not parts:
            continue
        if parts[0] == "vt":
            try:
                if len(parts) < 3:
                    raise ValueError("incomplete UV")
                pair = (float(parts[1]), float(parts[2]))
                if not all(math.isfinite(v) for v in pair):
                    raise ValueError("nonfinite UV")
                uvs.append(pair)
            except ValueError:
                uvs.append(None)
        elif parts[0] == "f":
            result["faces"] += 1
            try:
                if len(parts) < 4:
                    raise ValueError("too few corners")
                corners = []
                for token in parts[1:]:
                    fields = token.split('/')
                    if len(fields) > 3 or not fields[0]:
                        raise ValueError("invalid corner")
                    if len(fields) < 2 or not fields[1]:
                        corners = []
                        break
                    pair = uvs[uv_index(fields[1], len(uvs))]
                    if pair is None:
                        raise ValueError("invalid UV")
                    corners.append(pair)
                if not corners:
                    result["missing_uv_faces"] += 1
                    continue
                for i in range(1, len(corners) - 1):
                    a, b, c = corners[0], corners[i], corners[i + 1]
                    area2 = abs((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]))
                    result["triangles"] += 1
                    if area2 <= epsilon:
                        result["degenerate_uv_triangles"] += 1
                        if len(result["example_lines"]) < 20:
                            result["example_lines"].append(lineno)
            except ValueError:
                result["invalid_faces"] += 1
                if len(result["example_lines"]) < 20:
                    result["example_lines"].append(lineno)
    return result

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("obj", type=Path)
    parser.add_argument("--epsilon", type=float, default=1e-12)
    args = parser.parse_args()
    if not math.isfinite(args.epsilon) or args.epsilon < 0:
        parser.error("epsilon must be finite and nonnegative")
    print(json.dumps(audit(args.obj.read_text(encoding="utf-8", errors="replace"), args.epsilon), indent=2))

if __name__ == "__main__":
    main()
