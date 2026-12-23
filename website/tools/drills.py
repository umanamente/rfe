"""Renders the drill artwork of the mod larger than the game needs, so that a close view stays sharp.

It uses the mod's own exporter and vector sources. The shaders place every part by its share of the
picture, so a larger picture needs no other change.  Usage: drills.py <mod> <output folder>
"""
import importlib.util
import sys
from pathlib import Path

mod, output = Path(sys.argv[1]).resolve(), Path(sys.argv[2])
spec = importlib.util.spec_from_file_location("drill_export", mod / "Modules/Mining/Drills/Graphics/Art/Scripts/export.py")
export = importlib.util.module_from_spec(spec)
sys.dont_write_bytecode = True
spec.loader.exec_module(export)

plain, zoom = export.svg_to_bytes, 1
export.svg_to_bytes = lambda **options: plain(**options, zoom=zoom)
for name, (path, *layout) in export.MODELS.items():
    body = (export.ROOT / f"{name}.svg").read_text(encoding="utf-8-sig")
    parts = {path: (2, lambda: export.svg_to_bytes(svg_string=body, skip_system_fonts=True)),
             f"Drills/{name}Lights": (4, lambda: export.lights(name, *layout))}
    if name in export.TOOLS:
        parts[f"Drills/{name}Tool"] = (2, lambda: export.tool_strip(name, export.ET.fromstring(body)))
    for target, (zoom, draw) in parts.items():
        file = output / f"Industry/{target}.png"
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_bytes(draw())
