// The bridge between the mod's drawing calls and WebGL. One frame is one array of numbers that JavaScript replays.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using UnityEngine;
using Verse;

namespace Web;

public static partial class Bridge
{
    [JSImport("submit", "player")] internal static partial void Submit([JSMarshalAs<JSType.MemoryView>] Span<byte> frame);
    [JSImport("mesh", "player")] internal static partial void Mesh(int id, double[] vertices, double[] uv, int[] triangles, int[] colors);
    [JSImport("material", "player")] internal static partial void Material(int id, string shader, string textures, string values, double[] color);
    [JSImport("property", "player")] internal static partial void Property(int id, string name);
}

public static class Frame
{
    // Kinds: 0 mesh, 1 shadow, 2 edge line.
    private static float[] data = new float[1 << 15];
    private static int used, knownNames;

    private static Span<float> Take(int n)
    {
        if (used + n > data.Length) Array.Resize(ref data, Math.Max(data.Length * 2, used + n));
        used += n;
        return data.AsSpan(used - n, n);
    }

    internal static void Draw(Mesh mesh, Matrix4x4 m, Material material, MaterialPropertyBlock block, int count, ReadOnlySpan<byte> instances)
    {
        if (count <= 0 || mesh == null || material == null) return;
        mesh = material.Part(mesh);
        if (block?.Textures != null) material = material.With(block.Textures);
        if (!mesh.Sent)
        {
            mesh.Sent = true;
            Bridge.Mesh(mesh.Id, mesh.vertices.SelectMany(v => new double[] { v.x, v.y, v.z }).ToArray(),
                mesh.uv?.SelectMany(v => new double[] { v.x, v.y, mesh.uvz }).ToArray() ?? [], mesh.triangles,
                mesh.colors?.SelectMany(c => new int[] { c.r, c.g, c.b, c.a }).ToArray() ?? []);
        }
        if (!material.Sent)
        {
            material.Sent = true;
            Bridge.Material(material.Id, material.shader.Name, string.Join("|", material.Textures.Where(t => t.Value != null).Select(t => t.Key + "=" + t.Value.Path)),
                string.Join("|", material.Values.Select(v => FormattableString.Invariant($"{v.Key}={v.Value.x},{v.Value.y},{v.Value.z},{v.Value.w}"))),
                [material.color.r, material.color.g, material.color.b, material.color.a]);
        }
        int properties = block?.Values.Count ?? 0, floats = instances.Length / 4;
        Take(14)[..].Fill(0);
        var head = data.AsSpan(used - 14);
        head[0] = 0; head[1] = mesh.Id; head[2] = material.Id; head[3] = count;
        head[4] = m.Position.x; head[5] = m.Position.y; head[6] = m.Position.z; head[7] = m.Degrees;
        head[8] = m.Scale.x; head[9] = m.Scale.y; head[10] = m.Scale.z; head[11] = properties; head[12] = floats; head[13] = m.Tilt;
        if (block != null) foreach (var (id, v) in block.Values) Property(id, v);
        MemoryMarshal.Cast<byte, float>(instances).CopyTo(Take(floats));
    }
    /// <summary>Runs an animation kernel of the mod over one of its images.</summary>
    internal static void Compute(int kernel, Texture image, byte[] input)
    {
        int floats = input.Length / 4;
        var head = Take(4);
        head[0] = 4; head[1] = kernel; head[2] = Shader.PropertyToID(image.Path); head[3] = floats;
        MemoryMarshal.Cast<byte, float>(input.AsSpan()).CopyTo(Take(floats));
    }
    private static void Property(int id, Vector4 v)
    {
        var p = Take(5);
        p[0] = id; p[1] = v.x; p[2] = v.y; p[3] = v.z; p[4] = v.w;
    }

