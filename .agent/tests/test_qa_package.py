"""BL-019: the QA candidate is traceable, complete and free of private files."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
import qa_package

COMMIT = "0123456789abcdef0123456789abcdef01234567"
SAMPLE = b"IN;PU0,0;PD400,0;PU;"


class Fixture(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.tmp = Path(directory.name)
        self.pack = self.tmp / "pack"
        self.root = self.tmp / "BordadoLab-QA"
        self.app = self.root / "app"
        self.write(self.pack / "runtimes/win-x64/native/coreclr.dll", b"runtime")
        self.write(self.app / "coreclr.dll", b"runtime")
        for name in ("BordadoLab.exe", "BordadoLab.deps.json", "BordadoLab.runtimeconfig.json", "Core.dll"):
            self.write(self.app / name, b"own " + name.encode())
        self.write(self.app / "BordadoLab.dll", b"MZ" + ("1.0.0+" + COMMIT).encode("utf-16-le"))
        self.write(self.app / "samples/example.plt", SAMPLE)

    @staticmethod
    def write(path, data):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)

    def check(self):
        qa_package.check_contents(self.app, [self.pack], SAMPLE, COMMIT, self.tmp / "source")


class ContentTests(Fixture):
    def test_expected_files_are_accepted(self):
        self.check()

    def test_anything_outside_the_allowlist_is_refused(self):
        for name in ("FRUTAS.dxf", "samples/FRUTAS.plt", "arte.dst", "arte.DHE", "cliente.cdr",
                     "BordadoLab.pdb", "TEST-RESULTS.txt", "simulacao.csv", "outra.dll"):
            with self.subTest(name=name):
                extra = self.app / name
                self.write(extra, b"private")
                with self.assertRaisesRegex(ValueError, Path(name).name):
                    self.check()
                extra.unlink()

    def test_changed_runtime_or_sample_is_refused(self):
        for name in ("coreclr.dll", "samples/example.plt"):
            with self.subTest(name=name):
                original = (self.app / name).read_bytes()
                self.write(self.app / name, b"changed")
                with self.assertRaisesRegex(ValueError, Path(name).name):
                    self.check()
                self.write(self.app / name, original)

    def test_missing_file_is_refused(self):
        (self.app / "Core.dll").unlink()
        with self.assertRaisesRegex(ValueError, "Core.dll"):
            self.check()

    def test_binary_from_another_commit_is_refused(self):
        self.write(self.app / "BordadoLab.dll", ("1.0.0+" + "f" * 40).encode("utf-16-le"))
        with self.assertRaisesRegex(ValueError, "commit"):
            self.check()

    def test_build_path_in_binary_is_refused(self):
        for encoding in ("utf-8", "utf-16-le"):
            with self.subTest(encoding=encoding):
                self.write(self.app / "Core.dll", b"x" + str(self.tmp / "source").encode(encoding))
                with self.assertRaisesRegex(ValueError, "caminho"):
                    self.check()


class OutputTests(unittest.TestCase):
    def test_existing_output_folder_is_refused_and_kept(self):
        with tempfile.TemporaryDirectory() as directory:
            old = Path(directory) / "antigo.zip"
            old.write_bytes(b"old")
            with self.assertRaisesRegex(ValueError, "não exista"):
                qa_package.build(ROOT, "HEAD", Path(directory))
            self.assertEqual([p.name for p in Path(directory).iterdir()], ["antigo.zip"])


class SnapshotTests(unittest.TestCase):
    def test_only_committed_files_enter_the_build(self):
        with tempfile.TemporaryDirectory() as directory:
            repo, target = Path(directory) / "repo", Path(directory) / "source"
            repo.mkdir()
            def git(*args):
                return subprocess.run(["git", "-c", "user.name=QA", "-c", "user.email=qa@example.invalid", *args],
                                      cwd=repo, check=True, capture_output=True, text=True).stdout.strip()
            git("init", "-q")
            (repo / ".gitignore").write_text("samples/*\n!samples/example.plt\n")
            (repo / "samples").mkdir()
            (repo / "samples/example.plt").write_bytes(b"IN;\nPU;\n")
            git("add", "."); git("commit", "-qm", "base")
            (repo / "samples/FRUTAS.dxf").write_text("private")
            (repo / "samples/example.plt").write_bytes(b"edited")
            (repo / "untracked.cs").write_text("x")
            commit, moment = qa_package.snapshot(repo, "HEAD", target)
            self.assertEqual(commit, git("rev-parse", "HEAD"))
            self.assertEqual(moment, int(git("log", "-1", "--format=%ct")))
            self.assertEqual({p.relative_to(target).as_posix() for p in target.rglob("*") if p.is_file()},
                             {".gitignore", "samples/example.plt"})
            self.assertEqual((target / "samples/example.plt").read_bytes(), b"IN;\nPU;\n")


class PackageTests(Fixture):
    def setUp(self):
        super().setUp()
        shutil.copy(ROOT / "tools/verify_package.ps1", self.root)
        qa_package.write_manifest(self.root, {"commit": COMMIT})

    def test_manifest_lists_every_other_file(self):
        manifest = json.loads((self.root / "MANIFESTO.json").read_text(encoding="ascii"))
        self.assertEqual(manifest["commit"], COMMIT)
        listed = {f["path"]: f["sha256"] for f in manifest["files"]}
        actual = {p.relative_to(self.root).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
                  for p in self.root.rglob("*") if p.is_file() and p.name != "MANIFESTO.json"}
        self.assertEqual(listed, actual)
        self.assertNotIn(str(self.tmp), json.dumps(manifest))

    def test_zip_is_repeatable_and_never_overwrites(self):
        first, second = self.tmp / "a.zip", self.tmp / "b.zip"
        qa_package.write_zip(self.root, first, 1_700_000_000)
        for path in self.root.rglob("*"):
            path.touch()
        qa_package.write_zip(self.root, second, 1_700_000_000)
        self.assertEqual(first.read_bytes(), second.read_bytes())
        with zipfile.ZipFile(first) as archive:
            self.assertIn("BordadoLab-QA/app/BordadoLab.exe", archive.namelist())
        with self.assertRaises(FileExistsError):
            qa_package.write_zip(self.root, first, 1_700_000_000)
        self.assertEqual(first.read_bytes(), second.read_bytes())

    @unittest.skipUnless(shutil.which("pwsh"), "PowerShell ausente")
    def test_extracted_package_is_verified_by_powershell(self):
        def verify():
            return subprocess.run(["pwsh", "-NoProfile", "-File", str(self.root / "verify_package.ps1")],
                                  capture_output=True, text=True)
        result = verify()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertIn(COMMIT, result.stdout)

        core, original = self.app / "Core.dll", (self.app / "Core.dll").read_bytes()
        manifest = self.root / "MANIFESTO.json"
        listing = manifest.read_text(encoding="ascii")
        def changed(): core.write_bytes(original + b"!")
        def missing(): core.unlink()
        def extra(): (self.app / "extra.dll").write_bytes(b"x")
        def hidden(): (self.app / ".extra").write_bytes(b"x")
        def empty(): manifest.write_text('{"commit":"%s","files":[]}' % COMMIT)
        def outside(): manifest.write_text(listing.replace("app/Core.dll", "../Core.dll"))
        for tamper, expected in ((changed, "Core.dll"), (missing, "Core.dll"), (extra, "extra.dll"),
                                 (hidden, ".extra"), (empty, "manifest"), (outside, "Core.dll")):
            with self.subTest(tamper=tamper.__name__):
                tamper()
                result = verify()
                self.assertNotEqual(result.returncode, 0, result.stdout)
                self.assertIn(expected, result.stdout + result.stderr)
                core.write_bytes(original)
                manifest.write_text(listing)
                for name in ("extra.dll", ".extra"):
                    (self.app / name).unlink(missing_ok=True)


class ContractTests(unittest.TestCase):
    def test_ci_checks_the_extracted_package_without_publishing(self):
        ci = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        steps = ["tools/qa_package.py", "Expand-Archive", "verify_package.ps1", "verify_windows.ps1 -PackagePath"]
        start = ci.index(steps[0])
        positions = [ci.index(step, start) for step in steps]
        self.assertEqual(positions, sorted(positions))
        for forbidden in ("upload-artifact", "gh release", "contents: write"):
            self.assertNotIn(forbidden, ci)

    def test_scripts_are_ascii_for_windows_powershell(self):
        for name in ("verify_package.ps1", "verify_windows.ps1"):
            (ROOT / "tools" / name).read_bytes().decode("ascii")


if __name__ == "__main__":
    unittest.main()
