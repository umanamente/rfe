import { posix as path } from 'node:path';

const kebab = name => name.replace(/([a-z0-9])([A-Z])/g, '$1-$2').replaceAll('_', '-').toLowerCase();

/** Site route of a Markdown file in the mod, or null when the page is not published. */
export function route(file) {
  if (file === 'Docs/README.md') return '';
  if (file === 'Docs/Gamers/Devices/README.md') return 'devices';
  if (file === 'Docs/maintainers/ADR/README.md') return 'decisions';
  if (file === 'Docs/maintainers/History/README.md') return 'history';
  // The remaining maintainer pages describe work inside the mod's repository, so links to them lead there.
  const sections = [['Docs/maintainers/ADR/', 'decisions/'], ['Docs/Gamers/Devices/', 'devices/'], ['Docs/Gamers/', 'help/']];
  const section = file.endsWith('.md') && sections.find(([folder]) => file.startsWith(folder));
  if (!section) return null;
  const parts = file.slice(section[0].length, -3).split('/').map(kebab);
  if (parts.at(-1) === 'readme') parts.pop();
  return (section[1] + parts.join('/')).replace(/\/$/, '');
}

export function parse(text) {
  text = text.replaceAll('\r\n', '\n');
  const fields = {};
  if (text.startsWith('---\n')) {
    const end = text.indexOf('\n---\n', 4);
    for (const line of text.slice(4, end).split('\n')) {
      const split = line.indexOf(': ');
      const value = line.slice(split + 2);
      fields[line.slice(0, split)] = value.startsWith('[')
        ? value.slice(1, -1).split(',').map(v => v.trim()).filter(Boolean) : value;
    }
    text = text.slice(end + 5);
  }
  const title = /^# +(.+)$/m.exec(text);
  if (!title) throw Error('A page needs a level 1 heading.');
  const body = text.slice(0, title.index) + text.slice(title.index + title[0].length);
  const summary = /^<!-- summary: (.+) -->\n/m.exec(body); // readers do not see it, but search engines and the list of pages do
  return { fields, title: title[1], summary: summary?.[1] ?? null, body: body.replace(summary?.[0] ?? '', '').trim() + '\n' };
}

/** Rewrites links to Markdown files. Pages outside the site lead to the same revision on GitHub. */
export function links(body, file, files, repository, media = () => null, base = null) {
  const from = route(file);
  const inside = body.split(/(^```[\s\S]*?^```)/m);
  return inside.map((part, i) => i % 2 ? part : part.replace(/\]\(([^)\s]+)\)/g, (match, link) => {
    const asset = media(link, file);
    if (asset) return `](${asset})`;
    if (/^[a-z]+:/.test(link) || link.startsWith('#')) return match;
    const [target, anchor] = link.split('#');
    const resolved = path.join(path.dirname(file), target).replace(/\/$/, '');
    const page = files.has(resolved) ? route(resolved) : null;
    const suffix = anchor ? '#' + anchor : '';
    if (page === null) return `](${repository}/${path.extname(resolved) ? 'blob' : 'tree'}/${resolved}${suffix})`;
    // Reader pages have their own routes outside the Starlight documentation tree.
    if (base !== null && (isLibrary(page) || isLibrary(from ?? ''))) return `](${base}/${page ? page + '/' : ''}${suffix})`;
    return `](${path.relative(from, page) || '.'}/${suffix})`;
  })).join('');
}

/** Turns links that start with an address into plain text, for places that readers cannot open. */
export function unlink(text, address) {
  const start = address.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  return text.replace(new RegExp(`(?<!!)\\[((?:[^\\[\\]]|\\[[^\\[\\]]*\\])*)\\]\\(${start}(?:[/#?][^)\\s]*)?\\)`, 'g'), '$1');
}

export const isLibrary = page => /^(?:decisions(?:\/|$)|history$)/.test(page);
