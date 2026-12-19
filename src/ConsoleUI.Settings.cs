using System;
using TMPro;
using UnityEngine;

// The settings tab: personal preferences first, then help and credits.
public sealed partial class ConsoleUI
{
    private const string RepositoryUrl = "https://github.com/greglee0/oni-console-plus";
    private const string OriginalUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=3821143242";
    private GameObject hotkeyButton;

    private void BuildSettingsPage(Transform page)
    {
        var list = Scrolling(page, "SettingsScroll");
        SectionTitle(list, Get("prefs.language"));
        ModsScreenOptions.BuildLanguageChoices(list, ReopenInNewLanguage, () => SetHint(Get("prefs.failed")));
        SectionTitle(list, Get("prefs.general"));
        BuildHotkeyRow(list);
        BuildBatchSizeRow(list);
        PreferenceSwitch(list, "DefaultBuildingBrush", "terminal.defaultBrush",
            () => Preferences.Current.DefaultBuildingBrush, value => Preferences.Current.DefaultBuildingBrush = value);
        PreferenceSwitch(list, "FastBlueprintPrinting", "prefs.fastBlueprintPrinting",
            () => Preferences.Current.FastBlueprintPrinting, value => Preferences.Current.FastBlueprintPrinting = value);
        BuildGameplayPreferences(list);
        SectionTitle(list, Get("tab.difficulty"));
        BuildDifficulty(list);
        UiKit.Grow(UiKit.Button(list, Get("prefs.defaults") + "…", () => ModsScreenOptions.Open(Overlay, true, true)), 34f);
        BuildGameplayHelp(list);
        SectionTitle(list, Get("terminal.help"));
        foreach (string key in new[] { "terminal.spawnMenu", "terminal.spawnInstruction", "terminal.locksSession" })
            WrappedNote(list, Get(key));
        SectionTitle(list, Get("tab.about"));
        WrappedNote(list, Get("about.original"));
        WrappedNote(list, Get("about.assisted"));
        var links = UiControls.Flow(list, "Links");
        UiControls.FlowChip(links, Get("about.source"), () => UiKit.OpenUrl(RepositoryUrl)).name = "SourceRepository";
        UiControls.FlowChip(links, Get("about.openOriginal"), () => UiKit.OpenUrl(OriginalUrl)).name = "Original";
    }

    // Everything already on screen was built in the old language.
    private void ReopenInNewLanguage()
    {
        DestroyLauncher();
        if (quickEdit != null) UiKit.Discard(quickEdit);
        quickEdit = null;
        spawnCatalog = null;
        lastTab = SettingsTab;
        Open();
    }

    private SwitchRow PreferenceSwitch(Transform parent, string name, string caption, Func<bool> read, System.Action<bool> write)
    {
        var row = SwitchRow.Create(parent, Get(caption), read, () => SavePreference(read, write, !read()));
        row.name = name;
        return row;
    }

    private void BuildBatchSizeRow(Transform parent)
    {
        var row = UiKit.Row(parent, 36f, 6f).transform;
        UiControls.Caption(row, Get("terminal.batchSize"));
        var field = UiControls.Input(row, "10", Preferences.Current.BatchSize.ToString(), _ => { }, true);
        UiKit.Fixed(field.gameObject, 106f, 36f);
        field.name = "DefaultBatchSize";
        field.characterLimit = 0;
        field.onEndEdit.AddListener(text =>
        {
            if (int.TryParse(text, out int count))
                SavePreference(() => Preferences.Current.BatchSize, value => Preferences.Current.BatchSize = value, Math.Max(1, count));
            field.SetTextWithoutNotify(Preferences.Current.BatchSize.ToString());
        });
    }

    private void BuildHotkeyRow(Transform parent)
    {
        var row = UiKit.Row(parent, 36f, 6f).transform;
        UiControls.Caption(row, Get("prefs.hotkey"));
        hotkeyButton = UiKit.Button(row, Hotkey.Label, () => ChooseHotkey(!choosingHotkey));
        hotkeyButton.name = "ConsoleHotkey";
        UiKit.Fixed(hotkeyButton, 180f, 34f);
    }

    private void ChooseHotkey(bool choosing)
    {
        choosingHotkey = choosing;
        if (hotkeyButton == null) return;
        UiKit.LabelOf(hotkeyButton).text = choosing ? Get("prefs.hotkeyWaiting") : Hotkey.Label;
        UiKit.Mark(hotkeyButton, choosing);
        SetHint(null);
    }

    private void ReadHotkeyChoice()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { ChooseHotkey(false); return; }
        if (!Hotkey.TryReadPress(out var key)) return;
        SavePreference(() => Preferences.Current.ToggleKey, value => { Preferences.Current.ToggleKey = value; Hotkey.Use(value); }, key.ToString());
        ChooseHotkey(false);
        if (Hotkey.Key != key) return;
        string[] uses = Hotkey.GameUses(key);
        SetHint(uses.Length == 0 ? Get("prefs.hotkeySaved", Hotkey.Label) : Get("prefs.hotkeyShared", Hotkey.Label, string.Join(" / ", uses)));
    }

    private void SavePreference<T>(Func<T> read, System.Action<T> write, T value) =>
        SetHint(Preferences.TryChange(read, write, value) ? null : Get("prefs.failed"));
}
