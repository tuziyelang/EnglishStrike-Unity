#!/usr/bin/env python3
"""Offline acceptance of conversion bytes/math, never a Unity test substitute."""
from pathlib import Path
from io import BytesIO, StringIO
import contextlib
import copy
import json
import struct
import tempfile
import unittest
import numpy as np
from PIL import Image
import prepare_roofbay_unity as prep
import unpack_roofbay_unity as unpacker


def decode(raw):
    """Independent reader of the same wire format consumed by BinaryReader."""
    stream = BytesIO(raw)
    if stream.read(8) != b'ESMESH01':
        raise ValueError('header')
    count, = struct.unpack('<I', stream.read(4))
    result = []
    for _ in range(count):
        length, = struct.unpack('<I', stream.read(4))
        name = stream.read(length).decode()
        vertices, indices = struct.unpack('<II', stream.read(8))
        pos = np.frombuffer(stream.read(vertices * 12), '<f4').reshape(-1, 3)
        normal = np.frombuffer(stream.read(vertices * 12), '<f4').reshape(-1, 3)
        uv = np.frombuffer(stream.read(vertices * 8), '<f4').reshape(-1, 2)
        idx = np.frombuffer(stream.read(indices * 4), '<u4')
        result.append((name, pos, normal, uv, idx))
    if stream.read():
        raise ValueError('trailing bytes')
    return result


class PreparationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        cls.out = Path(cls.tmp.name)
        with contextlib.redirect_stdout(StringIO()):
            cls.files, cls.report = prep.package(out=cls.out)
        cls.sources = []
        for lod in range(3):
            _, doc, payload = prep.load_glb(prep.SOURCE / f'Huanghelou_RoofBayV7_LOD{lod}_PhotoDerived_Optimized.glb')
            cls.sources.append((doc, payload, prep.source_meshes(doc, payload)))

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def test_three_lods_preserve_all_geometry_and_transform(self):
        for lod, expected in enumerate([31720, 11476, 6372]):
            meshes = decode(self.files[f'RoofBayV7_LOD{lod}.bytes'])
            self.assertEqual(sum(len(m[4]) // 3 for m in meshes), expected)
            for src, dst in zip(self.sources[lod][2], meshes):
                self.assertEqual(src[0], dst[0])
                np.testing.assert_array_equal(dst[1], src[1] * [1, 1, -1])
                np.testing.assert_array_equal(dst[2], src[2] * [1, 1, -1])
                np.testing.assert_array_equal(dst[3][:, 0], src[3][:, 0])
                np.testing.assert_array_equal(dst[3][:, 1], np.float32(1) - src[3][:, 1])
                np.testing.assert_array_equal(dst[4].reshape(-1, 3), src[4].reshape(-1, 3)[:, [0, 2, 1]])
                self.assertLess(int(dst[4].max()), len(dst[1]))

    def test_winding_normal_and_tangent_basis_under_mirror(self):
        # Actual mesh face cross-products preserve orientation after reflection
        # and winding reversal, including pre-existing degenerate source faces.
        for lod in range(3):
            for src, dst in zip(self.sources[lod][2], decode(self.files[f'RoofBayV7_LOD{lod}.bytes'])):
                a = src[1][src[4].reshape(-1, 3)]
                b = dst[1][dst[4].reshape(-1, 3)]
                before = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])
                after = np.cross(b[:, 1] - b[:, 0], b[:, 2] - b[:, 0])
                np.testing.assert_allclose(after, before * [1, 1, -1], atol=1e-6)
        # An asymmetric tangent sample: UV-V inversion means B'=-M B.
        # Inverting sampled normal G preserves the world-space perturbation.
        mirror = np.diag([1, 1, -1])
        basis = np.eye(3)
        sample = np.array([.24, -.36, .9])
        converted_basis = mirror @ basis @ np.diag([1, -1, 1])
        np.testing.assert_allclose(converted_basis @ (sample * [1, -1, 1]), mirror @ sample)

    def test_all_material_pixels_and_masks(self):
        doc, payload, _ = self.sources[0]
        for mat in doc['materials']:
            name = mat['name']
            def output(suffix):
                return np.asarray(Image.open(BytesIO(self.files[f'Textures/{name}_{suffix}.png'])))
            base = np.asarray(prep.texture(doc, payload, mat['pbrMetallicRoughness']['baseColorTexture']))
            normal = np.asarray(prep.texture(doc, payload, mat['normalTexture']))
            rough = np.asarray(prep.texture(doc, payload, mat['pbrMetallicRoughness']['metallicRoughnessTexture']))
            np.testing.assert_array_equal(output('BaseColor'), base)
            converted = output('Normal')
            np.testing.assert_array_equal(converted[:, :, 0], normal[:, :, 0])
            np.testing.assert_array_equal(converted[:, :, 1], 255 - normal[:, :, 1])
            np.testing.assert_array_equal(converted[:, :, 2], normal[:, :, 2])
            mask = output('MetallicSmoothness')
            self.assertTrue((mask[:, :, :3] == 0).all())
            np.testing.assert_array_equal(mask[:, :, 3], 255 - rough[:, :, 1])

    def test_deterministic_rebuild(self):
        with tempfile.TemporaryDirectory() as directory, contextlib.redirect_stdout(StringIO()):
            _, report = prep.package(out=Path(directory))
        self.assertEqual(report['sha256'], self.report['sha256'])
        self.assertEqual(report['parts'], self.report['parts'])

    def test_unpack_hashes_and_refuse_edited_files(self):
        with contextlib.redirect_stdout(StringIO()):
            dest = unpacker.unpack(self.out)
        for name, value in self.files.items():
            self.assertEqual((dest / name).read_bytes(), value)
        edited = dest / 'RoofBayV7_LOD1.bytes'
        edited.write_bytes(b'edited by user')
        with self.assertRaises(FileExistsError):
            unpacker.unpack(self.out)
        self.assertEqual(edited.read_bytes(), b'edited by user')

    def test_corrupt_segment_rejected_before_extraction(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory)
            (path / 'package_report.json').write_text(json.dumps(self.report))
            for part in self.report['parts']:
                (path / part['path']).write_bytes((self.out / part['path']).read_bytes())
            target = path / self.report['parts'][0]['path']
            data = bytearray(target.read_bytes())
            data[100] ^= 1
            target.write_bytes(data)
            with self.assertRaises(ValueError):
                unpacker.unpack(path)
            self.assertFalse((path / 'Unpacked').exists())

    def test_unsupported_accessor_fails_explicitly(self):
        doc, payload, _ = self.sources[0]
        changed = copy.deepcopy(doc)
        changed['accessors'][0]['normalized'] = True
        with self.assertRaises(ValueError):
            prep.source_meshes(changed, payload)
        changed = copy.deepcopy(doc)
        changed['accessors'][0]['count'] = 9999999
        with self.assertRaises(ValueError):
            prep.source_meshes(changed, payload)


if __name__ == '__main__':
    unittest.main(verbosity=2)
