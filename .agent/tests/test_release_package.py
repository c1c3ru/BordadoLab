"""The release has one version source, matching notes and one verified publication per version."""
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import textwrap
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
    def test_main_only_and_publish_after_checks(self):
        text = (ROOT / ".github/workflows/release.yml").read_text(encoding="utf-8")
        ci = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        name = re.search(r"(?m)^name: (.+)$", ci)[1]
        self.assertIn(f"""on:
  workflow_run:
    workflows: ['{name}']
    types: [completed]
    branches: [main]
  workflow_dispatch:

""", text)
        # Um PR, um fork ou um CI com falha nunca publicam.
        for condition in ("github.ref == 'refs/heads/main'", "github.event_name == 'workflow_dispatch'",
                          "github.event.workflow_run.conclusion == 'success'",
                          "github.event.workflow_run.event == 'push'",
                          "github.event.workflow_run.head_branch == 'main'",
                          "github.event.workflow_run.head_repository.full_name == github.repository"):
            self.assertIn(condition, text[:text.index("  test:")])
        self.assertIn("needs: [version, test, build]", text)
        self.assertEqual(text.count("contents: write"), 1)
        self.assertGreater(text.index("contents: write"), text.index("  publish:"))
        self.assertLess(text.index("sha256sum --check"), text.index("gh release create"))
        self.assertIn("--prerelease", text)
        for action in re.findall(r"uses: (\S+)", text):
            self.assertRegex(action, r"@[0-9a-f]{40}$")

    def test_every_step_uses_the_commit_approved_by_ci(self):
        text = (ROOT / ".github/workflows/release.yml").read_text(encoding="utf-8")
        # Num workflow_run, github.sha é a ponta atual da main, que pode ser outro commit.
        self.assertEqual(re.findall(r".*github\.sha.*", text),
                         ["  COMMIT: ${{ github.event.workflow_run.head_sha || github.sha }}"])
        self.assertNotIn("GITHUB_SHA", text)
        self.assertEqual(text.count("uses: actions/checkout@"), 3)
        self.assertEqual(text.count("ref: ${{ env.COMMIT }}"), 3)
        self.assertIn('--target "$COMMIT"', text)

    def test_jobs_run_only_for_an_unpublished_version(self):
        text = (ROOT / ".github/workflows/release.yml").read_text(encoding="utf-8")
        for job in ("test", "build"):
            body = re.search(rf"(?ms)^  {job}:\n(.*?)(?=^  \w+:|\Z)", text)[1]
            self.assertIn("needs: version\n    if: needs.version.outputs.unpublished == 'true'\n", body)
        # Sem condição própria, publish só roda se test e build passarem.
        self.assertNotRegex(text[text.index("  publish:"):], r"(?m)^\s+if:|always\(\)")

    def decide(self, event, tags, gh_exit=0):
        """Executa o passo real do workflow com um gh falso."""
        text = (ROOT / ".github/workflows/release.yml").read_text(encoding="utf-8")
        script = textwrap.dedent(re.search(r"(?ms)id: read\n.*?run: \|\n(.*?)(?=^  \w+:)", text)[1])
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory)
            (folder / "tags").write_text("".join(f"refs/tags/{t}\n" for t in tags), encoding="utf-8")
            (folder / "gh").write_text(f"#!/bin/sh\ncat '{folder}/tags'\nexit {gh_exit}\n", encoding="utf-8")
            (folder / "gh").chmod(0o755)
            output = folder / "output"
            output.touch()
            result = subprocess.run(["bash", "-c", script], cwd=ROOT, capture_output=True, text=True, env={
                **os.environ, "PATH": f"{folder}{os.pathsep}{os.environ['PATH']}", "GITHUB_OUTPUT": str(output),
                "GITHUB_REPOSITORY": "o/r", "GITHUB_EVENT_NAME": event})
            return result.returncode, dict(l.split("=", 1) for l in output.read_text().splitlines()), result.stdout

    def test_new_version_is_published_and_a_similar_tag_does_not_block(self):
        version = release_package.read_version(ROOT)
        for event in ("workflow_run", "workflow_dispatch"):
            code, output, _ = self.decide(event, [f"v{version}0"])
            self.assertEqual((code, output), (0, {"version": version, "unpublished": "true"}))

    def test_published_version_is_skipped_after_merge_and_refused_by_hand(self):
        tag = f"v{release_package.read_version(ROOT)}"
        code, output, log = self.decide("workflow_run", [tag])
        self.assertEqual((code, output.get("unpublished")), (0, "false"))
        self.assertIn("::notice::", log)
        code, output, log = self.decide("workflow_dispatch", [tag])
        self.assertNotEqual(code, 0)
        self.assertNotIn("unpublished", output)
        self.assertIn("::error::", log)

    def test_failure_to_read_tags_never_publishes(self):
        code, output, _ = self.decide("workflow_run", [], gh_exit=1)
        self.assertNotEqual(code, 0)
        self.assertNotIn("unpublished", output)

    def test_verifier_is_ascii_for_windows_powershell(self):
        (ROOT / "tools/verify_exe.ps1").read_bytes().decode("ascii")


if __name__ == "__main__":
    unittest.main()
