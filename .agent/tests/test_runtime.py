"""Keep the SDK, target frameworks and Windows QA build aligned."""
import json
from pathlib import Path
import unittest
from xml.etree import ElementTree


ROOT = Path(__file__).resolve().parents[2]


class RuntimeTests(unittest.TestCase):
    def test_frameworks(self):
        for project, target in (("Core", "net10.0"), ("Desktop", "net10.0-windows"), ("Tests", "net10.0")):
            with self.subTest(project=project):
                xml = ElementTree.parse(ROOT / project / (project + ".csproj"))
                self.assertEqual(xml.findtext(".//TargetFramework"), target)
                self.assertEqual(xml.findtext(".//TreatWarningsAsErrors"), "true")

    def test_sdk_and_ci(self):
        config = ROOT / "global.json"
        self.assertTrue(config.is_file(), "Falta a seleção do SDK.")
        sdk = json.loads(config.read_text(encoding="utf-8"))["sdk"]
        self.assertRegex(sdk["version"], r"^10\.0\.\d{3}$")
        self.assertEqual(sdk["rollForward"], "latestFeature")
        self.assertIs(sdk["allowPrerelease"], False)
        ci = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        self.assertIn("dotnet-version: '10.0.x'", ci)
        self.assertIn("tools/verify_windows.ps1", ci)
