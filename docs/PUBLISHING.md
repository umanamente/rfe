# Publishing

GitHub Pages serves <https://umanamente.github.io/rfe/> from this repository. The first version went out on 23 December 2026. Every change in `main` is published after the check.

| Workflow | Starts | Does |
|---|---|---|
| [check.yml](../.github/workflows/check.yml) | Pull request, by hand, or from the other two | Builds the site and tests it in Chrome |
| [publish.yml](../.github/workflows/publish.yml) | Every change in `main` or by hand | Runs the check. Publishes only when the variable `PUBLISH_SITE` is `true` |
| [update-mod.yml](../.github/workflows/update-mod.yml) | Every hour once publishing is on, or by hand | Takes a new release of the mod (a tag such as `v1.2.0`) and changed release notes, checks the site with them and updates `config/site.json` and `content/releases/` |

A failed check changes nothing on the published site.

## Links to the mod

`mod.public` in [site.json](../config/site.json) is `true`, because the mod's repository is public. The workflows read it without a key. With `false` the build leaves out links to the repository, and the check fails when such a link reaches the site.

## Turn publishing on again

These steps are done. They are needed only after publishing was stopped. `indexed` is `true`, so search engines may list the site.

1. Make this repository public, or use a paid plan that allows Pages for private repositories.
2. In Settings → Pages choose **GitHub Actions** as the source.
3. Set `indexed` to `true` in [site.json](../config/site.json) if search engines may list the site. The address is `https://umanamente.github.io/rfe/`: GitHub takes the folder from the name of this repository, `rfe`, and `base` in site.json must match it.
4. In Settings → Secrets and variables → Actions add the variable `PUBLISH_SITE` with the value `true`.
5. Run **Publish the site**.

To stop, delete the variable. To take the site down, choose **Unpublish site** in Settings → Pages.

## Release notes

Players read the notes of each release under `/releases/`, in English and in the 29 other languages of Steam. A change note in Steam has only one language, so its first line links to `/releases/#1.2.0`. That page opens the version in the language of the browser, or in the one that the reader chose before.

The texts are written, translated and corrected in [Docs/ReleaseNotes](https://github.com/umanamente/rimfactory-evolved/tree/develop/Docs/ReleaseNotes) of the mod, on its branch `develop`. [notes.mjs](../tools/publishing/notes.mjs) copies them to `content/releases/`, where they must not be edited. A version without a tag is a draft and is not copied. After a release the page appears within about an hour. Until then `/releases/` says so and links to GitHub.

The parts for developers are left out. A link to a page that the site does not have becomes plain text, with a warning in the log of the build. Names and codes of the languages are in [releases.json](../content/localization/releases.json).

## The list of pages

The build writes `/pages.json` with the title, the description and the picture of every page, and a plain Markdown copy of each article with a live scene, such as `/guide/belts.md`. The program that writes the release notes in the mod reads them, so it can link to pages about a change. The descriptions come from the articles. For a decision record it is the line `<!-- summary: … -->` below the title. Search engines get the same description.

## Permanent addresses

The Steam page of the mod and its change notes link to the pages listed under `permanent` in [site.json](../config/site.json). The check fails when one of them is missing. Add an address there before using it outside the site.

## Limits

Pages allows 1 GB for a site. The check stops at 900 MB. Pictures in decisions are pinned to commits. When this repository does not have such a commit, because its history began again with the opening, the build takes the file at the same path from the current version. Keep those files in place.
