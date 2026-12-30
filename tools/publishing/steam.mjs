/**
 * Puts together the description of the mod on Steam in every language, ready to paste.
 *
 *   node tools/publishing/steam.mjs                  all languages
 *   node tools/publishing/steam.mjs russian german   selected languages
 *
 * The layout is publications/steam-workshop/descriptions/template.bbcode, the texts are in the JSON files beside it.
 * The results go to generated/steam/ and to the page /steam/ of the site.
 * The page of the pack Classic Look is made the same way from the folder "classic", and goes to generated/steam/classic/ and /steam/classic/.
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(fileURLToPath(import.meta.url), '../../..'), source = join(root, 'publications/steam-workshop');
const json = file => JSON.parse(readFileSync(join(root, file), 'utf8'));
const config = json('config/site.json'), plates = json('publications/steam-workshop/plates/texts.json');
const names = { english: { number: 0, code: 'en', name: 'English' }, ...json('content/localization/releases.json') };

/** Folders of the pictures by Steam's own language codes, in the order of the list of languages in the description. */
export const folders = json('publications/steam-workshop/languages.json');
/** The page of the pack Classic Look speaks more languages than the page of the mod. */
export const pages = { descriptions: folders, classic: { ...folders, bulgarian: 'bg', indonesian: 'id', malay: 'ms', thai: 'th' } };
export const limit = 8000;
/** Steam counts bytes in UTF-8, and a line break counts twice. */
export const size = text => Buffer.byteLength(text) + text.split('\n').length - 1;

const shared = {
  site: `${config.site}${config.base}/`,
  repository: config.mod.repository,
  studio: 'https://github.com/umanamente/rfe-pack-studio',
  pack: 'https://github.com/umanamente/rfe-classic-look',
  languages: Object.keys(folders).filter(l => plates[l].supported !== false).map(l => names[l].name).join(', '),
};
const spaceless = new Set(['schinese', 'tchinese', 'japanese']);

/** Fills the template. A line without its text is left out, and so is the plate about the language on the English page. */
export function fill(template, texts, language) {
  const values = { ...texts, ...shared, folder: pages.classic[language], gap: spaceless.has(language) ? '' : ' ' }, used = new Set();
  const lines = template.trimEnd().split('\n').flatMap(line => {
    if (language === 'english' && line.includes('/language.svg')) return [];
    let empty = false;
    const text = line.replace(/\{\{([\w.]+)\}\}/g, (_, key) => {
      if (typeof values[key] !== 'string') throw Error(`${language} has no text "${key}". Write "" to leave the line out.`);
      used.add(key);
      if (!values[key] && key !== 'gap') empty = true;
      return values[key];
    });
    return empty ? [] : [text];
  });
  const unknown = Object.keys(texts).filter(key => !used.has(key));
  if (unknown.length) throw Error(`${language} has texts that the template does not use: ${unknown.join(', ')}`);
  return lines.join('\n').replace(/\n{3,}/g, '\n\n');
}

/** The finished descriptions of a page: language, its number on Steam, name, code, text and size. */
export function descriptions(page = 'descriptions') {
  const template = readFileSync(join(source, page, 'template.bbcode'), 'utf8').replaceAll('\r\n', '\n');
  return Object.keys(pages[page]).map(language => {
    // The title and the headings of the pictures belong to the page, but not to its text.
    const texts = Object.fromEntries(Object.entries(json(`publications/steam-workshop/${page}/${language}.json`)).filter(([key]) => page === 'descriptions' || !/^(title$|heading\.)/.test(key)));
    const text = fill(template, texts, language);
    return { language, ...names[language], text, size: size(text) };
  });
}

if (resolve(process.argv[1] ?? '') === fileURLToPath(import.meta.url)) {
  const chosen = process.argv.slice(2), output = join(root, 'generated/steam');
  const wrong = chosen.filter(l => !pages.classic[l]);
  if (wrong.length) throw Error(`Unknown language: ${wrong.join(', ')}. Known: ${Object.keys(pages.classic).join(', ')}`);
  for (const [page, folder] of [['descriptions', output], ['classic', join(output, 'classic')]]) for (const { language, text, size } of descriptions(page).filter(d => !chosen.length || chosen.includes(d.language))) {
    mkdirSync(folder, { recursive: true });
    writeFileSync(join(folder, language + '.txt'), text);
    console.log(`${page} ${language}: ${size} of ${limit} bytes${size < limit ? '' : ', TOO LONG'}`);
    if (size >= limit) process.exitCode = 1;
  }
}
