import assert from 'node:assert/strict';
import { test } from 'node:test';
import { panels, place } from '../tools/panels.mjs';

const file = '<!-- decision-figure: a.png -->\n<figure>one\n\n<figcaption>{{caption}}</figcaption></figure>\n\n<!-- decision-widget: widget-1 -->\n<div>two</div>\n';
const text = 'Start.\n\n<!-- decision-figure: a.png -->\n\n![A](/a.webp)\n![B](/b.webp)\n\n*Two **bold** [states](/x/).*\n\nMiddle.\n\n<!-- decision-widget: widget-1 -->\n\n<!-- decision-figure: c.png -->\n\n![C](/c.webp)\n\n*Plain.*\n';

test('panels take the place of their marks and keep the caption of the article', () => {
  const result = place(text, panels(file), 'story');
  assert.ok(result.includes('<div class="panel story" data-pagefind-ignore>\n<figure>one\n<figcaption>Two <b>bold</b> <a href="/x/">states</a>.</figcaption></figure>\n</div>'));
  assert.ok(result.includes('Middle.\n\n<div class="panel story" data-pagefind-ignore>\n<div>two</div>\n</div>'));
  assert.ok(result.includes('![C](/c.webp)\n\n*Plain.*') && !result.includes('/b.webp'));
});

test('a panel without a mark stops the build', () => {
  assert.throws(() => place('Nothing here.\n', panels(file), 'story'), /story: no place in the text for figure a.png, widget widget-1/);
});
