"""Static guard for the declared-only decoration mapping dialog."""

from pathlib import Path
import unittest


class DecorationProfileUiTests(unittest.TestCase):
    def test_no_defaults_and_evidence_is_not_operator_confirmation(self):
        source = (Path(__file__).resolve().parents[2] / "Desktop/DecorationDialog.cs").read_text(encoding="utf-8")
        for token in (
            'Identification("Equipamento")',
            'Identification("Firmware")',
            'Identification("Modelo/configuração do dosador")',
            "profile.Compare(null)",
            "profile.SharedLetters",
            "MessageBoxDefaultButton.Button2",
            'Text = "Gerar para inspeção…"',
        ):
            self.assertIn(token, source)
        # Nada nasce marcado: só o operador liga uma saída ou um lado.
        self.assertNotRegex(source, r"\bChecked\s*=\s*true|CheckState")
        self.assertNotIn("new DecorationEvidence(", source)
