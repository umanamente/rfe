# Promotional film

Every version of the scenario behind the promotional film, from the first drafts to v31. Each folder is a snapshot of one revision of the mod and keeps the paths of the mod repository.

| Path in a snapshot | Content |
|---|---|
| `Tests/Scenarios/Promo/` | The map, the actors, the camera and the script of each take |
| `Tests/Scenarios/Promo/Assembly/` | Editing: joins the frames and adds the logo and the music (from v12b on) |
| `Tests/Framework/Protocols/`, `Tests/Runner/`, `Tests/Projects/` | The parts of the test program that start the film |
| `Docs/maintainers/Testing/Promo.md` | Instructions of that version |

## Film a version again

1. Check out the mod at the revision from the table. The revisions predate the public history of the mod and are kept in the archive of its maintainer. On another revision, copy the snapshot over the checkout and adapt it where the mod has changed.
2. From v12b on, run `Tests\Scenarios\Promo\Assembly\film.ps1 -Music <file> -Out <folder>`. For older versions follow `Promo.md` of the snapshot and use the scripts in [tools/video](../../tools/video/).

The music is not part of this repository. The result shows the same scenes, but not the same pictures, because chance plays a part in the game.

## Versions

| Folder | Mod revision | Change |
|---|---|---|
| `draft-01` | `57627d8` | Separate clips of a staged factory and its interface |
| `draft-02` | `4913238` | Larger map with a mine, workshops and more fields |
| `draft-03` | `ce2d413` | Larger pasture |
| `draft-04` | `2c1d3d2` | Opening with a long reach of the claw |
| `draft-05` | `4cd9ba1` | Four pasture machines around one belt |
| `draft-06` | `eb4884c` | Shearer and milker reach animals a few cells away |
| `draft-07` | `05f5014` | Opening timed to the music |
| `draft-08` | `9e82c26` | Opening continues to the warehouse |
| `draft-09`, `draft-10` | `036ac46`, `4d6b63e` | Sketches of industrial zones |
| `draft-11` | `d2aff0f` | A lived-in base instead of the warehouse |
| `v09` | `b648da2` | Cuts to five more scenes |
| `v10` | `16ebeb1` | Mine with the way to the furnaces, loading of wagons |
| `v11` | `83754ab` | Greenhouse, laboratory, ascent and logo |
| `v12` | `bfe579d` | The whole film in one take of 60 frames per second |
| `v12b` | `70b2f26` | Filming and editing with one command |
| `v13` | `9bd1c96` | Main bus of four lanes, seven furnaces |
| `v14` | `2b40d4a` | Mine shafts of the mod |
| `v15-draft`, `v15` | `cd4253a`, `b4db5de` | Art machines, a caravan that turns in a garage |
| `v16` | `c10db1c` | Traffic above the building site |
| `v17` | `50c4179` | Faster filming, the first sheep stands still |
| `v18` | `da2c9cb` | Laboratory at work, a caravan changes lanes |
| `v19` | `7a193ee` | Only females at the milker |
| `v22` | `1899342` | The sign of the logo lands on the beat |
| `v25` | `ec8e0c9` | Level pass over the workshops |
| `v26`, `v26-again` | `76aa245`, `7983764` | One zoom on the way out of the food hall. The camera returned to it after v28 |
| `v27` | `4cf2ee6` | No zoom in the opening and the laboratory |
| `v28` | `598494c` | Close view of the cowboy |
| `v29`, `v29-again` | `bb42b7d`, `3ad322e` | Plants stand still once the camera moves. The pass returned to it after v30 |
| `v30` | `a9145e5` | The pass over the workshops swings |
| `v31` | `46d03e3` | Workshops at their full height |

Four films have no scenario of their own. v20 and v21 are v19 with other music, and v23 is v22 with other music. v24 is v23 with a slight blur, see [soften-v24.txt](../../projects/video/promo-film/soften-v24.txt).

Some films were joined from several runs. A complete run of the scenario replaces them.

| Film | Frames 0–2279 | Frames 2280–5639 | Frames 5640–6696 |
|---|---|---|---|
| v25, v26 | own run | v19 | v19 |
| v27 | own run | v19 | own run |
| v28 | own run | v19 | v27 |
| v30, v31 | own run | v29 | v29 |
