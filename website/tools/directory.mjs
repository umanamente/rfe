/**
 * The list of all pages for programs: public/pages.json, and the articles with live scenes as Markdown in public/guide/.
 * The release scripts of the mod read both, so that release notes can link to pages about a change. See Build/Release/site_pages.py there.
 */
import { rmSync } from 'node:fs';
import { basename, join } from 'node:path';
import { config, root, save } from './lib.mjs';

const signs = { amp: '&', lt: '<', gt: '>', quot: '"', nbsp: ' ' };

/** The text of an article without its scene, pictures and buttons. */
export function markdown(html, site = config.site) {
  const row = text => `| ${[...text.matchAll(/<t[hd][^>]*>([\s\S]*?)<\/t[hd]>/g)].map(m => m[1].trim()).join(' | ')} |`.replaceAll('|  |', '| |');
  return html
    .replace(/<(controls|hint)>[\s\S]*?<\/\1>|<button[\s\S]*?<\/button>|<img[^>]*>/g, '')
    .replace(/<a href="([^"]+)"[^>]*>([\s\S]*?)<\/a>/g, (_, address, text) => `[${text}](${new URL(address, site)})`)
    .replace(/<thead><tr>([\s\S]*?)<\/tr><\/thead>/g, (_, cells) => `\n\n${row(cells)}\n|${'---|'.repeat(cells.match(/<t[hd]/g).length)}\n`)
    .replace(/<tr>([\s\S]*?)<\/tr>/g, (_, cells) => row(cells) + '\n')
    .replace(/<h([1-3])>/g, (_, level) => `\n\n${'#'.repeat(level)} `).replace(/<\/h[1-3]>/g, '\n\n')
    .replace(/<figcaption><b>([\s\S]*?)<\/b>|<dt>([\s\S]*?)<\/dt>/g, (_, name, fault) => `\n- <b>${name ?? fault}</b>: `)
    .replace(/<li>/g, '\n- ').replace(/<\/?(?:p|ol|ul|dl)\b[^>]*>/g, '\n\n')
    .replace(/<\/?b>/g, '**').replace(/<[^>]*>/g, '')
    .replace(/&(\w+);/g, (all, name) => signs[name] ?? all)
    .split('\n').map(line => line.trim().replace(/ {2,}/g, ' ')).join('\n')
    .replace(/^((- |\|).*)\n+(?=(- |\|))/gm, (all, line, a, b) => a === b ? line + '\n' : line + '\n\n') // no empty lines inside lists and tables
    .replace(/\n{3,}/g, '\n\n').trim() + '\n';
}

export function directory(demos, pages, covers) {
  rmSync(join(root, 'public/guide'), { recursive: true, force: true });
  for (const { id, header, article } of demos) save(join(root, 'public/guide', id + '.md'), markdown(header + article));
  const list = [
    ...demos.map(({ id, title, lead }) => ({ page: 'guide/' + id, title, about: lead, picture: `live/scenes/${id}.webp`, source: `guide/${id}.md` })),
    ...pages.map(({ page, file, head }) => ({ page, title: head.title, about: head.description ?? '', picture: covers.has(page) ? `library/covers/${basename(page)}.webp` : '', source: head.source })),
  ];
  save(join(root, 'public/pages.json'), JSON.stringify(list, null, 1) + '\n');
  return list;
}
