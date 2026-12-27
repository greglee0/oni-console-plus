using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class ConsoleUI
{
    private TextMeshProUGUI debugStatus;
    private Transform debugPeople;
    private List<MinionIdentity> debugRoster;
    private float refreshDebugAt;
    private SpeedControlScreen boostedScreen;
    private float previousUltra;
    private int previousSpeed;
    private readonly GameObject[] speedButtons = new GameObject[4];
    private GameObject pauseButton;

    // Use the colony controls and normal placement tools, not the global debug mode.
    private void BuildDebugPage(Transform page)
    {
        var tools = Scrolling(Pane(page, "DebugTools", 0f, .50f, 0f, 5f), "DebugControls");
        SectionTitle(tools, Get("debug.clock"));
        debugStatus = UiControls.Caption(tools, "");
        var speeds = UiKit.Row(tools, 38f, 5f).transform;
        pauseButton = UiKit.Button(speeds, Get("debug.pause"), () => { SpeedControlScreen.Instance?.TogglePause(); refreshDebugAt = 0; });
        var screen = SpeedControlScreen.Instance;
        if (screen != null)
        {
            AddSpeed(screen.normalSpeed, 0);
            AddSpeed(screen.fastSpeed, 1);
            AddSpeed(screen == boostedScreen ? previousUltra : screen.ultraSpeed, 2);
            AddSpeed(10f, 3);
        }
        SectionTitle(tools, Get("debug.instant"));
        var free = SwitchRow.Create(tools, Get("toggle.freeBuild"), () => ColonyCheats.FreeBuild, () => ColonyToggles.Flip(Cheat.FreeBuild));
        if (!FeaturePatches.IsSupported(Cheat.FreeBuild)) free.Disable(Get("toggle.unsupported"));
        SwitchRow.Create(tools, Get("prefs.freeBuildDirectPlacement"), () => Preferences.Current.FreeBuildDirectPlacement, () =>
        {
            if (!Preferences.TryChange(() => Preferences.Current.FreeBuildDirectPlacement, value => Preferences.Current.FreeBuildDirectPlacement = value,
                !Preferences.Current.FreeBuildDirectPlacement)) SetHint(Get("prefs.failed"));
        });
        SettingsPages.Note(tools, Get("prefs.freeBuildDirectPlacementNote"));
        SectionTitle(tools, Get("tab.map"));
        PlanningButtons(tools);
        BuildToolButtons(tools);

        var people = Scrolling(Pane(page, "DebugDuplicants", .50f, 1f, 5f, 0f), "DebugRoster");
        SectionTitle(people, Get("debug.spawn"));
        spawnCatalog ??= SpawnCatalog.Read();
        var models = UiControls.Flow(people, "DebugModels");
        foreach (var item in spawnCatalog.Where(e => e.Prefab != null && e.Prefab.HasTag(GameTags.BaseMinion)))
            UiControls.FlowChip(models, item.Name, () => ChooseSpawnTile(item));
        SectionTitle(people, Get("debug.teleport"));
        SettingsPages.Note(people, Get("debug.teleportHint"));
        debugPeople = UiKit.Column(people, "WorldDuplicants").transform;
        debugRoster = null;
        refreshDebugAt = 0;
        UpdateDebugPage();

        void AddSpeed(float speed, int index) => speedButtons[index] = UiKit.Button(speeds, speed.ToString("0.#") + "×", () => SetDebugSpeed(index));
    }

    private void UpdateDebugPage()
    {
        if (boostedScreen != null && boostedScreen.GetSpeed() != 2) ResetDebugSpeed();
        if (debugStatus == null || !debugStatus.gameObject.activeInHierarchy || Time.unscaledTime < refreshDebugAt) return;
        refreshDebugAt = Time.unscaledTime + .25f;
        var screen = SpeedControlScreen.Instance;
        var world = ClusterManager.Instance?.activeWorld;
        if (screen == null || world == null) return;
        UiKit.Mark(pauseButton, screen.IsPaused);
        int selected = screen == boostedScreen ? 3 : screen.GetSpeed();
        for (int i = 0; i < speedButtons.Length; i++)
            if (speedButtons[i] != null) UiKit.Mark(speedButtons[i], i == selected);
        float speed = screen.GetSpeed() switch { 0 => screen.normalSpeed, 1 => screen.fastSpeed, _ => screen.ultraSpeed };
        debugStatus.text = Get("debug.world", world.id, world.Width, world.Height) + "  ·  " +
            (screen.IsPaused ? Get("debug.paused") : speed.ToString("0.#") + "×");
        var live = LiveDuplicants().Where(m => m.GetMyWorldId() == world.id).ToList();
        if (debugRoster != null && debugRoster.SequenceEqual(live)) return;
        debugRoster = live;
        UiControls.Clear(debugPeople);
        foreach (var minion in live)
        {
            var button = UiKit.Button(debugPeople, minion.GetProperName() + "  ·  " + Get("terminal.rescue"), () => StartDuplicantRescue(minion));
            UiKit.Grow(button, 35f);
        }
    }

    private void SetDebugSpeed(int index)
    {
        var screen = SpeedControlScreen.Instance;
        if (screen == null) return;
        if (index == 3)
        {
            if (boostedScreen != screen)
            {
                previousSpeed = screen.GetSpeed();
                previousUltra = screen.ultraSpeed;
                boostedScreen = screen;
            }
            screen.ultraSpeed = 10f;
        }
        else ResetDebugSpeed();
        screen.SetSpeed(Mathf.Min(index, 2));
        refreshDebugAt = 0;
    }

    private void ResetDebugSpeed()
    {
        var screen = boostedScreen;
        boostedScreen = null;
        if (screen == null || screen != SpeedControlScreen.Instance || screen.ultraSpeed != 10f) return;
        screen.ultraSpeed = previousUltra;
        if (screen.GetSpeed() == 2) screen.SetSpeed(previousSpeed);
    }
}
