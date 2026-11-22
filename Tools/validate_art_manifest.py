#!/usr/bin/env python3
"""Offline size and SHA-256 gate for split compressed Sentry source; not Unity validation."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys

SHA256 = re.compile(r'^[0-9a-f]{64}$')

def validate(manifest_path: Path) -> list[str]:
    errors = []
    try:
        manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    except (OSError, ValueError) as exc:
        return [f'manifest unreadable: {exc}']
    if manifest.get('format') != 'gzip-concatenated-binary-parts':
        return ['unsupported format']
    name = manifest.get('name')
    count = manifest.get('part_count')
    size = manifest.get('part_size')
    total = manifest.get('compressed_bytes')
    digest = manifest.get('compressed_sha256')
    if not isinstance(name, str) or not re.fullmatch(r'[A-Za-z0-9_-]+', name):
        errors.append('unsafe asset name')
    if type(count) is not int or not 1 <= count <= 256:
        errors.append('invalid part_count')
    if type(size) is not int or not 1 <= size <= 100_000_000:
        errors.append('invalid part_size')
    if type(total) is not int or total <= 0:
        errors.append('invalid compressed_bytes')
    if not isinstance(digest, str) or not SHA256.fullmatch(digest):
        errors.append('invalid compressed_sha256')
    if errors:
        return errors
    if not (count - 1) * size < total <= count * size:
        errors.append('part sizing inconsistent with compressed_bytes')
    h = hashlib.sha256()
    seen = 0
    for i in range(1, count + 1):
        part = manifest_path.parent / f'{name}.obj.gz.part{i:02d}'
        try:
            actual = part.stat().st_size
            expected = size if i < count else total - size * (count - 1)
            if actual != expected:
                errors.append(f'{part.name}: expected {expected} bytes, got {actual}')
            with part.open('rb') as stream:
                for chunk in iter(lambda: stream.read(1024 * 1024), b''):
                    h.update(chunk)
                    seen += len(chunk)
        except OSError as exc:
            errors.append(f'{part.name}: {exc}')
    if seen != total:
        errors.append(f'aggregate byte count mismatch: {seen} != {total}')
    if h.hexdigest() != digest:
        errors.append('aggregate SHA-256 mismatch')
    return errors

def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('manifest', type=Path)
    args = parser.parse_args()
    errors = validate(args.manifest)
    for error in errors:
        print(f'FAIL: {error}', file=sys.stderr)
    if errors:
        return 1
    print('PASS: split archive size and SHA-256 verified (not an import/render test)')
    return 0

if __name__ == '__main__':
    sys.exit(main())
