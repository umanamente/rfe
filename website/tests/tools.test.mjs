import assert from 'node:assert/strict';
import { test } from 'node:test';
import { links, parse, route } from '../../tools/import/documentation/markdown.mjs';
import { markdown } from '../tools/directory.mjs';
import { convert, expand, programs } from '../tools/shaders.mjs';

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

const shader = files => name => files[name];

test('includes keep the original file and line for errors', () => {
  const { text, sources } = expand('a.frag.glsl', shader({ 'a.frag.glsl': 'one\n#include "b.glsl"\nthree', 'b.glsl': 'two' }));
  assert.equal(text, 'one\n#line 1 1\ntwo\n#line 3 0\nthree');
  assert.deepEqual(sources, ['a.frag.glsl', 'b.glsl']);
  assert.throws(() => expand('a.glsl', shader({ 'a.glsl': '#include "a.glsl"' })), /cycle/);
  assert.throws(() => expand('a.glsl', shader({ 'a.glsl': '#include "no.glsl"' })), /not found/);
});

test('bindings, instances and numbers become GLSL ES 3.00', () => {
  const source = `#version 450
layout(std430,set=2,binding=2) readonly buffer _Data { vec4 info[]; };
layout(set=2,binding=0) uniform MaterialUniforms { float _Speed; // @default = 2.0
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=1) flat out float tier;
void main() { float a[2] = float[2](1, 2); gl_Position = info[gl_InstanceIndex]; }`;
  const { code, interfaces, stage } = convert('x.vert.glsl', shader({ 'x.vert.glsl': source }));
  assert.equal(stage, 'vertex');
  assert.match(code, /^#version 300 es\n/);
  assert.match(code, /layout\(std140\) uniform _Data \{ vec4 info\[960\]; \}/);
  assert.match(code, /\nuniform sampler2D _MainTex;/);
  assert.match(code, /layout\(location=0\) in vec3 inPosition;/);
  assert.match(code, /\nflat out float tier;/);
  assert.match(code, /float\[2\]\(1\.0, 2\.0\)/);
  assert.match(code, /info\[gl_InstanceID\]/);
  assert.deepEqual(interfaces.blocks[1].fields, [{ type: 'float', name: '_Speed', default: '2.0' }]);
  assert.deepEqual(interfaces.attributes, [{ location: 0, type: 'vec3', name: 'inPosition', semantic: 'Position' }]);
});

test('unsupported storage images are refused, comments are not', () => {
  assert.throws(() => convert('x.frag.glsl', shader({ 'x.frag.glsl': '#version 450\nvoid main(){ imageStore(a,b,c); }' })), /imageStore/);
  convert('x.frag.glsl', shader({ 'x.frag.glsl': '#version 450\n// shared by both\nvoid main(){}' }));
});

test('a program without a vertex stage uses the engine stage', () => {
  const [program] = programs('<Defs><ShaderDef><defName>A</defName><shaderProgram><fragmentShaderFileName>A.frag.glsl</fragmentShaderFileName><transparent>true</transparent></shaderProgram></ShaderDef></Defs>', 'a.xml');
  assert.deepEqual(program, { defName: 'A', vertex: null, fragment: 'A.frag.glsl', state: { transparent: 'true' }, file: 'a.xml' });
});
