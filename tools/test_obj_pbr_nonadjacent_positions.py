"""Regression tests for nonadjacent identical OBJ corner positions."""
import unittest
from audit_obj_pbr import inspect_obj


class DuplicateCornerPositionsTests(unittest.TestCase):
    def test_nonadjacent_duplicate_position_is_degenerate(self):
        obj = ("v 0 0 0\nv 2 0 0\nv 0 0 0\nv 0 2 0\n"
               "f 1 2 3 4\n")
        self.assertEqual(inspect_obj(obj)["degenerate_faces"], 1)

    def test_distinct_quad_is_not_degenerate(self):
        obj = ("v 0 0 0\nv 2 0 0\nv 2 2 0\nv 0 2 0\n"
               "f 1 2 3 4\n")
        self.assertEqual(inspect_obj(obj)["degenerate_faces"], 0)


if __name__ == "__main__":
    unittest.main()
