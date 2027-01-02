# RimFactory Evolved site

One static site made of three parts: the guide with live scenes, the illustrated decisions, and the help and device pages. Pages ask search engines not to index them while `indexed` in [site.json](../config/site.json) is `false`.

## Tested mods

The [compatibility page](https://umanamente.github.io/rfe/help/compatibility/#tested-mods) reads `Docs/Gamers/Compatibility/mods.json` from the mod revision selected for the site. Add runs in that repository. The importer replaces the GitHub table with searchable entries and keeps the rest of the guide. The first catalog is pinned separately for releases that predate the file. The release copy takes precedence as soon as one exists.

The latest check determines the filters. Previous checks remain in the details. A game or Evolved version change flags the result for review. While it imports the list, the build asks Steam once for the present build of every mod and marks a mod whose build is newer than the tested one. Without an answer from Steam the site is built without these marks. The column "Checked by" tells a scenario that used the features of the mod from the general check of loading and saving (`coverage` in the list).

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
| `../content/decisions/` | The interactive panels of the decisions, one HTML file for each article, and the articles that only the site has, as Markdown |
| `../content/pages/` | Texts of the front page |
| `../tools/import/` | Synchronization with the mod, Markdown routes and pictures for the web |
| `tools/` | Import, numbers, live scenes and checks |
| `scenes/` | The live scenes and their artwork. The machines and the replacement for the game's classes come from the library of the [Pack Studio](https://github.com/umanamente/rfe-pack-studio) |
| `src/decisions/` and `src/styles/panels.css` | Behavior and look of the interactive panels |
| `src/live/` and `src/guide/` | Scene engine and controls in the browser |
| `src/layouts/`, `src/pages/`, `src/components/` | Pages. Starlight builds only help and devices |
| `src/generated/`, `src/content/docs/`, `public/{devices,library,live}/` | Generated inputs, ignored by Git |

## Articles and numbers

An article has four parts: `<header>`, `<controls>`, `<hint>` and `<article>`. A link to another article is `<a href="#belts">`.

## Texture packs in the demos

The tabs above a scene show the machines in a texture pack. Each tab has the icon of the pack, `About/ModIcon.png`. [packs.json](../config/packs.json) lists the approved packs. Each one has a fixed revision, so a later change of its author is not shown before we approve it too.

1. Look at a pack: `npm run packs -- try <folder or address>`, then `npm run dev`. The pack stands in the demos as a trial, and the command prints the mistakes that the mod finds. Build the scenes once before that with `npm run live`.
2. Approve it: `npm run packs -- add <address> <license>`. The same command later takes the newest revision of the pack.
3. Build the scenes again with `npm run live` and commit `config/packs.json`.

The site publishes the files of the pack, so the pack needs a license that allows it, or the permission of its author, a license file and an icon. The credits page shows this license. A demo offers only the packs that change something in it. A browser loads a pack when somebody chooses it.

The articles take their numbers from the mod. `{{PRF_Sprinkler_I.power}}` becomes "250 W". `tools/numbers.mjs` holds the fields, the formats such as `|word` and `|percent`, and the places in the C# code with numbers of their own. The build stops and names the article when a field is missing. `node tools/guide.mjs --list` shows the numbers written by hand. They describe the scenes, the base game or other mods.

The close views of the drills use the mod's vector artwork in twice the size. `tools/drills.py` needs `pip install resvg-py==0.5.0`.

## Interactive panels in the decisions

The articles stay plain Markdown in the mod, and GitHub shows them with ordinary pictures. Invisible comments mark the places:

| Mark in the Markdown | On the site |
|---|---|
| `<!-- decision-figure: a.png -->` | The panel replaces the pictures below the mark and keeps their caption |
| `<!-- decision-widget: widget-1 -->` | The panel appears here. GitHub shows nothing |

`content/decisions/<article>.html` has the same mark above the HTML of each panel. Pictures there are named `media/<file>`, and `content/manifests/decisions/media.json` tells where each file is. A mark without a panel only names the figure. A panel without its mark stops the build.

### Interactive simulations

A simulation sits beside the example it explains. The original text, figures and tables remain readable with scripts off.
The link to the controls is the article address followed by `#interactive`.

1. Set the position in `tools/studies.mjs`. Prefer an existing named figure. The import checks that there is one matching block.
2. In `src/decisions/studies/<article>.js`, export a panel with `study()`. Only the matching article loads it. The shared controls, playback and drawing helpers live in `src/decisions/study.js`.
3. Run `npm run all`. The browser check opens the controls, changes the scene and resets it. Check a small screen and both themes as well.

The drill viewer gets three archived meshes from `assets/models/decisions/` and the selected mesh from the pinned mod.
The importer compiles `tools/WagonPrices.cs` with that same revision of `WagonEconomy.cs` to get the purchase prices, upgrade costs and level limits.
Images come from the existing article library and from the wagon icons of the mod. Regenerate these inputs with `npm run texts`.

## Letters and terms in the decisions

A quote in an article begins with a line in bold. GitHub shows it as an ordinary quote, and `tools/asides.mjs` gives it another form on the site:

| Quote in the Markdown | On the site |
|---|---|
| `> **From the maintainer**` | A letter on a sheet of paper. A last line `*…*` is in handwriting, and `— Name` becomes the signature |
| `> **Refactoring**` | A programming term with its meaning, in the margin beside the paragraph above it |

`src/components/Disclosure.astro` is the line above the banner of the front page. It leads to the article `ai-plus-i`.

## Articles that only the site has

Almost all articles come from the mod. An article about something else, such as `ai-plus-i`, is a Markdown file in `content/decisions/`. The fields at its top give the `section` of the list where it stands last, the `date` and the `decision` for the line below its title. Its links are written as if the file stood in `Docs/maintainers/ADR` of the mod. If the mod has an article of the same name, the build stops.

## Rows of pictures

Pictures on lines that follow each other, with a caption below, become one figure. Two to five of them stand in a row, as small as the column needs. `figures()` in `tools/panels.mjs` does this, so a new article needs no work here. `src/styles/figures.css` has the sizes. It names the figures that need another layout, such as wide screenshots, by their mark: `[data-figure="dark-ports"]`.

## Release notes for Steam

The page `/steam/notes/` copies the translated notes of the newest version, and the author pastes them into the change notes on Steam. Nothing links to it. `tools/steam_notes.py` makes the texts with the mod's own converter. Steam gives a version its number only after the upload, so the page asks for the link to the form or takes the number from its address: `/steam/notes/#1798332523`.

## Films on YouTube

A picture that links to `https://youtu.be/<id>` becomes the player of YouTube. GitHub shows the picture, and a click on it opens YouTube.

## Search engines and link previews

`src/seo.js` makes the title, the description, the preview picture and the structured data of every page. A new page gets them from its own title and description. `content/pages/search.json` holds better words for single pages, with `{game}` for the version of RimWorld. The check fails when a page has no description or picture, or shares its title with another page.

The preview of an article is the picture of its scene or its cover. All other pages use `public/branding/share.jpg`. After publishing, `tools/publishing/indexnow.mjs` tells Bing, Yandex and others about changed pages. `indexNow` in `config/site.json` is the public key for this, and `public/<key>.txt` must have the same name.

## Changes since Revived

The page `/revived/` and the pages below `/fixes/` come from `content/fixes/`, one file for each fixed problem or built request. `content/pages/fixes.json` holds their order in the lists and the six entries at the top. A file with `seen` and `why` gets the long form of the page. `list` holds shorter words for the row in the lists. The text of the page itself is `content/pages/revived.html`, its lists and charts are drawn by `src/revived/page.js`, and the pictures are in `public/revived/media/`. The state of the reports in the tracker of Revived was read on the day named in `src/fixes.js`.

## Links to Steam

`src/components/Steam.astro` draws the button on the front page, in the header and in the band at the end of every page. The address is `mod.steam` in `config/site.json`. The check fails when a page has no such link.
