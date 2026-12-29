# RimFactory Evolved promo

This repository contains the RimFactory Evolved website, the original media for its illustrations and the tools that build the site. GitHub builds and checks the site. Publishing is switched off for now, see [Publishing](docs/PUBLISHING.md).

## Where to make a change

| Change | Source |
|---|---|
| Device behavior, guides, technical instructions, ADRs and project history | [RimFactory Evolved](https://github.com/umanamente/rimfactory-evolved), alongside the game code |
| Layout, navigation, search, interactive scenes and browser rendering | [website/](website/) |
| Original artwork, studies, screenshots, animations, video and branding | [assets/](assets/) |
| Guide articles, front page and other editorial material | [content/](content/) |
| Editable production files and reusable source projects | [projects/](projects/) |
| Repeatable shots and demonstration setups | [scenarios/](scenarios/) |
| Import, capture, conversion and generation tools | [tools/](tools/) |
| Workshop, press and other channel-specific material | [publications/](publications/) |
| Build settings, shared templates and checks | [config/](config/), [templates/](templates/), [tests/](tests/) |
| Authoring and import instructions | [docs/](docs/) |

Automation is in `.github/workflows/`. Local experiments belong in `.local/` and disposable exports in `generated/`. Both are ignored. Empty category folders contain a placeholder until the first file arrives.

## Build a local preview

Use full Git checkouts of this repository and the mod, with the mod at `../RimFactoryEvolved`. Node.js 22.23.4 or later, .NET 10 SDK, Python with `resvg-py` 0.5.0, Git and Chrome are required. RimWorld is not.

```sh
cd website
npm ci
npm run all
npm run preview
```

Open the [front page](http://localhost:4321/) while the preview is running.

## Update from the mod

The website reads a committed revision from [config/site.json](config/site.json). The importer extracts its Markdown, device data, textures and shaders. The website renders the articles from those inputs. Only the mod contains the article sources.

The site follows the releases of the mod. The release workflow of the mod reports a new version with a tag such as `mod/v1.2.0` and a deploy key, and the site is public a few minutes later. A workflow also looks for new versions, release notes and translations on a schedule. To select another version by hand, run this from the promo root.

```sh
node tools/import/sync.mjs HEAD
```

The argument refers to the **mod checkout**. An explicit commit ID also works. Omitting the argument refreshes the pinned version. See the [authoring guide](docs/README.md) and [website checks](website/README.md).

The page [Release notes](https://umanamente.github.io/rfe/releases/) lists all versions. A new version appears there by itself with the title and the first paragraph of its notes. Versions without notes in the mod, such as 1.0.0, are described in [content/pages/releases.json](content/pages/releases.json).

### Prepare the next version of the mod

The live scenes compile the code of the mod with stand-ins for the game from the library of the [Pack Studio](https://github.com/umanamente/rfe-pack-studio). New code can need a new version of the library, and a new function can need a new text in `content/guide`. Such changes would break the site while it still shows the present version, so they wait in the branch `next`.

1. The repository of the mod builds this site after every change of its branch `develop`, together with `next`. The summary of its release pull request shows the result in the row "Website".
2. If the build fails, start `next` from `main`, or merge `main` into it, and repair the site there. Check it with the mod's `develop`, from the promo root: `node tools/publishing/release.mjs set v1.2.0 <commit>` and `npm run all` in `website`. Do not commit the change of `config/site.json`.
3. When the version is released, the same workflow merges `next` into `main` and publishes the site.

## History and credits

See [credits](CREDITS.md) and [license notices](LICENSE).
