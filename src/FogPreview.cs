using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Shows hidden cells without exploring them. While a preview is on, the real fog is kept in
// RealFog and continues to record what duplicants discover, so neither restoring the fog nor
// saving the colony loses exploration done in the meantime.
internal static class FogPreview
{
    private static readonly Dictionary<int, byte> RealFog = new Dictionary<int, byte>();
    private static readonly HashSet<AxialI> PreviewedPlanets = new HashSet<AxialI>();
    private static MethodInfo updateClusterMap;
    private static byte[] grid;

    // Grid.Visible is a new array in each loaded colony.
    private static void FollowColony()
    {
        if (ReferenceEquals(grid, Grid.Visible)) return;
        RealFog.Clear();
        PreviewedPlanets.Clear();
        grid = Grid.Visible;
    }

    // A brush edits the saved visibility, not the temporary preview. Never reset Spawnable:
    // hiding a discovered feature must not cause a second world-generation spawn.
    internal readonly struct State
    {
        internal readonly byte Visibility;
        private readonly bool previewed, revealed;

        internal State(int cell)
        {
            FollowColony();
            previewed = RealFog.TryGetValue(cell, out byte real);
            Visibility = previewed ? real : Grid.Visible[cell];
            revealed = Grid.Revealed[cell];
        }

        internal void Restore(int cell)
        {
            FollowColony();
            if (previewed) RealFog[cell] = Visibility;
            else RealFog.Remove(cell);
            Grid.Visible[cell] = previewed ? byte.MaxValue : Visibility;
            Grid.Revealed[cell] = revealed;
        }
    }

    internal static bool Paint(int cell, bool hide, MapUndo undo)
    {
        var before = new State(cell);
        if (hide ? Grid.Visible[cell] == 0 : before.Visibility == byte.MaxValue) return false;
        undo.RememberFog(cell, before);
        RealFog.Remove(cell);
        Grid.Visible[cell] = before.Visibility;
        if (hide)
        {
            Grid.Visible[cell] = 0;
            Grid.Revealed[cell] = false;
        }
        else Grid.Reveal(cell, byte.MaxValue, forceReveal: true);
        return true;
    }

    internal static int RevealWorld()
    {
        FollowColony();
        var world = ClusterManager.Instance.activeWorld;
        var offset = world.WorldOffset;
        var size = world.WorldSize;
        int changed = 0;
        for (int y = offset.y; y < offset.y + size.y; y++)
            for (int x = offset.x; x < offset.x + size.x; x++)
            {
                int cell = Grid.XYToCell(x, y);
                if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != world.id || Grid.Visible[cell] == byte.MaxValue) continue;
                RealFog[cell] = Grid.Visible[cell];
                Grid.Visible[cell] = byte.MaxValue;
                changed++;
            }
        return changed;
    }

    internal static int RestoreWorld()
    {
        FollowColony();
        int world = ClusterManager.Instance.activeWorldId;
        var cells = RealFog.Keys.Where(cell => Grid.WorldIdx[cell] == world).ToArray();
        foreach (int cell in cells)
        {
            Grid.Visible[cell] = RealFog[cell];
            RealFog.Remove(cell);
        }
        return cells.Length;
    }

    internal static bool IsPreviewed(AxialI location)
    {
        FollowColony();
        return PreviewedPlanets.Contains(location);
    }

    internal static void TogglePlanet(AxialI location)
    {
        FollowColony();
        if (!PreviewedPlanets.Remove(location)) PreviewedPlanets.Add(location);
        RefreshClusterMap();
    }

    internal static void RestorePlanets()
    {
        FollowColony();
        PreviewedPlanets.Clear();
        RefreshClusterMap();
    }

    internal static void Clear()
    {
        FollowColony();
        foreach (var pair in RealFog) Grid.Visible[pair.Key] = pair.Value;
        RealFog.Clear();
        RestorePlanets();
    }

    private static void RefreshClusterMap()
    {
        var screen = ClusterMapScreen.Instance;
        if (screen == null || !screen.IsScreenActive()) return;
        updateClusterMap ??= AccessTools.Method(typeof(ClusterMapScreen), "UpdateVis");
        updateClusterMap?.Invoke(screen, new object[] { false });
    }

    // The game skips cells that already look revealed. Put the real fog back for the length of
    // the call; the Grid.Reveal patch below records each cell the game then uncovers.
    [HarmonyPatch(typeof(GridVisibility), nameof(GridVisibility.Reveal))]
    private static class ExploreUnderPreview
    {
        private static void Prefix(int baseX, int baseY, int radius, out bool __state)
        {
            __state = RealFog.Count != 0 && ReferenceEquals(grid, Grid.Visible);
            if (__state) ForEachPreviewed(baseX, baseY, radius, cell => Grid.Visible[cell] = RealFog[cell]);
        }

        private static void Finalizer(int baseX, int baseY, int radius, bool __state)
        {
            if (__state) ForEachPreviewed(baseX, baseY, radius, cell => Grid.Visible[cell] = byte.MaxValue);
        }

        private static void ForEachPreviewed(int baseX, int baseY, int radius, System.Action<int> act)
        {
            for (int y = Math.Max(0, baseY - radius); y <= Math.Min(Grid.HeightInCells - 1, baseY + radius); y++)
                for (int x = Math.Max(0, baseX - radius); x <= Math.Min(Grid.WidthInCells - 1, baseX + radius); x++)
                {
                    int cell = Grid.XYToCell(x, y);
                    if (RealFog.ContainsKey(cell)) act(cell);
                }
        }
    }

    [HarmonyPatch(typeof(Grid), nameof(Grid.Reveal))]
    private static class RecordDiscovery
    {
        private static void Prefix(int cell, out bool __state)
        {
            byte real = 0;
            __state = RealFog.Count != 0 && ReferenceEquals(grid, Grid.Visible) && RealFog.TryGetValue(cell, out real);
            if (__state) Grid.Visible[cell] = real;
        }

        private static void Postfix(int cell, bool __state)
        {
            if (!__state) return;
            RealFog[cell] = Grid.Visible[cell];
            Grid.Visible[cell] = byte.MaxValue;
        }
    }

    [HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.GetRevealLevel))]
    private static class ShowPlanetIcon
    {
        private static void Postfix(ClusterGridEntity entity, ref ClusterRevealLevel __result)
        {
            if (entity is AsteroidGridEntity && IsPreviewed(entity.Location))
                __result = ClusterRevealLevel.Visible;
        }
    }

    [HarmonyPatch(typeof(SaveLoader), "PrepSaveFile")]
    private static class KeepPreviewOutOfSaves
    {
        private static void Postfix(object __result)
        {
            FollowColony();
            if (RealFog.Count == 0) return;
            var real = (byte[])Grid.Visible.Clone();
            foreach (var pair in RealFog) real[pair.Key] = pair.Value;
            if (AccessTools.Field(__result.GetType(), "streamed")?.GetValue(__result) is System.Collections.IDictionary streamed)
                streamed["GridVisible"] = real;
        }
    }
}
