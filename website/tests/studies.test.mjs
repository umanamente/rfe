import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readdirSync } from 'node:fs';
import { insertStudy, placements } from '../tools/studies.mjs';

test('each simulation belongs to exactly one article', () => {
  const files = readdirSync(new URL('../src/decisions/studies/', import.meta.url)).filter(f => f.endsWith('.js'));
  assert.deepEqual(files.sort(), Object.keys(placements).map(slug => slug + '.js').sort());
});

test('a simulation leaves the whole figure, caption and following paragraph readable without scripts', () => {
  const figure = '<figure data-figure="handoff-flow">\n<video></video>\n<figcaption>A belt</figcaption>\n</figure>';
  const body = 'Before\n\n' + figure + '\n\nAfter\n';
  const result = insertStudy('two-ticks-at-every-joint', body);
  const slot = '<div class="panel" id="interactive" data-study="two-ticks-at-every-joint" data-pagefind-ignore hidden></div>';
  assert.equal(result, body.replace('\n\nAfter', '\n\n' + slot + '\n\nAfter'));
  assert.equal(insertStudy('unrelated-story', body), body);
  assert.throws(() => insertStudy('two-ticks-at-every-joint', 'No figure'), /exactly one diagram position/);
  assert.throws(() => insertStudy('two-ticks-at-every-joint', body + '\n' + body), /exactly one diagram position/);
});

test('a table keeps all its rows and the diagram appears outside the table', () => {
  const table = '| Active | Result |\n| --- | --- |\n| Lite | Warning |';
  const body = insertStudy('two-factories-enabled', table + '\n\nMore.');
  assert.ok(body.startsWith(table + '\n\n<div '));
  assert.ok(body.endsWith('</div>\n\nMore.\n'));
});

test('a simulation at the end is a separate block even with trailing blank lines', () => {
  assert.match(insertStudy('the-wagon-drone-bay', 'Return home.\n\n'), /^Return home\.\n\n<div [^\n]+<\/div>\n$/);
});
