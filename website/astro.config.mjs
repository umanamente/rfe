import { existsSync, readFileSync } from 'node:fs';
import sitemap from '@astrojs/sitemap';
import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';
import { finished } from './src/seo.js';

const config = JSON.parse(readFileSync(new URL('../config/site.json', import.meta.url), 'utf8'));
const releases = JSON.parse(readFileSync(new URL('../content/releases/versions.json', import.meta.url), 'utf8'));
const folder = (label, directory, collapsed = true) => ({ label, collapsed, items: [{ autogenerate: { directory } }] });
const link = (label, path) => ({ label, link: path });

// Only pages with a known day get one in the site map. The start page of the release notes has the text of the newest version.
const read = name => { const file = new URL(`./src/generated/${name}.json`, import.meta.url); return existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : []; };
const home = `${config.site}${config.base}/`, days = new Map(read('decisions').flatMap(g => g.records.map(r => [r.route, finished(r.date)])));
for (const { version, date } of releases) days.set(`releases/${version}`, date);
const day = url => { const page = url.slice(home.length, -1); return days.get(page) ?? days.get(page.split('/').slice(0, 2).join('/')); };
const map = sitemap({ filter: url => url !== home + 'steam/' && !(releases.length && url === home + 'releases/'), serialize: item => ({ ...item, lastmod: day(item.url) }) });

// Starlight builds the help and device pages. The guide and the decisions have their own layout in src/layouts/Site.astro.
export default defineConfig({
  site: config.site,
  base: config.base,
  trailingSlash: 'always',
  devToolbar: { enabled: false },
  integrations: [map, starlight({
    title: config.name,
    defaultLocale: 'root',
    locales: config.locales,
    components: { Head: './src/components/Head.astro', PageTitle: './src/components/PageTitle.astro', SiteTitle: './src/components/SiteTitle.astro', SocialIcons: './src/components/HeaderLinks.astro', Footer: './src/components/Footer.astro' },
    customCss: ['./src/styles/fonts.css', './src/styles/site.css'],
    head: config.indexed ? [] : [{ tag: 'meta', attrs: { name: 'robots', content: 'noindex, nofollow' } }],
    credits: false,
    expressiveCode: { shiki: { langs: [import('@shikijs/langs/elixir-heex')], injectLangsIntoNestedCodeBlocks: true } },
    sidebar: [
      { label: 'Site', items: [link('Live Demos', '/guide/'), link('Device catalog', '/devices/'), link('Behind the Scenes', '/decisions/'), ...(releases.length ? [link('Release notes', '/releases/')] : [])] },
      folder('Help', 'help', false),
      folder('Devices', 'devices'),
    ],
  })],
});
