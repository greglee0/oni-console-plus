using System;
using UnityEngine;

// The colony switches in the sidebar.
public sealed partial class ConsoleUI
{
    private static readonly Cheat[] SwitchOrder =
        { Cheat.FreeBuild, Cheat.QuickBuild, Cheat.InstantResearch, Cheat.UnlimitedItems, Cheat.GodMode, Cheat.FreePower, Cheat.AllResearch };

    // "FreeBuild" is "freeBuild" in the translation files.
    private static string KeyOf(Cheat cheat)
    {
        string name = cheat.ToString();
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }

    private static void BuildSwitches(Transform page)
    {
        SettingsPages.Note(page, Get("toggle.sessionNote")).color = UiTheme.InkMuted;
        foreach (var cheat in SwitchOrder)
        {
            string key = KeyOf(cheat);
            var row = SwitchRow.Create(page, Get("toggle." + key), () => ColonyCheats.IsOn(cheat), () => ColonyToggles.Flip(cheat), 38f);
            row.name = "Setting:toggle." + key;
            if (FeaturePatches.IsSupported(cheat)) HoverCard.Attach(row.gameObject, Get("toggle." + key), Get("help.gameplay." + key));
            else row.Disable(Get("toggle.unsupported"));
        }
    }
}
