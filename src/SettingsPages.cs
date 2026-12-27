using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Every setting, sorted by what it affects. The console's Settings tab and the Options button in
// the Mods menu show the same pages; only the running colony's difficulty needs a colony.
internal sealed class SettingsPages
{
    private const string RepositoryUrl = "https://github.com/greglee0/oni-console-plus";
    private const string OriginalUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=3821143242";
    private static int lastPage;

    private readonly System.Action<string> report;
    private readonly System.Action rebuild;

    // rebuild reopens the surrounding window after a change that affects all of it.
    private SettingsPages(System.Action<string> report, System.Action rebuild) => (this.report, this.rebuild) = (report, rebuild);

    internal static void Build(Transform parent, bool inColony, System.Action<string> report, System.Action rebuild)
    {
        var pages = new SettingsPages(report, rebuild);
        var side = ConsoleUI.Pane(parent, "SettingsMenu", 0f, .2f, 0f, 5f);
        var menu = UiKit.Column(side, "SettingsCategories");
        UiKit.Inset(menu, 8f, 8f, 8f, 8f);
        var area = ConsoleUI.Pane(parent, "SettingsContent", .2f, 1f, 5f, 0f);
        var strip = TabStrip.Attach(menu, area, UiKit.Mark);
        Add("General", "prefs.general", pages.General);
        Add("Building", "prefs.gameplayTiming", pages.Building);
        Add("Arrivals", "prefs.arrivals", pages.Arrivals);
        if (inColony) Add("Difficulty", "tab.difficulty", ConsoleUI.BuildDifficulty);
        Add("NewColonies", "prefs.defaults", pages.NewColonies);
        Add("Help", "terminal.help", Help);
        Add("About", "tab.about", About);
        strip.Changed = page => { lastPage = page; HotkeyChoice.Cancel(); };
        strip.Select(lastPage);
        if (strip.Current < 0) strip.Select(0);

        void Add(string name, string title, System.Action<Transform> fill) => strip.Add("SettingsPage:" + name, choose =>
        {
            var button = UiKit.Button(menu.transform, Texts.Get(title), choose);
            button.name = "Settings:" + name;
            UiKit.LabelOf(button).alignment = TextAlignmentOptions.MidlineLeft;
            UiKit.Inset(UiKit.LabelOf(button).gameObject, 14f, 0f, 6f, 0f);
            UiKit.Grow(button, 38f);
            return button;
        }, page =>
        {
            var list = ConsoleUI.ScrollArea(page, "SettingsScroll", 10f, 8f, 8f, 8f);
            ConsoleUI.SectionTitle(list, Texts.Get(title));
            fill(list);
        });
    }

    private void General(Transform list)
    {
        UiControls.Caption(list, Texts.Get("prefs.language"));
        Languages(list);
        HotkeyRow(list);
        Switch(list, "AllowNeutroniumDestruction", "prefs.allowNeutronium",
            () => Preferences.Current.AllowNeutroniumDestruction, value => Preferences.Current.AllowNeutroniumDestruction = value);
        Note(list, Texts.Get("prefs.neutroniumNote"));
        Switch(list, "SmoothTerrain", "plan.smooth", () => Preferences.Current.SmoothTerrain, value => Preferences.Current.SmoothTerrain = value);
        Switch(list, "FastBlueprintPrinting", "prefs.fastBlueprintPrinting",
            () => Preferences.Current.FastBlueprintPrinting, value => Preferences.Current.FastBlueprintPrinting = value);
        Switch(list, "SpawnDescriptionsEnabled", "prefs.spawnDescriptions",
            () => Preferences.Current.SpawnDescriptionsEnabled, value => Preferences.Current.SpawnDescriptionsEnabled = value);
        Seconds(list, "SpawnDescriptionDelay", "prefs.spawnDescriptionDelay",
            () => Preferences.Current.SpawnDescriptionDelay, value => Preferences.Current.SpawnDescriptionDelay = value);
        ResetButton(list);
    }

