"""BL-018: static guards for the verified save route; not a WinForms runtime test."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]


class DstVerificationTests(unittest.TestCase):
    def test_verifier_does_not_reuse_the_writer(self):
        source = (ROOT / "Core/DstVerifier.cs").read_text(encoding="utf-8")
        self.assertIn("DstReader.Read(", source)
        self.assertNotIn("DstExport", source)

    def test_file_is_verified_before_reaching_destination(self):
        source = (ROOT / "Core/DstFile.cs").read_text(encoding="utf-8")
        self.assertLess(source.index("DstVerifier.Check("), source.index("File.Move("))

    def test_desktop_saves_dst_only_through_verified_route(self):
        source = (ROOT / "Desktop/Program.cs").read_text(encoding="utf-8")
        save = source.split("private async Task ReviewAndSaveDst(", 1)[1].split("private void Export()", 1)[0]
        self.assertEqual(save.count("DstFile.SaveNew("), 1)
        self.assertNotIn("File.Move(", source)
        # Cancelling either dialog returns before any file is created.
        for dialog in ("review.ShowDialog(this)!=DialogResult.OK", "dialog.ShowDialog(this)!=DialogResult.OK"):
            cancelled = save.index("return;", save.index(dialog))
            self.assertLess(cancelled, save.index("DstFile.SaveNew("))


if __name__ == "__main__":
    unittest.main()
