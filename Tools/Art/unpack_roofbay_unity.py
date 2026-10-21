#!/usr/bin/env python3
"""Reconstruct verified Unity review sources; no Unity launch or build."""
from pathlib import Path, PurePosixPath
import hashlib
import json
import zipfile
from io import BytesIO

ROOT = Path(__file__).resolve().parents[2]
PACKAGE = ROOT / 'Docs/ArtDirection/WuhanSouthGate/UnityPreparation'


def unpack(package=PACKAGE):
    report = json.loads((package / 'package_report.json').read_text())
    chunks = []
    for part in report['parts']:
        name = part['path']
        if Path(name).name != name:
            raise ValueError('Invalid part path')
        data = (package / name).read_bytes()
        if len(data) != part['bytes'] or hashlib.sha256(data).hexdigest() != part['sha256']:
            raise ValueError(f'Corrupt segment: {name}')
        chunks.append(data)
    data = b''.join(chunks)
    if len(data) != report['bytes'] or hashlib.sha256(data).hexdigest() != report['sha256']:
        raise ValueError('Archive hash mismatch')
    dest = package / 'Unpacked'
    with zipfile.ZipFile(BytesIO(data)) as z:
        # Validate ALL bytes/paths before changing any files. Never extractall.
        files = {}
        for name in z.namelist():
            path = PurePosixPath(name)
            if path.is_absolute() or '..' in path.parts or '\\' in name or name in files:
                raise ValueError('Unsafe/duplicate archive path')
            files[name] = z.read(name)
        manifest = json.loads(files['manifest.json'])
        for item in manifest['files']:
            value = files[item['path']]
            if len(value) != item['bytes'] or hashlib.sha256(value).hexdigest() != item['sha256']:
                raise ValueError(f'Asset hash mismatch: {item["path"]}')
    for name, value in files.items():
        path = dest / name
        if path.exists() and path.read_bytes() != value:
            raise FileExistsError(f'Refusing to replace edited source: {path}')
    for name, value in files.items():
        path = dest / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(value)
    print(f'PASS: {len(files)} verified source files at {dest}; Unity not run.')
    return dest


if __name__ == '__main__':
    unpack()
