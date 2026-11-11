"""Regression tests for non-square mip chains, 1x1 textures and extension casing.

Run: python -m unittest discover -s tools -p 'test_*.py'
"""
import tempfile
import unittest
from pathlib import Path
from PIL import Image
from audit_texture_budget import audit


class TextureBudgetEdgeCases(unittest.TestCase):
    def test_odd_non_square_mip_chain(self):
        with tempfile.TemporaryDirectory() as directory:
            Image.new("RGB", (5, 3)).save(Path(directory) / "odd.png")
            item = audit(Path(directory))[0]
            self.assertEqual(item["rgba32_mip_bytes_upper_bound"], 4 * (15 + 2 + 1))

    def test_non_power_of_two_is_informational(self):
        with tempfile.TemporaryDirectory() as directory:
            Image.new("RGB", (5, 4)).save(Path(directory) / "npot.png")
            item = audit(Path(directory))[0]
            self.assertTrue(item["non_power_of_two"])
            self.assertNotIn("warning", item)

    def test_power_of_two_is_not_flagged(self):
        with tempfile.TemporaryDirectory() as directory:
            Image.new("RGB", (8, 4)).save(Path(directory) / "pot.png")
            self.assertFalse(audit(Path(directory))[0]["non_power_of_two"])

    def test_one_pixel_texture(self):
        with tempfile.TemporaryDirectory() as directory:
            Image.new("RGB", (1, 1)).save(Path(directory) / "tiny.png")
            self.assertEqual(audit(Path(directory))[0]["rgba32_mip_bytes_upper_bound"], 4)

    def test_jpeg_extension_case_insensitive(self):
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory) / "photo.jpg"
            Image.new("RGB", (2, 2)).save(source)
            (Path(directory) / "photo.JPG").write_bytes(source.read_bytes())
            self.assertEqual(len(audit(Path(directory))), 2)


if __name__ == "__main__":
    unittest.main()
