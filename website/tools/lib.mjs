import { readFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { checkout as extract } from 'rfe-pack-studio/files';

export { posix, save, walk } from 'rfe-pack-studio/files';

export const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
export const configPath = join(root, '../config/site.json');
export const config = JSON.parse(readFileSync(configPath, 'utf8'));
export const modPath = resolve(root, process.env.MOD_PATH ?? config.mod.path);

/** Extracts the pinned revision. Uncommitted changes in the mod checkout never reach the site. */
export const checkout = (revision = config.mod.revision) => extract({ repository: modPath, revision, cache: join(root, '.cache/mod') });
