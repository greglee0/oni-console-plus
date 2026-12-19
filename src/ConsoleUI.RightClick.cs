using UnityEngine;

// A right click puts the tool away, like the game's own tools. Holding the button still pans the view.
public sealed partial class ConsoleUI
{
    private const float ClickDistance = 12f;
    private Vector2? rightPress;

    internal void HandleRightButton(bool down, Vector2 point)
    {
        var press = rightPress;
        rightPress = down ? point : (Vector2?)null;
        if (down || press == null || Vector2.Distance(press.Value, point) > ClickDistance) return;
        // The building brush is the game's own tool and is handled there.
        if (placementBar == null || brushTool != null) return;
        // With debris selected, the first click only drops the selection.
        if (cleanAnchorCell != Grid.InvalidCell) CancelCleanupRectangleDrag("map.cleanDragRectangle");
        else if (mapPick == MapPick.CleanupPreview || mapPick == MapPick.CleanupDestination) ConfigureCleanupPicker();
        else Close();
    }
}
