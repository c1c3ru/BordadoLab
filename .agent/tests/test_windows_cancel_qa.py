"""Ensure the controlled WinForms cancellation scenarios cannot be dropped from the entry point."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]

class WindowsCancelQaContract(unittest.TestCase):
    def test_operator_runner_exercises_controlled_cancellation(self):
        entry = (ROOT / "UiTests/Program.cs").read_text(encoding="utf-8")
        self.assertIn("await ExerciseCancellation(form, importer, root.FullName)", entry)
        self.assertTrue((ROOT / "UiTests/CancellationScenarios.cs").is_file())
