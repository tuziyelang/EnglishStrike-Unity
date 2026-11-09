"""Offline regression tests for staged split OBJ pack verification."""
import gzip
import hashlib
import json
import tempfile
import unittest
from pathlib import Path
from verify_split_asset import verify


class VerifySplitAssetTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.name = 'fixture'
        obj = b'o test\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n'
        compressed = gzip.compress(obj, mtime=0)
        self.manifest = {
            'name': self.name, 'format': 'gzip-concatenated-binary-parts',
            'part_count': 2, 'part_size': (len(compressed) + 1) // 2,
            'compressed_bytes': len(compressed),
            'compressed_sha256': hashlib.sha256(compressed).hexdigest(),
            'uncompressed_bytes': len(obj),
            'uncompressed_sha256': hashlib.sha256(obj).hexdigest(),
        }
        size = self.manifest['part_size']
        (self.root / 'fixture.obj.gz.part01').write_bytes(compressed[:size])
        (self.root / 'fixture.obj.gz.part02').write_bytes(compressed[size:])
        self.path = self.root / 'fixture.manifest.json'
        self.save()

    def save(self):
        self.path.write_text(json.dumps(self.manifest), encoding='utf-8')

    def test_valid_split_pack(self):
        self.assertEqual(verify(self.path)['parts'], 2)

    def test_corrupt_part_rejected(self):
        part = self.root / 'fixture.obj.gz.part02'
        raw = bytearray(part.read_bytes())
        raw[-1] ^= 1
        part.write_bytes(raw)
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_missing_part_rejected(self):
        (self.root / 'fixture.obj.gz.part02').unlink()
        with self.assertRaises(FileNotFoundError):
            verify(self.path)

    def test_wrong_part_size_rejected(self):
        self.manifest['part_size'] += 1
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_wrong_uncompressed_hash_rejected(self):
        self.manifest['uncompressed_sha256'] = '0' * 64
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_unsafe_name_rejected(self):
        self.manifest['name'] = '../fixture'
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_dotdot_asset_name_rejected(self):
        self.manifest['name'] = '..'
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_control_character_asset_name_rejected(self):
        self.manifest['name'] = 'fixture\nother'
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_zero_part_size_rejected(self):
        self.manifest['part_size'] = 0
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_boolean_part_size_rejected(self):
        self.manifest['part_size'] = True
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_boolean_compressed_bytes_rejected(self):
        self.manifest['compressed_bytes'] = True
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_zero_uncompressed_bytes_rejected(self):
        self.manifest['uncompressed_bytes'] = 0
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_boolean_uncompressed_bytes_rejected(self):
        self.manifest['uncompressed_bytes'] = True
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)

    def test_declared_uncompressed_size_too_small_rejected(self):
        self.manifest['uncompressed_bytes'] = 1
        self.save()
        with self.assertRaisesRegex(ValueError, 'Uncompressed byte count mismatch'):
            verify(self.path)

    def test_concatenated_gzip_members_accepted(self):
        obj = b'o test\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n'
        packed = gzip.compress(obj[:10], mtime=0) + gzip.compress(obj[10:], mtime=0)
        size = (len(packed) + 1) // 2
        self.manifest.update(part_size=size, compressed_bytes=len(packed),
                             compressed_sha256=hashlib.sha256(packed).hexdigest(),
                             uncompressed_bytes=len(obj),
                             uncompressed_sha256=hashlib.sha256(obj).hexdigest())
        (self.root / 'fixture.obj.gz.part01').write_bytes(packed[:size])
        (self.root / 'fixture.obj.gz.part02').write_bytes(packed[size:])
        self.save()
        self.assertEqual(verify(self.path)['obj_bytes'], len(obj))

    def test_oversized_final_part_rejected(self):
        part = self.root / 'fixture.obj.gz.part02'
        part.write_bytes(part.read_bytes() + b'extra')
        with self.assertRaisesRegex(ValueError, 'Unexpected part size'):
            verify(self.path)

    def test_empty_final_part_rejected(self):
        (self.root / 'fixture.obj.gz.part02').write_bytes(b'')
        with self.assertRaisesRegex(ValueError, 'Unexpected part size'):
            verify(self.path)

    def test_header_only_obj_rejected(self):
        obj = b"# generated placeholder\n"
        packed = gzip.compress(obj, mtime=0)
        size = (len(packed) + 1) // 2
        self.manifest.update(part_size=size, compressed_bytes=len(packed),
                             compressed_sha256=hashlib.sha256(packed).hexdigest(),
                             uncompressed_bytes=len(obj),
                             uncompressed_sha256=hashlib.sha256(obj).hexdigest())
        (self.root / "fixture.obj.gz.part01").write_bytes(packed[:size])
        (self.root / "fixture.obj.gz.part02").write_bytes(packed[size:])
        self.save()
        with self.assertRaisesRegex(ValueError, "OBJ has no vertex or face records"):
            verify(self.path)

    def test_invalid_face_index_rejected(self):
        self.replace_obj(b"o test\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 4\n")
        with self.assertRaisesRegex(ValueError, "missing vertex"):
            verify(self.path)

    def test_two_corner_face_rejected(self):
        self.replace_obj(b"v 0 0 0\nv 1 0 0\nf 1 2\n")
        with self.assertRaisesRegex(ValueError, "Invalid OBJ face record"):
            verify(self.path)

    def test_negative_face_indices_accepted(self):
        self.replace_obj(b"v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n")
        self.assertEqual(verify(self.path)['parts'], 2)

    def test_malformed_face_corner_suffixes_rejected(self):
        for suffix in (b'1/abc', b'1/2/3/4', b'1/', b'1//', b'1/0', b'1//0'):
            with self.subTest(suffix=suffix):
                self.replace_obj(b'v 0 0 0\\nv 1 0 0\\nv 0 1 0\\nf ' + suffix + b' 2 3\\n')
                with self.assertRaisesRegex(ValueError, 'Invalid OBJ face corner'):
                    verify(self.path)

    def test_valid_face_corner_forms_accepted(self):
        for corner in (b'1', b'1/1', b'1//1', b'1/1/1'):
            with self.subTest(corner=corner):
                self.replace_obj(b'v 0 0 0\\nv 1 0 0\\nv 0 1 0\\nf ' + corner + b' 2 3\\n')
                self.assertEqual(verify(self.path)['parts'], 2)

    def replace_obj(self, obj):
        packed = gzip.compress(obj, mtime=0)
        size = (len(packed) + 1) // 2
        self.manifest.update(part_size=size, compressed_bytes=len(packed),
                             compressed_sha256=hashlib.sha256(packed).hexdigest(),
                             uncompressed_bytes=len(obj),
                             uncompressed_sha256=hashlib.sha256(obj).hexdigest())
        (self.root / 'fixture.obj.gz.part01').write_bytes(packed[:size])
        (self.root / 'fixture.obj.gz.part02').write_bytes(packed[size:])
        self.save()

    def test_boolean_part_count_rejected(self):
        self.manifest['part_count'] = True
        self.save()
        with self.assertRaises(ValueError):
            verify(self.path)


if __name__ == '__main__':
    unittest.main()
