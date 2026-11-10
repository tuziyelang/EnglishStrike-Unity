import struct
import tempfile
import unittest
import zlib
from pathlib import Path
from audit_texture_dimensions import inspect_png


def png_header(width=1024, height=512, bit_depth=8, color_type=6):
    payload = struct.pack('>IIBBBBB', width, height, bit_depth, color_type, 0, 0, 0)
    return b'\x89PNG\r\n\x1a\n' + struct.pack('>I', 13) + b'IHDR' + payload + struct.pack('>I', zlib.crc32(b'IHDR' + payload))


class TextureHeaderTests(unittest.TestCase):
    def check(self, data, max_edge=4096):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'test.png'
            path.write_bytes(data)
            return inspect_png(path, max_edge)

    def test_valid(self):
        self.assertEqual(self.check(png_header()), (1024, 512))

    def test_oversized(self):
        with self.assertRaisesRegex(ValueError, 'dimensions'):
            self.check(png_header(8192, 512))

    def test_zero_size(self):
        with self.assertRaisesRegex(ValueError, 'dimensions'):
            self.check(png_header(0, 512))

    def test_truncated(self):
        with self.assertRaisesRegex(ValueError, 'truncated'):
            self.check(png_header()[:20])

    def test_bad_crc(self):
        with self.assertRaisesRegex(ValueError, 'CRC'):
            self.check(png_header()[:-1] + b'\x00')

    def test_invalid_color_depth(self):
        with self.assertRaisesRegex(ValueError, 'bit depth'):
            self.check(png_header(bit_depth=1, color_type=6))

    def test_invalid_max_edge(self):
        with self.assertRaisesRegex(ValueError, 'positive'):
            self.check(png_header(), 0)


if __name__ == '__main__':
    unittest.main()
