# Workshop plates

The headings of the Steam Workshop description and the plate about saves, in the 13 languages of the mod. The plate `language` tells readers whether the mod speaks their language, so English has none.

`"supported": false` marks a language that RimWorld and Steam have and the mod does not have yet. Its plate shows a red cross. When the translation is ready, remove that line and write the other texts: the plate turns green at the same address.

`texts.json` holds the texts. Languages use Steam's own codes. After a change, build the plates:

```sh
cd tools/graphics/rendering/steam-plates
npm ci
npm run build
```

The result goes to `website/public/steam/<language>/<plate>.svg` with a PNG copy beside it. Both are committed, so the site publishes them as they are, for example `<site>/steam/russian/save.svg`.

The banner `website/public/steam/banner.jpg` and the animations in `website/public/steam/devices/` have no captions and serve every language. The description names the devices in text below each animation, from left to right.

**Keep the file names.** Workshop descriptions link to these addresses. After a change of the site address, replace the links in every description.

Section headings and the titles of `language` plates in Latin, Cyrillic and Greek use our own industrial letters from `lettering.json`. If a new heading needs a letter that is not there, the script stops and names it. Everything else uses fonts under the SIL Open Font License: Barlow Condensed and Oswald for smaller text and the save plate, Fira Sans Condensed for Greek, WDXL Lubrifont and Noto Sans for Chinese and Japanese, Black Han Sans and Do Hyeon for Korean. The text is saved as shapes, so readers do not need the fonts.
