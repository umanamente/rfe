using System.Collections;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class PromoFactory
    {
        private string take;
        private (float X,float Z,float Zoom) lens;
        private int pace = 2;

        private Vector2 OnMap(float x,float z) =>
            (Map.Center.ToVector3Shifted() + new Vector3(x,0,z)).MapToUIPosition();

        private IEnumerable<int> Begin(string name,float x,float z,float zoom,Vector2? pointer = null)
        {
            take = name;
            lens = (x,z,zoom);
            pace = 2;
            Interface(true);
            Find.PlaySettings.showBeauty = false;
            PlayerHand.Begin();
            Prefs.UIScale = 1.25f;
            PlayerHand.Cursor = pointer ?? new Vector2(1000,430);
            Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
            return stage.Settle(lens);
        }

        private IEnumerable<int> Film(float seconds)
        {
            for (int i = 0; i < seconds * 30; i++)
            {
                Direct(pace);
                foreach (int wait in stage.Snap(take,lens,pace)) yield return wait;
            }
        }

        /// <summary>Moves the pointer along a slight arc, as a hand does.</summary>
        private IEnumerable<int> Go(Func<Vector2> goal,float seconds = .7f,bool drag = false)
        {
            var from = PlayerHand.Cursor;
            int count = Mathf.Max(1,Mathf.RoundToInt(seconds * 30));
            for (int i = 1; i <= count; i++)
            {
                float u = Mathf.SmoothStep(0,1,(float)i / count);
                var to = goal();
                var side = new Vector2(from.y - to.y,to.x - from.x) * (drag ? 0 : .05f * Mathf.Sin(u * Mathf.PI));
                PlayerHand.Cursor = Vector2.Lerp(from,to,u) + side;
                if (drag) PlayerHand.Send(EventType.MouseDrag);
                Direct(pace);
                foreach (int wait in stage.Snap(take,lens,pace)) yield return wait;
            }
        }

        private IEnumerable<int> Press(int button = 0,float hold = .5f)
        {
            PlayerHand.Send(EventType.MouseDown,button);
            foreach (int wait in Film(.1f)) yield return wait;
            PlayerHand.Send(EventType.MouseUp,button);
            foreach (int wait in Film(hold)) yield return wait;
        }

        private IEnumerable<int> Click(Func<Vector2> goal,float hold = .6f,float travel = .7f)
        {
            foreach (int wait in Go(goal,travel)) yield return wait;
            foreach (int wait in Film(.12f)) yield return wait;
            foreach (int wait in Press(0,hold)) yield return wait;
        }

        private IEnumerable<int> Write(string text)
        {
            foreach (char c in text)
            {
                PlayerHand.Key(Enum.Parse<KeyCode>(char.ToUpperInvariant(c).ToString()),c);
                foreach (int wait in Film(.13f)) yield return wait;
            }
        }

        private void Pick(Thing thing)
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(thing,playSound: false,forceDesignatorDeselect: false);
        }

        private T Machine<T>(int x,int z) where T : Thing => Cell(x,z).GetThingList(Map).OfType<T>().First();

        private void Note(string name)
        {
            int frame = Time.frameCount - 2;
            var windows = Find.WindowStack.Windows.Select(w => w.GetType().Name + " " + w.windowRect);
            File.AppendAllText(Path.Combine(FilmDir,"labels.txt"),$"== {name}\nwindows: {string.Join("; ",windows)}\nbuttons: " +
                string.Join(" | ",PlayerHand.Buttons.Where(b => b.Frame >= frame).Select(b => b.Text + " " + b.Area.center).Distinct()) + "\ntexts: " +
                string.Join(" | ",PlayerHand.Texts.Where(b => b.Frame >= frame).Select(b => b.Text.Replace('\n',' ') + " " + b.Area.center).Distinct()) + "\n");
            foreach (var window in Find.WindowStack.Windows)
                if (AccessTools.Field(window.GetType(),"hits")?.GetValue(window) is IDictionary hits)
                    File.AppendAllText(Path.Combine(FilmDir,"labels.txt"),"hits: " + string.Join(" | ",hits.Keys.Cast<object>().Select(k => k + " " + hits[k])) + "\n");
        }

        /// <summary>Opens every window once and lists what can be clicked. Used while writing the clips.</summary>
        internal IEnumerable<int> Explore()
        {
            foreach (int wait in Begin("explore",-12,-3,9)) yield return wait;
            foreach (int wait in Film(.1f)) yield return wait;
            foreach (var (thing,view) in new (Thing,(float,float,float))[]
            {
                (Machine<Building_BeltSplitter>(-6,0),(-4,0,8)), (Machine<Building_ItemPuller>(20,-3),(20,-2,8)),
                (Machine<ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort>(0,-6),(3,-3,9)), (store,(16,0,8)),
                (Machine<ProjectRimFactory.Drones.Building_DroneCultivator>(-5,-9),(-3,-10,9)), (house,(-26,4,8)),
                (Cell(5,12).GetEdifice(Map),(9,12,8)), (assemblers[1],(31,7,7)), (cooker,(3,-4,8)), (Machine<Building_BeltConveyor>(-18,-4),(-15,-3,8))
            })
            {
                lens = view;
                Pick(thing);
                foreach (int wait in Film(.2f)) yield return wait;
                Note(thing.def.defName);
                var names = PlayerHand.Buttons.Where(b => b.Frame >= Time.frameCount - 2).Select(b => b.Text).Distinct().ToList();
                foreach (string name in names.Where(n => n.StartsWith("Route") || n.StartsWith("Port") || n.StartsWith("Drone") || n.StartsWith("Output") ||
                    n.StartsWith("Extract") || n.StartsWith("Storage") || n.StartsWith("Group") || n.StartsWith("Bills")))
                {
                    Pick(thing);
                    foreach (int wait in Film(.1f)) yield return wait;
                    PlayerHand.Cursor = PlayerHand.Gizmo(name);
                    foreach (int wait in Press(0,.3f)) yield return wait;
                    Note(thing.def.defName + " / " + name);
                    foreach (var w in Find.WindowStack.Windows.Where(w => w.GetType().Assembly == typeof(Building_BeltSplitter).Assembly || w is FloatMenu).ToArray()) w.Close(false);
                }
                foreach (var tab in thing.GetInspectTabs() ?? [])
                {
                    if (!tab.IsVisible) continue;
                    Pick(thing);
                    foreach (int wait in Film(.05f)) yield return wait;
                    InspectPaneUtility.OpenTab(tab.GetType());
                    foreach (int wait in Film(.15f)) yield return wait;
                    Note(thing.def.defName + " tab " + tab.GetType().Name);
                }
            }
            Find.Selector.ClearSelection();
            OpenArchitect("PRF_Conveyor_Simple_I");
            foreach (int wait in Film(.3f)) yield return wait;
            Note("architect");
        }

        private static void OpenArchitect(string device)
        {
            var category = ThingDef.Named(device).designationCategory;
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Architect,false);
            var menu = (MainTabWindow_Architect)MainButtonDefOf.Architect.TabWindow;
            var panels = (IEnumerable)AccessTools.Field(typeof(MainTabWindow_Architect),"desPanelsCached").GetValue(menu);
            menu.selectedDesPanel = panels.Cast<ArchitectCategoryTab>().First(p => p.def == category);
        }

    }
}
