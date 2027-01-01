/** Imports the articles, the device data and the pictures of one mod revision, and fills the guide with its numbers. */
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync } from 'node:fs';
import { basename, dirname, join } from 'node:path';
import sharp from 'sharp';
import { isLibrary, links, parse, route, unlink } from '../../tools/import/documentation/markdown.mjs';
import { libraryMedia } from '../../tools/import/documentation/media.mjs';
import { asides } from './asides.mjs';
import order from '../../config/decision-order.json' with { type: 'json' };
import { readingOrder } from './decision-order.mjs';
import { compatibility, withoutTable } from './compatibility.mjs';
import { directory } from './directory.mjs';
import { gameTextures } from 'rfe-pack-studio/game-code';
import * as guide from './guide.mjs';
import { checkout, config, posix, root, save, walk } from './lib.mjs';
import { numbers } from './numbers.mjs';
import { decisionPanels, figures } from './panels.mjs';
import { augerMeshes, insertStudy, placements, studyImages, wagonPrices } from './studies.mjs';
import { releases } from './releases.mjs';
import { descriptions } from '../../tools/publishing/steam.mjs';

const { revision, path: mod } = checkout();
const content = join(root, 'src/content/docs'), generated = join(root, 'src/generated');
for (const folder of [join(content, 'help'), join(content, 'devices'), generated, join(root, 'public/devices'), join(root, 'public/library')])
  rmSync(folder, { recursive: true, force: true });

// The guide.
const articles = guide.articles(), read = numbers(mod);
const demos = articles.map(({ id, title, html }) => ({ id, title, ...guide.split(guide.fill(html, read, id), id, config.base) }));
save(join(generated, 'guide.json'), JSON.stringify(demos, null, 1) + '\n');

