import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const file = 'Docs/Gamers/Compatibility/mods.json';
// Release 1.4.0 predates the catalog. Keep its game assets pinned while publishing the first test results.
const firstCatalog = '524a71a23e2877ed6e7cb11748cb10b340ada95e';

export async function compatibility(mod) {
  const path = join(mod, file);
  if (existsSync(path)) return catalog(JSON.parse(readFileSync(path, 'utf8')));
  const response = await fetch('https://raw.githubusercontent.com/umanamente/rimfactory-evolved/' + firstCatalog + '/' + file);
  if (!response.ok) throw Error('Cannot read the first compatibility catalog. HTTP ' + response.status);
  return catalog(await response.json());
}

export function catalog(data) {
  if (data.schemaVersion !== 1 || !Array.isArray(data.mods)) throw Error('Unsupported compatibility catalog');
  const seen = new Set();
  for (const mod of data.mods) {
    if (seen.has(mod.workshopId) || !/^[1-9]\d*$/.test(mod.workshopId) ||
        mod.steamUrl !== 'https://steamcommunity.com/sharedfiles/filedetails/?id=' + mod.workshopId)
      throw Error('Invalid or duplicate Workshop listing for ' + mod.name);
    seen.add(mod.workshopId);
    for (const test of mod.tests) {
      if (![test.patch?.url, test.issueUrl, mod.sourceUrl, ...(test.dependencies ?? []).map(d => d.steamUrl)]
        .every(url => !url || /^https:\/\/[^\s]+$/.test(url))) throw Error('Invalid catalog link for ' + mod.name);
    }
  }
  return data.mods;
}

// The player guide includes a generated table for GitHub. The interactive catalog takes its place here.
export function withoutTable(body) {
  if (!body.includes('<!-- tested-mods:start -->')) return body;
  const start = body.indexOf('## Tested mods\n');
  const end = body.indexOf('<!-- tested-mods:end -->');
  if (start < 0 || end < start) throw Error('Missing tested mods section');
  const next = body.indexOf('\n## ', end);
  return body.slice(0, start) + (next < 0 ? '' : body.slice(next + 1));
}
