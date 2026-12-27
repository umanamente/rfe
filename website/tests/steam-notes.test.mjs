import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const tool = fileURLToPath(new URL('../tools/steam_notes.py', import.meta.url));
const site = 'https://umanamente.github.io/rfe/', english = 'https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english';

/** The notes of version 1.2.0 with this text in German. The converter of the mod is replaced by one that changes nothing. */
function german(body) {
  const folder = mkdtempSync(join(tmpdir(), 'steam-notes-'));
  const put = (name, text) => { const file = join(folder, name); mkdirSync(dirname(file), { recursive: true }); writeFileSync(file, text); };
  put('mod/Build/Release/steam_text.py', 'def steam_text(text):\n    return text\n');
  put('mod/Build/Release/steam_languages.json', JSON.stringify({ german: { links: { more: 'Weiterlesen' } }, french: { links: { more: 'Lire' } } }));
  put('notes/versions.json', '[{"version":"1.2.0"},{"version":"1.1.0"}]');
  put('notes/1.2.0/translations/german.md', `[i]Siehe [url=${site}releases/1.2.0/]Englisch[/url].[/i]\n\nRimFactory Evolved 1.2.0\n\n${body}\n`);
  try { return JSON.parse(execFileSync('python3', [tool, join(folder, 'mod'), join(folder, 'notes')], { encoding: 'utf8' })); } finally { rmSync(folder, { recursive: true }); }
}

test('a translation starts with the version and leads to the English text on Steam', () => {
  const text = `RimFactory Evolved 1.2.0\n\n[i]Siehe [url=${english}]Englisch[/url].[/i]\n\n[h1]Größer[/h1]`;
  assert.deepEqual(german('[h1]Größer[/h1]'), { version: '1.2.0', languages: [{ steam: 'german', text, size: Buffer.byteLength(text) + 4 }] });
});

test('a text that is too long loses links and the last points, and leads to the whole text', () => {
  const points = [...Array(12).keys()].map(i => `[*]${i} ${'ж'.repeat(400)} [url=${site}guide/]Mehr[/url]`).join('\n');
  const [{ text, size }] = german(`[list]\n${points}\n[/list]\n\n[list]\n[*]Kurz\n[/list]`).languages;
  assert.ok(size < 8000 && size > 7000, `${size} bytes`);
  assert.ok(!text.includes('guide/') && text.includes('[*]0 ') && !text.includes('[*]11 ') && text.includes('[*]Kurz'));
  assert.ok(text.endsWith(`[/list]\n\n[url=${site}releases/#1.2.0]Weiterlesen[/url]`));
});
