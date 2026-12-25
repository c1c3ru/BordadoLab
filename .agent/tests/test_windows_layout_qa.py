"""Require keyboard and layout checks to really run at every supported display scale."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]


class WindowsLayoutQaContract(unittest.TestCase):
    def test_ci_runs_layout_at_each_scale(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        self.assertIn("--layout --scale", workflow)
        scales = re.findall(r"@\(\d+, \d+, (\d+)\)", workflow)
        self.assertEqual(["100", "125", "150"], scales)

    def test_display_script_refuses_workstations(self):
        script = (ROOT / ".github/scripts/set-ci-display.ps1").read_text(encoding="utf-8")
        guard = script.index("$env:GITHUB_ACTIONS -ne 'true'")
        self.assertLess(guard, script.index("Add-Type"))

    def test_every_window_uses_the_scaled_base(self):
        for path in (ROOT / "Desktop").glob("*.cs"):
            source = path.read_text(encoding="utf-8")
            if path.name != "AppWindow.cs":
                self.assertNotRegex(source, r":\s*Form\b|new Form\b", path.name)


if __name__ == "__main__":
    unittest.main()
