using System.Linq;
using UnityEngine;

public sealed partial class ConsoleUI
{
    internal static string[] SwitchKeys => SwitchOrder.Select(KeyOf).ToArray();

    private void BuildSettingsPage(Transform page) => SettingsPages.Build(page, true, SetHint, RebuildAll);

    // Everything on screen was built with the old language or settings.
    private void RebuildAll()
    {
        DestroyLauncher();
        if (quickEdit != null) UiKit.Discard(quickEdit);
        quickEdit = null;
        spawnCatalog = null;
        lastTab = SettingsTab;
        Open();
    }
}
