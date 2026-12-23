"""Draws the letters for machine displays (game/Art/Effects/Letters.svg) and prints their widths.

Run it only to change the font: python tools/letters.py LiberationSans-Bold.ttf
Liberation Sans is under the SIL Open Font License.
"""
import sys
from pathlib import Path
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont

font = TTFont(sys.argv[1])
glyphs, names, em = font.getGlyphSet(), font.getBestCmap(), font['head'].unitsPerEm
text = ''.join(map(chr, range(33, 127))) + '×…'
W, H, scale = 48, 56, 40 / em
paths = []
for i, letter in enumerate(text):
    glyph, pen = glyphs[names[ord(letter)]], SVGPathPen(glyphs, ntos=lambda v: f'{v:.1f}'.rstrip('0').rstrip('.'))
    left = (i % 16) * W + (W - glyph.width * scale) / 2
    glyph.draw(TransformPen(pen, (scale, 0, 0, -scale, left, (i // 16) * H + 42)))
    paths.append(pen.getCommands())
out = Path(__file__).parent.parent / 'game/Art/Effects/Letters.svg'
out.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {16 * W} {6 * H}" width="{16 * W}" height="{6 * H}"><path d="{"".join(paths)}" fill="#fff"/></svg>')
print(', '.join(str(round(glyphs[names[ord(c)]].width * 100 / em)) for c in text))
