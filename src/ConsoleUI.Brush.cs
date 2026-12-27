using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static MapActions;

// Painting with the map tools: the outline under the pointer, strokes held down across the
// map, and taking the last stroke back.
public sealed partial class ConsoleUI
{
    private BrushPreview brushPreview;
    private MapUndo mapUndo;
    private Button undoButton;
    private readonly HashSet<int> strokeCells = new HashSet<int>();
    private int strokeLast = Grid.InvalidCell;
    private int strokeChanged;

    private static bool IsBrush(MapPick pick) => pick == MapPick.Fill || pick == MapPick.Temperature || pick == MapPick.Destroy || pick == MapPick.Paint;

    private void ShowBrushPreview()
    {
        if (IsBrush(mapPick) || mapPick == MapPick.Sample)
            brushPreview = BrushPreview.Create(placementBar.parent, mapPick == MapPick.Destroy, FollowPointer);
    }

    private void EndBrush()
    {
        if (brushPreview != null) UiKit.Discard(brushPreview.gameObject);
        brushPreview = null;
        undoButton = null;
        EndStroke();
    }

    private void FollowPointer()
    {
        if (!EnsureMapPickWorld()) return;
        if (mapPick == MapPick.Paint && paintMode == PaintMode.Geyser)
        {
            brushPreview.Hide();
            return;
        }
        bool painting = strokeLast != Grid.InvalidCell && Input.GetMouseButton(0);
        if (!painting) EndStroke();
        if (!TryGetMapPickCell(out int cell, tracking: painting) || !Valid(cell)) { brushPreview.Hide(); return; }
        brushPreview.Show(cell, TryBrushRadius(out int radius) ? radius : 0);
        if (painting && cell != strokeLast) PaintTo(cell, radius);
    }

    private bool TryBrushRadius(out int radius)
    {
        radius = 0;
        if (mapPick == MapPick.Paint) return int.TryParse(paintRadius, NumberStyles.None, CultureInfo.InvariantCulture, out radius) && radius >= 0;
        if (mapPick != MapPick.Temperature && mapPick != MapPick.Destroy) return true;
        return int.TryParse(radiusText, NumberStyles.None, CultureInfo.InvariantCulture, out radius) && radius >= 0;
    }

    private void BeginStroke(int cell)
    {
        EndStroke();
        if (!TryBrushRadius(out int radius)) { MapStatus(Get("map.badNumber")); return; }
        if (mapPick == MapPick.Paint && !PreparePaint()) { MapStatus(Get("map.badNumber")); return; }
        if (mapPick == MapPick.Temperature && !TryTemperature(out _)) { MapStatus(Get("map.badNumber")); return; }
        mapUndo = new MapUndo(temperatureOnly: mapPick == MapPick.Temperature);
        strokeLast = cell;
        strokeChanged = 0;
        Paint(BrushCells(cell, radius));
    }

    private void EndStroke()
    {
        strokeLast = Grid.InvalidCell;
        strokeCells.Clear();
    }

    // A fast pointer skips cells between frames. Fill the gap in steps no longer than half the brush.
    private void PaintTo(int cell, int radius)
    {
        var from = Grid.CellToXY(strokeLast);
        var to = Grid.CellToXY(cell);
        strokeLast = cell;
        int distance = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
        int steps = Mathf.CeilToInt(distance / (float)Mathf.Max(1, radius / 2));
        Paint(Enumerable.Range(1, steps).SelectMany(step => BrushCells(Grid.XYToCell(
            Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, step / (float)steps)),
            Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, step / (float)steps))), radius)));
    }

    // Each cell is changed once per stroke, however often the brush passes over it.
    private void Paint(IEnumerable<int> cells)
    {
        var fresh = cells.Where(strokeCells.Add).ToArray();
        if (mapPick == MapPick.Destroy) strokeChanged += MapActions.Destroy(fresh, destroyLayers, mapUndo);
        else if (mapPick == MapPick.Paint) strokeChanged += fresh.Count(PaintCell);
        else if (TryTemperature(out float kelvin)) strokeChanged += fresh.Count(cell => SetTemperature(cell, kelvin, mapUndo));
        ReportStroke(strokeChanged);
    }

    private void ReportStroke(int changed)
    {
        MapStatus(Get("map.affected", changed) + " · " + (mapUndo.SkippedProtected ? Get("map.protected") : mapPick == MapPick.Paint ? Get(PaintHint) :
            Get(mapPick == MapPick.Fill ? "map.armed" : "map.brushArmed", Get("map." + mapPick))));
        RefreshUndo();
    }

    private void AddUndoButton()
    {
        undoButton = UiKit.Button(mapToolFooter, Get("map.undo"), UndoStroke).GetComponent<Button>();
        undoButton.name = "MapToolUndo";
        RefreshUndo();
    }

    private void RefreshUndo()
    {
        if (undoButton != null) UiKit.Enable(undoButton, mapUndo != null && !mapUndo.IsEmpty);
    }

    private void UndoStroke()
    {
        EndStroke();
        if (mapPick == MapPick.Border) InvalidateBorder();
        if (mapUndo == null) return;
        bool partial = mapUndo.LostObjects;
        int restored = mapUndo.Restore();
        if (restored < 0) { MapStatus(Get("map.protected")); return; }
        mapUndo = null;
        MapStatus(Get(partial ? "map.undonePartly" : "map.undone", restored));
        RefreshUndo();
    }
}
