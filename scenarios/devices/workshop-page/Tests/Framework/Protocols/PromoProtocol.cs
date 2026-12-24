using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

/// <summary>Names of the filmed takes. The game scenario owns their cameras, cast and length.</summary>
internal static class PromoPlan
{
    internal const int MapSize = 201;
    internal static readonly string[] Takes = [
        "devices","stills","explore","intro","finale","film","preview","tour","overview",
        "pasture","slaughterhouse","armored","harvesters","sorting","tailor","kitchen","storage","mine","assembly","drones","laboratory","wagon",
        "ui-belt","ui-tunnel","ui-turntable","ui-arm","ui-port","ui-storage","ui-drones","ui-slaughter","ui-output","ui-bills","ui-wagon"
    ];

    /// <summary>Each take must be a sequence without gaps. Its length is decided by the scenario.</summary>
    internal static void Verify(ColonyResult result,IReadOnlyCollection<string> takes)
    {
        if (result.Error != null) throw new InvalidDataException(result.Error);
        if (result.Width != ColonyShot.Width || result.Height != ColonyShot.Height)
            throw new InvalidDataException($"Screen {result.Width}x{result.Height}.");
        if (result.Checks.Count == 0 || result.Checks.Any(c => !c.Passed))
            throw new InvalidDataException("Idle or broken: " + string.Join("; ",result.Checks.Where(c => !c.Passed).Select(c => c.Detail)));
        foreach (string take in takes)
        {
            var frames = result.Frames.Where(f => f.Shot == take).ToList();
            if (frames.Count == 0 || frames.Where((f,i) => f.Number != i).Any()) throw new InvalidDataException("Incomplete take " + take);
        }
    }
}
