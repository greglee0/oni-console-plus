using HarmonyLib;

[HarmonyPatch(typeof(EnergyConsumer), nameof(EnergyConsumer.WattsUsed), MethodType.Getter)]
[RequiredFor(Cheat.FreePower)]
internal static class ConsoleEnergyAccounting
{
    // Only the billed wattage changes. Keep the consumer's configured rating
    // and circuit identity so turning the switch off needs no restoration.
    private static bool Prefix(ref float __result)
    {
        if (ColonyCheats.FreePower)
        {
            __result = 0f;
            return false;
        }
        return true;
    }
}
