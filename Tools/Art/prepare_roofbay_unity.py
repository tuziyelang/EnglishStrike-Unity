#!/usr/bin/env python3
"""Prepare the EXISTING V7 candidate for an explicit Unity editor review.

No network, Unity launch, external model importer or gameplay changes. Requires
NumPy/Pillow. Deliberately supports only the static, identity-node V7 schema;
rejects unfamiliar glTF features instead of silently dropping them.
"""
from pathlib import Path
from io import BytesIO
import argparse
import hashlib
import json
import struct
import zipfile
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV7'
OUTPUT = ROOT / 'Docs/ArtDirection/WuhanSouthGate/UnityPreparation'
NAMES = ['glaze', 'ridge', 'timber', 'lacquer', 'bracket', 'shade']
DTYPES = {5126: '<f4', 5123: '<u2', 5125: '<u4'}
WIDTHS = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}
MAGIC = b'ESMESH01'


def digest(data):
    return hashlib.sha256(data).hexdigest()


def load_glb(path):
    raw = path.read_bytes()
    if struct.unpack_from('<4sII', raw) != (b'glTF', 2, len(raw)):
        raise ValueError('Invalid GLB header')
    size, kind = struct.unpack_from('<II', raw, 12)
    if kind != 0x4E4F534A:
        raise ValueError('Missing JSON chunk')
    doc = json.loads(raw[20:20 + size])
    length, kind = struct.unpack_from('<II', raw, 20 + size)
    payload = raw[28 + size:]
    if kind != 0x004E4942 or len(payload) != length:
        raise ValueError('Invalid BIN chunk')
    if doc.get('extensionsRequired') or doc.get('animations') or doc.get('skins'):
        raise ValueError('Only static uncompressed meshes supported')
    if len(doc['buffers']) != 1 or 'uri' in doc['buffers'][0]:
        raise ValueError('External/multiple buffers unsupported')
    if doc['scenes'][doc.get('scene', 0)]['nodes'] != list(range(6)):
        raise ValueError('Unexpected scene nodes')
    for i, node in enumerate(doc['nodes']):
        if set(node) - {'name', 'mesh'} or node.get('mesh') != i:
            raise ValueError('Node transforms/hierarchy not supported')
    if len(doc['nodes']) != 6 or len(doc['meshes']) != 6:
        raise ValueError('Expected six semantic meshes')
    if [m['name'] for m in doc['materials']] != NAMES:
        raise ValueError('Unexpected material order')
    return raw, doc, payload


def accessor(doc, payload, index):
    item = doc['accessors'][index]
    if item.get('sparse') or item.get('normalized'):
        raise ValueError('Sparse/normalized accessor unsupported')
    view = doc['bufferViews'][item['bufferView']]
    if view.get('buffer', 0) != 0:
        raise ValueError('External buffer')
    dtype = np.dtype(DTYPES[item['componentType']])
    width = WIDTHS[item['type']]
    stride = view.get('byteStride', width * dtype.itemsize)
    offset = view.get('byteOffset', 0) + item.get('byteOffset', 0)
    end = offset + (item['count'] - 1) * stride + width * dtype.itemsize
    if end > view.get('byteOffset', 0) + view['byteLength'] or end > len(payload):
        raise ValueError('Accessor outside BIN')
    array = np.ndarray((item['count'], width), dtype=dtype, buffer=payload,
                       offset=offset, strides=(stride, dtype.itemsize)).copy()
    if not np.isfinite(array).all():
        raise ValueError('Nonfinite data')
    return array


