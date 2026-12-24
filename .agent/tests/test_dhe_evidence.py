import hashlib
import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
from inspect_dhe import build_report, region_profile


class DheEvidenceTests(unittest.TestCase):
    def test_count_and_lane_cardinality(self):
        payload = bytes([11, 1, 2, 11, 3, 4, 22, 5, 6])
        profile = region_profile(payload, 0, 9, 3)
        self.assertEqual(profile["groups"], 3)
        self.assertEqual([x["distinct"] for x in profile["lanes"]], [2, 3, 3])
        self.assertEqual(profile["lanes"][0]["min"], 11)

    def test_uniform_pair_and_zero_region(self):
        payload = b"\x00" * 4 + b"\x12\x34" * 5
        self.assertEqual(region_profile(payload, 4, 14, 2)["distinct_groups"], 1)
        self.assertEqual(region_profile(payload, 0, 4, 1)["zero_count"], 4)

    def test_report_identity_and_trailer(self):
        payload = bytes([5, 0, 0, 0])
        report = build_report(payload, [(0, 4, 2)], [0])
        self.assertEqual(report["sha256"], hashlib.sha256(payload).hexdigest())
        self.assertEqual(report["trailing_zero_bytes"], 3)
        self.assertEqual(report["u32le"], [{"offset": 0, "value": 5}])
        self.assertEqual(report["size"], 4)

    def test_reject_out_of_range_or_partial_group(self):
        for region in [(-1, 2, 1), (0, 5, 1), (1, 1, 1), (0, 3, 2), (0, 4, 0)]:
            with self.subTest(region=region), self.assertRaises(ValueError):
                region_profile(b"abcd", *region)

    def test_invalid_u32_offset(self):
        with self.assertRaises(ValueError):
            build_report(b"abc", [], [0])

    def test_cli_does_not_modify_input(self):
        with tempfile.TemporaryDirectory() as folder:
            p = Path(folder) / "fixture.dhe"
            source = b"\x00\x55" * 7
            p.write_bytes(source)
            output = subprocess.check_output([
                sys.executable, "-B", str(ROOT / "tools/inspect_dhe.py"), str(p),
                "--region", "0:14:2"],
                text=True)
            self.assertEqual(json.loads(output)["regions"][0]["distinct_groups"], 1)
            self.assertEqual(p.read_bytes(), source)

if __name__ == "__main__":
    unittest.main()
