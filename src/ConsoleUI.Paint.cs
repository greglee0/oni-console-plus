using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MapActions;

public sealed partial class ConsoleUI
{
    private enum PaintMode { Terrain, Wall, EraseWall, Hide, Unhide, Geyser }
    private PaintMode paintMode;
    private Element paintMaterial, wallMaterial;
    private KPrefabID geyser;
    private string paintRadius = "0", paintMass = "1000";
    private float strokeMass, strokeKelvin;
    private Element PaintElement => paintMode == PaintMode.Wall ? wallMaterial : paintMaterial;
    private string PaintHint => paintMode switch
    {
        PaintMode.Hide or PaintMode.Unhide => "paint.fogHint",
        PaintMode.Geyser => "paint.ventHint",
        PaintMode.EraseWall => "paint.eraseHint",
        _ => "paint.drag"
    };

    private void BuildPaint(Transform parent)
    {
        var choices = UiControls.TextFlow(parent, "PaintMode");
        foreach (PaintMode mode in Enum.GetValues(typeof(PaintMode)))
            UiControls.TextOption(choices, Get("paint." + mode), () =>
            {
                EndStroke();
                paintMode = mode;
                mapQuery = "";
                mapPage = 0;
                MapStatus(Get(PaintHint));
                RebuildMapToolSettings();
            }, mode == paintMode);
        if (paintMode == PaintMode.Geyser)
        {
            geyser ??= Geysers().FirstOrDefault();
            UiControls.Caption(parent, geyser == null ? Get("catalog.noItems") : Get("map.selected", VentName(geyser)));
            BuildMapSearch(parent, RebuildMapToolSettings);
            return;
        }
        NumberField(parent, "map.radius", paintRadius, value => paintRadius = value, true);
        if (paintMode != PaintMode.Terrain && paintMode != PaintMode.Wall) return;
        paintMaterial ??= ElementLoader.FindElementByHash(SimHashes.Unobtanium);
        wallMaterial ??= ElementLoader.FindElementByHash(SimHashes.Granite);
        NumberField(parent, "map.mass", paintMass, value => paintMass = value, false);
        NumberField(parent, "map.celsius", targetTemperature, value => targetTemperature = value, false);
        UiControls.Caption(parent, Get("map.selected", ElementName(PaintElement)));
        BuildMapSearch(parent, RebuildMapToolSettings);
    }

    private bool PreparePaint() => paintMode != PaintMode.Wall && paintMode != PaintMode.Terrain ||
        PaintElement != null && TryPositive(paintMass, out strokeMass) && TryTemperature(out strokeKelvin);

    private bool PaintCell(int cell)
    {
        switch (paintMode)
        {
            case PaintMode.Hide:
            case PaintMode.Unhide:
                return FogPreview.Paint(cell, paintMode == PaintMode.Hide, mapUndo);
            case PaintMode.Wall:
            case PaintMode.EraseWall:
                // Constructed drywall belongs to the building layer, not the simulation backdrop.
                bool erase = paintMode == PaintMode.EraseWall;
                if (ProtectedWall(cell)) { mapUndo.SkippedProtected = true; return false; }
                if (Grid.Objects[cell, (int)ObjectLayer.Backwall] != null || (erase && !BackwallManager.HasBackwall(cell))) return false;
                mapUndo.RememberWall(cell);
                if (erase) SimMessages.SetBackwallData(cell, ElementLoader.GetElementIndex(SimHashes.Vacuum), 0f, 0f);
                else SimMessages.SetBackwallData(cell, wallMaterial.idx, Mathf.Min(strokeMass, wallMaterial.maxMass), strokeKelvin);
                return true;
            case PaintMode.Terrain:
                if (Protected(Grid.Element[cell].id)) { mapUndo.SkippedProtected = true; return false; }
                if (IsFoundation(cell) || Grid.Element[cell].id == SimHashes.Void) return false;
                mapUndo.Remember(cell);
                SimMessages.ReplaceElement(cell, paintMaterial.id, CellEventLogger.Instance.SandBoxTool,
                    paintMaterial.IsVacuum ? 0f : Mathf.Min(strokeMass, paintMaterial.maxMass), strokeKelvin, byte.MaxValue, 0);
                return true;
            default: return false;
        }
    }

    // The random worldgen spawner is not a geyser. List only actual configured vents.
    private static IEnumerable<KPrefabID> Geysers() => Assets.Prefabs.Where(p => p != null &&
        p.GetComponent<Geyser>() != null && !p.HasTag(GameTags.DeprecatedContent) && Game.IsCorrectDlcActiveForCurrentSave(p))
        .OrderBy(VentName);

    private static string VentName(KPrefabID vent) => STRINGS.UI.StripLinkFormatting(vent.GetProperName() ?? vent.PrefabTag.Name);

    private void PlaceGeyser(int cell)
    {
        var offsets = geyser?.GetComponent<OccupyArea>()?.OccupiedCellsOffsets;
        var origin = Grid.CellToXY(cell);
        if (offsets == null || offsets.Length == 0 || !offsets.All(Free)) { MapStatus(Get("spawn.blocked")); return; }
        var layer = Grid.SceneLayer.BuildingBack;
        var made = GameUtil.KInstantiate(geyser.gameObject, Grid.CellToPosCBC(cell, layer), layer);
        made.SetActive(true);
        mapUndo = null;
        RefreshUndo();
        MapStatus(Get("terminal.placed", VentName(geyser), 1, 1));

        bool Free(CellOffset offset)
        {
            int x = origin.x + offset.x, y = origin.y + offset.y;
            if (x < 0 || y < 0 || x >= Grid.WidthInCells || y >= Grid.HeightInCells) return false;
            int target = Grid.XYToCell(x, y);
            return VisibleMapCell(target) && !Grid.Solid[target] && !IsFoundation(target) &&
                Grid.Objects[target, (int)ObjectLayer.Building] == null;
        }
    }
}