// Markdown of the mod: help pages, device pages, decisions and the project history.
const media = libraryMedia({ promo: dirname(root), mod, output: join(root, 'public/library'), cache: join(root, '.cache/media'), repositories: config.mediaRepositories, base: config.base, sharp });
// While the mod is private, readers cannot open links to it.
const open = config.mod.public;
const files = new Set([...walk(join(mod, 'Docs'))].map(f => posix(mod, f)));
const url = kind => `${config.mod.repository}/${kind}/${revision}`;
save(join(generated, 'tested-mods.json'), JSON.stringify(await compatibility(mod), null, 1) + '\n');
const devices = JSON.parse(readFileSync(join(mod, 'Docs/Gamers/Devices/devices.json'), 'utf8'));
const panels = decisionPanels(dirname(root), config.base);
const described = new Map(), pages = [];
// Articles that only the site has. Their links are written as if they stood beside the decisions of the mod.
const own = new Map(readdirSync(join(root, '../content/decisions')).filter(f => f.endsWith('.md')).map(f => ['Docs/maintainers/ADR/' + f, 'content/decisions/' + f]));
for (const [file, source] of own) if (existsSync(join(mod, file))) throw Error(`Both the mod and the site have this article: ${source}`); else files.add(file);
const site = config.mediaRepositories[0];
for (const file of files) {
  const page = route(file);
  if (!page || page === 'devices') continue;
  const { fields, title, summary, body } = parse(readFileSync(own.has(file) ? join(root, '..', own.get(file)) : join(mod, file), 'utf8'));
  const linked = links(page === 'help/compatibility' ? withoutTable(body) : body, file, files, '@@', media.resolve, config.base);
  const text = open ? linked.replace(/@@\/(blob|tree)/g, (_, kind) => url(kind)) : unlink(unlink(linked, '@@'), config.mod.repository);
  const intro = summary ?? /^[A-Z“"][^\n]+$/m.exec(text)?.[0].replace(/\[([^\]]+)\]\([^)]+\)/g, '$1').replace(/[*`]/g, '');
  if (fields.defName) described.set(fields.defName, { ...fields, page, description: intro });
  const shown = page.startsWith('decisions/') ? asides(panels.insert(text, page, body, media.resolve), basename(page)) : text;
  pages.push({ page, file, fields, text, shown, head: { title, description: intro, source: own.get(file) ?? file, ...(own.has(file) && { edit: `${site}/blob/main/${own.get(file)}` }), ...(isLibrary(page) && { route: page }), ...(fields.defName && { device: fields.defName }) } });
}
const saved = await media.finish(), pictures = new Map([...media.outputs.values()].map(e => [e.url, e]));
for (const [name, file] of panels.frames) save(join(root, 'public/library/frames', name),
  readFileSync(file, 'utf8').replace(/<head>|(?=<title>)/, tag => tag + (config.indexed ? '' : '<meta name="robots" content="noindex, nofollow">')));
save(join(generated, 'study-images.json'), JSON.stringify(await studyImages(root, mod, config.base, pictures, sharp)));
save(join(generated, 'auger-meshes.json'), JSON.stringify(augerMeshes(root, mod)));
save(join(generated, 'wagon-prices.json'), JSON.stringify(wagonPrices(root, mod)));
const pending = new Set(Object.keys(placements));
for (const { page, file, shown, head } of pages) {
  let body = shown;
  if (page.startsWith('decisions/')) {
    const article = basename(page);
    body = insertStudy(article, figures(shown, article, url => pictures.get(url)));
    if (pending.delete(article)) panels.count++;
  }
  save(
    isLibrary(page) ? join(generated, 'library', page + '.md') : join(content, page + (basename(file) === 'README.md' ? '/index.md' : '.md')),
    `---\n${Object.entries(head).filter(([, v]) => v).map(([k, v]) => `${k}: ${JSON.stringify(v)}`).join('\n')}\n---\n\n${media.present(body)}`);
}
if (pending.size) throw Error('Missing articles for interactive diagrams: ' + [...pending].join(', '));

// The credits and licenses of the mod, for the credits page.
const credits = parse(readFileSync(join(mod, 'CREDITS.md'), 'utf8')).body;
save(join(generated, 'credits.md'), unlink(links(credits, 'CREDITS.md', files, '@@'), '@@'));
save(join(generated, 'licenses.json'), JSON.stringify([join(mod, 'LICENSE'), ...walk(join(mod, 'LICENSES'))].map(file => {
  const text = readFileSync(file, 'utf8').replaceAll('\r\n', '\n').trim();
  return { name: basename(file) === 'LICENSE' ? text.split('\n')[0] : basename(file, '.txt').replace(/-(\w+)$/, ' ($1)').replace(/([a-z])([A-Z])/g, '$1 $2'), text };
}), null, 1) + '\n');

// The index of decisions, with the first picture of each article as its cover. The cover of a film on YouTube does not count.
const index = pages.find(p => p.page === 'decisions'), records = pages.filter(p => p.page.startsWith('decisions/'));
mkdirSync(join(root, 'public/library/covers'), { recursive: true });
const groups = [];
async function entry(record, decision, date, number = null) {
  const cover = [...record.text.matchAll(/!\[[^\]]*\]\(([^)\s]+)\)(?!\]\(https:\/\/youtu\.be\/)/g)].map(m => pictures.get(m[1])).find(e => e);
  if (cover) await sharp(join(root, 'public/library', cover.target)).resize(640, 360, { fit: 'inside', withoutEnlargement: true }).webp({ quality: 78 })
    .toFile(join(root, 'public/library/covers', basename(record.page) + '.webp'));
  // Link previews need a JPEG of one shape. Small pictures keep their size.
  if (cover) await sharp(await sharp(join(root, 'public/library', cover.target)).resize(1200, 630, { fit: 'inside', withoutEnlargement: true }).png().toBuffer())
    .resize(1200, 630, { fit: 'contain', background: '#16302f', kernel: 'lanczos3', withoutEnlargement: false }).flatten({ background: '#16302f' }).jpeg({ quality: 84 })
    .toFile(join(root, 'public/library/covers', basename(record.page) + '.jpg'));
  return { route: record.page, title: record.head.title, number, description: record.head.description,
    decision: decision === record.head.title ? null : decision, date, cover: Boolean(cover), share: cover ? { path: `library/covers/${basename(record.page)}.jpg`, width: 1200, height: 630 } : null };
}
for (const line of index.text.split('\n')) {
  const name = /^### (.+)$/.exec(line)?.[1];
  if (name) groups.push({ name, records: [] });
  const row = /^\| *(\d+) *\| *\[(.+?)\]\(([^)]+)\) *\| *(.*?) *\|$/.exec(line);
  if (!row) continue;
  const record = records.find(r => row[3] === `${config.base}/${r.page}/`);
  if (!record) throw Error(`The index of decisions names an unknown article: ${row[3]}`);
  groups.at(-1).records.push(await entry(record, row[2], row[4], row[1]));
}
for (const record of records.filter(r => own.has(r.file))) {
  const { section, date, decision } = record.fields, group = groups.find(g => g.name === section);
  if (!group || !date || !decision) throw Error(`${own.get(record.file)} needs a date, a decision and a section from the index of decisions`);
  group.records.push(await entry(record, decision, date));
}
const listed = new Set(groups.flatMap(g => g.records.map(r => r.route)));
const lost = records.filter(r => !listed.has(r.page));
if (lost.length) throw Error(`Missing in the index of decisions: ${lost.map(r => r.file).join(', ')}`);
save(join(generated, 'decisions.json'), JSON.stringify(readingOrder(groups, order), null, 1) + '\n');
const list = directory(demos, pages, new Set(groups.flatMap(g => g.records.filter(r => r.cover).map(r => r.route))));

