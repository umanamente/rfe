import assert from 'node:assert/strict';
import { test } from 'node:test';
import { figures, panels, place } from '../tools/panels.mjs';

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

test('pictures that follow each other stand in one row with their caption', () => {
  const about = url => ({ file: url.replace('.webp', '.png'), alpha: true });
  const result = figures(text, 'story', about);
  assert.ok(result.includes('<figure class="shots story series cols-2 cutout" data-figure="a">\n<div>\n![A](/a.webp)\n![B](/b.webp)\n</div>\n<figcaption>Two <b>bold</b> <a href="/x/">states</a>.</figcaption>\n</figure>\n\nMiddle.'));
  assert.ok(result.includes('<figure class="shots story single cutout" data-figure="c">'));
  assert.ok(figures('[![Film](/f.webp)](/f.mp4)\n\n*Caption.*\n', 'story', about).includes('class="shots story single film"'));
});

test('a bare mark never consumes the next widget or its Markdown fallback', () => {
  const found = panels('<!-- decision-widget: first -->\nOne\n<!-- decision-widget: next -->\nTwo');
  const result = place('<!-- decision-widget: first -->\n\nKeep this.\n\n<!-- decision-widget: next -->\n\n| Cell |\n| --- |\n\n<!-- /decision-widget -->\n\nEnd.', found, 'story');
  assert.match(result, /One[\s\S]*Keep this\.[\s\S]*Two[\s\S]*diagram-fallback[\s\S]*\| Cell \|/);
  assert.ok(result.endsWith('End.') && !result.includes('decision-widget'));
});

test('widgets can reuse the Markdown examples and films without copying them into the site', () => {
  const found = panels('<!-- decision-widget: choices -->\n<div>{{example}}</div>\n<!-- decision-figure: films -->\n<figure>{{pictures}}<figcaption>{{caption}}</figcaption></figure>');
  const result = place('<!-- decision-widget: choices -->\n\n**One**\n\nText\n\n<!-- /decision-widget -->\n\n<!-- decision-figure: films -->\n\n[![A](a.jpg)](a.mp4)\n\n[![B](b.jpg)](b.mp4)\n\n*Both.*', found, 'story');
  assert.ok(result.includes('<div>\n\n**One**\n\nText\n\n</div>'));
  assert.ok(result.includes('[![A](a.jpg)](a.mp4)\n[![B](b.jpg)](b.mp4)<figcaption>Both.</figcaption>'));
  assert.throws(() => place('<!-- decision-widget: choices -->', found, 'story'), /missing example/);
});
