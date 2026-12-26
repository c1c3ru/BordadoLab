"""The release has one version source, matching notes and a manual, verified publication."""
from pathlib import Path
import re
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
import release_package


class VersionTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.source = Path(directory.name)

    def version(self, value):
        (self.source / "Directory.Build.props").write_text(
            f"<Project><PropertyGroup><Version>{value}</Version></PropertyGroup></Project>", encoding="utf-8")
        return release_package.read_version(self.source)

    def notes(self, text, version="1.2.0"):
        (self.source / "CHANGELOG.md").write_text(text, encoding="utf-8")
        return release_package.release_notes(self.source, version)

    def test_semver_only(self):
        self.assertEqual(self.version("1.20.3"), "1.20.3")
        for wrong in ("", "1.2", "v1.2.3", "01.2.3", "1.2.3-beta", "1.2.3;rm"):
            with self.subTest(wrong=wrong), self.assertRaisesRegex(ValueError, "Versão inválida"):
                self.version(wrong)

    def test_notes_come_only_from_the_matching_section(self):
        self.assertEqual(self.notes("# H\n\n## 1.2.0\n\n- novo\n\n## 1.1.0\n\n- antigo\n"), "- novo\n")

    def test_missing_empty_or_duplicate_notes_are_refused(self):
        for text in ("## 1.2.01\n\n- x\n", "## 1.2.0\n\n## 1.1.0\n\n- x\n", "## 1.2.0\n- a\n## 1.2.0\n- b\n"):
            with self.subTest(text=text), self.assertRaisesRegex(ValueError, "1.2.0"):
                self.notes(text)

    def test_repository_is_ready_and_has_no_second_version(self):
        version = release_package.read_version(ROOT)
        self.assertTrue(release_package.release_notes(ROOT, version))
        for project in ROOT.glob("*/*.csproj"):
            self.assertNotRegex(project.read_text(encoding="utf-8"), r"<\w*Version>", project.name)

    def test_existing_output_folder_is_refused(self):
        with self.assertRaisesRegex(ValueError, "não exista"):
            release_package.build(ROOT, "HEAD", self.source)


class WorkflowTests(unittest.TestCase):
    def test_manual_main_only_and_publish_after_checks(self):
        text = (ROOT / ".github/workflows/release.yml").read_text(encoding="utf-8")
        self.assertRegex(text, r"(?m)^on:\n  workflow_dispatch:\s*$")
        self.assertIn("if: github.ref == 'refs/heads/main'", text)
        self.assertIn("needs: [version, test, build]", text)
        self.assertEqual(text.count("contents: write"), 1)
        self.assertGreater(text.index("contents: write"), text.index("  publish:"))
        self.assertLess(text.index("sha256sum --check"), text.index("gh release create"))
        self.assertIn("--prerelease", text)
        for action in re.findall(r"uses: (\S+)", text):
            self.assertRegex(action, r"@[0-9a-f]{40}$")

    def test_verifier_is_ascii_for_windows_powershell(self):
        (ROOT / "tools/verify_exe.ps1").read_bytes().decode("ascii")


if __name__ == "__main__":
    unittest.main()
