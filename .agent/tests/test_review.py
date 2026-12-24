"""Regression cases found during independent review of issue 12."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

HOOKS = Path(__file__).resolve().parents[1] / "hooks"
sys.path.insert(0, str(HOOKS))
from guard import validate_report


class ReviewTests(unittest.TestCase):
    def test_pre_edit_from_subdirectory(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            tests = root / "Tests"
            tests.mkdir()
            (tests / "Program.cs").write_text("existing")
            for args in (["init", "-q"], ["add", "."],
                         ["-c", "user.name=QA", "-c", "user.email=qa@example.invalid",
                          "commit", "-qm", "base"]):
                subprocess.run(["git", *args], cwd=root, check=True)
            result = subprocess.run(
                [sys.executable, str(HOOKS / "guard.py"), "pre-edit", "Program.cs"],
                cwd=tests, env=dict(os.environ, GOVERNED_AGENT_OVERRIDE_REASON=""),
                capture_output=True)
            self.assertEqual(result.returncode, 2, result.stderr)
            self.assertIn(b"PROTEGIDO", result.stderr)

    def test_contradictory_report_is_rejected(self):
        with self.assertRaises(ValueError):
            validate_report("FAIL broken\nPASS good\n1/1 passaram")
