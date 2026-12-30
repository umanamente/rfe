/** Text as outlines for the pictures of the Steam pages: an SVG inside <img> cannot load fonts. */
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { inflateSync } from 'node:zlib';
import opentype from 'opentype.js';

const here = dirname(fileURLToPath(import.meta.url));
export const n = value => +value.toFixed(2);

/** Turns WOFF into plain OpenType. The decompressor in opentype.js fails on some of the Chinese files. */
function unpack(woff) {
  const count = woff.readUInt16BE(12);
  let offset = 12 + 16 * count;
  const head = Buffer.alloc(offset), blocks = [];
  woff.copy(head, 0, 4, 8);
  head.writeUInt16BE(count, 4);
  for (let i = 0; i < count; i++) {
    const at = 44 + 20 * i, [start, packed, size] = [4, 8, 12].map(x => woff.readUInt32BE(at + x));
    const raw = woff.subarray(start, start + packed), data = packed < size ? inflateSync(raw) : raw;
    woff.copy(head, 12 + 16 * i, at, at + 4);
    woff.copy(head, 16 + 16 * i, at + 16, at + 20);
    head.writeUInt32BE(offset, 20 + 16 * i);
    head.writeUInt32BE(size, 24 + 16 * i);
    blocks.push(data, Buffer.alloc(-size & 3));
    offset += size + (-size & 3);
  }
  return new Uint8Array(Buffer.concat([head, ...blocks])).buffer;
}

// Fontsource splits a family by Unicode range. Each character is taken from the part that has it.
class Font {
  constructor(family, weight) {
    this.folder = join(here, 'node_modules/@fontsource', family);
    this.family = family;
    this.weight = weight;
    this.parts = Object.entries(JSON.parse(readFileSync(join(this.folder, 'unicode.json'), 'utf8'))).map(([name, ranges]) => ({
      name: name.replace(/[[\]]/g, ''),
      ranges: ranges.split(',').map(r => r.trim().slice(2).split('-').map(x => parseInt(x, 16))),
    }));
  }
  find(char) {
    const code = char.codePointAt(0);
    for (const part of this.parts) {
      if (!part.ranges.some(([from, to = from]) => code >= from && code <= to)) continue;
      if (!part.font) {
        const file = readFileSync(join(this.folder, 'files', `${this.family}-${part.name}-${this.weight}-normal.woff`));
        part.font = opentype.parse(unpack(file));
      }
      const glyph = part.font.charToGlyph(char);
      if (glyph.index) return { font: part.font, glyph };
    }
    return null;
  }
}
const loaded = new Map();
export const font = (family, weight) => {
  const key = `${family} ${weight}`;
  if (!loaded.has(key)) loaded.set(key, new Font(family, weight));
  return loaded.get(key);
};

// The first font of a style that has the character wins. "bold" is a stroke and "space" is letter spacing, both in thousandths of the size.
export const style = (fonts, bold = 0, space = 0) => ({ fonts, bold, space });
const scripts = {
  latin: { title: style([font('barlow-condensed', 800)]), body: style([font('barlow-condensed', 600)]) },
  cyrillic: { title: style([font('oswald', 700)]), body: style([font('oswald', 500)], 0, 6) },
  greek: { title: style([font('fira-sans-condensed', 800)]), body: style([font('fira-sans-condensed', 600)]) },
  thai: { title: style([font('noto-sans-thai', 800), font('barlow-condensed', 800)]), body: style([font('noto-sans-thai', 600), font('barlow-condensed', 600)]) },
  schinese: chinese('sc'),
  tchinese: chinese('tc'),
  japanese: chinese('jp-n', 'jp'),
  koreana: { heading: style([font('black-han-sans', 400)], 0, 10), title: style([font('black-han-sans', 400)]), body: style([font('do-hyeon', 400)], 12) },
};
function chinese(script, body = script) {
  const face = font(`wdxl-lubrifont-${script}`, 400);
  return { heading: style([face], 20, 30), title: style([face], 20, 14), body: style([font(`noto-sans-${body}`, 600)]) };
}
export const wide = ['schinese', 'tchinese', 'koreana', 'japanese'];
export const styles = language => scripts[language] ?? scripts[['russian', 'ukrainian', 'bulgarian'].includes(language) ? 'cyrillic' : 'latin'];

/** Outlines of a line of text at size 1000 with its left edge at 0 and the baseline at 0. */
export function outline(text, { fonts, space }) {
  let x = 0, d = '', previous = null;
  for (const char of text) {
    const found = fonts.map(f => f.find(char)).find(Boolean);
    if (!found) throw new Error(`No font has "${char}" (U+${char.codePointAt(0).toString(16)}) in "${text}"`);
    const { font: face, glyph } = found, scale = 1000 / face.unitsPerEm;
    if (previous?.font === face) x += face.getKerningValue(previous.glyph, glyph) * scale;
    d += glyph.getPath(x, 0, 1000).toPathData(0);
    x += glyph.advanceWidth * scale + space;
    previous = found;
  }
  return { d, width: x - space };
}
export function line(text, face, { x, y, size, max, fill = '#0C171C', stretch = 1 }) {
  const { d, width } = outline(text, face), fitted = Math.min(size, max / width * 1000);
  // A long line gets narrower first and loses only half of that in height.
  const tall = Math.sqrt(fitted * size) * stretch;
  const stroke = face.bold ? ` stroke="${fill}" stroke-width="${face.bold}"` : '';
  return `<path transform="translate(${n(x)} ${n(y - (size * stretch - tall) * .33)}) scale(${(fitted / 1000).toFixed(5)} ${(tall / 1000).toFixed(5)})" fill="${fill}"${stroke} d="${d}"/>`;
}
