"""Exercise public guard commands using disposable Git repositories."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

GUARD = Path(__file__).resolve().parents[1] / "hooks" / "guard.py"


class GuardTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.git("init", "-q", "-b", "main")
        self.git("config", "user.name", "Test")
        self.git("config", "user.email", "test@example.invalid")
        self.path = self.root / "Tests" / "with spaces.cs"
        self.path.parent.mkdir()
        self.path.write_text("baseline")
        (self.root / "test.ps1").write_text("runner")
        self.commit("baseline")
        self.git("switch", "-qc", "topic")

    def git(self, *args):
        return subprocess.check_output(["git", *args], cwd=self.root, text=True).strip()

    def commit(self, message):
        self.git("add", ".")
        self.git("commit", "-qm", message)

    def check_guard(self, expected, *args, reason=""):
        result = subprocess.run(
            [sys.executable, str(GUARD), *args], cwd=self.root,
            env=dict(os.environ, GOVERNED_AGENT_OVERRIDE_REASON=reason),
            text=True, capture_output=True)
        self.assertEqual(result.returncode, expected, result.stdout + result.stderr)
        return result.stderr

    def integrity(self, expected):
        return self.check_guard(expected, "integrity", "main", "HEAD")

    def test_existing_and_runner_blocked(self):
        for path in (self.path, "test.ps1", "Tests/../Tests/with spaces.cs"):
            self.assertIn("PROTEGIDO", self.check_guard(2, "pre-edit", path))

    def test_new_test_and_production_allowed(self):
        self.check_guard(0, "pre-edit", "Tests/new.cs")
        self.check_guard(0, "pre-edit", "Core/Model.cs")
        (self.path.parent / "new.cs").write_text("new test")
        self.commit("add regression")
        self.integrity(0)

    def test_reason_logged(self):
        self.check_guard(2, "pre-edit", self.path, reason="short")
        reason = "Revisar contrato do importador"
        self.check_guard(0, "pre-edit", self.path, reason=reason)
        log = self.root / ".git/governed-agent/overrides.jsonl"
        self.assertTrue(log.exists())
        self.assertEqual(json.loads(log.read_text(encoding="utf-8"))["reason"], reason)

    def test_mixed_diff_needs_reason(self):
        self.path.write_text("changed")
        (self.root / "Model.cs").write_text("model")
        self.commit("mixed")
        self.assertIn("Test-Change", self.integrity(1))

    def test_deletion(self):
        self.path.unlink()
        self.commit("delete")
        self.integrity(1)

    def test_rename_outside_tests(self):
        self.path.rename(self.root / "other.cs")
        self.commit("rename")
        self.integrity(1)

    def test_malformed_trailer(self):
        self.path.write_text("changed")
        self.commit("subject\nTest-Only: long enough but not a Git trailer")
        self.integrity(1)

    def test_short_trailer(self):
        self.path.write_text("changed")
        self.commit("subject\n\nTest-Only: small")
        self.integrity(1)

    def test_test_only_and_last_commit(self):
        self.path.write_text("changed")
        self.commit("fix\n\nTest-Only: Correct regression scenario")
        self.integrity(0)
        self.git("commit", "--allow-empty", "-qm", "follow-up")
        self.integrity(1)

    def test_mixed_valid(self):
        self.path.write_text("changed")
        (self.root / "App.cs").write_text("code")
        self.commit("fix\n\nTest-Change: Update approved input format")
        self.integrity(0)

    def test_upstream_change_not_attributed_to_topic(self):
        self.git("switch", "-q", "main")
        self.path.write_text("upstream")
        self.commit("upstream")
        self.git("switch", "-q", "topic")
        (self.root / "Model.cs").write_text("model")
        self.commit("model")
        self.integrity(0)

    def test_missing_base_fails(self):
        self.check_guard(1, "integrity", "missing-base", "HEAD")


if __name__ == "__main__":
    unittest.main()
