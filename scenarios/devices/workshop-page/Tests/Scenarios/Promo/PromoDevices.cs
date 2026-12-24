using HarmonyLib;
using ProjectRimFactory.AnimalStation;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>A showroom north of the factory. Each device has its own clean stand and one still camera.</summary>
    private sealed partial class PromoFactory
    {
        private sealed record Booth(string Name,IntVec3 Place,float X,float Z,float Zoom,float Seconds);
        private readonly List<Booth> stands = [];
        private readonly List<(IntVec3 Cell,string[] Goods,int Period,int Phase)> feeds = [];
        private readonly List<IntVec3> litter = [], patch = [];
        private readonly List<Action> openings = [];
        private readonly Dictionary<string,Action> cues = [];
        private readonly List<(Building_ProgrammableAssembler Machine,int Ticks)> quick = [];
        private readonly List<(Wagon Wagon,IntVec3 Place)> parade = [];
        private int fed;
        private Store dump, depot;
        private readonly List<Action> spills = [];

        private IEnumerable<int> Showroom()
        {
            Herd();
            Exhibit();
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            clock = -20;
            for (int i = 0; i < 240; i++) { if (i == 60) Supply(); if (i == 60) foreach (var act in openings) act(); Advance(5); clock += 5 / 60f; Direct(5); Tend(5); Print(); if (i % 40 == 0) Replenish(); yield return 0; }
            string only = Environment.GetEnvironmentVariable("RFE_DEVICE_LIST") ?? "only.txt";
            var chosen = File.Exists(only) ? File.ReadAllText(only).Trim().Split(',').Where(n => n != "").ToArray() : [];
            foreach (var stand in stands.Where(s => chosen.Length == 0 || chosen.Contains(s.Name)))
            {
                shift = stand.Place;
                var place = (stand.Place.x + stand.X,stand.Place.z + stand.Z,stand.Zoom);
                shift = IntVec3.Zero;
                if (parade.FirstOrDefault(p => p.Place == stand.Place) is { Wagon: { } car })
                {
                    shift = stand.Place;
                    Send(car,7,0,Rot4.East);
                    shift = IntVec3.Zero;
                }
                MorningClock();
                Supply();
                shift = stand.Place;
                foreach (var stranger in Map.mapPawns.AllPawnsSpawned.Where(p => p.Faction == null && Rect(-8,-8,8,8).Contains(p.Position)).ToArray()) stranger.Destroy();
                if (cues.TryGetValue(stand.Name,out var cue)) cue();
                foreach (var thing in Rect(-8,-8,8,8).Cells.SelectMany(c => c.GetThingList(Map)).Where(t => t is Building && t.def.defName != "HiddenConduit").Distinct().ToArray())
                    Report($"  {stand.Name} {thing.def.defName} {thing.Position - Origin}: {thing.GetInspectString().Replace("\n"," | ")}");
                shift = IntVec3.Zero;
                for (int i = 0; i < 30; i++) { Advance(2); clock += 2 / 60f; Direct(2); Tend(2); Print(); if (i % 10 == 0) yield return 0; }
                foreach (int wait in stage.Settle(place)) yield return wait;
                Report($"Stand {stand.Name} from frame {stage.rolled.GetValueOrDefault("devices")}");
                float last = 0;
                foreach (int wait in stage.Roll("devices",new PromoCamera((0,place.Item1,place.Item2,place.Item3),(stand.Seconds,place.Item1,place.Item2,place.Item3)),second =>
                {
                    clock += second - last;
                    last = second;
                    Direct(2);
                    Tend(2);
                    Print();
                    if (FilmTick % 60 < 2) Replenish();
                    Slaughter(house);
                    Slaughter(bunker);
                    foreach (var machine in orders.Keys.Where(m => m != house && m != bunker).ToArray()) Slaughter(machine);
                    foreach (var (wagon,_) in parade) Drive(wagon);
                    if (second > stand.Seconds - .1f && ready.Add("end " + stand.Name))
                        foreach (var belt in Map.listerBuildings.AllBuildingsColonistOfClass<Building_BeltConveyor>().Where(b => b.Position.InHorDistOf(Origin + stand.Place,9)))
                            Report($"  end {stand.Name} {belt.Position - Origin - stand.Place} {belt.Rotation} carries {belt.Carrying()?.LabelShort ?? "-"}, power {belt.GetComp<CompPowerTrader>().PowerOn}: {belt.GetInspectString().Split('\n').Last()}");
                })) yield return wait;
            }
        }

        private void Supply()
        {
            foreach (string name in new[] { "Steel","Jade","Cloth" })
                for (int held = depot.StoredItems.Where(t => t.def.defName == name).Sum(t => t.stackCount); held < 3000; held += 75)
                {
                    var stack = ThingMaker.MakeThing(ThingDef.Named(name));
                    stack.stackCount = Math.Min(75,stack.def.stackLimit);
                    depot.HandleNewItem(stack);
                }
        }

        private void Tend(int step)
        {
            fed += step;
            foreach (var (cell,goods,period,phase) in feeds)
            {
                int now = (fed + phase) / period;
                if (now == (fed + phase - step) / period) continue;
                if (cell.GetFirstThing<Building_BeltConveyor>(Map) is { } belt && belt.Carrying() == null) belt.AcceptsThing(Make(goods[now % goods.Length]));
            }
            foreach (var machine in orders.Keys) if (fed < 1200) machine.Settings.Clear();
            foreach (var machine in consumers) if (machine.Spawned) machine.GetComp<CompPowerTrader>().PowerOn = true;
            if (dump.StoredItems.Count() > 300) foreach (var item in dump.StoredItems.ToArray()) item.Destroy();
            if (fed % 45 < step) foreach (var act in spills) act();
            if (fed % 90 < step)
                foreach (var plant in patch.Select(c => c.GetPlant(Map)).Where(p => p != null && p.LifeStage != PlantLifeStage.Sowing).InRandomOrder().Take(5)) plant.Growth = 1;
            if (fed % 240 < step)
                foreach (var cell in litter)
                    foreach (var thing in cell.GetThingList(Map).Where(t => t.def.category == ThingCategory.Item && t.def.defName != "Hay" || t is Filth).ToArray()) thing.Destroy();
            foreach (var (machine,ticks) in quick)
            {
                var order = CurrentOrder.GetValue(machine);
                if (order == null) continue;
                var left = AccessTools.Field(order.GetType(),"WorkLeft");
                float total = (float)AccessTools.Field(order.GetType(),"WorkTotal").GetValue(order);
                left.SetValue(order,Mathf.Max(1,(float)left.GetValue(order) - total * step / ticks));
            }
        }

        private static Thing Make(string name)
        {
            var def = ThingDef.Named(name);
            var item = ThingMaker.MakeThing(def,def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            item.stackCount = Math.Min(25,def.stackLimit);
            return item;
        }

        private void Exhibit()
        {
            int column = 0;
            void Show(string name,float x,float z,float zoom,float seconds,bool grass,Action build)
            {
                int i = column++;
                shift = new IntVec3(-72 + 16 * (i % 10),0,51 + 18 * (i / 10));
                try
                {
                    foreach (var cell in Rect(-8,-8,8,8))
                    {
                        works[cell] = false;
                        Map.roofGrid.SetRoof(cell,null);
                        foreach (var thing in cell.GetThingList(Map).Where(t => t is not Pawn).ToArray()) if (!thing.Destroyed) thing.Destroy();
                        Map.terrainGrid.SetTerrain(cell,grass ? TerrainDefOf.Soil : DefDatabase<TerrainDef>.GetNamed("Concrete"));
                        var wire = ThingMaker.MakeThing(ThingDef.Named("HiddenConduit"));
                        wire.SetFactionDirect(Faction.OfPlayer);
                        GenSpawn.Spawn(wire,cell,Map);
                    }
                    build();
                    if (grass) foreach (var cell in Rect(-8,-8,8,8)) if (cell.GetEdifice(Map) == null && cell.GetPlant(Map) == null) Grow("Plant_Grass",cell,Rand.Range(.6f,1f));
                    stands.Add(new(name,shift,x,z,zoom,seconds));
                }
                catch (Exception e) { Report($"Mismatch: stand {name}: {e}"); }
                finally { shift = IntVec3.Zero; }
            }
            void Feed(int x,int z,int period,int phase,params string[] goods) => feeds.Add((Cell(x,z),goods,period,phase));
            void Drain(int x,int z)
            {
                foreach (var old in Cell(x,z).GetThingList(Map).OfType<Building_BeltConveyor>().ToArray()) old.Destroy();
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",x,z).BoundStorageUnit = dump;
            }
            Building_BeltConveyor At(int x,int z) => Cell(x,z).GetFirstThing<Building_BeltConveyor>(Map);

            Show("belt",0,0,2.9f,8,false,() =>
            {
                dump = Put<Store>("PRF_DigitalStorageUnit_I",6,6);
                dump.GetStoreSettings().filter.SetAllowAll(null);
                dump.GetStoreSettings().Priority = StoragePriority.Low;
                depot = Put<Store>("PRF_DigitalStorageUnit_I",-6,6);
                depot.GetStoreSettings().filter.SetAllowAll(null);
                depot.GetStoreSettings().Priority = StoragePriority.Low;
                Line("II",[(-2,-1),(-2,1),(2,1),(2,-1),(-1,-1)]);
                int i = 0;
                string[] goods = ["Steel","ComponentIndustrial","Plasteel","Cloth","Gold","MedicineIndustrial"];
                var loop = new[] { (-2,-1),(-2,1),(0,1),(2,1),(2,-1),(0,-1) }.Select(c => At(c.Item1,c.Item2)).ToArray();
                openings.Add(() => { foreach (var belt in loop) belt.AcceptsThing(Make(goods[i++])); });
            });
            Show("turntable",0,0,2.4f,10,false,() =>
            {
                var table = Put<Building_BeltSplitter>("PRF_Conveyor_Splitter_I",0,0);
                Line("II",[(-5,0),(-1,0)]);
                Line("II",[(1,0),(5,0)]);
                Line("II",[(0,1),(0,5)]);
                Line("II",[(0,-1),(0,-5)]);
                Branch(table,Rot4.North,DirectionPriority.VeryHigh,Only("Plasteel"));
                Branch(table,Rot4.South,DirectionPriority.VeryHigh,Only("Gold"));
                Branch(table,Rot4.East,DirectionPriority.Low,Only("Steel"));
                Feed(-5,0,40,0,"Plasteel","Steel","Gold");
                Drain(5,0); Drain(0,5); Drain(0,-5);
            });
            Show("arm",-.4f,.3f,2.7f,8,false,() =>
            {
                var source = Crate(-2,0,"PRF_WoodCrate_II",16,"Steel","ComponentIndustrial");
spills.Add(() => { for (int held = source.slotGroup.HeldThings.Count(); held < 13; held++) { var stack = Make(held % 2 == 0 ? "Steel" : "ComponentIndustrial"); stack.stackCount = stack.def.stackLimit; Pack(source,stack); } });
                Pull(0,0,Rot4.East,"Steel","ComponentIndustrial").TakeSingleItems = false;
                Line("II",[(1,5),(1,-5)]);
                Drain(1,-5);
            });
            Show("storage",0,0,3,10,false,() =>
            {
                var unit = Put<Store>("PRF_DigitalStorageUnit_I",0,0);
                unit.GetStoreSettings().filter.SetAllowAll(null);
                unit.GetStoreSettings().Priority = StoragePriority.Low;
                Line("II",[(-7,0),(-3,0)]);
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",-2,0).BoundStorageUnit = unit;
                Line("II",[(0,7),(0,3)]);
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",0,2).BoundStorageUnit = unit;
                Feed(-7,0,50,0,"Steel","Cloth","ComponentIndustrial","WoodLog");
                Feed(0,7,50,25,"Gold","Plasteel","Chemfuel","MedicineIndustrial");
                var pusher = Put<Building_IOPusher>("PRF_IOPPusher_I",2,0,Rot4.East);
                pusher.BoundStorageUnit = store;
                pusher.GetStoreSettings().filter.SetDisallowAll();
                foreach (string name in new[] { "ComponentIndustrial","Plasteel","Steel" }) pusher.GetStoreSettings().filter.SetAllow(ThingDef.Named(name),true);
                Line("II",[(3,0),(7,0)]);
                Drain(7,0);
            });
            Show("port",0,.5f,2.3f,8,false,() =>
            {
                Line("II",[(-7,0),(-1,0)]);
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",0,0).BoundStorageUnit = dump;
                Feed(-7,0,50,0,"Steel","Cloth","ComponentIndustrial","Plasteel");
                Line("II",[(7,1),(1,1)]);
                Put<Building_StorageUnitIOPort>("PRF_IOPort_I",0,1).BoundStorageUnit = dump;
                Feed(7,1,50,20,"Gold","WoodLog","MedicineIndustrial","Chemfuel");
            });
            Show("crate",-.4f,.3f,2.7f,10,false,() =>
            {
                Line("II",[(-2,5),(-2,-5)]);
                Feed(-2,5,50,0,"Steel","ComponentIndustrial","Plasteel","Cloth");
                Drain(-2,-5);
                var crate = Crate(0,0,"PRF_WoodCrate_II",5,"Plasteel","Cloth","Steel","ComponentIndustrial");
                Pull(-1,0,Rot4.East,"Steel","ComponentIndustrial","Plasteel","Cloth");
                cues["crate"] = () => Leave(crate,4);
            });
            Show("assembler",0,-.4f,2.7f,18,false,() =>
            {
                var database = (Building_RecipeHolder)ThingMaker.MakeThing(ThingDef.Named("PRF_RecipeDatabase"));
                database.Recipes.Add(DefDatabase<RecipeDef>.GetNamed("Make_MeleeWeapon_LongSword"));
                database.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(database,Cell(-2,1),Map);
                consumers.Add(database);
                var machine = Put<Building_ProgrammableAssembler>("PRF_TypeTwoAssembler_I",0,0);
                Bill(machine,"Make_MeleeWeapon_LongSword");
                Connect(Cell(-2,0)).BoundStorageUnit = depot;
                Output(machine,0,-2);
                Line("II",[(-5,-2),(5,-2)]);
                Drain(5,-2);
                quick.Add((machine,230));
            });
            Show("sal",0,.4f,2.4f,24,false,() =>
            {
                var bench = Put<Building_WorkTable>("ElectricTailoringBench",0,1);
                var seat = bench.InteractionCell - Origin;
                var sal = Put<Building_AutoMachineTool>("PRF_AutoCrafter",seat.x,seat.z);
                Output(sal,seat.x,seat.z - 1);
                Line("II",[(-5,seat.z - 1),(5,seat.z - 1)]);
                Drain(5,seat.z - 1);
                Connect(Cell(seat.x - 1,seat.z)).BoundStorageUnit = depot;
                Bill(bench,"Make_Apparel_Tuque");
            });
            Show("cooker",0,-.4f,2.7f,10,false,() =>
            {
                var machine = Put<Building_ProgrammableAssembler>("PRF_SelfCookerIII",0,0);
                Connect(Cell(-2,0)).BoundStorageUnit = cold;
                Output(machine,0,-2);
                Line("II",[(-5,-2),(5,-2)]);
                Drain(5,-2);
                Bill(machine,"CookMealFine");
                quick.Add((machine,190));
            });
            Show("furnace",0,-.6f,3.6f,10,false,() =>
            {
                var machine = Put<Building_ProgrammableAssembler>("PRF_FurnaceI",0,0);
                Line("II",[(-7,-3),(0,-3)]);
                Feed(-7,-3,200,0,"ChunkSlagSteel");
                Output(machine,3,-2);
                Line("II",[(3,-2),(3,-3),(7,-3)]);
                Drain(7,-3);
                Bill(machine,"ExtractMetalFromSlag");
                quick.Add((machine,190));
            });
            Show("recycler",.4f,.4f,2.3f,14,false,() =>
            {
                var machine = Put<Building_ProgrammableAssembler>("PRF_Recycler",0,0);
                Line("II",[(-7,0),(-1,0)]);
                Feed(-7,0,170,0,"MeleeWeapon_LongSword","Gun_BoltActionRifle","MeleeWeapon_Mace","Gun_AssaultRifle");
                Output(machine,2,0);
                Line("II",[(2,0),(7,0)]);
                Drain(7,0);
                Bill(machine,"PRF_Recycle_Weapon");
                quick.Add((machine,150));
            });
            Show("art",.4f,.3f,2,14,false,() =>
            {
                var machine = Put<Building_ProgrammableAssembler>("PRF_MrTsArtMachine",0,0);
                Output(machine,1,-1);
                Connect(Cell(0,-1)).BoundStorageUnit = depot;
                Line("II",[(1,-1),(6,-1)]);
                Drain(6,-1);
                Bill(machine,"Make_SculptureLarge");
                Order(machine,"Jade",0,4);
            });

            void Range(Building machine) { if (machine.GetComp<CompPowerWorkSetting>() is { } reach) reach.SupplyPowerForRange = reach.MaxPowerForRange; }
            Pawn Pet(string kind,int x,int z,Rot4 side,bool chosen = false)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),Faction.OfPlayer,fixedBiologicalAge: 3,fixedChronologicalAge: 3,fixedGender: Gender.Female));
                pawn.health.RemoveAllHediffs();
                GenSpawn.Spawn(pawn,Cell(x,z),Map,side);
                if (!chosen) pawn.health.AddHediff(HediffDefOf.Pregnant).Severity = .05f;
                herd.Add(new(pawn,Cell(x,z),0));
                poses[pawn] = side;
                return pawn;
            }
            void Farm(string name,string device,string kind)
            {
                Show(name,.5f,.5f,2.7f,11,true,() =>
                {
                    var machine = Put<Building_CompHarvester>(device,0,0);
                    Output(machine,0,2);
                    Item("Hay",75,0,0);
                    Range(machine);
                    Line("II",[(-7,2),(7,2)]);
                    Drain(7,2);
                    Pet(kind,2,1,Rot4.West);
                    Pet(kind,-1,0,Rot4.East);
                    Pet(kind,2,-1,Rot4.West);
                });
            }
            Farm("shearer","PRF_Shearer","Sheep");
            Farm("milker","PRF_Milker","Cow");
            Show("slaughter",1,0,3.4f,24,true,() =>
            {
                var machine = Put<Building_Slaughterhouse>("PRF_Slaughterhouse_II",-1,0,Rot4.East);
                Output(machine,-1,-2);
                Range(machine);
                Line("II",[(-1,-2),(-1,-3),(7,-3)]);
                Drain(7,-3);
                orders[machine] = new();
                cues["slaughter"] = () => orders[machine] = new([Pet("Boomalope",3,0,Rot4.West,true),Pet("Toxalope",3,2,Rot4.West,true),Pet("Boomalope",4,-1,Rot4.West,true),Pet("Toxalope",5,1,Rot4.West,true)]);
            });
            Show("harvester",.5f,.2f,2.8f,11,true,() =>
            {
                var machine = Put<Building>("PRF_GenericAnimalHarvester",0,0);
                Item("Hay",75,0,0);
                Pet("Sheep",2,1,Rot4.West); Pet("Cow",-1,0,Rot4.East); Pet("Sheep",2,-1,Rot4.West);
                litter.AddRange(Rect(-3,-3,4,4).Cells);
            });
            Show("harvester3",1.5f,.2f,3.4f,11,true,() =>
            {
                var machine = Put<Building>("PRF_GenericAnimalHarvester_II",-1,0,Rot4.East);
                Item("Hay",75,-1,0);
                Range(machine);
                Pet("Sheep",3,1,Rot4.West); Pet("Cow",4,-1,Rot4.West); Pet("Sheep",2,-2,Rot4.West);
                litter.AddRange(Rect(-3,-4,6,4).Cells);
            });
            foreach (var (name,def,goods) in new[] { ("wagon","RFE_WagonPlatform","Steel"),("courier","RFE_WagonCourier","ComponentIndustrial"),("caravan","RFE_WagonCaravan","Plasteel") })
                Show(name,0,name == "wagon" ? .5f : 0,2.5f,10,false,() =>
                {
                    int far = name == "wagon" ? 3 : 2;
                    Floor("PRF_StripedTileLeft",-8,-2,8,-2);
                    Floor("PRF_StripedTileLeft",-8,far,8,far);
                    for (int x = -8; x <= 8; x++) foreach (int z in new[] { -3,far + 1 }) Put<Building>("Wall",x,z);
                    var car = Park(def,-7,0,Rot4.East);
                    AccessTools.Field(typeof(Wagon),"Enabled").SetValue(car,false);
                    foreach (var cell in car.OccupiedRect().Cells.Take(def == "RFE_WagonPlatform" ? 4 : 2))
                    {
                        var stack = Make(goods);
                        stack.stackCount = stack.def.stackLimit;
                        GenSpawn.Spawn(stack,cell,Map);
                    }
                    parade.Add((car,shift));
                });
            Show("cultivator",0,.4f,3.2f,14,true,() =>
            {
                var zone = new Zone_Growing(Map.zoneManager);
                Map.zoneManager.RegisterZone(zone);
                zone.SetPlantDefToGrow(ThingDef.Named("Plant_Rice"));
                foreach (var cell in Rect(-3,-1,3,3))
                {
                    Map.terrainGrid.SetTerrain(cell,DefDatabase<TerrainDef>.GetNamed("SoilRich"));
                    zone.AddCell(cell);
                    Grow("Plant_Rice",cell,Rand.Range(.6f,1f)).sown = true;
                    patch.Add(cell);
                }
                Put<Building_DroneCultivator>("PRF_DroneCultivator_III",0,-2);
                litter.AddRange(Rect(-4,-3,4,4).Cells);
            });
            Show("drones",0,.3f,3.2f,14,false,() =>
            {
                var station = Put<Building_DroneStation>("PRF_MiniHelper",-2,1);
                var crate = Crate(1,0,"PRF_SteelCrate_II",3,"Steel","Plasteel","ComponentIndustrial","Cloth");
                crate.settings.Priority = StoragePriority.Critical;
                Range(station);
                var spots = new[] { Cell(-2,-1),Cell(0,2),Cell(-1,-2),Cell(2,-2),Cell(-1,1),Cell(1,2),Cell(0,-1) };
                string[] goods = ["Steel","Cloth","ComponentIndustrial","Plasteel"];
                int n = 0;
                spills.Add(() => { var spot = spots[n++ % spots.Length]; if (spot.GetFirstItem(Map) == null) { var item = Make(goods[n % goods.Length]); GenSpawn.Spawn(item,spot,Map); item.SetForbidden(false,false); } });
cues["drones"] = () => Leave(crate,14);
            });
        }
    }
}
