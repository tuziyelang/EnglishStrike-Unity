import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from validate_art_manifest import validate

class ManifestGateTests(unittest.TestCase):
    def test_valid_corrupt_missing_and_unsafe_name(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            data = b'abcdef'
            for i, chunk in enumerate((data[:3], data[3:]), 1):
                (root / f'Asset.obj.gz.part{i:02d}').write_bytes(chunk)
            m = {'format': 'gzip-concatenated-binary-parts', 'name': 'Asset',
                 'part_count': 2, 'part_size': 3, 'compressed_bytes': 6,
                 'compressed_sha256': hashlib.sha256(data).hexdigest()}
            path = root / 'Asset.manifest.json'
            path.write_text(json.dumps(m))
            self.assertEqual(validate(path), [])
            (root / 'Asset.obj.gz.part02').write_bytes(b'xyz')
            self.assertTrue(any('SHA-256' in x for x in validate(path)))
            (root / 'Asset.obj.gz.part02').unlink()
            self.assertTrue(validate(path))
            m['name'] = '../escape'
            path.write_text(json.dumps(m))
            self.assertIn('unsafe asset name', validate(path))

if __name__ == '__main__':
    unittest.main()
