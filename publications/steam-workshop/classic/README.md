# Workshop page of Classic Look

The text and the pictures of the pack's page on Steam in 30 languages.

| File | Contents |
|---|---|
| `template.bbcode` | The layout for all languages |
| `<language>.json` | The title, the headings and the texts of one language |
| `pictures/` | Screenshots of the same moment in both looks, the window with the looks, and the machines |

The headings are pictures. After a change of a `heading.…` text or of a picture, draw them again:

```sh
cd tools/graphics/rendering/steam-plates
npm ci
npm run classic
```

The program writes to `website/public/s/c/`. Steam loads the pictures from the site, so publish the site before the texts.

The [page with all texts](https://umanamente.github.io/rfe/steam/classic/) copies them and opens the right form on Steam, as for [the mod](../descriptions/README.md). `node tools/publishing/steam.mjs` writes them to `generated/steam/classic/`.
