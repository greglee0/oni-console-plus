using UnityEngine;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private RectTransform launcher;
    private Vector2 launcherCanvasSize;

    private void PlaceLauncher(RectTransform canvas)
    {
        if (launcher == null) BuildLauncher(canvas);
        bool show = mapPick == MapPick.None && !FullscreenMenuOpen;
        if (launcher.gameObject.activeSelf != show) launcher.gameObject.SetActive(show);
        if (launcherCanvasSize != canvas.rect.size) RestoreLauncherPosition();
    }

    private void BuildLauncher(RectTransform canvas)
    {
        var entry = UiKit.Node("OniConsoleLauncher", canvas, typeof(Image), typeof(Button), typeof(WindowDrag), typeof(OwnedWindow));
        launcher = (RectTransform)entry.transform;
        launcher.anchorMin = launcher.anchorMax = launcher.pivot = new Vector2(.5f, .5f);
        launcher.sizeDelta = new Vector2(48f, 48f);
        RestoreLauncherPosition();
        var image = entry.GetComponent<Image>();
        var icon = GetOxygenIcon();
        image.sprite = icon?.first != null ? icon.first : Assets.GetSprite("unknown");
        image.color = icon?.first != null ? icon.second : Color.white;
        image.preserveAspect = true;
        var button = entry.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(ToggleConsole);
        var drag = entry.GetComponent<WindowDrag>();
        drag.target = launcher;
        drag.DragFinished = SaveLauncherPosition;
        HoverCard.Attach(entry, Get("terminal.title"), Get("terminal.launcher", Hotkey.Label));
    }

    internal static Tuple<Sprite, Color> GetOxygenIcon()
    {
        var oxygen = ElementLoader.FindElementByHash(SimHashes.Oxygen);
        return oxygen?.substance != null ? Def.GetUISprite(oxygen) : null;
    }

    private void RestoreLauncherPosition()
    {
        launcherCanvasSize = ((RectTransform)launcher.parent).rect.size;
        var limit = WindowDrag.PositionLimit(launcher);
        var prefs = Preferences.Current;
        launcher.anchoredPosition = prefs.LauncherX is float x && prefs.LauncherY is float y && Finite(x) && Finite(y)
            ? Vector2.Scale(new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f)), limit)
            : new Vector2(Mathf.Max(0f, limit.x - 10f), 0f);
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void SaveLauncherPosition()
    {
        if (launcher == null) return;
        var position = launcher.anchoredPosition;
        var limit = WindowDrag.PositionLimit(launcher);
        var prefs = Preferences.Current;
        prefs.LauncherX = limit.x > 0f ? position.x / limit.x : prefs.LauncherX ?? 0f;
        prefs.LauncherY = limit.y > 0f ? position.y / limit.y : prefs.LauncherY ?? 0f;
        Preferences.TrySave();
    }

    private void DestroyLauncher()
    {
        if (launcher != null) UiKit.Discard(launcher.gameObject);
        launcher = null;
    }
}
