import tempfile
import unittest
from pathlib import Path
from audit_obj import audit

GOOD = """v 0 0 0
v 1 0 0
v 0 1 0
vt 0 0
vt 1 0
vt 0 1
vn 0 0 1
f 1/1/1 2/2/1 3/3/1
"""


class ObjAuditTests(unittest.TestCase):
    def check(self, data):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "fixture.obj"
            path.write_text(data)
            return audit(path)

    def test_good(self):
        self.assertTrue(self.check(GOOD)["ok"])

    def test_nonfinite(self):
        self.assertFalse(self.check(GOOD.replace("v 1 0 0", "v nan 0 0"))["ok"])

    def test_zero_length_normal(self):
        self.assertFalse(self.check(GOOD.replace("vn 0 0 1", "vn 0 0 0"))["ok"])

    def test_overflowing_geometry_cross_product(self):
        huge = GOOD.replace("v 1 0 0", "v 1e200 0 0").replace("v 0 1 0", "v 0 1e200 0")
        self.assertFalse(self.check(huge)["ok"])

    def test_overflowing_uv_area(self):
        huge = GOOD.replace("vt 1 0", "vt 1e200 0").replace("vt 0 1", "vt 0 1e200")
        self.assertFalse(self.check(huge)["ok"])

    def test_invalid_index(self):
        self.assertFalse(self.check(GOOD.replace("3/3/1", "9/3/1"))["ok"])

    def test_degenerate_uv(self):
        self.assertFalse(self.check(GOOD.replace("vt 0 1", "vt 0 0"))["ok"])

    def test_degenerate_geometry(self):
        self.assertFalse(self.check(GOOD.replace("v 0 1 0", "v 0 0 0"))["ok"])

    def test_missing_normal_reference(self):
        self.assertFalse(self.check(GOOD.replace("3/3/1", "3/3"))["ok"])


if __name__ == "__main__":
    unittest.main()
