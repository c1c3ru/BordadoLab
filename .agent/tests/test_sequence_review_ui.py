"""Structural guard: sequence report is shown in the shared pre-save review."""
from pathlib import Path
import unittest

class SequenceReviewUiTests(unittest.TestCase):
    def test_sequence_is_reviewed_before_destination(self):
        root=Path(__file__).resolve().parents[2]
        source=(root/"Desktop/Program.cs").read_text(encoding="utf-8")
        review=source.split("private async Task ReviewAndSaveDst(",1)[1]
        self.assertLess(review.index("DstSequenceReview.Analyze(decoded.Document,source,token)"),
                        review.index("new HoopDialog"))
        self.assertLess(review.index("review.ShowDialog(this)"),review.index("new SaveFileDialog"))
        dialog=(root/"Desktop/HoopDialog.cs").read_text(encoding="utf-8")
        self.assertIn("SequenceDialog.Summary(sequence)",dialog)
        self.assertIn("new SequenceDialog(sequence)",dialog)
