import gzip
import hashlib
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from check_g03_parts import verify

class IntegrityTests(unittest.TestCase):
    def test_valid_and_tampered_parts(self):
        with TemporaryDirectory() as temp:
            folder = Path(temp)
            source = b'o Sentry\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n'
            zipped = gzip.compress(source)
            size = len(zipped) // 2
            manifest = dict(name='ES_Sentry_G03', format='gzip-concatenated-binary-parts',
                            part_count=2, part_size=size, compressed_bytes=len(zipped),
                            compressed_sha256=hashlib.sha256(zipped).hexdigest(),
                            uncompressed_bytes=len(source),
                            uncompressed_sha256=hashlib.sha256(source).hexdigest())
            (folder / 'ES_Sentry_G03.manifest.json').write_text(json.dumps(manifest))
            first = folder / 'ES_Sentry_G03.obj.gz.part01'
            second = folder / 'ES_Sentry_G03.obj.gz.part02'
            first.write_bytes(zipped[:size])
            second.write_bytes(zipped[size:])
            self.assertEqual(verify(folder), (2, len(source)))
            second.write_bytes(zipped[size:-1] + b'X')
            with self.assertRaisesRegex(ValueError, 'SHA256'):
                verify(folder)
            second.unlink()
            with self.assertRaisesRegex(ValueError, 'Missing'):
                verify(folder)

if __name__ == '__main__':
    unittest.main()
