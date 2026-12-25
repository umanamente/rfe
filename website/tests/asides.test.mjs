import assert from 'node:assert/strict';
import { test } from 'node:test';
import { asides } from '../tools/asides.mjs';

test('a quote below a paragraph becomes a note on a term', () => {
  const result = asides('Start.\n\nPut the [code](/x/) in order.\n\n> **Refactoring**\n>\n> Changing how it is built.\n\nEnd.\n', 'story');
  assert.ok(result.startsWith('Start.\n\n<div class="noted">\n\nPut the [code](/x/) in order.\n\n<aside class="term" aria-label="Programming term">\n<b>Refactoring</b>\n\nChanging how it is built.\n\n</aside>\n</div>\n\nEnd.'), result);
});

test('the letter keeps its paragraphs, the handwriting and the signature', () => {
  const result = asides('> **From the maintainer**\n>\n> One *Matrix*.\n>\n> Two.\n>\n> *By a human.*\n>\n> — Name\n\nText.\n', 'story');
  assert.ok(result.includes('One *Matrix*.\n\nTwo.\n\n</div>'), result);
  assert.ok(result.includes('<p class="hand">By a human.</p><p class="sign"><b>Name</b>'));
  assert.ok(result.endsWith('</section>\n\nText.\n'));
});

test('a quote without a title or a paragraph stops the build', () => {
  assert.throws(() => asides('Text.\n\n> Only a quote.\n', 'story'), /story: a quote needs/);
  assert.throws(() => asides('## Title\n\n> **Term**\n>\n> Text.\n', 'story'), /"Term" needs a paragraph/);
});
