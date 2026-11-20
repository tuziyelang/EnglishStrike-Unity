#!/usr/bin/env python3
"""Offline integrity gate for staged Sentry G03 gzip-part source asset."""
import gzip
import hashlib
import json
from pathlib import Path
import sys

def verify(folder):
    folder = Path(folder)
    manifest = json.loads((folder / 'ES_Sentry_G03.manifest.json').read_text(encoding='utf-8'))
    if manifest.get('format') != 'gzip-concatenated-binary-parts':
        raise ValueError('Unexpected source format')
    count = manifest['part_count']
    if not isinstance(count, int) or not 1 <= count <= 999:
        raise ValueError('Invalid part_count')
    prefix = manifest['name'] + '.obj.gz.part'
    expected = [folder / f'{prefix}{i:02d}' for i in range(1, count + 1)]
    found = sorted(folder.glob(prefix + '*'))
    if set(found) != set(expected):
        raise ValueError('Missing or unexpected part files')
    compressed = bytearray()
    for i, part in enumerate(expected):
        data = part.read_bytes()
        if i < count - 1 and len(data) != manifest['part_size']:
            raise ValueError(f'Incorrect non-final part size: {part.name}')
        if not data:
            raise ValueError(f'Empty part: {part.name}')
        compressed.extend(data)
    if len(compressed) != manifest['compressed_bytes']:
        raise ValueError('Compressed byte count mismatch')
    if hashlib.sha256(compressed).hexdigest() != manifest['compressed_sha256']:
        raise ValueError('Compressed SHA256 mismatch')
    try:
        source = gzip.decompress(compressed)
    except (OSError, EOFError) as exc:
        raise ValueError('Invalid gzip source') from exc
    if len(source) != manifest['uncompressed_bytes']:
        raise ValueError('Uncompressed byte count mismatch')
    if hashlib.sha256(source).hexdigest() != manifest['uncompressed_sha256']:
        raise ValueError('Uncompressed SHA256 mismatch')
    if not source.lstrip().startswith((b'#', b'o ', b'v ', b'mtllib ', b'g ')):
        raise ValueError('Decompressed payload does not resemble OBJ text')
    return count, len(source)

if __name__ == '__main__':
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / 'Assets/EnglishStrike/ArtSource/Combat/HighDetailG03'
    try:
        parts, size = verify(folder)
        print(f'PASS: {parts} parts; {size} decompressed bytes; both SHA256 checks match')
    except (OSError, ValueError, KeyError, TypeError) as exc:
        print(f'FAIL: {exc}', file=sys.stderr)
        sys.exit(1)