def source_meshes(doc, payload):
    result = []
    for mi, mesh in enumerate(doc['meshes']):
        if len(mesh['primitives']) != 1:
            raise ValueError('One primitive per semantic mesh required')
        prim = mesh['primitives'][0]
        if prim.get('mode', 4) != 4 or prim['material'] != mi or prim.get('targets'):
            raise ValueError('Unexpected primitive')
        attrs = prim['attributes']
        if set(attrs) != {'POSITION', 'NORMAL', 'TEXCOORD_0'}:
            raise ValueError('Unexpected mesh attributes')
        p, n, uv = [accessor(doc, payload, attrs[key]) for key in
                    ('POSITION', 'NORMAL', 'TEXCOORD_0')]
        idx = accessor(doc, payload, prim['indices']).reshape(-1)
        if len(idx) % 3 or idx.max() >= len(p) or len(n) != len(p) or len(uv) != len(p):
            raise ValueError('Invalid vertex/index counts')
        if not np.allclose(np.linalg.norm(n, axis=1), 1, atol=0.003):
            raise ValueError('Normals must be unit length')
        result.append((NAMES[mi], p, n, uv, idx))
    return result


def unity_meshes(meshes):
    result = []
    for name, pos, normal, uv, indices in meshes:
        pos, normal, uv = pos.copy(), normal.copy(), uv.copy()
        # Explicit glTF RH -> Unity LH, independent of any file importer's axes.
        pos[:, 2] *= -1
        normal[:, 2] *= -1
        uv[:, 1] = 1 - uv[:, 1]
        # Mirror changes winding. UV-V flip also changes the tangent bitangent;
        # normal-map G is inverted below to preserve the sampled surface normal.
        indices = indices.reshape(-1, 3)[:, [0, 2, 1]].reshape(-1)
        result.append((name, pos, normal, uv, indices))
    return result


def encode_meshes(meshes):
    out = BytesIO()
    out.write(MAGIC + struct.pack('<I', len(meshes)))
    for name, pos, normal, uv, indices in meshes:
        encoded = name.encode('utf-8')
        out.write(struct.pack('<I', len(encoded)) + encoded)
        out.write(struct.pack('<II', len(pos), len(indices)))
        for values in (pos, normal, uv):
            out.write(np.asarray(values, dtype='<f4').tobytes())
        out.write(np.asarray(indices, dtype='<u4').tobytes())
    return out.getvalue()


def texture(doc, payload, slot):
    if slot.get('texCoord', 0) != 0 or slot.get('extensions'):
        raise ValueError('UV transforms unsupported')
    tex = doc['textures'][slot['index']]
    sampler = doc['samplers'][tex['sampler']]
    if sampler.get('wrapS', 10497) != 10497 or sampler.get('wrapT', 10497) != 10497:
        raise ValueError('Expected repeat texture sampling')
    image = doc['images'][tex['source']]
    view = doc['bufferViews'][image['bufferView']]
    start = view.get('byteOffset', 0)
    return Image.open(BytesIO(payload[start:start + view['byteLength']])).convert('RGB')


def material_images(doc, payload):
    images, materials = {}, []
    for mat in doc['materials']:
        name = mat['name']
        pbr = mat['pbrMetallicRoughness']
        if pbr.get('baseColorFactor', [1, 1, 1, 1]) != [1, 1, 1, 1]:
            raise ValueError('Unexpected base-color multiplier')
        if pbr.get('metallicFactor') != 0 or pbr.get('roughnessFactor') != 1:
            raise ValueError('V7 factors changed; review material conversion')
        base = texture(doc, payload, pbr['baseColorTexture'])
        rough = np.asarray(texture(doc, payload, pbr['metallicRoughnessTexture']))
        normal = np.array(texture(doc, payload, mat['normalTexture']))
        normal[:, :, 1] = 255 - normal[:, :, 1]
        mask = np.zeros((*rough.shape[:2], 4), dtype=np.uint8)
        mask[:, :, 3] = 255 - rough[:, :, 1]  # URP metallic R=0, smoothness A
        for suffix, image in [('BaseColor', base), ('Normal', Image.fromarray(normal)),
                              ('MetallicSmoothness', Image.fromarray(mask))]:
            buf = BytesIO()
            image.save(buf, format='PNG', optimize=False)
            images[f'Textures/{name}_{suffix}.png'] = buf.getvalue()
        materials.append({'name': name, 'normalScale': mat['normalTexture'].get('scale', 1),
                          'doubleSided': mat.get('doubleSided', False)})
    return images, materials


