import assert from 'node:assert/strict';
import { test } from 'node:test';
import { find, newer } from '../tools/publishing/release.mjs';

const [a, b, c] = ['a', 'b', 'c'].map(x => x.repeat(40));
test('versions are compared as numbers', () => {
  assert.ok(newer('v1.10.0', '1.9.9'));
  assert.ok(!newer('v1.0.0', '1.0.0'));
  assert.ok(!newer('v0.9.0', '1.0.0'));
});
test('the newest release is found with its commit', () => {
  const list = `${a}\trefs/tags/v1.9.0\n${b}\trefs/tags/v1.10.0\n${c}\trefs/tags/v1.10.0^{}\n${a}\trefs/tags/v2.0.0-rc1\n${a}\trefs/tags/backup\n`;
  assert.deepEqual(find(list, '0.0.0'), { tag: 'v1.10.0', revision: c });
  assert.equal(find(list, '1.10.0'), null);
  assert.equal(find('', '0.0.0'), null);
});
