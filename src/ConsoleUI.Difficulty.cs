using System;
using System.Collections.Generic;
using System.IO;
using Klei.CustomSettings;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    internal static void BuildDifficulty(Transform parent)
    {
        var game = CustomGameSettings.Instance;
        if (game == null) return;
        UiControls.Caption(parent, Get("difficulty.note"));
        foreach (var config in Preferences.Difficulty)
        {
            if (!Preferences.ShowDifficulty(config) || !config.IsAvailableForCluster(game.GetCurrentClusterLayout())) continue;
            if (config == CustomGameSettingConfigs.SandboxMode)
                BuildDifficultyChoices(parent, config, () => Game.Instance?.SandboxModeActive == true ? "Enabled" : "Disabled",
                    (id, refresh) => SelectSandboxMode(game, id, refresh), textOptions: true);
            else
                BuildDifficultyChoices(parent, config, () => game.GetCurrentQualitySetting(config).id, (id, refresh) =>
                {
                    game.SetQualitySetting(config, id);
                    if (config == CustomGameSettingConfigs.StressBreaks) RefreshStressReactions(config.IsDefaultLevel(id));
                    refresh();
                }, textOptions: true);
        }
    }

    private static void RefreshStressReactions(bool allow)
    {
        // StressMonitor snapshots the native setting at construction; refresh already spawned duplicants too.
        var field = HarmonyLib.AccessTools.Field(typeof(StressMonitor.Instance), "allowStressBreak");
        if (field == null) return;
        foreach (var minion in Components.LiveMinionIdentities)
            if (minion != null && minion.gameObject.GetSMI<StressMonitor.Instance>() is StressMonitor.Instance monitor)
                field.SetValue(monitor, allow);
    }

    private static void SelectSandboxMode(CustomGameSettings settings, string id, System.Action refresh)
    {
        var game = Game.Instance;
        var save = SaveGame.Instance;
        if (game == null || save == null) return;
        bool enable = id == "Enabled";
        bool IsSameSave() => Game.Instance == game && SaveGame.Instance == save && CustomGameSettings.Instance == settings;

        void Apply()
        {
            if (!IsSameSave()) return;
            // The unlocked bit is permanent in the base game and gates platform achievements.
            if (enable) save.sandboxEnabled = true;
            settings.SetQualitySetting(CustomGameSettingConfigs.SandboxMode, id);
            // The native setter also exits the active tool and refreshes the game's menus.
            if (game.SandboxModeActive != enable) game.SandboxModeActive = enable;
            refresh();
        }

        if (!enable || save.sandboxEnabled)
        {
            Apply();
            return;
        }

        void BackupAndEnable()
        {
            if (!IsSameSave() || SaveLoader.Instance == null) return;
            try
            {
                string path = Path.Combine(SaveLoader.GetSavePrefixAndCreateFolder(), string.Concat(save.BaseName,
                    STRINGS.UI.FRONTEND.OPTIONS_SCREEN.TOGGLE_SANDBOX_SCREEN.BACKUP_SAVE_GAME_APPEND, ".sav"));
                string writtenPath = SaveLoader.Instance.Save(path, isAutoSave: false, updateSavePointer: false);
                if (string.Equals(writtenPath, path, StringComparison.OrdinalIgnoreCase) && File.Exists(path)) Apply();
            }
            catch (Exception error) { ErrorGuard.Log("ONI Console+ sandbox backup", error); }
        }

        var prefab = ScreenPrefabs.Instance?.ConfirmDialogScreen;
        if (prefab == null || GameScreenManager.Instance == null) return;
        var dialog = (ConfirmDialogScreen)GameScreenManager.Instance.InstantiateScreen(prefab.gameObject);
        dialog.name = "ConsoleSandboxConfirm";
        dialog.PopupConfirmDialog(STRINGS.UI.FRONTEND.OPTIONS_SCREEN.TOGGLE_SANDBOX_SCREEN.UNLOCK_SANDBOX_WARNING +
            "\n\n" + Get("difficulty.sandboxAchievements"), Apply, () => { },
            configurable_text: STRINGS.UI.FRONTEND.OPTIONS_SCREEN.TOGGLE_SANDBOX_SCREEN.CONFIRM_SAVE_BACKUP,
            on_configurable_clicked: BackupAndEnable,
            confirm_text: STRINGS.UI.FRONTEND.OPTIONS_SCREEN.TOGGLE_SANDBOX_SCREEN.CONFIRM,
            cancel_text: STRINGS.UI.FRONTEND.OPTIONS_SCREEN.TOGGLE_SANDBOX_SCREEN.CANCEL);
        dialog.Activate();
    }

    internal static void BuildDifficultyChoices(Transform parent, SettingConfig config, Func<string> current, System.Action<string, System.Action> select, bool includeDefault = false, bool textOptions = false)
    {
        var heading = UiKit.Node("DifficultyTitle:" + config.id, parent, typeof(Image));
        heading.GetComponent<Image>().color = UiTheme.Header;
        heading.GetComponent<Image>().raycastTarget = false;
        UiKit.Grow(heading, 30f);
        var label = UiKit.Text(heading.transform, STRINGS.UI.StripLinkFormatting(config.label), 17f, UiTheme.AccentBright, TMPro.TextAlignmentOptions.MidlineLeft, 8f, 0f, 8f);
        label.richText = false;
        label.fontStyle = TMPro.FontStyles.Bold;
        UiKit.Shrink(label, 12f);
        string groupName = "Difficulty:" + config.id;
        var choices = textOptions ? UiControls.TextFlow(parent, groupName) : UiControls.Flow(parent, groupName);
        var refreshers = new List<System.Action<string>>();
        void Refresh()
        {
            if (choices == null) return;
            string selected = current();
            foreach (var refresh in refreshers) refresh(selected);
        }

        void AddChoice(string id, string name)
        {
            void Choose() => select(id, Refresh);
            GameObject option;
            if (textOptions)
            {
                var text = UiControls.TextOption(choices, name, Choose, id == current());
                option = text.gameObject;
                refreshers.Add(selected => UiControls.SetTextOptionSelected(text, id == selected));
            }
            else
            {
                option = UiControls.FlowChip(choices, name, Choose, id == current());
                var image = option.GetComponent<Image>();
                refreshers.Add(selected => image.color = id == selected ? UiTheme.ButtonActive : UiTheme.ButtonIdle);
            }
            option.name = "Level:" + (id ?? "GameDefault");
            HoverCard.Attach(option, name, config.tooltip);
        }
        if (includeDefault) AddChoice(null, Get("prefs.defaultGame"));
        foreach (var level in config.GetLevels()) AddChoice(level.id, level.label);
    }
}
