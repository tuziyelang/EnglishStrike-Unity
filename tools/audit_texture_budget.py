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


def summarize_memory(findings):
    """Sum decoded RGBA32 mip upper bounds, not actual GPU memory."""
    return sum(item.get("rgba32_mip_bytes_upper_bound", 0) for item in findings)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("root", type=Path)
    parser.add_argument("--max-dimension", type=int, default=1024)
    parser.add_argument("--max-total-mib", type=float, default=None,
                        help="fail when estimated total exceeds MiB budget")
    args = parser.parse_args()
    if not args.root.is_dir() or args.max_dimension < 1 or (args.max_total_mib is not None and args.max_total_mib < 0):
        parser.error("root must be a directory and max-dimension positive")
    results = audit(args.root, args.max_dimension)
    total = summarize_memory(results)
    print(json.dumps({"textures": results, "count": len(results),
                      "rgba32_mip_total_bytes_upper_bound": total}, indent=2))
    return int(any("error" in x for x in results) or
               (args.max_total_mib is not None and total > args.max_total_mib * 1024 * 1024))


if __name__ == "__main__":
    raise SystemExit(main())
