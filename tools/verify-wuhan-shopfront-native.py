#!/usr/bin/env python3
"""No Unity required: verify Git-tracked native Wuhan shopfront PBR source.
Read-only; never extracts assets into the project. Python standard library only.
"""
import hashlib
import io
import json
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / 'Assets/EnglishStrike/ArtSource/WuhanArchitecture/ShopfrontRev6Native'
SHA256 = 'c775ef5ebe942d4793d8d5b4a50bcf388790fa55910759210fc4724e2881aedd'
PART_SIZES = [180000, 180000, 180000, 180000, 109563]


def check(folder=FOLDER):
    chunks = []
    for i, size in enumerate(PART_SIZES, 1):
        data = (folder / f'ES_Wuhan_Shopfront_rev6_UnityNative.zip.part{i:02d}').read_bytes()
        assert len(data) == size, (i, len(data), size)
        chunks.append(data)
    bundle = b''.join(chunks)
    assert len(bundle) == 829563
    assert hashlib.sha256(bundle).hexdigest() == SHA256
    with zipfile.ZipFile(io.BytesIO(bundle)) as z:
        assert z.testzip() is None
        assert len(z.namelist()) == 16
        assert all(Path(n).name == n and '/' not in n and '\\' not in n for n in z.namelist())
        manifest = json.loads(z.read('ES_Wuhan_Shopfront.manifest.json'))
        assert manifest['revision'] == 6
        assert manifest['meshCounts']['faces'] == 13794
        assert manifest['meshCounts']['meshes'] == 25
        assert manifest['meshCounts']['materials'] == 16
        for name, expected in manifest['files'].items():
            assert hashlib.sha256(z.read(name)).hexdigest() == expected, name
        obj = z.read('ES_Wuhan_Shopfront.obj').decode('utf-8')
        counts = {prefix: 0 for prefix in ['v', 'vt', 'vn', 'f', 'o', 'usemtl']}
        faces = []
        for line in obj.splitlines():
            parts = line.split()
            if not parts or parts[0] not in counts:
                continue
            counts[parts[0]] += 1
            if parts[0] == 'f':
                assert len(parts) == 4
                faces.extend(parts[1:])
        assert counts == {'v': 28102, 'vt': 25214, 'vn': 28102,
                          'f': 13794, 'o': 25, 'usemtl': 25}, counts
        for ref in faces:
            v, vt, vn = ref.split('/')
            assert 1 <= int(v) <= counts['v']
            assert not vt or 1 <= int(vt) <= counts['vt']
            assert 1 <= int(vn) <= counts['vn']
        return {'archive_sha256': SHA256, 'counts': counts, 'entries': len(z.namelist())}


if __name__ == '__main__':
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else FOLDER
    print(json.dumps(check(folder), ensure_ascii=False, indent=2))
