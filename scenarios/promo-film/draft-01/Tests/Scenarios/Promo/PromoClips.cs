using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>Separate clips for editing. Close views come first, then the interface with the player's pointer.</summary>
    private sealed partial class PromoFactory
    {
        private Wagon wagon;

        internal IEnumerable<int> Clip(string name) => name switch
        {
            "overview" => View(name,(0,-20,0,15),(18,16,0,15)),
            "pasture" => View(name,(0,-36.5f,2.5f,6),(14,-36,2.8f,5)),
            "slaughterhouse" => View(name,(0,-27.6f,4.6f,4.8f),(16,-27.2f,4.6f,4.3f)),
            "armored" => View(name,(0,-27.6f,-5.8f,4.8f),(16,-27.2f,-5.8f,4.3f)),
            "harvesters" => View(name,(0,-30.5f,10,4.4f),(14,-30.3f,10,3.8f)),
            "sorting" => View(name,(0,-12,1.5f,6),(14,-7,1.5f,6)),
            "tailor" => View(name,(0,-5.5f,4,4.6f),(12,-5.5f,4.4f,4)),
            "kitchen" => View(name,(0,3,-4,4.8f),(12,3,-4.2f,4.2f)),
            "storage" => View(name,(0,16,0,7.5f),(14,15.5f,0,5.5f)),
            "mine" => Mining(),
            "assembly" => View(name,(0,30.5f,7,5.6f),(12,30.5f,7,4.8f)),
            "drones" => View(name,(0,-3,-13,8),(16,0,-13.5f,6.5f)),
            "laboratory" => View(name,(0,28,-11,5.4f),(10,28,-11.3f,4)),
            "wagon" => Delivery(false),
            "ui-belt" => DrawBelt(),
            "ui-tunnel" => DrawTunnel(),
            "ui-turntable" => Turntable(),
            "ui-arm" => ArmRoute(),
            "ui-port" => PortLink(),
            "ui-storage" => Stock(),
            "ui-drones" => Drones(),
            "ui-slaughter" => Quota(),
            "ui-output" => OutputSide(),
            "ui-bills" => Bills(),
            "ui-wagon" => Delivery(true),
            _ => null
        };

        private IEnumerable<int> View(string name,(float Second,float X,float Z,float Zoom) from,(float Second,float X,float Z,float Zoom) to)
        {
            Herd();
            // Drones leave their stations and goods spread along the belts before the first frame.
            for (int i = 0; i < 60; i++) { Advance(5); Direct(5); yield return 0; }
            foreach (int wait in stage.Roll(name,new PromoCamera(from,to),_ =>
            {
                Direct(2);
                if (FilmTick % 120 < 2) Replenish();
                Slaughter(house);
                Slaughter(bunker);
            })) yield return wait;
        }

        private static IEnumerable<int> Play(params IEnumerable<int>[] parts) => parts.SelectMany(p => p);

        private IEnumerable<int> Then(Action act)
        {
            act();
            yield break;
        }

        private IEnumerable<int> Skip(int ticks)
        {
            for (int i = 0; i < ticks / 10; i++) { Advance(10); Direct(10); yield return 0; }
        }

        private void Send(int x,int z)
        {
            foreach (var p in builders)
            {
                p.jobs.StopAll();
                p.Position = Cell(x,z++);
                p.Notify_Teleported();
                foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 1f;
            }
        }

        private IEnumerable<int> Tool(string group,string item) => Play(
            Click(() => PlayerHand.Gizmo(group),.5f),
            Choose(item));

        private IEnumerable<int> Choose(string item)
        {
            if (Find.WindowStack.FloatMenu == null) yield break;
            foreach (int wait in Click(() => PlayerHand.Text(item),.4f,.5f)) yield return wait;
        }

        private IEnumerable<int> Drag(params (float X,float Z)[] path)
        {
            PlayerHand.Send(EventType.MouseDown);
            foreach (int wait in Film(.15f)) yield return wait;
            for (int i = 1; i < path.Length; i++)
            {
                var (x,z) = path[i];
                float length = Mathf.Abs(x - path[i - 1].X) + Mathf.Abs(z - path[i - 1].Z);
                foreach (int wait in Go(() => OnMap(x,z),.25f + length * .16f,drag: true)) yield return wait;
            }
            foreach (int wait in Film(.35f)) yield return wait;
            PlayerHand.Send(EventType.MouseUp);
            foreach (int wait in Film(.7f)) yield return wait;
        }

        /// <summary>Colonists finish the plan in a time lapse, then the picture returns to normal speed.</summary>
        private IEnumerable<int> BuildOut(float seconds)
        {
            Find.MainTabsRoot.EscapeCurrentTab(false);
            Find.DesignatorManager.Deselect();
            for (int i = 0; i < 40 && Map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Concat(Map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame)).Any(); i++)
            {
                pace = 10;
                foreach (int wait in Film(.5f)) yield return wait;
            }
            pace = 2;
            foreach (int wait in Film(seconds)) yield return wait;
        }

        private IEnumerable<int> DrawBelt() => Play(
            Then(() => { Herd(); ClearSite(); Send(-12,-3); for (int i = 0; i < 3; i++) Item("Steel",75,-13 + i,-6); }), Skip(200),
            Begin("ui-belt",-13,-6,7.2f),
            Then(() => OpenArchitect("PRF_Conveyor_Simple_I")),
            Film(1),
            Tool("Conveyor belt","Conveyor belt"),
            Go(() => OnMap(-15,-8),.9f),
            Drag((-15,-8),(-15,-5),(-11,-5),(-11,-1)),
            Press(1,.3f),
            BuildOut(6));

        private IEnumerable<int> DrawTunnel() => Play(
            Then(() => { Herd(); ClearSite(); Send(-15,2); for (int i = 0; i < 3; i++) Item("Steel",75,-16 + i,5); }), Skip(200),
            Begin("ui-tunnel",-15.5f,-.5f,7),
            Then(() => OpenArchitect("PRF_Conveyor_Simple_I")),
            Film(1),
            Tool("Underground belt","Underground belt entrance"),
            Click(() => OnMap(-18,-3),.4f,.9f),
            Go(() => OnMap(-18,0),.9f),
            Click(() => OnMap(-18,3),1,.8f),
            Press(1,.3f),
            BuildOut(6));

        private IEnumerable<int> Turntable() => Play(
            Begin("ui-turntable",8.5f,11.5f,7),
            Film(.8f),
            Click(() => OnMap(10,12),.6f),
            Click(() => PlayerHand.Gizmo("Route"),1),
            Click(() => PlayerHand.Text("North"),1),
            Click(() => PlayerHand.Text("East"),1),
            Click(() => PlayerHand.Text("1 types"),1.6f),
            Then(() => Note("turntable filter")),
            Film(2));

        private IEnumerable<int> ArmRoute() => Play(
            Begin("ui-arm",20,-1.5f,6.5f),
            Film(.8f),
            Click(() => OnMap(20,-3),.6f),
            Click(() => PlayerHand.Gizmo("Route"),1),
            Click(() => PlayerHand.Hit("dir2"),1.4f),
            Click(() => PlayerHand.Hit("dir1"),1.4f),
            Click(() => PlayerHand.Hit("close"),.5f),
            Click(() => PlayerHand.Gizmo("Extraction"),1),
            Click(() => PlayerHand.Hit("Portion-False"),1.2f),
            Click(() => PlayerHand.Hit("Portion-True"),1.2f),
            Click(() => PlayerHand.Hit("close"),1.5f));

        private IEnumerable<int> PortLink() => Play(
            Begin("ui-port",9,-1.5f,8.5f),
            Film(.8f),
            Click(() => OnMap(0,-6),.6f),
            Click(() => PlayerHand.Gizmo("Port"),1),
            Click(() => PlayerHand.Hit("stores"),1.2f),
            Click(() => OnMap(14,0),1.4f,1.1f),
            Click(() => PlayerHand.Hit("close"),.8f),
            Click(() => OnMap(14,.4f),.9f),
            Click(() => PlayerHand.Gizmo("Storage"),2.5f),
            Then(() => Note("store ports")));

        private IEnumerable<int> Stock() => Play(
            Then(Gear),
            Begin("ui-storage",11,0,7),
            Film(.8f),
            Click(() => OnMap(14,.4f),1.2f),
            Then(() => { if (InspectTabHidden) InspectPaneUtility.OpenTab(typeof(ProjectRimFactory.Storage.UI.ITab_Items)); }),
            Film(.8f),
            Click(() => PlayerHand.Text("Food "),1.1f),
            Click(() => PlayerHand.Text("Gear "),1.1f),
            Click(() => PlayerHand.Text("Parka"),1.6f),
            Then(() => Note("stock parka")),
            Click(() => PlayerHand.Text("All "),.8f),
            Click(() => PlayerHand.Text("Search all"),.5f),
            Write("steel"),
            Film(1),
            Click(() => PlayerHand.Text("Steel"),2),
            Then(() => Note("stock steel")));

        private static bool InspectTabHidden => ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType != typeof(ProjectRimFactory.Storage.UI.ITab_Items);

        private IEnumerable<int> Drones() => Play(
            Then(Herd), Skip(400),
            Begin("ui-drones",-1,-12,8.5f),
            Film(1),
            Click(() =>
            {
                // A harvested stack on the station would be selected in its place.
                foreach (var item in Rect(-6,-10,-4,-8).SelectMany(c => c.GetThingList(Map)).Where(t => t.def.category == ThingCategory.Item).ToArray()) item.Destroy();
                return OnMap(-5,-9);
            },.6f),
            Click(() => PlayerHand.Gizmo("Drones"),1),
            Click(() => PlayerHand.Text("Assign group"),.6f),
            Click(() => PlayerHand.Text("New group"),.7f,.4f),
            Click(() => PlayerHand.Area("New group").position + new Vector2(100,50),.2f,.4f),
            Write("rice"),
            Then(() => Note("drone group")),
            Click(() => PlayerHand.Text("Create"),1),
            Then(() => Note("drone grouped")),
            Click(() => PlayerHand.Text("Recall",1),4),
            Click(() => PlayerHand.Text("Permit",1),6));

        private IEnumerable<int> Quota() => Play(
            Then(Herd), Skip(60),
            Then(() =>
            {
                bunker.Settings.Clear();
                foreach (var animal in herd.Select(e => e.Pawn.def).Distinct()) house.Settings[animal] = NoReserve(animal,false);
            }),
            Begin("ui-slaughter",-27,2.5f,8),
            Film(.8f),
            Click(() => OnMap(-24,5),.6f),
            Click(() => PlayerHand.Text("Slaughter"),1.2f),
            Then(() => Note("quota")),
            Click(() => { var row = PlayerHand.Area("sheep"); return new Vector2(row.x + 668 * .444f + 12,row.center.y); },.1f),
            Then(() => house.Settings[ThingDef.Named("Sheep")].doSlaughter = true),
            Film(9));

        private IEnumerable<int> OutputSide() => Play(
            Begin("ui-output",3,-4,6.5f),
            Film(.8f),
            Click(() => OnMap(2,-6),.6f),
            Click(() => PlayerHand.Gizmo("Output"),1.2f),
            Click(() => OnMap(4,-5),1.5f),
            Click(() => PlayerHand.Gizmo("Output"),1),
            Click(() => OnMap(4,-6),2),
            Then(() => Note("output")));

        private IEnumerable<int> Bills() => Play(
            Begin("ui-bills",27,7,7),
            Film(.8f),
            Click(() => OnMap(28,8),.6f),
            Click(() => PlayerHand.Text("Bills"),1.2f),
            Click(() => PlayerHand.Gizmo("Bill group"),1.8f),
            Click(() => PlayerHand.Text("New group"),1.6f),
            Click(() => PlayerHand.Text("Continue"),3),
            Then(() => Note("bill group")));

        private void ClearSite()
        {
            if (wagon is { Destroyed: false }) wagon.Destroy();
            wagon = null;
            foreach (var cell in Rect(36,-15,45,-5).Concat(Rect(39,1,42,4)).Concat(Rect(-13,-6,-11,-6)).Concat(Rect(-16,5,-14,5)))
                foreach (var thing in cell.GetThingList(Map).Where(t => t is Blueprint or Frame || t.def == ThingDefOf.Wall || t.def.category == ThingCategory.Item).ToArray()) thing.Destroy();
        }

        /// <summary>The wagon brings wood to a planned house. Builders take the walls' material from it.</summary>
        private IEnumerable<int> Delivery(bool player)
        {
            take = player ? "ui-wagon" : "wagon";
            var target = Cell(40,-10);
            Herd();
            ClearSite();
            Floor("Concrete",38,-13,43,-8);
            foreach (var plant in Rect(36,-15,45,-5).SelectMany(c => c.GetThingList(Map)).OfType<Plant>().ToArray()) plant.Destroy();
            wagon = Put<Wagon>("RFE_WagonPlatform",40,2);
            wagon.settings.Priority = StoragePriority.Critical;
            ((List<StockPin>)AccessTools.Field(typeof(Wagon),"Pins").GetValue(wagon)).Add(new StockPin { Material = ThingDefOf.WoodLog,Minimum = 150,Maximum = 300 });
            foreach (var cell in wagon.OccupiedRect())
            {
                var stack = ThingMaker.MakeThing(ThingDefOf.WoodLog);
                stack.stackCount = 75;
                GenSpawn.Spawn(stack,cell,Map);
            }
            Send(38,-10);
            Attend();
            foreach (var cell in Rect(37,-14,44,-7).EdgeCells)
                if (cell.x - Map.Center.x is < 39 or > 42 || cell.z - Map.Center.z != -7)
                    GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall,cell,Map,Rot4.North,Faction.OfPlayer,ThingDefOf.WoodLog);
            for (int i = 0; i < 20; i++) { Advance(10); Direct(10); yield return 0; }
            if (player)
            {
                foreach (int wait in Play(
                    Begin(take,38,-5.2f,12),
                    Film(.8f),
                    Click(() => OnMap(40.5f,2.5f),.8f),
                    Click(() => PlayerHand.Text("Supplies"),1.8f),
                    Then(() => Note("wagon supply")),
                    Click(() => PlayerHand.Gizmo("Move"),.4f),
                    Click(() => OnMap(40,-10),.3f,.9f))) yield return wait;
                var pane = (MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow;
                if (pane.OpenTabType != null) pane.CloseOpenTab();
            }
            else
            {
                lens = (39.5f,0,5.5f);
                foreach (int wait in stage.Settle(lens)) yield return wait;
                foreach (int wait in Film(1)) yield return wait;
                AccessTools.Method(typeof(WagonFleet),"Order").Invoke(Map.GetComponent<WagonFleet>(),[wagon,target]);
            }
            for (int i = 0; i < 540 && !(wagon.Spawned && wagon.Position.DistanceTo(target) < 3); i++)
            {
                Thing seen = wagon.Spawned ? wagon : Map.listerThings.ThingsOfDef(ThingDef.Named("RFE_WagonTransit")).FirstOrDefault();
                if (!player && seen != null) lens.Z = Mathf.Lerp(lens.Z,Mathf.Clamp(seen.DrawPos.z - Map.Center.z - 1.5f,-9.8f,0),.05f);
                if (i % 60 == 0) Attend();
                foreach (int wait in Film(1 / 30f)) yield return wait;
            }
            if (!wagon.Spawned || wagon.Position.DistanceTo(target) >= 3) PlayerHand.Problems.Add(take + ": the wagon stays, " + wagon.GetInspectString());
            foreach (var p in builders) p.jobs.StopAll();
            for (int i = 0; i < 360; i++)
            {
                if (!player) lens.Z = Mathf.Lerp(lens.Z,-9.8f,.05f);
                foreach (int wait in Film(1 / 30f)) yield return wait;
            }
            pace = 6;
            foreach (int wait in Film(8)) yield return wait;

            void Attend()
            {
                foreach (var p in builders)
                {
                    var job = JobMaker.MakeJob(JobDefOf.Wait);
                    job.expiryInterval = 600;
                    p.jobs.StartJob(job,JobCondition.InterruptForced);
                }
            }
        }

        /// <summary>Puts goods on the belts of the mine, whose drill works slower than a short clip.</summary>
        private IEnumerable<int> Mining()
        {
            foreach (var (x,def) in new[] { (7,"ChunkSlagSteel"),(8,"ChunkGranite"),(9,"ChunkSlagSteel"),(11,"ChunkSlagSteel") })
            {
                var belt = Machine<Building_BeltConveyor>(x,12);
                if (belt.Carrying() == null) belt.AcceptsThing(ThingMaker.MakeThing(ThingDef.Named(def)));
            }
            var rock = Cell(10,15).GetFirstItem(Map);
            Report("Stone works: " + mason.GetInspectString() + " | " + rock + (rock?.IsForbidden(Faction.OfPlayer) == true ? " forbidden" : "") + " | furnace: " + furnace.GetInspectString());
            return View("mine",(0,10.5f,13,6),(14,11,13,5.2f));
        }
    }
}
