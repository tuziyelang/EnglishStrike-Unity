import tempfile
import unittest
from pathlib import Path
from PIL import Image
from audit_texture_budget import audit, summarize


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

    def test_non_texture_ignored(self):
        with tempfile.TemporaryDirectory() as d:
            (Path(d) / "readme.txt").write_text("hello")
            self.assertEqual(audit(Path(d)), [])

    def test_total_budget_counts_only_valid_textures(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new("RGB", (4, 2)).save(Path(d) / "one.png")
            Image.new("RGB", (4, 2)).save(Path(d) / "two.png")
            (Path(d) / "bad.png").write_bytes(b"bad")
            findings = audit(Path(d))
            summary = summarize(findings, max_total_mib=0.00008)
            self.assertEqual(summary["rgba32_mip_bytes_upper_bound_total"], 88)
            self.assertEqual(summary["estimated_texture_count"], 2)
            self.assertEqual(summary["invalid_texture_count"], 1)
            self.assertTrue(summary["exceeds_total_budget"])
            self.assertFalse(summarize(findings, max_total_mib=1)["exceeds_total_budget"])

    def test_empty_total(self):
        self.assertEqual(summarize([])["rgba32_mip_bytes_upper_bound_total"], 0)
        self.assertNotIn("exceeds_total_budget", summarize([]))


if __name__ == "__main__":
    unittest.main()
