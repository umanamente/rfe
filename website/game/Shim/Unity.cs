// The part of the Unity API that the drawing code of the mod calls. Drawing ends in the frame buffer of Web.Frame.
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine;

public struct Vector2(float x, float y) : IEquatable<Vector2>
{
    public float x = x, y = y;
    public static Vector2 one => new(1, 1);
    public static Vector2 zero => default;
    public readonly float magnitude => MathF.Sqrt(x * x + y * y);
    public readonly Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
    public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
    public static Vector2 operator *(Vector2 a, float s) => new(a.x * s, a.y * s);
    public static Vector2 operator /(Vector2 a, float s) => new(a.x / s, a.y / s);
    public static bool operator ==(Vector2 a, Vector2 b) => a.Equals(b);
    public static bool operator !=(Vector2 a, Vector2 b) => !a.Equals(b);
    public readonly bool Equals(Vector2 o) => x == o.x && y == o.y;
    public override readonly bool Equals(object o) => o is Vector2 v && Equals(v);
    public override readonly int GetHashCode() => HashCode.Combine(x, y);
}

public struct Vector3(float x, float y, float z) : IEquatable<Vector3>
{
    public float x = x, y = y, z = z;
    public static Vector3 zero => default;
    public static Vector3 one => new(1, 1, 1);
    public static Vector3 up => new(0, 1, 0);
    public static Vector3 left => new(-1, 0, 0);
    public static Vector3 right => new(1, 0, 0);
    public static Vector3 forward => new(0, 0, 1);
    public readonly float magnitude => MathF.Sqrt(x * x + y * y + z * z);
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
    public static Vector3 operator *(float s, Vector3 a) => a * s;
    public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
    public static Vector3 MoveTowards(Vector3 a, Vector3 b, float step) => (b - a).magnitude is var way && way <= step ? b : a + (b - a) * (step / way);
    public static bool operator ==(Vector3 a, Vector3 b) => a.Equals(b);
    public static bool operator !=(Vector3 a, Vector3 b) => !a.Equals(b);
    public readonly bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
    public override readonly bool Equals(object o) => o is Vector3 v && Equals(v);
    public override readonly int GetHashCode() => HashCode.Combine(x, y, z);
}

