"""Structural guard: coverage review on all three export routes; not a WinForms runtime test."""
from pathlib import Path
import unittest

class CoverageUiTests(unittest.TestCase):
    def test_all_saves_review_current_coverage(self):
        source=(Path(__file__).resolve().parents[2]/"Desktop/Program.cs").read_text(encoding="utf-8")
        self.assertEqual(source.count("!ReviewCoverage(true)"),3)
        self.assertIn("coverage=null",source.split("private void ClearPlan()",1)[1].split("private ",1)[0])
        self.assertIn("CoverageAnalyzer.Analyze(d,generated,cancellationToken:token)",source)
        decoration=source.split("private async Task ExportDecorations()",1)[1].split("private async Task ExportDst()",1)[0]
        line=source.split("private async Task ExportDst()",1)[1].split("private async Task ReviewAndSaveDst(",1)[0]
        csv=source.split("private void Export()",1)[1]
        self.assertLess(decoration.index("!ReviewCoverage(true)"),decoration.index("new DecorationDialog"))
        self.assertLess(line.index("!ReviewCoverage(true)"),line.index("DstExport.Encode(runs,token)"))
        self.assertLess(csv.index("!ReviewCoverage(true)"),csv.index("new SaveFileDialog"))
