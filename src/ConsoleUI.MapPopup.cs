using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MapActions;

public sealed partial class ConsoleUI
{
    private const float ToolWindowTop = 232f;
    private Transform mapToolSettings, mapToolFooter;
    // Where the player dragged the tool window: its centre line and its top edge. Tools differ in
    // height, so keeping the top still keeps the tool buttons under the pointer when switching.
    private Vector2? toolWindowPlace;

    private void OpenMapToolPopup(MapPick mode, string instruction)
    {
        var root = UiKit.Node("MapToolPopup", panel.transform.parent, typeof(Image), typeof(OwnedWindow), typeof(HoverZone));
        placementBar = (RectTransform)root.transform;
        placementBar.anchorMin = placementBar.anchorMax = placementBar.pivot = new Vector2(.5f, .5f);
        var bounds = ((RectTransform)placementBar.parent).rect;
        float height = mode switch { MapPick.Fill => 500f, MapPick.Reveal => 392f, MapPick.Destroy => 354f,
            MapPick.CleanupSource => 300f, MapPick.Temperature => 272f, _ => 188f };
        placementBar.sizeDelta = new Vector2(Mathf.Min(336f, bounds.width * .38f), Mathf.Min(height, bounds.height - 28f));
        var place = toolWindowPlace ?? new Vector2(Mathf.Max(0f, WindowDrag.PositionLimit(placementBar).x - 10f), ToolWindowTop);
        placementBar.anchoredPosition = new Vector2(place.x, place.y - placementBar.sizeDelta.y * .5f);
        WindowDrag.ClampToParent(placementBar);
        UiKit.Paint(root, UiTheme.Surface, UiTheme.Box);

        var title = UiKit.Text(placementBar, Get(MapTools[(int)CurrentTool].title), 19f, UiTheme.Accent, TextAlignmentOptions.MidlineLeft, 10f, 0f, 10f);
        title.name = "MapToolTitle";
        title.fontStyle = FontStyles.Bold;
        Top(title.rectTransform, -40f, -4f);
        UiKit.Shrink(title, 11f);
        var window = placementBar;
        WindowDrag.AttachTitle(title, window).DragFinished = () =>
            toolWindowPlace = window.anchoredPosition + new Vector2(0f, window.sizeDelta.y * .5f);

        var tools = UiKit.Row(placementBar, 34f, 4f);
        tools.name = "MapToolSwitch";
        UiKit.FromTop(tools, 42f, 34f, 8f, 8f);
        for (int index = 0; index < MapTools.Length; index++)
            UiKit.Mark(AddToolButton(tools.transform, index, false), index == (int)CurrentTool);

        placementLabel = UiKit.Text(placementBar, instruction, 15f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 10f, 0f, 10f);
        placementLabel.name = "MapToolStatus";
        placementLabel.textWrappingMode = TextWrappingModes.Normal;
        Top(placementLabel.rectTransform, -134f, -80f);
        UiKit.Shrink(placementLabel, 12f);

        var footer = UiKit.Row(placementBar, 34f, 6f);
        footer.name = "MapToolFooter";
        mapToolFooter = footer.transform;
        var rect = (RectTransform)mapToolFooter;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.right;
        rect.offsetMin = new Vector2(8f, 7f);
        rect.offsetMax = new Vector2(-8f, 42f);
        UiKit.Button(mapToolFooter, Get("spawn.back"), () => StopPlacement(true)).name = "MapToolBack";
        if (IsBrush(mode)) AddUndoButton();
        if (mode != MapPick.Sample)
        {
            mapToolSettings = StackContent(SpawnScroll(placementBar, "MapToolSettings", 8f, 48f, 8f, 139f));
            RebuildMapToolSettings();
        }
        panel.SetActive(false);

        static void Top(RectTransform r, float bottom, float top)
        {
            r.anchorMin = Vector2.up;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(10f, bottom);
            r.offsetMax = new Vector2(-10f, top);
        }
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
