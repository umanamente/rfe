/** The problems of Project RimFactory Revived that the mod fixed, and the requests it built: one file for each in content/fixes. */
import order from '../../content/pages/fixes.json' with { type: 'json' };

const files = import.meta.glob('../../content/fixes/*.json', { eager: true, import: 'default' });
const all = Object.fromEntries(Object.entries(files).map(([path, fix]) => [path.split('/').pop().replace('.json', ''), fix]));

export const tracker = 'https://github.com/zymex22/Project-RimFactory-Revived/issues/';
/** The day when the state of the reports in the tracker was read. */
export const checked = '2026-12-29';
export const areas = { storage: 'Storage', belts: 'Belts and arms', production: 'Production', drones: 'Drones', mining: 'Mining', mods: 'Other mods', ui: 'Guide and menus', settings: 'Settings' };
export const slugs = [...order.reports, ...order.finds];
for (const slug of slugs) if (!all[slug]) throw Error(`content/pages/fixes.json names ${slug}, and content/fixes has no such file`);
for (const slug of Object.keys(all)) if (!slugs.includes(slug)) throw Error(`content/pages/fixes.json does not name content/fixes/${slug}.json`);

export const fix = slug => all[slug];
/** "2024-09-13" becomes "13 September 2024". */
export const day = date => new Date(date + 'T00:00:00Z').toLocaleDateString('en-GB', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });

/** A picture is named with its ending. A name without one is a film with a still picture. */
export const film = file => !file.includes('.');

/** Up to eight other entries, those of the same area first. */
export function related(slug) {
  const { area } = all[slug], others = slugs.filter(s => s !== slug).sort((a, b) => all[a].title.localeCompare(all[b].title));
  return [...others.filter(s => all[s].area === area), ...others.filter(s => all[s].area !== area)].slice(0, 8);
}

/** The short form of an entry for the lists of the page "What changed since Revived". */
function row(slug) {
  const f = all[slug], short = f.list ?? {};
  return {
    u: slug, n: f.issue, s: f.status, a: f.area === 'settings' ? areas.settings : f.area, v: f.since, t: short.title ?? f.title, g: f.trackerTitle,
    p: short.problem ?? f.problem, f: short.fix ?? f.fix, m: f.media && [f.media[0].file, f.media[0].text],
    l: (short.links ?? f.links)?.map(({ text, page }) => [text, page]), steam: f.steam,
  };
}
export const lists = () => ({ reports: order.reports.map(row), finds: order.finds.map(row), top: order.top });
