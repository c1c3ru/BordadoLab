"""Require the actual Windows operator harness to run in CI, not merely compile."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]

class WindowsOperatorQaContract(unittest.TestCase):
    def test_ci_executes_operator_harness(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        self.assertIn("runs-on: windows-latest", workflow)
        self.assertIn("dotnet run --project UiTests -c Release", workflow)
        self.assertIn("timeout-minutes:", workflow)
        self.assertTrue((ROOT / "UiTests/UiTests.csproj").is_file())
