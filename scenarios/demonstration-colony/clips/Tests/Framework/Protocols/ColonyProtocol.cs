using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

/// <summary>A camera position in the demonstration colony. X and Z are cells from the map center.</summary>
/// <param name="Frames">Zero takes one still. Otherwise the length of a sequence with <paramref name="Step"/> ticks per frame.</param>
/// <param name="Tab">Inspector tab class to open for the selected object.</param>
/// <param name="Action">Supplies an area before its clip or, with <c>drive</c>, sends a wagon away.</param>
/// <param name="Select">Definition to select. The interface is visible only in these shots.</param>
internal record ColonyShot(string Id,float X,float Z,float Zoom,int Frames = 0,int Step = 2,string Select = null,string Tab = null,string Action = null)
{
    internal const int Width = 1920, Height = 1080;
    internal static void Validate(IReadOnlyCollection<ColonyShot> shots)
    {
        if (shots.Count == 0 || shots.Select(s => s.Id).Distinct().Count() != shots.Count || shots.Any(s =>
            string.IsNullOrEmpty(s.Id) || s.Id.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-') ||
            Math.Abs(s.X) > 30 || Math.Abs(s.Z) > 30 || s.Zoom is < 2 or > 30 || s.Frames is < 0 or > 600 || s.Step is < 1 or > 12 ||
            s.Action is not (null or "drive" or "harvest" or "sort" or "store" or "speeds")))
            throw new InvalidDataException("Invalid colony shot list.");
    }
    internal string File(int frame) => Frames == 0 ? Id + ".png" : $"{Id}/frame{frame:D6}.png";
}

internal record ColonyFrame(string Shot,int Number,int Tick,string File);
internal sealed class ColonyResult
{
    public LoadedBuild Build { get; set; }
    public string Harmony { get; set; }
    public string Error { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string Save { get; set; }
    public List<Observation> Checks { get; init; } = [];
    public List<ColonyFrame> Frames { get; init; } = [];

    internal void Verify(IReadOnlyCollection<ColonyShot> shots)
    {
        if (Error != null) throw new InvalidDataException(Error);
        if (Width != ColonyShot.Width || Height != ColonyShot.Height) throw new InvalidDataException($"Screen {Width}x{Height}.");
        if (Checks.Count == 0 || Checks.Any(c => !c.Passed))
            throw new InvalidDataException("Idle or broken: " + string.Join("; ",Checks.Where(c => !c.Passed).Select(c => c.Detail)));
        foreach (var shot in shots)
        {
            var frames = Frames.Where(f => f.Shot == shot.Id).ToList();
            if (frames.Count != Math.Max(1,shot.Frames) || frames.Where((f,i) => f.Number != i || f.File != shot.File(i) ||
                i > 0 && f.Tick != frames[i-1].Tick + shot.Step).Any())
                throw new InvalidDataException("Incomplete shot " + shot.Id);
        }
    }
}
