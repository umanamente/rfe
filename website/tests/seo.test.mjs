import assert from 'node:assert/strict';
import { test } from 'node:test';
import { changed } from '../../tools/publishing/indexnow.mjs';
import { alternates, finished, place, searchTitle, tags } from '../src/seo.js';
import { hash } from '../tools/page-hashes.mjs';

const read = list => ({ graph: JSON.parse(list.find(t => t.tag === 'script').content)['@graph'], find: key => list.find(t => (t.attrs.property ?? t.attrs.name) === key)?.attrs.content });

test('titles name the game and the mod', () => {
  assert.match(searchTitle('', 'x'), /^RimFactory Evolved: .*RimWorld \d/);
  assert.equal(searchTitle('guide/drills', 'Mines and drills'), 'Mines and drills in RimWorld: live demo · RimFactory Evolved');
  assert.equal(searchTitle('devices/a/b', 'conveyor belt'), 'Conveyor belt in RimWorld · RimFactory Evolved');
  assert.equal(searchTitle('help/faq', 'Questions'), 'Questions · RimFactory Evolved for RimWorld');
  assert.equal(searchTitle('decisions/a', 'Belts'), 'Belts · RimFactory Evolved');
});

test('the day of an article is the last one of its work', () => {
  assert.equal(finished('16–19 December'), '2026-12-19');
  assert.throws(() => finished('soon'));
});

test('a page tells where it stands, and text cannot end the script', () => {
  const { graph, find } = read(tags({ page: 'help/tutorials/mining', title: 'Mining </script>', description: 'About mines.' }));
  assert.deepEqual(graph[0].itemListElement.map(i => i.name), ['RimFactory Evolved', 'Player guide', 'Tutorials', 'Mining </script>']);
  assert.ok(!tags({ page: 'help/x', title: '</script>' }).find(t => t.tag === 'script').content.includes('<'));
  assert.equal(find('og:description'), 'About mines.');
  assert.equal(place('/rfe/help/faq/'), 'help/faq');
  assert.equal(place('/rfe/'), '');
});

test('Latin America gets codes that Google knows', () => {
  const list = alternates([['en', 'r'], ['es-419', 'r/es-419']]);
  assert.ok(!list.some(([code]) => code === 'es-419'));
  assert.deepEqual(list.at(-1), ['x-default', 'r']);
});

test('only pages with another text are announced', () => {
  const page = (text, style) => `<title>a</title><link href="/rfe/_astro/${style}.css"><main><img src="/rfe/_astro/${style}.webp">${text}</main>`;
  assert.equal(hash(page('a', 1)), hash(page('a', 2)));
  assert.notEqual(hash(page('a', 1)), hash(page('b', 1)));
  assert.deepEqual(changed({ a: 1, b: 1, gone: 1 }, { a: 1, b: 2, c: 1 }), ['b', 'c', 'gone']);
});
