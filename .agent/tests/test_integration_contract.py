"""Detect lost registrations and UI entry points after conflict resolution."""
import re
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]

class IntegrationContractTests(unittest.TestCase):
    def test_all_case_providers_are_registered_before_filtering(self):
        test_dir = ROOT / "Tests"
        runner = (test_dir / "Program.cs").read_text(encoding="utf-8")
        before_filter = runner.split('if(args.Contains("--synthetic-only"', 1)[0]
        providers = {
            path.stem for path in test_dir.glob("*Tests.cs")
            if re.search(r"\bCases\s*=>", path.read_text(encoding="utf-8"))
        }
        registered = re.findall(r"\.Concat\(\s*(\w+)\.Cases\s*\)", before_filter)
        self.assertTrue(providers)
        self.assertCountEqual(registered, providers)

    def test_dst_inspection_entry_point_when_reader_exists(self):
        if not (ROOT / "Desktop/DstInspectionForm.cs").exists():
            return
        source = (ROOT / "Desktop/Program.cs").read_text(encoding="utf-8")
        for expected in ("ToolStripMenuItem inspectDst", "Items.Add(inspectDst)",
                         "inspectDst.Click+=", "inspectDst.Enabled=!value",
                         "new DstInspectionForm("):
            with self.subTest(expected=expected):
                self.assertIn(expected, source)
