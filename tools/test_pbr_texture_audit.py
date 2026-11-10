import tempfile
import unittest
from pathlib import Path
from PIL import Image
from pbr_texture_audit import audit, scan

class TextureAuditTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
    def tearDown(self):
        self.tmp.cleanup()
    def save(self, name, size, mode='RGB'):
        p = self.root / name
        Image.new(mode, size).save(p)
        return p
    def codes(self, p, max_size=2048):
        return [f['code'] for f in audit(p, max_size)]
    def test_valid_png(self):
        self.assertEqual([], self.codes(self.save('albedo.png', (128, 128))))
    def test_non_power_of_two(self):
        self.assertIn('non_power_of_two', self.codes(self.save('uv.png', (120, 128))))
    def test_oversized(self):
        self.assertIn('oversized', self.codes(self.save('large.png', (256, 256)), 128))
    def test_empty(self):
        p = self.root / 'empty.png'; p.touch()
        self.assertIn('empty_file', self.codes(p))
    def test_corrupt(self):
        p = self.root / 'bad.png'; p.write_bytes(b'not a png')
        self.assertIn('unreadable_image', self.codes(p))
    def test_scans_only_supported(self):
        self.save('ok.png', (64, 64))
        (self.root / 'notes.txt').write_text('hi')
        self.assertEqual(['ok.png'], list(scan(self.root)))
    def test_invalid_root(self):
        with self.assertRaises(ValueError): scan(self.root / 'missing')

if __name__ == '__main__': unittest.main()
