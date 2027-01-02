import test from 'node:test';
import assert from 'node:assert/strict';
import { result } from '../src/compatibility.mjs';
import { catalog, present, withoutTable } from '../tools/compatibility.mjs';

const build = { game: '1.7', version: '1.4.0' };
const mod = { name: 'One', packageId: 'demo.one', workshopId: '19',
  steamUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=19', tests: [] };
const run = { rimWorldVersion: '1.7.5041 rev1065', rfeVersion: '1.4.0', modVersion: null,
  workshopManifestId: '755245089483905288', status: 'compatible', testedFeatures: ['Counting steel'] };

test('a mod needs neither classification to appear and be searchable', () => {
  const [entry] = catalog({ schemaVersion: 1, mods: [mod] });
  assert.equal(result(entry, build).status, 'untested');
  const row = result({ ...entry, tests: [run] }, build);
  assert.equal(row.game, '1.7');
  assert.equal(row.warning, '');
  assert.match(row.search, /demo\.one/);
  assert.match(row.search, /counting steel/);
});

test('keep previous checks and flag a different game, release or Workshop build separately', () => {
  const changed = { ...run, status: 'incompatible', featureIncluded: true };
  const history = { ...mod, tests: [run, changed] };
  const row = result(history, build);
  assert.equal(row.status, 'incompatible');
  assert.equal(row.latest.featureIncluded, true);
  assert.equal(row.tests[0].status, 'compatible');
  assert.equal(result(history, { ...build, game: '1.8' }).warning, 'Older game version');
  assert.equal(result(history, { ...build, version: '1.5.0' }).warning, 'Retest needed');
  assert.equal(result({ ...history, latestManifestId: '755245089483905289' }, build).warning, 'New build on Steam since this test');
  assert.equal(result({ ...history, latestManifestId: history.tests.at(-1).workshopManifestId }, build).warning, '');
  assert.equal(result(history, build).check, 'feature');
  assert.equal(result({ ...history, tests: [{ ...history.tests.at(-1), coverage: 'smoke' }] }, build).check, 'smoke');
  assert.throws(() => result({ ...history, tests: [{ ...history.tests.at(-1), coverage: 'guess' }] }, build), /kind of check/);
});

test('reject duplicate Workshop listings and links to another listing', () => {
  assert.throws(() => catalog({ schemaVersion: 1, mods: [mod, mod] }));
  assert.throws(() => catalog({ schemaVersion: 1, mods: [{ ...mod, workshopId: '2' }] }));
});

test('keep old guides intact and substitute the interactive list once the guide has a generated table', () => {
  const next = '## Other mods\n\nHelp';
  const table = '## Tested mods\n\n<!-- tested-mods:start -->\nTable\n<!-- tested-mods:end -->\n\n';
  assert.equal(withoutTable(next), next);
  assert.equal(withoutTable('Intro\n\n' + table + next), 'Intro\n\n' + next);
  assert.equal(withoutTable('Intro\n\n' + table), 'Intro\n\n');
});

test('the present build on Steam is added when Steam names one', async () => {
  const other = { ...mod, workshopId: '20', steamUrl: mod.steamUrl.replace('19', '20') };
  const asked = [];
  const mods = await present([mod, other], async ids => { asked.push(ids); return { 19: '7' }; });
  assert.deepEqual(asked, [['19', '20']]);
  assert.equal(mods[0].latestManifestId, '7');
  assert.equal('latestManifestId' in mods[1], false);
  assert.deepEqual(await present([], () => assert.fail('Nothing to ask')), []);
});
