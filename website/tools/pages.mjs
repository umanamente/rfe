/** Builds the guide pages: puts the numbers of the mod into the article text. Usage: pages.mjs <output> [--list] */
import { cpSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { checkout, root } from './lib.mjs';
import { numbers } from './numbers.mjs';

export function fill(html, read) {
  const missing = [];
  let article = '';
  const text = html.split('\n').map((line, i) => {
    article = line.match(/class="[^"]*\bon-(\w+)/)?.[1] ?? article;
    return line.replace(/\{\{(.*?)\}\}/g, (all, reference) => {
      try { return read(reference); } catch (error) { missing.push(`line ${i + 1}, article "${article}": ${error.message}`); return all; }
    });
  }).join('\n');
  if (missing.length) throw Error(`The articles name numbers that the mod does not have:\n${missing.join('\n')}`);
  return text;
}

/** Numbers that still stand in the article text by hand. */
export function written(html) {
  const found = [];
  let article = '';
  html.split('\n').forEach((line, i) => {
    article = line.match(/<article class="text on-(\w+)/)?.[1] ?? article;
    if (!article || article === 'making') return;
    const text = line.replace(/\{\{.*?\}\}|<[^>]*>/g, ' ').replace(/Mk\.\s?I+|\bT[23]\b/g, '');
    if (/\d/.test(text)) found.push(`${article}, line ${i + 1}: ${text.trim().replace(/\s+/g, ' ').slice(0, 160)}`);
  });
  return found;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const source = join(root, 'prototypes/designs'), html = readFileSync(join(source, 'index.html'), 'utf8');
  if (process.argv.includes('--list')) console.log(written(html).join('\n'));
  else {
    const output = resolve(process.argv[2] ?? join(root, '.cache/designs'));
    mkdirSync(output, { recursive: true });
    writeFileSync(join(output, 'index.html'), fill(html, numbers(checkout().path)));
    for (const file of ['page.js', 'style.css', 'fonts.css']) cpSync(join(source, file), join(output, file));
    console.log(`Built the pages: ${html.match(/\{\{/g)?.length ?? 0} numbers from the mod, ${written(html).length} lines with numbers written by hand.`);
  }
}
