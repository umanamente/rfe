# Promotional film

One command builds a ranch and a factory in a private copy of the game and films separate clips.

```powershell
dotnet run --project Tests/Runner -c Release -- --promo --shot intro --shot ui-belt --timeout 2400
```

It needs Windows, RimWorld 1.7, Biotech, Harmony and the Workshop copy of RimFridge. Biotech supplies the toxalope, and RimFridge enables the refrigerated storage unit. The run uses a new profile, so your saves and mod list stay untouched. Without `--shot` it films every take, which can take half an hour and about 40 GB.

## Takes

| Takes | Content |
|---|---|
| `intro` | A pasture without machines, then the arm of a slaughterhouse. The camera moves on to the machines. For this one sheep the scenario extends the range and slows the arm, on the way there and back. It also extends the reach of the shearer and the milker, which is one cell in the mod. The claw closes at 3.92 seconds to match the music. The workshops follow, with one extra carcass and no corn or rice on the belt, and then the camera moves slowly through a lived-in base. This base replaces the warehouse and the halls behind it only when `intro`, `finale`, `film` or `preview` is filmed alone. Goods on its belt, people, loose materials and dirt are put in place just before the film. The outlet of the storage opens only when the camera comes near. At 38 seconds the film cuts to the mine and follows the belt to the furnaces. At 54 seconds it cuts to the storage hall, where wagons are loaded, at 70 to the fields and at 78 to the building site. Every scene lasts a multiple of eight seconds, which are four bars at the 120 beats per minute of the music. The orders of the wagons, their stock targets, the loads of the porters and the loose goods for the drones come from the scenario. Crops ripen and construction starts shortly before their scenes. At 86 seconds a greenhouse follows, and at 94 a laboratory with a robot workshop. From there the camera rises until the whole map is visible, while evening falls. The film ends with the music at 111.6 seconds |
| `finale` | The end of `intro` from 86 seconds, and a sample of the fast move from 13.5 to 16.5 seconds. The rest runs without pictures. It films 60 frames per second. On fast camera moves each frame gets three more exposures, `frameNNNNNN-1.jpg` to `-3.jpg`, which hold PNG data. Their average with the frame gives motion blur |
| `film` | All of `intro` in one contiguous take of 60 frames per second, with the exposures described above. It needs up to 40 GB |
| `preview` | The same run, but only two pictures per second. Use it to check a change before filming |
| `tour`, `overview` | One camera move along the whole factory |
| `pasture`, `slaughterhouse`, `armored`, `harvesters`, `sorting`, `tailor`, `kitchen`, `storage`, `mine`, `assembly`, `drones`, `laboratory` | Close views of one section |
| `wagon` | A construction wagon drives to a planned house and builders take wood from it |
| `ui-…` | The player opens windows and builds. The clip includes the interface |
| `stills` | A close view of the pasture, then 30 tiles of 32 by 18 cells. In rows of six they form one picture of the whole map |
| `explore` | A list of the visible controls for writing new clips |

The map was enlarged after the last filming. The cameras of all takes except `intro`, `stills` and `explore` still point at the old layout and need new positions.

[PromoFactory](../../../Tests/Scenarios/Promo/PromoFactory.cs) builds the base together with [PromoMine](../../../Tests/Scenarios/Promo/PromoMine.cs), [PromoWorkshops](../../../Tests/Scenarios/Promo/PromoWorkshops.cs), [PromoEstate](../../../Tests/Scenarios/Promo/PromoEstate.cs), [PromoYard](../../../Tests/Scenarios/Promo/PromoYard.cs), [PromoFinale](../../../Tests/Scenarios/Promo/PromoFinale.cs), [PromoPrinters](../../../Tests/Scenarios/Promo/PromoPrinters.cs), [PromoTraffic](../../../Tests/Scenarios/Promo/PromoTraffic.cs) and [PromoScenery](../../../Tests/Scenarios/Promo/PromoScenery.cs). [PromoCast](../../../Tests/Scenarios/Promo/PromoCast.cs) directs people and animals, and [PromoClips](../../../Tests/Scenarios/Promo/PromoClips.cs) holds the script of each clip.

