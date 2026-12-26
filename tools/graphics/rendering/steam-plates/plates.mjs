/**
 * Draws the plates of the Steam Workshop description in every language of the mod.
 *
 *   npm ci && npm run build              all languages
 *   npm run build -- russian german      selected languages
 *
 * Texts come from publications/steam-workshop/plates/texts.json. The files go to website/public/s/<code>/,
 * so their addresses stay the same after every build. Text becomes outlines: an SVG inside <img> cannot load fonts.
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { inflateSync } from 'node:zlib';
import opentype from 'opentype.js';
import sharp from 'sharp';

const here = dirname(fileURLToPath(import.meta.url)), root = resolve(here, '../../../..');
const texts = JSON.parse(readFileSync(join(root, 'publications/steam-workshop/plates/texts.json'), 'utf8'));
const lettering = JSON.parse(readFileSync(join(here, 'lettering.json'), 'utf8'));
const output = join(root, 'website/public/s');

// Steam limits a description to 8000 bytes, and every link counts. That is why the folders have short names.
const folders = JSON.parse(readFileSync(join(root, 'publications/steam-workshop/languages.json'), 'utf8'));

const color = { ink: '#101B20', dark: '#0C171C', panel: '#1D2D35', amber: '#FFBD38', light: '#FFE58D', rust: '#BC7021', white: '#F4F7F7', steel: '#8FA5AB', mint: '#36D6C3', green: '#7BD84A', red: '#E5484D' };
const n = value => +value.toFixed(2);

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
const font = (family, weight) => {
  const key = `${family} ${weight}`;
  if (!loaded.has(key)) loaded.set(key, new Font(family, weight));
  return loaded.get(key);
};

// The first font of a style that has the character wins. "bold" is a stroke and "space" is letter spacing, both in thousandths of the size.
const style = (fonts, bold = 0, space = 0) => ({ fonts, bold, space });
const scripts = {
  latin: { title: style([font('barlow-condensed', 800)]), body: style([font('barlow-condensed', 600)]) },
  cyrillic: { title: style([font('oswald', 700)]), body: style([font('oswald', 500)], 0, 6) },
  greek: { title: style([font('fira-sans-condensed', 800)]), body: style([font('fira-sans-condensed', 600)]) },
  schinese: chinese('sc'),
  tchinese: chinese('tc'),
  japanese: chinese('jp-n', 'jp'),
  koreana: { heading: style([font('black-han-sans', 400)], 0, 10), title: style([font('black-han-sans', 400)]), body: style([font('do-hyeon', 400)], 12) },
};
function chinese(script, body = script) {
  const face = font(`wdxl-lubrifont-${script}`, 400);
  return { heading: style([face], 20, 30), title: style([face], 20, 14), body: style([font(`noto-sans-${body}`, 600)]) };
}
const wide = ['schinese', 'tchinese', 'koreana', 'japanese'];
const styles = language => scripts[language] ?? scripts[['russian', 'ukrainian'].includes(language) ? 'cyrillic' : 'latin'];

/** Outlines of a line of text at size 1000 with its left edge at 0 and the baseline at 0. */
function outline(text, { fonts, space }) {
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
function line(text, face, { x, y, size, max, fill = color.dark, stretch = 1 }) {
  const { d, width } = outline(text, face), fitted = Math.min(size, max / width * 1000);
  // A long line gets narrower first and loses only half of that in height.
  const tall = Math.sqrt(fitted * size) * stretch;
  const stroke = face.bold ? ` stroke="${fill}" stroke-width="${face.bold}"` : '';
  return `<path transform="translate(${n(x)} ${n(y - (size * stretch - tall) * .33)}) scale(${(fitted / 1000).toFixed(5)} ${(tall / 1000).toFixed(5)})" fill="${fill}"${stroke} d="${d}"/>`;
}

const plate = (x, y, w, h, cut, fill, extra = '') => `<path d="M${x + cut} ${y}h${w - 2 * cut}l${cut} ${cut}v${h - 2 * cut}l-${cut} ${cut}h-${w - 2 * cut}l-${cut}-${cut}v-${h - 2 * cut}Z" fill="${fill}"${extra}/>`;
const screw = (x, y, r) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${color.steel}" stroke="${color.dark}" stroke-width="3"/><path d="M${x - r / 2} ${y + r / 2}l${r}-${r}" stroke="${color.dark}" stroke-width="4"/>`;
const svg = (width, height, title, body) => `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}"><title>${title}</title>${body}</svg>\n`;

/** Text in our own Latin and Cyrillic letters from lettering.json: cap height 100, lowercase from 25 to 100. */
function letters(text) {
  const kerning = { Co: -1, nv: -1, ve: -2, ey: -2, yo: -2, Lo: -3, or: -1, ct: -1, to: -2, ig: -1, gi: -1, st: -1, fa: -1, ra: -1, ur: -1, Va: -8, го: -6, та: -3, то: -4, ро: -1 };
  let x = 0, body = '';
  for (let i = 0; i < text.length; i++) {
    if (text[i] === ' ') { x += 39; continue; }
    const letter = lettering[text[i]];
    if (!letter) throw new Error(`lettering.json has no "${text[i]}" for "${text}"`);
    x += kerning[text.slice(i - 1, i + 1)] ?? 0;
    body += `<path transform="translate(${x} 0)" fill-rule="evenodd" d="${letter[1]}"/>`;
    // A mark that touches its letter is a path of its own.
    if (letter[2]) body += `<path transform="translate(${x} 0)" fill-rule="evenodd" d="${letter[2]}"/>`;
    x += letter[0] + 10;
  }
  return { body, width: x - 10 };
}
/** Marks above a capital letter, and two marks above one letter, need room at the top. */
const highMarks = text => /\p{Lu}[\u0300-\u030c]|[\u0302\u0306][\u0300-\u030c]/u.test(text.normalize('NFD'));
function drawnHeading(text) {
  const { body, width } = letters(text);
  // A long heading gets narrower and loses a little height. The middle of the letters stays in place.
  const fit = Math.min(1, 1372 / width), high = highMarks(text), tall = .611 * fit ** .35 * (high ? .88 : 1), middle = high ? 58 : 54;
  return `<g fill="${color.ink}" transform="translate(${n(245 + 62.5 * tall * Math.tan(7 * Math.PI / 180))} ${n(middle - 62.5 * tall)}) skewX(-7) scale(${(.5083 * fit).toFixed(4)} ${tall.toFixed(4)})">${body}</g>`;
}
const heading = (text, language, face) => {
  if (!wide.includes(language)) return drawnHeading(text);
  const [size, y] = language === 'koreana' ? [70, 77] : [80, 81];
  return `<g transform="translate(${n(y * Math.tan(7 * Math.PI / 180))} 0) skewX(-7)">${line(text, face, { x: 240, y, size, max: 715, fill: color.ink })}</g>`;
};
const icons = {};
const icon = async name => icons[name] ??= (await sharp(join(here, 'icons', `${name}.png`)).resize(192, 192, { fit: 'contain', background: '#0000' }).png({ palette: true }).toBuffer()).toString('base64');

async function divider(name, text, language, face) {
  return svg(1200, 120, text, plate(3, 6, 1194, 114, 24, color.dark) + plate(4, 0, 1192, 112, 22, color.rust, ` stroke="${color.dark}" stroke-width="3"`)
    + plate(6, 2, 1188, 102, 20, color.amber) + `<path d="M16 17L27 6H1173L1183 16" fill="none" stroke="${color.light}" stroke-width="4"/>`
    + `<path d="M24 3H200L162 104H24L6 86V21Z" fill="${color.panel}"/><path d="M201 3H215L177 104H163Z" fill="${color.dark}"/>`
    + [0, 1, 2].map(i => `<path d="M${1004 + 41 * i} 2h23l-38 102h-23Z" fill="${color.dark}"/>`).join('') + screw(1141, 55, 11)
    + `<image x="51" y="5" width="96" height="96" href="data:image/png;base64,${await icon(name)}"/>` + heading(text, language, face));
}

function savePlate([title, ...lines], language, face) {
  const disk = `<g transform="translate(58 54) scale(.9)" stroke="${color.dark}" stroke-width="6" stroke-linejoin="round"><path d="M10 0H126L160 34V150L150 160H10L0 150V10Z" fill="${color.mint}"/><path d="M40 3H116V50H40Z" fill="#DDE7E8"/><path d="M90 11H106V42H90Z" fill="${color.panel}" stroke="none"/><path d="M26 157V82H134V157" fill="${color.white}"/><path d="M44 104H116M44 126H88" fill="none" stroke="${color.steel}" stroke-width="8"/></g>`;
  const check = `<circle cx="206" cy="204" r="38" fill="${color.green}" stroke="${color.dark}" stroke-width="6"/><path d="M188.9 204.8L202.2 218.4L224.2 191.1" fill="none" stroke="${color.dark}" stroke-width="9.9" stroke-linejoin="round" stroke-linecap="round"/>`;
  // Both lines share one size, so the longer line decides it.
  const size = Math.min(43, ...lines.map(l => 830 / outline(l, face.body).width * 1000), wide.includes(language) ? 38 : 43);
  return svg(1200, 300, `${title}. ${lines.join(' ')}`, plate(4, 4, 1192, 292, 30, color.dark) + plate(10, 10, 1180, 270, 26, color.rust) + plate(10, 10, 1180, 256, 26, color.amber)
    + `<path d="M36 16H1164" stroke="#FFE3A3" stroke-width="5"/><path d="M36 10H286L226 266H36L10 240V36Z" fill="${color.panel}"/><path d="M286 10H306L246 266H226Z" fill="${color.dark}"/>`
    + disk + check + line(title, face.title, { x: 322, y: 120, size: language === 'koreana' ? 88 : wide.includes(language) ? 94 : 100, max: 830 })
    + lines.map((l, i) => line(l, face.body, { x: 322, y: 178 + 50 * i, size, max: 830 })).join('') + screw(1156, 228, 11));
}

/** A control screen that says whether the mod speaks the language: a green lamp or a red cross. The title glows, and the screen lines cover only the title. */
function languagePlate([title, details], language, face, supported) {
  const lamp = supported
    ? `<circle cx="100" cy="95" r="40" fill="${color.green}" opacity=".55" filter="url(#glow)"/><circle cx="100" cy="95" r="30" fill="${color.green}" stroke="#26401A" stroke-width="7"/><ellipse cx="91" cy="84" rx="11" ry="7" fill="#E4FFD0"/>`
    : `<circle cx="100" cy="95" r="42" fill="${color.red}" opacity=".6" filter="url(#glow)"/><circle cx="100" cy="95" r="36" fill="${color.red}" stroke="#4A1416" stroke-width="7"/><path d="M86 81L114 109M114 81L86 109" stroke="${color.white}" stroke-width="11" stroke-linecap="round"/>`;
  let text;
  if (wide.includes(language)) text = line(title, face.heading, { x: 176, y: 97, size: 82, max: 960, fill: color.amber });
  else {
    const { body, width } = letters(title);
    // Tall marks need room under the frame.
    const [top, tall] = highMarks(title) ? [44, .54] : [34, .62];
    text = `<g fill="${color.amber}" transform="translate(176 ${top}) scale(${Math.min(.515, 960 / width).toFixed(4)} ${tall})">${body}</g>`;
  }
  return svg(1200, 190, `${title}. ${details}`, `<defs><filter id="glow" x="-20%" y="-40%" width="140%" height="180%"><feGaussianBlur stdDeviation="9"/></filter><linearGradient id="frame" x2="0" y2="1"><stop stop-color="#5B7079"/><stop offset="1" stop-color="#2C3D45"/></linearGradient></defs>`
    + plate(4, 4, 1192, 182, 28, color.dark) + plate(8, 8, 1184, 172, 26, 'url(#frame)') + `<path d="M34 12H1166" stroke="#A8BCC3" stroke-width="4"/>` + plate(24, 24, 1152, 142, 18, '#0B1518', ` stroke="${color.dark}" stroke-width="6"`)
    + lamp + `<g opacity=".55" filter="url(#glow)">${text}</g>${text}<path d="${Array.from({ length: 21 }, (_, i) => `M30 ${28 + 7 * i}H1170`).join('')}" stroke="#000" stroke-width="2" opacity=".28"/>`
    + line(details, face.body, { x: 177, y: 149, size: wide.includes(language) ? 38 : 42, max: 960, fill: '#5BE8D6' }));
}

// The panel of the game: its own font, colours and icons. An icon is 64 units wide.
const gameFont = language => ({ schinese: style([font('noto-sans-sc', 500)]), tchinese: style([font('noto-sans-tc', 500)]), koreana: style([font('noto-sans-kr', 500)]) })[language] ?? style([font('arimo', 400)]);
function bugIcon(x, y, size, fill) {
  const legs = 'M22 6.5L25.5 11M42 6.5L38.5 11M9 25L18 30M55 25L46 30M8 40H16M56 40H48M11.5 56L20 49M52.5 56L44 49';
  const limbs = (width, stroke) => `<path d="${legs}" fill="none" stroke="${stroke}" stroke-width="${width}" stroke-linecap="round"/>`;
  return `<g transform="translate(${n(x)} ${n(y)}) scale(${n(size / 64)})">${limbs(11, '#000')}${limbs(6.2, fill)}<circle cx="32" cy="18.5" r="8.6" fill="${fill}" stroke="#000" stroke-width="3"/><ellipse cx="32" cy="39" rx="13" ry="16.5" fill="${fill}" stroke="#000" stroke-width="3.4"/><path d="M32 27V55" stroke="#000" stroke-width="4"/></g>`;
}
const gameIcon = (x, y, size, body) => `<g transform="translate(${n(x)} ${n(y)}) scale(${n(size / 64)})" fill="#E3E3E3" stroke="#000" stroke-width="3">${body}</g>`;

// Orange sets this plate apart from the amber headings.
const look = { face: '#FF8A3D', edge: '#A8481A', light: '#FFC08F', title: color.ink, text: color.ink, ring: color.amber, arrow: color.white, outline: color.dark };
/** The panel of a selected machine with an arrow to the bug icon that sends a report. */
function bugPlate([title, first, second, machine = texts.english.bug[3], problem = texts.english.bug[4]], language, face) {
  const game = gameFont(language), cjk = wide.includes(language), size = 45, icons = 356, top = 36, bug = icons + size / 2, middle = top + size / 2;
  const panel = `<rect x="34" y="26" width="470" height="130" fill="#15191D" stroke="#6D7A82" stroke-width="2"/>`
    + line(machine, game, { x: 52, y: 69, size: 30, max: 280, fill: '#FFF' }) + `<rect x="52" y="84" width="134" height="25" fill="#25292B"/>` + line('250 / 250', gameFont('english'), { x: 58, y: 103, size: 19, max: 120, fill: '#FFF' })
    + line(problem, game, { x: 52, y: 141, size: 23.5, max: 310, fill: '#FFF' }) + bugIcon(icons, top, size, '#F0CC82')
    + gameIcon(icons + size, top, size, `<circle cx="31" cy="10.5" r="7.2"/><path d="M21.5 21.5H40V52H48.5V60H15.5V52H24.5V31L21.5 28Z"/>`)
    + gameIcon(icons + 2 * size, top, size, `<path d="M49.6 28H62.4L38.4 55.7L31.5 48.3ZM1.6 23.2H49.6L25.6 49.9Z"/>`)
    + [['#000', 9], [look.ring, 5]].map(([stroke, width]) => `<circle cx="${bug}" cy="${middle}" r="32" fill="none" stroke="${stroke}" stroke-width="${width}"/>`).join('');
  const arrow = [[look.outline, 17, 9], [look.arrow, 9, 1]].map(([fill, width, edge]) => `<path d="M606 100C560 150 ${bug + 60} 150 ${bug + 24} ${middle + 52}" fill="none" stroke="${fill}" stroke-width="${width}" stroke-linecap="round"/><path transform="translate(${bug + 11} ${middle + 33}) rotate(237)" d="M0 0L-26-17V17Z" fill="${fill}" stroke="${fill}" stroke-width="${edge}" stroke-linejoin="round"/>`).join('');
  const body = Math.min(cjk ? 30 : 34, ...[first, second].map(l => 520 / outline(l, face.body).width * 1000));
  return svg(1200, 190, `${title} ${first} ${second}`, plate(4, 4, 1192, 182, 26, color.dark) + plate(10, 10, 1180, 166, 22, look.edge) + plate(10, 10, 1180, 156, 22, look.face) + `<path d="M34 15H1166" stroke="${look.light}" stroke-width="4"/>`
    + panel + arrow + line(title, face.title, { x: 636, y: 72, size: cjk ? 56 : highMarks(title) ? 56 : 62, max: 520, fill: look.title }) + [first, second].map((l, i) => line(l, face.body, { x: 636, y: 113 + 39 * i, size: body, max: 520, fill: look.text })).join(''));
}

const chosen = process.argv.slice(2);
for (const language of chosen) if (!texts[language]) throw new Error(`Unknown language "${language}". Known: ${Object.keys(texts).join(', ')}`);
for (const language of chosen.length ? chosen : Object.keys(texts)) {
  if (!folders[language]) throw new Error(`${language} has no short folder name`);
  const folder = join(output, folders[language]), face = styles(language);
  // The English page needs no plate about its language.
  // A language that the mod does not speak yet has only the plates that texts.json gives it.
  const { supported = true, ...own } = texts[language];
  const names = supported ? [...Object.keys(texts.english), ...language === 'english' ? [] : ['language']] : Object.keys(own);
  mkdirSync(folder, { recursive: true });
  for (const name of names) {
    const text = texts[language][name];
    if (!text) throw new Error(`${language} has no text for "${name}"`);
    const drawing = name === 'save' ? savePlate(text, language, face) : name === 'bug' ? bugPlate(text, language, face) : name === 'language' ? languagePlate(text, language, face, supported) : await divider(name, text, language, face.heading);
    writeFileSync(join(folder, `${name}.svg`), drawing);
    await sharp(Buffer.from(drawing)).png({ compressionLevel: 9, ...name === 'language' ? {} : { palette: true, quality: 95 } }).toFile(join(folder, `${name}.png`));
  }
  console.log(`${language}: ${names.length} plates`);
}