    private void Building(Transform list)
    {
        BatchSize(list);
        Switch(list, "DefaultBuildingBrush", "terminal.defaultBrush",
            () => Preferences.Current.DefaultBuildingBrush, value => Preferences.Current.DefaultBuildingBrush = value);
        Switch(list, "FreeBuildDirectPlacement", "prefs.freeBuildDirectPlacement",
            () => Preferences.Current.FreeBuildDirectPlacement, value => Preferences.Current.FreeBuildDirectPlacement = value);
        Note(list, Texts.Get("prefs.freeBuildDirectPlacementNote"));
        Seconds(list, "QuickBuildSeconds", "prefs.quickBuildSeconds",
            () => Preferences.Current.QuickBuildSeconds, value => Preferences.Current.QuickBuildSeconds = value);
        Note(list, Texts.Get("prefs.timingNote"));
    }

    private void Arrivals(Transform list)
    {
        Switch(list, "ChooseStartingDuplicants", "prefs.chooseStarting",
            () => Preferences.Current.ChooseStartingDuplicants, value => Preferences.Current.ChooseStartingDuplicants = value);
        Note(list, Texts.Get("prefs.chooseStartingNote"));
        Switch(list, "ChoosePrintingPod", "prefs.choosePod",
            () => Preferences.Current.ChoosePrintingPod, value => Preferences.Current.ChoosePrintingPod = value);
        Note(list, Texts.Get("prefs.choosePodNote"));
    }

    private void NewColonies(Transform list)
    {
        Note(list, Texts.Get("prefs.defaultsNote"));
        var values = Preferences.Current.NewColonies;
        foreach (var config in Preferences.Difficulty)
        {
            if (!Preferences.ShowDifficulty(config)) continue;
            ConsoleUI.BuildDifficultyChoices(list, config, () => values.TryGetValue(config.id, out var id) ? id : null, (id, refresh) =>
            {
                values.TryGetValue(config.id, out string previous);
                if (id == null) values.Remove(config.id);
                else values[config.id] = id;
                bool saved = Preferences.TrySave();
                if (!saved)
                {
                    if (previous == null) values.Remove(config.id);
                    else values[config.id] = previous;
                }
                report(saved ? null : Texts.Get("prefs.failed"));
                refresh();
            }, true, true);
        }
    }

    private static void Help(Transform list)
    {
        foreach (string key in new[] { "terminal.spawnInstruction", "terminal.spawnMenu", "terminal.locksSession", "help.gameplaySession" })
            Note(list, Texts.Get(key));
        ConsoleUI.SectionTitle(list, Texts.Get("help.gameplayTitle"));
        foreach (string key in ConsoleUI.SwitchKeys)
            Note(list, Texts.Get("toggle." + key) + " — " + Texts.Get("help.gameplay." + key)).name = "GameplayHelp:" + key;
    }

    private static void About(Transform list)
    {
        Note(list, Texts.Get("terminal.title") + " " + ConsoleMod.Version);
        Note(list, Texts.Get("about.original"));
        Note(list, Texts.Get("about.assisted"));
        var links = UiControls.Flow(list, "Links");
        UiControls.FlowChip(links, Texts.Get("about.source"), () => UiKit.OpenUrl(RepositoryUrl)).name = "SourceRepository";
        UiControls.FlowChip(links, Texts.Get("about.openOriginal"), () => UiKit.OpenUrl(OriginalUrl)).name = "Original";
        UiControls.FlowChip(links, Texts.Get("prefs.openFolder"), () => App.OpenWebURL(new Uri(ConsoleMod.Manifest.ContentPath).AbsoluteUri)).name = "ModFolder";
    }

    private void Languages(Transform parent)
    {
        var flow = UiControls.Flow(parent, "Languages");
        string[] names = { Texts.Get("prefs.auto"), "简体中文", "繁體中文", "English", "Deutsch", "Русский", "한국어" };
        for (int i = 0; i < names.Length; i++)
        {
            string code = Preferences.Languages[i];
            var chip = UiControls.FlowChip(flow, names[i], () =>
            {
                if (code == Preferences.Current.Language) return;
                if (Save(() => Preferences.Current.Language, value => Preferences.Current.Language = value, code)) rebuild();
            }, code == Preferences.Current.Language);
            chip.name = "Language:" + code;
            var font = GameLocale.Font(code);
            if (font != null) UiKit.LabelOf(chip).font = font;
        }
    }

    private void HotkeyRow(Transform parent)
    {
        var row = UiKit.Row(parent, 36f, 6f).transform;
        UiControls.Caption(row, Texts.Get("prefs.hotkey"));
        GameObject button = null;
        button = UiKit.Button(row, Hotkey.Label, () => HotkeyChoice.Toggle(button, report));
        button.name = "ConsoleHotkey";
        UiKit.Fixed(button, 180f, 34f);
    }

