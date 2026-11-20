"""Offline texture metadata audit; no Unity import or render claims."""
import argparse
import json
from pathlib import Path
from PIL import Image

MAX_DIM = 4096

def inspect(path):
    with Image.open(path) as im:
        width, height = im.size
        mode = im.mode
    issues = []
    if width > MAX_DIM or height > MAX_DIM:
        issues.append('dimension_exceeds_4096')
    if width < 4 or height < 4:
        issues.append('dimension_below_4')
    if width & (width - 1) or height & (height - 1):
        issues.append('non_power_of_two')
    if mode not in ('RGB', 'RGBA', 'L', 'LA'):
        issues.append('unusual_color_mode')
    return {'path': str(path), 'width': width, 'height': height, 'mode': mode, 'issues': issues}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    args = parser.parse_args()
    results = []
    for path in sorted(args.directory.rglob('*')):
        if path.is_file() and path.suffix.lower() in ('.png', '.jpg', '.jpeg', '.tga', '.webp'):
            try:
                results.append(inspect(path))
            except Exception as exc:
                results.append({'path': str(path), 'issues': ['unreadable_image'], 'error': str(exc)})
    print(json.dumps(results, indent=2))
    return int(any(r['issues'] for r in results))

if __name__ == '__main__':
    raise SystemExit(main())
