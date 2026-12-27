using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static MapActions;

public sealed partial class ConsoleUI
{
    private enum MapPick { None, CleanupSource, CleanupPreview, CleanupDestination, Rescue, Sample, Destroy, Fill, Temperature, Reveal, Paint, Blueprint, Ruler, Border }
    private enum CleanupTarget { Single, Cell, Rectangle }
    private MapPick mapPick;
    private CleanupTarget cleanTarget;
    private int mapPickWorld;
    private int cleanAnchorCell = Grid.InvalidCell;
    private CleanupArea? cleanArea;
    private Pickupable[] cleanSelection;
    private int[] cleanSelectedCells;
    private MinionIdentity rescueTarget;
    private Button mapPickConfirm;
    private CleanupOutline cleanOutline;
    private readonly List<RaycastResult> cleanupRaycasts = new List<RaycastResult>();

    private string CleanupInstruction() => cleanTarget == CleanupTarget.Rectangle ? "map.cleanDragRectangle" :
        cleanTarget == CleanupTarget.Cell ? "map.cleanClickCell" : "map.cleanClickItem";

    private bool StartCleanupSelection()
    {
        if (!StartMapPick(MapPick.CleanupSource, Get(CleanupInstruction()))) return false;
        ConfigureCleanupPicker();
        return true;
    }

    private void ConfigureCleanupPicker()
    {
        cleanAnchorCell = Grid.InvalidCell;
        ClearCleanupPreview(CleanupInstruction());
        if (cleanOutline != null)
        {
            cleanOutline.enabled = false;
            Destroy(cleanOutline);
            cleanOutline = null;
        }
        if (cleanTarget == CleanupTarget.Rectangle)
        {
            cleanOutline = placementBar.gameObject.AddComponent<CleanupOutline>();
            cleanOutline.Initialize(TrackCleanupRectangle, () =>
            {
                if (cleanAnchorCell != Grid.InvalidCell) CancelCleanupRectangleDrag("map.cleanDragRectangle");
            });
        }
        UiKit.Enable(EnsureCleanupConfirm(), false);
    }

    private void StartDuplicantRescue(MinionIdentity minion)
    {
        if (minion == null || minion.gameObject.HasTag(GameTags.Dead) || minion.GetMyWorldId() != ClusterManager.Instance.activeWorldId)
        {
            SetHint(Get("terminal.rescueUnavailable"));
            return;
        }
        if (StartMapPick(MapPick.Rescue, Get("terminal.rescuePick", minion.GetProperName())))
            rescueTarget = minion;
    }

    private bool StartMapPick(MapPick mode, string instruction)
    {
        if (panel == null || placementBar != null || ClusterManager.Instance?.activeWorld == null) return false;
        TakeDefaultTool();
        mapPick = mode;
        mapPickWorld = ClusterManager.Instance.activeWorldId;
        if (mode == MapPick.Rescue) OpenToolWindow("PlacementBar", Get("terminal.rescue"), instruction, null, null);
        else if (mode == MapPick.Ruler || mode == MapPick.Border) OpenPlanner(mode, instruction);
        else OpenMapToolPopup(mode, instruction);
        ShowBrushPreview();
        if (launcher != null) launcher.gameObject.SetActive(false);
        return true;
    }

    private void ResetMapPick()
    {
        ClosePlanner();
        EndBrush();
        blueprint = null;
        blueprintAnchor = Grid.InvalidCell;
        pasteBlueprint = false;
        mapPick = MapPick.None;
        cleanSelection = null;
        cleanSelectedCells = null;
        cleanArea = null;
        cleanAnchorCell = Grid.InvalidCell;
        cleanOutline = null;
        rescueTarget = null;
        mapPickConfirm = null;
        mapToolSettings = mapToolFooter = null;
    }

