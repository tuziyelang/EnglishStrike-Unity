import unittest
from audit_obj_face_syntax import audit


class FaceSyntaxTests(unittest.TestCase):
    def test_valid_variants(self):
        self.assertEqual(audit('f 1 2 3\nf 1/2 2/3 3/4\nf -1//-2 -2//-3 -3//-4\nf 1/2/3 2/3/4 3/4/5'), [])

    def test_invalid_forms(self):
        errors = audit('f 1 2\nf 1/ 2/3 3/4\nf 1/2/3/4 2 3\nf 0 2 3\nf ١ 2 3\nf 1// 2 3')
        self.assertEqual(len(errors), 6)
        self.assertEqual(errors[0]['line'], 1)

    def test_very_long_indices_do_not_crash(self):
        huge = '9' * 5000
        self.assertEqual(audit(f'f {huge} 2 3'), [])
        self.assertEqual(audit(f'f -{huge} 2 3'), [])
        self.assertEqual(audit('f -0000 2 3'), [{'line': 1, 'reason': 'invalid_face_index', 'corner': '-0000'}])

    def test_comments_and_other_records(self):
        self.assertEqual(audit('v 1 2 3\n# f 1 2\nf 1 2 3 # ignored'), [])


    def test_continued_face_valid(self):
        self.assertEqual(audit('f 1 2 \\\n 3 # trailing comment'), [])

    def test_continued_face_bad_index_reports_start(self):
        self.assertEqual(audit('v 0 0 0\nf 1 2 \\\n 0'), [{'line': 2, 'reason': 'invalid_face_index', 'corner': '0'}])

    def test_dangling_continuation_rejected(self):
        self.assertTrue(audit('f 1 2 3 \\'))


if __name__ == '__main__':
    unittest.main()
