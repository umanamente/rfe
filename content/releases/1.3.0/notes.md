## Electric wagons, and drones that clear building sites

Construction couriers and caravans now charge from power conduits, parked or on the way. Drones of a parked wagon cut the trees that block your blueprints.

*The notes with a line on the left are for developers.*

### Highlights

**Wagons on electricity**\
![Wagons on electricity](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Couriers and caravans now have a battery and charge from a power conduit within 6 cells, parked or driving. They use chemfuel only when the battery is empty. On a low charge, a wagon follows the conduits or stops beside one to charge. [Read more](https://umanamente.github.io/rfe/devices/logistics/wagons/)

> The new saved key `charge` holds the energy apart from the fuel tank. Wagons from old saves start with an empty battery. `WagonForecast` compares the energy with the route, and `paysWhileDriving` replaces the payment before the trip. 82ae20d

**Drones clear the site**\
![Drones clear the site](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Drones of a parked wagon cut the trees on your blueprints, move wood and other items aside, and then deliver the materials. With two or three drones, one stays free for deliveries. The wagon needs the "Drone bay" upgrade.

> The new job `RFE_WagonDroneClear` uses `JobDriver_WagonDroneClearing`, which extends the plant cutting of the game. It ends when the blueprint or frame is cancelled. The upgrade was called Construction drone bay before. 1d7301d

**All wagons in one window**\
![All wagons in one window](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Choose "Wagon window" on a wagon to see its battery, its upgrades, its settings and why it waits. "All wagons" shows a list and a small map of the colony. A button with a concrete mixer in the bottom bar opens this view.

> `WagonWindow` opens from the new `MainButtonDef` `RFE_Wagons`. The button is visible only while the map has a wagon. `RFE_WagonsKey` starts without a key. 82ae20d

### Also new

- **Couriers and caravans** have two new upgrades. "Battery" stores more energy and reaches up to 12 cells. "Power link" charges them through linked storages at any distance.

  > The new modules are `Module.Battery` with three levels and `Module.PowerLink`. `SupplyLink` has a new saved value `power`, which is on by default. `Enabled` now controls only the materials of a link. 82ae20d

- **Fueling dispensers** load turrets, mortars and automatic loaders of Combat Extended with the ammunition you selected. If you select another kind, they unload the old rounds. [Read more](https://umanamente.github.io/rfe/help/compatibility/)

  > `CombatExtendedReload` registers `Building_TurretGunCE` and `Building_AutoloaderCE` through `Building_FuelingMachine.RegisterRefuelable`. The handler of Combat Extended itself runs only next to Project RimFactory Revived. b6209fe

- **Smart recyclers** leave the ammunition of Combat Extended alone, and drones follow the armor and melee rules of that mod.

  > The new patch for Combat Extended excludes the categories `Ammo` and `WeaponsTurrets` from `PRF_Recycle_Weapon`. It also changes `PRFDrone` and sets `Bulk` for machine frames, robotic arms and drone modules. b6209fe

- **Wagons with too little energy** for a trip keep your order. They leave by themselves once they are charged or refueled.

- **Wagons on the road** accept new settings and upgrades for the queue. You can also remove one upgrade from the queue and keep the others.

  > The old tabs worked only for a parked `Wagon`. `Wagon.Dequeue` removes one module, and `CancelService` still clears the whole queue. 82ae20d

- **Power conduits** light up when they charge a wagon. Red dashes appear when the nearest one is a little too far away.

- **Every wagon** has a name and a number, such as Courier 2. Click the pencil in its window to rename it.

### Fixed

- **Mortars** get shells from a fueling dispenser even while a colonist mans them. This also works without Combat Extended.

  > The colonist at a mortar keeps a reservation on it, so the dispenser skipped it. `Building_FuelingMachine` now ignores the reservation of that colonist. b6209fe

- **Drones** no longer set off traps. They fly over them.

  > The pawn kind of the drones now has `immuneToTraps`. 80dd7f8

### Good to know

- **Couriers and caravans** near a conduit draw up to 10,000 W until they are full. They can drain your batteries to 20% and then take only spare power.

  > Both now have a `CompPowerTrader`, also in existing saves. `WagonPower.Draw` decides how much a wagon may take from the grid. 82ae20d

- **Wireless deliveries and drones** of a courier or caravan wait when its battery and chemfuel run low. The rest is kept for driving.

  > `WagonPower.RoadShare` keeps 20% of the battery capacity. The check counts the charge and the fuel together. 82ae20d

- **The old wagon tabs**, such as "Supplies" and "Links", are gone. Their settings are in "Wagon window". Look for "Wireless delivery" under "More settings".

  > `Tab_WagonSupply`, `Tab_WagonNetwork`, `Tab_WagonDrones`, `Tab_WagonUpgrades` and their base class `WagonTab` are removed. Patches of these classes no longer work. 82ae20d

- **Tell the Modder**, another mod for problem reports, shows the only bug icon if both mods are active. "Report a problem" in the mod settings is then hidden.

  > `ReportMod.HasButtons` is false while `umanamente.tellthemodder` is active. That mod reads `About/TellTheModder.xml`. Answers to earlier reports still arrive. 5d79b27

### Only for developers

- Translations: many `RFE_Wagon` keys of the old tabs are removed, such as `RFE_WagonNetwork`, `RFE_WagonPin` and the `RFE_WagonEffect` keys. The wagon window brings many new ones. 82ae20d

- `TypingKeys` is now a class of its own. Any window of the mod with text fields can implement `ITypingWindow`, so that typed digits do not trigger the hotkeys of the game. Before, this was a part of `DevicePanel`. 82ae20d

- Most values of the wagon upgrades, such as speed, slots and battery size, are now in the class `Gain`. The wagon and its window read the same numbers. 82ae20d

- The release workflow also sends new versions to Nexus Mods. 4703275, 6546aee

- Fifteen illustrated decision records and an index by subject are published. 3dfd88b
