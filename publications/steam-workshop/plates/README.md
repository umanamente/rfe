# Workshop plates

The headings of the Steam Workshop description and the plate about saves, in the 26 languages that both RimWorld and Steam have. The plate `language` tells readers whether the mod speaks their language, so English has none.

`"supported": false` marks a language that the mod does not have yet. Its `language` plate shows a red cross. When the translation is ready, remove that line and write a new text in `language`: the plate turns green at the same address.

`texts.json` holds the texts. Languages use Steam's own codes. After a change, build the plates:

```sh
cd tools/graphics/rendering/steam-plates
npm ci
npm run build
```

The result goes to `website/public/s/<code>/<plate>.svg` with a PNG copy beside it. Both are committed, so the site publishes them as they are, for example `https://umanamente.github.io/rfe/s/ru/save.svg`. A Steam description holds 8000 bytes at most and links to about 25 pictures, so the addresses are short. [languages.json](../languages.json) gives the code of each language.

The banner `website/public/s/banner.jpg` and the animations in `website/public/s/d/` have no captions and serve every language. The description names the devices in text below each animation, from left to right.

`website/public/s/g.svg` and `g.png` are the white GitHub mark, 20 pixels, for the link to the source code.

**Keep the file names.** Workshop descriptions link to these addresses. After a change of the site address, paste [every description](../descriptions/README.md) again.

Section headings and the titles of `language` plates in Latin, Cyrillic and Greek use our own industrial letters from `lettering.json`. If a new heading needs a letter that is not there, the script stops and names it. Everything else uses fonts under the SIL Open Font License: Barlow Condensed and Oswald for smaller text and the save plate, Fira Sans Condensed for Greek, WDXL Lubrifont and Noto Sans for Chinese and Japanese, Black Han Sans and Do Hyeon for Korean. The text is saved as shapes, so readers do not need the fonts.
