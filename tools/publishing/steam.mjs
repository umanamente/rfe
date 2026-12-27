/**
 * Puts together the description of the mod on Steam in every language, ready to paste.
 *
 *   node tools/publishing/steam.mjs                  all languages
 *   node tools/publishing/steam.mjs russian german   selected languages
 *
 * The layout is publications/steam-workshop/descriptions/template.bbcode, the texts are in the JSON files beside it.
 * The results go to generated/steam/ and to the page /steam/ of the site.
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
export const limit = 8000;
/** Steam counts bytes in UTF-8, and a line break counts twice. */
export const size = text => Buffer.byteLength(text) + text.split('\n').length - 1;

const shared = {
  site: `${config.site}${config.base}/`,
  repository: config.mod.repository,
  languages: Object.keys(folders).filter(l => plates[l].supported !== false).map(l => names[l].name).join(', '),
};
const spaceless = new Set(['schinese', 'tchinese', 'japanese']);

/** Fills the template. A line without its text is left out, and so is the plate about the language on the English page. */
export function fill(template, texts, language) {
  const values = { ...texts, ...shared, folder: folders[language], gap: spaceless.has(language) ? '' : ' ' }, used = new Set();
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

/** The finished descriptions: language, its number on Steam, name, code, text and size. */
export function descriptions() {
  const template = readFileSync(join(source, 'descriptions/template.bbcode'), 'utf8').replaceAll('\r\n', '\n');
  return Object.keys(folders).map(language => {
    const text = fill(template, json(`publications/steam-workshop/descriptions/${language}.json`), language);
    return { language, ...names[language], text, size: size(text) };
  });
}

if (resolve(process.argv[1] ?? '') === fileURLToPath(import.meta.url)) {
  const chosen = process.argv.slice(2), output = join(root, 'generated/steam');
  const wrong = chosen.filter(l => !folders[l]);
  if (wrong.length) throw Error(`Unknown language: ${wrong.join(', ')}. Known: ${Object.keys(folders).join(', ')}`);
  mkdirSync(output, { recursive: true });
  for (const { language, text, size } of descriptions().filter(d => !chosen.length || chosen.includes(d.language))) {
    writeFileSync(join(output, language + '.txt'), text);
    console.log(`${language}: ${size} of ${limit} bytes${size < limit ? '' : ', TOO LONG'}`);
    if (size >= limit) process.exitCode = 1;
  }
}
