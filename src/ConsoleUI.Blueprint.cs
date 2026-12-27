using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Area = MapActions.CleanupArea;

public sealed partial class ConsoleUI
{
    private MapBlueprint blueprint;
    private int blueprintSlot = 1, blueprintAnchor = Grid.InvalidCell;
    private bool pasteBlueprint, planBlueprint, stampPending;
    private Area? blueprintArea;

    private bool StartBlueprint()
    {
        planBlueprint = false;
        blueprintArea = null;
        if (!StartMapPick(MapPick.Blueprint, Get("bp.drag"))) return false;
        cleanOutline = placementBar.gameObject.AddComponent<CleanupOutline>();
        cleanOutline.Initialize(TrackBlueprint, () =>
        {
            if (blueprintAnchor == Grid.InvalidCell) return;
            blueprintAnchor = Grid.InvalidCell;
            SelectBlueprintArea(null);
        });
        SelectSlot(blueprintSlot);
        return true;
    }

    private void SelectSlot(int slot)
    {
        blueprintSlot = slot;
        blueprint = null;
        blueprintArea = null;
        pasteBlueprint = planBlueprint = false;
        try { blueprint = MapBlueprint.Load(slot); }
        catch (Exception error) { ErrorGuard.Log("load blueprint", error); MapStatus(Get("bp.failed")); RebuildMapToolSettings(); return; }
        SetBlueprintMode(false, false);
    }

    private void SetBlueprintMode(bool paste, bool plans)
    {
        pasteBlueprint = paste;
        planBlueprint = plans;
        blueprintAnchor = Grid.InvalidCell;
        blueprintArea = null;
        MapStatus(Get(paste ? "bp.pick" : "bp.drag"));
        RebuildMapToolSettings();
    }

    private void BuildBlueprint(Transform parent)
    {
        var slots = UiControls.TextFlow(parent, "BlueprintSlots");
        for (int i = 1; i <= 3; i++)
        {
            int slot = i;
            UiControls.TextOption(slots, Get("bp.slot", slot), () => SelectSlot(slot), slot == blueprintSlot);
        }
        UiControls.Caption(parent, blueprint == null ? Get("bp.empty") :
            Get("bp.summary", blueprint.Width, blueprint.Height, blueprint.Buildings.Count));
        var modes = UiControls.TextFlow(parent, "BlueprintModes");
        UiControls.TextOption(modes, Get("bp.copy"), () => SetBlueprintMode(false, false), !pasteBlueprint);
        if (blueprint != null)
        {
            UiControls.TextOption(modes, Get("bp.instant"), () => SetBlueprintMode(true, false), pasteBlueprint && !planBlueprint);
            UiControls.TextOption(modes, Get("bp.plans"), () => SetBlueprintMode(true, true), pasteBlueprint && planBlueprint);
        }
        var warning = UiControls.Caption(parent, Get(!pasteBlueprint ? "bp.copyHint" : planBlueprint ? "bp.planWarning" : "bp.overwrite"));
        warning.textWrappingMode = TextWrappingModes.Normal;
        UiKit.Grow(warning.gameObject, 80f);
        warning.color = UiTheme.Accent;
        var confirm = UiKit.Button(parent, Get(!pasteBlueprint ? "bp.save" : planBlueprint ? "bp.order" : "bp.stamp"), ConfirmBlueprint);
        UiKit.Enable(confirm.GetComponent<Button>(), blueprintArea.HasValue && !stampPending);
    }

    private Area? Destination(int cell)
    {
        if (blueprint == null || !VisibleMapCell(cell)) return null;
        var p = Grid.CellToXY(cell);
        int right = p.x + blueprint.Width - 1, top = p.y + blueprint.Height - 1;
        if (right >= Grid.WidthInCells || top >= Grid.HeightInCells) return null;
        int last = Grid.XYToCell(right, top);
        return VisibleMapCell(last) ? new Area(cell, last) : null;
    }

    private void TrackBlueprint()
    {
        if (!EnsureMapPickWorld() || mapPick != MapPick.Blueprint) return;
        Area? area = blueprintArea;
        if (!area.HasValue && TryGetMapPickCell(out int cell, tracking: true) && VisibleMapCell(cell))
        {
            if (pasteBlueprint) area = Destination(cell);
            else if (blueprintAnchor != Grid.InvalidCell) area = new Area(blueprintAnchor, cell);
        }
        cleanOutline.Draw(area);
    }

    private void PickBlueprint(int cell)
    {
        if (stampPending) { MapStatus(Get("bp.busy")); return; }
        blueprintArea = null;
        if (!pasteBlueprint)
        {
            blueprintAnchor = cell;
            RebuildMapToolSettings();
        }
        else SelectBlueprintArea(Destination(cell));
    }

    private bool ReleaseBlueprint()
    {
        if (blueprintAnchor == Grid.InvalidCell) return false;
        int start = blueprintAnchor;
        blueprintAnchor = Grid.InvalidCell;
        if (EnsureMapPickWorld()) SelectBlueprintArea(TryGetMapPickCell(out int end) && VisibleMapCell(end) ? new Area(start, end) : null);
        return true;
    }

    private void SelectBlueprintArea(Area? area)
    {
        blueprintArea = area.HasValue && MapBlueprint.Visible(area.Value) ? area : null;
        MapStatus(blueprintArea.HasValue ? Get("bp.selected", area.Value.Width, area.Value.Height) : Get("bp.bounds"));
        RebuildMapToolSettings();
    }

    private void ConfirmBlueprint()
    {
        if (stampPending || mapPick != MapPick.Blueprint || !EnsureMapPickWorld() || !blueprintArea.HasValue) return;
        var area = blueprintArea.Value;
        try
        {
            if (!pasteBlueprint)
            {
                if (!MapBlueprint.Visible(area)) { MapStatus(Get("bp.bounds")); return; }
                var captured = MapBlueprint.Capture(area);
                captured.Save(blueprintSlot);
                blueprint = captured;
                SetBlueprintMode(true, false);
                MapStatus(Get("bp.saved", blueprintSlot));
                return;
            }
            string problem = blueprint.Problem(area, planBlueprint);
            if (problem != null) { MapStatus(Get(problem)); return; }
            int root = Grid.XYToCell(area.MinX, area.MinY);
            blueprintArea = null;
            mapUndo = null;
            if (planBlueprint)
            {
                MapStatus(Get("bp.ordered", blueprint.Plan(root), blueprint.Buildings.Count));
                RebuildMapToolSettings();
                return;
            }
            var sourceGame = Game.Instance;
            var window = placementBar;
            stampPending = true;
            MapStatus(Get("bp.busy"));
            RebuildMapToolSettings();
            blueprint.Stamp(root, () =>
            {
                if (sourceGame == null || sourceGame != Game.Instance) return;
                stampPending = false;
                if (mapPick != MapPick.Blueprint) return;
                if (window == placementBar) MapStatus(Get("bp.done"));
                RebuildMapToolSettings();
            });
        }
        catch (Exception error)
        {
            stampPending = false;
            ErrorGuard.Log("map blueprint", error);
            MapStatus(Get("bp.failed"));
        }
    }
}
