using System;
using UnityEngine;
using UnityEngine.UI;
using Area = MapActions.CleanupArea;

public sealed partial class ConsoleUI
{
    private PlanningGrid planningGrid;
    private bool pinGrid;
    private int gridSpacing = 5, rulerStart = Grid.InvalidCell, rulerEnd = Grid.InvalidCell;
    private int lastMeasured = Grid.InvalidCell;
    private BorderPlan.Edge borderEdge;
    private int thickness = 3;
    private BorderPlan borderPlan;
    private Button applyBorder;
    private Vector3 previousPosition;
    private float previousSize;
    private Game overviewGame;

    private void PlanningButtons(Transform parent)
    {
        var row = UiKit.Row(parent, 40f, 6f).transform;
        UiKit.Button(row, Get("plan.ruler"), () => StartMapPick(MapPick.Ruler, Get("plan.measure")));
        UiKit.Button(row, Get("plan.border"), () => StartMapPick(MapPick.Border, Get("plan.previewHint")));
    }

    private void OpenPlanner(MapPick mode, string instruction)
    {
        OpenToolWindow("MapPlanner", Get(mode == MapPick.Border ? "plan.border" : "plan.ruler"), instruction, null, parent =>
        {
            var view = UiKit.Row(parent, 36f, 5f).transform;
            UiKit.Button(view, Get("plan.overview"), Overview);
            UiKit.Button(view, Get("plan.restore"), RestoreView);
            if (mode == MapPick.Border) BuildBorder(parent);
            else BuildRuler(parent);
        });
        if (mode == MapPick.Border) AddUndoButton();
        else
        {
            cleanOutline = placementBar.gameObject.AddComponent<CleanupOutline>();
            cleanOutline.Initialize(TrackRuler, ClearRuler);
        }
    }

    private void BuildRuler(Transform parent)
    {
        var world = ClusterManager.Instance.activeWorld;
        UiControls.Caption(parent, Get("plan.axes", world.Width, world.Height));
        var interval = UiControls.TextFlow(parent, "GridInterval");
        var choices = new[] { 1, 5, 10, 20, 50 };
        var labels = new TMPro.TextMeshProUGUI[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            int value = choices[i];
            labels[i] = UiControls.TextOption(interval, value.ToString(), () =>
            {
                gridSpacing = value;
                for (int j = 0; j < choices.Length; j++) UiControls.SetTextOptionSelected(labels[j], choices[j] == gridSpacing);
            }, value == gridSpacing);
        }
        SwitchRow.Create(parent, Get("plan.pin"), () => pinGrid, () => pinGrid = !pinGrid);
        SwitchRow.Create(parent, Get("plan.smooth"), () => Preferences.Current.SmoothTerrain, () =>
        {
            if (!Preferences.TryChange(() => Preferences.Current.SmoothTerrain, value => Preferences.Current.SmoothTerrain = value,
                !Preferences.Current.SmoothTerrain)) MapStatus(Get("prefs.failed"));
        });
        UiKit.Button(parent, Get("plan.clear"), ClearRuler);
    }

    private void PickRuler(int cell)
    {
        if (!MapActions.Valid(cell)) return;
        lastMeasured = Grid.InvalidCell;
        if (rulerStart == Grid.InvalidCell || rulerEnd != Grid.InvalidCell)
        {
            rulerStart = cell;
            rulerEnd = Grid.InvalidCell;
        }
        else rulerEnd = cell;
        TrackRuler();
    }

    private void ClearRuler()
    {
        rulerStart = rulerEnd = Grid.InvalidCell;
        cleanOutline?.Draw(null);
        MapStatus(Get("plan.measure"));
    }

    private void TrackRuler()
    {
        if (mapPick != MapPick.Ruler || !EnsureMapPickWorld() || rulerStart == Grid.InvalidCell) return;
        int end = rulerEnd;
        if (end == Grid.InvalidCell && (!TryGetMapPickCell(out end, tracking: true) || !MapActions.Valid(end))) return;
        var area = new Area(rulerStart, end);
        cleanOutline.Draw(area);
        if (lastMeasured == end) return;
        lastMeasured = end;
        var pos = Grid.CellToXY(rulerStart) - ClusterManager.Instance.activeWorld.WorldOffset;
        MapStatus(Get("plan.measured", pos.x, pos.y, area.Width, area.Height, area.Width * area.Height));
    }

