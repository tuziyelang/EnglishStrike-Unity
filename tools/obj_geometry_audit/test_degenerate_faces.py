import unittest
from audit_obj_geometry import audit


class DegenerateFaceTests(unittest.TestCase):
    def test_repeated_vertices(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 1 2\n"
        self.assertIn("degenerate_face_repeated_vertices", [x["code"] for x in audit(obj)["issues"]])

    def test_repeated_vertex_in_quad(self):
        obj = "v 0 0 0\\nv 1 0 0\\nv 1 1 0\\nv 0 1 0\\nf 1 2 3 2\\n"
        self.assertIn("degenerate_face_repeated_vertices", [x["code"] for x in audit(obj)["issues"]])

    def test_distinct_quad(self):
        obj = "v 0 0 0\\nv 1 0 0\\nv 1 1 0\\nv 0 1 0\\nf 1 2 3 4\\n"
        self.assertTrue(audit(obj)["valid"])

    def test_distinct_triangle(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertTrue(audit(obj)["valid"])

    def test_negative_relative_indices(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf -1 -1 -2\n"
        self.assertIn("degenerate_face_repeated_vertices", [x["code"] for x in audit(obj)["issues"]])


if __name__ == "__main__":
    unittest.main()
