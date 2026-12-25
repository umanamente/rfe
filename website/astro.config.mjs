import { readFileSync } from 'node:fs';
import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';

const config = JSON.parse(readFileSync(new URL('../config/site.json', import.meta.url), 'utf8'));
const releases = JSON.parse(readFileSync(new URL('../content/releases/versions.json', import.meta.url), 'utf8'));
const folder = (label, directory, collapsed = true) => ({ label, collapsed, items: [{ autogenerate: { directory } }] });
const link = (label, path) => ({ label, link: path });

// Starlight builds the help and device pages. The guide and the decisions have their own layout in src/layouts/Site.astro.
export default defineConfig({
  site: config.site,
  base: config.base,
  trailingSlash: 'always',
  devToolbar: { enabled: false },
  integrations: [starlight({
    title: config.name,
    defaultLocale: 'root',
    locales: config.locales,
    components: { PageTitle: './src/components/PageTitle.astro', SiteTitle: './src/components/SiteTitle.astro', SocialIcons: './src/components/HeaderLinks.astro', Footer: './src/components/Footer.astro' },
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
