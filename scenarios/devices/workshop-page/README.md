# Devices for the Workshop page

A showroom with one clean stand and a still camera for each device. The animations of the Workshop page come from it.

The files belong to revision `1899342` of the mod, which is `v22` of the [promotional film](../../promo-film/README.md). Copy them over that checkout and film the take:

```powershell
dotnet run --project Tests/Runner -c Release -- --promo --shot devices --timeout 1500
```

To film only some stands, write their names with commas between them into a text file and set the environment variable `RFE_DEVICE_LIST` to its full path. [device-crops.py](../../../tools/video/composition/device-crops.py) cuts the square pictures out of the frames.
