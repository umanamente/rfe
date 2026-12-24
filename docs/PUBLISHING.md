# Publishing

GitHub Pages serves <https://umanamente.github.io/rfe/> from this repository. The first version went out on 23 December 2026. Every change in `main` is published after the check.

| Workflow | Starts | Does |
|---|---|---|
| [check.yml](../.github/workflows/check.yml) | Pull request, by hand, or from the other two | Builds the site and tests it in Chrome |
| [publish.yml](../.github/workflows/publish.yml) | Every change in `main` or by hand | Runs the check. Publishes only when the variable `PUBLISH_SITE` is `true` |
| [update-mod.yml](../.github/workflows/update-mod.yml) | Every day once publishing is on, or by hand | Takes a new release of the mod (a tag such as `v1.2.0`), checks the site with it and updates `config/site.json` |

A failed check changes nothing on the published site.

## While the mod is private

`mod.public` in [site.json](../config/site.json) is `false`. The build then leaves out links to the mod's repository, which readers cannot open. The check fails when such a link reaches the site. The button **Source Code** in the header is the exception: it already leads to the repository and shows "404" to readers until the mod opens. When the mod opens, set `mod.public` to `true`. The links return at the next build.

The workflows need to read the mod. Create an SSH key pair, add the public half as a read-only deploy key in the mod's repository and the private half as the secret `MOD_READ_KEY` here.

**Remove the key when the mod becomes public.** The workflows do not need it any more:

1. In the mod: Settings → Deploy keys → delete "Promo site build".
2. Here: Settings → Secrets and variables → Actions → delete `MOD_READ_KEY`.
3. Run **Check the site** and confirm that it still passes.

Until then every run after the opening shows a warning about it.

## Turn publishing on again

These steps are done. They are needed only after publishing was stopped. `indexed` is still `false`, so search engines do not list the site.

1. Make this repository public, or use a paid plan that allows Pages for private repositories.
2. In Settings → Pages choose **GitHub Actions** as the source.
3. Set `indexed` to `true` in [site.json](../config/site.json) if search engines may list the site. The address is `https://umanamente.github.io/rfe/`: GitHub takes the folder from the name of this repository, `rfe`, and `base` in site.json must match it.
4. In Settings → Secrets and variables → Actions add the variable `PUBLISH_SITE` with the value `true`.
5. If the mod is public too, [remove the key](#while-the-mod-is-private).
6. Run **Publish the site**.

To stop, delete the variable. To take the site down, choose **Unpublish site** in Settings → Pages.

## Permanent addresses

The Steam page of the mod links to the pages listed under `permanent` in [site.json](../config/site.json). The check fails when one of them is missing. Add an address there before using it outside the site.

## Limits

Pages allows 1 GB for a site. The check stops at 900 MB. Pictures in decisions are pinned to commits. When this repository does not have such a commit, because its history began again with the opening, the build takes the file at the same path from the current version. Keep those files in place.
