using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Input = UnityEngine.Input;

namespace RimFactory.MachineTests;

/// <summary>
/// Plays the part of the mouse. Clicks and drags go through the game's own input path, while the
/// real pointer stays free. The pointer is drawn later, from positions stored with the frames.
/// </summary>
internal static class PlayerHand
{
    internal sealed record Seen(string Text,Rect Area,int Frame);
    internal static Vector2 Cursor = new(960,700);
    internal static bool Active, Down;
    internal static readonly List<Seen> Texts = [], Buttons = [];
    internal static readonly List<string> Problems = [];
    private static readonly List<Event> pending = [];
    private static bool dispatch, ready;

    internal static void Begin()
    {
        Active = true;
        Down = false;
        if (ready) return;
        ready = true;
        var h = new Harmony("umanamente.rfe.tests.hand");
        HarmonyMethod Hook(string name) => new(typeof(PlayerHand),name);
        h.Patch(AccessTools.Method(typeof(UIRoot_Play),nameof(UIRoot_Play.UIRootOnGUI)),prefix: Hook(nameof(Dispatch)));
        h.Patch(AccessTools.PropertyGetter(typeof(Input),"mousePosition"),postfix: Hook(nameof(Position)));
        h.Patch(AccessTools.Method(typeof(Input),nameof(Input.GetMouseButton)),postfix: Hook(nameof(Button)));
        h.Patch(AccessTools.Method(typeof(Command),"GizmoOnGUIInt"),postfix: Hook(nameof(SeeButton)));
        h.Patch(AccessTools.Method(typeof(Widgets),nameof(Widgets.Label),[typeof(Rect),typeof(string)]),postfix: Hook(nameof(SeeText)));
        h.Patch(AccessTools.Method(typeof(TickManager),nameof(TickManager.TickManagerUpdate)),prefix: Hook(nameof(OwnClock)));
    }

    internal static void End()
    {
        Active = Down = false;
        pending.Clear();
    }

    // The scenario counts the ticks itself, while the interface shows a running game.
    private static bool OwnClock() => !Active;

    private static void SeeButton(Command __instance,Rect butRect)
    {
        if (Active && Event.current.type == EventType.Repaint) Buttons.Add(new(__instance.LabelCap ?? "",butRect,Time.frameCount));
    }

    private static void SeeText(Rect rect,string label)
    {
        if (!Active || Event.current.type != EventType.Repaint || string.IsNullOrWhiteSpace(label)) return;
        var corner = Verse.UI.GUIToScreenPoint(rect.position);
        Texts.Add(new(label,new Rect(corner,rect.size),Time.frameCount));
    }

    private static Rect Last(List<Seen> seen,string text,int skip,string kind)
    {
        int frame = seen.Count == 0 ? 0 : seen.Max(s => s.Frame);
        var all = seen.Where(s => s.Frame >= frame - 1).ToList();
        // A menu entry wins over the button that opened the menu, whose name ends with dots.
        var found = all.Where(s => s.Text == text).Concat(all.Where(s => s.Text != text && s.Text.StartsWith(text,StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Text.EndsWith("..."))).Select(s => s.Area).Distinct().Skip(skip).ToList();
        if (found.Count == 0) throw new InvalidOperationException($"No {kind} \"{text}\". Visible: " + string.Join(" | ",all.Select(s => s.Text.Replace('\n',' ')).Distinct()));
        return found[0];
    }

    internal static Vector2 Text(string text,int skip = 0) => Area(text,skip).center;
    internal static Rect Area(string text,int skip = 0) => Last(Texts,text,skip,"text");
    internal static Vector2 Gizmo(string text) => Last(Buttons,text,0,"button").center;

    /// <summary>A control of a window that keeps its own table of clickable areas.</summary>
    internal static Vector2 Hit(string key)
    {
        foreach (var window in Find.WindowStack.Windows)
        {
            if (AccessTools.Field(window.GetType(),"hits")?.GetValue(window) is not System.Collections.IDictionary hits || !hits.Contains(key)) continue;
            object hit = hits[key];
            return (hit is Rect area ? area : (Rect)AccessTools.Field(hit.GetType(),"Item1").GetValue(hit)).center;
        }
        throw new InvalidOperationException("No control " + key);
    }

    internal static void Forget()
    {
        int old = Time.frameCount - 3;
        Texts.RemoveAll(s => s.Frame < old);
        Buttons.RemoveAll(s => s.Frame < old);
    }

    internal static void Send(EventType type,int button = 0)
    {
        if (type == EventType.MouseDown) Down = true;
        pending.Add(new Event { type = type, rawType = type, mousePosition = Cursor, button = button, clickCount = 1 });
    }

    internal static void Key(KeyCode key,char ch = '\0')
    {
        // Only the character is sent, so that typing does not trigger hotkeys.
        if (ch != '\0')
        {
            pending.Add(new Event { type = EventType.KeyDown, rawType = EventType.KeyDown, mousePosition = Cursor, character = ch });
            return;
        }
        pending.Add(new Event { type = EventType.KeyDown, rawType = EventType.KeyDown, mousePosition = Cursor, keyCode = key });
    }

    private static void Position(ref Vector3 __result)
    {
        if (Active) __result = new Vector3(Cursor.x * Prefs.UIScale,(Verse.UI.screenHeight - Cursor.y) * Prefs.UIScale,0);
    }

    private static void Button(int button,ref bool __result)
    {
        if (Active) __result = button == 0 && Down;
    }

    private static void Synchronize()
    {
        var backend = UnityStubs.Gui.GuiBackend.Current;
        var type = backend.GetType();
        AccessTools.Field(type,"physMouse").SetValue(backend,AccessTools.Method(type,"ToScreen").Invoke(backend,[Cursor.x,Cursor.y]));
        AccessTools.Field(type,"physMouseOverWindow").SetValue(backend,AccessTools.Method(type,"ComputePhysMouseOverWindow").Invoke(backend,null));
        AccessTools.Method(type,"UpdateEventMouse").Invoke(backend,null);
    }

    private static void Dispatch(UIRoot_Play __instance)
    {
        if (!Active || dispatch || Event.current.type != EventType.Repaint) return;
        Synchronize();
        if (pending.Count == 0) return;
        var original = Event.current;
        var reset = AccessTools.Method(typeof(GUI),"ResetNamedControlOccurrences");
        try
        {
            dispatch = true;
            foreach (var ev in pending.ToArray())
            {
                if (ev.type == EventType.MouseUp) Down = false;
                Event.current = ev;
                reset.Invoke(null,null);
                Synchronize();
                GUI.DispatchInputToWindows();
                __instance.UIRootOnGUI();
                GUI.ProcessPendingWindows();
            }
        }
        catch (Exception e) { Problems.Add(e.ToString()); }
        finally
        {
            pending.Clear();
            dispatch = false;
            Event.current = original;
            reset.Invoke(null,null);
            original.mousePosition = Cursor;
        }
    }
}
