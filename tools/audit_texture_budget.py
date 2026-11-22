#!/usr/bin/env python3
"""Read-only PNG/JPEG texture dimension audit for Android asset preparation."""
import argparse
import json
import struct
from pathlib import Path

def dimensions(path):
    with path.open("rb") as f:
        head = f.read(24)
        if head.startswith(b"\x89PNG\r\n\x1a\n") and head[12:16] == b"IHDR":
            return struct.unpack(">II", head[16:24])
        if head[:2] != b"\xff\xd8":
            raise ValueError("not PNG/JPEG")
        f.seek(2)
        while True:
            marker = f.read(1)
            if not marker:
                raise ValueError("JPEG SOF missing")
            if marker != b"\xff":
                continue
            code = f.read(1)
            while code == b"\xff":
                code = f.read(1)
            if not code or code == b"\xd9":
                raise ValueError("JPEG SOF missing")
            if code in (b"\x00", b"\x01") or 0xd0 <= code[0] <= 0xd8:
                continue
            length_bytes = f.read(2)
            if len(length_bytes) != 2:
                raise ValueError("truncated JPEG segment")
            length = struct.unpack(">H", length_bytes)[0]
            if length < 2:
                raise ValueError("invalid JPEG segment")
            if code[0] in {0xc0,0xc1,0xc2,0xc3,0xc5,0xc6,0xc7,0xc9,0xca,0xcb,0xcd,0xce,0xcf}:
                data = f.read(5)
                if len(data) != 5:
                    raise ValueError("truncated JPEG SOF")
                h, w = struct.unpack(">HH", data[1:])
                return w, h
            f.seek(length - 2, 1)

def audit(root, limit):
    rows = []
    for p in sorted(root.rglob("*")):
        if not p.is_file() or p.suffix.lower() not in {".png", ".jpg", ".jpeg"}:
            continue
        try:
            w, h = dimensions(p)
            if not w or not h:
                raise ValueError("zero dimension")
            flags = []
            if max(w, h) > limit:
                flags.append("over_dimension_limit")
            if (w & (w - 1)) or (h & (h - 1)):
                flags.append("non_power_of_two")
            rows.append({"path": p.relative_to(root).as_posix(), "width": w, "height": h,
                         "rgba32_mib": round(w * h * 4 / 1048576, 2), "flags": flags})
        except (OSError, ValueError, struct.error) as exc:
            rows.append({"path": p.relative_to(root).as_posix(),
                         "flags": ["unreadable_header"], "error": str(exc)})
    return rows

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--max-dimension", type=int, default=2048)
    args = parser.parse_args()
    if not args.root.is_dir() or args.max_dimension < 1:
        parser.error("root must be a directory and max dimension positive")
    rows = audit(args.root, args.max_dimension)
    print(json.dumps({"note": "RGBA32 estimates are uncompressed base-level approximations, not measured GPU memory or ASTC size", "textures": rows}, indent=2))
    return int(any(row["flags"] for row in rows))

if __name__ == "__main__":
    raise SystemExit(main())
