using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The small window docked at the right edge while something is being done on the map. Map tools
// and placing share it, so it is always in the same place and always left in the same way.
public sealed partial class ConsoleUI
{
    private const float ToolWindowTop = 232f, ToolWindowTallest = 500f;
    private Transform mapToolFooter;
    // Where the player dragged it: its centre line and its top edge. Contents differ in height, so
    // keeping the top still keeps the buttons under the pointer when switching.
    private Vector2? toolWindowPlace;

    // strip fills the row of buttons under the title; without it there is no row.
    private void OpenToolWindow(string name, string title, string instruction, System.Action<Transform> strip, System.Action<Transform> settings)
    {
        var root = UiKit.Node(name, panel.transform.parent, typeof(Image), typeof(OwnedWindow), typeof(HoverZone));
        placementBar = (RectTransform)root.transform;
        placementBar.anchorMin = placementBar.anchorMax = placementBar.pivot = new Vector2(.5f, .5f);
        placementBar.sizeDelta = new Vector2(Mathf.Min(336f, ((RectTransform)placementBar.parent).rect.width * .38f), ToolWindowTallest);
        UiKit.Paint(root, UiTheme.Surface, UiTheme.Box);

        var heading = UiKit.Text(placementBar, title, 19f, UiTheme.Accent, TextAlignmentOptions.MidlineLeft);
        heading.name = "MapToolTitle";
        heading.richText = false;
        heading.fontStyle = FontStyles.Bold;
        UiKit.FromTop(heading.gameObject, 4f, 36f, 10f, 10f);
        UiKit.Shrink(heading, 11f);
        var window = placementBar;
        WindowDrag.AttachTitle(heading, window).DragFinished = () =>
            toolWindowPlace = window.anchoredPosition + new Vector2(0f, window.sizeDelta.y * .5f);

        float top = 42f;
        if (strip != null)
        {
            var row = UiKit.Row(placementBar, 34f, 4f);
            row.name = "MapToolSwitch";
            UiKit.FromTop(row, top, 34f, 8f, 8f);
            strip(row.transform);
            top += 38f;
        }
        placementLabel = UiKit.Text(placementBar, instruction, 15f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft);
        placementLabel.name = "MapToolStatus";
        placementLabel.textWrappingMode = TextWrappingModes.Normal;
        UiKit.FromTop(placementLabel.gameObject, top, 54f, 10f, 10f);
        UiKit.Shrink(placementLabel, 12f);
        top += 59f;

        var footer = UiKit.Row(placementBar, 34f, 6f);
        footer.name = "MapToolFooter";
        mapToolFooter = footer.transform;
        var rect = (RectTransform)mapToolFooter;
        (rect.anchorMin, rect.anchorMax) = (Vector2.zero, Vector2.right);
        (rect.offsetMin, rect.offsetMax) = (new Vector2(8f, 7f), new Vector2(-8f, 42f));
        UiKit.Button(mapToolFooter, Get("spawn.back"), () => StopPlacement(true)).name = "MapToolBack";

        float height = top + 48f;
        if (settings != null)
        {
            var content = ScrollArea(placementBar, "MapToolSettings", 8f, 48f, 8f, top);
            settings(content);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content);
            height += ((RectTransform)content).rect.height + 6f;
        }
        SizeToolWindow(height);
        panel.SetActive(false);
    }

    private void SizeToolWindow(float height)
    {
        var bounds = ((RectTransform)placementBar.parent).rect;
        placementBar.sizeDelta = new Vector2(placementBar.sizeDelta.x, Mathf.Min(height, ToolWindowTallest, bounds.height - 28f));
        var place = toolWindowPlace ?? new Vector2(Mathf.Max(0f, WindowDrag.PositionLimit(placementBar).x - 10f), ToolWindowTop);
        placementBar.anchoredPosition = new Vector2(place.x, place.y - placementBar.sizeDelta.y * .5f);
        WindowDrag.ClampToParent(placementBar);
    }
}
