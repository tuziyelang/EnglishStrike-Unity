import tempfile
import unittest
from pathlib import Path
from PIL import Image
from audit_texture_budget import audit


class AuditTest(unittest.TestCase):
    def test_dimension_and_memory(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGB", (4, 2)).save(Path(d) / "valid.png")
            result = audit(Path(d), 8)
            self.assertEqual(result[0]["rgba32_mip_bytes_upper_bound"], 44)
            self.assertNotIn("warning", result[0])

    def test_oversized(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGBA", (16, 4)).save(Path(d) / "large.png")
            self.assertEqual(audit(Path(d), 8)[0]["warning"], "exceeds_max_dimension")

    def test_corrupt(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "broken.png").write_bytes(b"bad")
            self.assertIn("error", audit(Path(d))[0])

    def test_truncated_jpeg_pixel_data(self):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "truncated.jpg"
            Image.new("RGB", (64, 64)).save(path, format="JPEG")
            path.write_bytes(path.read_bytes()[:-2])
            self.assertEqual(audit(Path(d))[0]["error"], "OSError")

    def test_non_texture_ignored(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "readme.txt").write_text("hello")
            self.assertEqual(audit(Path(d)), [])


if __name__ == "__main__":
    unittest.main()
