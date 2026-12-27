using System.Collections.Generic;

// What one brush stroke changed in the simulation grid, so it can be taken back once.
// Buildings, critters and items are destroyed outright by the game and cannot be recorded.
internal sealed class MapUndo
{
    private readonly struct Snapshot
    {
        internal readonly ushort Element;
        internal readonly byte Disease;
        internal readonly int DiseaseCount;
        internal readonly float Mass, Temperature;

        internal Snapshot(int cell)
        {
            Element = Grid.ElementIdx[cell];
            Disease = Grid.DiseaseIdx[cell];
            DiseaseCount = Grid.DiseaseCount[cell];
            Mass = Grid.Mass[cell];
            Temperature = Grid.Temperature[cell];
        }
    }

    private readonly Dictionary<int, Snapshot> cells = new();
    private readonly Dictionary<int, FogPreview.State> fog = new();
    private readonly Dictionary<int, (ushort element, float mass, float temperature)> walls = new();
    private readonly bool temperatureOnly;

    internal MapUndo(bool temperatureOnly, bool lostObjects = false) => (this.temperatureOnly, LostObjects) = (temperatureOnly, lostObjects);

    internal bool LostObjects { get; private set; }
    internal bool SkippedProtected { get; set; }
    internal bool IsEmpty => cells.Count == 0 && fog.Count == 0 && walls.Count == 0;

    internal void RememberFog(int cell, FogPreview.State state) => fog[cell] = state;

    internal void RememberWall(int cell)
    {
        var old = BackwallManager.At(cell);
        walls[cell] = BackwallManager.HasBackwall(cell) ? (old.Element.idx, old.Mass, old.Temperature) :
            (ElementLoader.GetElementIndex(SimHashes.Vacuum), 0f, 0f);
    }

    internal void Remember(int cell)
    {
        if (!cells.ContainsKey(cell)) cells.Add(cell, new Snapshot(cell));
    }

    internal void NoteLostObject() => LostObjects = true;

    internal int Restore()
    {
        // Keep the stroke intact if the player re-enabled protection after painting.
        if (!temperatureOnly && !Preferences.Current.AllowNeutroniumDestruction)
        {
            foreach (int cell in cells.Keys)
                if (MapActions.Valid(cell) && MapActions.Protected(Grid.Element[cell].id)) return -1;
            foreach (int cell in walls.Keys)
                if (MapActions.Valid(cell) && MapActions.ProtectedWall(cell)) return -1;
        }
        int restored = 0;
        foreach (var pair in fog)
        {
            if (!MapActions.Valid(pair.Key)) continue;
            pair.Value.Restore(pair.Key);
            restored++;
        }
        fog.Clear();
        foreach (var pair in walls)
        {
            if (!MapActions.Valid(pair.Key) || Grid.Objects[pair.Key, (int)ObjectLayer.Backwall] != null) continue;
            var wall = pair.Value;
            SimMessages.SetBackwallData(pair.Key, wall.element, wall.mass, wall.temperature);
            restored++;
        }
        walls.Clear();
        foreach (var pair in cells)
        {
            int cell = pair.Key;
            var old = pair.Value;
            // Something may have been built here since; a tile's own cell belongs to the building.
            if (!MapActions.Valid(cell) || MapActions.IsFoundation(cell)) continue;
            if (temperatureOnly)
            {
                // Gas and liquid may have moved on. Reheat the same material, never recreate its mass.
                if (Grid.ElementIdx[cell] != old.Element || !MapActions.SetTemperature(cell, old.Temperature)) continue;
            }
            else
            {
                SimMessages.ReplaceElement(cell, ElementLoader.elements[old.Element].id, CellEventLogger.Instance.SandBoxTool,
                    old.Mass, old.Temperature, old.Disease, old.DiseaseCount);
            }
            restored++;
        }
        cells.Clear();
        return restored;
    }
}
