using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

internal static class MapActions
{
    internal enum CleanMode { Delete, Move, Store }
    [Flags] internal enum Layer { Terrain = 1, Buildings = 2, Utilities = 4, Plants = 8, Critters = 16, Debris = 32, Backwall = 64 }

    internal readonly struct CleanupArea
    {
        internal readonly int MinX, MinY, MaxX, MaxY;
        internal int Width => MaxX - MinX + 1;
        internal int Height => MaxY - MinY + 1;

        internal CleanupArea(int firstCell, int lastCell)
        {
            var a = Grid.CellToXY(firstCell);
            var b = Grid.CellToXY(lastCell);
            MinX = Mathf.Min(a.x, b.x);
            MaxX = Mathf.Max(a.x, b.x);
            MinY = Mathf.Min(a.y, b.y);
            MaxY = Mathf.Max(a.y, b.y);
        }

        internal bool Contains(int cell)
        {
            if (!Grid.IsValidCell(cell)) return false;
            var point = Grid.CellToXY(cell);
            return point.x >= MinX && point.x <= MaxX && point.y >= MinY && point.y <= MaxY;
        }
    }

    // The brush is a disc clipped to the active world, described row by row. The preview and the
    // tools read the same rows, so what is outlined is what is changed.
    internal readonly struct BrushRow
    {
        internal readonly int Y, Left, Right;
        internal BrushRow(int y, int left, int right) => (Y, Left, Right) = (y, left, right);
    }

    internal static IEnumerable<BrushRow> BrushRows(int origin, int radius)
    {
        var world = ClusterManager.Instance?.activeWorld;
        if (world == null || radius < 0 || !Valid(origin)) yield break;
        var center = Grid.CellToXY(origin);
        var low = world.WorldOffset;
        var high = low + world.WorldSize - Vector2I.one;
        int top = (int)Math.Min(high.y, (long)center.y + radius);
        for (int y = (int)Math.Max(low.y, (long)center.y - radius); y <= top; y++)
        {
            long rise = y - center.y;
            long reach = (long)Math.Sqrt((double)radius * radius - (double)rise * rise);
            yield return new BrushRow(y, (int)Math.Max(low.x, center.x - reach), (int)Math.Min(high.x, center.x + reach));
        }
    }

    internal static IEnumerable<int> BrushCells(int origin, int radius)
    {
        foreach (var row in BrushRows(origin, radius))
            for (int x = row.Left; x <= row.Right; x++)
            {
                int cell = Grid.XYToCell(x, row.Y);
                if (Valid(cell)) yield return cell;
            }
    }

    internal static bool Valid(int cell) => Grid.IsValidBuildingCell(cell) && Grid.IsActiveWorld(cell);

    // Check the existing material, not the paint selection. Terrain and backwalls are independent.
    internal static bool Protected(SimHashes existing) => existing == SimHashes.Unobtanium && !Preferences.Current.AllowNeutroniumDestruction;
    internal static bool ProtectedWall(int cell) => BackwallManager.HasBackwall(cell) && Protected(BackwallManager.At(cell).Element.id);

