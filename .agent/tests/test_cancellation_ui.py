"""Static wiring checks; desktop behaviour still needs Windows validation."""
from pathlib import Path
import unittest

class CancellationUiTests(unittest.TestCase):
    def test_cancel_generation_and_comparison(self):
        source = (Path(__file__).resolve().parents[2] / "Desktop/Program.cs").read_text(encoding="utf-8")
        for expected in ("Button cancelWork", "cancelWork.Click+=", "CancellationTokenSource", "OnFormClosing", "CancellationToken token"):
            self.assertIn(expected, source)
        generate = source.split("private async Task Generate(", 1)[1].split("private bool ReviewCoverage", 1)[0]
        self.assertIn("MaterialPlan.Create(d,options,token)", generate)
        self.assertIn("CoverageAnalyzer.Analyze(d,generated,cancellationToken:token)", generate)
        self.assertIn("catch(OperationCanceledException)", generate)
        self.assertIn("token.ThrowIfCancellationRequested();", generate)
