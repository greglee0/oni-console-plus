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
    private readonly bool temperatureOnly;

    internal MapUndo(bool temperatureOnly, bool lostObjects = false) => (this.temperatureOnly, LostObjects) = (temperatureOnly, lostObjects);

    internal bool LostObjects { get; private set; }
    internal bool IsEmpty => cells.Count == 0;

    internal void Remember(int cell)
    {
        if (!cells.ContainsKey(cell)) cells.Add(cell, new Snapshot(cell));
    }

    internal void NoteLostObject() => LostObjects = true;

    internal int Restore()
    {
        int restored = 0;
        foreach (var pair in cells)
        {
            int cell = pair.Key;
            var old = pair.Value;
            // Something may have been built here since; a tile's own cell belongs to the building.
            if (!Grid.IsValidBuildingCell(cell) || MapActions.IsFoundation(cell)) continue;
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