    internal static int Fill(int origin, Element element, float mass, float temperature, int limit, MapUndo undo)
    {
        int world = Grid.WorldIdx[origin];
        SimHashes original = Grid.Element[origin].id;
        if (Protected(original)) { undo.SkippedProtected = true; return 0; }
        var queue = new Queue<int>();
        var seen = new HashSet<int> { origin };
        queue.Enqueue(origin);
        int changed = 0;
        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };
        while (queue.Count > 0 && changed < limit)
        {
            int cell = queue.Dequeue();
            if (Grid.Element[cell].id != original || IsFoundation(cell))
                continue;
            undo.Remember(cell);
            SimMessages.ReplaceElement(cell, element.id, CellEventLogger.Instance.SandBoxTool,
                element.IsVacuum ? 0f : Mathf.Min(mass, element.maxMass), temperature, byte.MaxValue, 0);
            changed++;
            var position = Grid.CellToXY(cell);
            for (int direction = 0; direction < dx.Length; direction++)
            {
                int x = position.x + dx[direction];
                int y = position.y + dy[direction];
                if (x < 0 || y < 0 || x >= Grid.WidthInCells || y >= Grid.HeightInCells)
                    continue;
                int next = Grid.XYToCell(x, y);
                if (Valid(next) && Grid.WorldIdx[next] == world && seen.Add(next))
                    queue.Enqueue(next);
            }
        }
        return changed;
    }

    internal static bool SetTemperature(int cell, float target, MapUndo undo = null)
    {
        var element = Grid.Element[cell];
        var mass = Grid.Mass[cell];
        if (mass <= 0 || element.specificHeatCapacity <= 0 || IsFoundation(cell))
            return false;
        // Change thermal energy only. Leave cell mass, element and germs in place.
        float energy = (target - Grid.Temperature[cell]) * mass * element.specificHeatCapacity;
        if (Mathf.Abs(energy) <= 0.001f)
            return false;
        undo?.Remember(cell);
        SimMessages.ModifyEnergy(cell, energy, target,
            energy > 0f ? SimMessages.EnergySourceID.DebugHeat : SimMessages.EnergySourceID.DebugCool);
        return true;
    }

    internal static bool IsFoundation(int cell) => Grid.Objects[cell, (int)ObjectLayer.FoundationTile] != null ||
        Grid.Objects[cell, (int)ObjectLayer.PlasticTile] != null;

    // The live list uses each object's current position, even before the collision
    // partition catches up with a moved/new stack. Scan once per click or finished drag, not per cell.
    internal static Pickupable[] CleanupDebris(int cell) => Components.Pickupables
        .Where(item => IsFloorDebris(item) && Grid.PosToCell(item.transform.GetPosition()) == cell)
        .Distinct().ToArray();

    internal static Pickupable[] CleanupAreaDebris(CleanupArea area) => Components.Pickupables
        .Where(item =>
        {
            if (!IsFloorDebris(item)) return false;
            int cell = Grid.PosToCell(item.transform.GetPosition());
            return area.Contains(cell) && Valid(cell) && Grid.IsVisible(cell);
        }).Distinct().ToArray();

    internal static bool IsFloorDebris(Pickupable item) => item != null && item.isActiveAndEnabled && item.KPrefabID != null &&
        !item.KPrefabID.HasTag(GameTags.BaseMinion) && !item.KPrefabID.HasTag(GameTags.Creature) &&
        !item.KPrefabID.HasTag(GameTags.Stored) && !item.KPrefabID.HasTag(GameTags.Equipped);

    internal static Storage FindContainer(int cell) => Objects(cell, Buildings.Concat(Utilities))
        .SelectMany(obj => obj.GetComponents<Storage>())
        .FirstOrDefault(storage => storage.allowItemRemoval && storage.storageFilters != null && storage.storageFilters.Count > 0);

    internal static int Clean(IEnumerable<Pickupable> selection, CleanMode mode, int destination, Storage container)
    {
        var items = selection.Where(IsFloorDebris).Distinct().ToArray();
        int count = 0;
        foreach (var item in items)
        {
            if (item == null) continue;
            switch (mode)
            {
                case CleanMode.Delete:
                    Util.KDestroyGameObject(item.gameObject);
                    break;
                case CleanMode.Move:
                    item.transform.SetPosition(Grid.CellToPosCBC(destination, Grid.SceneLayer.Ore));
                    break;
                case CleanMode.Store:
                    if (container == null || item.PrimaryElement == null || item.PrimaryElement.Mass > container.RemainingCapacity() ||
                        !item.KPrefabID.HasAnyTags(container.storageFilters))
                        continue;
                    container.Store(item.gameObject, hide_popups: true, do_disease_transfer: false);
                    break;
            }
            count++;
        }
        return count;
    }

    private static readonly ObjectLayer[] Buildings = { ObjectLayer.Building, ObjectLayer.FoundationTile, ObjectLayer.PlasticTile,
        ObjectLayer.LadderTile, ObjectLayer.AttachableBuilding, ObjectLayer.Gantry };
    private static readonly ObjectLayer[] Utilities = { ObjectLayer.Wire, ObjectLayer.WireTile, ObjectLayer.WireConnectors,
        ObjectLayer.GasConduit, ObjectLayer.GasConduitTile, ObjectLayer.LiquidConduit, ObjectLayer.LiquidConduitTile,
        ObjectLayer.SolidConduit, ObjectLayer.SolidConduitTile, ObjectLayer.LogicWire, ObjectLayer.LogicWireTile,
        ObjectLayer.LogicGate, ObjectLayer.TravelTube, ObjectLayer.TravelTubeTile };

    private static IEnumerable<GameObject> Objects(int cell, IEnumerable<ObjectLayer> layers)
    {
        foreach (var layer in layers)
        {
            var obj = Grid.Objects[cell, (int)layer];
            if (obj != null) yield return obj;
        }
    }

    // Most plants stand on the Building layer, like the furniture around them, and critters are on
    // no grid layer at all. Sort objects by what they are, not by the layer they were found on.
    private static bool IsPlant(GameObject obj) => obj.TryGetComponent<Uprootable>(out _) || obj.HasTag(GameTags.Plant);

    internal static int Destroy(IEnumerable<int> cells, Layer layers, MapUndo undo)
    {
        bool Wants(Layer layer) => (layers & layer) != 0;
        bool terrain = Wants(Layer.Terrain), backwall = Wants(Layer.Backwall), buildings = Wants(Layer.Buildings), plants = Wants(Layer.Plants);
        var gridLayers = new List<ObjectLayer>();
        if (buildings || plants) gridLayers.AddRange(Buildings);
        if (plants) gridLayers.Add(ObjectLayer.Plants);
        var area = new HashSet<int>();
        var objects = new HashSet<GameObject>();
        int changed = 0;
        foreach (int cell in cells)
        {
            area.Add(cell);
            if (terrain && Protected(Grid.Element[cell].id)) undo.SkippedProtected = true;
            else if (terrain && !IsFoundation(cell) && !Grid.Element[cell].IsVacuum && Grid.Element[cell].id != SimHashes.Void)
            {
                undo.Remember(cell);
                SimMessages.ReplaceElement(cell, SimHashes.Vacuum, CellEventLogger.Instance.SandBoxTool, 0f, 0f);
                changed++;
            }
            foreach (var layer in gridLayers)
            {
                var obj = Grid.Objects[cell, (int)layer];
                if (obj != null && (IsPlant(obj) ? plants : buildings)) objects.Add(obj);
            }
            if (Wants(Layer.Utilities)) objects.UnionWith(Objects(cell, Utilities));
            if (!backwall) continue;
            var wall = Grid.Objects[cell, (int)ObjectLayer.Backwall];
            if (wall != null) objects.Add(wall);
            if (ProtectedWall(cell)) undo.SkippedProtected = true;
            else if (BackwallManager.HasBackwall(cell))
            {
                SimMessages.Dig(cell, -1, skipEvent: true, backwall: true);
                undo.NoteLostObject();
                changed++;
            }
        }
        if (Wants(Layer.Debris)) objects.UnionWith(LooseItems(area));
        if (Wants(Layer.Critters)) objects.UnionWith(Critters(area));
        if (plants) objects.UnionWith(InArea(Components.Uprootables, area));

        foreach (var obj in objects)
        {
            if (obj == null || obj.HasTag(GameTags.BaseMinion)) continue;
            Util.KDestroyGameObject(obj);
            undo.NoteLostObject();
            changed++;
        }
        return changed;
    }

    private static IEnumerable<GameObject> LooseItems(HashSet<int> area) =>
        InArea(Components.Pickupables, area).Where(obj => IsFloorDebris(obj.GetComponent<Pickupable>()));

    private static IEnumerable<GameObject> Critters(HashSet<int> area) =>
        InArea(Components.Health, area).Concat(InArea(Components.Brains, area))
            .Where(obj => obj.HasTag(GameTags.Creature) && !obj.HasTag(GameTags.Stored));

    private static IEnumerable<GameObject> InArea<T>(Components.Cmps<T> all, HashSet<int> area) where T : KMonoBehaviour =>
        all.Items.Where(item => item != null && area.Contains(Grid.PosToCell(item.transform.GetPosition()))).Select(item => item.gameObject);
}
