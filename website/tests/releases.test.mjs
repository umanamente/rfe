import assert from 'node:assert/strict';
import { test } from 'node:test';
import { released } from '../../tools/publishing/notes.mjs';
import { choose, place } from '../src/releases/choose.mjs';
import { page } from '../tools/releases.mjs';

const site = 'https://x.y/rfe/';
const options = { address: site, base: '/rfe', known: new Set(['guide/arms', 'live/scenes/arms.webp', 'releases/1.1.0']) };
const english = `## Better arms

Arms do more.

> [!WARNING]
> Check the limits.

*The notes with a line on the left are for developers.*

### Highlights

**New jobs**\\
![New jobs](${site}live/scenes/arms.webp)\\
Open it. [Live demo](${site}guide/arms/) · [Behind the scenes](${site}decisions/gone/)

> \`Arm\` is new. abc1234

### Fixed

- **Arms** wait. [Film](https://youtu.be/x)

  > Saved as \`rfeArm\`.

- Belts turn.

### Only for developers

- Faster.
`;

test('players get no notes for developers, and links stay inside the site', () => {
  assert.deepEqual(page(english, '1.1.0', options), { title: 'Better arms', summary: 'Arms do more.', note: null, body: `<aside class="warning"><b>Warning</b>

Check the limits.

</aside>

## Highlights

**New jobs**\\
![](/rfe/live/scenes/arms.webp)\\
Open it. [Live demo](/rfe/guide/arms/) · Behind the scenes

## Fixed

- **Arms** wait. [Film](https://youtu.be/x)

- Belts turn.
` });
});

test('a translation keeps its note and the word for a warning', () => {
  const text = `<!-- English text 0a1b. Warning: Warnung -->\n*Aus dem [Englischen](${site}releases/1.1.0/).*\n\nRimFactory Evolved 1.1.0\n\n## Titel\n\nKurz.\n\n> [!WARNING]\n> Achtung.\n`;
  assert.deepEqual(page(text.replaceAll('\n', '\r\n'), '1.1.0', options), { title: 'Titel', summary: 'Kurz.', note: 'Aus dem [Englischen](/rfe/releases/1.1.0/).',
    body: '<aside class="warning"><b>Warnung</b>\n\nAchtung.\n\n</aside>\n' });
});

test('a reader gets the closest language', () => {
  const codes = ['en', 'de', 'es', 'es-419', 'pt', 'pt-BR', 'zh-CN', 'zh-TW', 'no'];
  for (const [wanted, code] of [['de-CH', 'de'], ['es', 'es'], ['es-ES', 'es'], ['es-MX', 'es-419'], ['pt-PT', 'pt'], ['pt-BR', 'pt-BR'], ['zh', 'zh-CN'], ['zh-Hant-HK', 'zh-TW'], ['nb-NO', 'no'], ['en-GB', 'en'], ['ar', 'en']])
    assert.equal(choose([wanted], codes), code, wanted);
  assert.equal(choose(['ar', 'de', 'en'], codes), 'de');
  assert.equal(place('1.1.0', 'pt-BR'), 'releases/1.1.0/pt-br/');
  assert.equal(place('1.1.0', 'en'), 'releases/1.1.0/');
});

test('only released versions are copied from the mod', () => {
  const files = ['1.2.0/notes.md', '1.10.0/notes.md', '1.10.0/commits.md', '1.10.0/translations/german.md', '2.0.0/notes.md', 'README.md'];
  const git = (command, ...rest) => command === 'for-each-ref' ? 'v1.2.0 2027-01-02\nv1.10.0 2027-02-03\n' : command === 'ls-tree' ? files.map(f => 'Docs/ReleaseNotes/' + f).join('\n') : rest[0];
  assert.deepEqual(released(git, 'develop'), {
    versions: [{ version: '1.10.0', date: '2027-02-03' }, { version: '1.2.0', date: '2027-01-02' }],
    files: ['1.2.0/notes.md', '1.10.0/notes.md', '1.10.0/translations/german.md'].map(name => ({ name, text: 'develop:Docs/ReleaseNotes/' + name })),
  });
});
