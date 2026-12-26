"""Keep the real preview controls cached and their Windows measurement in CI."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]


class PreviewPaintContract(unittest.TestCase):
    def test_heavy_previews_share_the_cached_surface(self):
        for name, control in (("PreviewCanvas", "PreviewCanvas"), ("DstInspectionForm", "DstPreviewCanvas")):
            source = (ROOT / f"Desktop/{name}.cs").read_text(encoding="utf-8")
            self.assertIn(f"class {control} : CachedPreview", source)
            self.assertNotIn("void OnPaint(", source)

    def test_every_drawing_property_is_part_of_the_cache_key(self):
        source = (ROOT / "Desktop/PreviewCanvas.cs").read_text(encoding="utf-8")
        keys = "".join(line for line in source.splitlines() if "ContentKey" in line or "ScaleKey" in line)
        properties = [line.split("{get;set;}")[0].split()[-1] for line in source.splitlines() if "{get;set;}" in line]
        self.assertEqual(len(properties), 8)
        for name in properties:
            self.assertIn(name, keys)

    def test_windows_ci_measures_and_enforces_the_goals(self):
        workflow = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
        self.assertIn("dotnet run --project tools/Bl022Paint -c Release", workflow)
        source = (ROOT / "tools/Bl022Paint/Program.cs").read_text(encoding="utf-8")
        for check in ("meta de resposta não atingida", "conteúdo antigo exibido", "imagem final difere"):
            self.assertIn(check, source)


if __name__ == "__main__":
    unittest.main()
