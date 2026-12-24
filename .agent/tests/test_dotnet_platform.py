"""Keep build targets and CI on the same supported .NET platform."""
import json
from pathlib import Path
import unittest
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[2]

class DotnetPlatformTests(unittest.TestCase):
    def test_targets_and_ci_use_dotnet10_lts(self):
        for project, target in (("Core/Core.csproj", "net10.0"),
                                ("Desktop/Desktop.csproj", "net10.0-windows"),
                                ("Tests/Tests.csproj", "net10.0")):
            with self.subTest(project=project):
                self.assertEqual(ElementTree.parse(ROOT / project).findtext(".//TargetFramework"), target)
        self.assertIn("dotnet-version: '10.0.x'", (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8"))

    def test_sdk_selection_stays_on_stable_dotnet10(self):
        config = ROOT / "global.json"
        self.assertTrue(config.is_file(), "SDK selection must be explicit")
        sdk = json.loads(config.read_text(encoding="utf-8"))["sdk"]
        self.assertTrue(sdk["version"].startswith("10.0."))
        self.assertEqual(sdk["rollForward"], "latestFeature")
        self.assertFalse(sdk["allowPrerelease"])
