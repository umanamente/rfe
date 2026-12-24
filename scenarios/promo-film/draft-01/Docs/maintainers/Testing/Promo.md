# Promotional film

One command builds a ranch and a factory in a private copy of the game and films separate clips. Nothing is joined or scored here. The clips are source material for editing.

```powershell
dotnet run --project Tests/Runner -c Release -- --promo --shot intro --shot ui-belt --timeout 2400
```

It needs Windows, RimWorld 1.7, Biotech and Harmony. Biotech supplies the toxalope. The run uses a new profile, so your saves and mod list stay untouched. Without `--shot` it films every take, which can take half an hour and about 40 GB.

## Takes

| Takes | Content |
|---|---|
| `intro` | A pasture, then the arm of a slaughterhouse. The camera moves on to the machines beside the pen |
| `tour`, `overview` | One camera move along the whole factory |
| `pasture`, `slaughterhouse`, `armored`, `harvesters`, `sorting`, `tailor`, `kitchen`, `storage`, `mine`, `assembly`, `drones`, `laboratory` | Close views of one section |
| `wagon` | A construction wagon drives to a planned house and builders take wood from it |
| `ui-…` | The player opens windows and builds. The clip includes the interface |
| `stills`, `explore` | Test pictures of all sections, and a list of the visible controls for writing new clips |

[PromoFactory](../../../Tests/Scenarios/Promo/PromoFactory.cs) builds the base, [PromoCast](../../../Tests/Scenarios/Promo/PromoCast.cs) directs people and animals, and [PromoClips](../../../Tests/Scenarios/Promo/PromoClips.cs) holds the script of each clip.

## What is staged

Machines, belts, drones and the wagon work by their usual rules. The scene around them is arranged:

- power has no limit, and the displayed surplus is a fixed number;
- wool, milk and part of the crops are renewed between and during takes;
- each slaughterhouse receives a quota for one chosen animal at a time;
- weather, chance events, advice and the power grid overlay are switched off;
- colonists finish planned belts and walls in a time lapse.

## The pointer

[PlayerHand](../../../Tests/Scenarios/Promo/PlayerHand.cs) sends clicks, drags and typing through the game's own input, so the real mouse stays free. The pictures contain no pointer. `colony.json` stores its position and button state for each frame, and the pointer is drawn while the clip is encoded. The switch in the `ui-slaughter` clip is the one exception: the scenario sets it at the moment of the click.

A failed take does not stop the others, but the run then ends with FAIL. Frames are written to `artifacts/machine-tests/<run>/colony/<take>/` at 30 frames per second. Keep them out of Git.
