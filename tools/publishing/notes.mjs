/**
 * Copies the release notes of the mod to content/releases/. The mod keeps them in Docs/ReleaseNotes of its branch develop, where translations
 * and corrections arrive after the release too. A version that has no tag yet is a draft and stays there.
 *   notes.mjs <folder with a clone of the mod>
 */
import { execFileSync } from 'node:child_process';
import { mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { newer } from './release.mjs';

/** The files of all released versions, and the list of versions with the newest first. */
export function released(git, branch) {
  const dates = new Map(git('for-each-ref', '--format=%(refname:short) %(creatordate:short)', 'refs/tags').split('\n').map(line => line.split(' ')));
  const files = git('ls-tree', '-r', '--name-only', branch, 'Docs/ReleaseNotes/').split('\n')
    .map(path => /^Docs\/ReleaseNotes\/(\d+\.\d+\.\d+)\/(notes|translations\/[a-z]+)\.md$/.exec(path)).filter(found => found && dates.has('v' + found[1]));
  const versions = [...new Set(files.filter(f => f[2] === 'notes').map(f => f[1]))].sort((a, b) => newer(a, b) ? -1 : 1);
  return {
    versions: versions.map(version => ({ version, date: dates.get('v' + version) })),
    files: files.filter(f => versions.includes(f[1])).map(f => ({ name: `${f[1]}/${f[2]}.md`, text: git('show', `${branch}:${f[0]}`) })),
  };
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [mod, ...rest] = process.argv.slice(2);
  if (!mod || rest.length) throw Error('Usage: notes.mjs <folder with a clone of the mod>');
  const { versions, files } = released((...args) => execFileSync('git', ['-C', resolve(mod), ...args], { encoding: 'utf8', maxBuffer: 1 << 28 }), 'origin/develop');
  const target = fileURLToPath(new URL('../../content/releases', import.meta.url));
  rmSync(target, { recursive: true, force: true });
  mkdirSync(target, { recursive: true });
  writeFileSync(join(target, 'versions.json'), JSON.stringify(versions, null, 1) + '\n');
  for (const { name, text } of files) {
    mkdirSync(dirname(join(target, name)), { recursive: true });
    writeFileSync(join(target, name), text);
  }
  console.log(`${versions.length} releases with ${files.length} texts.`);
}
