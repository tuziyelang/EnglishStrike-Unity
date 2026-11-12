import tempfile
import unittest
from pathlib import Path
from audit_obj_face_indices import inspect_indices


class TestIndices(unittest.TestCase):
    def run_case(self, source):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'test.obj'
            path.write_text(source)
            return inspect_indices(path)

    def test_valid_relative_indices(self):
        self.assertEqual(
            self.run_case('v 0 0 0\nvt 0 0\nvn 0 0 1\nf -1/-1/-1 -1/-1/-1 -1/-1/-1\n'),
            dict(vertex=0, uv=0, normal=0))

    def test_out_of_bounds_and_zero(self):
        self.assertEqual(
            self.run_case('v 0 0 0\nvt 0 0\nvn 0 0 1\nf 2/0/-2 1/2/2 1/1/1\n'),
            dict(vertex=1, uv=2, normal=2))

    def test_reject_unicode_digit(self):
        self.assertEqual(
            self.run_case('v 0 0 0\nf １ 1 1\n'),
            dict(vertex=1, uv=0, normal=0))


if __name__ == '__main__':
    unittest.main()
