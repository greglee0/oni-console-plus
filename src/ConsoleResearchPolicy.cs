using HarmonyLib;

// Instant research still uses the game's purchase/completion pipeline. The
// temporary all-research view is a separate switch and never calls Purchased.
internal static class ConsoleResearchPolicy
{
    [HarmonyPatch(typeof(Tech), nameof(Tech.CanAfford))]
    [RequiredFor(Cheat.InstantResearch)]
    private static class Eligibility
    {
        private static bool Prefix(ref bool __result)
        {
            bool bypassCost = ColonyCheats.InstantResearch;
            if (bypassCost)
                __result = true;
            return !bypassCost;
        }
    }

    [HarmonyPatch(typeof(ResearchPointInventory), nameof(ResearchPointInventory.RemoveResearchPoints))]
    [RequiredFor(Cheat.InstantResearch)]
    private static class PointCharge
    {
        // Only waive debits made by the purchase path. Point awards and
        // normal queue handling are not replaced.
        private static bool Prefix() => !ColonyCheats.InstantResearch;
    }

    [HarmonyPatch(typeof(TechInstance), nameof(TechInstance.IsComplete))]
    [RequiredFor(Cheat.AllResearch)]
    private static class SessionUnlocks
    {
        private static void Postfix(ref bool __result)
        {
            __result = ColonyCheats.AllResearch || __result;
        }
    }
}
