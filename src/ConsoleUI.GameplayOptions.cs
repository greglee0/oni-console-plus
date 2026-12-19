using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private void BuildGameplayPreferences(Transform parent)
    {
        SectionTitle(parent, Get("prefs.gameplayTiming"));
        PreferenceSwitch(parent, "FreeBuildDirectPlacement", "prefs.freeBuildDirectPlacement",
            () => Preferences.Current.FreeBuildDirectPlacement, value => Preferences.Current.FreeBuildDirectPlacement = value);
        WrappedNote(parent, Get("prefs.freeBuildDirectPlacementNote"));
        AddSeconds("QuickBuildSeconds", "prefs.quickBuildSeconds", () => Preferences.Current.QuickBuildSeconds,
            value => Preferences.Current.QuickBuildSeconds = value);
        PreferenceSwitch(parent, "SpawnDescriptionsEnabled", "prefs.spawnDescriptions",
            () => Preferences.Current.SpawnDescriptionsEnabled, value => Preferences.Current.SpawnDescriptionsEnabled = value);
        AddSeconds("SpawnDescriptionDelay", "prefs.spawnDescriptionDelay", () => Preferences.Current.SpawnDescriptionDelay,
            value => Preferences.Current.SpawnDescriptionDelay = value);
        WrappedNote(parent, Get("prefs.timingNote"));

        void AddSeconds(string name, string key, Func<float> get, System.Action<float> set)
        {
            var row = UiKit.Row(parent, 36f, 6f).transform;
            UiControls.Caption(row, Get(key));
            var field = UiControls.Input(row, Get(key), FormatSeconds(), _ => { });
            UiKit.Fixed(field.gameObject, 106f, 36f);
            field.name = name;
            field.characterLimit = 16;
            field.onEndEdit.AddListener(text =>
            {
                if (float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                    Preferences.ValidSeconds(value)) SavePreference(get, set, value);
                else SetHint(Get("prefs.invalidSeconds"));
                field.SetTextWithoutNotify(FormatSeconds());
            });
            string FormatSeconds() => get().ToString("G", CultureInfo.InvariantCulture);
        }
    }

    private static void BuildGameplayHelp(Transform parent)
    {
        SectionTitle(parent, Get("help.gameplayTitle"));
        WrappedNote(parent, Get("help.gameplaySession"));
        foreach (var cheat in SwitchOrder)
        {
            string key = KeyOf(cheat);
            WrappedNote(parent, Get("toggle." + key) + " — " + Get("help.gameplay." + key)).name = "GameplayHelp:" + key;
        }
    }

    private static TextMeshProUGUI WrappedNote(Transform parent, string text)
    {
        var note = UiKit.Text(parent, text, 15f, UiTheme.Ink, TextAlignmentOptions.TopLeft);
        note.richText = false;
        note.textWrappingMode = TextWrappingModes.Normal;
        note.margin = new Vector4(4f, 4f, 4f, 5f);
        note.gameObject.AddComponent<LayoutElement>().minHeight = 28f;
        return note;
    }
}
