import assert from 'node:assert/strict';
import { test } from 'node:test';
import { links, parse, route } from '../../tools/import/documentation/markdown.mjs';
import { markdown } from '../tools/directory.mjs';

test('routes follow the audience folders', () => {
  assert.equal(route('Docs/Gamers/GettingStarted.md'), 'help/getting-started');
  assert.equal(route('Docs/Gamers/Devices/Storage/README.md'), 'devices/storage');
  assert.equal(route('Docs/Gamers/Devices/Storage/PRF_ItemSlide.md'), 'devices/storage/prf-item-slide');
  assert.equal(route('Docs/Gamers/Devices/README.md'), 'devices');
  assert.equal(route('Docs/AI/README.md'), null);
});

test('metadata and the title leave the page body', () => {
  const page = parse('---\ndefName: A\nrelated: [B, C]\nrequires: []\n---\n# Title\n\nText\n');
  assert.deepEqual(page, { fields: { defName: 'A', related: ['B', 'C'], requires: [] }, title: 'Title', summary: null, body: 'Text\n' });
  assert.deepEqual(parse('# A\n\n<!-- summary: Why: a story. -->\n\nText\n'), { fields: {}, title: 'A', summary: 'Why: a story.', body: 'Text\n' });
  assert.throws(() => parse('Text'), /heading/);
});

test('links stay inside the site or lead to the pinned revision', () => {
  const files = new Set(['Docs/Gamers/FAQ.md', 'Docs/Gamers/Devices/README.md', 'Docs/AI/README.md', 'Docs/Gamers/Tutorials/Mining.md']);
  const convertLink = link => links(`[x](${link})`, 'Docs/Gamers/Tutorials/Mining.md', files, 'REPO');
  assert.equal(convertLink('../FAQ.md#install'), '[x](../../faq/#install)');
  assert.equal(convertLink('../Devices/README.md'), '[x](../../../devices/)');
  assert.equal(convertLink('../../AI/README.md'), '[x](REPO/blob/Docs/AI/README.md)');
  assert.equal(convertLink('../../../Core'), '[x](REPO/tree/Core)');
  assert.equal(convertLink('https://example.com/a.md'), '[x](https://example.com/a.md)');
  assert.equal(links('```\n[x](../FAQ.md)\n```', 'Docs/Gamers/Tutorials/Mining.md', files, 'REPO'), '```\n[x](../FAQ.md)\n```');
});

test('an article with a live scene becomes plain Markdown', () => {
  const article = `<header>
  <h1>Arms</h1>
  <p class="lead">They move <b>items</b>.</p>
</header>
<controls><label>Power</label></controls>
<hint>Click.</hint>
<article>
  <h2>Models</h2>
  <figure><img src="a.webp" alt="Arm"><figcaption><b>Arm Mk.I</b><span>Slow &amp; cheap. See <a href="/rfe/guide/belts/" data-open="belts">Belts</a>.</span><button class="try" data-do="x=1">Try it</button></figcaption></figure>
  <table><thead><tr><th></th><th>Speed</th></tr></thead><tbody><tr><th>Arm</th><td>2</td></tr></tbody></table>
  <ol><li><b>Build it.</b> <button>Go</button></li><li>Wait.</li></ol>
  <dl><div><dt>It stops</dt><dd>No power.</dd></div></dl>
</article>`;
  assert.equal(markdown(article, 'https://x.y'), `# Arms

They move **items**.

## Models

- **Arm Mk.I**: Slow & cheap. See [Belts](https://x.y/rfe/guide/belts/).

| | Speed |
|---|---|
| Arm | 2 |

- **Build it.**
- Wait.
- **It stops**: No power.
`);
});
