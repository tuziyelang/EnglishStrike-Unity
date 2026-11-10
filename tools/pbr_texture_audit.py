"""Offline texture integrity and dimension audit before Unity URP import.

Requires Pillow. This is not Unity Editor import validation.
"""
import argparse
import json
from pathlib import Path
from PIL import Image, UnidentifiedImageError

SUPPORTED = {'.png', '.jpg', '.jpeg', '.tga', '.webp'}

def audit(path: Path, max_size: int = 2048):
    findings = []
    try:
        if path.stat().st_size == 0:
            return [{'severity': 'error', 'code': 'empty_file'}]
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            image.load()
            width, height = image.size
            mode = image.mode
    except (OSError, ValueError, UnidentifiedImageError) as exc:
        return [{'severity': 'error', 'code': 'unreadable_image', 'detail': str(exc)}]
    if width <= 0 or height <= 0:
        findings.append({'severity': 'error', 'code': 'invalid_dimensions'})
    if max(width, height) > max_size:
        findings.append({'severity': 'warning', 'code': 'oversized', 'dimensions': [width, height]})
    if any(n & (n - 1) for n in (width, height)):
        findings.append({'severity': 'warning', 'code': 'non_power_of_two', 'dimensions': [width, height]})
    if mode not in ('RGB', 'RGBA', 'L', 'LA'):
        findings.append({'severity': 'warning', 'code': 'unusual_mode', 'mode': mode})
    return findings

def scan(root: Path, max_size: int = 2048):
    if not root.is_dir():
        raise ValueError('root must be an existing directory')
    return {str(p.relative_to(root)): audit(p, max_size) for p in sorted(root.rglob('*'))
            if p.is_file() and p.suffix.lower() in SUPPORTED}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', type=Path)
    parser.add_argument('--max-size', type=int, default=2048)
    args = parser.parse_args()
    if args.max_size <= 0:
        parser.error('--max-size must be positive')
    try:
        result = scan(args.root, args.max_size)
    except ValueError as exc:
        parser.error(str(exc))
    print(json.dumps(result, indent=2, ensure_ascii=False))
    return int(any(f['severity'] == 'error' for findings in result.values() for f in findings))

if __name__ == '__main__':
    raise SystemExit(main())
