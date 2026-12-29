/** What search engines and link previews read in the head of a page. Site.astro and Head.astro use it for every page of the site. */
import config from '../../config/site.json' with { type: 'json' };
import texts from '../../content/pages/search.json' with { type: 'json' };

const home = `${config.site}${config.base}/`;
const { name } = config;
export const film = { id: 'GdILytK4Ta0', title: 'RimFactory Evolved: Automate Your Colony', description: 'A colony in RimWorld becomes a working factory with the conveyors, machines, digital storage and drones of RimFactory Evolved.', date: '2026-12-24T03:15:00Z' };
/** Only these pages stand above others. */
const parents = { guide: 'Live Demos', devices: 'Device catalog', help: 'Player guide', 'help/tutorials': 'Tutorials', 'help/blueprints': 'Blueprints', decisions: 'Behind the Scenes', releases: 'Release notes', fixes: 'Fixed problems' };
const fill = text => text?.replaceAll('{game}', config.mod.game);
const capital = text => text[0].toUpperCase() + text.slice(1);

/** The part of an address below the base path, without slashes at the ends. */
export const place = pathname => pathname.slice(config.base.length).replace(/^\/|\/$/g, '');

/** The title in search results. It names the game, because most of our words, such as "Conveyors", mean something else without it. */
export function searchTitle(page, title) {
  const own = fill(texts[page]?.title), section = page.split('/')[0];
  if (own) return own.includes(name) ? own : `${own} · ${name}`;
  if (page !== section && (section === 'guide' || section === 'devices')) return `${capital(title)} in RimWorld${section === 'guide' ? ': live demo' : ''} · ${name}`;
  return `${title} · ${name}${section === 'help' ? ' for RimWorld' : ''}`;
}

/** "16–19 December" becomes 2026-12-19, the day when the article was finished. */
export function finished(text) {
  const found = /(\d+) (\w+)$/.exec(text), time = found ? Date.parse(`${found[0]} 2026 UTC`) : NaN;
  if (Number.isNaN(time)) throw Error(`Unknown date of an article: ${text}`);
  return new Date(time).toISOString().slice(0, 10);
}

const thing = (type, fields) => ({ '@type': type, ...fields });
const author = thing('Person', { name: 'Umanamente', url: 'https://github.com/umanamente' });
const mod = () => thing('SoftwareApplication', {
  '@id': home + '#mod', name, url: home, description: fill(texts[''].description), image: home + 'branding/share.jpg',
  disambiguatingDescription: 'A separate mod for RimWorld, based on Project RimFactory Revived 3.0.0.',
  applicationCategory: 'GameApplication', operatingSystem: 'Windows, macOS, Linux', softwareVersion: config.mod.version, softwareRequirements: `RimWorld ${config.mod.game}, Harmony`,
  downloadUrl: config.mod.steam, sameAs: [config.mod.steam, config.mod.repository], isAccessibleForFree: true, offers: thing('Offer', { price: 0, priceCurrency: 'USD' }), author,
  isBasedOn: thing('SoftwareApplication', { name: 'Project RimFactory Revived', url: 'https://github.com/zymex22/Project-RimFactory-Revived' }),
});

/**
 * All tags of one page. `image` is a path below the base with its size, `date` marks an article, `canonical` is another page
 * with the same text, and `languages` lists the translations as [code, page]. `search` is a title for search results in the words of somebody
 * who looks for a problem, when the heading of the page is not enough.
 */
export function tags({ page, title, description, image, date, lang = 'en', canonical = page, languages = [], search: wanted }) {
  const about = fill(texts[page]?.description) ?? description, address = p => home + (p ? p + '/' : ''), url = address(canonical);
  const picture = image ?? { path: 'branding/share.jpg', width: 1200, height: 630 }, src = home + picture.path;
  const meta = (key, value) => ({ tag: 'meta', attrs: { [/^og:|^article:/.test(key) ? 'property' : 'name']: key, content: String(value) } });
  const graph = [];
  if (page === '') graph.push(thing('WebSite', { '@id': home + '#site', name, url: home, about: { '@id': home + '#mod' } }), mod());
  else if (page !== '404') {
    const steps = page.split('/').slice(0, -1).map((_, i, all) => all.slice(0, i + 1).join('/')).filter(p => parents[p]);
    const path = [[name, ''], ...steps.map(p => [parents[p], p]), [capital(title), canonical]];
    graph.push(thing('BreadcrumbList', { itemListElement: path.map(([label, p], i) => thing('ListItem', { position: i + 1, name: label, item: address(p) })) }));
  }
  if (date) graph.push(thing('Article', { headline: title, description: about, image: src, datePublished: date, inLanguage: lang, author, mainEntityOfPage: url, about: { '@id': home + '#mod' } }));
  if (page === 'trailer') graph.push(thing('VideoObject', { name: film.title, description: film.description, thumbnailUrl: src, uploadDate: film.date, embedUrl: `https://www.youtube.com/embed/${film.id}` }));
  const search = wanted ? `${wanted} · ${name}` : searchTitle(page, title);
  return [
    { tag: 'title', attrs: {}, content: search },
    ...(about ? [meta('description', about), meta('og:description', about)] : []),
    { tag: 'link', attrs: { rel: 'canonical', href: url } },
    ...languages.map(([code, p]) => ({ tag: 'link', attrs: { rel: 'alternate', hreflang: code, href: address(p) } })),
    meta('og:title', page === '' ? search : capital(title)), meta('og:type', date ? 'article' : 'website'), meta('og:url', url), meta('og:site_name', name), meta('og:locale', lang.replace('-', '_')),
    meta('og:image', src), meta('og:image:width', picture.width), meta('og:image:height', picture.height), meta('twitter:card', 'summary_large_image'),
    ...(date ? [meta('article:published_time', date)] : []),
    ...(graph.length ? [{ tag: 'script', attrs: { type: 'application/ld+json' }, content: JSON.stringify({ '@context': 'https://schema.org', '@graph': graph }).replaceAll('<', '\\u003c') }] : []),
  ];
}

/** Google knows no code for the Spanish of Latin America, so the page is named for its largest countries. English is for everybody else. */
export const alternates = list => [...list.flatMap(([code, page]) => (code === 'es-419' ? ['es-MX', 'es-AR', 'es-CO', 'es-CL', 'es-PE'] : [code]).map(c => [c, page])), ...list.filter(([code]) => code === 'en').map(([, page]) => ['x-default', page])];

/** The picture of a live scene, for its article and for the devices in it. */
export const scene = id => ({ path: `live/scenes/${id}.jpg`, width: 960, height: 540 });
