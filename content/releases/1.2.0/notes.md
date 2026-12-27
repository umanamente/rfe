## Report problems in the game, harvest goes onto belts

You can report a problem from inside the game, without an account. Harvested crops, stone chunks, ore, wool and milk now go onto the belt at the output instead of under it.

*The notes with a line on the left are for developers.*

### Highlights

**Reports from the game**\
![Reports from the game](https://umanamente.github.io/rfe/releases/1.2.0/report.jpg)\
When a machine misbehaves, click the small bug icon in its panel, or use "Report a problem" in the mod settings. You need no account, and answers from the developer appear in the main menu. The report includes the game log, the mod list and, in a colony, a screenshot that you can turn off. [Read more](https://umanamente.github.io/rfe/help/mod-settings/)

> `ReportSetup` connects the namespace `ModReports` to this mod. New patches: `MainTabWindow_Inspect.DoInspectPaneButtons` and `UIRoot_Entry.UIRootUpdate`. Answers are checked once per game start, only after a sent report. Only release builds contain the server address. 73d2bf5

### Also new

- **Assemblers** show the recipes they have learned in the bill list of the mod Nice Bill Tab.

  > Nice Bill Tab reads `ThingDef.AllRecipes`, but assemblers keep learned recipes in each building. `Patch_NiceBillTab_Recipes` replaces these calls with `Patch_ITab_Bills_FillTab.GetAllRecipes`. f9db4fa

### Fixed

- **Nano cultivators, auger and pulse drills**, shearers, milkers and animal harvesters put products on the belt at their output. Before, the products landed under the belt.\
  ![Nano cultivators, auger and pulse drills](https://umanamente.github.io/rfe/releases/1.2.0/harvest.jpg)

  > `PRFMapComponent.Deliver` offers the product to the belt first. If the belt has no room, the product waits in the existing retry queue, which is saved with the map. Seeds from SeedsPlease take the same way. 7adbcd3

- **Drone cultivators** fill large bare fields faster. Their drones now sow the empty cells they know of while the station checks the field for ripe crops.

  > `DroneFieldPass.Request` returned `Pending` during each repeated harvest search, so drones waited. It now returns `Exhausted` when the last full search found nothing and sowing targets are known. 5423133

- **Storage units** no longer show their contents as a long row of stacks across the map when you play with the 3D mod IsoRim.

  > IsoRim bakes item models in its own prefix on `SectionLayer_ThingsGeneral.TakePrintFrom`, before `Thing.Print` runs. `Patch_IsoRim_StoredItems` adds a prefix with `Priority.First` that skips hidden items. 5b7ad9d

- **Output cells** of selected machines stay visible when a belt lies on them. The belt used to cover the marker.\
  ![Output cells](https://umanamente.github.io/rfe/releases/1.2.0/marker.jpg)

  > The game draws cell markers at render queue 2900 and belts draw at 2901. The new `CellMarker.Draw` uses 2950. It replaces `GenDraw.DrawFieldEdges` for output cells, arm inputs and some work areas, but not everywhere. c4ebe34

- **The atomic reconstructor** of the Insanity add-on finds items when you type capital letters in its search.

  > `ITab_AtomicReconstruction` compared a lowercase label with the text exactly as typed. The search now ignores case. 6ba8644

### Good to know

- **Full belts** can now pause nano cultivators, auger and pulse drills, shearers, milkers and animal harvesters. Animals keep their wool and milk until there is room.

  > `PRFMapComponent.OutputBlocked` is true while a full stack or three separate products of a machine wait. With a belt at the output, the warning for a blocked output appears only then, not during a short wait. 7adbcd3

- **Reports through GitHub or Steam** are public, and GitHub needs an account. The report window offers both in case direct sending does not work.

### Only for developers

- Every build runs the .NET analyzers with the rules from `.editorconfig`, and each finding stops the build. 519aa44

- Invalid `Chance`, `Weight`, `Count` or `Quality` values in the bonus yields of `ModExtension_ModifyProduct` now write an error to the log. Before, they became 0 without a message. 519aa44

- `SeedsPleaseSupport.CreatePlantSeeds` now takes the machine instead of the map: `CreatePlantSeeds(Plant, Building, IntVec3)`. 7adbcd3

- Eleven new decision records explain machine behaviour and performance. 4defa71

- The release workflow checks the website before a release and publishes it right after. It also waits longer for a busy language model and shows what the models are doing. 0cf93da, 0a5341f
