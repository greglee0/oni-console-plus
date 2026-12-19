using System;

// Placing finished buildings with the game's own build tool.
public sealed partial class ConsoleUI
{
    private BuildTool brushTool;
    private bool raisedInstantBuild;

    private void StartBuildingPlacement(SpawnCatalog.Entry item)
    {
        if (panel == null || placementBar != null || item?.Building == null) return;
        if (TakeBrush(item.Building))
            OpenPlacementBar(Get("terminal.buildingBrush", item.Name, GameUtil.GetActionString(Action.RotateBuilding)));
        else
            SetHint(Get("hint.noPreview", item.Name));
    }

    private bool TakeBrush(BuildingDef def)
    {
        var tool = BuildTool.Instance;
        if (tool == null || PlayerController.Instance == null || def.BuildingPreview == null) return false;
        var materials = def.DefaultElements();
        if (materials.Count == 0) materials.Add(SimHashes.Steel.CreateTag());
        // The stock tool finishes a building at once only while this global flag is up. Raise it
        // for the life of the brush, and leave it alone if the player already had it on.
        raisedInstantBuild = !DebugHandler.InstantBuildMode;
        DebugHandler.InstantBuildMode = true;
        brushTool = tool;
        try
        {
            tool.Activate(def, materials, "DEFAULT_FACADE");
            return true;
        }
        catch (Exception error)
        {
            ErrorGuard.Log("building brush " + def.PrefabID, error);
            DropBrush();
            return false;
        }
    }

    private void DropBrush()
    {
        if (brushTool == null) return;
        var tool = brushTool;
        brushTool = null;
        try
        {
            if (PlayerController.Instance != null && PlayerController.Instance.ActiveTool == tool) tool.Deactivate();
        }
        finally
        {
            if (raisedInstantBuild) DebugHandler.InstantBuildMode = false;
            raisedInstantBuild = false;
        }
    }
}
