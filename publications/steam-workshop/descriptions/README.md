# Workshop descriptions

The text of the mod's page on Steam in 26 languages.

| File | Contents |
|---|---|
| `template.bbcode` | The layout for all languages: order, headings, links, pictures and animations |
| `<language>.json` | The texts of one language. Languages use Steam's own codes |
| `../languages.json` | The short name of the picture folder of each language. The order is that of the list of languages in the description |

A change of the layout needs one edit in the template. A new text needs a `{{name}}` in the template and a line with this name in every JSON file. `""` leaves the line out in that language. The Russian, Ukrainian and Greek texts are shortened this way, because letters of these alphabets take two bytes.

The program fills in `{{site}}`, `{{repository}}`, `{{folder}}`, the list `{{languages}}` of the languages that the mod speaks, and `{{gap}}`, the space after a bold title that Chinese and Japanese do not use.

## Copy to Steam

The [page with all descriptions](https://umanamente.github.io/rfe/steam/) copies the text of a language and opens the right form on Steam. Paste the text there and save. The page remembers in the browser which texts you have pasted, and a changed text is marked as new again. Search engines and the site's own search do not list it.

Without the site, this writes the same texts to `generated/steam/`:

```sh
node tools/publishing/steam.mjs
```

Steam takes less than 8000 bytes, and a line break counts twice. `npm test` checks the size, the tags, the pictures and the links.