// The release notes. Their pages show the same texts as Steam, in every language.
const small = [...walk(join(root, 'public/releases'))].map(file => posix(join(root, 'public'), file));
const notes = releases(join(root, '../content/releases'), { address: `${config.site}${config.base}/`, base: config.base, known: [...list.flatMap(p => [p.page, p.picture]), ...small] });
for (const { version, texts } of notes) for (const { code, body } of texts) save(join(generated, 'releases', version, code + '.md'), body);
save(join(generated, 'releases.json'), JSON.stringify(notes.map(({ version, date, texts }) => ({ version, date, texts: texts.map(({ body, ...head }) => head) })), null, 1) + '\n');

// The descriptions for the Steam page of the mod, to copy from /steam/.
save(join(generated, 'steam.json'), JSON.stringify(descriptions(), null, 1) + '\n');
// The same for the page of the pack Classic Look, to copy from /steam/classic/.
save(join(generated, 'steam-classic.json'), JSON.stringify(descriptions('classic'), null, 1) + '\n');

// The translated notes of the newest version, to paste on Steam from /steam/notes/.
const pasted = JSON.parse(execFileSync('python3', [join(root, 'tools/steam_notes.py'), mod, join(root, '../content/releases')], { encoding: 'utf8' }));
const spoken = JSON.parse(readFileSync(join(root, '../content/localization/releases.json'), 'utf8'));
save(join(generated, 'steam-notes.json'), JSON.stringify({ ...pasted, languages: pasted.languages.map(l => ({ ...l, ...spoken[l.steam] })) }, null, 1) + '\n');

// Names of materials and projects, for readable cost tables.
const names = {};
for (const file of walk(mod)) {
  if (!/\/Data\/Defs\/.*\.xml$/.test(file.replaceAll('\\', '/'))) continue;
  for (const def of readFileSync(file, 'utf8').matchAll(/<(ThingDef|ResearchProjectDef)[^>]*>([\s\S]*?)<\/\1>/g)) {
    const name = /<defName>([^<]+)/.exec(def[2]), label = /<label>([^<]+)/.exec(def[2]);
    if (name && label) names[name[1]] ??= label[1].trim();
  }
}
const words = value => value.replace(/^(PRF|RFE)_/, '').replaceAll('_', ' ').replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();

// The device catalog.
const textures = gameTextures(mod);
const texture = name => textures.get(name) ?? textures.get(name + '_south') ?? textures.get(name + '_north') ?? textures.get([...textures.keys()].find(k => k.startsWith(name + '/')));
mkdirSync(join(root, 'public/devices'), { recursive: true });
const shownIn = guide.devices(articles, devices.map(d => d.defName)), missing = [], catalog = [];
for (const device of devices) {
  const article = described.get(device.defName);
  const file = (device.texture && texture(device.texture)) || (device.icon && texture(device.icon));
  if (file) await sharp(join(mod, file)).trim().resize(256, 256, { fit: 'inside', withoutEnlargement: true })
    .webp({ quality: 90 }).toFile(join(root, 'public/devices', device.defName + '.webp'));
  else missing.push(device.defName);
  catalog.push({
    ...device, page: article.page, category: article.category, family: article.family, guide: shownIn[device.defName] ?? null,
    related: article.related, summary: article.description, image: Boolean(file), source: open ? `${url('blob')}/${device.source}` : null,
    cost: Object.entries(device.cost).map(([k, v]) => ({ name: names[k] ?? words(k), count: v })),
    research: device.research.map(r => names[r] ?? words(r)),
  });
}
const linked = catalog.map(d => d.guide ? d : { ...d, guide: guide.nearest(d, catalog), similar: true });
save(join(generated, 'catalog.json'), JSON.stringify(linked, null, 1) + '\n');
save(join(generated, 'build.json'), JSON.stringify({ revision, version: config.mod.version, game: config.mod.game,
  repository: open ? config.mod.repository : null, pages: pages.length, articles: articles.length, records: records.length, devices: devices.length, panels: panels.count, media: saved.files }, null, 1) + '\n');
const size = n => (n / 1e6).toFixed(0) + ' MB';
console.log(`Imported ${articles.length} guide articles, ${records.length} decisions, ${pages.length} pages and ${devices.length} devices from ${revision.slice(0, 10)}. ` +
  `Media: ${saved.files} files, ${size(saved.before)} made ${size(saved.after)}.` + (missing.length ? ` No image: ${missing.join(', ')}.` : ''));
