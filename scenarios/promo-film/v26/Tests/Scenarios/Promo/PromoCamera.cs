using UnityEngine;

namespace RimFactory.MachineTests;

/// <summary>
/// A camera move through timed positions. Equal neighbors hold the picture still, and the
/// speed never overshoots between keys.
/// </summary>
internal sealed class PromoCamera(params (float Second,float X,float Z,float Zoom)[] keys)
{
    /// <summary>The camera keeps one speed from the first picture to the last.</summary>
    internal bool Steady { get; init; }

    internal float Length => keys[^1].Second;

    internal (float X,float Z,float Zoom) At(float second)
    {
        int i = 0;
        while (i < keys.Length - 2 && second >= keys[i + 1].Second) i++;
        if (keys.Length == 1) return (keys[0].X,keys[0].Z,keys[0].Zoom);
        return (Ease(i,second,k => k.X),Ease(i,second,k => k.Z),Ease(i,second,k => k.Zoom));
    }

    private float Ease(int i,float second,Func<(float Second,float X,float Z,float Zoom),float> pick)
    {
        float span = keys[i + 1].Second - keys[i].Second, u = Mathf.Clamp01((second - keys[i].Second) / span);
        float a = pick(keys[i]), b = pick(keys[i + 1]);
        if (Steady) return Mathf.Lerp(a,b,u);
        float from = Slope(i,pick) * span, to = Slope(i + 1,pick) * span;
        float u2 = u * u, u3 = u2 * u;
        return (2 * u3 - 3 * u2 + 1) * a + (u3 - 2 * u2 + u) * from + (3 * u2 - 2 * u3) * b + (u3 - u2) * to;
    }

    private float Slope(int i,Func<(float Second,float X,float Z,float Zoom),float> pick)
    {
        if (i == 0 || i == keys.Length - 1) return 0;
        float before = (pick(keys[i]) - pick(keys[i - 1])) / (keys[i].Second - keys[i - 1].Second);
        float after = (pick(keys[i + 1]) - pick(keys[i])) / (keys[i + 1].Second - keys[i].Second);
        return before * after <= 0 ? 0 : 2 * before * after / (before + after);
    }
}