def package(source=SOURCE, out=OUTPUT):
    # Run the inherited integrity checks BEFORE this command; source hashes below
    # are read from that checked-in script, never inferred from a loose file.
    import runpy
    checks = runpy.run_path(str(source / 'unpack_and_validate.py'))['REPORT']
    files, lods = {}, []
    material_hashes = None
    for lod in range(3):
        path = source / f'Huanghelou_RoofBayV7_LOD{lod}_PhotoDerived_Optimized.glb'
        raw, doc, payload = load_glb(path)
        if digest(raw) != checks[lod]['glbsha']:
            raise ValueError('Source hash mismatch; run inherited unpack validator')
        src = source_meshes(doc, payload)
        meshes = unity_meshes(src)
        filename = f'RoofBayV7_LOD{lod}.bytes'
        files[filename] = encode_meshes(meshes)
        images, materials = material_images(doc, payload)
        hashes = {name: digest(data) for name, data in images.items()}
        if material_hashes is not None and hashes != material_hashes:
            raise ValueError('LOD textures differ; do not silently reuse materials')
        material_hashes = hashes
        files.update(images)
        positions = np.concatenate([m[1] for m in meshes])
        lods.append({'lod': lod, 'file': filename, 'sourceSha256': digest(raw),
                     'vertices': sum(len(m[1]) for m in meshes),
                     'triangles': sum(len(m[4]) // 3 for m in meshes),
                     'min': positions.min(axis=0).tolist(), 'max': positions.max(axis=0).tolist()})
    manifest = {'schema': 1, 'status': 'CANDIDATE_ROOF_BAY_NOT_FULL_TOWER',
                'sourceCommit': '4fc1e61abd5437f5ae06fce2565cedc6dd65518d',
                'units': 'metres, inherited artistic scale; not surveyed',
                'coordinates': '(x,y,z) = glTF(x,y,-z); winding reversed; UV=(u,1-v)',
                'normalMap': 'green inverted to compensate UV-V flip; linear NormalMap import',
                'mask': 'linear RGBA: R=0 metallic, G=B=0 unused, A=255-roughnessG',
                'materials': materials, 'lods': lods, 'unityTested': False,
                'files': [{'path': name, 'sha256': digest(data), 'bytes': len(data)}
                          for name, data in sorted(files.items())]}
    files['manifest.json'] = (json.dumps(manifest, ensure_ascii=False, indent=2) + '\n').encode()
    files['SOURCE_AND_LICENSE.txt'] = (
        'Existing RoofBayV7 candidate, NOT a complete or accepted Yellow Crane Tower.\n'
        'Original geometry retained from the EnglishStrike art branch.\n'
        'Photography-derived materials: ambientCG RoofingTiles005 and Wood039, CC0.\n'
        'https://ambientcg.com/a/RoofingTiles005\nhttps://ambientcg.com/a/Wood039\n'
        'https://docs.ambientcg.com/license\n'
        'Gold/red artistic recoloring, NOT Yellow Crane Tower scanned textures.\n'
        'No OSM/DEM data included; no site placement implied. No Unity/Android validation.\n'
    ).encode()
    out.mkdir(parents=True, exist_ok=True)
    archive = BytesIO()
    with zipfile.ZipFile(archive, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for name, data in sorted(files.items()):
            info = zipfile.ZipInfo(name, date_time=(2026, 10, 21, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o100644 << 16
            z.writestr(info, data, compresslevel=9)
    data = archive.getvalue()
    stem = 'RoofBayV7_UnityCandidate.zip'
    parts = []
    for i in range(0, len(data), 120000):
        name = f'{stem}.part{i // 120000 + 1:02d}'
        chunk = data[i:i + 120000]
        (out / name).write_bytes(chunk)
        parts.append({'path': name, 'bytes': len(chunk), 'sha256': digest(chunk)})
    report = {'archive': stem, 'bytes': len(data), 'sha256': digest(data), 'parts': parts,
              'lods': lods, 'textureCount': 18, 'unityTested': False}
    (out / 'package_report.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report, indent=2))
    return files, report


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, default=SOURCE)
    parser.add_argument('--out', type=Path, default=OUTPUT)
    args = parser.parse_args()
    package(args.source, args.out)
