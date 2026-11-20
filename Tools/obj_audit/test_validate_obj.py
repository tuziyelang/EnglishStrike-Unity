import tempfile
import unittest
from pathlib import Path
from validate_obj import inspect

class ObjAuditTests(unittest.TestCase):
    def check(self, source):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "mesh.obj"
            path.write_text(source)
            return inspect(path)

    def test_repeated_vertex_absolute(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 1/1/1\n")
        self.assertTrue(any("repeated vertex position" in issue for issue in issues))

    def test_repeated_vertex_mixed_relative(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 2/1/1 -2/1/1 3/1/1\n")
        self.assertTrue(any("repeated vertex position" in issue for issue in issues))

    def test_nan_position(self):
        _, issues = self.check("v nan 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("invalid v components" in issue for issue in issues))

    def test_infinite_uv(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt inf 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("invalid vt components" in issue for issue in issues))

    def test_short_normal(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("fewer than 3" in issue for issue in issues))

    def test_valid(self):
        counts, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertEqual(counts["triangles"], 1)
        self.assertFalse(issues)

    def test_invalid_uv(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/2/1 2/1/1 3/1/1\n")
        self.assertTrue(any("out-of-range vt" in item for item in issues))

    def test_relative_indices(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf -3/-1/-1 -2/-1/-1 -1/-1/-1\n")
        self.assertFalse(issues)

    def test_missing_normals(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nf 1/1 2/1 3/1\n")
        self.assertIn("no vertex normals", issues)

    def test_missing_corner_uv(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1//1 2/1/1 3/1/1\n")
        self.assertTrue(any("missing vt" in issue for issue in issues))

    def test_missing_corner_normal(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1 2/1 3/1\n")
        self.assertTrue(any("missing vn" in issue for issue in issues))

    def test_extra_corner_fields(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("malformed face corner" in issue for issue in issues))

    def test_inline_comment(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1 # comment\n")
        self.assertFalse(issues)

    def test_extra_position_component(self):
        _, issues = self.check("v 0 0 0 1 9\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("v has more than 4 components" in issue for issue in issues))

    def test_extra_uv_component(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0 0 8\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("vt has more than 3 components" in issue for issue in issues))

    def test_extra_normal_component(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1 8\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("vn has more than 3 components" in issue for issue in issues))

    def test_valid_optional_position_weight_and_uv_depth(self):
        _, issues = self.check("v 0 0 0 1\nv 1 0 0 1\nv 0 1 0 1\nvt 0 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertFalse(issues)

    def test_zero_normal(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 0\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertTrue(any("zero-length normal" in issue for issue in issues))

    def test_nonzero_small_normal(self):
        _, issues = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 1e-20 0 0\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertFalse(issues)

if __name__ == "__main__":
    unittest.main()
