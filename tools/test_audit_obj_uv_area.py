import unittest
from audit_obj_uv_area import audit

class UVTests(unittest.TestCase):
    def test_valid(self):
        self.assertEqual(audit("vt 0 0\nvt 1 0\nvt 0 1\nf 1/1 2/2 3/3")["degenerate_uv_triangles"], 0)
    def test_collapsed(self):
        self.assertEqual(audit("vt 0 0\nvt 0 0\nvt 1 1\nf 1/1 2/2 3/3")["degenerate_uv_triangles"], 1)
    def test_negative(self):
        self.assertEqual(audit("vt 0 0\nvt 1 0\nvt 0 1\nf 1/-3 2/-2 3/-1")["triangles"], 1)
    def test_missing(self):
        self.assertEqual(audit("f 1 2 3")["missing_uv_faces"], 1)
    def test_invalid(self):
        self.assertEqual(audit("vt 0 0\nf 1/1 2/2 3/1")["invalid_faces"], 1)

if __name__ == "__main__":
    unittest.main()