    private static readonly int Tint = Shader.PropertyToID("_Color");
    private static readonly MaterialPropertyBlock SpriteBlock = new();
    public static void Sprite(string path, float x, float z, float y, float width, float height, float degrees, Color color, float alpha)
    {
        color.a *= alpha;
        SpriteBlock.SetColor(Tint, color);
        Draw(MeshPool.plane10, Matrix4x4.TRS(new(x, y, z), Quaternion.AngleAxis(degrees, Vector3.up), new(width, 1, height)),
            MaterialPool.MatFrom(path, ShaderDatabase.Transparent), SpriteBlock, 1, default);
    }
    public static void Shadow(float x, float z, float width, float height)
    {
        var s = Take(5);
        s[0] = 1; s[1] = x; s[2] = z; s[3] = width; s[4] = height;
    }
    public static void Edges(List<IntVec3> cells, Color c)
    {
        var set = cells.ToHashSet();
        foreach (var cell in cells)
            foreach (var side in new[] { Rot4.North, Rot4.East, Rot4.South, Rot4.West })
            {
                if (set.Contains(cell + side.FacingCell)) continue;
                var f = side.FacingCell;
                var line = Take(9);
                line[0] = 2;
                line[1] = cell.x + .5f + f.x * .5f; line[2] = cell.z + .5f + f.z * .5f;
                line[3] = f.x == 0 ? 1 : 0; line[4] = f.z == 0 ? 1 : 0;
                line[5] = c.r; line[6] = c.g; line[7] = c.b; line[8] = c.a;
            }
    }

    // Some effects of the mod run by real time, also when the game is faster.
    private static readonly int Real = Shader.PropertyToID("_Time");
    private static readonly int Clock = Shader.PropertyToID("_GameTime");
    internal static void End()
    {
        Shader.SetGlobalVector(Clock, new(Find.TickManager.TicksGame / 60f, 0, 0, 0));
        Shader.SetGlobalVector(Real, new(0, Time.realtimeSinceStartup, 0, 0));
        // Global shader values follow the draws.
        foreach (var (id, v) in Shader.Globals) { Take(1)[0] = 3; Property(id, v); }
        for (; knownNames < Shader.Names.Count; knownNames++) Bridge.Property(knownNames, Shader.Names[knownNames]);
        Bridge.Submit(MemoryMarshal.AsBytes(data.AsSpan(0, used)));
        used = 0;
    }
}

/// <summary>Short marks that the game draws with its own flecks.</summary>
public static class Effects
{
    private struct Mark { public Vector3 At; public float Age, Life, Size, Turn, Speed; public bool Fire, Gas; }
    private static readonly List<Mark> Marks = new();
    public static void Puff(Map map, IntVec3 cell)
    {
        for (int i = 0; i < 4; i++) Add(cell, .5f, .7f, 1.1f, false);
    }
    public static void Explosion(Map map, IntVec3 cell, float radius, bool gas)
    {
        if (gas) { for (int i = 0; i < 22; i++) Add(cell, radius * .5f, 5, radius * .55f, false, true); return; }
        for (int i = 0; i < 14; i++) Add(cell, radius * .55f, .75f, radius * .7f, true);
        for (int i = 0; i < 8; i++) Add(cell, radius * .5f, 1.5f, radius * .6f, false);
    }
    internal static void Smoke(Vector3 at, float size) => Marks.Add(new() { At = at, Life = 2.4f, Size = size * 2.2f, Turn = at.x * 97 });
    internal static void Spark(Vector3 at, float angle, float speed)
    {
        for (int i = 0; i < 4; i++) Marks.Add(new() { At = at, Life = .45f, Size = .16f, Turn = angle + i * 24 - 36, Speed = speed * (1 + i * .4f), Fire = true });
    }
    private static void Add(IntVec3 c, float spread, float life, float size, bool fire, bool gas = false) => Marks.Add(new()
    {
        At = new(c.x + .5f + Rand.Range(-spread, spread), 0, c.z + .5f + Rand.Range(-spread, spread)), Life = life * Rand.Range(.7f, 1.2f), Size = size, Turn = Rand.Range(0, 360), Fire = fire, Gas = gas,
    });
    internal static void Clear() => Marks.Clear();
    internal static void Draw(float seconds)
    {
        for (int i = Marks.Count - 1; i >= 0; i--)
        {
            var m = Marks[i];
            m.Age += seconds;
            if (m.Age >= m.Life) { Marks.RemoveAt(i); continue; }
            if (m.Speed > 0) m.At += Quaternion.AngleAxis(m.Turn, Vector3.up) * Vector3.forward * (m.Speed * seconds);
            Marks[i] = m;
            float t = m.Age / m.Life, s = m.Size * (.6f + t * .7f);
            Frame.Sprite("Site/Effects/Puff", m.At.x, m.At.z + t * .3f, AltitudeLayer.MoteOverhead.AltitudeFor() + (m.Fire ? .02f : 0), s, s, m.Turn + t * 30,
                m.Fire ? new Color(1, .75f - t * .5f, .25f - t * .2f) : m.Gas ? new Color(.6f, .78f, .25f) : new Color(.86f, .84f, .78f), (1 - t) * (m.Fire ? .85f : .4f));
        }
    }
}
