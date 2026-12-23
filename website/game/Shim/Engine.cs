// Instanced drawing of the game engine, as used by TransitBatch.
using System;

namespace Waylith.Rendering
{
    public sealed class InstanceDataBuffer
    {
        public const int SlotCount = 3;
        public int CurrentGeneration { get; private set; }
        public int Count { get; private set; }
        public ReadOnlySpan<byte> GetBytes(int slot) => Slots[slot];
        internal readonly byte[][] Slots = new byte[SlotCount][];
        public int Write(ReadOnlySpan<byte> data, int stride, int count)
        {
            CurrentGeneration = (CurrentGeneration + 1) % SlotCount;
            Slots[CurrentGeneration] = data[..(stride * count)].ToArray();
            Count = count;
            return CurrentGeneration;
        }
    }
    public sealed class InstanceStorageBinding(int property, InstanceDataBuffer buffer, int slot)
    {
        internal ReadOnlySpan<byte> Data => buffer.Slots[slot];
        internal readonly int Property = property;
    }
    public sealed class InstancedDrawInfo
    {
        internal int Count;
        internal InstanceStorageBinding[] Bindings;
        public static InstancedDrawInfo Direct(int count, InstanceStorageBinding[] bindings, System.Numerics.Vector3 centre) => new() { Count = count, Bindings = bindings };
        public void ReconfigureDirect(int count, InstanceStorageBinding[] bindings, System.Numerics.Vector3 centre) { Count = count; Bindings = bindings; }
    }
    public readonly struct MeshDrawCommand(object mesh, object material, object block, System.Numerics.Matrix4x4 matrix, int submesh, int pass, InstancedDrawInfo info)
    {
        internal readonly object Mesh = mesh, Material = material;
        internal readonly InstancedDrawInfo Info = info;
    }
    public static class LayerPassRouter { public static int Resolve(int layer) => layer; }
    public static class MeshDrawSubmission
    {
        public static void Enqueue(in MeshDrawCommand c) => Web.Frame.Draw((UnityEngine.Mesh)c.Mesh, UnityEngine.Matrix4x4.identity,
            (UnityEngine.Material)c.Material, null, c.Info.Count, c.Info.Bindings[0].Data);
    }
}

namespace HarmonyLib
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;

    public enum MethodType { Normal, Getter, Setter }
    public static class Priority { public const int First = 800; }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class HarmonyPatch : Attribute
    {
        internal readonly Type Target;
        internal readonly string Method;
        public HarmonyPatch() { }
        public HarmonyPatch(Type target, string method, params Type[] arguments) { Target = target; Method = method; }
        public HarmonyPatch(Type target, string method, MethodType kind) { Target = target; Method = (kind == MethodType.Setter ? "set_" : "get_") + method; }
    }
    public class HarmonyPrefix : Attribute { }
    public class HarmonyPostfix : Attribute { }
    public class HarmonyPriority(int value) : Attribute { public int Value = value; }

    public static class AccessTools
    {
        public delegate ref F FieldRef<T, F>(T instance);
        public static FieldRef<T, F> FieldRefAccess<T, F>(string name)
        {
            if (typeof(T) == typeof(Verse.TickManager) && name == "realTimeToTickThrough")
                return (FieldRef<T, F>)(object)(FieldRef<Verse.TickManager, float>)(static t => ref t.realTimeToTickThrough);
            throw new MissingFieldException(typeof(T).Name, name);
        }
        public static MethodInfo Method(Type type, string name) => type.GetMethod(name, (BindingFlags)62);
    }

    /// <summary>Runs the patches of the mod at the few places where the shim calls them. No code is rewritten.</summary>
    internal static class Patches
    {
        private static readonly Dictionary<(Type, string), (MethodInfo Prefix, MethodInfo Postfix)> Table = new();
        static Patches()
        {
            foreach (var type in typeof(Patches).Assembly.GetTypes())
            {
                var owner = type.GetCustomAttributes<HarmonyPatch>().ToList();
                if (owner.Count == 0) continue;
                foreach (var method in type.GetMethods((BindingFlags)56))
                {
                    bool prefix = method.Name == "Prefix" || method.IsDefined(typeof(HarmonyPrefix)), postfix = method.Name == "Postfix" || method.IsDefined(typeof(HarmonyPostfix));
                    var patch = method.GetCustomAttributes<HarmonyPatch>().Concat(owner).FirstOrDefault(p => p.Target != null);
                    if (!prefix && !postfix || patch == null) continue;
                    var old = Table.GetValueOrDefault((patch.Target, patch.Method));
                    Table[(patch.Target, patch.Method)] = prefix ? (method, old.Postfix) : (old.Prefix, method);
                }
            }
        }
        /// <summary>False if the original method must not run. Values of ref parameters return in <paramref name="values"/>.</summary>
        internal static bool Prefix(Type target, string name, object instance, params (string Name, object Value)[] values)
        {
            var method = Table.GetValueOrDefault((target, name)).Prefix;
            if (method == null) return true;
            var parameters = method.GetParameters();
            var list = parameters.Select(p => p.Name == "__instance" ? instance : values.First(v => v.Name == p.Name).Value).ToArray();
            var result = method.Invoke(null, list);
            for (int i = 0; i < parameters.Length; i++)
                for (int k = 0; k < values.Length; k++)
                    if (values[k].Name == parameters[i].Name) values[k].Value = list[i];
            return result is not false;
        }
        internal static void Postfix(Type target, string name, object instance) =>
            Table.GetValueOrDefault((target, name)).Postfix?.Invoke(null, [instance]);
    }
}
