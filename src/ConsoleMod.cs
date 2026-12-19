using HarmonyLib;
using KMod;

public sealed class ConsoleMod : UserMod2
{
    internal static KMod.Mod Manifest { get; private set; }

    // "3.5.0", from the assembly metadata, so the title bar cannot drift from the release.
    internal static string Version { get; } = typeof(ConsoleMod).Assembly.GetName().Version.ToString(3);

    public override void OnLoad(Harmony harmony)
    {
        Manifest = mod;
        Preferences.Load();
        FeaturePatches.Initialize(harmony);
        ConsoleUI.CreateHost();
    }
}
