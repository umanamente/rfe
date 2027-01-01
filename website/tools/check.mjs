/** Checks the built site in Chrome: links, live scenes, pictures, search, both schemes and the phone layout. */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { choose, place } from '../src/releases/choose.mjs';
import { launch, serve, software } from './browser.mjs';
import { config, posix, root, walk } from './lib.mjs';

const dist = join(root, 'dist'), reports = join(root, 'reports');
mkdirSync(reports, { recursive: true });
const failures = [];
const expect = (ok, message) => { if (!ok) failures.push(message); return ok; };
const data = name => JSON.parse(readFileSync(join(root, 'src/generated', name), 'utf8'));
const build = data('build.json'), articles = data('guide.json').map(a => a.id), records = data('decisions.json').flatMap(g => g.records), releases = data('releases.json');
const translated = new Map(releases.flatMap(r => r.texts.map(t => [place(r.version, t.code) + 'index.html', t.code])));
// Notes of one version can have the same title in two variants of a language, such as es and es-419.
const variants = (a, b) => [a, b].every(f => translated.has(f)) && dirname(dirname(a)) === dirname(dirname(b)) && translated.get(a).split('-')[0] === translated.get(b).split('-')[0];

// Every internal link and resource must exist below the base path.
const files = new Set([...walk(dist)].map(f => posix(dist, f)));
let checked = 0;
const anchors = new Map();
const heads = new Map();
const html = file => readFileSync(join(dist, file), 'utf8');
const ids = file => anchors.get(file) ?? anchors.set(file, new Set([...html(file).matchAll(/\sid="([^"]+)"/g)].map(m => m[1]))).get(file);
for (const file of files) {
  if (!file.endsWith('.html')) continue;
  const text = html(file);
  expect(text.includes(`<html lang="${translated.get(file) ?? config.locales.root.lang}"`), file + ': incorrect document language');
  expect((config.indexed && !file.startsWith('steam/')) !== /name="robots" content="noindex/.test(text), file + ': the robots tag does not match config/site.json');
  // Search engines and link previews need these on every page.
  if (!file.startsWith('library/') && file !== '404.html') {
    const tag = pattern => pattern.exec(text)?.[1], title = tag(/<title>([^<]+)<\/title>/), about = tag(/<meta name="description" content="([^"]+)"/), picture = tag(/<meta property="og:image" content="([^"]+)"/);
    const canonical = tag(/<link rel="canonical" href="([^"]+)"/), own = canonical === `${config.site}${config.base}/${file.replace(/index\.html$/, '')}`;
    expect(title && about && text.split('</head>')[0].split('<title>').length === 2 && text.split('name="description"').length === 2, `${file}: needs one title and one description`);
    expect(picture && files.has(picture.slice(`${config.site}${config.base}/`.length)), `${file}: the picture for link previews is missing: ${picture}`);
    expect(canonical && files.has(canonical.slice(`${config.site}${config.base}/`.length) + 'index.html'), `${file}: wrong canonical address ${canonical}`);
    if (own) for (const words of [title, about]) { expect(!heads.has(words) || variants(file, heads.get(words)), `${file}: the same title or description as ${heads.get(words)}: ${words}`); heads.set(words, file); }
    try { JSON.parse(tag(/<script type="application\/ld\+json">([\s\S]*?)<\/script>/)); } catch { expect(false, `${file}: the data for search engines cannot be read`); }
  }
  // The button "Source Code" is the only link to the mod while it is private.
  const plain = text.replace(/<a class="source[^>]*>/g, '');
  expect(plain !== text || file.startsWith('library/'), file + ': has no button "Source Code"');
  expect(file.startsWith('library/') || text.includes(`href="${config.mod.steam}" aria-label="Install on Steam"`), file + ': has no link to install the mod');
  if (!config.mod.public) expect(!plain.includes(`href="${config.mod.repository}/`) && !plain.includes(`href="${config.mod.repository}"`), file + ': links to the mod, which is private');
  for (const [, link] of text.matchAll(/\s(?:href|src|poster)="([^"]+)"/g)) {
    if (/^(https?:|mailto:|data:|#_top$)/.test(link) && !link.startsWith(config.site + config.base)) continue;
    const url = new URL(link.replaceAll('&amp;', '&'), `${config.site}${config.base}/${file.replace(/index\.html$/, '')}`);
    if (file === '404.html' && /\/404\/$/.test(url.pathname)) continue;
    checked++;
    const path = decodeURIComponent(url.pathname);
    if (!expect(path.startsWith(config.base + '/') || path === config.base, `${file}: ${link} leaves the base path`)) continue;
    let target = path.slice(config.base.length + 1);
    if (target === '' || target.endsWith('/')) target += 'index.html';
    if (!expect(files.has(target), `${file}: broken link ${link}`)) continue;
    const hash = decodeURIComponent(url.hash.slice(1));
    if (hash && target.endsWith('.html')) expect(ids(target).has(hash), `${file}: missing anchor ${link}`);
  }
}
// Other places, such as the Steam page of the mod, link to these addresses. A page that moves breaks them.
for (const page of config.permanent) expect(files.has(page + 'index.html'), `${page}: this address is used outside the site and must stay`);
const size = [...files].reduce((n, f) => n + readFileSync(join(dist, f)).length, 0);
expect(size < 900e6, `The site has ${(size / 1e6).toFixed(0)} MB. GitHub Pages allows 1 GB.`);

const { server, origin } = await serve(files);
const report = { revision: config.mod.revision, links: checked, bytes: size, scenes: {}, pictures: 0 };
const browser = await launch(software);
const open = async options => {
  const page = await browser.newPage(options);
  await page.route('https://www.youtube-nocookie.com/**', r => r.fulfill({ contentType: 'text/html', body: '' })); // the check does not depend on YouTube
  page.on('pageerror', e => failures.push(`Page error: ${e.message} (${page.url()})`));
  page.on('console', m => { if (m.type() === 'error') failures.push(`Console: ${m.text()} (${page.url()})`); });
  return page;
};
const ready = page => page.waitForFunction(() => document.querySelector('#wait')?.checkVisibility() === false && document.querySelectorAll('#meters div').length > 0, null, { timeout: 60000 });
const wide = page => page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
try {
  report.browser = browser.version();
  // The first article is a real page load. The others open from the shelf, which keeps the scene engine.
  const guide = async list => {
    const page = await open({ viewport: { width: 1100, height: 1000 } });
    await page.goto(`${origin}guide/${list[0]}/`);
    for (const id of list) {
      if (id !== list[0]) await page.locator(`.shelf [data-open="${id}"]`).click();
      const started = Date.now();
      try { await page.waitForURL(`**/guide/${id}/`); await ready(page); } catch { expect(false, `${id}: the scene did not start: ${await page.locator('#wait').textContent()}`); continue; }
      report.scenes[id] = Date.now() - started;
      expect(await page.locator('.head h1').count() === 1 && await page.locator('[data-part="article"] h2').count() > 0, `${id}: the article is empty`);
      const broken = await page.locator('main img').evaluateAll(async images => (await Promise.all(images.map(i => i.decode().then(() => null, () => i.src)))).filter(Boolean));
      expect(!broken.length, `${id}: missing pictures ${broken}`);
      // Every pack must load and show its own pictures in the demos that offer it.
      const shown = await page.locator('.packs button').evaluateAll(buttons => buttons.filter(b => b.checkVisibility()).map(b => b.dataset.pack));
      if (shown.length) {
        const settled = () => page.waitForFunction(() => !document.querySelector('.packs').hasAttribute('aria-busy'), null, { timeout: 60000 });
        await page.locator('[data-speed="0"]').click();
        const canvas = page.locator('#scene'), before = await canvas.screenshot();
        for (const pack of [...shown.filter(Boolean), '']) {
          await page.locator(`.packs [data-pack="${pack}"]`).click();
          await settled();
          expect(await page.locator(`.packs [data-pack="${pack}"]`).getAttribute('aria-pressed') === 'true', `${id}: the pack ${pack} did not load`);
          if (!pack) continue;
          // The new picture reaches the page a moment after the scene has drawn it.
          let changed = false;
          for (let i = 0; i < 20 && !changed; i++) { changed = !before.equals(await canvas.screenshot()); if (!changed) await page.waitForTimeout(250); }
          expect(changed, `${id}: the pack ${pack} changes nothing`);
        }
        await page.locator('[data-speed="1"]').click();
        report.packs = (report.packs ?? 0) + shown.length - 1;
      }
      if (['belts', 'drills', 'slaughter'].includes(id)) await page.waitForTimeout(1500); // goods arrive a moment after the scene
      if (['belts', 'drills', 'slaughter'].includes(id)) await page.screenshot({ path: join(reports, `guide-${id}.png`) });
    }
    if (list.length > 1) {
      await page.goBack();
      await page.waitForFunction(id => document.body.dataset.page === id, list.at(-2));
      expect(await page.locator('h1').innerText() === data('guide.json').find(a => a.id === list.at(-2)).title, 'Back does not return to the article before');
    }
    await page.close();
  };
  const readings = async list => {
    const page = await open({ viewport: { width: 1280, height: 900 } });
    for (const record of list) {
      await page.goto(`${origin}${record.route}/`);
      const { count, broken } = await page.locator('article.record').evaluate(async article => {
        const images = [...article.querySelectorAll('img')];
        images.forEach(i => { i.loading = 'eager'; });
        const broken = (await Promise.all(images.map(i => i.decode().then(() => null, () => i.src)))).filter(Boolean);
        return { count: images.length + article.querySelectorAll('video').length, broken };
      });
      // Each diagram is a separate async chunk. Check the mounted controls, not an empty slot.
      const study = page.locator('article [data-study]');
      if (await study.count()) {
        await study.locator('.stage > :first-child').first().waitFor({ state: 'visible', timeout: 10000 });
        const result = await study.evaluate(root => {
          const scene = () => {
            // A rotating mesh changes the pixels without changing the canvas markup.
            const canvases = [...root.querySelectorAll('.stage canvas')];
            return canvases.length ? canvases.map(c => c.toDataURL()).join() : root.querySelector('.stage').innerHTML;
          };
          const before = scene();
          const control = root.querySelector('.controls input')
            ?? root.querySelector('.controls button[aria-pressed="false"]')
            ?? root.querySelector('.controls button[aria-pressed]');
          if (control.type === 'range') {
            control.value = control.value === control.max ? control.min : control.max;
            control.dispatchEvent(new Event('input', { bubbles: true }));
          } else control.click();
          const changed = scene() !== before;
          root.querySelector('.reset').click();
          return { changed, restored: scene() === before };
        });
        expect(result.changed && result.restored, record.route + ': simulation or reset has no effect');
      }
      // Every button, list and slider of the interactive panels must work.
      const { panels, idle } = await page.evaluate(() => {
        const idle = [];
        for (const e of document.querySelectorAll('.panel :is(select, input)')) e.dispatchEvent(new Event(e.type === 'range' ? 'input' : 'change', { bubbles: true }));
        for (const b of document.querySelectorAll('.panel button:not(:disabled)')) {
          b.click();
          if (b.closest('.ten-tabs:not(.route13 *), .switches, .cook-board') && b.getAttribute('aria-pressed') !== 'true') idle.push(b.textContent);
        }
        return { panels: document.querySelectorAll('.panel').length, idle };
      });
      report.panels = (report.panels ?? 0) + panels;
      expect(!idle.length, `${record.route}: buttons without effect: ${idle.join(', ')}`);
      report.pictures += count;
      expect(!broken.length, `${record.route}: missing pictures ${broken}`);
      await page.setViewportSize({ width: 375, height: 800 });
      expect(await wide(page) <= 0, `${record.route}: wider than a phone`);
      await page.setViewportSize({ width: 1280, height: 900 });
    }
    await page.close();
  };
  const half = Math.ceil(articles.length / 2);
  await Promise.all([guide(articles.slice(0, half)), guide(articles.slice(half)), readings(records)]);
  expect(report.panels === build.panels, `${build.panels} interactive panels were built, ${report.panels} are on the pages`);
  expect(records.length === build.records && Object.keys(report.scenes).length === build.articles, 'Not every article was opened');

  // Search covers all parts of the site.
  const page = await open({ viewport: { width: 1280, height: 900 } });
  await page.goto(origin);
  // The front page: the scene of the whole factory, the pictures of the catalog and a logo for each scheme.
  try { await ready(page); } catch { expect(false, `home: the scene did not start: ${await page.locator('#wait').textContent()}`); }
  expect(await page.locator('.plates a').count() === build.articles, 'The catalog on the front page is incomplete');
  const blank = await page.locator('.plates img').evaluateAll(async images => { images.forEach(i => { i.loading = 'eager'; }); return (await Promise.all(images.map(i => i.decode().then(() => null, () => i.src)))).filter(Boolean); });
  expect(!blank.length, `home: missing pictures ${blank}`);
  const logos = [], places = [];
  for (const scheme of ['dark', 'light']) {
    await page.locator(`.look [data-scheme="${scheme}"]`).click();
    places.push(JSON.stringify(await page.locator('.banner > div').boundingBox()));
    logos.push(await page.locator('.banner > div').evaluate(e => getComputedStyle(e).backgroundImage));
    await page.screenshot({ path: join(reports, `home-${scheme}.png`), fullPage: true });
  }
  expect(places[0] === places[1], 'The logo moves when the color scheme changes');
  expect(logos[0] !== logos[1], 'Both schemes show the same logo');
  await page.locator('.find').click();
  await page.waitForFunction(async base => { await import(base + 'pagefind/pagefind.js'); return true; }, new URL(origin).pathname);
  await page.locator('.finder input').pressSequentially('turntable');
  await page.locator('.finder li a').first().waitFor();
  const found = await page.evaluate(async base => {
    const { search } = await import(base + 'pagefind/pagefind.js');
    return Promise.all((await search('turntable')).results.map(async r => (await r.data()).url));
  }, new URL(origin).pathname);
  for (const part of ['/guide/', '/devices/', '/decisions/']) expect(found.some(u => u.includes(part)), `Search finds nothing under ${part}`);

  // One color scheme for all layouts.
  await page.goto(origin + 'decisions/');
  await page.locator('.look [data-scheme="dark"]').click();
  await page.screenshot({ path: join(reports, 'decisions-dark.png') });
  const groups = data('decisions.json');
  const listed = () => page.locator('#results .tiles a:visible').evaluateAll(links =>
    links.map(a => a.pathname.split('/').at(-2)).join(','));
  const slugs = items => items.map(r => r.route.split('/').at(-1)).join(',');
  expect(await listed() === slugs([...records].sort((a, b) => a.rank - b.rank)), 'Wrong recommended reading order');
  await page.click('#by-subject');
  expect(await listed() === slugs(groups.flatMap(g => g.records.slice(0, 3))), 'Wrong subject previews');
  await page.click('#expand');
  expect(await listed() === slugs(records), 'Expanding subjects lost articles or changed their order');
  await page.click('#list');
  await page.check('#summaries');
  await page.selectOption('#subject', groups[0].id);
  expect(await listed() === slugs(groups[0].records), 'A subject filter should show the whole subject');
  await page.locator('#results .tiles a:visible').first().click();
  await page.locator('nav.next[data-order="subjects"]').waitFor();
  await page.locator('.crumb a').first().click();
  await page.locator('.decision-index .options').waitFor();
  expect(await listed() === slugs(groups[0].records) && await page.isChecked('#summaries'), 'Returning from a story lost the selection');
  await page.reload();
  expect(await page.evaluate(() => document.body.dataset.scheme) === 'dark', 'A page of the guide does not keep the color scheme');
  await page.goto(origin + 'help/');
  expect(await page.evaluate(() => document.documentElement.dataset.theme) === 'dark', 'Help pages do not keep the color scheme');
  await page.screenshot({ path: join(reports, 'help-dark.png') });
  await page.goto(origin + 'help/compatibility/');
  const mods = page.locator('mod-catalog');
  const entries = data('tested-mods.json');
  const listedMods = mods.locator('details:visible');
  expect(await listedMods.count() === entries.length, 'Missing compatibility entries');
  await mods.locator('input').fill(entries[0].workshopId);
  await mods.locator('#mod-' + entries[0].workshopId + ' summary').click();
  expect(await mods.locator('details[open] .links a').first().getAttribute('href') === entries[0].steamUrl,
    'Wrong Workshop link for a tested mod');
  await mods.locator('input').fill('no such mod 0000000000000000000000');
  expect(await mods.locator('[data-empty]').isVisible(), 'Missing empty filter result');
  await mods.locator('button[type=reset]').click();
  await mods.locator('[data-empty]').waitFor({ state: 'hidden' });
  expect(await listedMods.count() === entries.length, 'Reset lost compatibility entries');
  await page.goto(origin + 'devices/?q=turntable');
  expect(await page.locator('device-catalog li:visible').count() === 3, 'The catalog should list three turntables');
  const without = data('catalog.json').filter(d => !d.guide).map(d => d.defName);
  expect(!without.length, `Devices without a live demo: ${without.join(', ')}`);
  await page.goto(origin + 'devices/');
  expect(await page.locator('device-catalog li:visible').count() === build.devices, 'The catalog is incomplete');
  await page.screenshot({ path: join(reports, 'catalog.png') });

  // Release notes: the list has every version. Steam links to one address, which leads every reader to a language and a version.
  for (const { version, texts } of releases) {
    const codes = texts.map(t => t.code), visit = async (locale, hash) => {
      const context = await browser.newContext({ locale }), page = await context.newPage();
      await page.goto(`${origin}releases/${hash}`);
      await page.waitForTimeout(500);
      return { page, context, path: page.url().slice(origin.length) };
    };
    for (const locale of version === releases[0].version ? ['en-US', 'de-AT', 'zh-TW', 'pt-BR'] : ['en-US']) {
      const { context, path } = await visit(locale, '#' + version), code = choose([locale], codes);
      expect(path === place(version, code), `Release notes ${version} in ${locale} open ${path}`);
      await context.close();
    }
    const { page: list, path, context: reader } = await visit('de-DE', '');
    expect(path === 'releases/', `The list of versions opens ${path}`);
    expect((await list.locator(`[id="${version}"] h2 a`).getAttribute('href'))?.endsWith(place(version, choose(['de-DE'], codes))), `The list of versions does not lead to ${version} in German`);
    await reader.close();
    const { page: later, context } = await visit('de-DE', '#99.0.0');
    expect(await later.locator('.coming').isVisible(), 'A version that is not on the site yet has no explanation');
    await context.close();
  }

  // Phone layout.
  const phone = await open({ viewport: { width: 375, height: 800 }, reducedMotion: 'reduce' });
  for (const path of ['', 'guide/', 'guide/belts/', 'decisions/', 'history/', 'credits/', 'help/', 'help/compatibility/', 'help/troubleshooting/', 'devices/', 'devices/logistics/conveyors/prf-conveyor-simple-i/', 'releases/', 'trailer/', 'steam/', 'steam/notes/', ...[...translated.keys()].map(f => f.replace('index.html', ''))]) {
    await phone.goto(origin + path);
    const extra = await wide(phone);
    expect(extra <= 0, `${path || 'home'}: ${extra}px too wide for a phone`);
    if (['', 'guide/belts/', 'decisions/'].includes(path)) {
      if (path !== 'decisions/') await ready(phone);
      await phone.screenshot({ path: join(reports, `phone-${path.replaceAll('/', '') || 'home'}.png`) });
    }
  }
} finally { await browser.close(); server.close(); }

report.failures = [...new Set(failures)];
writeFileSync(join(reports, 'check.json'), JSON.stringify(report, null, 2) + '\n');
console.log(`${checked} links, ${Object.keys(report.scenes).length} live scenes, ${records.length} decisions with ${report.pictures} pictures and films and ${report.panels} interactive panels, ${(size / 1e6).toFixed(0)} MB.`);
for (const failure of report.failures.slice(0, 40)) console.error(failure);
console.log(failures.length ? `FAIL, ${report.failures.length} problems` : 'PASS');
process.exitCode = failures.length ? 1 : 0;