public struct Vector4(float x, float y, float z, float w) : IEquatable<Vector4>
{
    public float x = x, y = y, z = z, w = w;
    public static Vector4 operator *(Vector4 v, float k) => new(v.x * k, v.y * k, v.z * k, v.w * k);
    public static Vector4 one => new(1, 1, 1, 1);
    public static Vector4 zero => default;
    public static implicit operator Vector4(Color c) => new(c.r, c.g, c.b, c.a);
    public static implicit operator Vector4(Vector3 v) => new(v.x, v.y, v.z, 0);
    public static implicit operator Vector4(Vector2 v) => new(v.x, v.y, 0, 0);
    public readonly bool Equals(Vector4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
    public override readonly bool Equals(object o) => o is Vector4 v && Equals(v);
    public override readonly int GetHashCode() => HashCode.Combine(x, y, z, w);
}

public struct Color(float r, float g, float b, float a = 1) : IEquatable<Color>
{
    public float r = r, g = g, b = b, a = a;
    public static implicit operator Color(Color32 c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    public static Color Lerp(Color a, Color b, float t) => new(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
    public static Color white => new(1, 1, 1);
    public static Color yellow => new(1, .92f, .016f);
    public static Color clear => new(0, 0, 0, 0);
    public static Color gray => new(.5f, .5f, .5f);
    public static Color operator *(Color a, Color b) => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
    public static Color operator *(Color a, float b) => new(a.r * b, a.g * b, a.b * b, a.a * b);
    public static Color blue => new(0, 0, 1);
    public static Color red => new(1, 0, 0);
    public static Color green => new(0, 1, 0);
    public readonly bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
    public override readonly bool Equals(object o) => o is Color v && Equals(v);
    public override readonly int GetHashCode() => HashCode.Combine(r, g, b, a);
    public static bool operator ==(Color a, Color b) => a.Equals(b);
    public static bool operator !=(Color a, Color b) => !a.Equals(b);
}

/// <summary>Only turns about the vertical axis occur on the map.</summary>
/// <summary>A turn around the vertical axis after a tilt around the x axis. Parts of the mod need no other rotation.</summary>
public struct Quaternion
{
    public float Degrees, Tilt;
    public static Quaternion identity => default;
    // The camera looks straight down, so a small tilt of a part does not show.
    public static Quaternion Euler(Vector3 angles) => new() { Degrees = angles.y };
    public static Quaternion AngleAxis(float angle, Vector3 axis) => new() { Degrees = angle * MathF.Sign(axis.y), Tilt = angle * MathF.Sign(axis.x) };
    // Only a turn can come before another rotation. A tilt before a turn would need a third angle.
    public static Quaternion operator *(Quaternion a, Quaternion b) => new() { Degrees = a.Degrees + b.Degrees, Tilt = a.Tilt + b.Tilt };
    public static Vector3 operator *(Quaternion q, Vector3 v)
    {
        float a = q.Degrees * Mathf.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a);
        if (q.Tilt != 0)
        {
            float t = q.Tilt * Mathf.Deg2Rad, ct = MathF.Cos(t), st = MathF.Sin(t);
            v = new(v.x, ct * v.y - st * v.z, st * v.y + ct * v.z);
        }
        return new(c * v.x + s * v.z, v.y, c * v.z - s * v.x);
    }
}

public struct Matrix4x4
{
    public Vector3 Position, Scale;
    public float Degrees, Tilt;
    public static Matrix4x4 identity => TRS(default, default, Vector3.one);
    public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => new() { Position = p, Degrees = q.Degrees, Tilt = q.Tilt, Scale = s };
    /// <summary>Puts one placement inside another. The outer one must not stretch, or only a move may follow it.</summary>
    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
    {
        var turn = new Quaternion { Degrees = a.Degrees, Tilt = a.Tilt };
        return new() { Position = a.Position + turn * new Vector3(a.Scale.x * b.Position.x, a.Scale.y * b.Position.y, a.Scale.z * b.Position.z), Degrees = a.Degrees + b.Degrees, Tilt = a.Tilt + b.Tilt, Scale = new(a.Scale.x * b.Scale.x, a.Scale.y * b.Scale.y, a.Scale.z * b.Scale.z) };
    }
    public float m13 { readonly get => Position.y; set => Position.y = value; }
    public static Matrix4x4 Translate(Vector3 p) => TRS(p, default, Vector3.one);
}

public static class Mathf
{
    public const float PI = MathF.PI, Deg2Rad = MathF.PI / 180, Rad2Deg = 180 / MathF.PI;
    public static float Atan2(float y, float x) => MathF.Atan2(y, x);
    public static float Sign(float v) => v < 0 ? -1 : 1;
    public static float Pow(float a, float b) => MathF.Pow(a, b);
    public static float Repeat(float t, float length) => Math.Clamp(t - MathF.Floor(t / length) * length, 0, length);
    public static float Sin(float x) => MathF.Sin(x);
    public static float Cos(float x) => MathF.Cos(x);
    public static float Abs(float x) => MathF.Abs(x);
    public static float Max(float a, float b) => a > b ? a : b;
    public static float Min(float a, float b) => a < b ? a : b;
    public static int Max(int a, int b) => a > b ? a : b;
    public static int Min(int a, int b) => a < b ? a : b;
    public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    public static float Clamp01(float v) => Clamp(v, 0, 1);
    public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
    public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * t * t * (3 - 2 * t); }
    public static float MoveTowards(float a, float b, float step) => MathF.Abs(b - a) <= step ? b : a + MathF.Sign(b - a) * step;
    public static int RoundToInt(float v) => (int)MathF.Round(v);
    public static int FloorToInt(float v) => (int)MathF.Floor(v);
    public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
}

public struct Rect(float x, float y, float width, float height)
{
    public float x = x, y = y, width = width, height = height;
    public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new(x0, y0, x1 - x0, y1 - y0);
    public readonly Vector2 min => new(x, y);
    public readonly Vector2 max => new(x + width, y + height);
    public readonly Vector2 center => new(x + width / 2, y + height / 2);
    public readonly Vector2 size => new(width, height);
}
public struct Bounds(Vector3 center, Vector3 size) { public Vector3 center = center, size = size; }

// Every picture of the site is square, and the machines only ask for its proportions.
public class Texture(string path)
{
    public readonly string Path = path;
    private byte[] pixels;
    /// <summary>Pixels of the few pictures that machines measure, see "measured" in sources.json.</summary>
    internal byte[] Pixels => pixels ??= Load();
    private byte[] Load()
    {
        using var file = typeof(Texture).Assembly.GetManifestResourceStream(Path);
        if (file == null) return [];
        var data = new byte[file.Length];
        file.ReadExactly(data);
        return data;
    }
    public bool isReadable => Pixels.Length > 0;
    public int width => isReadable ? 96 : 256;
    public int height => width;
}
public class Texture2D(string path) : Texture(path) { public int mipmapCount => 1; }

public sealed class Shader
{
    public readonly string Name;
    private static readonly Dictionary<string, int> Ids = new();
    internal static readonly List<string> Names = new();
    internal static readonly Dictionary<int, Vector4> Globals = new();
    internal Shader(string name) => Name = name;
    public static int PropertyToID(string name)
    {
        if (Ids.TryGetValue(name, out int id)) return id;
        Ids[name] = id = Names.Count;
        Names.Add(name);
        return id;
    }
    public static void SetGlobalVector(int id, Vector4 value) => Globals[id] = value;
    public static void SetGlobalFloat(int id, float value) => Globals[id] = new(value, 0, 0, 0);
}

public class MaterialPropertyBlock
{
    internal readonly Dictionary<int, Vector4> Values = new();
    internal Dictionary<int, Texture> Textures;
    public void SetVector(int id, Vector4 v) => Values[id] = v;
    public void SetColor(int id, Color v) => Values[id] = v;
    public void SetTexture(int id, Texture texture) => (Textures ??= new())[id] = texture;
    public void SetFloat(int id, float v) => Values[id] = new(v, 0, 0, 0);
    public void Clear() { Values.Clear(); Textures = null; }
}

public class Material(Shader shader)
{
    internal static readonly List<Material> All = new();
    internal readonly int Id = Register();
    private static int Register() { All.Add(null); return All.Count - 1; }
    internal readonly Dictionary<string, Texture> Textures = new();
    internal bool Sent;
    public Shader shader = shader;
    public Color color = Color.white;
    public bool enableInstancing;
    public int renderQueue => shader.Name == "Transparent" ? 3000 : 2900;
    public string name = "";
    public Vector2 mainTextureScale = Vector2.one, mainTextureOffset;
    public Material(Material from) : this(from.shader)
    {
        (color, mainTextureScale, mainTextureOffset) = (from.color, from.mainTextureScale, from.mainTextureOffset);
        foreach (var (key, texture) in from.Textures) Textures[key] = texture;
        foreach (var (key, value) in from.Values) Values[key] = value;
    }
    private Mesh part;
    /// <summary>The square with the part of the picture that the material shows.</summary>
    internal Mesh Part(Mesh mesh)
    {
        if (mainTextureScale.x == 1 && mainTextureScale.y == 1 || mesh.uv == null) return mesh;
        return part ??= new() { vertices = mesh.vertices, triangles = mesh.triangles, uv = System.Array.ConvertAll(mesh.uv, p => new Vector2(mainTextureOffset.x + p.x * mainTextureScale.x, mainTextureOffset.y + p.y * mainTextureScale.y)) };
    }
    public Texture mainTexture
    {
        get => Textures.GetValueOrDefault("_MainTex");
        set => SetTexture("_MainTex", value);
    }
    public object engineMaterial => this;
    internal readonly Dictionary<string, Vector4> Values = new();
    public bool HasProperty(string name) => Values.ContainsKey(name);
    public float GetFloat(string name) => Values[name].x;
    public void SetFloat(string name, float value) => SetVector(name, new(value, 0, 0, 0));
    public void SetColor(string name, Color value) => SetVector(name, value);
    public void SetVector(string name, Vector4 value) { Values[name] = value; Sent = false; }
    public void SetTexture(int id, Texture texture) => SetTexture(Shader.Names[id], texture);
    public void SetTexture(string name, Texture texture) { Textures[name] = texture; Sent = false; }
    private Dictionary<string, Material> dressed;
    /// <summary>The same material with the pictures of a property block. WebGL binds pictures with the material.</summary>
    internal Material With(Dictionary<int, Texture> extra)
    {
        string key = string.Join('|', extra.Select(t => t.Key + "=" + t.Value?.Path));
        if ((dressed ??= new()).TryGetValue(key, out var copy)) return copy;
        dressed[key] = copy = new(shader) { color = color };
        foreach (var (name, texture) in Textures) copy.Textures[name] = texture;
        foreach (var (name, value) in Values) copy.Values[name] = value;
        foreach (var (id, texture) in extra) copy.Textures[Shader.Names[id]] = texture;
        return copy;
    }
}

public class Mesh
{
    private static int next;
    internal readonly int Id = next++;
    internal bool Sent;
    public string name;
    public Vector3[] vertices;
    public Vector2[] uv;
    public int[] triangles;
    public Color32[] colors;
    /// <summary>One number for the whole mesh in the third component of its texture coordinates.</summary>
    internal float uvz;
    public Bounds bounds;
    public object EngineMesh => this;
    public void SetVertices(Vector3[] v) => vertices = v;
    public void SetVertices(System.Collections.Generic.List<Vector3> v) => vertices = v.ToArray();
    public void SetColors(System.Collections.Generic.List<Color32> c) => colors = c.ToArray();
    public void SetTriangles(System.Collections.Generic.List<int> t, int _) => triangles = t.ToArray();
    public void SetUVs(int _, Vector2[] v) => uv = v;
    public void SetTriangles(int[] t, int _) => triangles = t;
    public void RecalculateBounds() { }
}

public enum TextAnchor { MiddleCenter }
public enum TextClipping { Clip }
/// <summary>Displays of the site have one built-in set of digits, so a font is only a name.</summary>
public sealed class Font(string name)
{
    public readonly string Name = name;
    public int GameFontIndex => 3;
    public static string[] GetOSInstalledFontNames() => ["Consolas Bold"];
    public static Font CreateDynamicFontFromOSFont(string name, int size) => new(name);
    public void Dispose() { }
}
public static class Resources { public static T Load<T>(string path) => (T)(object)new Font(path); }
public static class GUI { public static Color color; }
public class GUIContent { public string text; }
public class GUIStyle
{
    public class State { public Color textColor; }
    public Font font;
    public TextAnchor alignment;
    public bool wordWrap;
    public TextClipping clipping;
    public int fontSize;
    public readonly State normal = new();
    public Vector2 CalcSize(GUIContent content) => new(content.text.Length * fontSize * .55f, fontSize * 1.17f);
}
public class Object { public static void Destroy(object o) { } }
public static class Graphics
{
    public static void DrawMesh(Mesh mesh, Vector3 at, Quaternion turn, Material material, int layer) => DrawMesh(mesh, Matrix4x4.TRS(at, turn, Vector3.one), material, layer);
    public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer) => Web.Frame.Draw(mesh, matrix, material, null, 1, default);
    public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer, object camera, int submesh, MaterialPropertyBlock block) =>
        Web.Frame.Draw(mesh, matrix, material, block, 1, default);
}

public static class Time
{
    public static int frameCount;
    public static float unscaledDeltaTime, realtimeSinceStartup;
}