    private bool TryGetMapPickCell(out int cell, bool tracking = false)
    {
        cell = Grid.InvalidCell;
        var point = KInputManager.GetMousePos();
        if (Camera.main == null || CameraController.Instance == null || CameraController.Instance.DisableUserCameraControl ||
            FullscreenMenuOpen ||
            !Camera.main.pixelRect.Contains(point) || PointerOverWindow(point)) return false;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (!tracking && events != null)
        {
            if (cleanOutline != null)
            {
                // The game's hover state can describe the previous frame when mouse-up and movement coincide.
                events.RaycastAll(new PointerEventData(events) { position = point }, cleanupRaycasts);
                bool overUi = cleanupRaycasts.Any(hit => hit.module is GraphicRaycaster);
                cleanupRaycasts.Clear();
                if (overUi) return false;
            }
            else if (events.IsPointerOverGameObject()) return false;
        }
        cell = Grid.PosToCell(PlayerController.GetCursorPos(point));
        return true;
    }

    private bool HandleMapPickClick()
    {
        if (Time.unscaledTime < toolReadyAt) return true;
        if (mapPick == MapPick.Reveal || mapPick == MapPick.Border || !TryGetMapPickCell(out int cell)) return false;
        Pickupable hit = null;
        try
        {
            if ((mapPick == MapPick.CleanupSource || mapPick == MapPick.CleanupPreview) &&
                cleanTarget == CleanupTarget.Single && SelectTool.Instance != null && VisibleMapCell(cell))
            {
                var hits = new List<KSelectable>();
                SelectTool.Instance.GetSelectablesUnderCursor(hits);
                hit = hits.Select(selectable => selectable != null ? selectable.GetComponent<Pickupable>() : null)
                    .FirstOrDefault(IsFloorDebris);
            }
            ApplyMapPick(cell, hit);
        }
        catch (System.Exception error)
        {
            ErrorGuard.Log("ONI Console+ map selection", error);
            if (placementLabel != null) placementLabel.text = Get("map.failed");
        }
        return true;
    }

    internal bool HandleMapRectangleRelease()
    {
        if (mapPick == MapPick.Blueprint) return ReleaseBlueprint();
        if (cleanAnchorCell == Grid.InvalidCell) return false;
        try
        {
            if (TryGetMapPickCell(out int cell)) EndCleanupRectangle(cell);
            else CancelCleanupRectangleDrag("map.cleanDragRectangle");
        }
        catch (System.Exception error)
        {
            ErrorGuard.Log("ONI Console+ rectangle cleanup selection", error);
            CancelCleanupRectangleDrag("map.failed");
        }
        return true;
    }

    private static bool VisibleMapCell(int cell) => Valid(cell) && Grid.IsVisible(cell);

    private bool EnsureMapPickWorld()
    {
        if (mapPick == MapPick.None) return false;
        if (ClusterManager.Instance?.activeWorld == null || ClusterManager.Instance.activeWorldId != mapPickWorld)
        {
            StopPlacement(true);
            SetHint(Get("map.invalidCell"));
            return false;
        }
        return true;
    }

    private void ApplyMapPick(int cell, Pickupable hit)
    {
        if (!EnsureMapPickWorld()) return;
        if (mapPick == MapPick.Ruler) { PickRuler(cell); return; }
        var valid = IsBrush(mapPick) ? Valid(cell) : VisibleMapCell(cell);
        if (!valid && mapPick == MapPick.Blueprint) { SelectBlueprintArea(null); return; }
        if (!valid) { placementLabel.text = Get("map.invalidCell"); return; }
        switch (mapPick)
        {
            case MapPick.Fill:
                ApplyFill(cell);
                break;
            case MapPick.Blueprint:
                PickBlueprint(cell);
                break;
            case MapPick.Paint when paintMode == PaintMode.Geyser:
                PlaceGeyser(cell);
                break;
            case MapPick.Paint:
            case MapPick.Temperature:
            case MapPick.Destroy:
                BeginStroke(cell);
                break;
            case MapPick.CleanupSource:
            case MapPick.CleanupPreview:
                if (cleanTarget == CleanupTarget.Rectangle) BeginCleanupRectangle(cell);
                else SelectCleanupSource(cell, hit);
                break;
            case MapPick.CleanupDestination:
                if (cleanupMode == CleanMode.Move && (Grid.Solid[cell] || cleanArea?.Contains(cell) == true))
                { placementLabel.text = Get(CleanupDestinationInstruction()); return; }
                var storage = cleanupMode == CleanMode.Store ? FindContainer(cell) : null;
                if (cleanupMode == CleanMode.Store && storage == null)
                { placementLabel.text = Get("map.pickContainer"); return; }
                ApplyCleanupSelection(cell, storage);
                break;
            case MapPick.Sample:
                Sample(cell);
                break;
            case MapPick.Rescue:
                if (rescueTarget == null || rescueTarget.GetMyWorldId() != mapPickWorld || rescueTarget.gameObject.HasTag(GameTags.Dead))
                {
                    StopPlacement(true);
                    SetHint(Get("terminal.rescueUnavailable"));
                    return;
                }
                if (!TryRelocateDuplicant(rescueTarget, cell)) { placementLabel.text = Get("terminal.rescueBlocked"); return; }
                string name = rescueTarget.GetProperName();
                StopPlacement(true);
                SetHint(Get("terminal.rescueDone", name, Grid.CellToXY(cell)));
                break;
        }
    }

