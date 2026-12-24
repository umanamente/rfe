# Video tools

| Script | Use |
|---|---|
| [composition/promo-film-v11.ps1](composition/promo-film-v11.ps1) | Joins the take `finale` of v11 of the [promotional film](../../scenarios/promo-film/README.md) |
| [composition/promo-film-v12.ps1](composition/promo-film-v12.ps1) | Joins the take `film` of v12, without logo and music |
| [composition/smooth-belts.py](composition/smooth-belts.py), [composition/smooth-belts-junction.py](composition/smooth-belts-junction.py) | Compare [two builds of the conveyors](../../scenarios/logistics/smooth-belts/README.md) |
| [composition/device-crops.py](composition/device-crops.py) | Cuts squares out of the [device takes](../../scenarios/devices/workshop-page/README.md) |
| [encoding/promo-clips.ps1](encoding/promo-clips.ps1) | Encodes the separate clips of the first drafts and draws the pointer. Put pictures of an arrow (`cursor.png`) and a ring (`click.png`) beside the script |

From v12b on, the promotional film brings its own editing scripts in `Tests/Scenarios/Promo/Assembly/`. All tools need ffmpeg, and the Python scripts for pictures also need Pillow.
