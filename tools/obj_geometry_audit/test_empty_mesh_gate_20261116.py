import unittest
from audit_obj_geometry import audit


class EmptyMeshTests(unittest.TestCase):
    def test_empty_file_rejected(self):
        self.assertIn("empty_mesh_no_faces", [i["code"] for i in audit("")["issues"]])

    def test_vertices_without_faces_rejected(self):
        self.assertFalse(audit("v 0 0 0\nv 1 0 0\nv 0 1 0\n")["valid"])

    def test_triangle_accepted(self):
        self.assertTrue(audit("v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n")["valid"])


if __name__ == "__main__":
    unittest.main()
