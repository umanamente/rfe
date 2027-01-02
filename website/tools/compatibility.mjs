import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const file = 'Docs/Gamers/Compatibility/mods.json';
// Release 1.4.0 predates the catalog. Keep its game assets pinned while publishing the first test results.
const firstCatalog = '524a71a23e2877ed6e7cb11748cb10b340ada95e';

export async function compatibility(mod, ask = steamBuilds) {
  const path = join(mod, file);
  if (existsSync(path)) return present(catalog(JSON.parse(readFileSync(path, 'utf8'))), ask);
  const response = await fetch('https://raw.githubusercontent.com/umanamente/rimfactory-evolved/' + firstCatalog + '/' + file);
  if (!response.ok) throw Error('Cannot read the first compatibility catalog. HTTP ' + response.status);
  return present(catalog(await response.json()), ask);
}

// Steam names the present build of every mod in one request without a key. A mod with a newer build than the tested
// one gets a note on the page. The site is still built when Steam gives no answer: the notes are then left out.
export async function steamBuilds(ids) {
  const fields = new URLSearchParams({ itemcount: ids.length });
  ids.forEach((id, n) => fields.set(`publishedfileids[${n}]`, id));
  try {
    const response = await fetch('https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/',
      { method: 'POST', body: fields, signal: AbortSignal.timeout(30000) });
    if (!response.ok) throw Error('HTTP ' + response.status);
    const items = (await response.json()).response.publishedfiledetails;
    return Object.fromEntries(items.filter(item => item.result === 1 && item.hcontent_file)
      .map(item => [item.publishedfileid, item.hcontent_file]));
  } catch (error) {
    console.warn('Steam gave no builds of the tested mods: ' + error.message);
    return {};
  }
}

export async function present(mods, ask) {
  const builds = mods.length ? await ask(mods.map(mod => mod.workshopId)) : {};
  return mods.map(mod => builds[mod.workshopId] ? { ...mod, latestManifestId: builds[mod.workshopId] } : mod);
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
