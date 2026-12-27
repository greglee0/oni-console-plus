using System;
using UnityEngine;

// The console's one long-lived component. This part follows the game: which colony is
// loaded, whether the mod is enabled, and when the console may open.
public sealed partial class ConsoleUI : MonoBehaviour
{
    internal static ConsoleUI Active { get; private set; }

    private Game colony;
    private bool running = true;

    internal static void CreateHost()
    {
        if (Active != null) return;
        var host = new GameObject("ONI Console+");
        DontDestroyOnLoad(host);
        Active = host.AddComponent<ConsoleUI>();
    }

    internal static bool PointerOverWindow(Vector2 point) => OwnedWindow.Contains(point);

    private static RectTransform Overlay
    {
        get
        {
            var screens = GameScreenManager.Instance;
            return screens != null && screens.ssOverlayCanvas != null ? screens.ssOverlayCanvas.transform as RectTransform : null;
        }
    }

    private static bool FullscreenMenuOpen => ManagementMenu.Instance != null && ManagementMenu.Instance.IsFullscreenUIActive();

    // Not while a new colony's duplicants are still being chosen.
    private bool InColony => running && colony != null && !colony.IsLoading() && colony.GameStarted() && Overlay != null;

    internal bool CanToggle() => InColony && !HotkeyChoice.Active && !FullscreenMenuOpen && Dialog.Current == null &&
        !(PlayerController.Instance != null && PlayerController.Instance.ActiveTool is BuildTool) &&
        !InputGate.AnyTextFieldFocused() && !ModifierHeld();

    private static bool ModifierHeld()
    {
        for (var key = KeyCode.RightShift; key <= KeyCode.LeftAlt; key++)
            if (Input.GetKey(key)) return true;
        return false;
    }

    private void Update()
    {
        FollowModSwitch();
        FollowColony();
        if (InColony)
        {
            StraightTerrain.SetActive(Preferences.Current.SmoothTerrain);
            PlaceLauncher(Overlay);
            UpdateDebugPage();
            UpdatePlanner();
            if (Input.GetKeyDown(Hotkey.Key) && CanToggle()) ToggleConsole();
        }
        HotkeyChoice.Poll();
        // The game's right click, or another tool from its menus, ends ours and returns to the map.
        if (placementBar != null && PlayerController.Instance != null && !OwnToolActive) Close();
        if (panel != null && canvasSize != Overlay?.rect.size) FitWindow();
        UpdateSelection();
        UpdateDuplicantValues();
    }

    private void FollowModSwitch()
    {
        var manifest = ConsoleMod.Manifest;
        if (manifest == null || manifest.IsEnabledForActiveDlc() == running) return;
        running = !running;
        try
        {
            if (running) { FeaturePatches.Apply(); return; }
            if (Game.Instance != null) FogPreview.Clear();
            LeaveColony();
            ColonyCheats.Reset();
            FeaturePatches.RemoveAll();
        }
        catch (Exception error) { ErrorGuard.Log("switch mod " + (running ? "on" : "off"), error); }
    }

    private void FollowColony()
    {
        if (colony == Game.Instance) return;
        LeaveColony();
        colony = Game.Instance;
        spawnCatalog = null;
        spawnIcons.Clear();
        keptOptions.Clear();
        shelf.Clear();
    }

    private void LeaveColony()
    {
        StraightTerrain.SetActive(false);
        ResetDebugSpeed();
        pinGrid = false;
        DiscardGrid();
        Close();
        DestroyLauncher();
        ClearDuplicantOverrides();
        mapUndo = null;
        geyser = null;
        paintMaterial = wallMaterial = null;
        stampPending = false;
    }

    private void ToggleConsole()
    {
        if (placementBar != null) StopPlacement(true);
        else if (panel != null) Close();
        else Open();
    }

    private bool OwnToolActive => brushTool != null
        ? PlayerController.Instance.ActiveTool == brushTool : PlayerController.Instance.IsUsingDefaultTool();

    // Map tools read clicks themselves, so a game tool left active would act on the same cells.
    private static void TakeDefaultTool()
    {
        if (PlayerController.Instance != null && !PlayerController.Instance.IsUsingDefaultTool()) SelectTool.Instance.Activate();
    }

    private static string Get(string key, params object[] args) => Texts.Get(key, args);
}
