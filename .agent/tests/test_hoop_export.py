"""Keep both DST outputs behind the same operator review."""
from pathlib import Path
import unittest


class HoopExportTests(unittest.TestCase):
    def test_review_precedes_destination_and_write(self):
        source = (Path(__file__).resolve().parents[2] / "Desktop/Program.cs").read_text(encoding="utf-8")
        self.assertEqual(source.count("await ReviewAndSaveDst("), 2)
        review = source.split("private async Task ReviewAndSaveDst(", 1)[1]
        check = review.index("HoopCheck.Read(data,token)")
        prompt = review.index("review.ShowDialog(this)!=DialogResult.OK")
        save = review.index("new SaveFileDialog")
        self.assertLess(check, prompt)
        self.assertLess(prompt, save)
        self.assertLess(save, review.index("output.Write(data)"))
