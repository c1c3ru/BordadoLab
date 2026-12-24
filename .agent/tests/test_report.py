import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "hooks"))
from guard import validate_report


class ReportTests(unittest.TestCase):
    def test_reject_missing_empty_incomplete(self):
        for output in ("", "0/0 passaram", "1/2 passaram", "1/1 passaram", "PASS a\n2/2 passaram"):
            with self.subTest(output=output), self.assertRaises(ValueError):
                validate_report(output)

    def test_real_shape(self):
        validate_report("PASS first\nPASS second\n2/2 passaram\n")
