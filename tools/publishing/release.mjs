/**
 * The site follows the releases of the mod. A release is a tag such as v1.2.0 in the mod's repository.
 *   git ls-remote --tags <mod> | release.mjs find    prints tag= and revision= when the mod has a newer release than the site
 *   release.mjs set <tag> <revision>                 writes that release to config/site.json
 */
import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const path = fileURLToPath(new URL('../../config/site.json', import.meta.url));
const parts = version => /^v?(\d+)\.(\d+)\.(\d+)$/.exec(version)?.slice(1).map(Number);
export const newer = (a, b) => { const x = parts(a), y = parts(b), i = x.findIndex((n, k) => n !== y[k]); return i >= 0 && x[i] > y[i]; };

/** The newest release in the output of `git ls-remote --tags`, or null when the site already has it. Trial versions such as v1.2.0-rc1 do not count. */
export function find(list, current) {
  const tags = new Map();
  for (const line of list.split('\n')) {
    const [, commit, tag, peeled] = /^([0-9a-f]{40})\trefs\/tags\/(.+?)(\^\{\})?$/.exec(line) ?? [];
    if (tag && parts(tag) && (peeled || !tags.has(tag))) tags.set(tag, commit); // an annotated tag is followed by its commit
  }
  const [best] = [...tags].sort(([a], [b]) => newer(a, b) ? -1 : 1);
  return best && newer(best[0], current) ? { tag: best[0], revision: best[1] } : null;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [command, ...args] = process.argv.slice(2), config = JSON.parse(readFileSync(path, 'utf8'));
  if (command === 'find' && !args.length) {
    const release = find(readFileSync(0, 'utf8'), config.mod.version);
    if (release) console.log(`tag=${release.tag}\nrevision=${release.revision}`);
    else console.error(`The mod has no release after ${config.mod.version}.`);
  } else if (command === 'set' && args.length === 2 && parts(args[0]) && /^[0-9a-f]{40}$/.test(args[1])) {
    Object.assign(config.mod, { version: args[0].replace(/^v/, ''), revision: args[1] });
    writeFileSync(path, JSON.stringify(config, null, 2) + '\n');
  } else throw Error('Usage: release.mjs find | set <tag> <revision>');
}
