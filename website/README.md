# RimFactory Evolved site

One static site made of three parts: the guide with live scenes, the illustrated decisions, and the help and device pages. Pages ask search engines not to index them while `indexed` in [site.json](../config/site.json) is `false`.

## Build

Follow the [repository setup](../README.md#build-a-local-preview), then run `npm run all` here. It does these steps, which also work one at a time:

| Command | Result |
|---|---|
| `npm run prepare-mod` | Imports texts, numbers and pictures of the pinned mod version and builds the live scenes |
| `npm run texts` | The same without the live scenes, for work on articles |
| `npm test` | Unit tests |
| `npm run build` | The site in `dist/` |
| `npm run check` | Opens every article and scene in Chrome and tests links, search, both color schemes and the phone layout |
| `npm run manifest` | A list of all files with their hashes |

`npm run preview` serves the result.

## Layout

| Path | Contents |
|---|---|
| `../content/guide/` | The guide, one file for each article. `index.json` holds the order, the titles and the number of devices |
| `../content/decisions/` | The interactive panels of the decisions, one file for each article |
| `../content/pages/` | Texts of the front page |
| `../tools/import/` | Synchronization with the mod, Markdown routes and pictures for the web |
| `tools/` | Import, numbers, live scenes and checks |
| `game/` | The live scenes: scenes, artwork and the replacement for the game's classes. `sources.json` lists the mod files |
| `src/decisions/` and `src/styles/panels.css` | Behavior and look of the interactive panels |
| `src/live/` and `src/guide/` | Scene engine and controls in the browser |
| `src/layouts/`, `src/pages/`, `src/components/` | Pages. Starlight builds only help and devices |
| `src/generated/`, `src/content/docs/`, `public/{devices,library,live}/` | Generated inputs, ignored by Git |

## Articles and numbers

An article has four parts: `<header>`, `<controls>`, `<hint>` and `<article>`. A link to another article is `<a href="#belts">`.

The articles take their numbers from the mod. `{{PRF_Sprinkler_I.power}}` becomes "250 W". `tools/numbers.mjs` holds the fields, the formats such as `|word` and `|percent`, and the places in the C# code with numbers of their own. The build stops and names the article when a field is missing. `node tools/guide.mjs --list` shows the numbers written by hand. They describe the scenes, the base game or other mods.

The close views of the drills use the mod's vector artwork in twice the size. `tools/drills.py` needs `pip install resvg-py==0.5.0`.

## Interactive panels in the decisions

The articles stay plain Markdown in the mod, and GitHub shows them with ordinary pictures. Invisible comments mark the places:

| Mark in the Markdown | On the site |
|---|---|
| `<!-- decision-figure: a.png -->` | The panel replaces the pictures below the mark and keeps their caption |
| `<!-- decision-widget: widget-1 -->` | The panel appears here. GitHub shows nothing |

`content/decisions/<article>.html` has the same mark above the HTML of each panel. Pictures there are named `media/<file>`, and `content/manifests/decisions/media.json` tells where each file is. A mark without a panel only names the figure. A panel without its mark stops the build.

## Rows of pictures

Pictures on lines that follow each other, with a caption below, become one figure. Two to five of them stand in a row, as small as the column needs. `figures()` in `tools/panels.mjs` does this, so a new article needs no work here. `src/styles/figures.css` has the sizes. It names the figures that need another layout, such as wide screenshots, by their mark: `[data-figure="dark-ports"]`.

## Films on YouTube

A picture that links to `https://youtu.be/<id>` becomes the player of YouTube. GitHub shows the picture, and a click on it opens YouTube.

## Search engines and link previews

`src/seo.js` makes the title, the description, the preview picture and the structured data of every page. A new page gets them from its own title and description. `content/pages/search.json` holds better words for single pages, with `{game}` for the version of RimWorld. The check fails when a page has no description or picture, or shares its title with another page.

The preview of an article is the picture of its scene or its cover. All other pages use `public/branding/share.jpg`. After publishing, `tools/publishing/indexnow.mjs` tells Bing, Yandex and others about changed pages. `indexNow` in `config/site.json` is the public key for this, and `public/<key>.txt` must have the same name.

## Links to Steam

`src/components/Steam.astro` draws the button on the front page, in the header and in the band at the end of every page. The address is `mod.steam` in `config/site.json`. The check fails when a page has no such link.
