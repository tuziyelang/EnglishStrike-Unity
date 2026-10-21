#!/usr/bin/env python3
"""Independent checks of ACTUAL V7-to-Unity staged bytes; not Unity execution."""
import gzip
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import numpy as np
from PIL import Image
import prepare_roofbay_v7 as build


class ReviewKitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.root = build.DEFAULT_OUT
        cls.manifest = json.loads((cls.root / 'manifest.json').read_text())
        cls.payloads = [json.loads(gzip.decompress((cls.root / f'LOD{i}.mesh.json.gz').read_bytes())) for i in range(3)]

    def test_01_all_transfer_hashes(self):
        self.assertEqual(len(self.manifest['files']), 21)
        for f in self.manifest['files']:
            data = (self.root / f['path']).read_bytes()
            self.assertEqual(len(data), f['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), f['sha256'])

    def test_02_geometry_roundtrip_exact(self):
        for lod, payload in enumerate(self.payloads):
            doc, raw = build.read_glb(build.SOURCE / f'Huanghelou_RoofBayV7_LOD{lod}_PhotoDerived_Optimized.glb', build.SOURCE_SHA[lod])
            self.assertEqual(len(payload['meshes']), 6)
            for source, staged in zip(doc['meshes'], payload['meshes']):
                p = source['primitives'][0]
                pos = np.asarray(staged['positions']).reshape(-1, 3)
                normals = np.asarray(staged['normals']).reshape(-1, 3)
                pos[:, 2] *= -1
                normals[:, 2] *= -1
                np.testing.assert_array_equal(pos, build.accessor(doc, raw, p['attributes']['POSITION']))
                np.testing.assert_array_equal(normals, build.accessor(doc, raw, p['attributes']['NORMAL']))
                np.testing.assert_array_equal(np.asarray(staged['uv']).reshape(-1, 2), build.accessor(doc, raw, p['attributes']['TEXCOORD_0']))
                indices = np.asarray(staged['triangles']).reshape(-1, 3)[:, [0, 2, 1]]
                np.testing.assert_array_equal(indices.ravel(), build.accessor(doc, raw, p['indices']).ravel())
                self.assertEqual(staged['material'], p['material'])

    def test_03_every_triangle_and_normal(self):
        for payload, expected in zip(self.payloads, [31720, 11476, 6372]):
            count = 0
            for mesh in payload['meshes']:
                v = np.asarray(mesh['positions']).reshape(-1, 3)
                n = np.asarray(mesh['normals']).reshape(-1, 3)
                ids = np.asarray(mesh['triangles']).reshape(-1, 3)
                self.assertGreaterEqual(ids.min(), 0)
                self.assertLess(ids.max(), len(v))
                cross = np.cross(v[ids[:, 1]] - v[ids[:, 0]], v[ids[:, 2]] - v[ids[:, 0]])
                self.assertTrue((np.linalg.norm(cross, axis=1) > 1e-8).all())
                self.assertTrue(((cross * n[ids].mean(axis=1)).sum(axis=1) > 0).all())
                np.testing.assert_allclose(np.linalg.norm(n, axis=1), 1, atol=1e-4)
                count += len(ids)
            self.assertEqual(count, expected)

    def test_04_18_maps_orientation_and_all_mask_pixels(self):
        doc, raw = build.read_glb(build.SOURCE / 'Huanghelou_RoofBayV7_LOD0_PhotoDerived_Optimized.glb', build.SOURCE_SHA[0])
        self.assertEqual(len(list(self.root.glob('*.png'))), 18)
        for m in doc['materials']:
            pbr = m['pbrMetallicRoughness']
            for suffix, info in [('_BaseColor.png', pbr['baseColorTexture']), ('_Normal.png', m['normalTexture'])]:
                source = np.asarray(build.texture(doc, raw, info))
                result = np.asarray(Image.open(self.root / (m['name'] + suffix)))
                np.testing.assert_array_equal(result, source[::-1])
            source = np.asarray(build.texture(doc, raw, pbr['metallicRoughnessTexture']), dtype=np.float64)[::-1]
            result = np.asarray(Image.open(self.root / (m['name'] + '_MetallicSmoothness.png')))
            self.assertEqual(result.shape[2], 4)
            np.testing.assert_array_equal(result[:, :, 0], np.rint(source[:, :, 2] * pbr['metallicFactor']).astype('uint8'))
            np.testing.assert_array_equal(result[:, :, 3], np.rint(255 - source[:, :, 1] * pbr['roughnessFactor']).astype('uint8'))
            self.assertTrue((result[:, :, 1:3] == 0).all())

    def test_05_mask_extremes_and_factors(self):
        pixels = np.array([[[0, 0, 255], [0, 255, 0], [0, 128, 128]]], dtype='uint8')
        out = np.asarray(build.smoothness_mask(Image.fromarray(pixels), 0.5, 0.5))
        np.testing.assert_array_equal(out[0, :, 0], [128, 0, 64])
        np.testing.assert_array_equal(out[0, :, 3], [255, 128, 191])

    def test_06_shared_origin_bounds(self):
        for payload in self.payloads:
            pts = np.concatenate([np.array(m['positions']).reshape(-1, 3) for m in payload['meshes']])
            np.testing.assert_allclose(pts.min(0), [-7.6372671, -0.09, -0.31], atol=1e-6)
            np.testing.assert_allclose(pts.max(0), [7.6372671, 8.1159744, 6.3720345], atol=1e-6)

    def test_07_corrupt_source_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'corrupt.glb'
            p.write_bytes(b'not a valid transferred model')
            with self.assertRaisesRegex(ValueError, 'SHA-256'):
                build.read_glb(p, build.SOURCE_SHA[0])

    def test_08_deterministic_rebuild(self):
        with tempfile.TemporaryDirectory() as d:
            build.prepare(Path(d))
            for p in self.root.iterdir():
                self.assertEqual(p.read_bytes(), (Path(d) / p.name).read_bytes(), p.name)

    def test_09_flat_uv_image_flip_preserves_sampling(self):
        # Top/bottom asymmetry detects double flips. Unity v=0 samples bottom row.
        original = np.array([[[1, 2, 3]], [[20, 40, 60]]], dtype='uint8')
        staged = original[::-1]
        for gltf_v, row in [(0, 0), (1, 1)]:
            unity_array_row = 1 - gltf_v
            np.testing.assert_array_equal(staged[unity_array_row], original[row])


if __name__ == '__main__':
    unittest.main(verbosity=2)
