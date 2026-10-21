#!/usr/bin/env python3
"""Convert the pinned V7 study, not arbitrary glTF, to an opt-in Unity review kit.

Python 3 + NumPy + Pillow. No Unity, network, paid service or scene mutation.
Reject unsupported glTF rather than silently dropping transforms or extensions.
"""
from pathlib import Path
from io import BytesIO
import argparse
import gzip
import hashlib
import json
import struct
import numpy as np
from PIL import Image

REPO = Path(__file__).resolve().parents[2]
SOURCE = REPO / 'Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV7'
DEFAULT_OUT = REPO / 'Docs/ArtDirection/WuhanSouthGate/UnityReview/RoofBayV7/Data'
SOURCE_SHA = [
    'dbc2b4589b15ca25062e392cfffedc1fb7e72fc5637eeb11b3ff98c2ce618a52',
    '1393cd19e643724b50bd516618fdc0197a6f35ea1b58e7ddf43131c5b85ffbef',
    '9803ad2dee8d796a500323650d1314e2dd0ade9eaf163dfc1dba9ddd5967fa7e',
]
TRIS = [31720, 11476, 6372]


def sha(b):
    return hashlib.sha256(b).hexdigest()


def read_glb(path, expected):
    raw = path.read_bytes()
    if sha(raw) != expected:
        raise ValueError('Source SHA-256 mismatch: ' + str(path))
    magic, version, length = struct.unpack_from('<4sII', raw)
    assert magic == b'glTF' and version == 2 and length == len(raw)
    length, tag = struct.unpack_from('<II', raw, 12)
    assert tag == 0x4e4f534a
    doc = json.loads(raw[20:20 + length])
    offset = 20 + length
    size, tag = struct.unpack_from('<II', raw, offset)
    assert tag == 0x004e4942 and offset + 8 + size == len(raw)
    assert not doc.get('extensionsUsed') and not doc.get('animations') and not doc.get('skins')
    assert len(doc['buffers']) == 1 and 'uri' not in doc['buffers'][0]
    assert len(doc['nodes']) == len(doc['meshes']) == 6
    assert doc['scenes'][doc.get('scene', 0)]['nodes'] == list(range(6))
    for i, node in enumerate(doc['nodes']):
        assert set(node) <= {'name', 'mesh'} and node['mesh'] == i
    return doc, raw[offset + 8:offset + 8 + size]


def view(doc, payload, index):
    v = doc['bufferViews'][index]
    assert v.get('buffer', 0) == 0 and 'byteStride' not in v
    start = v.get('byteOffset', 0)
    end = start + v['byteLength']
    assert 0 <= start < end <= len(payload)
    return payload[start:end]


def accessor(doc, payload, index):
    a = doc['accessors'][index]
    assert not a.get('sparse') and not a.get('normalized')
    dtype = {5126: '<f4', 5123: '<u2', 5125: '<u4'}[a['componentType']]
    width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
    b = view(doc, payload, a['bufferView'])
    x = np.frombuffer(b, dtype=dtype, count=a['count'] * width,
                      offset=a.get('byteOffset', 0)).reshape(-1, width).copy()
    assert np.isfinite(x).all()
    return x


