using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

// Runs after other mods have added their own buttons to the rows.
[HarmonyPatch(typeof(ModsScreen), "BuildDisplay"), HarmonyPriority(Priority.Low)]
internal static class ModsScreenOptions
{
    private const string SettingsButtonName = "ConsoleModSettingsButton";
    private static bool reported;
    private const string ModIconName = "ConsoleOxygenModIcon";
    private static readonly Type DisplayedRow = AccessTools.Inner(typeof(ModsScreen), "DisplayedMod");
    private static readonly System.Reflection.FieldInfo RowIndex = AccessTools.Field(DisplayedRow, "mod_index");
    private static readonly System.Reflection.FieldInfo RowTransform = AccessTools.Field(DisplayedRow, "rect_transform");

    private static void Postfix(ModsScreen __instance, IList ___displayedMods)
    {
        string result;
        try { result = AddButton(__instance, ___displayedMods); }
        catch (Exception error)
        {
            ErrorGuard.Log("mods list options button", error);
            return;
        }
        // Said once per session, so a log shows whether the button was there.
        if (!reported) Debug.Log("[ONI Console+] mods list: " + result);
        reported = true;
    }

    private static string AddButton(ModsScreen screen, IList displayed)
    {
        var mods = Global.Instance?.modManager?.mods;
        var self = ConsoleMod.Manifest;
        if (mods == null || self == null || RowIndex == null || RowTransform == null) return "rows cannot be read in this game version";
        foreach (var entry in displayed)
        {
            int index = (int)RowIndex.GetValue(entry);
            if (index < 0 || index >= mods.Count || mods[index].staticID != self.staticID || mods[index].label.id != self.label.id) continue;
            var row = (RowTransform.GetValue(entry) as RectTransform)?.GetComponent<HierarchyReferences>();
            if (row == null) return "own row is missing";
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
            if (version == null || manage == null) return "own row has no place for the button";
            if (version.transform.parent.Find(SettingsButtonName) != null) return "options button already there";
            // Named and sized like the Options button most other mods have, and in the same place.
            var options = UnityEngine.Object.Instantiate(manage, version.transform.parent, false);
            options.name = SettingsButtonName;
            options.transform.SetSiblingIndex(version.transform.GetSiblingIndex() + 1);
            options.ClearOnClick();
            options.isInteractable = true;
            options.onClick += () => Open(screen.transform);
            var label = options.GetComponentInChildren<LocText>(true);
            float width = 50f;
            if (label != null)
            {
                label.font = font ?? label.font;
                label.SetText(Texts.Get("prefs.options"));
                width = Mathf.Max(width, Mathf.Ceil(label.GetPreferredValues(Texts.Get("prefs.options")).x) + 18f);
            }
            if (options.TryGetComponent<LayoutElement>(out var cell)) cell.minWidth = cell.preferredWidth = width;
            options.GetComponent<ToolTip>()?.SetSimpleTooltip(Texts.Get("prefs.settings"));
            options.gameObject.SetActive(true);
            return "options button added";
        }
        return "own row is not listed";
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

    private static void Open(Transform parent)
    {
        var dialog = Dialog.Open(parent, "ConsolePreferences", Texts.Get("prefs.settings"), new Vector2(1000f, 640f));
        SettingsPages.Build(dialog.Body, false, dialog.Report, () =>
        {
            Open(parent);
            // The row behind the window still shows the old language.
            if (parent.TryGetComponent<ModsScreen>(out var screen)) AccessTools.Method(typeof(ModsScreen), "BuildDisplay")?.Invoke(screen, null);
        });
        dialog.AddButton("OptionsClose", Texts.Get("prefs.close"), Dialog.Close, true);
    }
}
