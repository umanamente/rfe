/**
 * Draws the pictures of the Steam page of the pack Classic Look.
 *
 *   npm ci && node classic.mjs            all languages
 *   node classic.mjs russian german       the common pictures and the headings of these languages
 *
 * The headings look like the machines of the pack: a light case with a black edge, a dark band and small lamps.
 * Their texts are "heading.…" in publications/steam-workshop/classic/<language>.json. The screenshots and the icons of the machines
 * are in the folder "pictures" beside them. The files go to website/public/s/c/.
 * The comparisons move without scripts, because Steam shows an SVG as a plain picture.
 */
import { mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import sharp from 'sharp';
import { pages } from '../../../publishing/steam.mjs';
import { font, line, n, outline, style, styles, wide } from './text.mjs';

const here = dirname(fileURLToPath(import.meta.url)), root = resolve(here, '../../../..');
const source = join(root, 'publications/steam-workshop/classic'), output = join(root, 'website/public/s/c');
const json = path => JSON.parse(readFileSync(path, 'utf8'));
const latin = styles('english');

const svg = (width, height, title, defs, body) => `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}"><title>${title}</title><defs>${defs}</defs>${body}</svg>\n`;
const picture = (name, type = 'webp') => `data:image/${type};base64,${readFileSync(join(source, 'pictures', `${name}.${type}`)).toString('base64')}`;
const rect = (x, y, w, h, r, fill, more = '') => `<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" rx="${r}" fill="${fill}"${more}/>`;
const shade = (id, from, to) => `<linearGradient id="${id}" x2="0" y2="1"><stop stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient>`;
const paint = shade('case', '#F7F7F4', '#D5D5D1') + shade('band', '#A3A3A0', '#6F6F6D') + shade('hot', '#FFB03A', '#FF6A1C') + shade('glass', '#10272D', '#0A171B');
const width = (text, face, size) => outline(text, face).width * size / 1000;
const lamps = (x, y) => rect(x, y, 30, 6, 3, '#6E1B1B') + rect(x + 38, y, 30, 6, 3, '#35E02C') + `<rect x="${x + 38}" y="${y}" width="30" height="6" rx="3" fill="#B8FFB0"><animate attributeName="opacity" values="0;0;.9;0;0" keyTimes="0;.4;.5;.6;1" dur="3s" repeatCount="indefinite"/></rect>`;
const vents = (x, y, count, length = 74) => Array.from({ length: count }, (_, i) => rect(x, y + 9 * i, length, 4, 2, '#3F3F3E')).join('');
/** The orange box of the advanced furnace. */
const box = (x, y, w, h) => rect(x, y, w, h, 6, 'url(#hot)', ' stroke="#8A8A8A" stroke-width="2"')
  + Array.from({ length: 9 }, (_, i) => rect(x + 9 + 5.2 * i, y + 9, [3.2, 1.6, 2.6][i % 3], h * .32, 0, '#8A3208')).join('');

const icon = async (name, size) => `data:image/webp;base64,${(await sharp(join(source, 'pictures/machines', `${name}.png`)).resize(size, size, { fit: 'contain', background: '#0000' }).webp({ quality: 88 }).toBuffer()).toString('base64')}`;

/** A heading: the machine of the section on a screen, the text and the parts of the case. */
async function heading(text, machine, language) {
  const cjk = wide.includes(language), face = styles(language).heading ?? styles(language).title, size = cjk ? 62 : 66;
  return svg(1200, 132, text, paint, rect(3, 3, 1194, 126, 26, '#000') + rect(12, 12, 1176, 108, 19, 'url(#band)') + `<path d="M12 31A19 19 0 0 1 31 12H1169A19 19 0 0 1 1188 31V98H12Z" fill="url(#case)"/>`
    + rect(12, 97, 1176, 2.5, 0, '#00000055') + rect(30, 20, 120, 92, 12, '#000') + rect(35, 25, 110, 82, 8, 'url(#glass)') + `<image x="53" y="29" width="74" height="74" href="${await icon(machine, 148)}"/>`
    + line(text, face, { x: 178, y: cjk ? 79 : 78, size, max: 760, fill: '#1B2023' }) + vents(178, 106, 1, 96) + vents(286, 106, 1, 96)
    + box(1046, 24, 108, 60) + `<rect x="1046" y="24" width="108" height="60" rx="6" fill="#FFE38A" opacity=".0"><animate attributeName="opacity" values="0;.35;0" dur="4s" repeatCount="indefinite"/></rect>` + lamps(1086, 106) + vents(976, 34, 5, 44));
}

/** Two pictures of the same moment. A line moves over them and turns one look into the other. */
function comparison(name) {
  const W = 1200, X = 14, Y = 14, w = W - 2 * X, h = Math.round(w * 9 / 16), H = Y + h + 62;
  const from = X + .06 * w, to = X + .94 * w, middle = X + w / 2, move = [middle, to, to, from, from, middle];
  const animate = (attribute, shift) => `<animate attributeName="${attribute}" values="${move.map(v => n(v + shift)).join(';')}" keyTimes="0;.2;.34;.7;.84;1" calcMode="spline" keySplines=".4 0 .3 1;0 0 1 1;.4 0 .3 1;0 0 1 1;.4 0 .3 1" dur="11s" repeatCount="indefinite"/>`;
  const label = (text, right, fill, ink) => {
    const wide = width(text, latin.title, 32) + 34, x = right ? W - X - 12 - wide : X + 12;
    return rect(x, Y + h + 11, wide, 39, 7, '#000') + rect(x + 3, Y + h + 14, wide - 6, 33, 5, fill) + line(text, latin.title, { x: x + 17, y: Y + h + 42, size: 32, max: 500, fill: ink });
  };
  return svg(W, H, 'RimFactory Evolved on the left, Classic Look on the right', paint + `<clipPath id="photo"><rect x="${X}" y="${Y}" width="${w}" height="${h}" rx="12"/></clipPath><clipPath id="left"><rect x="0" y="0" width="${middle}" height="${H}">${animate('width', 0)}</rect></clipPath>`,
    rect(2, 2, W - 4, H - 4, 24, '#000') + rect(8, 8, W - 16, H - 16, 19, 'url(#band)')
    + `<g clip-path="url(#photo)"><image x="${X}" y="${Y}" width="${w}" height="${h}" preserveAspectRatio="xMidYMid slice" href="${picture(name + '-classic')}"/><g clip-path="url(#left)"><image x="${X}" y="${Y}" width="${w}" height="${h}" preserveAspectRatio="xMidYMid slice" href="${picture(name + '-evolved')}"/></g>`
    + `<rect x="${middle - 3}" y="${Y}" width="6" height="${h}" fill="#FFF">${animate('x', -3)}</rect></g>` + rect(X, Y, w, h, 12, 'none', ' stroke="#000" stroke-width="5"')
    + `<svg x="${middle - 32}" y="${Y + h / 2 - 32}" width="64" height="64" overflow="visible">${animate('x', -32)}${rect(4, 4, 56, 56, 14, 'url(#case)', ' stroke="#000" stroke-width="7"')}<path d="M26 20L14 32L26 44M38 20L50 32L38 44" fill="none" stroke="#FF7A1C" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/></svg>`
    + label('RimFactory Evolved', false, '#1D2D35', '#36D6C3') + label('Classic Look', true, 'url(#case)', '#1B2023') + vents(W / 2 - 105, Y + h + 22, 2, 90) + lamps(W / 2 + 28, Y + h + 28));
}

/** Where to click: the panel of a machine with its palette, and the window that it opens. */
function steps() {
  const window = 1172, tall = Math.round(window * 800 / 1220), panel = [470, Math.round(470 * 346 / 758)], y = 14 + panel[1] + 16;
  return svg(1200, y + tall + 14, 'The palette in the panel of a machine opens the window Machine looks', paint, rect(2, 2, 1196, y + tall + 10, 24, '#000') + rect(8, 8, 1184, y + tall - 2, 19, 'url(#band)')
    + rect(13, y - 1, window + 2, tall + 2, 0, '#000') + `<image x="14" y="${y}" width="${window}" height="${tall}" href="${picture('window')}"/>`
    + rect(10, 10, panel[0] + 8, panel[1] + 8, 0, '#000') + `<image x="14" y="14" width="${panel[0]}" height="${panel[1]}" href="${picture('palette')}"/>`
    + box(1046, 36, 108, 60) + vents(940, 48, 5, 74) + lamps(1086, 116)
    + [['#000', 13], ['#FFB43A', 7]].map(([stroke, w]) => `<rect x="998" y="${y + 121}" width="146" height="194" rx="8" fill="none" stroke="${stroke}" stroke-width="${w}"/>`).join('')
    + [['#000', 19], ['#FFB43A', 10]].map(([stroke, w]) => `<path d="M502 84C600 66 650 96 664 ${y - 14}" fill="none" stroke="${stroke}" stroke-width="${w}" stroke-linecap="round"/><path d="M636 ${y - 34}L666 ${y - 4}L686 ${y - 40}" fill="none" stroke="${stroke}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`).join(''));
}

/** The name of the pack on the tape recorder of the recipe database. */
function title() {
  const reel = (x, y, r, full) => `<g transform="translate(${x} ${y})"><circle r="${r}" fill="${full ? '#0C1A1E' : '#19BFD4'}" stroke="#19BFD4" stroke-width="3"/>${full ? [.86, .74, .62].map(k => `<circle r="${n(r * k)}" fill="none" stroke="#2B5661" stroke-width="2"/>`).join('') : ''}<g><circle r="${n(r * .48)}" fill="#0F2A31" stroke="#5FB6C4" stroke-width="3"/>${[0, 120, 240].map(a => `<path transform="rotate(${a})" d="M-5 ${n(-r * .4)}H5V${n(-r * .14)}H-5Z" fill="#5FB6C4"/>`).join('')}<circle r="${n(r * .12)}" fill="#5FB6C4"/><animateTransform attributeName="transform" type="rotate" from="0" to="360" dur="${full ? 7 : 5}s" repeatCount="indefinite"/></g></g>`;
  const key = (x, fill, mark) => rect(x, 214, 62, 40, 6, '#000') + rect(x + 4, 218, 54, 32, 4, fill) + `<g transform="translate(${x + 31} 234)">${mark}</g>`;
  const big = style([font('oswald', 700)], 0, 12), name = 'CLASSIC LOOK';
  const words = 'for RimFactory Evolved', small = style([font('oswald', 500)], 0, 10);
  return svg(1200, 292, 'Classic Look, a texture pack for RimFactory Evolved', paint + '<filter id="glow" x="-10%" y="-30%" width="120%" height="160%"><feGaussianBlur stdDeviation="8"/></filter>',
    rect(3, 3, 1194, 286, 34, '#000') + rect(14, 14, 1172, 264, 25, 'url(#band)') + `<path d="M14 39A25 25 0 0 1 39 14H1161A25 25 0 0 1 1186 39V200H14Z" fill="url(#case)"/>` + rect(14, 199, 1172, 3, 0, '#00000055')
    + rect(38, 34, 1124, 152, 14, '#000') + rect(45, 41, 1110, 138, 9, '#E0912C') + rect(53, 49, 1094, 122, 5, 'url(#glass)')
    + reel(126, 110, 52, true) + reel(1074, 110, 52, false) + '<path d="M126 162H1074" stroke="#19BFD4" stroke-width="3" opacity=".8"/>'
    + (() => { const size = 94, w = width(name, big, size), x = 600 - w / 2; return `<g opacity=".5" filter="url(#glow)">${line(name, big, { x, y: 143, size, max: 800, fill: '#FFBD6A' })}</g>` + line(name, big, { x, y: 143, size, max: 800, fill: '#FFF3DF' }); })()
    + key(40, '#E9E9E6', line('1', big, { x: -8, y: 11, size: 28, max: 40, fill: '#111' })) + key(114, '#FF8A1C', '<path d="M-9-10L11 0L-9 10Z" fill="#C2160E"/>') + key(188, '#F0D21E', '<circle r="9" fill="#D3221B"/>') + key(262, '#B9B9B6', '<path d="M-8-9H-2V9H-8ZM2-9H8V9H2Z" fill="#222"/>') + key(336, '#B9B9B6', '<path d="M8-9V9L-4 0ZM-8-9H-4V9H-8Z" fill="#222"/>')
    + line(words, small, { x: 1160 - width(words, small, 40), y: 249, size: 40, max: 700, fill: '#16191B' }) + vents(430, 222, 3, 120) + lamps(580, 232));
}

/** The machines of the pack ride on its own belt. The strip repeats without a seam. */
async function belt(names) {
  const step = 150, length = names.length * step, y = 26;
  const row = (await Promise.all(names.map(async (name, i) => `<image x="${i * step + 15}" y="${y + 2}" width="120" height="120" href="${await icon(name, 220)}"/>`))).join('');
  return svg(1200, 176, 'The machines of the pack on a conveyor belt', `<clipPath id="edge"><rect x="4" y="4" width="1192" height="168" rx="22"/></clipPath><pattern id="arrows" width="75" height="68" patternUnits="userSpaceOnUse" y="54"><path d="M0 0H75V68H0Z" fill="#1B1D2B"/><path d="M0 17H75M0 34H75M0 51H75M19 0V17M56 17V34M19 34V51M56 51V68" stroke="#11131E" stroke-width="2"/><path d="M28 24L50 34L28 44L33 34Z" fill="#3C9BE0"/></pattern>` + shade('floor', '#5B3A22', '#4A2E1A'),
    rect(1, 1, 1198, 174, 25, '#000') + `<g clip-path="url(#edge)"><path d="M0 0H1200V176H0Z" fill="url(#floor)"/><path d="M0 29H1200M0 147H1200" stroke="#3B2413" stroke-width="3"/><path d="M0 48H1200V128H0Z" fill="#000"/><path d="M0 50H1200V54H0ZM0 122H1200V126H0Z" fill="#E8E8E2"/>`
    + `<g><rect x="-75" y="54" width="1350" height="68" fill="url(#arrows)"/><animateTransform attributeName="transform" type="translate" from="0 0" to="75 0" dur="1.6s" repeatCount="indefinite"/></g>`
    + `<g>${row}<g transform="translate(${-length} 0)"><use href="#none"/></g><g id="again"></g><animateTransform attributeName="transform" type="translate" from="0 0" to="${length} 0" dur="${n(length / 75 * 1.6)}s" repeatCount="indefinite"/></g></g>`)
    // The same pictures a second time, to the left of the first ones. "use" keeps the file small.
    .replace(/<g>(<image.*?)<g transform="translate\((-?\d+) 0\)"><use href="#none"\/><\/g><g id="again"><\/g>/s, (_, images, shift) => `<g><g id="machines">${images}</g><use href="#machines" x="${shift}"/>`);
}

const sections = { compare: 'Assembler', choose: 'Service', own: 'Arm', credits: 'Database' };
const chosen = process.argv.slice(2).length ? process.argv.slice(2) : readdirSync(source).filter(f => f.endsWith('.json')).map(f => f.slice(0, -5));
mkdirSync(output, { recursive: true });
const save = (file, text) => { writeFileSync(join(output, file), text); console.log(`${file}: ${Math.round(text.length / 1024)} KB`); };
save('title.svg', title());
save('window.svg', steps());
const machines = readdirSync(join(source, 'pictures/machines')).filter(f => /^\d/.test(f)).map(f => f.slice(0, -4)).sort();
save('belt.svg', await belt(machines));
for (const name of new Set(readdirSync(join(source, 'pictures')).filter(f => f.endsWith('-classic.webp')).map(f => f.slice(0, -13)))) save(`${name}.svg`, comparison(name));
for (const language of chosen) {
  const texts = json(join(source, `${language}.json`)), folder = pages.classic[language];
  if (!folder) throw new Error(`${language} has no short folder name`);
  mkdirSync(join(output, folder), { recursive: true });
  for (const [name, machine] of Object.entries(sections)) save(`${folder}/${name}.svg`, await heading(texts['heading.' + name], machine, language));
}
