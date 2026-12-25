/** The release notes in content/releases/, prepared for the pages under /releases/. The mod writes them with Build/Release/note_files.py. */
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const languages = JSON.parse(readFileSync(new URL('../../content/localization/releases.json', import.meta.url), 'utf8'));

/** One text for players: without the notes for developers, with links inside the site. A link to a page that the site does not have becomes plain text. */
export function page(text, version, { address, base, known }) {
  const lines = text.replaceAll('\r\n', '\n');
  const stamp = /^<!-- English text \w+\. Warning: (.*?) -->\n+\*(.+)\*\n+RimFactory Evolved [\d.]+\n+/.exec(lines);
  const [, title, rest] = /^## (.+)\n([\s\S]*)$/.exec(lines.slice(stamp?.[0].length ?? 0)) ?? [];
  if (!title) throw Error(`The release notes of ${version} have no title.`);
  const local = part => part.replace(/(!?)\[([^\]]*)\]\(([^)\s]+)\)/g, (all, picture, words, link) => {
    if (!link.startsWith(address)) return all;
    const place = link.slice(address.length).replace(/\/$/, '');
    if (known.has(place)) return `${picture}[${picture ? '' : words}](${base}/${place}${picture ? '' : '/'})`;
    console.warn(`Release notes of ${version}: the site has no ${place}.`);
    return picture ? '' : words;
  });
  const body = local(rest.split('\n### Only for developers')[0]
    .replace('*The notes with a line on the left are for developers.*\n', '')
    .replace(/^> \[!WARNING\]\n((?:> .*\n)+)/m, (_, warning) => `<aside class="warning"><b>${stamp?.[1] ?? 'Warning'}</b>\n\n${warning.replace(/^> /gm, '')}\n</aside>\n`)
    .replace(/^ *> .*\n/gm, '').replace(/^###/gm, '##').replace(/\n{3,}/g, '\n\n').trim() + '\n');
  const [summary] = body.split('\n\n');
  return { title, summary, note: stamp ? local(stamp[2]) : null, body: body.slice(summary.length).trim() + '\n' };
}

/** All versions with their languages, the newest version first. */
export function releases(folder, options) {
  const versions = JSON.parse(readFileSync(join(folder, 'versions.json'), 'utf8'));
  const known = new Set([...options.known, ...versions.map(v => 'releases/' + v.version)]);
  return versions.map(({ version, date }) => {
    const read = (file, code, name) => ({ code, name, ...page(readFileSync(join(folder, version, file), 'utf8'), version, { ...options, known }) });
    const translated = Object.entries(languages).filter(([steam]) => existsSync(join(folder, version, `translations/${steam}.md`)));
    return { version, date, texts: [read('notes.md', 'en', 'English'), ...translated.map(([steam, { code, name }]) => read(`translations/${steam}.md`, code, name))] };
  });
}
