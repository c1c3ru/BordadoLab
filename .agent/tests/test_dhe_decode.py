"""Regras de leitura DHE do recorte 3 da BL-005, somente com bytes sintéticos."""
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

TOOL = Path(__file__).resolve().parents[2] / "tools" / "decode_dhe.py"
spec = importlib.util.spec_from_file_location("decode_dhe", TOOL)
dhe = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dhe)

# Escritos à mão a partir das regras documentadas, sem usar o próprio leitor.
SAMPLE = bytes.fromhex("6e2a1e" "c83216" "76301d" "ae055a")
MOVES = [(-3, 10), (11, -2), (-9, -9), (30, 70)]


class DheDecodeTests(unittest.TestCase):
    def test_known_records(self):
        self.assertEqual(dhe.decode(SAMPLE), MOVES)
        self.assertEqual(dhe.points(MOVES)[-1], (29, 69))

    def test_magnitude_wraps_in_six_bits_and_keeps_bit_six(self):
        self.assertEqual(dhe.magnitude(0x27, 0x27), 0)
        self.assertEqual(dhe.magnitude(0x3C, 0x27), 21)
        self.assertEqual(dhe.magnitude(0x00, 0x27), 25)
        self.assertEqual(dhe.magnitude(0x05, 0x27), 30)
        self.assertEqual(dhe.magnitude(0x66, 0x14), 82)
        with self.assertRaises(ValueError):
            dhe.magnitude(0x80, 0x14)

    def test_swap_exchanges_the_bases(self):
        swapped = SAMPLE[:6] + bytes.fromhex("761d30" "ae326d")
        self.assertEqual(dhe.decode(swapped, [2]), MOVES)
        self.assertNotEqual(dhe.decode(swapped), MOVES)
        for swaps in ([0], [4], [2, 2], [3, 1]):
            with self.assertRaises(ValueError):
                dhe.decode(SAMPLE, swaps)

    def test_broken_sequences_are_refused(self):
        cases = {
            "variante trocada": SAMPLE.replace(b"\xc8", b"\xdd"),
            "código desconhecido": b"\xf5\x14\x27",
            "grupo incompleto": SAMPLE[:-1],
            "vazio": b"",
            "bit 7": b"\x6e\x80\x14",
        }
        for name, data in cases.items():
            with self.subTest(name), self.assertRaises(ValueError):
                dhe.decode(data)

    def test_command_line_reads_only_and_never_overwrites(self):
        with tempfile.TemporaryDirectory() as folder:
            source, picture = Path(folder, "s.dhe"), Path(folder, "s.svg")
            source.write_bytes(b"\0" * 5 + SAMPLE + b"\xf5")
            command = [sys.executable, "-B", str(TOOL), str(source), "--start", "5", "--end", "17", "--svg", str(picture)]
            first = subprocess.run(command, capture_output=True, text=True)
            self.assertEqual(first.returncode, 0, first.stderr)
            self.assertEqual(json.loads(first.stdout)["registros"], 4)
            self.assertEqual(source.read_bytes(), b"\0" * 5 + SAMPLE + b"\xf5")
            before = picture.read_bytes()
            self.assertEqual(subprocess.run(command, capture_output=True).returncode, 2)
            self.assertEqual(picture.read_bytes(), before)
            outside = subprocess.run(command[:-3] + ["99"], capture_output=True)
            self.assertEqual(outside.returncode, 2)


if __name__ == "__main__":
    unittest.main()
