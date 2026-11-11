"""Audit PNG/JPEG texture dimensions and RGBA32 mip memory upper bound.

Requires Pillow. This is a source-asset audit, NOT Unity import validation.
"""
import argparse
import json
from pathlib import Path
from PIL import Image, UnidentifiedImageError


def audit(root: Path, max_dimension=1024):
    findings = []
    for path in sorted(root.rglob("*")):
        if not path.is_file() or path.suffix.lower() not in {".png", ".jpg", ".jpeg"}:
            continue
        entry = {"path": path.relative_to(root).as_posix()}
        try:
            with Image.open(path) as img:
                img.verify()
            with Image.open(path) as img:
                width, height = img.size
                entry.update(width=width, height=height, mode=img.mode)
                if max(width, height) > max_dimension:
                    entry["warning"] = "exceeds_max_dimension"
                entry["rgba32_mip_bytes_upper_bound"] = sum(
                    max(1, width >> level) * max(1, height >> level) * 4
                    for level in range(max(width, height).bit_length())
                )
        except (UnidentifiedImageError, OSError, ValueError) as exc:
            entry["error"] = type(exc).__name__
        findings.append(entry)
    return findings



def summarize(findings, max_total_mib=None):
    """Aggregate valid texture estimates; corrupt files have no reliable size."""
    total = sum(item.get("rgba32_mip_bytes_upper_bound", 0) for item in findings)
    summary = {
        "rgba32_mip_bytes_upper_bound_total": total,
        "estimated_texture_count": sum("rgba32_mip_bytes_upper_bound" in item for item in findings),
        "invalid_texture_count": sum("error" in item for item in findings),
    }
    if max_total_mib is not None:
        summary["max_total_mib"] = max_total_mib
        summary["exceeds_total_budget"] = total > max_total_mib * 1024 * 1024
    return summary


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("root", type=Path)
    parser.add_argument("--max-dimension", type=int, default=1024)
    parser.add_argument("--max-total-mib", type=float, default=None,
                        help="Fail when total uncompressed RGBA32 mip estimate exceeds MiB budget")
    args = parser.parse_args()
    if (not args.root.is_dir() or args.max_dimension < 1 or
            (args.max_total_mib is not None and
             not 0 <= args.max_total_mib < float("inf"))):
        parser.error("root must be a directory; dimension positive; total MiB finite and nonnegative")
    results = audit(args.root, args.max_dimension)
    summary = summarize(results, args.max_total_mib)
    print(json.dumps({"textures": results, "count": len(results), "summary": summary}, indent=2))
    return int(any("error" in x for x in results) or summary.get("exceeds_total_budget", False))


if __name__ == "__main__":
    raise SystemExit(main())
