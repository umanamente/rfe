using System.Text.Json;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Waylith;
using Waylith.Graphics;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private readonly Dictionary<string,int> rolled = [];

    /// <summary>Builds the promotional ranch and factory once, then films the requested takes one after another.</summary>
    private IEnumerable<int> Promo(string id)
    {
        (_,visit.Build) = IdentifyRun(id);
        visit.Harmony = RunRequest.Hash(typeof(Harmony).Assembly.Location);
        var takes = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(FilmDir,"takes.json")));
        Find.TickManager.Pause();
        for (int i = 0; i < 30; i++) yield return 0;
        // The film does not follow the monitor. The engine draws as fast as it can.
        EngineWindow.SetVSyncMode(VSyncMode.Off);
        EngineWindow.TargetFrameRateOverride = 100000;
        visit.Width = Screen.width;
        visit.Height = Screen.height;
        MorningClock();
        currentCase = new MachineCase(0);
        QuietScreen();
        QuietGame();
        var factory = new PromoFactory(this) { Lived = takes is ["intro"] or ["finale"] or ["film"] or ["preview"] };
        Rand.PushState(FilmPlan.Seed);
        try { factory.Build(); }
        finally { Rand.PopState(); }
        for (int i = 0; i < 400 && !factory.Ready; i++) { Advance(10); yield return 0; }
        factory.Fill();
        // The products of the first carcasses and harvests need time to reach storage.
        for (int i = 0; i < 300; i++) { Advance(20); factory.Direct(20); yield return 0; }
        visit.Checks.AddRange(factory.Inspect());
        foreach (var check in visit.Checks) Report((check.Passed ? "" : "Mismatch: ") + check.Detail);
        Find.CameraDriver.config.sizeRange = new FloatRange(2f,60f);
        foreach (string take in takes)
        {
            Find.Selector.ClearSelection();
            Find.LetterStack.LettersListForReading.ToList().ForEach(Find.LetterStack.RemoveLetter);
            Messages.Clear();
            PlayerHand.End();
            foreach (var window in Find.WindowStack.Windows.Where(w => w.layer is WindowLayer.Dialog or WindowLayer.Super && w is not ImmediateWindow).ToArray()) window.Close(false);
            Prefs.UIScale = 1;
            Find.MainTabsRoot.EscapeCurrentTab(false);
            Find.DesignatorManager.Deselect();
            Interface(false);
            MorningClock();
            // One failed take must not cost the others.
            foreach (int wait in Guard(take,take switch
            {
                "stills" => factory.Stills(),
                "intro" => factory.Intro(),
                "film" => factory.Intro(take,(0,PromoFactory.Finish)),
                "preview" => factory.Intro(take,Enumerable.Range(0,223).Select(i => (i / 2f,i / 2f + 1 / 60f)).ToArray()),
                "finale" => factory.Intro(take,(13.5f,16.5f),(86,PromoFactory.Finish)),
                "tour" => factory.Walkthrough(),
                "explore" => factory.Explore(),
                _ when factory.Clip(take) is { } clip => clip,
                _ => throw new ArgumentException("Unknown take " + take)
            })) yield return wait;
        }
        foreach (int wait in Store(0)) yield return wait;
        if (PlayerHand.Problems.Count > 0) throw new InvalidOperationException(string.Join("\n",PlayerHand.Problems));
        for (int i = 0; i < 30; i++) yield return 0;
    }

    /// <summary>Leaves out advice, chance events and overlays that have nothing to do with the devices.</summary>
    private static void QuietGame()
    {
        var h = new Harmony("umanamente.rfe.tests.colony");
        HarmonyMethod Hook(string name) => new(typeof(MachineTests),name);
        h.Patch(AccessTools.Method(typeof(AlertsReadout),nameof(AlertsReadout.AlertsReadoutOnGUI)),prefix: Hook(nameof(NoTooltips)));
        h.Patch(AccessTools.Method(typeof(MouseoverReadout),nameof(MouseoverReadout.MouseoverReadoutOnGUI)),prefix: Hook(nameof(NoTooltips)));
        h.Patch(AccessTools.Method(typeof(Storyteller),nameof(Storyteller.StorytellerTick)),prefix: Hook(nameof(NoTooltips)));
        h.Patch(AccessTools.Method(typeof(WeatherDecider),nameof(WeatherDecider.WeatherDeciderTick)),prefix: Hook(nameof(NoTooltips)));
        h.Patch(AccessTools.Method(typeof(Messages),nameof(Messages.Message),[typeof(string),typeof(LookTargets),typeof(MessageTypeDef),typeof(bool)]),
            prefix: Hook(nameof(NoHerdNews)));
        foreach (var method in AccessTools.GetTypesFromAssembly(typeof(KeyBindingDef).Assembly).Where(t => t.IsAbstract && t.IsSealed)
            .Select(t => AccessTools.Method(t,"ToStringReadable",[typeof(KeyCode)])).Where(m => m != null))
            h.Patch(method,postfix: Hook(nameof(LatinKeys)));
        h.Patch(AccessTools.Method(typeof(WindManager),"BaseWindSpeedAt"),postfix: Hook(nameof(Breeze)));
        // Industrial machines and full batteries follow real time. The film moves the game step by step, and it counts as paused between two steps.
        h.Patch(AccessTools.PropertyGetter(typeof(TickManager),nameof(TickManager.Paused)),postfix: Hook(nameof(Unpaused)));
        h.Patch(AccessTools.PropertyGetter(typeof(TickManager),nameof(TickManager.TickRateMultiplier)),postfix: Hook(nameof(NormalSpeed)));
        h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectRimFactory.Industry.Machines.CompIndustrialDisplay"),"DrawMachine"),
            prefix: Hook(nameof(OpenClock)),finalizer: Hook(nameof(CloseClock)));
        batteryGlow = (int)AccessTools.Field(AccessTools.TypeByName("ProjectRimFactory.Power.CompFieldCaseBattery") ??
            AccessTools.AllTypes().First(t => t.Name == "CompFieldCaseBattery"),"GlowTimeProperty").GetValue(null);
        // A named colony does not ask for its name.
        var home = Find.CurrentMap.Parent as RimWorld.Planet.Settlement;
        Faction.OfPlayer.Name = "Evolved";
        if (home != null) { home.Name = "Evolved"; home.namedByPlayer = true; }
        h.Patch(AccessTools.PropertyGetter(typeof(OverlayDrawHandler),nameof(OverlayDrawHandler.ShouldDrawPowerGrid)),postfix: Hook(nameof(NoGrid)));
        h.Patch(AccessTools.Method(typeof(PowerNet),nameof(PowerNet.CurrentEnergyGainRate)),postfix: Hook(nameof(Surplus)));
    }

    private static IEnumerable<int> Guard(string take,IEnumerable<int> frames)
    {
        using var steps = frames.GetEnumerator();
        while (true)
        {
            try
            {
                if (!steps.MoveNext()) yield break;
            }
            catch (Exception e)
            {
                PlayerHand.Problems.Add(take + ": " + e);
                yield break;
            }
            yield return steps.Current;
        }
    }

    // Hotkeys on buttons follow the keyboard layout of the computer.
    private static void LatinKeys(KeyCode __0,ref string __result)
    {
        if (__result?.Length == 1 && __result[0] > 127) __result = __0.ToString();
    }

    private static bool NoHerdNews(string text) => !text.Contains("pregnant") && !text.StartsWith("Critical alert");
    private static void NoGrid(ref bool __result) => __result = false;

    // The wind of the game can fall calm for hours, and then grass and trees stand still.
    private static void Breeze(int ticksAbs,ref float __result) => __result = breeze * (.8f + .2f * Mathf.Sin(ticksAbs / 170f));

    /// <summary>Share of the usual wind. Without wind the plants keep their pose.</summary>
    private static float breeze = 1;

    /// <summary>Game steps between two pictures: 2 for 30 pictures per second, 1 for 60.</summary>
    private static int stride = 2;
    private static bool rolling;
    private static int batteryGlow;
    private static void Unpaused(ref bool __result) => __result &= !rolling;
    private static void NormalSpeed(ref float __result) { if (rolling) __result = 1; }

    /// <summary>One filmed step lasts a thirtieth or a sixtieth of a second, however long the computer needs for the picture.</summary>
    private static void OpenClock(ref long ___lastFrame)
    {
        rolling = true;
        ___lastFrame = System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency * stride / 60;
    }

    private static void CloseClock() => rolling = false;

    // The scene has no power plant. Machines show a plausible surplus in place of the unlimited supply.
    private static void Surplus(ref float __result) => __result = Mathf.Min(__result,14000f * CompPower.WattsToWattDaysPerTick);

    // Early enough for all takes to stay in daylight.
    private static void MorningClock()
    {
        DebugSettings.enableStoryteller = false;
        float day = GenLocalDate.DayPercent(Find.CurrentMap);
        if (day is > .4f and < .62f) return;
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + (int)Math.Round(Mathf.Repeat(.41f - day,1f) * 60000));
    }

    private static void Interface(bool visible)
    {
        Clean = !visible;
        Find.UIRoot.screenshotMode.Active = Clean;
        Find.PlaySettings.showZones = false;
    }

    /// <summary>Films one camera move, or its first seconds. Repeated calls with one name continue the same take.</summary>
    private IEnumerable<int> Roll(string take,PromoCamera camera,Action<float> cue = null,int step = 2,float? seconds = null,Func<float,bool> filmed = null)
    {
        Directory.CreateDirectory(Path.Combine(FilmDir,take));
        float rate = 60f / Math.Max(1,step);
        int count = Math.Max(1,Mathf.RoundToInt((seconds ?? camera.Length) * rate));
        if (!rolled.ContainsKey(take)) foreach (int wait in Settle(camera.At(0))) yield return wait;
        for (int i = 0; i < count; i++)
        {
            cue?.Invoke(i / rate);
            // The game also lives through the parts that nobody films.
            if (filmed?.Invoke(i / rate) == false)
            {
                Advance(step);
                TurnBelts(step / 60f);
                if (i % 10 == 0) { Aim(camera.At(i / rate)); PlacePawns(); yield return 0; }
                continue;
            }
            foreach (int wait in Snap(take,camera.At(i / rate),step)) yield return wait;
            if (step > 1) continue;
            // A fast camera blurs the picture while its shutter is open. The pictures of one exposure are joined after filming.
            var from = camera.At(i / rate);
            var to = camera.At((i + 1) / rate);
            float shift = (Mathf.Max(Mathf.Abs(to.X - from.X),Mathf.Abs(to.Z - from.Z)) + Mathf.Abs(to.Zoom - from.Zoom) * 1.5f) * Screen.height / (2 * from.Zoom);
            if (shift < 5) continue;
            for (int k = 1; k < Exposures; k++)
            {
                Aim(camera.At((i + .55f * k / Exposures) / rate));
                yield return 0;
                string blur = Path.Combine(FilmDir,take,$"frame{rolled[take] - 1:D6}-{k}.jpg");
                foreach (int wait in Shoot(blur)) yield return wait;
            }
        }
    }

    private const int Exposures = 4;

    /// <summary>Pictures that the engine still compresses and stores on other threads.</summary>
    private readonly Queue<string> pictures = new();

    private IEnumerable<int> Shoot(string path)
    {
        ScreenCapture.CaptureScreenshot(path);
        pictures.Enqueue(path);
        yield return 0;
        // Without a limit the waiting pictures would fill the memory.
        foreach (int wait in Store(32)) yield return wait;
    }

    /// <summary>Waits until at most the given number of pictures is not on the disk yet.</summary>
    private IEnumerable<int> Store(int open)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (pictures.Count > open)
        {
            if (Stored(pictures.Peek())) { pictures.Dequeue(); limit.Restart(); continue; }
            if (limit.Elapsed.TotalSeconds > 30) throw new IOException("The engine did not store " + pictures.Peek());
            yield return 0;
        }

        static bool Stored(string path)
        {
            if (!File.Exists(path)) return false;
            // The engine still writes a picture that nobody else can open.
            try { using var file = File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None); return file.Length > 0; }
            catch (IOException) { return false; }
        }
    }

    private IEnumerable<int> Settle((float X,float Z,float Zoom) view)
    {
        Aim(view);
        for (int i = 0; i < 12; i++) yield return 0;
    }

    /// <summary>Moves the game by one step and stores one picture of the take.</summary>
    private IEnumerable<int> Snap(string take,(float X,float Z,float Zoom) view,int step)
    {
        Directory.CreateDirectory(Path.Combine(FilmDir,take));
        int number = rolled.GetValueOrDefault(take);
        if (number > 0) { Advance(step); TurnBelts(step / 60f); }
        Aim(view);
        PlacePawns();
        Shader.SetGlobalFloat(batteryGlow,FilmTick / 60f);
        yield return 0;
        string file = $"{take}/frame{number:D6}.png", path = Path.Combine(FilmDir,file);
        visit.Frames.Add(new(take,number,FilmTick,file));
        if (PlayerHand.Active) visit.Pointer.Add(new(take,number,PlayerHand.Cursor.x * Prefs.UIScale,PlayerHand.Cursor.y * Prefs.UIScale,PlayerHand.Down));
        rolled[take] = number + 1;
        foreach (int wait in Shoot(path)) yield return wait;
        PlayerHand.Forget();
    }

    private void Aim((float X,float Z,float Zoom) view) =>
        // Positions are given for the center of the picture in cells from the map center.
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted() + new Vector3(view.X,0,view.Z),view.Zoom);
}
