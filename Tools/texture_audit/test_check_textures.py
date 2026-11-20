import tempfile
import unittest
from pathlib import Path
from PIL import Image
from check_textures import inspect

class TextureAuditTests(unittest.TestCase):
    def test_valid(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'ok.png'
            Image.new('RGB', (512, 512)).save(p)
            self.assertEqual(inspect(p)['issues'], [])

    def test_non_power_of_two(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'odd.png'
            Image.new('RGBA', (513, 512)).save(p)
            self.assertIn('non_power_of_two', inspect(p)['issues'])

    def test_oversize(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'large.png'
            Image.new('L', (8192, 8)).save(p)
            self.assertIn('dimension_exceeds_4096', inspect(p)['issues'])

if __name__ == '__main__':
    unittest.main()
