# Publishing sources and artwork

## Select a source

Write documentation about code, gameplay or an architectural choice in the mod. Change both in the same commit. Edit the guide, page layout and promo materials here.

[config/site.json](../config/site.json) pins the mod version. Paths in `mod.path` and `MOD_PATH` are relative to `website/` unless absolute.

## Import

1. Run `node tools/import/sync.mjs <mod-commit>` from the promo root. The script exports a Git snapshot of that commit. It supplies the articles, numbers, device definitions, textures, shaders and machine code. Uncommitted changes never reach the site. For a preview of a working copy set `MOD_SOURCE` to its folder.
2. Review the changed revision in `config/site.json`. Run `npm run all` inside `website/` for a complete import, test, build and browser check.

Texts under `Docs/Gamers/` become the help and device pages. `Docs/maintainers/ADR/` becomes `decisions/`, and `History/README.md` becomes `history/`. The other maintainer pages stay in the mod's repository. A new decision needs a row in the index in `ADR/README.md`, otherwise the import stops. Its first picture becomes the cover, and the line `<!-- summary: … -->` below its title becomes the description of the page.

[The reading order](../config/decision-order.json) controls the Behind the Scenes index. Put the final part of an article URL in `recommended` and a section anchor in `subjects`, both without slashes or a hash. The first three recommended articles of each subject appear in its preview. Articles and subjects without a listed position follow in the order of the mod’s index. The website keeps the original ADR numbers.

## Add an illustration

1. Reuse an existing texture by linking to its relative path in the mod. Put a new illustration in `assets/<medium>/<subject>/` here. Keep new subject folders as specific as the collection needs. Record image credits and identify studies and historical reproductions in the article.
2. Commit the new artwork before linking to it. In the mod Markdown, link to the promo file under `https://github.com/umanamente/rfe/blob/<full-commit>/assets/<path>`. Append `?raw=true` to the inline image URL. Use the plain file URL as its full-size link.
3. Commit the Markdown in the mod and refresh the promo revision. The importer reads pinned assets directly from Git, including older versions of updated files. Pictures are converted to WebP with a width of up to 1,600 pixels, and a picture that links to a film becomes a player. The originals stay here. Only referenced media are exported. A missing revision or file fails the import.

## Check the result

`website/reports/` contains the test results and screenshots. Review distribution rights before any external publication.

## Languages

The root locale in [site.json](../config/site.json) is English. The website currently serves one set of routes. Only the [release notes](PUBLISHING.md#release-notes) have translated pages. Its interface strings live in [content/localization/en.json](../content/localization/en.json). The mod’s in-game translation catalogs are independent.

When another language is ready, register its catalog in `website/src/i18n/ui.ts`, add its locale to the site configuration and supply localized routes and navigation. Localize page copy beside the corresponding source. Keep translated software documentation with the mod. The asset resolver can reuse the same artwork and animations across languages.