    private void SelectCleanupSource(int cell, Pickupable hit)
    {
        bool wholeCell = cleanTarget == CleanupTarget.Cell;
        if (!wholeCell && IsFloorDebris(hit)) cell = Grid.PosToCell(hit.transform.GetPosition());
        // Keep object references, not a material filter; no new stacks are added at confirmation time.
        var items = !VisibleMapCell(cell) ? System.Array.Empty<Pickupable>() : wholeCell
            ? CleanupDebris(cell)
            : IsFloorDebris(hit) ? new[] { hit } : System.Array.Empty<Pickupable>();
        if (items.Length == 0)
        {
            ClearCleanupPreview(wholeCell ? "map.cleanEmptyCell" : "map.cleanMiss");
            return;
        }
        string summary = wholeCell ? Get("map.cleanCellSummary", Grid.CellToXY(cell), items.Length) : items[0].GetProperName();
        ShowCleanupPreview(new CleanupArea(cell, cell), items, Get("map.cleanPreview", summary));
    }

    private void BeginCleanupRectangle(int cell)
    {
        if ((mapPick != MapPick.CleanupSource && mapPick != MapPick.CleanupPreview) || cleanTarget != CleanupTarget.Rectangle ||
            !EnsureMapPickWorld() || !VisibleMapCell(cell)) return;
        ClearCleanupPreview("map.cleanReleaseRectangle");
        cleanAnchorCell = cell;
        UpdateCleanupRectangleDrag(cell);
    }

    private bool UpdateCleanupRectangleDrag(int cell)
    {
        if (cleanAnchorCell == Grid.InvalidCell || !VisibleMapCell(cell)) return false;
        cleanArea = new CleanupArea(cleanAnchorCell, cell);
        cleanOutline?.Draw(cleanArea);
        return true;
    }

    private void TrackCleanupRectangle()
    {
        if (!EnsureMapPickWorld()) return;
        if (cleanAnchorCell != Grid.InvalidCell && TryGetMapPickCell(out int cell, tracking: true) && UpdateCleanupRectangleDrag(cell)) return;
        cleanOutline?.Draw(cleanArea);
    }

    private void EndCleanupRectangle(int cell)
    {
        if (cleanAnchorCell == Grid.InvalidCell || !EnsureMapPickWorld()) return;
        if (!VisibleMapCell(cleanAnchorCell) || !VisibleMapCell(cell))
        {
            CancelCleanupRectangleDrag("map.cleanInvalidRectangle");
            return;
        }
        var area = new CleanupArea(cleanAnchorCell, cell);
        cleanAnchorCell = Grid.InvalidCell;
        var items = CleanupAreaDebris(area);
        if (items.Length == 0)
        {
            ClearCleanupPreview("map.cleanEmptyRectangle");
            cleanArea = area;
            cleanOutline?.Draw(area);
            return;
        }
        ShowCleanupPreview(area, items, Get("map.cleanRectanglePreview", items.Length, area.Width, area.Height));
    }

