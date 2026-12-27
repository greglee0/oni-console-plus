using UnityEngine;

public sealed partial class ConsoleUI
{
    private Transform mapToolSettings;

    private void OpenMapToolPopup(MapPick mode, string instruction)
    {
        OpenToolWindow("MapToolPopup", Get(MapTools[(int)CurrentTool].title), instruction, row =>
        {
            for (int index = 0; index < MapTools.Length; index++)
                UiKit.Mark(AddToolButton(row, index, false), index == (int)CurrentTool);
        }, mode == MapPick.Sample ? null : settings =>
        {
            mapToolSettings = settings;
            RebuildMapToolSettings();
        });
        if (IsBrush(mode)) AddUndoButton();
    }

    private void RebuildMapToolSettings()
    {
        if (mapToolSettings == null) return;
        UiControls.Clear(mapToolSettings);
        switch (mapPick)
        {
            case MapPick.CleanupSource:
            case MapPick.CleanupPreview:
            case MapPick.CleanupDestination:
                BuildCleanup(mapToolSettings, () => { ConfigureCleanupPicker(); RebuildMapToolSettings(); });
                break;
            case MapPick.Reveal: BuildReveal(mapToolSettings, RebuildMapToolSettings); break;
            case MapPick.Paint: BuildPaint(mapToolSettings); break;
            case MapPick.Blueprint: BuildBlueprint(mapToolSettings); break;
            case MapPick.Fill: BuildFill(mapToolSettings, RebuildMapToolSettings); break;
            case MapPick.Temperature:
                NumberField(mapToolSettings, "map.celsius", targetTemperature, value => targetTemperature = value, false);
                NumberField(mapToolSettings, "map.radius", radiusText, value => radiusText = value, true);
                break;
            case MapPick.Destroy:
                NumberField(mapToolSettings, "map.radius", radiusText, value => radiusText = value, true);
                BuildDestroy(mapToolSettings, RebuildMapToolSettings);
                break;
        }
    }
}
