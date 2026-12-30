import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { test } from 'node:test';
import { descriptions, fill, folders, limit, pages, size } from '../tools/publishing/steam.mjs';

const read = path => readFileSync(new URL('../' + path, import.meta.url), 'utf8');
const config = JSON.parse(read('config/site.json')), site = `${config.site}${config.base}/`;

test('a line without its text is left out, and a forgotten text stops the build', () => {
  const template = '{{a}}\n\n[b]{{b}}[/b]{{gap}}{{c}}\n\n{{d}}\n';
  assert.equal(fill(template, { a: '1', b: '2', c: '3', d: '4' }, 'german'), '1\n\n[b]2[/b] 3\n\n4');
  assert.equal(fill(template, { a: '1', b: '2', c: '3', d: '4' }, 'japanese'), '1\n\n[b]2[/b]3\n\n4');
  assert.equal(fill(template, { a: '1', b: '', c: '3', d: '4' }, 'german'), '1\n\n4');
  assert.throws(() => fill(template, { a: '1', b: '2', c: '3' }, 'german'), /german has no text "d"/);
  assert.throws(() => fill(template, { a: '1', b: '2', c: '3', d: '4', e: '5' }, 'german'), /does not use: e/);
});

for (const page of Object.keys(pages)) test(`every language of the page "${page}" opens its own form on Steam`, () => {
  const numbers = descriptions(page).map(d => d.number);
  assert.ok(numbers.every(Number.isInteger));
  assert.equal(new Set(numbers).size, numbers.length);
});

test('Steam counts bytes, and line breaks twice', () => assert.equal(size('ж\na'), 5));

test('the descriptions have the same languages as the plates', () => {
  const languages = Object.keys(folders).sort();
  assert.deepEqual(Object.keys(JSON.parse(read('publications/steam-workshop/plates/texts.json'))).sort(), languages);
  const files = readdirSync(new URL('../publications/steam-workshop/descriptions/', import.meta.url)).filter(f => f.endsWith('.json'));
  assert.deepEqual(files.map(f => f.slice(0, -5)).sort(), languages);
});

test('the page of Classic Look has a title and headings that fit in every language', () => {
  const folder = 'publications/steam-workshop/classic/', files = readdirSync(new URL('../' + folder, import.meta.url)).filter(f => f.endsWith('.json'));
  assert.deepEqual(files.map(f => f.slice(0, -5)).sort(), Object.keys(pages.classic).sort());
  const keys = Object.keys(JSON.parse(read(folder + 'english.json')));
  for (const file of files) {
    const texts = JSON.parse(read(folder + file));
    assert.deepEqual(Object.keys(texts), keys, file);
    assert.equal(texts.title, 'RimFactory Evolved: Classic Look', file);
  }
});

for (const page of Object.keys(pages)) for (const { language, text, size: bytes } of descriptions(page)) test(`the ${language} text of the page "${page}" fits, and its links and tags are whole`, () => {
  assert.ok(bytes < limit, `${bytes} bytes, Steam takes less than ${limit}`);
  assert.doesNotMatch(text, /\{\{|\}\}|\r/);
  for (const [, picture] of text.matchAll(/\[img\](.*?)\[\/img\]/g)) {
    assert.ok(picture.startsWith(site) && existsSync(new URL('../website/public/' + picture.slice(site.length), import.meta.url)), `No picture ${picture}`);
  }
  for (const [, link] of text.matchAll(/\[url=(.*?)\]/g)) {
    if (link.startsWith(site)) assert.ok(config.permanent.includes(link.slice(site.length) + '/'), `${link} is not in "permanent" of config/site.json`);
  }
  const open = [];
  for (const [, end, tag] of text.matchAll(/\[(\/?)(\w+)(?:=[^\]]*)?\]/g)) {
    if (end) assert.equal(open.pop(), tag, `[/${tag}] closes nothing`);
    else open.push(tag);
  }
  assert.deepEqual(open, []);
});
