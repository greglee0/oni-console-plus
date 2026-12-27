using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Render-only. Each native foreground quad covers the four quadrants around a grid
// intersection. Keep one quad for the solid on its upper right, shifted half a cell.
// Opaque material keeps the original substance texture without the irregular alpha mask.
[HarmonyPatch]
internal static class StraightTerrain
{
    private static readonly System.Type Chunk = typeof(GroundRenderer).GetNestedType("ElementChunk", BindingFlags.NonPublic);
    private static readonly System.Type Data = Chunk?.GetNestedType("RenderData", BindingFlags.NonPublic);
    private static readonly FieldInfo Positions = Data?.GetField("pos");
    private static readonly FieldInfo UV = Data?.GetField("uv");
    private static readonly FieldInfo Indices = Data?.GetField("indices");
    private static readonly FieldInfo Dirty = typeof(GroundRenderer).GetField("dirtyChunks", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly List<Vector2I> Cells = new();
    private static bool active;

    private static MethodBase TargetMethod() => Chunk?.GetMethod("Build");

    internal static void SetActive(bool enabled)
    {
        if (active == enabled) return;
        active = enabled;
        var world = World.Instance;
        if (world == null || world.groundRenderer == null || Dirty?.GetValue(world.groundRenderer) is not bool[,] dirty) return;
        for (int x = 0; x < dirty.GetLength(0); x++)
            for (int y = 0; y < dirty.GetLength(1); y++) dirty[x, y] = true;
    }

    private static void Prefix(SimHashes ___element, object ___opaque, object ___alpha)
    {
        if (!active || !Read(___opaque, out var solid, out var uv, out var indices) ||
            !Read(___alpha, out var edge, out var edgeUV, out var edgeIndices)) return;
        Cells.Clear();
        Include(solid, ___element);
        Include(edge, ___element);
        solid.Clear(); uv.Clear(); indices.Clear();
        edge.Clear(); edgeUV.Clear(); edgeIndices.Clear();
        foreach (var cell in Cells) Square(cell.x, cell.y, solid, uv, indices);
    }

    private static bool Read(object data, out List<Vector3> positions, out List<Vector2> uv, out List<int> indices)
    {
        positions = Positions?.GetValue(data) as List<Vector3>;
        uv = UV?.GetValue(data) as List<Vector2>;
        indices = Indices?.GetValue(data) as List<int>;
        return positions != null && positions.Count % 4 == 0 && uv?.Count == positions.Count && indices?.Count == positions.Count / 4 * 6;
    }

    private static void Include(List<Vector3> vertices, SimHashes element)
    {
        for (int i = 0; i < vertices.Count; i += 4)
        {
            int x = Mathf.RoundToInt(vertices[i].x + .5f), y = Mathf.RoundToInt(vertices[i].y + .5f);
            int cell = Grid.XYToCell(x, y);
            if (Grid.IsValidCell(cell) && Grid.RenderedByWorld[cell] && Grid.Element[cell].id == element)
                Cells.Add(new Vector2I(x, y));
        }
    }

    internal static void Square(int x, int y, List<Vector3> vertices, List<Vector2> uv, List<int> indices)
    {
        int first = vertices.Count;
        for (int i = 0; i < 4; i++)
        {
            int dx = i & 1, dy = i >> 1;
            vertices.Add(new Vector3(x + dx, y + dy, 0f));
            uv.Add(new Vector2(dx, dy));
        }
        indices.Add(first); indices.Add(first + 1); indices.Add(first + 3);
        indices.Add(first); indices.Add(first + 3); indices.Add(first + 2);
    }
}
