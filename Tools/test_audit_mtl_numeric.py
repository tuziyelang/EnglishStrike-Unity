import unittest
from audit_mtl_numeric import audit_mtl


class MtlAuditTests(unittest.TestCase):
    def test_valid_materials(self):
        self.assertEqual([], audit_mtl("newmtl alloy\nKd 0.1 0.2 0.3\nNs 180\nnewmtl glass\nd 0.5"))
    def test_duplicate_name(self):
        self.assertTrue(any("duplicate" in e for e in audit_mtl("newmtl x\nnewmtl x")))
    def test_nonfinite(self):
        self.assertTrue(any("nonfinite" in e for e in audit_mtl("newmtl x\nKd nan 0 1")))
    def test_bad_arity(self):
        self.assertTrue(any("requires 3" in e for e in audit_mtl("newmtl x\nKd 0.1 0.2")))
    def test_out_of_range(self):
        self.assertTrue(any("outside" in e for e in audit_mtl("newmtl x\nd 1.5")))
    def test_ns_upper_bound(self):
        self.assertTrue(any("Ns outside" in e for e in audit_mtl("newmtl x\nNs 1000.01")))
        self.assertEqual([], audit_mtl("newmtl x\nNs 1000"))
    def test_ni_zero(self):
        self.assertTrue(any("Ni must be positive" in e for e in audit_mtl("newmtl x\nNi 0")))
        self.assertEqual([], audit_mtl("newmtl x\nNi 1"))
    def test_missing_declaration(self):
        self.assertTrue(audit_mtl("Kd 0 0 0"))


if __name__ == "__main__":
    unittest.main()
