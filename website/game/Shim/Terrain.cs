// Floors. The mod paints the edges between floor cells into the vertex colours of the terrain mesh.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace UnityEngine
{
    public struct Color32(byte r, byte g, byte b, byte a) { public byte r = r, g = g, b = b, a = a; }
}
namespace Verse
{
    public class TerrainDef : Def
    {
        public enum TerrainCategoryType { Misc, Soil, Sand, Stone }
        public Shader customShader;
        public Color color = Color.white;
        public string designatorDropdown;
        public bool natural;
        public TerrainCategoryType categoryType;
        public bool IsWater => false;
        public bool IsIce => false;
        public bool IsRock => categoryType == TerrainCategoryType.Stone;
        internal ShaderValues customShaderParameters = new();
        internal Costs costList = new();
        internal sealed class ShaderValues { public float _Slope, _Wear; }
        internal sealed class Costs { public int Steel; }
    }
    public class TerrainGrid(Map map)
    {
        internal readonly TerrainDef[] Cells = new TerrainDef[map.Width * map.Height];
        public TerrainDef TerrainAt(IntVec3 c) => Cells[c.z * map.Width + c.x];
        internal void Set(IntVec3 c, TerrainDef d) { if (c.InBounds(map)) Cells[c.z * map.Width + c.x] = d; }
    }
    public class LayerSubMesh { public List<Vector3> verts = new(); public List<Color32> colors = new(); public List<int> tris = new(); public Material material; internal Mesh Mesh; internal TerrainDef Floor; }
    public class MapDrawLayer(Map map) { internal Map map = map; public List<LayerSubMesh> subMeshes = new(); }
    public class SectionLayer_Terrain(Map map) : MapDrawLayer(map)
    {
        private readonly Dictionary<TerrainDef, MaterialPropertyBlock> blocks = new();
        private readonly Dictionary<TerrainDef, (Material Material, Mesh Mesh)> parts = new();
        internal void Build()
        {
            subMeshes.Clear();
            foreach (var group in Enumerable.Range(0, map.terrainGrid.Cells.Length).GroupBy(i => map.terrainGrid.Cells[i]))
            {
                if (group.Key?.customShader == null) continue;
                if (!parts.TryGetValue(group.Key, out var known)) known = parts[group.Key] = (new(group.Key.customShader), new() { name = group.Key.defName });
                var part = new LayerSubMesh { material = known.Material, Mesh = known.Mesh, Floor = group.Key };
                var triangles = new List<int>();
                foreach (int i in group)
                {
                    int x = i % map.Width, z = i / map.Width, v = part.verts.Count;
                    part.verts.AddRange([new(x, 0, z), new(x, 0, z + 1), new(x + 1, 0, z + 1), new(x + 1, 0, z)]);
                    for (int k = 0; k < 4; k++) part.colors.Add(default);
                    triangles.AddRange([v, v + 1, v + 2, v, v + 2, v + 3]);
                }
                var block = blocks[group.Key] = new();
                block.SetColor(Shader.PropertyToID("_Color"), group.Key.color);
                block.SetFloat(Shader.PropertyToID("_Wear"), group.Key.customShaderParameters._Wear);
                block.SetFloat(Shader.PropertyToID("_Slope"), group.Key.customShaderParameters._Slope);
                part.Mesh.triangles = triangles.ToArray();
                part.Mesh.Sent = false;
                subMeshes.Add(part);
            }
            Patches.Prefix(typeof(MapDrawLayer), "FinalizeMesh", this, ("___map", map));
            foreach (var part in subMeshes) { part.Mesh.vertices = part.verts.ToArray(); part.Mesh.colors = part.colors.ToArray(); }
        }
        internal void Draw()
        {
            foreach (var part in subMeshes) Graphics.DrawMesh(part.Mesh, Matrix4x4.identity, part.material, 0, null, 0, blocks[part.Floor]);
        }
    }
}
