/** Writes a hash of the text of every page, so that search engines hear only about pages that changed. */
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { posix, root, save, walk } from './lib.mjs';

/** Names of scripts and styles change with every build of the design, but the text stays. */
export const hash = html => createHash('sha256').update([/<title>[\s\S]*?<\/title>/, /<main[\s\S]*<\/main>/].map(part => part.exec(html)?.[0] ?? '').join('\n')
  .replace(/<(script|style)[\s\S]*?<\/\1>/g, '').replace(/\/_astro\/[^"') ]+/g, '').replace(/\sdata-astro-cid-\w+(="")?/g, '')).digest('hex').slice(0, 16);

if (process.argv[1]?.endsWith('page-hashes.mjs')) {
  const dist = join(root, 'dist'), listed = readFileSync(join(dist, 'sitemap-0.xml'), 'utf8');
  const pages = [...walk(dist)].map(f => posix(dist, f)).filter(f => f.endsWith('index.html')).map(f => f.replace(/index\.html$/, ''));
  save(join(dist, 'page-hashes.json'), JSON.stringify(Object.fromEntries(pages.filter(p => listed.includes(`/${p}</loc>`)).map(p => [p, hash(readFileSync(join(dist, p, 'index.html'), 'utf8'))])), null, 1) + '\n');
}
