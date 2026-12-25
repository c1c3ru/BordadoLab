"""Only an explicitly requested main QA candidate can become a download."""
import hashlib
import json
from pathlib import Path
import warnings
import sys
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))

COMMIT = "0123456789abcdef0123456789abcdef01234567"


class DeliveryTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.folder = Path(directory.name)
        self.name = f"BordadoLab-QA-{COMMIT[:12]}-win-x64.zip"
        self.package = self.folder / self.name
        self.sidecar = self.folder / (self.name + ".sha256")
        self.write_package(COMMIT)

    def write_package(self, commit, status="experimental-qa", target="win-x64"):
        with zipfile.ZipFile(self.package, "w") as archive:
            archive.writestr(f"BordadoLab-QA-{COMMIT[:12]}/MANIFESTO.json",
                             json.dumps(dict(commit=commit, status=status, target=target)))
        self.sidecar.write_text(hashlib.sha256(self.package.read_bytes()).hexdigest()
                                + "  " + self.name + "\n", encoding="ascii")

    def check(self):
        from qa_delivery import verify_delivery
        return verify_delivery(self.folder, COMMIT)

    def test_valid_pair(self):
        self.assertEqual(self.check(), hashlib.sha256(self.package.read_bytes()).hexdigest())

    def test_missing_sidecar(self):
        self.sidecar.unlink()
        with self.assertRaises(ValueError):
            self.check()

    def test_extra_file_is_refused(self):
        (self.folder / "cliente.dst").write_bytes(b"synthetic")
        with self.assertRaises(ValueError):
            self.check()

    def test_wrong_digest_or_name(self):
        for wrong in ("0"*64+"  "+self.name, hashlib.sha256(self.package.read_bytes()).hexdigest()+"  old.zip"):
            with self.subTest(wrong=wrong):
                self.sidecar.write_text(wrong+"\n", encoding="ascii")
                with self.assertRaises(ValueError):
                    self.check()

    def test_missing_or_duplicate_manifest_is_refused(self):
        for entries in (0, 2):
            with self.subTest(entries=entries):
                with warnings.catch_warnings():
                    warnings.simplefilter("ignore", UserWarning)
                    with zipfile.ZipFile(self.package, "w") as archive:
                        for _ in range(entries):
                            archive.writestr(f"BordadoLab-QA-{COMMIT[:12]}/MANIFESTO.json",
                                             json.dumps(dict(commit=COMMIT, status="experimental-qa", target="win-x64")))
                self.sidecar.write_text(hashlib.sha256(self.package.read_bytes()).hexdigest()
                                        + "  " + self.name + "\n", encoding="ascii")
                with self.assertRaises(ValueError):
                    self.check()

    def test_symlink_is_refused(self):
        with tempfile.TemporaryDirectory() as outside:
            source = Path(outside) / self.package.name
            self.package.rename(source)
            try:
                self.package.symlink_to(source)
            except OSError:
                self.skipTest("links simbólicos indisponíveis")
            with self.assertRaises(ValueError):
                self.check()

    def test_manifest_wrong_commit_status_or_target(self):
        for commit, status, target in (("f"*40, "experimental-qa", "win-x64"),
                (COMMIT, "release", "win-x64"), (COMMIT, "experimental-qa", "win-arm64")):
            with self.subTest(commit=commit, status=status, target=target):
                self.write_package(commit, status, target)
                with self.assertRaises(ValueError):
                    self.check()


class DispatchContract(unittest.TestCase):
    def test_only_manual_main_delivery_after_verification(self):
        workflow = ROOT / ".github/workflows/qa-candidate.yml"
        self.assertTrue(workflow.is_file(), "Missing explicit QA delivery workflow")
        ci = workflow.read_text(encoding="utf-8")
        self.assertRegex(ci, r"(?m)^on:\n  workflow_dispatch:\s*$")
        self.assertIn("if: github.ref == 'refs/heads/main'", ci)
        self.assertIn("contents: read", ci)
        self.assertNotIn("contents: write", ci)
        self.assertNotIn("gh release", ci)
        steps = ("dotnet run --project UiTests", "dotnet run --project tools/Bl022Paint",
                 "tools/qa_package.py", "Expand-Archive", "verify_package.ps1",
                 "verify_windows.ps1 -PackagePath", "tools/qa_delivery.py", "actions/upload-artifact@")
        positions = [ci.index(step) for step in steps]
        self.assertEqual(positions, sorted(positions))
        self.assertRegex(ci, r"actions/upload-artifact@[0-9a-f]{40}\b")
        self.assertIn("if-no-files-found: error", ci)
        self.assertIn("retention-days: 14", ci)
        self.assertIn("qa-package/BordadoLab-QA-*-win-x64.zip.sha256", ci)
        self.assertIn("qa-package/BordadoLab-QA-*-win-x64.zip\n", ci)
