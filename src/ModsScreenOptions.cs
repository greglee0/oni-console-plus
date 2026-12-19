using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

[HarmonyPatch(typeof(ModsScreen), "BuildDisplay")]
internal static class ModsScreenOptions
{
    private const string SettingsButtonName = "ConsoleModSettingsButton";
    private const string ModIconName = "ConsoleOxygenModIcon";
    private static readonly Type DisplayedRow = AccessTools.Inner(typeof(ModsScreen), "DisplayedMod");
    private static readonly System.Reflection.FieldInfo RowIndex = AccessTools.Field(DisplayedRow, "mod_index");
    private static readonly System.Reflection.FieldInfo RowTransform = AccessTools.Field(DisplayedRow, "rect_transform");

    private static void Postfix(ModsScreen __instance, IList ___displayedMods)
    {
        var mods = Global.Instance?.modManager?.mods;
        var self = ConsoleMod.Manifest;
        if (mods == null || self == null || RowIndex == null || RowTransform == null) return;
        foreach (var entry in ___displayedMods)
        {
            int index = (int)RowIndex.GetValue(entry);
            if (index < 0 || index >= mods.Count || mods[index].staticID != self.staticID || mods[index].label.id != self.label.id) continue;
            var row = (RowTransform.GetValue(entry) as RectTransform)?.GetComponent<HierarchyReferences>();
            if (row == null) return;
            GameLocale.Apply();
            var font = GameLocale.Font();
            var title = row.TryGetReference<LocText>("Title");
            if (title != null)
            {
                title.font = font ?? title.font;
                title.SetText(Texts.Get("terminal.title"));
                AddOxygenIcon(title);
            }
            var version = row.TryGetReference<LocText>("Version");
            var manage = row.TryGetReference<KButton>("ManageButton");
            if (version == null || manage == null || version.transform.parent.Find(SettingsButtonName) != null) return;
            // Add a separate native-styled control after Version. Leave Manage's label and callback untouched.
            var options = UnityEngine.Object.Instantiate(manage, version.transform.parent, false);
            options.name = SettingsButtonName;
            options.transform.SetSiblingIndex(version.transform.GetSiblingIndex() + 1);
            options.ClearOnClick();
            options.isInteractable = true;
            options.onClick += () => Open(__instance.transform);
            var label = options.GetComponentInChildren<LocText>(true);
            if (label != null)
            {
                label.font = font ?? label.font;
                label.SetText(Texts.Get("prefs.settingsShort"));
            }
            options.GetComponent<ToolTip>()?.SetSimpleTooltip(Texts.Get("prefs.settings"));
            options.gameObject.SetActive(true);
            return;
        }
    }

    private static void AddOxygenIcon(LocText title)
    {
        if (title.transform.Find(ModIconName) != null) return;
        var icon = ConsoleUI.GetOxygenIcon();
        if (icon?.first == null) return;

        // The stock mod row has no preview slot. Keep the badge inside our title
        // so version, Settings, and the native row controls retain their layout.
        const float size = 22f;
        var margin = title.margin;
        var image = UiKit.Node(ModIconName, title.rectTransform, typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, .5f);
        rect.anchoredPosition = new Vector2(margin.x, 0f);
        rect.sizeDelta = new Vector2(size, size);
        image.sprite = icon.first;
        image.color = icon.second;
        image.preserveAspect = true;
        image.raycastTarget = false;
        margin.x += size + 4f;
        title.margin = margin;
    }

    // The open options window, or null. Only one exists at a time.
    internal static GameObject Window { get; private set; }

    internal static void Open(Transform parent, bool defaults = false)
    {
        if (parent.Find("ConsolePreferences") != null)
            return;
        UiKit.UseCurrentLanguage();
        var backdrop = UiKit.Node("ConsolePreferences", parent, typeof(Image), typeof(OwnedWindow));
        Window = backdrop;
        UiKit.Inset(backdrop, 0f, 0f, 0f, 0f);
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, .55f);
        var window = UiKit.Node("Window", backdrop.transform, typeof(Image));
        var rect = (RectTransform)window.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(560f, defaults ? 556f : 300f);
        UiKit.Paint(window, UiTheme.Surface, UiTheme.Box);
        var rows = UiKit.Column(window.transform, "Preferences");
        UiKit.Inset(rows, 14f, 14f, 14f, 14f);
        void OpenOtherPage(bool showDefaults)
        {
            UiKit.Discard(backdrop);
            Open(parent, showDefaults);
        }
        string title = defaults ? Texts.Get("prefs.defaults") :
            Texts.Get("terminal.title") + " · " + Texts.Get("prefs.language");
        WindowDrag.AttachTitle(UiControls.Caption(rows.transform, title), rect);
        if (defaults)
        {
            BuildDefaults(rows.transform);
            UiKit.Button(rows.transform, Texts.Get("prefs.language"), () => OpenOtherPage(false));
            return;
        }
        var flow = UiControls.Flow(rows.transform, "Languages");
        string[] names = { Texts.Get("prefs.auto"), "简体中文", "繁體中文", "English", "Deutsch", "Русский", "한국어" };
        var status = UiControls.Caption(rows.transform, "");
        for (int i = 0; i < names.Length; i++)
        {
            string code = Preferences.Languages[i];
            var chip = UiControls.FlowChip(flow, names[i], () =>
            {
                if (Preferences.TryChange(() => Preferences.Current.Language, value => Preferences.Current.Language = value, code))
                    OpenOtherPage(false);
                else status.text = Texts.Get("prefs.failed");
            }, code == Preferences.Current.Language);
            var font = GameLocale.Font(code);
            if (font != null) UiKit.LabelOf(chip).font = font;
        }
        SwitchRow.Create(rows.transform, Texts.Get("prefs.fastBlueprintPrinting"), () => Preferences.Current.FastBlueprintPrinting, () =>
        {
            if (!Preferences.TryChange(() => Preferences.Current.FastBlueprintPrinting, value => Preferences.Current.FastBlueprintPrinting = value,
                !Preferences.Current.FastBlueprintPrinting)) status.text = Texts.Get("prefs.failed");
        }).name = "FastBlueprintPrinting";
        UiKit.Button(rows.transform, Texts.Get("prefs.defaults"), () => OpenOtherPage(true));
        UiKit.Button(rows.transform, Texts.Get("prefs.openFolder"), () => App.OpenWebURL(new Uri(ConsoleMod.Manifest.ContentPath).AbsoluteUri));
        UiKit.Button(rows.transform, Texts.Get("prefs.close"), () => UiKit.Discard(backdrop));
    }

    private static void BuildDefaults(Transform content)
    {
        var status = UiControls.Caption(content, Texts.Get("prefs.defaultsNote"));
        var values = Preferences.Current.NewColonies;
        var settings = ConsoleUI.SettingsScroll(content);
        foreach (var config in Preferences.Difficulty)
        {
            if (!Preferences.ShowDifficulty(config)) continue;
            ConsoleUI.BuildDifficultyChoices(settings, config, () => values.TryGetValue(config.id, out var id) ? id : null, (id, refresh) =>
            {
                values.TryGetValue(config.id, out string previous);
                if (id == null) values.Remove(config.id);
                else values[config.id] = id;
                if (!Preferences.TrySave())
                {
                    if (previous == null) values.Remove(config.id);
                    else values[config.id] = previous;
                    status.text = Texts.Get("prefs.failed");
                }
                refresh();
            }, true);
        }
    }
}
