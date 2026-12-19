internal enum Cheat { FreeBuild, QuickBuild, InstantResearch, UnlimitedItems, GodMode, FreePower, AllResearch }

// Colony switches exist in memory only, so no save can ever load with one already on.
internal static class ColonyCheats
{
    private static int active;

    internal static bool FreeBuild => IsOn(Cheat.FreeBuild);
    internal static bool QuickBuild => IsOn(Cheat.QuickBuild);
    internal static bool InstantResearch => IsOn(Cheat.InstantResearch);
    internal static bool UnlimitedItems => IsOn(Cheat.UnlimitedItems);
    internal static bool GodMode => IsOn(Cheat.GodMode);
    internal static bool FreePower => IsOn(Cheat.FreePower);
    internal static bool AllResearch => IsOn(Cheat.AllResearch);

    internal static bool IsOn(Cheat cheat) => (active & Bit(cheat)) != 0;

    internal static void Set(Cheat cheat, bool on) => active = on ? active | Bit(cheat) : active & ~Bit(cheat);

    internal static void Reset() => active = 0;

    private static int Bit(Cheat cheat) => 1 << (int)cheat;
}