def texture(doc, payload, info):
    assert set(info) <= {'index', 'scale'}
    t = doc['textures'][info['index']]
    assert doc['samplers'][t['sampler']] == {
        'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}
    img = doc['images'][t['source']]
    assert img['mimeType'] == 'image/jpeg'
    return Image.open(BytesIO(view(doc, payload, img['bufferView']))).convert('RGB')


def smoothness_mask(mr, roughness_factor, metallic_factor):
    x = np.asarray(mr, dtype=np.float64) / 255.0
    rgba = np.zeros((*x.shape[:2], 4), dtype=np.uint8)
    rgba[:, :, 0] = np.rint(np.clip(x[:, :, 2] * metallic_factor, 0, 1) * 255).astype('uint8')
    rgba[:, :, 3] = np.rint((1 - np.clip(x[:, :, 1] * roughness_factor, 0, 1)) * 255).astype('uint8')
    return Image.fromarray(rgba)


def prepare(out):
    out.mkdir(parents=True, exist_ok=True)
    materials = None
    lods = []
    inventory = []

    def write(name, data):
        (out / name).write_bytes(data)
        inventory.append({'path': name, 'sha256': sha(data), 'bytes': len(data)})

    def png(name, image):
        # Keep UV0 unchanged and flip IMAGE ROWS, not the normal-map green channel.
        # Unity samples from bottom-left; glTF image origin is top-left.
        bio = BytesIO()
        image.transpose(Image.Transpose.FLIP_TOP_BOTTOM).save(bio, 'PNG')
        write(name, bio.getvalue())

    for lod in range(3):
        source = SOURCE / f'Huanghelou_RoofBayV7_LOD{lod}_PhotoDerived_Optimized.glb'
        doc, payload = read_glb(source, SOURCE_SHA[lod])
        if materials is None:
            materials = []
            for m in doc['materials']:
                assert set(m) <= {'name', 'doubleSided', 'pbrMetallicRoughness', 'normalTexture'}
                pbr = m['pbrMetallicRoughness']
                assert set(pbr) <= {'baseColorTexture', 'metallicRoughnessTexture', 'roughnessFactor', 'metallicFactor'}
                name = m['name']
                assert name in ('glaze', 'ridge', 'timber', 'lacquer', 'bracket', 'shade')
                png(name + '_BaseColor.png', texture(doc, payload, pbr['baseColorTexture']))
                png(name + '_Normal.png', texture(doc, payload, m['normalTexture']))
                mask = smoothness_mask(texture(doc, payload, pbr['metallicRoughnessTexture']),
                                       pbr.get('roughnessFactor', 1), pbr.get('metallicFactor', 1))
                png(name + '_MetallicSmoothness.png', mask)
                materials.append({'name': name, 'normalScale': m['normalTexture'].get('scale', 1),
                                  'doubleSided': m.get('doubleSided', False)})
        else:
            # A shared material set is safe only if every LOD's maps and factors match.
            first_doc, first_payload = read_glb(
                SOURCE / 'Huanghelou_RoofBayV7_LOD0_PhotoDerived_Optimized.glb', SOURCE_SHA[0])
            assert doc['materials'] == first_doc['materials']
            for a, b in zip(doc['images'], first_doc['images']):
                assert view(doc, payload, a['bufferView']) == view(first_doc, first_payload, b['bufferView'])
        meshes = []
        bounds = []
        for i, mesh in enumerate(doc['meshes']):
            assert len(mesh['primitives']) == 1
            p = mesh['primitives'][0]
            assert p.get('mode', 4) == 4 and not p.get('targets')
            assert set(p['attributes']) == {'POSITION', 'NORMAL', 'TEXCOORD_0'}
            pos = accessor(doc, payload, p['attributes']['POSITION'])
            normals = accessor(doc, payload, p['attributes']['NORMAL'])
            uv = accessor(doc, payload, p['attributes']['TEXCOORD_0'])
            indices = accessor(doc, payload, p['indices']).reshape(-1, 3)
            assert len(pos) == len(normals) == len(uv) and indices.max() < len(pos)
            assert np.allclose(np.linalg.norm(normals, axis=1), 1, atol=1e-4)
            # Right-handed glTF -> Unity native mesh: reflect Z and reverse winding.
            pos[:, 2] *= -1
            normals[:, 2] *= -1
            indices = indices[:, [0, 2, 1]]
            cross = np.cross(pos[indices[:, 1]] - pos[indices[:, 0]],
                             pos[indices[:, 2]] - pos[indices[:, 0]])
            assert (np.linalg.norm(cross, axis=1) > 1e-8).all()
            assert ((cross * normals[indices].mean(axis=1)).sum(axis=1) > 0).all()
            bounds.append(pos)
            meshes.append({'name': doc['nodes'][i]['name'], 'material': p['material'],
                           'positions': pos.ravel().tolist(), 'normals': normals.ravel().tolist(),
                           'uv': uv.ravel().tolist(), 'triangles': indices.ravel().tolist()})
        assert sum(len(m['triangles']) // 3 for m in meshes) == TRIS[lod]
        body = json.dumps({'schema': 1, 'lod': lod, 'meshes': meshes}, separators=(',', ':'), allow_nan=False).encode()
        name = f'LOD{lod}.mesh.json.gz'
        write(name, gzip.compress(body, mtime=0))
        v = np.concatenate(bounds)
        lods.append({'file': name, 'triangles': TRIS[lod], 'meshCount': len(meshes),
                     'sourceSha256': SOURCE_SHA[lod], 'boundsMin': v.min(0).tolist(),
                     'boundsMax': v.max(0).tolist()})
    manifest = {'schema': 1, 'sourceCommit': '4fc1e61abd5437f5ae06fce2565cedc6dd65518d',
                'asset': 'Huanghelou RoofBay V7 study — NOT full tower',
                'units': 'metres', 'conversion': 'position/normal Z reflected; winding reversed; UV unchanged; image rows flipped',
                'lodScreenHeights': [0.60, 0.25, 0.06], 'materials': materials, 'lods': lods,
                'files': inventory, 'unityTested': False, 'androidTested': False}
    (out / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + '\n')
    print(json.dumps({'output': str(out), 'files': len(inventory), 'triangles': TRIS,
                      'unityTested': False}, ensure_ascii=False))
    return manifest


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, default=DEFAULT_OUT)
    prepare(parser.parse_args().out)
