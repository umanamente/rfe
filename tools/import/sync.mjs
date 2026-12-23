/** Refresh all derived inputs from one committed mod revision. */
import { checkout, config, configPath, save } from '../../website/tools/lib.mjs';

const [ref, ...rest] = process.argv.slice(2).filter(a => a !== '--texts'); // --texts leaves the scenes as they are
if (rest.length || ref?.startsWith('-')) throw new Error('Usage: node tools/import/sync.mjs [mod-commit] [--texts]');
const previous = config.mod.revision;
const { revision } = checkout(ref);
config.mod.revision = revision;

// The importer and the scenes use the same in-memory configuration and the same Git snapshot.
await import('../../website/tools/import.mjs');
if (!process.argv.includes('--texts')) await import('../../website/tools/build-live.mjs');

if (!process.exitCode && ref && revision !== previous) {
  save(configPath, JSON.stringify(config, null, 2) + '\n');
  console.log('Updated the mod revision in config/site.json to ' + revision);
}
