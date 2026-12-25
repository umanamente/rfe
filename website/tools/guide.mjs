/** The guide: articles in content/guide with the numbers of the mod put into their text. `guide.mjs --list` shows numbers written by hand. */
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { root } from './lib.mjs';

export const source = join(root, '../content/guide');
export const groups = () => JSON.parse(readFileSync(join(source, 'index.json'), 'utf8'));
export const articles = () => groups().flatMap(g => g.articles).map(a => ({ ...a, html: readFileSync(join(source, a.id + '.html'), 'utf8') }));

/** Puts the numbers of the mod into one article. */
export function fill(html, read, id = '') {
  const missing = [];
  const text = html.split('\n').map((line, i) => line.replace(/\{\{(.*?)\}\}/g, (all, reference) => {
    try { return read(reference); } catch (error) { missing.push(`${id}.html, line ${i + 1}: ${error.message}`); return all; }
  })).join('\n');
  if (missing.length) throw Error(`The articles name numbers that the mod does not have:\n${missing.join('\n')}`);
  return text;
}

/** Numbers that still stand in the text of an article by hand. */
export function written(html, id = '') {
  const found = [], start = html.split('\n').findIndex(l => l.startsWith('<article'));
  html.split('\n').forEach((line, i) => {
    if (i < start) return;
    const text = line.replace(/\{\{.*?\}\}|<[^>]*>/g, ' ').replace(/Mk\.\s?I+|\bT[23]\b/g, '');
    if (/\d/.test(text)) found.push(`${id}, line ${i + 1}: ${text.trim().replace(/\s+/g, ' ').slice(0, 160)}`);
  });
  return found;
}

/** The parts of an article file, with addresses below the base path of the site. */
export function split(html, id, base) {
  const known = new Set(groups().flatMap(g => g.articles.map(a => a.id)));
  const text = html
    .replace(/(src|href)="live\//g, `$1="${base}/live/`)
    .replace(/<a href="#(\w+)"(?: data-open="\w+")?/g, (_, to) => {
      if (!known.has(to)) throw Error(`${id}.html links to an unknown article: ${to}`);
      return `<a href="${base}/guide/${to}/" data-open="${to}"`;
    });
  const part = name => {
    const found = new RegExp(`<${name}>([\\s\\S]*?)</${name}>`).exec(text);
    if (!found) throw Error(`${id}.html has no <${name}> part.`);
    return found[1].trim();
  };
  // The picture beside the heading shows what the article is about.
  const title = /<h1>([^<]+)/.exec(text)?.[1].trim();
  const header = part('header').replace(/(<img [^>]*?)alt=""/, `$1alt="${title} in RimFactory Evolved"`);
  return { header, controls: part('controls'), hint: part('hint'), article: part('article'), lead: /class="lead">([\s\S]*?)<\/p>/.exec(header)[1].replace(/<[^>]*>/g, '') };
}

/** The article that says the most about each device. */
export function devices(list, names) {
  return Object.fromEntries(names.flatMap(name => {
    const word = new RegExp(`\\b${name}\\b`, 'g');
    const [best] = list.map(a => [a.html.match(word)?.length ?? 0, a.id]).sort((a, b) => b[0] - a[0]);
    return best[0] ? [[name, best[1]]] : [];
  }));
}

/** A device that no article names gets the article of its family, or of the first related device that has one. */
export function nearest(device, catalog) {
  const found = catalog.find(d => d.guide && d.family === device.family)
    ?? device.related.map(name => catalog.find(d => d.defName === name)).find(d => d?.guide);
  return found?.guide ?? null;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url) && process.argv.includes('--list'))
  console.log(articles().flatMap(a => written(a.html, a.id)).join('\n'));
