## Arms keep stock, belts cross walls, storage waits

Arms can keep a machine stocked, and belts can cross a finished base. Deconstructing a storage unit no longer destroys its contents by default.

> [!WARNING]
> The colony slaughter rules do not protect trained animals. Check the limits before you turn these rules on in a slaughterhouse.

*The notes with a line on the left are for developers.*

### Highlights

**Stock beside a machine**\
![Stock beside a machine](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
A transfer arm can refill its output to a chosen number of each item and stop. For example, it keeps 20 of an ingredient at a machine. Choose "Keep stocked" in "Arm settings", or "Batches" to move a chosen number at a time. [Live demo](https://umanamente.github.io/rfe/guide/pullers/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

> `ArmRule` holds the job and is saved as `rfeArmJob`, `rfeArmKeep`, `rfeArmBatch` and `rfeArmSmaller`. `takeSingleItems` is still written, and an old save with it loads as a batch of one. `TakeSingleItems` stays public. An idle arm now refuses loads in `AcceptsThing`. d48ab12

**Belts past obstacles**\
![Belts past obstacles](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Drag a belt through a wall or under a machine or another belt to a free cell. The game plans the wall belt or tunnel. Mine natural rock first, and connect the line behind a tunnel to power. [Live demo](https://umanamente.github.io/rfe/guide/belts/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/drawing-belts/)

> `BeltStroke` keeps the cheapest way to each cell on the surface and underground, so a tunnel appears only where the surface is impassable. A tunnel without an exit is left out, with everything after it. 6b77d67

**Storage waits for your choice**\
Deconstructing, packing or moving a storage unit now waits until it is empty. Point at the pause sign above it to wait, unload the items around it or destroy them. [Read more](https://umanamente.github.io/rfe/devices/storage/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

> `StorageClearing` holds the choice. Patches on `WorkGiver_RemoveBuilding.HasJobOnThing` and `WorkGiver_ConstructDeliverResources.InstallJob` hold the work back. A unit with an order takes nothing new. If a unit is destroyed, the map saves its contents in `rfeClearingPiles`. a0839ae

### Also new

- **The refrigerated storage unit** and the fridge I/O port now cool their items without a fridge mod. [Read more](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

  > `PRFCoolDSU` and `PRF_IOPort_IFridge` are now ordinary definitions with `CompProperties_StorageCooler`. RimFridge and Simple Utilities: Fridge replace it with their own cooling. A postfix on `Thing.AmbientTemperature` gives the items their temperature. The port now has `isHopper`. 53f0013

- **Belts** can collect a chosen amount or a full stack with "Batch". By default, an incomplete stack leaves after 10 seconds without new items.

  > `BeltBatch` holds the rule, saved as `rfeBatch` and related keys. An incomplete stack leaves at once when a different item waits behind it. Tunnels and turntables cannot collect. Copied settings include the rule. d48ab12

- **Slaughterhouses** show how many animals you have and can follow the auto-slaughter limits of the colony. Choose in "Slaughter". [Live demo](https://umanamente.github.io/rfe/guide/slaughter/)

  > The choice is saved as `rfeColonyRules` and is off by default, also in old saves. `ISlaughterhouse` has the new property `UseColonyRules`. The machine takes its targets from the `autoSlaughterManager` of the map. 409295c

- **Construction couriers and caravans** can take materials from an archival storage unit. Connect it in "Links". [Read more](https://umanamente.github.io/rfe/devices/logistics/wagons/)

  > The type of `SupplyLink.Store` is now `Building` instead of `Building_MassStorageUnit`. Old links still load. An archive only supplies: it also gives chemfuel for network refueling, but takes nothing back. ffff07a

- **Items on belts and in archives** now count in the resource list. "Do until you have X" bills count belts too. Colonists still need a port for archived items.

  > The postfix on `ResourceCounter.UpdateResourceCounts` adds both. Bills for a single storage area ignore belts. Bills for meat and stone blocks now count archives too. The alerts for food and medicine leave archived items out. 26c5b10, ffff07a

- **Drills** can mark new chunks for hauling. Turn on "Haul chunks" on an auger drill, pulse drill Mk.I or plasma drill.

  > `CompChunkHauling` adds the vanilla `Haul` designation after the chunk is placed. The choice is off by default, saved as `rfeHaulChunks` and part of copied settings. 1cd6d8d

- **The paste grinder** of Vanilla Nutrient Paste Expanded takes food from smart hoppers and from I/O ports in output mode.

  > The grinder finds hoppers only by `VNPE.CompProperties_RegisterToGrinder`. A patch now adds it to `PRF_SmartHopper`, `PRF_IOPort_I` and `PRF_IOPort_IFridge`. The advanced port and the pusher are left out on purpose. b295405

### Fixed

- **Gravships** keep their storage units and cargo when you save in flight, load the game and land.

  > `CompOutputAdjustable` turned its output with the ship while `possibleOutputs` was still empty. The landing stopped with an error. The list is now filled first. d18f0fd

- **Colonists** no longer go hungry because their meal waits at an advanced I/O port they cannot reach. [Behind the scenes](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

  > The food search used the closest port in a straight line. It now asks `AdvancedIO_PatchHelper.CanUse` for a port of the same storage unit that the pawn can walk to. Other jobs that use ports follow the same rule. d0226cf

- **Ports** keep their links while their storage unit is on another map. [Behind the scenes](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

  > `PortLinks` now owns the list of ports. A link ends only when the unit is destroyed or its map is gone. Before, spawning an archive on another map changed the list while it was being read. Archive ports and `Building_PaperclipDuplicator` no longer reach storage on another map. 22a57d2

- **Bills** can use a walled-off storage unit through an advanced I/O port when "Toggle the Advanced IO CanReach Patch" is on. It is off by default.

  > The ingredient search of the game never looks into a closed unit. `RemoteBillIngredients` repeats a failed `TryFindBestIngredientsHelper` with the items that a port can hand over. `RemoteBillPickup` waits for each ingredient. 3da4292

- **Bills with a target** no longer count products inside an assembler twice.

  > The resource counter already included the assembler queue, and `CountProducts` added it again. `QueuedInCounter` now marks what the counter has seen. `CountValidThing` checks quality, hit points, material and tainted, also for archived items. 26c5b10

- **Archival storage units** take deliveries and trade only with power. Deliveries also need room and colonist access.

  > The archive now implements `IHaulEnroute`, so several colonists can deliver at once. It holds exactly 10,000 stacks, and a full one still fills partial stacks. Older saves above the limit keep their items. c7dc350

- **Silver** in powered storage units now pays for services.

  > The game counted this silver, but `TradeUtility.LaunchThingsOfType` looks only at the cells of trade beacons. A new prefix takes the payment from powered digital and archival units first. The original method takes the rest. c7dc350

- **Output ports** now hand out packed buildings from a digital storage unit.

  > The search compared the filter with the definition of the package, which no filter lists. `MayAllow` now lets every `MinifiedThing` through to the check of the building inside. 45dfebc

- **Drones** work again after you remove a mod that had given them a job. They keep what they carry.

  > Without that mod, the save restores neither the definition nor the driver of the job. The prefix on `Pawn_JobTracker.EndCurrentJob` now drops such a job for every `Pawn_Drone` and keeps the cargo. The drone looks for work on its next tick. 85274e6

- **Large archives** slow the game down less. The game no longer checks every stack all the time. [Behind the scenes](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

  > `StoredContents` sorts the items by `tickerType` and visits only those that are due, such as food that can rot, at the same moments as before. Ports find stacks through an index by kind. The save format does not change. 81fb7b9

### Good to know

- **Arms and machines with a limit** but no zone may stop earlier, because items on belts and in archives now count. The mod settings can turn this off. [Read more](https://umanamente.github.io/rfe/help/mod-settings/)

  > The settings are `CountBeltCargo` and `CountArchive`, both on by default. They are saved as `RFE_CountBeltCargo` and `RFE_CountArchive`. Without `CountArchive`, only bills count archived items. 26c5b10, ffff07a

- Turn on "Unload storage units before deconstruction" in the mod settings to skip the choice. It replaces the old option to keep items.

  > The option keeps its place in the settings, but `PRF.Settings.TurnOffDsuDestroy.Label` has a new text. It still sets `destroyContainsItems` to false. True now means that the unit waits for an answer instead of destroying the contents. a0839ae

- The "Extraction" button on transfer arms is now "Arm settings". Arms in older saves keep their choice.

  > `ArmSettingsCommand` and `ArmSettingsWindow` replace `ExtractionCommand` and `ExtractionWindow`. The language keys now begin with `RFE_ArmSettings_` instead of `RFE_Extraction_`. The button also has a new picture. d48ab12, 642dad0

### Only for developers

- `Patch_WealthWatcher_CalculateWealthItems`, its two language keys and `Building_ColdStorage.GetItemWealth` are removed. The patch was never applied and its option was never shown. The game itself counts the contents of every container. ffff07a

- `AdvancedIO_PatchHelper.GetClosestPort` has new parameters: it takes a pawn instead of a map. `Patch_Reachability_CanReach.CanReachThing` is removed. d0226cf

- `Building_ColdStorage` implements `IThingHolderTickable` and returns false for `ShouldTickContents`. The archive visits its contents itself. 81fb7b9

- `DevicePanel` is a new base class for small windows above the command bar. The windows for arms and belt batches use it. It also patches `WindowStack.HandleEventsHighPriority`, so typed digits do not change the game speed. d48ab12

- The load folder `Compatibility/Fridges` is gone, because both refrigerated buildings are now in the main definitions. The load order numbers of the later compatibility folders moved down by one. 53f0013

- Work on the mod now goes to the `develop` branch, and `main` holds what players have. Open pull requests against `develop`. The new file `AGENTS.md` holds the rules of the repository. 00302bf
