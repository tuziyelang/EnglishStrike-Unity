import unittest
from audit_obj_face_syntax import audit


class FaceSyntaxTests(unittest.TestCase):
    def test_valid_variants(self):
        self.assertEqual(audit('f 1 2 3\nf 1/2 2/3 3/4\nf -1//-2 -2//-3 -3//-4\nf 1/2/3 2/3/4 3/4/5'), [])

    def test_invalid_forms(self):
        errors = audit('f 1 2\nf 1/ 2/3 3/4\nf 1/2/3/4 2 3\nf 0 2 3\nf ١ 2 3\nf 1// 2 3')
        self.assertEqual(len(errors), 6)
        self.assertEqual(errors[0]['line'], 1)

    def test_comments_and_other_records(self):
        self.assertEqual(audit('v 1 2 3\n# f 1 2\nf 1 2 3 # ignored'), [])


if __name__ == '__main__':
    unittest.main()