    private void CancelCleanupRectangleDrag(string key)
    {
        cleanAnchorCell = Grid.InvalidCell;
        if (mapPick != MapPick.None) ClearCleanupPreview(key);
    }

    private void ClearCleanupPreview(string key)
    {
        mapPick = MapPick.CleanupSource;
        cleanSelection = null;
        cleanSelectedCells = null;
        cleanArea = null;
        cleanOutline?.Draw(null);
        if (mapPickConfirm != null) UiKit.Enable(mapPickConfirm, false);
        if (placementLabel != null) placementLabel.text = Get(key);
    }

    private void ShowCleanupPreview(CleanupArea area, Pickupable[] items, string instruction)
    {
        cleanArea = area;
        cleanSelection = items;
        cleanSelectedCells = items.Select(item => Grid.PosToCell(item.transform.GetPosition())).ToArray();
        mapPick = MapPick.CleanupPreview;
        placementLabel.text = instruction;
        cleanOutline?.Draw(area);
        UiKit.Enable(EnsureCleanupConfirm(), true);
    }

    private Button EnsureCleanupConfirm()
    {
        string caption = Get(cleanupMode == CleanMode.Delete ? "map.cleanConfirm" : "map.pickDestination");
        if (mapPickConfirm == null)
        {
            var confirm = UiKit.Button(mapToolFooter, caption, ConfirmCleanupSource);
            confirm.name = "ConfirmCleanupSource";
            mapPickConfirm = confirm.GetComponent<Button>();
        }
        else UiKit.LabelOf(mapPickConfirm.gameObject).text = caption;
        return mapPickConfirm;
    }

    private string CleanupDestinationInstruction() => cleanupMode == CleanMode.Store ? "map.pickContainer" :
        cleanTarget == CleanupTarget.Rectangle ? "map.cleanRectangleDestination" : "map.cleanEmptyDestination";

    private void ConfirmCleanupSource()
    {
        if (mapPick != MapPick.CleanupPreview || !EnsureMapPickWorld()) return;
        if (cleanupMode == CleanMode.Delete) { ApplyCleanupSelection(-1, null); return; }
        mapPick = MapPick.CleanupDestination;
        UiKit.Enable(mapPickConfirm, false);
        placementLabel.text = Get(CleanupDestinationInstruction());
    }

    private void ApplyCleanupSelection(int destinationCell, Storage container)
    {
        if (!EnsureMapPickWorld() || cleanSelection == null || cleanSelectedCells == null) return;
        var stillThere = cleanSelection.Where((item, index) => IsFloorDebris(item) && VisibleMapCell(cleanSelectedCells[index]) &&
            Grid.PosToCell(item.transform.GetPosition()) == cleanSelectedCells[index]).ToArray();
        int count = Clean(stillThere, cleanupMode, destinationCell, container);
        if (count == 0 && cleanupMode == CleanMode.Store && stillThere.Length > 0)
        { placementLabel.text = Get("map.cleanStoreRejected"); return; }
        StopPlacement(true);
        SetHint(Get(count == 0 ? "map.cleanGone" : "map.affected", count));
    }

    private static bool TryRelocateDuplicant(MinionIdentity minion, int cell)
    {
        if (!VisibleMapCell(cell)) return false;
        int above = Grid.CellAbove(cell);
        if (!VisibleMapCell(above) || Grid.Solid[cell] || Grid.Solid[above] ||
            Grid.Element[cell].IsLiquid || Grid.Element[above].IsLiquid ||
            minion.gameObject.HasTag(GameTags.Stored) || !minion.TryGetComponent<Navigator>(out var nav) ||
            nav.NavGrid?.NavTable?.IsValid(cell, NavType.Floor) != true) return false;
        // As in the game's debug teleport, break the old move before updating the transform.
        if (nav.IsMoving()) nav.Stop(play_idle: false);
        minion.transform.SetPosition(Grid.CellToPosCBC(cell, Grid.SceneLayer.Move));
        nav.SetCurrentNavType(NavType.Floor);
        return true;
    }
}
