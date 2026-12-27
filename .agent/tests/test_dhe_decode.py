"""Regras de leitura DHE dos recortes 3 e 4 da BL-005, somente com bytes sintéticos."""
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
SAMPLE = bytes.fromhex("6e2a1e" "c83216" "76301d" "ae0500")
MOVES = [(-3, 10), (11, -2), (-9, -9), (27, 41)]
# Outra tabela, bases 10 e 50: registro zero, passo, lantejoula, passo, miçanga, marca sem peça e zero.
DECORATED = bytes.fromhex("a10a32" "a20c00" "e11034" "a30a36" "e21433" "e10a32" "a10a32")
TABLE = {0xA1: (1, 1), 0xA2: (1, -1), 0xA3: (-1, 1)}


class DheDecodeTests(unittest.TestCase):
    def test_known_records(self):
        self.assertEqual(dhe.decode(SAMPLE), MOVES)
        self.assertEqual(dhe.points(MOVES)[-1], (26, 40))

    def test_magnitude_wraps_at_61_and_refuses_long_values(self):
        self.assertEqual(dhe.magnitude(0x27, 0x27), 0)
        self.assertEqual(dhe.magnitude(0x3C, 0x27), 21)
        self.assertEqual(dhe.magnitude(0x00, 0x27), 22)
        self.assertEqual(dhe.magnitude(0x05, 0x27), 27)
        # As 61 medidas curtas são distintas para qualquer base.
        for key in (0, 13, 39, 60):
            self.assertEqual({dhe.magnitude(value, key) for value in range(61)}, set(range(61)))
        for value in (61, 0x66, 0x80, 0xFF):
            with self.assertRaises(ValueError):
                dhe.magnitude(value, 0x14)

    def test_long_values_need_a_measured_length(self):
        data = SAMPLE[:9] + bytes.fromhex("ae055a")
        with self.assertRaisesRegex(ValueError, "registro 3"):
            dhe.decode(data)
        self.assertEqual(dhe.decode(data, longs={3: (27, 65)}), MOVES[:3] + [(27, 65)])
        for longs in ({0: (3, 10)}, {4: (1, 1)}, {3: (-1, 65)}):
            with self.subTest(longs), self.assertRaises(ValueError):
                dhe.decode(data, longs=longs)

    def test_pieces_and_codes_of_another_file(self):
        moves, pieces = dhe.read(DECORATED, bases=(10, 50), codes=TABLE, marks=(0xE1, 0xE2))
        self.assertEqual(moves, [(0, 0), (2, -11), (0, 0), (0, 4), (0, 0), (0, 0), (0, 0)])
        self.assertEqual(pieces, [(2, "lantejoula"), (4, "miçanga")])
        with self.assertRaisesRegex(ValueError, "registro 1"):
            dhe.read(DECORATED[:3] + b"\xe1\x11\x34", bases=(10, 50), codes=TABLE, marks=(0xE1,))

    def test_bases_come_from_the_first_record_and_the_end_of_the_file(self):
        end = b"\0" * 8
        self.assertEqual(dhe.find_bases(b"\xa1\x0a\x32", b"..\x0a\x32" + end), (10, 50))
        self.assertEqual(dhe.find_bases(b"\xa1\x0a\x32", b"..\x32\x0a" + end), (10, 50))
        for first, whole in ((b"\xa1\x0a\x31", b"..\x0a\x32" + end), (b"\xa1\x0a\x32", b"..\x0a\x32")):
            with self.subTest(first), self.assertRaises(ValueError):
                dhe.find_bases(first, whole)

    def test_swap_exchanges_the_bases(self):
        swapped = SAMPLE[:6] + bytes.fromhex("761d30" "ae2f13")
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
            "valor longo": b"\x6e\x80\x14",
        }
        for name, data in cases.items():
            with self.subTest(name), self.assertRaises(ValueError):
                dhe.decode(data)

    def test_command_line_reads_only_and_never_overwrites(self):
        with tempfile.TemporaryDirectory() as folder:
            source, picture = Path(folder, "s.dhe"), Path(folder, "s.svg")
            content = b"\1" * 5 + DECORATED + b"\x0a\x32" + b"\0" * 8
            source.write_bytes(content)
            command = [sys.executable, "-B", str(TOOL), str(source), "--codes", "++=a1", "--codes", "+-=a2", "--codes=-+=a3", "--marks", "e1,e2",
                       "--svg", str(picture), "--start", "5", "--end", "26"]
            first = subprocess.run(command, capture_output=True, text=True)
            self.assertEqual(first.returncode, 0, first.stderr)
            report = json.loads(first.stdout)
            self.assertEqual((report["registros"], report["lantejoulas"], report["miçangas"]), (7, 1, 1))
            self.assertEqual(source.read_bytes(), content)
            before = picture.read_bytes()
            self.assertEqual(subprocess.run(command, capture_output=True).returncode, 2)
            self.assertEqual(picture.read_bytes(), before)
            outside = subprocess.run(command[:-1] + ["99"], capture_output=True)
            self.assertEqual(outside.returncode, 2)


if __name__ == "__main__":
    unittest.main()
