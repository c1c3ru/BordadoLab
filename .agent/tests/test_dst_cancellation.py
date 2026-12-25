"""Structural contract for cooperative worker and staged DST verification."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]

class DstCancellationUiTests(unittest.TestCase):
    def test_all_dst_workers_propagate_token(self):
        source = (ROOT / "Desktop/Program.cs").read_text(encoding="utf-8")
        for expected in ("DstReader.Read(stream,token)", "DstExport.Encode(runs,token)",
                         "DstExport.EncodeDecorations(current,s,b,token)",
                         "HoopCheck.Read(data,token)", "DstSequenceReview.Analyze(decoded.Document,source,token)",
                         "await Task.Run(()=>DstFile.SaveNew("):
            self.assertIn(expected,source)
        staged=(ROOT/"Core/DstFile.cs").read_text(encoding="utf-8")
        self.assertLess(staged.index("DstVerifier.Check("),staged.index("File.Move("))
        self.assertIn("cancellationToken.ThrowIfCancellationRequested();",staged)
