import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readingOrder } from '../tools/decision-order.mjs';
import order from '../../config/decision-order.json' with { type: 'json' };

const records = (...slugs) => slugs.map(slug => ({ route: 'decisions/' + slug }));
const index = [
  { name: 'Other', records: records('new', 'later') },
  { name: 'Mining and power', records: records('glow', 'drill', 'battery') },
  { name: 'Wagons', records: records('steering') },
];
const ranks = { subjects: ['wagons', 'mining-and-power'], recommended: ['drill', 'absent', 'steering', 'glow'] };

test('subject view follows the reading order inside each original subject', () => {
  const result = readingOrder(index, ranks);
  assert.deepEqual(result.map(s => s.id), ['wagons', 'mining-and-power', 'other']);
  assert.deepEqual(result.map(s => s.records.map(r => r.rank)), [[2], [1, 3, 6], [4, 5]]);
  assert.equal(result[1].records[0].route, 'decisions/drill');
  assert.equal(index[1].records[0].route, 'decisions/glow');
});

test('the order works with other releases and appends new stories without leaving gaps', () => {
  const all = readingOrder(index, ranks).flatMap(g => g.records).sort((a, b) => a.rank - b.rank);
  assert.deepEqual(all.map(r => r.route), records('drill', 'steering', 'glow', 'new', 'later', 'battery').map(r => r.route));
  assert.deepEqual(all.map(r => r.rank), [1, 2, 3, 4, 5, 6]);
});

test('the site configuration ranks each subject and story at most once', () => {
  assert.doesNotThrow(() => readingOrder(index, order));
  for (const key of ['subjects', 'recommended']) {
    assert.throws(() => readingOrder(index, { ...order, [key]: ['a', 'a'] }), /Duplicate/);
  }
});
