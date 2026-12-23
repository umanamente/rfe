import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import test from 'node:test';
import { numbers } from '../tools/numbers.mjs';
import { devices, fill, nearest, split, written } from '../tools/guide.mjs';

function mod() {
  const folder = mkdtempSync(join(tmpdir(), 'mod-')), file = join(folder, 'Modules/A/Data/Defs/Things.xml');
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, `<Defs>
    <ThingDef><defName>Sprinkler</defName><label>sprinkler</label><size>(2,3)</size><specialDisplayRadius>12</specialDisplayRadius>
      <costList><Steel>1500</Steel><PRF_RoboticArm>2</PRF_RoboticArm></costList><researchPrerequisites><li>Water</li></researchPrerequisites>
      <comps><li Class="CompProperties_Power"><basePowerConsumption>1250</basePowerConsumption></li>
        <li Class="A.CompProperties_PowerWorkSetting"><floatrange_SpeedFactor>1~3.5</floatrange_SpeedFactor><powerPerStepSpeed>4000</powerPerStepSpeed><floatrange_Range>2~2</floatrange_Range></li></comps>
      <modExtensions><li Class="B.CultivatorDefModExtension"><TickFrequencyDivisor>50</TickFrequencyDivisor><GrowRate>2000</GrowRate></li></modExtensions></ThingDef>
    <ResearchProjectDef><defName>Water</defName><label>better water</label><baseCost>3000</baseCost></ResearchProjectDef></Defs>`);
  return folder;
}
const read = numbers(mod());

test('fields of a definition are written as in the articles', () => {
  const expected = { steel: '1,500', plasteel: 'none', 'arms|word': 'two', power: '1,250 W', topPower: '11,250 W', size: '2 × 3', cells: '6', range: '2 cells', research: 'Better water', round: '8.8 hours', visit: '48 minutes', 'boost|percent': '9%' };
  for (const [field, text] of Object.entries(expected)) assert.equal(read('Sprinkler.' + field), text, field);
  assert.equal(read('Water.points'), '3,000');
});
test('a missing field stops the build and names the article', () => {
  assert.throws(() => fill('<article>\n<p>{{Sprinkler.hp}}</p>', read, 'water'), /water\.html, line 2: \{\{Sprinkler\.hp\}\}: has no field statBases\/MaxHitPoints/);
  assert.throws(() => read('Sprinkler.nothing'), /is not a field/);
  assert.throws(() => read('Gone.power'), /not defined in the mod/);
});
test('numbers written by hand are listed', () => {
  assert.deepEqual(written('<article>\n<p>Mk.II needs {{Sprinkler.power}}</p>\n<p>It takes 5 days</p>', 'water'), ['water, line 3: It takes 5 days']);
});
test('an article file is split into the parts of its page', () => {
  const file = '<header>\n<h1>Water</h1><p class="lead">Wet <b>fields</b>.</p>\n</header>\n<controls></controls>\n<hint>Click.</hint>\n<article><img src="live/devices/A.webp"><a href="#belts">belt</a></article>';
  const page = split(file, 'water', '/base');
  assert.equal(page.lead, 'Wet fields.');
  assert.equal(page.article, '<img src="/base/live/devices/A.webp"><a href="/base/guide/belts/" data-open="belts">belt</a>');
  assert.throws(() => split(file.replace('#belts', '#gone'), 'water', ''), /water\.html links to an unknown article: gone/);
  assert.throws(() => split(file.replace('<hint>Click.</hint>', ''), 'water', ''), /no <hint> part/);
});
test('a device leads to the article that says the most about it', () => {
  const list = [{ id: 'a', html: 'PRF_X' }, { id: 'b', html: 'PRF_X PRF_X PRF_X_II' }];
  assert.deepEqual(devices(list, ['PRF_X', 'PRF_X_II', 'PRF_Y']), { PRF_X: 'b', PRF_X_II: 'b' });
});

test('a device without an article borrows one from its family, then from a related device', () => {
  const catalog = [{ defName: 'A', family: 'belt', guide: 'belts', related: [] }, { defName: 'B', family: 'table', guide: 'parts', related: [] }];
  assert.equal(nearest({ family: 'belt', related: ['B'] }, catalog), 'belts');
  assert.equal(nearest({ family: 'other', related: ['X', 'B'] }, catalog), 'parts');
  assert.equal(nearest({ family: 'other', related: [] }, catalog), null);
});