    private void BatchSize(Transform parent)
    {
        var field = Field(parent, "DefaultBatchSize", "terminal.batchSize", Preferences.Current.BatchSize.ToString(), true);
        field.characterLimit = 0;
        field.onEndEdit.AddListener(text =>
        {
            if (int.TryParse(text, out int count))
                Save(() => Preferences.Current.BatchSize, value => Preferences.Current.BatchSize = value, Math.Max(1, count));
            field.SetTextWithoutNotify(Preferences.Current.BatchSize.ToString());
        });
    }

    private void Seconds(Transform parent, string name, string key, Func<float> read, System.Action<float> write)
    {
        var field = Field(parent, name, key, Text(), false);
        field.characterLimit = 16;
        field.onEndEdit.AddListener(text =>
        {
            if (float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                Preferences.ValidSeconds(value)) Save(read, write, value);
            else report(Texts.Get("prefs.invalidSeconds"));
            field.SetTextWithoutNotify(Text());
        });
        string Text() => read().ToString("G", CultureInfo.InvariantCulture);
    }

    private static TMP_InputField Field(Transform parent, string name, string key, string value, bool integer)
    {
        var row = UiKit.Row(parent, 36f, 6f).transform;
        UiControls.Caption(row, Texts.Get(key));
        var field = UiControls.Input(row, Texts.Get(key), value, _ => { }, integer);
        UiKit.Fixed(field.gameObject, 106f, 36f);
        field.name = name;
        return field;
    }

    private void Switch(Transform parent, string name, string caption, Func<bool> read, System.Action<bool> write) =>
        SwitchRow.Create(parent, Texts.Get(caption), read, () => Save(read, write, !read()), 38f).name = name;

    // Asks by changing its own caption; a second click within the same visit confirms.
    private void ResetButton(Transform parent)
    {
        bool asked = false;
        GameObject button = null;
        button = UiKit.Button(parent, Texts.Get("prefs.reset"), () =>
        {
            if (!asked)
            {
                asked = true;
                UiKit.LabelOf(button).text = Texts.Get("prefs.resetConfirm");
                UiKit.Mark(button, true);
                return;
            }
            if (Preferences.TryReset()) rebuild();
            else report(Texts.Get("prefs.failed"));
        });
        button.name = "ResetPreferences";
        UiKit.Grow(button, 34f);
    }

    private bool Save<T>(Func<T> read, System.Action<T> write, T value)
    {
        bool saved = Preferences.TryChange(read, write, value);
        report(saved ? null : Texts.Get("prefs.failed"));
        return saved;
    }

    internal static TextMeshProUGUI Note(Transform parent, string text)
    {
        var note = UiKit.Text(parent, text, 15f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
        note.richText = false;
        note.textWrappingMode = TextWrappingModes.Normal;
        note.margin = new Vector4(4f, 4f, 4f, 5f);
        note.gameObject.AddComponent<LayoutElement>().minHeight = 28f;
        return note;
    }
}

// Waits for the key that should open the console. Ends by itself when its button is gone.
internal static class HotkeyChoice
{
    private static GameObject button;
    private static System.Action<string> report;

    internal static bool Active => button != null && button.activeInHierarchy;

    internal static void Toggle(GameObject source, System.Action<string> status)
    {
        bool stop = Active;
        Cancel();
        if (stop) return;
        (button, report) = (source, status);
        Show(Texts.Get("prefs.hotkeyWaiting"), true);
    }

    internal static void Cancel()
    {
        if (button != null) Show(Hotkey.Label, false);
        button = null;
    }

    internal static void Poll()
    {
        if (!Active || !Hotkey.TryReadPress(out var key)) return;
        bool saved = Preferences.TryChange(() => Preferences.Current.ToggleKey,
            value => { Preferences.Current.ToggleKey = value; Hotkey.Use(value); }, key.ToString());
        Cancel();
        string[] uses = Hotkey.GameUses(key);
        report(!saved ? Texts.Get("prefs.failed") : uses.Length == 0 ? Texts.Get("prefs.hotkeySaved", Hotkey.Label) :
            Texts.Get("prefs.hotkeyShared", Hotkey.Label, string.Join(" / ", uses)));
    }

    private static void Show(string text, bool waiting)
    {
        UiKit.LabelOf(button).text = text;
        UiKit.Mark(button, waiting);
    }
}
