"""Audit PNG/JPEG texture dimensions and RGBA32 mip memory upper bound.

Requires Pillow. This is a source-asset audit, NOT Unity import validation.
"""
import argparse
import json
import warnings
from pathlib import Path
from PIL import Image, UnidentifiedImageError


def audit(root: Path, max_dimension=1024):
    findings = []
    for path in sorted(root.rglob("*")):
        if path.is_symlink() or not path.is_file() or path.suffix.lower() not in {".png", ".jpg", ".jpeg"}:
            continue
        entry = {"path": path.relative_to(root).as_posix()}
        try:
            with warnings.catch_warnings():
                warnings.simplefilter("error", Image.DecompressionBombWarning)
                with Image.open(path) as img:
                    img.verify()
                with Image.open(path) as img:
                    expected_format = "PNG" if path.suffix.lower() == ".png" else "JPEG"
                    if img.format != expected_format:
                        raise ValueError("texture_extension_format_mismatch")
                    img.load()  # verify() checks structure, not full pixel decoding
                    width, height = img.size
                    entry.update(width=width, height=height, mode=img.mode)
                    if max(width, height) > max_dimension:
                        entry["warning"] = "exceeds_max_dimension"
                    entry["rgba32_mip_bytes_upper_bound"] = sum(
                        max(1, width >> level) * max(1, height >> level) * 4
                        for level in range(max(width, height).bit_length())
                    )
        except (UnidentifiedImageError, Image.DecompressionBombWarning, Image.DecompressionBombError, OSError, ValueError) as exc:
            entry["error"] = type(exc).__name__
        findings.append(entry)
    return findings


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("root", type=Path)
    parser.add_argument("--max-dimension", type=int, default=1024)
    parser.add_argument("--max-total-mib", type=float, default=None,
                        help="Fail if summed RGBA32 mip upper bound exceeds this MiB budget")
    args = parser.parse_args()
    if not args.root.is_dir() or args.max_dimension < 1 or (args.max_total_mib is not None and (not 0 <= args.max_total_mib < float("inf"))):
        parser.error("root must be a directory and max-dimension positive")
    results = audit(args.root, args.max_dimension)
    total_bytes = sum(x.get("rgba32_mip_bytes_upper_bound", 0) for x in results)
    over_budget = args.max_total_mib is not None and total_bytes > args.max_total_mib * 1024 * 1024
    print(json.dumps({"textures": results, "count": len(results),
                      "rgba32_mip_total_bytes_upper_bound": total_bytes,
                      "over_total_budget": over_budget}, indent=2))
    return int(over_budget or any("error" in x for x in results))


if __name__ == "__main__":
    raise SystemExit(main())
