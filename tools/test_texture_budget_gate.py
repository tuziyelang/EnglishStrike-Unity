"""CLI regression tests for optional oversized source-texture failure gate."""
import tempfile
import unittest
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from PIL import Image
from audit_texture_budget import main


class TextureGateTest(unittest.TestCase):
    def test_oversized_warning_optional_failure(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGB", (16, 4)).save(Path(d) / "large.png")
            with redirect_stdout(StringIO()):
                self.assertEqual(main([d, "--max-dimension", "8"]), 0)
                self.assertEqual(main([d, "--max-dimension", "8", "--fail-on-oversized"]), 1)

    def test_compliant_texture_passes_gate(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGB", (8, 4)).save(Path(d) / "ok.png")
            with redirect_stdout(StringIO()):
                self.assertEqual(main([d, "--max-dimension", "8", "--fail-on-oversized"]), 0)

    def test_corrupt_texture_fails_without_gate(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "broken.png").write_bytes(b"bad")
            with redirect_stdout(StringIO()):
                self.assertEqual(main([d]), 1)


if __name__ == "__main__":
    unittest.main()
