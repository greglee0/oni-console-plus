using HarmonyLib;
using TMPro;

[HarmonyPatch(typeof(KInputHandler), nameof(KInputHandler.HandleEvent))]
internal static class InputGate
{
    private static bool optionsEscapeDown;

    private static bool Prefix(KInputEvent e)
    {
        if (!(e is KButtonEvent button) || e.Consumed || e.Controller?.IsGamepad == true)
            return true;
        if (button.IsAction(Action.Escape) && HandleEscape(button.Type == InputEventType.KeyDown))
        {
            e.Consumed = true;
            return false;
        }
        var console = ConsoleUI.Active;
        // While a new hotkey is being chosen, the pressed key must not act in the game as well.
        bool choosing = HotkeyChoice.Active && button.Type == InputEventType.KeyDown && !IsPointer(button);
        if (choosing || (console != null && console.CanToggle() && Hotkey.Raised(button)))
        {
            e.Consumed = true;
            return false;
        }
        bool left = button.IsAction(Action.MouseLeft) || button.IsAction(Action.ShiftMouseLeft);
        // A drag begun on the map owns the corresponding release even if it ends over a UI control.
        if (left && button.Type == InputEventType.KeyUp && console?.HandleCleanupRectangleRelease() == true)
        {
            button.Consumed = true;
            return false;
        }
        if (!Filter(button, Editing(), ConsoleUI.PointerOverWindow(KInputManager.GetMousePos())))
            return false;
        // Let the release through: the game also uses it to stop panning the view.
        if (button.IsAction(Action.MouseRight)) console?.HandleRightButton(button.Type == InputEventType.KeyDown, KInputManager.GetMousePos());
        if (button.Type != InputEventType.KeyDown || !left ||
            console == null || !console.HandleMapClick())
            return true;
        button.Consumed = true;
        return false;
    }

    private static bool HandleEscape(bool down)
    {
        if (optionsEscapeDown)
        {
            if (!down) optionsEscapeDown = false;
            return true;
        }
        if (down && (HotkeyChoice.Active || Dialog.Current != null))
        {
            optionsEscapeDown = true;
            if (HotkeyChoice.Active) HotkeyChoice.Cancel();
            else if (!Editing()) Dialog.Close();
            return true;
        }
        return ConsoleUI.Active?.HandleSpawnerEscape(down) == true;
    }

    internal static bool Filter(KButtonEvent button, bool editing, bool hover)
    {
        bool zoom = button.IsAction(Action.ZoomIn) || button.IsAction(Action.ZoomOut);
        bool mouse = IsPointer(button);
        // Release events let movement and panning stop. CameraHome itself fires on release.
        bool block = button.Type == InputEventType.KeyDown ? (mouse ? hover || (editing && zoom) : editing)
            : editing && button.IsAction(Action.CameraHome);
        if (!block)
            return true;
        button.Consumed = true;
        return false;
    }

    private static bool IsPointer(KButtonEvent button) => button.IsAction(Action.ZoomIn) || button.IsAction(Action.ZoomOut) ||
        button.IsAction(Action.MouseLeft) || button.IsAction(Action.ShiftMouseLeft) ||
        button.IsAction(Action.MouseRight) || button.IsAction(Action.MouseMiddle);

    internal static bool AnyTextFieldFocused()
    {
        var selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        if (selected == null) return false;
        return selected.GetComponent<TMP_InputField>()?.isFocused == true ||
            selected.GetComponent<UnityEngine.UI.InputField>()?.isFocused == true;
    }

    internal static bool Editing()
    {
        var selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        return selected != null && selected.TryGetComponent<TMP_InputField>(out var input) &&
            input.isFocused && OwnedWindow.Owns(selected.transform);
    }
}
