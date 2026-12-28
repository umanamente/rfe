import assert from 'node:assert/strict';
import { test } from 'node:test';
import { beltPosition, paths, returnFlight, measurements } from '../src/decisions/positions.mjs';

test('crossing the edge changes the picture before the owner', () => {
  assert.equal(beltPosition(6.5).x, 11);
  assert.equal(beltPosition(10).owner, 0);
  assert.equal(beltPosition(10).x.toFixed(2), '11.27');
  assert.equal(beltPosition(12).owner, 0);
  assert.deepEqual(beltPosition(13), { tick: 13, owner: 1, centre: 11.5, x: 11.5 });
  assert.equal(beltPosition(26).owner, 2);
});

test('the CPU can complete a handoff between two displayed positions', () => {
  const between = beltPosition(12.5);
  assert.equal(between.tick, 13);
  assert.equal(between.owner, 1);
  assert.ok(between.x < between.centre);
  for (let frame = 1; frame <= 52; frame++) {
    const now = beltPosition(frame / 2);
    const prior = beltPosition((frame - 1) / 2);
    assert.ok(Math.abs(now.x - prior.x - 1 / 26) < 1e-12);
    assert.ok(now.tick >= frame / 2 && now.tick - frame / 2 < 1);
  }
});

test('direct return interpolates between cell centres and follows each turn', () => {
  const route = paths.wall;
  assert.deepEqual(returnFlight(route, 1.75), {
    current: [3, 1], next: [4, 1], fraction: 0.75, centre: [4.25, 1.5], arrived: false,
  });
  for (let i = 0; i <= 400; i++) {
    const state = returnFlight(route, i / 100);
    assert.notDeepEqual(state.centre.map(Math.floor), [4, 2]);
    assert.equal(state.arrived, i === 400);
  }
  assert.deepEqual(returnFlight(route, 4).centre, [5.5, 2.5]);
  assert.deepEqual(returnFlight(paths.clear, 1).centre, [4.5, 2.5]);
  assert.deepEqual(returnFlight(paths.clear, 2).centre, [5.5, 2.5]);
});

test('the charts consume the formatted numbers in the article table', () => {
  const [row] = measurements([['5,000', '1,343', '3.980 → 1.314', '0.141 → 0.194', '122.3 → 230.3']]);
  assert.equal(row.belts, 5000);
  assert.equal(row.loads * 120, 161160);
  assert.equal((row.cpu[0] - row.cpu[1]).toFixed(3), '2.666');
  assert.equal((row.gpu[1] - row.gpu[0]).toFixed(3), '0.053');
  assert.equal((row.fps[1] - row.fps[0]).toFixed(1), '108.0');
});
