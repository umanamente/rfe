# Smooth belts, before and after

Films cargo on conveyors at a steady clock, once with an older and once with a newer build of the mod.

The files belong to revision `c10db1c` of the mod, which is `v16` of the [promotional film](../../promo-film/README.md). Copy them over that checkout. Three scenes use the same place in the project, so copy the one you need to `Tests/Scenarios/Performance/BeltFilm.cs`:

| File | Scene |
|---|---|
| `BeltFilm.cs` | Free flow, a blocked queue and dense flow |
| `BeltFilm-hopper.cs` | Cargo at a hopper |
| `BeltFilm-junction.cs` | A turntable beside a busy line |

Keep the other two files out of the checkout. Then run this for each build:

```powershell
dotnet run --project Tests/Runner -c Release -- --belts --timeout 1200 --package <folder of the built mod>
```

[smooth-belts.py](../../../tools/video/composition/smooth-belts.py) and [smooth-belts-junction.py](../../../tools/video/composition/smooth-belts-junction.py) join two runs into a comparison. They take the full path of the old run, the full path of the new run and the output file.
