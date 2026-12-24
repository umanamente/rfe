# Clips of the demonstration colony

Eight short clips and the stills of a working colony: belt speeds, sorting, storage, processing, drones, a wagon, a terminal and a drill.

The files belong to revision `58fa14e` of the mod, which is kept in the archive of its maintainer. Copy them over that checkout and film everything, or name single shots from `Colony.json`:

```powershell
dotnet run --project Tests/Runner -c Release -- --colony --timeout 1200
dotnet run --project Tests/Runner -c Release -- --colony --shot clip-belts --timeout 1200
```