    private void BuildBorder(Transform parent)
    {
        var choices = UiControls.TextFlow(parent, "BorderEdges");
        var edges = (BorderPlan.Edge[])Enum.GetValues(typeof(BorderPlan.Edge));
        var labels = new TMPro.TextMeshProUGUI[edges.Length];
        foreach (var edge in edges)
            labels[(int)edge] = UiControls.TextOption(choices, Get("plan." + edge), () =>
            {
                borderEdge = edge;
                foreach (var e in edges) UiControls.SetTextOptionSelected(labels[(int)e], edge == e);
                InvalidateBorder();
            }, edge == borderEdge);
        var row = UiKit.Row(parent, 34f, 5f).transform;
        var depth = UiControls.Caption(row, Get("plan.depth", thickness));
        void Change(int delta)
        {
            thickness = Mathf.Clamp(thickness + delta, 1, 6);
            depth.text = Get("plan.depth", thickness);
            InvalidateBorder();
        }
        UiKit.Fixed(UiKit.Button(row, "−", () => Change(-1)), 44f, 32f);
        UiKit.Fixed(UiKit.Button(row, "+", () => Change(1)), 44f, 32f);
        SettingsPages.Note(parent, Get(Preferences.Current.AllowNeutroniumDestruction ? "plan.trim" : "plan.fillOnly"));
        SettingsPages.Note(parent, Get("plan.caution")).color = UiTheme.Accent;
        UiKit.Grow(UiKit.Button(parent, Get("plan.preview"), PreviewBorder), 36f);
        var confirm = UiKit.Button(parent, Get("plan.apply"), ApplyBorder);
        UiKit.Grow(confirm, 36f);
        applyBorder = confirm.GetComponent<Button>();
        UiKit.Enable(applyBorder, false);
    }

    private void InvalidateBorder()
    {
        borderPlan = null;
        UiKit.Enable(applyBorder, false);
        MapStatus(Get("plan.previewHint"));
    }

    private void PreviewBorder()
    {
        if (!EnsureMapPickWorld()) return;
        borderPlan = BorderPlan.Preview(borderEdge, thickness);
        UiKit.Enable(applyBorder, !borderPlan.TooLarge && borderPlan.Changes.Count > 0 && !stampPending);
        MapStatus(stampPending ? Get("bp.busy") : borderPlan.TooLarge ? Get("map.failed") :
            Get("plan.counts", borderPlan.Added, borderPlan.Removed, borderPlan.Skipped));
    }

    private void ApplyBorder()
    {
        if (!EnsureMapPickWorld() || borderPlan == null || stampPending) return;
        var fresh = BorderPlan.Preview(borderEdge, thickness);
        if (!borderPlan.Matches(fresh)) { InvalidateBorder(); MapStatus(Get("plan.changed")); return; }
        InvalidateBorder();
        mapUndo = new MapUndo(false);
        try { fresh.Apply(mapUndo); MapStatus(Get("map.affected", fresh.Changes.Count)); }
        catch (Exception error) { ErrorGuard.Log("border leveling", error); MapStatus(Get("map.failed")); }
        RefreshUndo();
    }

    private void Overview()
    {
        var camera = Camera.main;
        var control = CameraController.Instance;
        if (!EnsureMapPickWorld() || camera == null || control == null || control.DisableUserCameraControl) return;
        if (previousSize == 0f)
        {
            previousSize = control.OrthographicSize;
            previousPosition = control.transform.GetPosition();
            overviewGame = Game.Instance;
        }
        var world = ClusterManager.Instance.activeWorld;
        var origin = world.WorldOffset;
        var center = new Vector3(origin.x + world.Width * .5f, origin.y + world.Height * .5f, 0f) * Grid.CellSizeInMeters;
        float size = PlanningGrid.FitSize(world.Width, world.Height, camera.aspect) * Grid.CellSizeInMeters;
        control.SnapTo(center, size);
    }

    private void RestoreView()
    {
        if (previousSize > 0f && overviewGame != null && overviewGame == Game.Instance && CameraController.Instance != null &&
            ClusterManager.Instance?.activeWorldId == mapPickWorld) CameraController.Instance.SnapTo(previousPosition, previousSize);
        previousSize = 0f;
        overviewGame = null;
    }

    private void UpdatePlanner()
    {
        bool open = mapPick == MapPick.Ruler || mapPick == MapPick.Border;
        if (open && !EnsureMapPickWorld()) return;
        if (!open && !pinGrid) { DiscardGrid(); return; }
        var world = ClusterManager.Instance?.activeWorld;
        if (world == null || FullscreenMenuOpen || Camera.main == null || CameraController.Instance == null ||
            CameraController.Instance.DisableUserCameraControl) { DiscardGrid(); return; }
        if (planningGrid == null) planningGrid = PlanningGrid.Create(Overlay);
        if (!TryGetMapPickCell(out int cell, tracking: true) || !MapActions.Valid(cell)) cell = Grid.InvalidCell;
        planningGrid.UpdateView(world, gridSpacing, cell, borderPlan);
    }

    private void DiscardGrid()
    {
        if (planningGrid != null) UiKit.Discard(planningGrid.gameObject);
        planningGrid = null;
    }

    private void ClosePlanner()
    {
        RestoreView();
        borderPlan = null;
        applyBorder = null;
        rulerStart = rulerEnd = Grid.InvalidCell;
        if (!pinGrid) DiscardGrid();
    }
}
