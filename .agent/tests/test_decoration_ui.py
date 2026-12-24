from pathlib import Path
import unittest


class DecorationUiTests(unittest.TestCase):
    def test_separate_export_and_invalidation(self):
        source = (Path(__file__).resolve().parents[2] / "Desktop/Program.cs").read_text(encoding="utf-8")
        for binding in ("Controls.Add(exportDecorations)", "exportDecorations.Click+=",
                        "reserve.CheckedChanged+=", "plan?.CanExportDecorations==true",
                        "plan?.CanExportDst==true", "DstExport.EncodeDecorations("):
            self.assertIn(binding, source, binding)
        reset = source.split("private void ClearPlan()", 1)[1].split("private ", 1)[0]
        self.assertIn("exportDecorations.Enabled=false", reset)
