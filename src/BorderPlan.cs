using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Work inward from the actual rim, never from an isolated deposit or geyser base.
internal sealed class BorderPlan
{
    internal enum Edge { Bottom, Left, Right }
    internal const int MaxDepth = 8, MaxChanges = 6000;
    internal readonly List<(int cell, SimHashes before)> Changes = new();
    internal int Added, Removed, Skipped;
    internal bool TooLarge => Changes.Count > MaxChanges;

    // Zero is the outermost cell. A missing rim or an unusually deep vein isn't safe to edit.
    internal static (int start, int end) Slice(int run, int thickness, bool allowRemoval)
    {
        if (run < 1 || run > MaxDepth || thickness < 1 || thickness > 6 || (run > thickness && !allowRemoval)) return (0, 0);
        return (Math.Min(run, thickness), Math.Max(run, thickness));
    }

    internal static BorderPlan Preview(Edge edge, int thickness)
    {
        var result = new BorderPlan();
        var world = ClusterManager.Instance.activeWorld;
        if (world.IsModuleInterior || Math.Min(world.Width, world.Height) <= MaxDepth * 2) return result;
        bool bottom = edge == Edge.Bottom;
        int length = bottom ? world.Width : world.Height;
        var origin = world.WorldOffset;
        var occupied = new HashSet<int>();
        foreach (var dupe in Components.LiveMinionIdentities)
        {
            if (dupe == null) continue;
            int cell = Grid.PosToCell(dupe);
            occupied.Add(cell);
            occupied.Add(Grid.CellAbove(cell));
        }
        foreach (var item in Components.Pickupables.Items)
            if (item != null) occupied.Add(Grid.PosToCell(item));
        foreach (var brain in Components.Brains.Items)
            if (brain != null) occupied.Add(Grid.PosToCell(brain));
        foreach (var layer in Grid.ObjectLayers)
            if (layer != null)
                foreach (var pair in layer)
                    if (pair.Value != null) occupied.Add(pair.Key);

        // Leave the corners and the entire outermost layer untouched. Skip a whole
        // column if removing only part of it would leave a floating island.
        for (int line = MaxDepth; line < length - MaxDepth && !result.TooLarge; line++)
        {
            int Cell(int depth) => Grid.XYToCell(origin.x + (bottom ? line : edge == Edge.Left ? depth : world.Width - 1 - depth),
                origin.y + (bottom ? depth : line));
            int run = 0;
            while (run <= MaxDepth && MapActions.Valid(Cell(run)) && Grid.Element[Cell(run)].id == SimHashes.Unobtanium) run++;
            var (start, end) = Slice(run, thickness, Preferences.Current.AllowNeutroniumDestruction);
            if (start == end) { if (run != thickness) result.Skipped++; continue; }
            bool safe = true;
            for (int d = start; d < end; d++)
            {
                int cell = Cell(d);
                if (!MapActions.Valid(cell) || !Grid.IsVisible(cell) || occupied.Contains(cell) || Grid.Element[cell].IsLiquid ||
                    Grid.Element[cell].id == SimHashes.Void || MapActions.Protected(Grid.Element[cell].id)) { safe = false; break; }
            }
            if (!safe) { result.Skipped++; continue; }
            for (int d = start; d < end; d++)
            {
                int cell = Cell(d);
                var before = Grid.Element[cell].id;
                result.Changes.Add((cell, before));
                if (before == SimHashes.Unobtanium) result.Removed++; else result.Added++;
            }
        }
        return result;
    }

    internal bool Matches(BorderPlan other) => !TooLarge && Changes.Count > 0 && Changes.SequenceEqual(other.Changes);

    internal void Apply(MapUndo undo)
    {
        if (TooLarge || (Removed > 0 && !Preferences.Current.AllowNeutroniumDestruction)) throw new InvalidOperationException();
        var material = ElementLoader.FindElementByHash(SimHashes.Unobtanium);
        foreach (var (cell, before) in Changes)
        {
            undo.Remember(cell);
            bool remove = before == SimHashes.Unobtanium;
            SimMessages.ReplaceElement(cell, remove ? SimHashes.Vacuum : material.id, CellEventLogger.Instance.SandBoxTool,
                remove ? 0f : material.defaultValues.mass, remove ? 0f : material.defaultValues.temperature, byte.MaxValue, 0);
        }
    }
}
