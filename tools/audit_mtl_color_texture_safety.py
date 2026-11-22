#!/usr/bin/env python3
"""Offline validation of Wavefront MTL color and texture references."""
import math
from pathlib import Path

COLORS = {"Ka", "Kd", "Ks", "Ke", "Tf"}
MAPS = {"map_Ka", "map_Kd", "map_Ks", "map_Ke", "map_Bump", "bump", "norm", "disp", "decal", "map_d"}

def audit(path):
    path = Path(path)
    issues, materials = [], set()
    current = None
    for number, raw in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        parts = raw.split("#", 1)[0].split()
        if not parts:
            continue
        key, values = parts[0], parts[1:]
        if key == "newmtl":
            if len(values) != 1 or values[0] in materials:
                issues.append(f"{number}: missing or duplicate material")
            else:
                current = values[0]
                materials.add(current)
        elif key in COLORS:
            try:
                numbers = [float(x) for x in values]
                if len(numbers) not in (1, 3) or not all(math.isfinite(x) and 0 <= x <= 1 for x in numbers):
                    raise ValueError()
            except ValueError:
                issues.append(f"{number}: invalid {key} color")
        elif key in MAPS:
            if not values:
                issues.append(f"{number}: missing texture path")
                continue
            texture = values[-1].replace("\\", "/")
            ref = Path(texture)
            if ref.is_absolute() or ".." in ref.parts or ":" in texture or texture.startswith("//"):
                issues.append(f"{number}: unsafe texture path {texture}")
            else:
                # Resolve symlinks: a lexically safe name can still escape the asset folder.
                root = path.parent.resolve()
                target = (path.parent / ref).resolve()
                if not target.is_relative_to(root):
                    issues.append(f"{number}: unsafe texture path {texture} (symlink escape)")
                elif not target.is_file():
                    issues.append(f"{number}: missing texture {texture}")
        if key != "newmtl" and current is None:
            issues.append(f"{number}: property before newmtl")
    if not materials:
        issues.append("no materials declared")
    return issues

def selftest():
    import tempfile
    with tempfile.TemporaryDirectory() as folder:
        p = Path(folder) / "sample.mtl"
        p.write_text("newmtl ok\nKd 0.1 0.5 1\n")
        assert audit(p) == []
        p.write_text("newmtl ok\nKd nan 0 1\nmap_Kd ../secret.png\n")
        assert len(audit(p)) == 2
        p.write_text("newmtl ok\nnewmtl ok\n")
        assert len(audit(p)) == 1
        (Path(folder) / "inside.png").write_bytes(b"png fixture")
        p.write_text("newmtl ok\nmap_Kd inside.png\n")
        assert audit(p) == []
        outside = Path(folder).parent / (Path(folder).name + "-outside.png")
        try:
            outside.write_bytes(b"outside fixture")
            link = Path(folder) / "linked.png"
            link.symlink_to(outside)
            p.write_text("newmtl ok\nmap_Kd linked.png\n")
            assert any("symlink escape" in issue for issue in audit(p))
        finally:
            outside.unlink(missing_ok=True)
    print("selftest passed")

if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument("files", nargs="*", type=Path)
    parser.add_argument("--selftest", action="store_true")
    args = parser.parse_args()
    if args.selftest:
        selftest()
    errors = 0
    for file in args.files:
        for issue in audit(file):
            print(f"{file}: {issue}")
            errors += 1
    raise SystemExit(bool(errors))
