import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
export const configPath = join(root, '../config/site.json');
export const config = JSON.parse(readFileSync(configPath, 'utf8'));
export const modPath = resolve(root, process.env.MOD_PATH ?? config.mod.path);

const git = (...args) => execFileSync('git', ['-C', modPath, ...args], { maxBuffer: 1 << 30 });

/** Extracts the pinned revision. Uncommitted changes in the mod checkout never reach the site. */
export function checkout(ref = config.mod.revision) {
  // For local previews only: a folder with the mod sources, taken as they are.
  if (process.env.MOD_SOURCE) return { revision: 'working-copy', path: resolve(process.env.MOD_SOURCE) };
  const revision = git('rev-parse', '--verify', '--end-of-options', `${ref}^{commit}`).toString().trim();
  const target = join(root, '.cache', 'mod', revision);
  if (!existsSync(join(target, '.complete'))) {
    rmSync(join(root, '.cache', 'mod'), { recursive: true, force: true });
    mkdirSync(target, { recursive: true });
    const archive = git('archive', '--format=tar', revision, 'Docs', 'Core', 'Modules', 'Compatibility', 'Build/Release', 'CREDITS.md', 'LICENSE', 'LICENSES');
    execFileSync('tar', ['-x', '-C', target], { input: archive });
    writeFileSync(join(target, '.complete'), '');
  }
  return { revision, path: target };
}

export function* walk(folder) {
  for (const entry of readdirSync(folder, { withFileTypes: true }).sort((a, b) => (a.name < b.name ? -1 : 1))) {
    const path = join(folder, entry.name);
    if (entry.isDirectory()) yield* walk(path);
    else yield path;
  }
}

export const posix = (from, to) => relative(from, to).replaceAll('\\', '/');

export function save(path, content) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, content);
}
