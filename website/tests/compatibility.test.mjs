import test from 'node:test';
import assert from 'node:assert/strict';
import { result } from '../src/compatibility.mjs';
import { catalog, withoutTable } from '../tools/compatibility.mjs';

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
  assert.equal(result({ ...history, latestManifestId: '755245089483905289' }, build).warning, 'Retest needed');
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
