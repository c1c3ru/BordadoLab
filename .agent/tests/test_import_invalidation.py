"""Static characterization of the existing fail-closed import entry point."""
from pathlib import Path
import unittest

class ImportInvalidationTests(unittest.TestCase):
    def test_previous_art_and_exports_are_cleared_before_read(self):
        source = (Path(__file__).resolve().parents[2] / "Desktop/Program.cs").read_text(encoding="utf-8")
        load = source.split("private async Task LoadDrawing(",1)[1].split("private async Task Generate(",1)[0]
        before_read = load.split("await Task.Run",1)[0]
        for token in ("ClearPlan();", "drawing=null", "preview.Drawing=null", "BeginWork()"):
            self.assertIn(token,before_read)
        self.assertIn('fileName.Text="Nenhum desenho carregado"',load)
        begin = source.split('private CancellationToken BeginWork()',1)[1].split('private void CancelWork()',1)[0]
        self.assertIn('SetBusy(true)',begin)
        self.assertIn('ReadDrawing(path,token)',load)
        self.assertIn('token.ThrowIfCancellationRequested();',load)
        reset = source.split("private void ClearPlan()",1)[1].split("private ",1)[0]
        for token in ("plan=null","export.Enabled=false","exportDst.Enabled=false","exportDecorations.Enabled=false"):
            self.assertIn(token,reset)
