import unittest
from audit_obj_geometry import audit


class ContinuationTests(unittest.TestCase):
    def test_continued_face_is_not_silently_accepted(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 \\\n"
        report = audit(obj)
        self.assertFalse(report["valid"])
        self.assertIn("unsupported_line_continuation", [x["code"] for x in report["issues"]])

    def test_comment_backslash_is_not_continuation(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 # \\\n"
        self.assertTrue(audit(obj)["valid"])


if __name__ == "__main__":
    unittest.main()
