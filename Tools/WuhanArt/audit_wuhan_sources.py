#!/usr/bin/env python3
"""Audit existing reconstructed GLBs. Run their sibling unpack scripts first.
No source model is modified; output reports actual byte/geometry checks only.
"""
import hashlib
import json
from pathlib import Path
import struct
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / 'Docs/ArtDirection/WuhanSouthGate'
ITEMS = [
    ('Models/RoofBayV7/Huanghelou_RoofBayV7_LOD0_PhotoDerived_Optimized.glb', 'dbc2b4589b15ca25062e392cfffedc1fb7e72fc5637eeb11b3ff98c2ce618a52', 31720),
    ('Models/RoofBayV7/Huanghelou_RoofBayV7_LOD1_PhotoDerived_Optimized.glb', '1393cd19e643724b50bd516618fdc0197a6f35ea1b58e7ddf43131c5b85ffbef', 11476),
    ('Models/RoofBayV7/Huanghelou_RoofBayV7_LOD2_PhotoDerived_Optimized.glb', '9803ad2dee8d796a500323650d1314e2dd0ade9eaf163dfc1dba9ddd5967fa7e', 6372),
    ('Terrain/Meshes/Wuhan_SnakeHill_TerrainOnly_LOD0.glb', 'ba9d9cd2e5a77b3b506fcc42d3a59dfd9e33dc2a88ec8bb8388c7dc1b24000f3', 9216),
    ('Terrain/Meshes/Wuhan_SnakeHill_TerrainOnly_LOD1.glb', 'c80a74862e367a0371eafe99f901040f7f0e54a9411ef9376ef6bf6e43664689', 2304),
    ('Terrain/Meshes/Wuhan_SnakeHill_TerrainOnly_LOD2.glb', 'b7b32efefcf30fb9260578ee4f9a1b55c511b16174b4e05e1b562a672efb2bb9', 576),
    ('Models/EastRoad/Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1.glb', '7234f416dbe0164828f6325a3d43c67757f55ca2389ab7e5c107a4e58379a67f', 6448),
]


def audit(path, expected, count):
    raw = (BASE / path).read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    assert digest == expected, path
    magic, version, length = struct.unpack_from('<4sII', raw)
    assert magic == b'glTF' and version == 2 and length == len(raw)
    size, tag = struct.unpack_from('<II', raw, 12)
    assert tag == 0x4e4f534a
    doc = json.loads(raw[20:20 + size])
    offset = 20 + size
    binsize, tag = struct.unpack_from('<II', raw, offset)
    assert tag == 0x004e4942 and offset + 8 + binsize == len(raw)
    payload = raw[offset + 8:]

    def accessor(index):
        a = doc['accessors'][index]
        assert not a.get('sparse') and not a.get('normalized')
        v = doc['bufferViews'][a['bufferView']]
        assert not v.get('byteStride')
        dtype = {5126: '<f4', 5123: '<u2', 5125: '<u4'}[a['componentType']]
        width = {'VEC2': 2, 'VEC3': 3, 'SCALAR': 1}[a['type']]
        start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        length = a['count'] * width * np.dtype(dtype).itemsize
        assert start + length <= v.get('byteOffset', 0) + v['byteLength'] <= len(payload)
        return np.frombuffer(payload, dtype=dtype, offset=start, count=a['count'] * width).reshape(-1, width)

    triangles = 0
    vertices = []
    normal_mismatches = 0
    degenerate = 0
    for mesh in doc['meshes']:
        for p in mesh['primitives']:
            assert p.get('mode', 4) == 4
            v = accessor(p['attributes']['POSITION'])
            n = accessor(p['attributes']['NORMAL'])
            ids = accessor(p['indices']).reshape(-1, 3)
            assert len(v) == len(n) and ids.max() < len(v)
            assert np.isfinite(v).all() and np.isfinite(n).all()
            cross = np.cross(v[ids[:, 1]] - v[ids[:, 0]], v[ids[:, 2]] - v[ids[:, 0]])
            area = np.linalg.norm(cross, axis=1)
            degenerate += int((area < 1e-8).sum())
            normal_mismatches += int(((cross * n[ids].mean(axis=1)).sum(axis=1) < -1e-8).sum())
            triangles += len(ids)
            vertices.append(v)
    assert triangles == count
    vertices = np.concatenate(vertices)
    return {'path': path, 'sha256': digest, 'bytes': len(raw), 'triangles': triangles,
            'meshes': len(doc['meshes']), 'materials': len(doc.get('materials', [])),
            'images': len(doc.get('images', [])), 'degenerateTriangles': degenerate,
            'normalWindingMismatches': normal_mismatches,
            'boundsMinRawGltf': vertices.min(0).tolist(), 'boundsMaxRawGltf': vertices.max(0).tolist(),
            'unityTested': False, 'visualAcceptance': 'pending / prior rejection remains effective'}


if __name__ == '__main__':
    rows = [audit(*i) for i in ITEMS]
    out = BASE / 'UnityReview/RoofBayV7/Validation/source-audit.json'
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps({'sourceCommit': '4fc1e61abd5437f5ae06fce2565cedc6dd65518d',
                               'assets': rows}, indent=2) + '\n')
    print(json.dumps({'glbAssetsChecked': len(rows), 'triangles': sum(r['triangles'] for r in rows),
                      'normalWindingMismatches': sum(r['normalWindingMismatches'] for r in rows),
                      'degenerateTriangles': sum(r['degenerateTriangles'] for r in rows), 'unityTested': False}))