## The whole film on one computer

[film.ps1](../../../Tests/Scenarios/Promo/Assembly/film.ps1) films the take `film`, joins its frames, draws the logo, adds the music and writes two files of 111.6 seconds. `film.mp4` is clean. `film-with-grid.mp4` shows scene numbers, map sectors and seconds for notes about a scene.

```powershell
Tests\Scenarios\Promo\Assembly\film.ps1 -Music D:\music.mp3 -Out D:\film
```

It also needs ffmpeg, Node.js, Python and Chrome or Edge. Nothing is uploaded. The game draws as fast as the computer allows while the film clock advances one step for each picture, so a slow moment never loses a frame. An NVIDIA card encodes the film when ffmpeg can use it. `-Software` selects the processor instead. The music is not part of the repository. With `-Run <folder of an earlier run>` it joins existing frames again. With `-DeleteFrames` it removes the frames after a successful film.

## What is staged

Machines, belts, drones and the wagon work by their usual rules. The scene around them is arranged:

- power has no limit, and the displayed surplus is a fixed number;
- wool, milk and part of the crops are renewed between and during takes;
- the shearer and the milker serve their animals in turn, while in the mod all animals of a cycle are served at once;
- furnaces, masons and the refinery beside the main bus finish an order in about two seconds, crates in the shafts are refilled, and the crates at the end of the bus are emptied;
- miners stand at their mine shafts when the scene starts, and then mine and carry the stones by the usual rules, while the others strike a wall that never breaks;
- art machines print a sculpture in seconds and show the finished piece longer than in the game;
- the art machine beside the wagons hides its work under frosted glass, and the scenario makes the result the legendary Pegasus, which is a matter of chance in the game;
- animals keep away from the cowboy in the first shot;
- machines that break down by chance are repaired at once;
- the generator of the power room burns fuel faster and smokes, and the batteries charge while the camera passes;
- each slaughterhouse receives a quota for one chosen animal at a time;
- drills produce their usual batches at a much shorter interval;
- crates and storage units are filled in advance, and the swords beside the assemblers have a preset quality;
- the wind blows steadily, because a calm of the game can stop the movement of grass for hours;
- industrial displays run on the clock of the film, because the game is paused between frames;
- the batteries of the base start at 5, 20, 50, 80 and 100 percent;
- on the mine's upper belt, goods disappear behind the edge of the picture so that the belt keeps moving;
- builders start beside their work, half of the planned walls get their materials at once, and the walls of the building site already have most of their work done;
- wagons on the road beside the building site drive by themselves, but the scenario gives them their orders and engine upgrades, and the camera keeps the pace of one of them;
- the caravan that turns in the finished garage finds its way by itself, but the way is free of builders, goods and dirt, and the turn starts shortly before the scene;
- dusk falls on the building site at once, so that its lamps are visible;
- people and pets keep to allowed areas without machines, and people put goods into crates and wagons from the side;
- the sun of the last scenes follows the clock of the film;
- drones of the greenhouse return to their station one by one on a call from the scenario, because they would work without a break;
- some ripe crops of the greenhouse turn into loose harvest, so that every growing zone puller has work;
- dirt disappears from the greenhouse and the laboratory;
- the benches of the robot workshop get their orders and materials just before their scene;
- part of the products on the belt of the robot workshop come from the scenario;
- weather, chance events, advice and the power grid overlay are switched off;
- colonists finish planned belts and walls in a time lapse.

## The pointer

[PlayerHand](../../../Tests/Scenarios/Promo/PlayerHand.cs) sends clicks, drags and typing through the game's own input, so the real mouse stays free. The pictures contain no pointer. `colony.json` stores its position and button state for each frame, and the pointer is drawn while the clip is encoded. The switch in the `ui-slaughter` clip is the one exception: the scenario sets it at the moment of the click.

A failed take does not stop the others, but the run then ends with FAIL. Frames are written to `artifacts/machine-tests/<run>/colony/<take>/` at 30 frames per second, except `finale` and `film`. Keep them out of Git.
