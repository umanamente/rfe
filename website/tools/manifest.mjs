/** Lists every built file with its hash. Two builds of one revision must give the same result. */
import { createHash } from 'node:crypto';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { config, posix, root, save, walk } from './lib.mjs';

const dist = join(root, 'dist'), path = join(root, 'reports/manifest.json');
const files = Object.fromEntries([...walk(dist)].map(f => [posix(dist, f), createHash('sha256').update(readFileSync(f)).digest('hex')]));
const hash = createHash('sha256').update(JSON.stringify(files)).digest('hex');
if (process.argv.includes('--compare')) {
  if (!existsSync(path)) throw Error('No earlier manifest. Run this command without --compare first.');
  const old = JSON.parse(readFileSync(path, 'utf8')).files;
  const changed = [...new Set([...Object.keys(old), ...Object.keys(files)])].filter(f => old[f] !== files[f]);
  console.log(changed.length ? `Changed: ${changed.slice(0, 20).join(', ')}` : 'Identical build');
  process.exitCode = changed.length ? 1 : 0;
} else {
  save(path, JSON.stringify({ revision: config.mod.revision, base: config.base, hash, files }, null, 1) + '\n');
  console.log(`${Object.keys(files).length} files, ${hash.slice(0, 16)}`);
}
