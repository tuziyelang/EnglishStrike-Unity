import struct
import unittest
import zlib
from audit_urp_mask_png import inspect, SIGNATURE

def chunk(kind, payload):
    return struct.pack(">I", len(payload)) + kind + payload + struct.pack(">I", zlib.crc32(kind + payload) & 0xffffffff)

def png(color=6, depth=8, width=2, height=2):
    header = struct.pack(">IIBBBBB", width, height, depth, color, 0, 0, 0)
    return SIGNATURE + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(b"\x00" + b"\x00" * (width * 4))) + chunk(b"IEND", b"")

class MaskTests(unittest.TestCase):
    def test_rgba(self):
        self.assertEqual(inspect(png()), (2, 2))
    def test_rgb_rejected(self):
        with self.assertRaisesRegex(ValueError, "RGBA"):
            inspect(png(color=2))
    def test_oversized_rejected(self):
        with self.assertRaisesRegex(ValueError, "oversized"):
            inspect(png(width=4097))
    def test_crc_rejected(self):
        data = bytearray(png())
        data[20] ^= 1
        with self.assertRaisesRegex(ValueError, "CRC"):
            inspect(bytes(data))
    def test_truncated_rejected(self):
        with self.assertRaises(ValueError):
            inspect(png()[:-4])

if __name__ == "__main__":
    unittest.main()
