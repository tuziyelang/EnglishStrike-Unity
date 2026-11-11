import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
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

    def test_npot_flag_for_mobile_texture_review(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d)
            Image.new("RGB", (256, 512)).save(root / "pot.png")
            Image.new("RGB", (300, 512)).save(root / "npot.png")
            findings = {x["path"]: x for x in audit(root)}
            self.assertFalse(findings["pot.png"]["non_power_of_two"])
            self.assertTrue(findings["npot.png"]["non_power_of_two"])

    def test_corrupt(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "broken.png").write_bytes(b"bad")
            self.assertIn("error", audit(Path(d))[0])

    def test_decompression_bomb_is_reported(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / 'bomb.png').write_bytes(b'placeholder')
            with patch.object(Image, 'open', side_effect=Image.DecompressionBombError('unsafe dimensions')):
                result = audit(Path(d))
            self.assertEqual(result[0]['error'], 'DecompressionBombError')

    def test_decompression_bomb_warning_is_error(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / 'warning.png').write_bytes(b'placeholder')
            with patch.object(Image, 'open', side_effect=Image.DecompressionBombWarning('suspicious dimensions')):
                result = audit(Path(d))
            self.assertEqual(result[0]['error'], 'DecompressionBombWarning')

    def test_pixel_decode_failure_is_reported(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGB", (4, 4)).save(Path(d) / "decode.png")
            with patch.object(Image.Image, "load", side_effect=OSError("decode failed")):
                result = audit(Path(d))
            self.assertEqual(result[0]["error"], "OSError")

    def test_symlink_outside_root_is_not_scanned(self):
        with tempfile.TemporaryDirectory() as d:
            base = Path(d)
            root = base / "assets"
            root.mkdir()
            outside = base / "outside.png"
            Image.new("RGB", (2, 2)).save(outside)
            (root / "outside.png").symlink_to(outside)
            self.assertEqual(audit(root), [])

    def test_non_texture_ignored(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "readme.txt").write_text("hello")
            self.assertEqual(audit(Path(d)), [])


if __name__ == "__main__":
    unittest.main()
