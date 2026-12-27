import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { links, route, unlink } from '../tools/import/documentation/markdown.mjs';
import { libraryMedia, sourceOf } from '../tools/import/documentation/media.mjs';

const adr = 'Docs/maintainers/ADR/0010-example.md';
const index = 'Docs/maintainers/ADR/README.md';
const history = 'Docs/maintainers/History/README.md';
const repo = 'https://github.com/example/promo';
const commit = 'f'.repeat(40);
const png = repo + '/blob/' + commit + '/assets/artwork/print.png';

test('index, history and new records have separate, predictable routes', () => {
  assert.equal(route(adr), 'decisions/0010-example');
  assert.equal(route(index), 'decisions');
  assert.equal(route(history), 'history');
  const result = links('[More](../ADR/0010-example.md#context)', history, new Set([adr]), 'MOD', undefined, '/preview');
  assert.equal(result, '[More](/preview/decisions/0010-example/#context)');
  assert.equal(links('[More](../ADR/0010-example.md)', history, new Set([adr]), 'MOD', undefined, ''), '[More](/decisions/0010-example/)');
});

test('the image and full-size link identify the same pinned Git object', () => {
  const expected = { file: 'assets/artwork/print.png', revision: commit };
  assert.deepEqual(sourceOf(png + '?raw=true', adr, [repo]), expected);
  assert.deepEqual(sourceOf(png, history, [repo]), expected);
  assert.deepEqual(sourceOf(png, adr, ['https://github.com/example/new', repo]), expected);
  assert.equal(sourceOf('https://example.com/picture.png', adr, [repo]), null);
  assert.equal(sourceOf('../../../Modules/A/Code.cs', adr, [repo]), null);
});

test('missing pins and paths outside the media trees fail during import', () => {
  for (const bad of [png.replace(commit, 'main'), png.replace('/assets/', '/.local/'), png.replace('artwork/', '../'),
    png.replace('print.png', 'foo.exe'), '../../../.local/profile.png', '../../../../outside.png']) {
    assert.throws(() => sourceOf(bad, adr, [repo]), bad);
  }
});

test('an existing mod texture is exported once even if several articles use it', async t => {
  const tmp = mkdtempSync(join(tmpdir(), 'rimfactory-media-'));
  t.after(() => rmSync(tmp, { recursive: true, force: true }));
  const output = join(tmp, 'library');
  const media = libraryMedia({ mod: tmp, output, cache: join(tmp, 'cache'), base: '/preview', repositories: [repo] });
  const relative = '../../../Modules/A/belt.svg';
  assert.deepEqual(sourceOf(relative, adr, [repo]), { file: 'Modules/A/belt.svg' });
  assert.throws(() => media.resolve(relative, adr), /ENOENT/);
  mkdirSync(join(tmp, 'Modules/A'), { recursive: true });
  writeFileSync(join(tmp, 'Modules/A/belt.svg'), 'fixture');
  const url = media.resolve(relative, adr);
  assert.equal(url, media.resolve(relative, history));
  assert.equal(media.outputs.size, 1);
  await media.finish();
  assert.equal(readFileSync(join(tmp, url.slice('/preview/'.length)), 'utf8'), 'fixture');
});

test('pictures become smaller, films become players and links to site code stay', async t => {
  const tmp = mkdtempSync(join(tmpdir(), 'rimfactory-media-'));
  t.after(() => rmSync(tmp, { recursive: true, force: true }));
  mkdirSync(join(tmp, 'Docs'));
  writeFileSync(join(tmp, 'Docs/plot.svg'), '<svg width="1600" height="900"></svg>');
  writeFileSync(join(tmp, 'Docs/a.png'), 'original');
  const fake = data => ({ resize: () => fake(data), webp: () => fake(data), metadata: async () => ({ width: 1600, height: 900 }), toFile: async path => writeFileSync(path, 'web') });
  const media = libraryMedia({ mod: tmp, output: join(tmp, 'out'), cache: join(tmp, 'cache'), base: '', repositories: [repo], sharp: fake });
  const url = media.resolve('a.png', 'Docs/page.md');
  assert.match(url, /^\/library\/[0-9a-f]{12}\/a\.webp$/);
  assert.deepEqual(await media.finish(), { files: 1, before: 8, after: 3 });
  assert.equal(media.present(`![A "belt"](${url})`), `<a href="${url}"><img src="${url}" alt="A &quot;belt&quot;" loading="lazy" width="1600" height="900"></a>`);
  const plot = media.resolve('plot.svg', 'Docs/page.md');
  await media.finish();
  assert.match(media.present(`![A plot](${plot})`), /plot\.svg" alt="A plot" loading="lazy" width="1600" height="900"/);
  assert.match(media.present(`[![Film](${url})](https://youtu.be/abcdefghi-1)`), /^<iframe src="https:\/\/www\.youtube-nocookie\.com\/embed\/abcdefghi-1\?rel=0" title="Film" [^>]+><\/iframe>$/);
  assert.equal(sourceOf(`${repo}/blob/${commit}/assets/videos/a.mp4`, adr, [repo]).file, 'assets/videos/a.mp4');
  assert.equal(sourceOf(`${repo}/blob/${commit}/website/tools/shaders.mjs`, adr, [repo]), null);
});

test('a private mod leaves the words of its links and no address', () => {
  assert.equal(unlink('See [the `Core` folder](@@/tree/Core), [rules [2]](@@/blob/a.md#x) and [site](/guide/).', '@@'), 'See the `Core` folder, rules [2] and [site](/guide/).');
  assert.equal(unlink('[a](https://h/mod-promo/x) [b](https://h/mod/x) [c](https://h/mod)', 'https://h/mod'), '[a](https://h/mod-promo/x) b c');
});

test('a picture from an older history comes from the current files', async t => {
  const tmp = mkdtempSync(join(tmpdir(), 'rimfactory-media-'));
  t.after(() => rmSync(tmp, { recursive: true, force: true }));
  mkdirSync(join(tmp, 'assets'));
  writeFileSync(join(tmp, 'assets/a.svg'), 'current');
  const media = libraryMedia({ promo: tmp, mod: tmp, output: join(tmp, 'out'), cache: join(tmp, 'cache'), base: '', repositories: [repo] });
  const url = media.resolve(`${repo}/blob/${commit}/assets/a.svg?raw=true`, adr);
  await media.finish();
  assert.equal(readFileSync(join(tmp, 'out', url.slice('/library/'.length)), 'utf8'), 'current');
});
