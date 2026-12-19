using HarmonyLib;

[HarmonyPatch(typeof(Game), "OnPrefabInit")]
internal static class ColonySession
{
    // Save loading and world generation share the same native game initialization.
    private static void Prefix() => ColonyCheats.Reset();
}

[HarmonyPatch(typeof(App), nameof(App.LoadScene))]
internal static class ColonyTransition
{
    private static void Prefix(string scene_name)
    {
        // Leaving a colony via ForceStopGame can bypass regular KMonoBehaviour cleanup.
        if (scene_name == "frontend" || scene_name == "backend") ColonyCheats.Reset();
    }
}
